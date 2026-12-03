"""Install the isolated Level 60 APK and drive the entire route with Android input."""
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
REVISION = "level60-turtle-egg-visibility-qa3"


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
        return json.loads(adb("shell", "cat", EXTERNAL + "/Level60DDevice.json", timeout=8, check=False))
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
            if report["error"] or report["status"] == "FAIL_LEVEL60_ANDROID":
                raise RuntimeError(report["error"])
            if pred(report):
                return report
        time.sleep(.20)
    raise TimeoutError("Timed out waiting for a fresh Level 60 report")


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
    remote = EXTERNAL + "/Level60DCommand_" + ident + ".tmp"
    payload = base64.b64encode(packet.read_bytes()).decode("ascii")
    adb("shell", f"sh -c 'printf %s {payload} | base64 -d > {remote} && mv {remote} {EXTERNAL}/Level60DCommand.json'")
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
    return {"foreground": active, "images": images}


def check_opening(definition, report, seed, fingerprint=None):
    assert report["level"] == 60 and report["seed"] == seed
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
    goal_fields = {"egg": "eggs", "laser": "lasers", "emerald": "emeralds", "millcart": "millcarts", "floor": "floor"}
    assert {g["family"]: g["count"] for g in definition["goals"]} == {family: report[name] for family, name in goal_fields.items()}
    assert len(occupied) == len(mask) and report["gemCount"] == len(authored_gems)
    authored_soil = {(cell["x"], cell["y"]) for cell in definition["coveredFloorCells"]}
    assert authored_soil == {xy for xy, piece in cells.items() if piece["covered"]}
    for obstacle in definition["obstacles"]:
        x, y, family, hp = (obstacle[k] for k in ("x", "y", "family", "hp"))
        anchor = cells[x, y]
        assert (anchor["family"], anchor["hp"]) == (family, hp)
        if family == "emerald":
            direction = -1 if obstacle.get("reverse") else 1
            for offset in range(hp):
                cell = cells[x + direction * offset, y]
                assert cell["family"] == family and cell["ownerId"] == anchor["id"]
        elif family == "laser":
            part = cells[x, y + 1]
            assert part["family"] == family and part["ownerId"] == anchor["id"]
    assert report["turtleWorldTexture"] == report["turtleGoalTexture"] == "Turtle_Idle"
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


def egg_endpoint_pixels(png, state):
    center_x, center_y = point(state, 0, 3)
    radius = round(abs(state["columnDX"]) * .28)
    left, top, right, bottom = center_x - radius, center_y - radius, center_x + radius, center_y + radius
    with Image.open(png) as image:
        assert image.size == (state["width"], state["height"])
        pixels = list(image.convert("RGB").crop((left, top, right, bottom)).getdata())
    teal = sum(34 <= r <= 136 and g >= r + 18 and b >= r + 14 and g >= b + 6 and g < 198 for r, g, b in pixels)
    gold = sum(r >= 118 and r >= g + 14 and g >= b + 20 for r, g, b in pixels)
    assert teal >= len(pixels) * .018 and gold >= len(pixels) * .15, "The actual endpoint pixels do not show the Turtle palette."
    return {"bounds": [left, top, right, bottom], "sampled": len(pixels), "teal": teal, "gold": gold}


def reject_controls(out, state, cells):
    baseline = (state["turn"], state["moves"], state["fingerprint"], state["checkpointSHA256"])
    hole = (0, 9)
    assert hole not in cells
    foreground()
    adb("shell", "input", "tap", *point(state, *hole))
    after_hole = command(out, "status60", state)
    assert (after_hole["turn"], after_hole["moves"], after_hole["fingerprint"], after_hole["checkpointSHA256"]) == baseline
    assert after_hole["rejectedAnimations"] == state["rejectedAnimations"]
    write(out / "AfterHoleTap.json", after_hole)
    start, end = no_match_swap(cells)
    foreground()
    adb("shell", "input", "swipe", *point(state, *start), *point(state, *end), 230)
    after_swap = command(out, "status60", state)
    assert (after_swap["turn"], after_swap["moves"], after_swap["fingerprint"], after_swap["checkpointSHA256"]) == baseline
    assert after_swap["rejectedAnimations"] == state["rejectedAnimations"] + 1
    write(out / "AfterRejectedSwap.json", after_swap)
    return after_swap, {"inactiveCellTap": hole, "rejectedGemSwap": [start, end], "checkpointSHA256": baseline[-1]}

def install(identity, out):
    assert identity["versionCode"] == 27 and identity["package"] == PACKAGE and identity["signatureV2"]
    apk = Path(identity["apk"])
    assert sha(apk) == identity["sha256"]
    installed = adb("install", "-r", apk, timeout=180).decode()
    assert "Success" in installed, installed
    adb("shell", "am", "force-stop", PACKAGE)
    launcher = identity["launcher"]
    assert re.fullmatch(r"[a-zA-Z0-9_.]+", launcher)
    launched = adb("shell", "am", "start", "-W", "-n", f"{PACKAGE}/{launcher}", timeout=90).decode()
    assert "Status: ok" in launched, launched
    installed_path = adb("shell", "pm", "path", PACKAGE).decode().strip().removeprefix("package:")
    assert re.fullmatch(r"/data/app/[A-Za-z0-9/_.=+~-]+/base\.apk", installed_path)
    digest = adb("shell", "sha256sum", installed_path).decode().split()[0]
    assert digest == identity["sha256"]
    package = adb("shell", "dumpsys", "package", PACKAGE).decode()
    assert re.search(r"\bversionCode=27\b", package)
    assert f"versionName={identity['versionName']}" in package
    receipt = {"status": "PASS_INSTALLED_LEVEL60_APK_IDENTITY", "package": PACKAGE, "versionCode": 27,
               "serial": SERIAL, "versionName": identity["versionName"], "installedPath": installed_path,
               "installedSHA256": digest, "apk": str(apk),
               "adbInstall": installed.strip(), "adbLaunch": launched.strip(),
               "androidVersion": adb("shell", "getprop", "ro.build.version.release").decode().strip(),
               "runtimeSdk": adb("shell", "getprop", "ro.build.version.sdk").decode().strip()}
    write(out / "InstalledApkIdentity.json", receipt)
    return receipt


def play(out, state, route, checkpoint_rows, capture_first=False):
    run_id = state["runId"]
    state = command(out, "begin60", state)
    gestures = []
    first_capture = None
    retry_egg_capture = None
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
                      r["status"] in ("WAITING_OS_GESTURE", "CLEARED_LEVEL60"), timeout=65)
        assert state["fingerprint"] == move["after"] and state["moves"] == route["budget"] - index - 1
        expected = checkpoint_rows[index]
        assert state["checkpointSHA256"] == expected["checkpointSHA256"], "Native and live settled checkpoints differ"
        assert tuple(state[key] for key in ("eggs", "lasers", "emeralds", "millcarts", "floor")) == tuple(expected[key] for key in ("eggs", "lasers", "emeralds", "millcarts", "floor"))
        gestures.append({"turn": index + 1, "kind": move["kind"], "from": start, "to": end,
                         "fingerprint": state["fingerprint"], "checkpointSHA256": state["checkpointSHA256"]})
        if (route["seed"], index + 1) == (167839, 8):
            witnesses = {item["key"]: item for item in state["renderWitnesses"]}
            samples = [witnesses[key] for key in ("eggBeforeShell", "shellAcrossClearedEgg", "emergeAfterClearedEgg")]
            assert [(w["id"], w["targetEggId"], w["texture"]) for w in samples] == [
                (53, 53, "Egg_Intact"), (87, 53, "Turtle_Shell"), (87, 61, "Turtle_Retracting")]
            assert all(w["turn"] == 8 and w["sourceId"] == "turn_8_match_5" and abs(w["y"] - 3) < .02 for w in samples)
            assert all(a["frame"] < b["frame"] and a["phaseAge"] < b["phaseAge"] for a, b in zip(samples, samples[1:]))
            assert samples[0]["phaseAge"] < .30 and samples[1]["phaseAge"] >= .30 and samples[2]["phaseAge"] >= .465
            assert abs(samples[2]["x"]) < .02
            png = out / "RetryEggEndpointUnity.png"
            adb("pull", EXTERNAL + "/" + png.name, png)
            retry_egg_capture = {"image": png.name, "sha256": sha(png), "renderWitnesses": samples,
                                 "endpointPixels": egg_endpoint_pixels(png, state)}
        if index == 0 and capture_first:
            write(out / "FirstActionReport.json", state)
            first_capture = capture(out, "FirstAction", state)
        print(f"Seed {route['seed']} actual OS action {index + 1}/{len(route['actions'])}", flush=True)
    assert state["replayPassed"] and state["acceptedActions"] == len(gestures)
    assert state["modelStatus"] == "Won" and all(state[name] == 0 for name in ("eggs", "lasers", "emeralds", "millcarts", "floor"))
    suffix = str(route["seed"])
    write(out / ("OsActions_" + suffix + ".json"), gestures)
    write(out / ("ClearReport_" + suffix + ".json"), state)
    images = capture(out, "Clear_" + suffix, state, "ClearUnity.png")
    return state, {"seed": route["seed"], "actions": len(gestures), "movesLeft": state["moves"],
                   "renderWitnesses": state["renderWitnesses"], "gemFalls": state["gemFalls"],
                   "cartRolls": state["cartRolls"], "cartFalls": state["cartFalls"], "deliveredCarts": state["deliveredCarts"],
                   "turtlePowerContacts": state["turtlePowerContacts"], "rollsBelowTop": state["rollsBelowTop"],
                   "clearedEggs": state["clearedEggs"], "clearedLasers": state["clearedLasers"],
                   "clearedEmeralds": state["clearedEmeralds"], "clearedSoil": state["clearedSoil"],
                   "guardianHits": state["guardianHits"], "emeraldHits": state["emeraldHits"], "eggFalls": state["eggFalls"],
                   "powerActivations": state["powerActivations"], "powerObstacleHits": state["powerObstacleHits"],
                   "firstActionCapture": first_capture, "retryEggCapture": retry_egg_capture, "clearCapture": images}


@contextmanager
def record_route(out, run_id, seed):
    assert not adb("shell", "pidof", "screenrecord", check=False).strip()
    remote = f"/sdcard/Level60Route_{run_id}_{seed}.mp4"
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
    parser.add_argument("--build", default="Build060D")
    args = parser.parse_args()
    assert re.fullmatch(r"Build060[A-Za-z0-9]+", args.build)
    build = ROOT / "Verification/Campaign/Chapter2Draft/Level060DeviceReview/RenderFixReview/Android" / args.build
    out = build / "Device"
    out.mkdir(exist_ok=False)
    shutil.copy2(Path(__file__), out / "AsRun_Invoke-Level60Qa.py")
    identity = read(build / "ApkIdentity.json")
    definition_path = build / "FrozenNativeInputs/C02_L060.json"
    routes_path = build / "FrozenNativeInputs/CurrentReplays.json"
    definition, routes = read(definition_path), read(routes_path)
    seeds = [definition["tileSeed"], *definition["retryOpeningSeeds"]]
    cohort = [next(r for r in routes["runs"] if r["level"] == 60 and r["seed"] == seed) for seed in seeds]
    assert len(cohort) == len(routes["runs"]) == 3
    authored = cohort[0]
    native_path = build / "FrozenNativeInputs/Verification.json"
    native = read(native_path)
    assert native["status"] == "PASS_LEVEL60_TURTLE_NATIVE_MODEL"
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
        installed = install(identity, out)
        state = fresh(lambda r: r["manualFresh"], timeout=100, ignore_run=(old or {}).get("runId"))
        run_id = state["runId"]
        assert state["definitionSHA256"] == sha(definition_path) and state["routesSHA256"] == sha(routes_path)
        cells = check_opening(definition, state, authored["seed"], authored["actions"][0]["before"])
        write(out / "InitialOpeningReport.json", state)
        opening = capture(out, "Opening", state, "OpeningUnity.png")
        state, rejected = reject_controls(out, state, cells)
        outcomes, retry_captures, videos = [], [], []
        for index, route in enumerate(cohort):
            seed = route["seed"]
            if index:
                state = command(out, "retry60", state)
                assert state["retryPassed"] and state["status"] == "RETRY_LEVEL60_READY"
                check_opening(definition, state, seed, route["actions"][0]["before"])
                write(out / f"RetryReport_{seed}.json", state)
                retry_captures.append(capture(out, f"RetryOpening_{seed}", state, "RetryOpeningUnity.png"))
            with record_route(out, run_id, seed) as video:
                state, outcome = play(out, state, route, checkpoints[seed], capture_first=index == 0)
            outcomes.append(outcome)
            videos.append(video)

        final = command(out, "restart60", state)
        assert final["manualFresh"] and final["replayPassed"] and final["retryPassed"]
        check_opening(definition, final, authored["seed"], authored["actions"][0]["before"])
        write(out / "FinalManualReport.json", final)
        final_capture = capture(out, "FinalManualOpening", final, "FinalManualOpeningUnity.png")
        assert final["errors"] == final["exceptions"] == final["assertions"] == 0
        report = {"status": "PASS_LEVEL60_ANDROID_OS_ROUTE_AND_FINAL_OPENING", "runId": run_id,
                  "level": 60, "seeds": seeds, "actions": sum(r["actions"] for r in outcomes),
                  "checks": final["checks"], "auditedFrames": state["auditedFrames"],
                  "installed": installed, "rejectedInputs": rejected, "clears": outcomes,
                  "opening": opening, "retryOpenings": retry_captures,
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
