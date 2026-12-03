"""Install the isolated Level 69 APK and drive the entire route with Android input."""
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
REVISION = "level69-concealed-pumpkin-grass-mono-v1"
GOAL_FIELDS = {"pumpkin": "pumpkins", "violet": "grass"}
ROUTE_AUDITS = ("clearedPumpkins", "revealedPumpkins", "pumpkinHits", "pumpkinFalls",
                "pumpkinFallsAfterMatch", "pumpkinFallsAfterPower", "clearedGrass")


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
        return json.loads(adb("shell", "cat", EXTERNAL + "/Level69ADevice.json", timeout=8, check=False))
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
            if report["error"] or report["status"] == "FAIL_LEVEL69_ANDROID":
                raise RuntimeError(report["error"])
            if pred(report):
                return report
        time.sleep(.20)
    raise TimeoutError("Timed out waiting for a fresh Level 69 report")


def foreground():
    windows = adb("shell", "dumpsys", "window", "displays").decode()
    active = next((line.strip() for line in windows.splitlines()
                   if "mCurrentFocus=" in line and "=null" not in line), None)
    assert active and PACKAGE + "/" in active, active
    return active


def command(out, kind, previous):
    ident = uuid.uuid4().hex
    packet = out / (kind + "_" + ident + ".json")
    write(packet, {"id": ident, "command": kind})
    remote = EXTERNAL + "/Level69ACommand_" + ident + ".tmp"
    payload = base64.b64encode(packet.read_bytes()).decode("ascii")
    adb("shell", f"sh -c 'printf %s {payload} | base64 -d > {remote} && mv {remote} {EXTERNAL}/Level69ACommand.json'")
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
    pumpkin_pixels = {filename: pumpkin_hud_pixels(out / filename, report) for filename in images}
    return {"foreground": active, "images": images, "pumpkinHudPixels": pumpkin_pixels}


def pumpkin_hud_pixels(path, report):
    bounds = report["pumpkinHudBounds"]
    left, top, right, bottom = bounds
    assert 0 <= left < right <= report["width"] and 0 <= top < bottom <= report["height"]
    with Image.open(path) as image:
        rgb = image.convert("RGB").crop(bounds).tobytes()
    copper = sum(r >= 80 and r - g >= 25 and g - b >= 10 and r - b >= 48
                 for r, g, b in zip(rgb[::3], rgb[1::3], rgb[2::3]))
    total = len(rgb) // 3
    assert copper >= total * .06, "The live Pumpkin HUD slot has no visible copper artwork."
    return {"bounds": bounds, "copperPixels": copper, "sampledPixels": total}


def check_opening(definition, report, seed, fingerprint=None):
    assert report["level"] == 69 and report["seed"] == seed
    assert report["scriptingBackend"] == "Mono" and report["pointerBits"] == 32
    assert report["turn"] == 0 and report["moves"] == definition["movesProposal"]
    assert report["modelStatus"] == "Playing" and report["powerCount"] == len(definition["initialPowerUps"])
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
        family: report[field] for family, field in GOAL_FIELDS.items()}
    assert report["gemCount"] == len(authored_gems) == 0 and len(occupied) == len(mask)
    concealed = {(p["x"], p["y"]) for p in definition["concealedPumpkinCells"]}
    assert report["visiblePumpkins"] == 0 and report["concealedPumpkins"] == len(concealed)
    covers = {(p["x"], p["y"]): p["hp"] for p in definition["obstacles"]}
    assert {xy:p["hp"] for xy,p in cells.items() if p["family"] == "violet"} == covers
    assert concealed <= covers.keys()
    powers = {(p["x"], p["y"]): p["kind"] for p in definition["initialPowerUps"]}
    assert {xy:p["power"] for xy,p in cells.items() if p["family"] == "power"} == powers
    assert set(covers) | set(powers) == mask and not (set(covers) & set(powers))
    assert report["pumpkinGoalTexture"] == "Pumpkin_Intact" and report["grassGoalTexture"] and report["grassWorldTexture"]
    return cells

def point(report, x, y):
    row = report["rows"] - 1 - y
    px = round(report["boardFirstCellX"] + x * report["columnDX"] + row * report["rowDX"])
    py = round(report["boardFirstCellY"] + x * report["columnDY"] + row * report["rowDY"])
    assert 0 < px < report["width"] and 0 < py < report["height"], (x, y, px, py)
    return px, py


def reject_controls(out, state, cells):
    baseline = (state["turn"], state["moves"], state["fingerprint"], state["checkpointSHA256"])
    outside = (state["columns"] // 2, state["rows"])
    grass = next(xy for xy, piece in sorted(cells.items()) if piece["family"] == "violet")
    for cell, name in ((outside, "OutsideTap"), (grass, "GrassTap")):
        foreground()
        adb("shell", "input", "tap", *point(state, *cell))
        after = command(out, "status69", state)
        assert (after["turn"], after["moves"], after["fingerprint"], after["checkpointSHA256"]) == baseline
        assert after["rejectedAnimations"] == state["rejectedAnimations"]
        write(out / ("After" + name + ".json"), after)
        state = after
    return state, {"outsideBoardTap": outside, "blockedGrassTap": grass, "checkpointSHA256": baseline[-1]}


def install(identity, out, resume_installed=False, retry_normal_launch=False, after_startup_dialog=False):
    assert identity["versionCode"] == 39 and identity["package"] == PACKAGE and identity["signatureV2"]
    assert identity["architecture"] == "armeabi-v7a" and identity["scriptingBackend"] == "Mono"
    assert "armeabi-v7a" in adb("shell", "getprop", "ro.product.cpu.abilist32").decode().strip().split(",")
    apk = Path(identity["apk"])
    assert sha(apk) == identity["sha256"]
    launcher = identity["launcher"]
    assert re.fullmatch(r"[a-zA-Z0-9_.]+", launcher)
    if retry_normal_launch or after_startup_dialog:
        previous = out.parent / ("DeviceStartupDialogTimeout" if after_startup_dialog else "DeviceInitialNormalLaunchTimeout")
        failed = read(previous / "Failure.json")
        prior_identity = read(previous / "InstalledApkIdentity.json")
        assert "Timed out waiting for a fresh Level 69 report" in failed["error"]
        assert failed["currentReport"] is None and status() is None
        assert prior_identity["installedSHA256"] == identity["sha256"]
        assert prior_identity["graphicsLaunchOverride"] is None
        assert not (previous / "InitialOpeningReport.json").exists()
        if after_startup_dialog:
            assert "Application Not Responding: com.goodjobgames.matchvillains" in (
                previous / "BlockingSystemWindow.txt").read_text(encoding="utf-8-sig")
            windows = adb("shell", "dumpsys", "window", "windows").decode()
            assert "Application Not Responding: com.goodjobgames.matchvillains" not in windows
        adb("shell", "am", "force-stop", PACKAGE, timeout=60)
        installed = "Exact APK retained for an ordinary cold launch after an untouched startup timeout."
    elif resume_installed:
        failed = read(out.parent / "DeviceInitialReadTimeout/Failure.json")
        assert "sha256sum" in failed["error"] and "timed out" in failed["error"]
        assert not adb("shell", "pidof", PACKAGE, timeout=45, check=False).strip(), "Unexpected running app before cold recovery."
        installed = "Exact APK already installed before the recorded digest-read timeout."
    else:
        installed = adb("install", "-r", apk, timeout=180).decode().strip()
        assert "Success" in installed, installed
        adb("shell", "am", "force-stop", PACKAGE)
    installed_path = adb("shell", "pm", "path", PACKAGE).decode().strip().removeprefix("package:")
    assert re.fullmatch(r"/data/app/[A-Za-z0-9/_.=+~-]+/base\.apk", installed_path)
    try:
        digest = adb("shell", "sha256sum", installed_path, timeout=100).decode().split()[0]
    except subprocess.TimeoutExpired:
        print("Retrying the installed APK digest read. No game input has been sent.", flush=True)
        digest = adb("shell", "sha256sum", installed_path, timeout=120).decode().split()[0]
    assert digest == identity["sha256"]
    package = adb("shell", "dumpsys", "package", PACKAGE).decode()
    assert re.search(r"\bversionCode=39\b", package)
    assert f"versionName={identity['versionName']}" in package
    windows = adb("shell", "dumpsys", "window", "windows", timeout=30).decode()
    dialogs = [line.strip() for line in windows.splitlines() if "Application Not Responding:" in line]
    write(out / "AndroidPrelaunchWindowCheck.json", {"blockingDialogs": dialogs})
    assert not dialogs, dialogs
    launched = adb("shell", "am", "start", "-W", "-n", f"{PACKAGE}/{launcher}", timeout=90).decode().strip()
    launch_wait_expired = "Status: timeout" in launched
    assert "Status: ok" in launched or (launch_wait_expired and f"{PACKAGE}/{launcher}" in launched), launched
    assert "(has extras)" not in launched, launched
    receipt = {"status": "PASS_INSTALLED_LEVEL69_APK_IDENTITY", "package": PACKAGE, "versionCode": 39,
               "serial": SERIAL, "architecture": identity["architecture"], "scriptingBackend": identity["scriptingBackend"], "versionName": identity["versionName"], "installedPath": installed_path,
               "installedSHA256": digest, "apk": str(apk),
               "adbInstall": installed, "adbLaunch": launched, "launchWaitExpired": launch_wait_expired,
               "graphicsLaunchOverride": None, "resumedAfterDigestTimeout": resume_installed,
               "retriedUntouchedNormalLaunch": retry_normal_launch or after_startup_dialog,
               "recoveredBlockingSystemDialog": after_startup_dialog,
               "androidVersion": adb("shell", "getprop", "ro.build.version.release").decode().strip(),
               "runtimeSdk": adb("shell", "getprop", "ro.build.version.sdk").decode().strip()}
    write(out / "InstalledApkIdentity.json", receipt)
    return receipt


def play(out, state, route, checkpoint_rows, capture_first=False):
    run_id = state["runId"]
    state = command(out, "begin69", state)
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
                      r["status"] in ("WAITING_OS_GESTURE", "CLEARED_LEVEL69"), timeout=65)
        assert state["fingerprint"] == move["after"] and state["moves"] == route["budget"] - index - 1
        expected = checkpoint_rows[index]
        assert state["checkpointSHA256"] == expected["checkpointSHA256"], "Native and live settled checkpoints differ"
        assert all(state[field] == expected[field] for field in GOAL_FIELDS.values())
        gestures.append({"turn": index + 1, "kind": move["kind"], "from": start, "to": end,
                         "fingerprint": state["fingerprint"], "checkpointSHA256": state["checkpointSHA256"]})
        if index == 0 and capture_first:
            write(out / "FirstActionReport.json", state)
            first_capture = capture(out, "FirstAction", state)
        print(f"Seed {route['seed']} actual OS action {index + 1}/{len(route['actions'])}", flush=True)
    assert state["replayPassed"] and state["acceptedActions"] == len(gestures)
    assert state["modelStatus"] == "Won" and all(state[field] == 0 for field in GOAL_FIELDS.values())
    suffix = str(route["seed"])
    write(out / ("OsActions_" + suffix + ".json"), gestures)
    write(out / ("ClearReport_" + suffix + ".json"), state)
    images = capture(out, "Clear_" + suffix, state, "ClearUnity.png")
    reveal = next(w for w in state["renderWitnesses"] if w["key"] == "revealedPumpkin")
    name = f"PumpkinReveal_{suffix}.png"
    assert reveal["png"] == name and reveal["texture"] == "Pumpkin_Intact" and reveal["id"] > 0
    frame = out / name
    adb("pull", EXTERNAL + "/" + name, frame)
    assert Image.open(frame).size == (state["width"], state["height"])
    return state, {"seed": route["seed"], "actions": len(gestures), "movesLeft": state["moves"],
                   "renderWitnesses": state["renderWitnesses"], **{key: state[key] for key in ROUTE_AUDITS},
                   "firstActionCapture": first_capture, "clearCapture": images,
                   "revealCapture": {"path": name, "sha256": sha(frame), "witness": reveal}}


@contextmanager
def record_route(out, run_id, seed):
    assert not adb("shell", "pidof", "screenrecord", check=False).strip()
    remote = f"/sdcard/Level69Route_{run_id}_{seed}.mp4"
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
    recovery = parser.add_mutually_exclusive_group()
    recovery.add_argument("--resume-installed", action="store_true")
    recovery.add_argument("--retry-normal-launch", action="store_true")
    recovery.add_argument("--after-startup-dialog", action="store_true")
    parser.add_argument("--build", choices=("Build069A",), default="Build069A")
    args = parser.parse_args()
    build = ROOT / "Verification/Campaign/Chapter2Draft/Level069DeviceReview/Android" / args.build
    out = build / "Device"
    out.mkdir(exist_ok=False)
    shutil.copy2(Path(__file__), out / "AsRun_Invoke-Level69Qa.py")
    identity = read(build / "ApkIdentity.json")
    assert identity["versionCode"] == 39
    definition_path = build / "FrozenNativeInputs/C02_L069.json"
    routes_path = build / "FrozenNativeInputs/CurrentReplays.json"
    definition, routes = read(definition_path), read(routes_path)
    seeds = [definition["tileSeed"], *definition["retryOpeningSeeds"]]
    cohort = [next(r for r in routes["runs"] if r["level"] == 69 and r["seed"] == seed) for seed in seeds]
    assert len(cohort) == len(routes["runs"]) == 3
    authored = cohort[0]
    native_path = build / "FrozenNativeInputs/Verification.json"
    native = read(native_path)
    assert native["status"] == "PASS_LEVEL69_NATIVE_MODEL"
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
        installed = install(identity, out, args.resume_installed, args.retry_normal_launch, args.after_startup_dialog)
        state = fresh(lambda r: r["manualFresh"], timeout=135 if args.retry_normal_launch or args.after_startup_dialog else 100,
                      ignore_run=(old or {}).get("runId"))
        run_id = state["runId"]
        assert state["definitionSHA256"] == sha(definition_path) and state["routesSHA256"] == sha(routes_path)
        cells = check_opening(definition, state, authored["seed"], authored["actions"][0]["before"])
        write(out / "InitialOpeningReport.json", state)
        opening = capture(out, "Opening", state, "OpeningUnity.png")
        pid = adb("shell", "pidof", PACKAGE).decode().strip()
        assert pid.isdecimal()
        graphics_log = adb("logcat", "-d", "--pid=" + pid, "-v", "threadtime", timeout=30)
        (out / "OpeningGraphicsLogcat.txt").write_bytes(graphics_log)
        assert re.search(rb"Unity\s+:.*(?:OpenGL ES|GLES:)", graphics_log), "Unity did not confirm the OpenGL ES backend."
        assert not re.search(rb"Unity\s+:.*Vulkan API version \d", graphics_log), "Unity still selected Vulkan."
        state, rejected = reject_controls(out, state, cells)
        check_opening(definition, state, authored["seed"], authored["actions"][0]["before"])
        outcomes, retry_captures, videos = [], [], []
        for index, route in enumerate(cohort):
            seed = route["seed"]
            if index:
                state = command(out, "retry69", state)
                assert state["retryPassed"] and state["status"] == "RETRY_LEVEL69_READY"
                check_opening(definition, state, seed, route["actions"][0]["before"])
                write(out / f"RetryReport_{seed}.json", state)
                retry_captures.append(capture(out, f"RetryOpening_{seed}", state, "RetryOpeningUnity.png"))
            with record_route(out, run_id, seed) as video:
                state, outcome = play(out, state, route, checkpoints[seed], capture_first=index == 0)
            outcomes.append(outcome)
            videos.append(video)

        final = command(out, "restart69", state)
        assert final["manualFresh"] and final["replayPassed"] and final["retryPassed"]
        check_opening(definition, final, authored["seed"], authored["actions"][0]["before"])
        write(out / "FinalManualReport.json", final)
        final_capture = capture(out, "FinalManualOpening", final, "FinalManualOpeningUnity.png")
        assert final["errors"] == final["exceptions"] == final["assertions"] == 0
        report = {"status": "PASS_LEVEL69_ANDROID_OS_ROUTE_AND_FINAL_OPENING", "runId": run_id,
                  "level": 69, "seeds": seeds, "actions": sum(r["actions"] for r in outcomes),
                  "checks": final["checks"], "auditedFrames": state["auditedFrames"],
                  "installed": installed, "rejectedInputs": rejected, "clears": outcomes,
                  "opening": opening, "openingMoves": definition["movesProposal"],
                  "openingGoals": {GOAL_FIELDS[goal["family"]]: goal["count"] for goal in definition["goals"]},
                  "retryOpenings": retry_captures,
                  "finalManualOpening": final_capture, "finalFingerprint": final["fingerprint"],
                  "actualNativeFullCheckpointComparisons": sum(map(len, checkpoints.values())), "nativeReportSHA256": sha(native_path),
                  "videos": videos}
        pid = adb("shell", "pidof", PACKAGE).decode().strip()
        assert pid.isdecimal(), "The verified GameplayScreen process exited."
        log = adb("logcat", "-d", "--pid=" + pid, "-v", "threadtime", timeout=30)
        (out / "ApplicationLogcat.txt").write_bytes(log)
        assert not re.search(rb"FATAL EXCEPTION|Fatal signal", log, re.I), "Android reported a fatal application fault."
        report["openingGraphicsLogcatSHA256"] = sha(out / "OpeningGraphicsLogcat.txt")
        report["applicationLogcatSHA256"] = sha(out / "ApplicationLogcat.txt")
        write(out / "Assessment.json", report)
        print(json.dumps(report, indent=2))
    except Exception as error:
        write(out / "Failure.json", {"error": str(error), "currentReport": status()})
        raise


if __name__ == "__main__":
    main()
