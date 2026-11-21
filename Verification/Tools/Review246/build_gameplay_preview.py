"""Build a signed, non-published gameplay preview from an isolated E: snapshot.

The package is the production package, so install it only on a disposable
emulator/profile. Signing material stays in the existing Windows DPAPI custody.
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

PROJECT = ROOT / ".verification-cache/Review246/Candidate/Game"
MAIN = ROOT / "Unity/Assets/HeartOfTheRain"
EVIDENCE = ROOT / "Verification/Evidence/Review246"
APK = EVIDENCE / "HeartOfTheRain_GameplayPreview299.apk"
CONFIG = ROOT / "Release/RuStore/direct-live-gameplay246.json"
MANIFEST = ROOT / "Verification/Campaign/MatchAdaptation245/Manifest.json"
UNITY = Path("E:/HeartRainUnity6LTS95/6000.3.27f1/Editor/Unity.exe")
JDK = UNITY.parent / "Data/PlaybackEngines/AndroidPlayer/OpenJDK"
GRADLE = Path("E:/HOTR_FontGradleCache")
TEMP = Path("E:/HOTR_BuildTemp/Review246")
PRIVATE = Path(os.environ["LOCALAPPDATA"]) / "HeartOfTheRain/ReleaseSigning/RuStore"
CERT = "7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d"


def sha(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def checked_inputs() -> None:
    for path in (ROOT, PROJECT, EVIDENCE, APK, CONFIG, MANIFEST, UNITY, GRADLE, TEMP):
        if path.drive.upper() != "E:":
            raise RuntimeError("Project or build path is outside E:")
    if not PROJECT.is_dir() or not UNITY.is_file() or APK.exists():
        raise RuntimeError("Candidate, Unity editor or fresh APK output unavailable")
    release = json.loads(CONFIG.read_text(encoding="utf-8"))
    if release["versionCode"] != 299 or release["environment"] != "production" or release["signingCertificateSha256"] != CERT:
        raise RuntimeError("Preview release metadata mismatch")
    manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
    for row in manifest["levels"]:
        number = row["level"]
        name = f"C01_L{number:03d}.json"
        source = MAIN / "M47/Data/Levels" / name
        target = PROJECT / "Assets/HeartOfTheRain/M47/Data/Levels" / name
        if sha(source.read_bytes()) != row["levelSHA256"] or source.read_bytes() != target.read_bytes():
            raise RuntimeError(f"Candidate Level {number} differs from verified source")
        if number <= 15 and source.with_suffix(".json.meta").read_bytes() != target.with_suffix(".json.meta").read_bytes():
            raise RuntimeError(f"Candidate Level {number} GUID changed")
    for relative in ("M48/Runtime/CampaignValidationPure.cs", "M48/Resources/HOTR_Playtests/Campaign_Replays.json"):
        if (MAIN / relative).read_bytes() != (PROJECT / "Assets/HeartOfTheRain" / relative).read_bytes():
            raise RuntimeError("Candidate validation/replay source mismatch")


def main() -> int:
    checked_inputs()
    EVIDENCE.mkdir(parents=True, exist_ok=True)
    TEMP.mkdir(parents=True, exist_ok=True)
    password = signing.local_password(PRIVATE)
    certificate = signing.verify(PRIVATE, JDK, password)
    if certificate["sha256"] != CERT:
        raise RuntimeError("Original release certificate mismatch")
    env = os.environ.copy()
    env.update({
        "HOTR_RELEASE_SIGNING_PASSWORD": password,
        "HOTR_RELEASE_KEYSTORE": str(PRIVATE / "heartoftherain-release.keystore"),
        "HOTR_RUSTORE_RELEASE_CONFIG": str(CONFIG),
        "HOTR_DIRECT137_VERSION": "0.9.133",
        "HOTR_DIRECT137_APK": str(APK),
        "HOTR_DIRECT137_OUT": str(EVIDENCE),
        "HOTR_BUILD_CHANNEL": "direct_live",
        "GRADLE_USER_HOME": str(GRADLE),
        "JAVA_HOME": str(JDK),
        "TEMP": str(TEMP), "TMP": str(TEMP), "TMPDIR": str(TEMP),
    })
    password = None
    command = [str(UNITY), "-batchmode", "-nographics", "-projectPath", str(PROJECT),
               "-buildTarget", "Android", "-executeMethod", "HeartOfTheRain.App.RuStore.Editor.DirectSandboxBuild137.Run",
               "-logFile", str(EVIDENCE / "UnityBuild.log")]
    result = subprocess.run(command, env=env, cwd=PROJECT, check=False, creationflags=subprocess.CREATE_NO_WINDOW)
    env.pop("HOTR_RELEASE_SIGNING_PASSWORD", None)
    if result.returncode != 0:
        raise RuntimeError("Unity owned build failed; inspect Review246 Unity log and native receipt")
    receipt = json.loads((EVIDENCE / "Native.json").read_text(encoding="utf-8-sig"))
    if receipt.get("status") != "PASS_DIRECT_LIVE293" or receipt.get("versionCode") != 299 or receipt.get("errors") != 0 or receipt.get("warnings") != 0 or receipt.get("apkSha256") != sha(APK.read_bytes()):
        raise RuntimeError("Unity build receipt or APK digest mismatch")
    print(f"Internal gameplay preview built: {APK} ({receipt['bytes']} bytes)")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (OSError, ValueError, RuntimeError, KeyError, signing.SigningError):
        print("Internal gameplay preview stopped; private signing material was preserved.", file=sys.stderr)
        raise SystemExit(1)
