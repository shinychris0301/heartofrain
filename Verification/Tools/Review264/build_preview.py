"""Build the isolated candidate Android test APK with existing protected signing.

The test scene contains no shop or ad entry points and is not a release build.
Project, Gradle, temporary, log and APK files stay on E:.
"""

from __future__ import annotations

import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "Release/Signing"))
import manage_release_signing as signing  # noqa: E402

PROJECT = ROOT / ".verification-cache/Review264/Candidate/Game"
OUTPUT = ROOT / ".verification-cache/Review264"
CONFIG = OUTPUT / "direct-live-304.preview.json"
APK = OUTPUT / "CandidateGameplay304.apk"
EDITOR = Path(r"E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Unity.exe")
JDK = Path(r"E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK")
GRADLE = Path(r"E:\HOTR_FontGradleCache")
TEMP = Path(r"E:\HOTR_BuildTemp\Review264")
CERT = "7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d"


def main() -> None:
    for path in (ROOT, PROJECT, OUTPUT, CONFIG, APK, EDITOR, JDK, GRADLE, TEMP):
        if path.drive.upper() != "E:":
            raise RuntimeError("All project and generated paths must be on E:")
    scene = PROJECT / "Assets/HeartOfTheRain/Verification/Review264/CandidateDevice264.unity"
    if not scene.is_file() or not EDITOR.is_file() or not CONFIG.is_file() or APK.exists():
        raise RuntimeError("Candidate scene, Unity input, configuration or fresh APK path is invalid")
    config = json.loads(CONFIG.read_text(encoding="utf-8"))
    if config["versionCode"] != 304 or config["packageName"] != "com.heartoftherain.game":
        raise RuntimeError("Unexpected internal preview metadata")
    burst = json.loads((PROJECT / "ProjectSettings/BurstAotSettings_Android.json").read_text(encoding="utf-8"))
    if burst["MonoBehaviour"]["EnableBurstCompilation"] is not False:
        raise RuntimeError("Isolated preview Burst workaround is missing")
    private = Path(os.environ["LOCALAPPDATA"]) / "HeartOfTheRain/ReleaseSigning/RuStore"
    password = signing.local_password(private)
    if signing.verify(private, JDK, password)["sha256"] != CERT:
        raise RuntimeError("Release signing identity differs")
    OUTPUT.mkdir(parents=True, exist_ok=True)
    TEMP.mkdir(parents=True, exist_ok=True)
    environment = os.environ.copy()
    environment.update({
        "HOTR_RELEASE_SIGNING_PASSWORD": password,
        "HOTR_RELEASE_KEYSTORE": str(private / "heartoftherain-release.keystore"),
        "HOTR_RUSTORE_RELEASE_CONFIG": str(CONFIG),
        "HOTR_DIRECT137_VERSION": "0.9.137-preview2",
        "HOTR_DIRECT137_APK": str(APK),
        "HOTR_DIRECT137_OUT": str(OUTPUT),
        "HOTR_BUILD_CHANNEL": "direct_live",
        "GRADLE_USER_HOME": str(GRADLE),
        "JAVA_HOME": str(JDK),
        "TEMP": str(TEMP), "TMP": str(TEMP), "TMPDIR": str(TEMP),
        "UPM_CACHE_ROOT": str(TEMP / "UPM"),
    })
    password = None
    print("Building isolated Android candidate preview on E:.", flush=True)
    try:
        result = subprocess.run([
            str(EDITOR), "-batchmode", "-nographics", "-projectPath", str(PROJECT),
            "-buildTarget", "Android", "-executeMethod",
            "HeartOfTheRain.App.RuStore.Editor.DirectSandboxBuild137.Run",
        "-logFile", str(OUTPUT / "Unity6Candidate304.log"),
        ], env=environment, check=False)
    finally:
        environment.pop("HOTR_RELEASE_SIGNING_PASSWORD", None)
    if result.returncode:
        raise RuntimeError("Unity candidate Android build failed")
    receipt = json.loads((OUTPUT / "Native.json").read_text(encoding="utf-8"))
    digest = hashlib.sha256(APK.read_bytes()).hexdigest()
    if (receipt["status"] != "PASS_DIRECT_LIVE293" or receipt["versionCode"] != 304
            or receipt["errors"] or receipt["warnings"] or receipt["apkSha256"] != digest):
        raise RuntimeError("Native build receipt or APK hash differs")
    print(f"PASS isolated candidate APK: {APK}; SHA-256 {digest}")


if __name__ == "__main__":
    try:
        main()
    except Exception as exc:
        print(f"Candidate build stopped: {type(exc).__name__}: {exc}", file=sys.stderr)
        raise SystemExit(1)
