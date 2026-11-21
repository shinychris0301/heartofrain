"""Build the disposable gameplay candidate under a distinct Android package ID."""

from __future__ import annotations

import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[3]
PROJECT = ROOT / ".verification-cache/Review264/Candidate/Game"
OUTPUT = ROOT / ".verification-cache/Review264"
APK = OUTPUT / "CandidatePhone264.apk"
EDITOR = Path(r"E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Unity.exe")
JDK = Path(r"E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK")
TEMP = Path(r"E:\HOTR_BuildTemp\Review264Phone")


def main() -> None:
    for path in (ROOT, PROJECT, OUTPUT, APK, EDITOR, JDK, TEMP):
        if path.drive.upper() != "E:":
            raise RuntimeError("Phone preview projects and generated files must stay on E:")
    if APK.exists() or not EDITOR.is_file():
        raise RuntimeError("Fresh APK path and Unity installation required")
    if not (PROJECT / "Assets/HeartOfTheRain/Verification/Review264/Editor/CandidatePhoneBuild264.cs").is_file():
        raise RuntimeError("Separate-package build entry is missing")
    OUTPUT.mkdir(parents=True, exist_ok=True)
    TEMP.mkdir(parents=True, exist_ok=True)
    env = os.environ.copy()
    env.update({
        "HOTR_REVIEW264_PHONE": "1",
        "HOTR_REVIEW264_PHONE_APK": str(APK),
        "HOTR_REVIEW264_PHONE_OUT": str(OUTPUT),
        "HOTR_BUILD_CHANNEL": "verification",
        "GRADLE_USER_HOME": r"E:\HOTR_FontGradleCache",
        "JAVA_HOME": str(JDK),
        "TEMP": str(TEMP), "TMP": str(TEMP), "TMPDIR": str(TEMP),
        "UPM_CACHE_ROOT": str(TEMP / "UPM"),
    })
    print("Building separate-package candidate preview on E:; no release signing input", flush=True)
    result = subprocess.run([
        str(EDITOR), "-batchmode", "-nographics", "-projectPath", str(PROJECT),
        "-buildTarget", "Android", "-executeMethod",
        "HeartOfTheRain.Verification.CandidatePhoneBuild264.Run",
        "-logFile", str(OUTPUT / "Unity6PhoneCandidate264.log"),
    ], env=env, check=False)
    if result.returncode:
        raise RuntimeError("Unity phone candidate build failed")
    receipt = json.loads((OUTPUT / "PhoneNative.json").read_text(encoding="utf-8"))
    digest = hashlib.sha256(APK.read_bytes()).hexdigest()
    if (receipt["status"] != "PASS_ISOLATED_PHONE_PREVIEW264"
            or receipt["package"] != "com.heartoftherain.candidate264"
            or receipt["errors"] or receipt["warnings"]
            or receipt["apkSha256"] != digest):
        raise RuntimeError("Phone candidate receipt or APK hash differs")
    print(f"PASS phone candidate APK: {APK}; SHA-256 {digest}")


if __name__ == "__main__":
    try:
        main()
    except Exception as exc:
        print(f"Phone preview stopped: {type(exc).__name__}: {exc}", file=sys.stderr)
        raise SystemExit(1)
