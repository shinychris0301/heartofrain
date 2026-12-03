"""Verify an ordinary fresh start of the exact APK after the live route cohort."""
import importlib.util
import re
import shutil
from pathlib import Path


HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("level72qa", HERE / "Invoke-Level72Qa.py")
qa = importlib.util.module_from_spec(spec)
spec.loader.exec_module(qa)


def main():
    build = qa.ROOT / "Verification/Campaign/Chapter2Draft/Level072DeviceReview/ClusteredPlacementReview/SyrupFinishReview/Android/Build072C"
    device = build / "Device"
    proof = device / "ColdRestartAfterReplay.json"
    if proof.exists():
        raise FileExistsError(proof)
    assessment = qa.read(device / "Assessment.json")
    identity = qa.read(build / "ApkIdentity.json")
    definition = qa.read(build / "FrozenNativeInputs/C02_L072.json")
    previous = qa.status()
    assert previous["manualFresh"] and previous["runId"] == assessment["runId"]
    assert previous["fingerprint"] == assessment["finalFingerprint"]
    assert identity["sha256"] == assessment["installed"]["installedSHA256"] == qa.sha(Path(identity["apk"]))
    old_pid = qa.adb("shell", "pidof", qa.PACKAGE).decode().strip()
    assert old_pid.isdecimal()
    assert re.fullmatch(r"[a-zA-Z0-9_.]+", identity["launcher"])
    shutil.copy2(Path(__file__), device / "AsRun_Verify-Level72FreshColdStart.py")
    launch = qa.adb("shell", "am", "start", "-S", "-W", "-n",
                    f"{qa.PACKAGE}/{identity['launcher']}", timeout=100).decode()
    (device / "ColdStartLaunch.txt").write_text(launch, encoding="utf-8")
    assert "(has extras)" not in launch and "LaunchState: COLD" in launch and "Status: ok" in launch, launch
    fresh = qa.fresh(lambda report: report["manualFresh"], ignore_run=previous["runId"], timeout=100)
    new_pid = qa.adb("shell", "pidof", qa.PACKAGE).decode().strip()
    assert new_pid.isdecimal() and old_pid != new_pid
    qa.check_opening(definition, fresh, definition["tileSeed"], assessment["finalFingerprint"])
    assert fresh["errors"] == fresh["exceptions"] == fresh["assertions"] == 0
    assert fresh["definitionSHA256"] == qa.sha(build / "FrozenNativeInputs/C02_L072.json")
    assert fresh["routesSHA256"] == qa.sha(build / "FrozenNativeInputs/CurrentReplays.json")
    assert fresh["checkpointSHA256"] == previous["checkpointSHA256"]
    graphics_log = qa.adb("logcat", "-d", "--pid=" + new_pid, "-v", "threadtime", timeout=30)
    assert re.search(rb"Unity\s+:.*(?:OpenGL ES|GLES:)", graphics_log)
    assert not re.search(rb"Unity\s+:.*Vulkan API version \d|FATAL EXCEPTION|Fatal signal", graphics_log)
    (device / "ColdStartGraphicsLogcat.txt").write_bytes(graphics_log)
    capture = qa.capture(device, "ColdStart", fresh, "OpeningUnity.png")
    qa.write(device / "ColdStartFreshReport.json", fresh)
    qa.write(proof, {"status": "PASS_LEVEL72_ORDINARY_COLD_RESTART",
                     "apkSHA256": identity["sha256"], "previousPid": int(old_pid), "pid": int(new_pid),
                     "previousRunId": previous["runId"], "runId": fresh["runId"],
                     "checkpointSHA256": fresh["checkpointSHA256"], "capture": capture,
                     "launchSHA256": qa.sha(device / "ColdStartLaunch.txt"),
                     "graphicsLogcatSHA256": qa.sha(device / "ColdStartGraphicsLogcat.txt")})
    print(f"Confirmed untouched Level 72 cold startup in new PID {new_pid}.")


if __name__ == "__main__":
    main()
