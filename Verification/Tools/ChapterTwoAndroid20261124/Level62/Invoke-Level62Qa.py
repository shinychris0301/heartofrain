"""Install the isolated Level 62 APK and drive the entire route with Android input."""
import argparse
import base64
import hashlib
import json
from pathlib import Path
import re
import shutil
import subprocess
import time
import uuid
from contextlib import contextmanager

from PIL import Image


ROOT = Path(__file__).resolve().parents[4]
ADB = Path("E:/AndroidDev/Sdk/platform-tools/adb.exe")
SERIAL = "emulator-5554"
PACKAGE = "com.hotr.chaptertwo20261123"
EXTERNAL = f"/sdcard/Android/data/{PACKAGE}/files"
REVISION = "level62-pumpkin-cabinet-v1"


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def write(path, data):
    path.write_text(json.dumps(data, indent=2) + "\n", encoding="utf-8")


def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def adb(*args, timeout=20, check=True):
    result = subprocess.run([str(ADB), "-s", SERIAL, *map(str, args)], capture_output=True,
                            check=False, timeout=timeout)
    if check and result.returncode:
        raise RuntimeError((args, result.returncode, result.stderr.decode(errors="replace")))
    return result.stdout


def status():
    try:
        return json.loads(adb("shell", "cat", EXTERNAL + "/Level62ADevice.json", timeout=8, check=False))
    except subprocess.TimeoutExpired:
        print("Android status read timed out. Waiting for the same gesture result.", flush=True)
        return None
    except (json.JSONDecodeError, UnicodeDecodeError):
        return None


def fresh(pred, timeout=90, ignore_run=None):
    deadline = time.monotonic() + timeout
    while time.monotonic() < deadline:
        report = status()
        if report and report.get("revision") == REVISION and report.get("runId") != ignore_run:
            if report["error"] or report["status"] == "FAIL_LEVEL62_ANDROID":
                raise RuntimeError(report["error"])
            if pred(report):
                return report
        time.sleep(.20)
    raise TimeoutError("Timed out waiting for a fresh Level 62 report")


def foreground():
    windows = adb("shell", "dumpsys", "window", "windows").decode()
    active = next((line.strip() for line in windows.splitlines()
                   if "mCurrentFocus=" in line and "=null" not in line), None)
    if active is None:
        activities = adb("shell", "dumpsys", "activity", "activities").decode()
        active = next((line.strip() for line in activities.splitlines()
                       if "topResumedActivity=" in line or "mResumedActivity:" in line), None)
    assert active and PACKAGE + "/" in active, active
    return active


def command(out, kind, previous):
    ident = uuid.uuid4().hex
    packet = out / (kind + "_" + ident + ".json")
    write(packet, {"id": ident, "command": kind})
    remote = EXTERNAL + "/Level62ACommand_" + ident + ".tmp"
    payload = base64.b64encode(packet.read_bytes()).decode("ascii")
    adb("shell", f"sh -c 'printf %s {payload} | base64 -d > {remote} && mv {remote} {EXTERNAL}/Level62ACommand.json'")
    return fresh(lambda r: r["runId"] == previous["runId"] and r["commandId"] == ident)


def capture(out, name, report, unity_name=None):
    active = foreground()
    frame = out / (name + "Os.png")
    frame.write_bytes(adb("exec-out", "screencap", "-p"))
    assert Image.open(frame).size == (report["width"], report["height"])
    images = {frame.name: sha(frame)}
    if unity_name:
        frame = out / (name + "Unity.png")
        adb("pull", EXTERNAL + "/" + unity_name, frame)
        assert Image.open(frame).size == (report["width"], report["height"])
        images[frame.name] = sha(frame)
    hud_pixels = {filename: pumpkin_hud_pixels(out / filename, report) for filename in images}
    return {"foreground": active, "images": images, "pumpkinHudPixels": hud_pixels}


def pumpkin_hud_pixels(path, report):
    left, top, right, bottom = (report[f"pumpkinHud{side}"] for side in ("Left", "Top", "Right", "Bottom"))
    assert 0 <= left < right <= report["width"] and 0 <= top < bottom <= report["height"], "Pumpkin HUD bounds are off screen."
    with Image.open(path) as image:
        rgb = image.convert("RGB").crop((left, top, right, bottom)).tobytes()
    copper = sum(80 <= r and r - g >= 25 and g - b >= 10 and r - b >= 48
                 for r, g, b in zip(rgb[::3], rgb[1::3], rgb[2::3]))
    total = len(rgb) // 3
    assert copper >= total * .05, "The live Pumpkin HUD slot has no visible Pumpkin artwork."
    return {"bounds": [left, top, right, bottom], "copperPixels": copper, "sampledPixels": total}


def check_opening(definition, report, seed, fingerprint=None):
    assert report["level"] == 62 and report["seed"] == seed
    assert report["turn"] == 0 and report["moves"] == definition["movesProposal"]
    assert report["modelStatus"] == "Playing" and report["powerCount"] == 0
    if fingerprint:
        assert report["fingerprint"] == fingerprint
    assert (report["columns"], report["rows"]) == (definition["columns"], definition["rows"])
    mask = {(p["x"], p["y"]) for p in definition["activeCells"]}
    cells = {(p["x"], p["y"]): p for p in report["cells"]}
    assert report["activeCells"] == len(cells) == len(report["cells"]) == len(mask)
    assert cells.keys() == mask
    occupied = [p for p in cells.values() if p["id"] > 0]
    assert len({p["id"] for p in occupied}) == len(occupied)
    authored_gems = {(p["x"], p["y"]): p["color"] for p in definition["initialTiles"]}
    actual_gems = {xy: p["color"] for xy, p in cells.items() if p["family"] == "gem"}
    assert actual_gems == authored_gems
    assert set(actual_gems.values()) <= {1, 2, 4, 5}
    assert {goal["family"]: goal["count"] for goal in definition["goals"]} == {
        "pumpkin": report["pumpkins"], "rainlight": report["rainlights"]}
    assert len(occupied) == len(mask) and report["gemCount"] == len(authored_gems)
    expected = {}
    for obstacle in definition["obstacles"]:
        x, y, family, hp = (obstacle[k] for k in ("x", "y", "family", "hp"))
        footprint = [(x, y)] if family == "pumpkin" else [(x + dx, y + dy) for dx in (0, 1) for dy in (0, 1)]
        for xy in footprint:
            expected[xy] = (family, hp)
            if family == "cabinet":
                assert cells[xy]["ownerId"] == cells[x, y]["id"] and cells[xy]["color"] == 15
            else:
                assert cells[xy]["ownerId"] == 0
    actual = {xy: (p["family"], p["hp"]) for xy, p in cells.items() if p["family"] != "gem"}
    assert actual == expected
    assert report["pumpkinWorldTexture"] == report["pumpkinGoalTexture"] == "Pumpkin_Intact"
    assert report["cabinetWorldTexture"] == "Obstacle_Cabinet_Closed" and report["rainlightGoalTexture"]
    return cells

def no_match_swap(cells):
    gems = {xy: p["color"] for xy, p in cells.items() if p["family"] == "gem"}
    for x, y in sorted(gems):
        for p in ((x + 1, y), (x, y + 1)):
            if p not in gems or gems[x, y] == gems[p]:
                continue
            swapped = dict(gems)
            swapped[x, y], swapped[p] = gems[p], gems[x, y]
            match = any(swapped.get((ax + dx, ay + dy)) == color and
                        swapped.get((ax + 2 * dx, ay + 2 * dy)) == color
                        for (ax, ay), color in swapped.items() for dx, dy in ((1, 0), (0, 1)))
            square = any(all(swapped.get((ax + dx, ay + dy)) == color
                             for dx, dy in ((1, 0), (0, 1), (1, 1)))
                         for (ax, ay), color in swapped.items())
            if not match and not square:
                return (x, y), p
    raise ValueError("Could not find a distinct-color rejection control")


def point(report, x, y):
    row = report["rows"] - 1 - y
    px = round(report["boardFirstCellX"] + x * report["columnDX"] + row * report["rowDX"])
    py = round(report["boardFirstCellY"] + x * report["columnDY"] + row * report["rowDY"])
    assert 0 < px < report["width"] and 0 < py < report["height"], (x, y, px, py)
    return px, py


def reject_controls(out, state, cells):
    baseline = (state["turn"], state["moves"], state["fingerprint"], state["checkpointSHA256"])
    outside = (state["columns"] // 2, state["rows"])
    hole = next(((x, y) for y in range(state["rows"] - 1, -1, -1)
                 for x in range(state["columns"]) if (x, y) not in cells), outside)
    foreground()
    adb("shell", "input", "tap", *point(state, *hole))
    after_hole = command(out, "status62", state)
    assert (after_hole["turn"], after_hole["moves"], after_hole["fingerprint"], after_hole["checkpointSHA256"]) == baseline
    assert after_hole["rejectedAnimations"] == state["rejectedAnimations"]
    write(out / "AfterHoleTap.json", after_hole)
    start, end = no_match_swap(cells)
    foreground()
    adb("shell", "input", "swipe", *point(state, *start), *point(state, *end), 230)
    after_swap = command(out, "status62", state)
    assert (after_swap["turn"], after_swap["moves"], after_swap["fingerprint"], after_swap["checkpointSHA256"]) == baseline
    assert after_swap["rejectedAnimations"] == state["rejectedAnimations"] + 1
    write(out / "AfterRejectedSwap.json", after_swap)
    return after_swap, {"inactiveCellTap": hole, "rejectedGemSwap": [start, end], "checkpointSHA256": baseline[-1]}


def check_roof_fall(out, state, build, definition):
    native = build / "FrozenNativeInputs"
    move = read(native / "RoofFallMove.json")
    checkpoint = (native / "RoofFallCheckpoint.json").read_bytes()
    compact = re.sub(rb'("(?:\\.|[^"\\])*")|\s+', lambda match: match[1] or b"", checkpoint)
    expected_hash = hashlib.sha256(compact).hexdigest()
    assert move["kind"] == "swap" and state["fingerprint"] == move["before"] and state["turn"] == 0
    start = point(state, move["ax"], move["ay"])
    end = point(state, move["bx"], move["by"])
    foreground()
    adb("shell", "input", "swipe", *start, *end, 180)
    after = fresh(lambda r: r["runId"] == state["runId"] and r["turn"] == 1, timeout=65)
    assert after["fingerprint"] == move["after"] and after["checkpointSHA256"] == expected_hash
    assert after["moves"] == definition["movesProposal"] - 1 and (after["pumpkins"], after["rainlights"]) == (32, 16)
    write(out / "RoofFallReport.json", after)
    evidence = {"from": start, "to": end, "fingerprint": after["fingerprint"],
                "nativeCheckpointSHA256": expected_hash, "checkpointSHA256": after["checkpointSHA256"],
                "settledCapture": capture(out, "RoofFallSettled", after)}
    return command(out, "restart62", after), evidence


def install(identity, out, launch_timeout=None):
    assert identity["versionCode"] == 30 and identity["package"] == PACKAGE and identity["signatureV2"]
    apk = Path(identity["apk"])
    assert sha(apk) == identity["sha256"]
    launcher = identity["launcher"]
    assert re.fullmatch(r"[a-zA-Z0-9_.]+", launcher)
    if launch_timeout is None:
        installed = adb("install", "-r", apk, timeout=180).decode().strip()
        assert "Success" in installed, installed
        adb("shell", "am", "force-stop", PACKAGE)
        launched = adb("shell", "am", "start", "-W", "-n", f"{PACKAGE}/{launcher}", timeout=90).decode().strip()
        assert "Status: ok" in launched, launched
    else:
        assert "Status: timeout" in launch_timeout and launcher in launch_timeout
        foreground()
        installed = "Verified the already installed APK from the recorded cold launch attempt."
        launched = launch_timeout.strip()
    installed_path = adb("shell", "pm", "path", PACKAGE).decode().strip().removeprefix("package:")
    assert re.fullmatch(r"/data/app/[A-Za-z0-9/_.=+~-]+/base\.apk", installed_path)
    digest = adb("shell", "sha256sum", installed_path).decode().split()[0]
    assert digest == identity["sha256"]
    package = adb("shell", "dumpsys", "package", PACKAGE).decode()
    assert re.search(r"\bversionCode=30\b", package)
    assert f"versionName={identity['versionName']}" in package
    receipt = {"status": "PASS_INSTALLED_LEVEL62_APK_IDENTITY", "package": PACKAGE, "versionCode": 30,
               "serial": SERIAL, "versionName": identity["versionName"], "installedPath": installed_path,
               "installedSHA256": digest, "apk": str(apk),
               "adbInstall": installed, "adbLaunch": launched, "resumedOpeningAfterLaunchWait": launch_timeout is not None,
               "androidVersion": adb("shell", "getprop", "ro.build.version.release").decode().strip(),
               "runtimeSdk": adb("shell", "getprop", "ro.build.version.sdk").decode().strip()}
    write(out / "InstalledApkIdentity.json", receipt)
    return receipt


def play(out, state, route, checkpoint_rows, capture_first=False):
    run_id = state["runId"]
    state = command(out, "begin62", state)
    gestures = []
    first_capture = None
    for index, move in enumerate(route["actions"]):
        gesture = state["nextGesture"]
        assert state["status"] == "WAITING_OS_GESTURE" and state["turn"] == index
        assert gesture["kind"] == move["kind"] and gesture["before"] == move["before"] == state["fingerprint"]
        assert gesture["after"] == move["after"]
        start = point(state, move["ax"], move["ay"])
        end = point(state, move["bx"], move["by"]) if move["kind"] == "swap" else start
        projected = (gesture["fromX"], gesture["fromY"], gesture["toX"], gesture["toY"])
        assert all(abs(a - b) <= 1 for a, b in zip(start + end, projected))
        if index == 0:
            foreground()
        if move["kind"] == "swap":
            adb("shell", "input", "swipe", *start, *end, 180)
        else:
            adb("shell", "input", "tap", *start)
        state = fresh(lambda r: r["runId"] == run_id and r["turn"] == index + 1 and
                      r["status"] in ("WAITING_OS_GESTURE", "CLEARED_LEVEL62"), timeout=65)
        assert state["fingerprint"] == move["after"] and state["moves"] == route["budget"] - index - 1
        expected = checkpoint_rows[index]
        assert state["checkpointSHA256"] == expected["checkpointSHA256"], "Native and live settled checkpoints differ"
        assert (state["pumpkins"], state["rainlights"]) == (expected["pumpkins"], expected["rainlights"])
        gestures.append({"turn": index + 1, "kind": move["kind"], "from": start, "to": end,
                         "fingerprint": state["fingerprint"], "checkpointSHA256": state["checkpointSHA256"]})
        if index == 0 and capture_first:
            write(out / "FirstActionReport.json", state)
            first_capture = capture(out, "FirstAction", state)
        print(f"Seed {route['seed']} actual OS action {index + 1}/{len(route['actions'])}", flush=True)
    assert state["replayPassed"] and state["acceptedActions"] == len(gestures)
    assert state["modelStatus"] == "Won" and state["pumpkins"] == state["rainlights"] == 0
    suffix = str(route["seed"])
    write(out / ("OsActions_" + suffix + ".json"), gestures)
    write(out / ("ClearReport_" + suffix + ".json"), state)
    images = capture(out, "Clear_" + suffix, state, "ClearUnity.png")
    return state, {"seed": route["seed"], "actions": len(gestures), "movesLeft": state["moves"],
                   "renderWitnesses": state["renderWitnesses"], "clearedPumpkins": state["clearedPumpkins"],
                   "damagedPumpkins": state["damagedPumpkins"], "pumpkinFalls": state["pumpkinFalls"],
                   "powerPumpkinHits": state["powerPumpkinHits"],
                   "openedCabinets": state["openedCabinets"], "retiredCabinets": state["retiredCabinets"],
                   "collectedRainlights": state["collectedRainlights"],
                   "firstActionCapture": first_capture, "clearCapture": images}


@contextmanager
def record_route(out, run_id, seed):
    assert not adb("shell", "pidof", "screenrecord", check=False).strip()
    remote = f"/sdcard/Level62Route_{run_id}_{seed}.mp4"
    started = time.monotonic()
    with (out / f"RecordLog_{seed}.txt").open("wb") as log:
        recorder = subprocess.Popen([str(ADB), "-s", SERIAL, "shell", "screenrecord", "--time-limit", "180",
                                     "--bit-rate", "4000000", "--size", "720x1280", remote],
                                    stdout=log, stderr=log, creationflags=subprocess.CREATE_NO_WINDOW)
    receipt = {"seed": seed}
    pid = ""
    try:
        time.sleep(.8)
        pid = adb("shell", "pidof", "screenrecord").decode().strip()
        assert pid.isdecimal(), "Screen recorder did not start."
        yield receipt
    finally:
        if recorder.poll() is None:
            current = adb("shell", "pidof", "screenrecord", check=False).decode().strip()
            if current.isdecimal() and current == pid:
                adb("shell", "kill", "-2", current, check=False)
            recorder.wait(timeout=25)
        video = out / f"Route_{seed}.mp4"
        adb("pull", remote, video, check=False, timeout=45)
        if video.exists():
            receipt.update(path=video.name, bytes=video.stat().st_size, sha256=sha(video),
                           wallSeconds=round(time.monotonic() - started, 3))


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--device-lease", action="store_true", required=True)
    parser.add_argument("--resume-opening", action="store_true")
    parser.add_argument("--build", default="Build062A")
    args = parser.parse_args()
    assert re.fullmatch(r"Build062[A-Za-z0-9]+", args.build)
    build = ROOT / "Verification/Campaign/Chapter2Draft/Level062DeviceReview/Android" / args.build
    out = build / "Device"
    out.mkdir(exist_ok=False)
    shutil.copy2(Path(__file__), out / "AsRun_Invoke-Level62Qa.py")
    identity = read(build / "ApkIdentity.json")
    definition_path = build / "FrozenNativeInputs/C02_L062.json"
    routes_path = build / "FrozenNativeInputs/CurrentReplays.json"
    definition, routes = read(definition_path), read(routes_path)
    seeds = [definition["tileSeed"], *definition["retryOpeningSeeds"]]
    cohort = [next(r for r in routes["runs"] if r["level"] == 62 and r["seed"] == seed) for seed in seeds]
    assert len(cohort) == len(routes["runs"]) == 3
    authored = cohort[0]
    native_path = build / "FrozenNativeInputs/Verification.json"
    native = read(native_path)
    assert native["status"] == "PASS_LEVEL62_NATIVE_MODEL"
    assert native["definitionSHA256"] == sha(definition_path)
    assert native["sourceManifestSHA256"] == sha(build / "ProductionSourceManifest.json")
    checkpoints = {}
    for route in cohort:
        rows = [row for row in native["actions"] if row["seed"] == route["seed"]]
        assert [row["turn"] for row in rows] == list(range(1, len(route["actions"]) + 1))
        for expected, move in zip(rows, route["actions"]):
            assert (expected["before"], expected["after"]) == (move["before"], move["after"])
        checkpoints[route["seed"]] = rows
    old = status()
    try:
        launch_timeout = None
        if args.resume_opening:
            assert old and old["revision"] == REVISION and old["manualFresh"] and old["turn"] == 0 and not old["error"]
            launch_timeout = read(build / "DeviceAttempt1/Failure.json")["error"]
        installed = install(identity, out, launch_timeout)
        if args.resume_opening:
            state = fresh(lambda r: r["runId"] == old["runId"] and r["manualFresh"], timeout=30)
        else:
            state = fresh(lambda r: r["manualFresh"], timeout=100, ignore_run=(old or {}).get("runId"))
        run_id = state["runId"]
        assert state["definitionSHA256"] == sha(definition_path) and state["routesSHA256"] == sha(routes_path)
        cells = check_opening(definition, state, authored["seed"], authored["actions"][0]["before"])
        write(out / "InitialOpeningReport.json", state)
        opening = capture(out, "Opening", state, "OpeningUnity.png")
        state, rejected = reject_controls(out, state, cells)
        state, roof_fall = check_roof_fall(out, state, build, definition)
        check_opening(definition, state, authored["seed"], authored["actions"][0]["before"])
        outcomes, retry_captures, videos = [], [], []
        for index, route in enumerate(cohort):
            seed = route["seed"]
            if index:
                state = command(out, "retry62", state)
                assert state["retryPassed"] and state["status"] == "RETRY_LEVEL62_READY"
                check_opening(definition, state, seed, route["actions"][0]["before"])
                write(out / f"RetryReport_{seed}.json", state)
                retry_captures.append(capture(out, f"RetryOpening_{seed}", state, "RetryOpeningUnity.png"))
            with record_route(out, run_id, seed) as video:
                state, outcome = play(out, state, route, checkpoints[seed], capture_first=index == 0)
            outcomes.append(outcome)
            videos.append(video)

        final = command(out, "restart62", state)
        assert final["manualFresh"] and final["replayPassed"] and final["retryPassed"]
        check_opening(definition, final, authored["seed"], authored["actions"][0]["before"])
        write(out / "FinalManualReport.json", final)
        final_capture = capture(out, "FinalManualOpening", final, "FinalManualOpeningUnity.png")
        assert final["errors"] == final["exceptions"] == final["assertions"] == 0
        report = {"status": "PASS_LEVEL62_ANDROID_OS_ROUTE_AND_FINAL_OPENING", "runId": run_id,
                  "level": 62, "seeds": seeds, "actions": sum(r["actions"] for r in outcomes),
                  "checks": final["checks"], "auditedFrames": state["auditedFrames"],
                  "installed": installed, "rejectedInputs": rejected, "roofFallFixture": roof_fall, "clears": outcomes,
                  "opening": opening, "openingMoves": definition["movesProposal"],
                  "openingPumpkins": next(goal["count"] for goal in definition["goals"] if goal["family"] == "pumpkin"),
                  "openingRainlights": next(goal["count"] for goal in definition["goals"] if goal["family"] == "rainlight"),
                  "openingCabinets": sum(o["family"] == "cabinet" for o in definition["obstacles"]), "retryOpenings": retry_captures,
                  "finalManualOpening": final_capture, "finalFingerprint": final["fingerprint"],
                  "actualNativeFullCheckpointComparisons": sum(map(len, checkpoints.values())), "nativeReportSHA256": sha(native_path),
                  "videos": videos}
        pid = adb("shell", "pidof", PACKAGE).decode().strip()
        assert pid.isdecimal(), "The verified GameplayScreen process exited."
        log = adb("logcat", "-d", "--pid=" + pid, "-v", "threadtime", timeout=30)
        (out / "ApplicationLogcat.txt").write_bytes(log)
        assert not re.search(rb"FATAL EXCEPTION|Fatal signal", log, re.I), "Android reported a fatal application fault."
        report["applicationLogcatSHA256"] = sha(out / "ApplicationLogcat.txt")
        write(out / "Assessment.json", report)
        print(json.dumps(report, indent=2))
    except Exception as error:
        write(out / "Failure.json", {"error": str(error), "currentReport": status()})
        raise


if __name__ == "__main__":
    main()
