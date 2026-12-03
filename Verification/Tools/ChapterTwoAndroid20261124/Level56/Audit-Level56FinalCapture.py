"""Capture the already-reset GameplayScreen; never sends input or resets."""
import datetime
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import uuid
from PIL import Image

root = Path(__file__).resolve().parents[4]
out = root / "Verification/Campaign/Chapter2Reference/Level56Review/Device/Build056E/FinalManual"
report_path = out / "ChapterTwoAndroid.json"
report = json.loads(report_path.read_text(encoding="utf-8-sig"))
expected = dict(currentLevel=56, turn=0, moves=26, emeralds=8, violets=26,
                floor=74, coveredFloor=6, worldEmeraldRoots=8,
                emeraldMemberCells=44, sleevedEmeraldRoots=8,
                sleeveLayersRemaining=16, flowerCells=26, grassCells=0,
                regulars=10, powers=0)
for key, value in expected.items():
    assert report[key] == value, (key, report[key], value)
assert report["manualFresh"] and report["commandState"] == "DONE"
assert report["fingerprint"] == "1a9841cb389abf00"
assert report["signatureValidationMode"] == "ANDROID_REVIEWED_EXACT"
for key in ("errors", "exceptions", "assertionFailures", "materialFaults", "boundsFaults"):
    assert report[key] == 0, key

def adb(*args):
    return subprocess.run(["E:/AndroidDev/Sdk/platform-tools/adb.exe", "-s",
                           "emulator-5554", *args], capture_output=True,
                          check=True, timeout=20).stdout

windows = adb("shell", "dumpsys", "window", "windows").decode("utf-8")
focus = next((line.strip() for line in windows.splitlines()
              if "mCurrentFocus=" in line and "=null" not in line), None)
if focus is None:
    activities = adb("shell", "dumpsys", "activity", "activities").decode("utf-8")
    focus = next((line.strip() for line in activities.splitlines()
                  if "topResumedActivity=" in line or "mResumedActivity:" in line), None)
assert focus and "com.hotr.chaptertwo20261123/" in focus, focus
original = out / "FinalManualOpening.png"
assert original.is_file() and original.name in report["screenshots"]
assert not (out / "OpeningOs.png").exists(), "Preserve an existing OS capture"
shutil.copy2(original, out / "OpeningUnity.png")
remote = "/sdcard/Level56FinalOpening_" + uuid.uuid4().hex + ".png"
adb("shell", "screencap", "-p", remote)
adb("pull", remote, str(out / "OpeningOs.png"))
assert Image.open(out / "OpeningOs.png").size == (900, 1600)

def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()

helper = root / "Verification/Tools/ChapterTwoAndroid20261124/Level56/Invoke-Level56Qa.ps1"
identity_path = out.parent / "IndependentOs/InstalledApkIdentity.json"
identity = json.loads(identity_path.read_text(encoding="utf-8"))
shutil.copy2(helper, out / "AsRun_Invoke-Level56Qa.ps1")
shutil.copy2(Path(__file__), out / "AsRun_Audit-Level56FinalCapture.py")
receipt = dict(
    status="PASS_FINAL_MANUAL_LEVEL56_OPENING",
    utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),
    scope="Separate Restart, then actual Unity and Android OS captures. No gestures after reset. QA counters are cumulative, not fresh-attempt actions.",
    build="Build056E", versionCode=17, package=report["package"],
    runId=report["runId"], commandId=report["commandId"],
    opening=(out / "OpeningOs.png").relative_to(root).as_posix(),
    openingSHA256=sha(out / "OpeningOs.png"),
    openingCaptureKind="adb shell screencap -p / adb pull",
    openingUnity=(out / "OpeningUnity.png").relative_to(root).as_posix(),
    openingUnitySHA256=sha(out / "OpeningUnity.png"),
    unityCaptureKind="Unity ScreenCapture issued by ManualReady after separate Restart",
    originalUnityCapture=original.name,
    unityCaptureCopiedByteExactly=sha(original) == sha(out / "OpeningUnity.png"),
    foreground=focus, report=report_path.relative_to(root).as_posix(),
    reportSHA256=sha(report_path),
    executedHelper=helper.relative_to(root).as_posix(), executedHelperSHA256=sha(helper),
    captureHelper=Path(__file__).relative_to(root).as_posix(), captureHelperSHA256=sha(Path(__file__)),
    installedIdentitySHA256=sha(identity_path), installedApkSHA256=identity["installedSHA256"],
    fingerprint=report["fingerprint"], manualFresh=report["manualFresh"],
    mainActionsCumulative=report["mainActions"], fixtureActionsCumulative=report["fixtureActions"],
    fullTurnSweepBridgesCumulative=report["fullTurnSweepBridgeValidated"], **expected)
(out / "Receipt.json").write_text(json.dumps(receipt, indent=2) + "\n", encoding="utf-8")
print(json.dumps({key: receipt[key] for key in ("status", "openingSHA256", "openingUnitySHA256")}))
