"""Install the isolated Level 59 APK and drive the entire route with Android input."""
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
REVISION = "level59-render-fix-v1"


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
        return json.loads(adb("shell", "cat", EXTERNAL + "/Level59CDevice.json", check=False))
    except (json.JSONDecodeError, UnicodeDecodeError):
        return None


def fresh(pred, timeout=90, ignore_run=None):
    deadline = time.monotonic() + timeout
    while time.monotonic() < deadline:
        report = status()
        if report and report.get("revision") == REVISION and report.get("runId") != ignore_run:
            if report["error"] or report["status"] == "FAIL_LEVEL59_ANDROID":
                raise RuntimeError(report["error"])
            if pred(report):
                return report
        time.sleep(.20)
    raise TimeoutError("Timed out waiting for a fresh Level 59 report")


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
    remote = EXTERNAL + "/Level59Command_" + ident + ".tmp"
    payload = base64.b64encode(packet.read_bytes()).decode("ascii")
    adb("shell", f"sh -c 'printf %s {payload} | base64 -d > {remote} && mv {remote} {EXTERNAL}/Level59CCommand.json'")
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
    assert report["level"] == 59 and report["seed"] == seed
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
    expected = {"ghost": report["ghosts"], "violet": report["violets"], "millcart": report["millcarts"]}
    assert {g["family"]: g["count"] for g in definition["goals"]} == expected
    obstacles = {(p["x"], p["y"]): (p["family"], p["hp"]) for p in definition["obstacles"]}
    actual = {xy: (p["family"], p["hp"]) for xy, p in cells.items() if p["family"] != "gem"}
    assert actual == obstacles and len(occupied) == len(mask)
    assert report["gemCount"] == len(authored_gems)
    assert report["ghostBoxes"] == sum(family == "ghostbox" for family, hp in obstacles.values())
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


def reject_controls(out, state, cells):
    baseline = (state["turn"], state["moves"], state["fingerprint"], state["checkpointSHA256"])
    start, end = no_match_swap(cells)
    foreground()
    adb("shell", "input", "swipe", *point(state, *start), *point(state, *end), 230)
    after_swap = command(out, "status59", state)
    assert (after_swap["turn"], after_swap["moves"], after_swap["fingerprint"], after_swap["checkpointSHA256"]) == baseline
    assert after_swap["rejectedAnimations"] == state["rejectedAnimations"] + 1
    write(out / "AfterRejectedSwap.json", after_swap)
    return after_swap, {"rejectedGemSwap": [start, end], "checkpointSHA256": baseline[-1]}

def install(identity, out):
    assert identity["versionCode"] == 24 and identity["package"] == PACKAGE and identity["signatureV2"]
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
    assert re.search(r"\bversionCode=24\b", package)
    receipt = {"status": "PASS_INSTALLED_LEVEL59_APK_IDENTITY", "package": PACKAGE, "versionCode": 24,
               "serial": SERIAL, "installedPath": installed_path, "installedSHA256": digest, "apk": str(apk),
               "adbInstall": installed.strip(), "adbLaunch": launched.strip(),
               "androidVersion": adb("shell", "getprop", "ro.build.version.release").decode().strip(),
               "runtimeSdk": adb("shell", "getprop", "ro.build.version.sdk").decode().strip()}
    write(out / "InstalledApkIdentity.json", receipt)
    return receipt


def emergence_palette(image, point_x, point_y, radius):
    assert 0 <= point_x-radius < point_x+radius < image.width
    assert 0 <= point_y-radius < point_y+radius < image.height
    roi = image.convert("RGB").crop((point_x-radius, point_y-radius, point_x+radius+1, point_y+radius+1))
    colors = list(roi.getdata())
    amber = sum(r >= 95 and r > g * 1.16 and g > b * 1.25 for r, g, b in colors)
    teal = sum(g >= 42 and b >= 38 and g <= 167 and b <= 178 and g > r * 1.25 and b > r * 1.22 and b >= g * .70
               for r, g, b in colors)
    return {"area": len(colors), "amberPixels": amber, "tealPixels": teal}


def check_emergence(out, state):
    witness = state["emergence"]
    assert (witness["seed"], witness["turn"], witness["actorId"], witness["sourceId"]) == (
        67723, 4, 63, "turn_4_match_4")
    assert (witness["row"], witness["fromX"], witness["toX"], witness["texture"]) == (
        6, 5, 8, "Turtle_Retracting")
    assert witness["frame"] > 0
    file = out / "TurtleEmergenceUnity.png"
    adb("pull", EXTERNAL + "/" + file.name, file)
    with Image.open(file) as pixels:
        assert pixels.size == (witness["width"], witness["height"]) == (state["width"], state["height"])
        counts = emergence_palette(pixels, witness["pixelX"], witness["pixelY"], witness["radius"])
    result = {**witness, **counts, "path": file.name, "sha256": sha(file)}
    write(out / "TurtleEmergencePixelAudit.json", result)
    threshold = max(25, counts["area"] // 120)
    assert counts["amberPixels"] >= threshold and counts["tealPixels"] >= threshold, (
        "Live emerge frame lacks visible Turtle art in the exact cell; grass may obscure it", counts, threshold)
    return result


def play(out, state, route, checkpoint_rows, capture_first=False):
    run_id = state["runId"]
    state = command(out, "begin59", state)
    gestures = []
    first_capture = None
    emergence = None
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
                      r["status"] in ("WAITING_OS_GESTURE", "CLEARED_LEVEL59"), timeout=35)
        assert state["fingerprint"] == move["after"] and state["moves"] == route["budget"] - index - 1
        expected = checkpoint_rows[index]
        assert state["checkpointSHA256"] == expected["checkpointSHA256"], "Native and live settled checkpoints differ"
        assert tuple(state[key] for key in ("ghosts", "violets", "millcarts")) == tuple(expected[key] for key in ("ghosts", "violets", "millcarts"))
        gestures.append({"turn": index + 1, "kind": move["kind"], "from": start, "to": end,
                         "fingerprint": state["fingerprint"], "checkpointSHA256": state["checkpointSHA256"]})
        if route["seed"] == 67723 and index == 3:
            emergence = check_emergence(out, state)
        if index == 0 and capture_first:
            write(out / "FirstActionReport.json", state)
            first_capture = capture(out, "FirstAction", state)
        print(f"Seed {route['seed']} actual OS action {index + 1}/{len(route['actions'])}", flush=True)
    assert state["replayPassed"] and state["acceptedActions"] == len(gestures)
    assert state["modelStatus"] == "Won" and state["ghosts"] == state["violets"] == state["millcarts"] == 0
    suffix = str(route["seed"])
    write(out / ("OsActions_" + suffix + ".json"), gestures)
    write(out / ("ClearReport_" + suffix + ".json"), state)
    images = capture(out, "Clear_" + suffix, state, "ClearUnity.png")
    return state, {"seed": route["seed"], "actions": len(gestures), "movesLeft": state["moves"],
                   "renderWitnesses": state["renderWitnesses"], "gemFalls": state["gemFalls"],
                   "cartRolls": state["cartRolls"], "cartFalls": state["cartFalls"], "deliveredCarts": state["deliveredCarts"],
                   "turtlePowerContacts": state["turtlePowerContacts"], "rollsBelowTop": state["rollsBelowTop"],
                   "releasedGhosts": state["releasedGhosts"], "clearedViolets": state["clearedViolets"],
                   "powerActivations": state["powerActivations"], "powerObstacleHits": state["powerObstacleHits"],
                   "firstActionCapture": first_capture, "clearCapture": images, "emergencePixelAudit": emergence}


@contextmanager
def record_route(out, run_id, seed):
    assert not adb("shell", "pidof", "screenrecord", check=False).strip()
    remote = f"/sdcard/Level59Route_{run_id}_{seed}.mp4"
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
    parser.add_argument("--build", default="Build059C")
    args = parser.parse_args()
    assert re.fullmatch(r"Build059[A-Za-z0-9]+", args.build)
    build = ROOT / "Verification/Campaign/Chapter2Draft/Level059DeviceReview/RenderFixReview/Android" / args.build
    out = build / "Device"
    out.mkdir(exist_ok=False)
    shutil.copy2(Path(__file__), out / "AsRun_Invoke-Level59Qa.py")
    identity = read(build / "ApkIdentity.json")
    definition_path = build / "FrozenNativeInputs/C02_L059.json"
    routes_path = build / "FrozenNativeInputs/CurrentReplays.json"
    definition, routes = read(definition_path), read(routes_path)
    seeds = [definition["tileSeed"], *definition["retryOpeningSeeds"]]
    cohort = [next(r for r in routes["runs"] if r["level"] == 59 and r["seed"] == seed) for seed in seeds]
    assert len(cohort) == len(routes["runs"]) == 3
    authored = cohort[0]
    native_path = build / "FrozenNativeInputs/Verification.json"
    native = read(native_path)
    assert native["status"] == "PASS_LEVEL59_RENDER_FIX_NATIVE_MODEL"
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
                state = command(out, "retry59", state)
                assert state["retryPassed"] and state["status"] == "RETRY_LEVEL59_READY"
                check_opening(definition, state, seed, route["actions"][0]["before"])
                write(out / f"RetryReport_{seed}.json", state)
                retry_captures.append(capture(out, f"RetryOpening_{seed}", state, "RetryOpeningUnity.png"))
            with record_route(out, run_id, seed) as video:
                state, outcome = play(out, state, route, checkpoints[seed], capture_first=index == 0)
            outcomes.append(outcome)
            videos.append(video)

        final = command(out, "restart59", state)
        assert final["manualFresh"] and final["replayPassed"] and final["retryPassed"]
        check_opening(definition, final, authored["seed"], authored["actions"][0]["before"])
        write(out / "FinalManualReport.json", final)
        final_capture = capture(out, "FinalManualOpening", final, "FinalManualOpeningUnity.png")
        assert final["errors"] == final["exceptions"] == final["assertions"] == 0
        report = {"status": "PASS_LEVEL59_ANDROID_OS_ROUTE_AND_FINAL_OPENING", "runId": run_id,
                  "level": 59, "seeds": seeds, "actions": sum(r["actions"] for r in outcomes),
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
