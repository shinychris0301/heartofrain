"""Build a signed internal Android preview using the existing DPAPI custody.

All project, temporary, Gradle, log and APK paths are on E:. No password is
printed, written to a file, or passed on a command line. This does not publish.
"""

from __future__ import annotations

import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "Release" / "Signing"))
import manage_release_signing as signing  # noqa: E402

PROJECT = ROOT / ".verification-cache/Review248/Candidate/Game"
CONFIG = ROOT / ".verification-cache/MatchExact251/direct-live-302.preview.json"
OUTPUT = ROOT / ".verification-cache/MatchExact251"
APK = OUTPUT / "HeartOfTheRain_GameplayPreview302.apk"
EDITOR = Path(r"E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Unity.exe")
JDK = Path(r"E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK")
GRADLE = Path(r"E:\HOTR_FontGradleCache")
TEMP = Path(r"E:\HOTR_BuildTemp\MatchExact251")
CERT = "7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d"


def main() -> int:
    for path in (ROOT, PROJECT, CONFIG, OUTPUT, APK, EDITOR, JDK, GRADLE, TEMP):
        if path.drive.upper() != "E:":
            raise RuntimeError("Build workspace must stay on E:")
    if not PROJECT.is_dir() or not EDITOR.is_file() or not CONFIG.is_file() or APK.exists():
        raise RuntimeError("Missing input or existing APK")
    level = PROJECT / "Assets/HeartOfTheRain/M47/Data/Levels/C01_L003.json"
    if hashlib.sha256(level.read_bytes()).hexdigest() != "32664cae440b264d4821bf011c822c56d59c6bf4682d81efd71af9d4c8663408":
        raise RuntimeError("Unexpected Level 3 source")
    config = json.loads(CONFIG.read_text(encoding="utf-8"))
    if config["versionCode"] != 302 or config["environment"] != "production":
        raise RuntimeError("Unexpected build configuration")
    private = Path(os.environ["LOCALAPPDATA"]) / "HeartOfTheRain/ReleaseSigning/RuStore"
    password = signing.local_password(private)
    if signing.verify(private, JDK, password)["sha256"] != CERT:
        raise RuntimeError("Release certificate differs")
    OUTPUT.mkdir(parents=True, exist_ok=True)
    TEMP.mkdir(parents=True, exist_ok=True)
    env = os.environ.copy()
    env.update({
        "HOTR_RELEASE_SIGNING_PASSWORD": password,
        "HOTR_RELEASE_KEYSTORE": str(private / "heartoftherain-release.keystore"),
        "HOTR_RUSTORE_RELEASE_CONFIG": str(CONFIG),
        "HOTR_DIRECT137_VERSION": "0.9.136",
        "HOTR_DIRECT137_APK": str(APK),
        "HOTR_DIRECT137_OUT": str(OUTPUT),
        "HOTR_BUILD_CHANNEL": "direct_live",
        "GRADLE_USER_HOME": str(GRADLE),
        "JAVA_HOME": str(JDK),
        "TEMP": str(TEMP), "TMP": str(TEMP), "TMPDIR": str(TEMP),
    })
    password = None
    print("Verified original signing certificate; building internal preview on E:.", flush=True)
    try:
        result = subprocess.run([
            str(EDITOR), "-batchmode", "-nographics", "-projectPath", str(PROJECT),
            "-buildTarget", "Android", "-executeMethod",
            "HeartOfTheRain.App.RuStore.Editor.DirectSandboxBuild137.Run",
            "-logFile", str(OUTPUT / "Unity6Preview302.log"),
        ], env=env, check=False)
    finally:
        env.pop("HOTR_RELEASE_SIGNING_PASSWORD", None)
    if result.returncode:
        raise RuntimeError("Unity Android build failed")
    receipt = json.loads((OUTPUT / "Native.json").read_text(encoding="utf-8"))
    if (receipt["status"] != "PASS_DIRECT_LIVE293" or receipt["versionCode"] != 302
            or receipt["version"] != "0.9.136" or receipt["errors"] or receipt["warnings"]
            or receipt["apkSha256"] != hashlib.sha256(APK.read_bytes()).hexdigest()):
        raise RuntimeError("Build receipt mismatch")
    print(f"PASS internal preview: {APK}; SHA-256 {receipt['apkSha256']}")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except Exception:
        print("Signed internal preview stopped; private signing material was preserved.", file=sys.stderr)
        raise SystemExit(1)
