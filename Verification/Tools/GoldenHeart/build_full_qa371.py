"""Build and verify a signed full-game QA candidate from the isolated Unity 6 clone.

The clone is prepared by copying Release319/Game, then overlaying the current
Unity/Assets/HeartOfTheRain tree. This script never prints or stores the signing
password. All project, build, Gradle, temporary and APK paths are on E:.
"""
from __future__ import annotations

import json
import os
from pathlib import Path
import re
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[3]
WORK = Path(r"E:\HOTR_BuildTemp\GoldenHeartFullQA371")
GAME = WORK / "Game"
APK = WORK / "Builds" / "GoldenHeart_FullQA371_v320.apk"
REPORT = ROOT / "Verification" / "Evidence" / "GoldenHeart" / "FullQA371"
EDITOR = Path(r"E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Unity.exe")
JDK = EDITOR.parent / "Data" / "PlaybackEngines" / "AndroidPlayer" / "OpenJDK"
SDK = EDITOR.parent / "Data" / "PlaybackEngines" / "AndroidPlayer" / "SDK"
CERT = "7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d"
VERSION = "0.9.153"
CODE = 320

sys.path.insert(0, str(ROOT / "Release" / "Signing"))
import manage_release_signing as signing  # noqa: E402


def fail_if_unprepared() -> None:
    if not GAME.is_dir() or not EDITOR.is_file() or APK.exists():
        raise RuntimeError("Fresh isolated game and APK output required")
    if any(path.drive.upper() != "E:" for path in (ROOT, WORK, GAME, APK, REPORT, EDITOR)):
        raise RuntimeError("Project and build paths must stay on E:")
    source = ROOT / "Unity" / "Assets" / "HeartOfTheRain"
    target = GAME / "Assets" / "HeartOfTheRain"
    for relative in (
        "App/Home/Art/HomeChapter01_Portrait.png",
        "App/Launch/Art/GoldenHeart_Loading.png",
        "App/Launch/Art/GoldenHeart_Logo_RU.png",
        "App/Journey/Art/Chapter02_GoldenHeart.png",
        "M47/Data/Levels/C01_L050.json",
    ):
        first, second = source / relative, target / relative
        if not first.is_file() or not second.is_file() or first.read_bytes() != second.read_bytes():
            raise RuntimeError(f"Isolated project has stale input: {relative}")
    settings = (GAME / "ProjectSettings" / "ProjectSettings.asset").read_text("utf-8-sig")
    if "productName: 'Golden Heart: Legend of Murom'" not in settings:
        raise RuntimeError("Isolated product name is stale")


def scrub_password(password: str) -> int:
    """Remove any incidental plaintext copy from the disposable build workspace."""
    marker = password.encode("ascii")
    count = 0
    suffixes = {".gradle", ".properties", ".json", ".txt", ".log", ".yaml",
                ".yml", ".xml", ".bat", ".cmd", ".rsp", ".cs", ".asset"}
    for base in (GAME / "Library", GAME / "Temp", GAME / "ProjectSettings", REPORT):
        if not base.exists():
            continue
        for path in base.rglob("*"):
            if path.is_file() and path.suffix.lower() in suffixes:
                data = path.read_bytes()
                if marker in data:
                    path.write_bytes(data.replace(marker, b"<private-signing-password-removed>"))
                    count += 1
    return count


def main() -> int:
    fail_if_unprepared()
    REPORT.mkdir(parents=True, exist_ok=True)
    APK.parent.mkdir(parents=True, exist_ok=True)
    (WORK / "Temp").mkdir(parents=True, exist_ok=True)
    config = json.loads((ROOT / "Release" / "RuStore" / "direct-live-319.json").read_text("utf-8"))
    if config["environment"] != "production" or config["versionCode"] != 319:
        raise RuntimeError("Unexpected signed release template")
    config["versionCode"] = CODE
    config_path = WORK / f"direct-live-{CODE}.json"
    config_path.write_text(json.dumps(config, indent=2) + "\n", "utf-8")

    custody = Path(os.environ["LOCALAPPDATA"]) / "HeartOfTheRain" / "ReleaseSigning" / "RuStore"
    password = signing.local_password(custody)
    if signing.verify(custody, JDK, password)["sha256"] != CERT:
        raise RuntimeError("Signing certificate mismatch")
    env = {key: value for key, value in os.environ.items()
           if not key.upper().startswith("HOTR_") and not re.search(r"KEYSTORE|KEYALIAS|STOREPASS|KEYPASS", key, re.I)}
    env.update({
        "GRADLE_USER_HOME": r"E:\HOTR_FontGradleCache",
        "JAVA_HOME": str(JDK),
        "TEMP": str(WORK / "Temp"), "TMP": str(WORK / "Temp"), "TMPDIR": str(WORK / "Temp"),
        "HOTR_BUILD_CHANNEL": "direct_live",
        "HOTR_RUSTORE_RELEASE_CONFIG": str(config_path),
        "HOTR_DIRECT137_APK": str(APK),
        "HOTR_DIRECT137_OUT": str(REPORT),
        "HOTR_DIRECT137_VERSION": VERSION,
        "HOTR_RELEASE_SIGNING_PASSWORD": password,
        "HOTR_RELEASE_KEYSTORE": str(custody / signing.KEYSTORE),
    })
    try:
        result = subprocess.run(
            [str(EDITOR), "-batchmode", "-nographics", "-projectPath", str(GAME),
             "-buildTarget", "Android", "-executeMethod",
             "HeartOfTheRain.App.RuStore.Editor.DirectSandboxBuild137.Run",
             "-logFile", str(REPORT / "Unity6Signed320.log")],
            cwd=GAME, env=env, stdin=subprocess.DEVNULL, timeout=7200,
            creationflags=subprocess.CREATE_NO_WINDOW,
        )
    finally:
        env.pop("HOTR_RELEASE_SIGNING_PASSWORD", None)
        scrubbed = scrub_password(password)
        del password

    receipt_path = REPORT / "Native.json"
    receipt = json.loads(receipt_path.read_text("utf-8")) if receipt_path.is_file() else {}
    if result.returncode or receipt.get("status") != "PASS_DIRECT_LIVE293":
        print(json.dumps({"unityExit": result.returncode, "status": receipt.get("status"),
                          "error": receipt.get("error"), "scrubbedFiles": scrubbed}))
        return 1
    if receipt.get("version") != VERSION or receipt.get("versionCode") != CODE or receipt.get("errors") != 0:
        raise RuntimeError("Unity build receipt does not match full QA candidate")
    aapt = SDK / "build-tools" / "36.0.0" / "aapt.exe"
    signer = SDK / "build-tools" / "36.0.0" / "apksigner.bat"
    badging = subprocess.run([str(aapt), "dump", "badging", str(APK)], capture_output=True,
                           text=True, encoding="utf-8", errors="replace", check=True).stdout
    if f"name='com.heartoftherain.game' versionCode='{CODE}' versionName='{VERSION}'" not in badging:
        raise RuntimeError("APK package or version mismatch")
    signature = subprocess.run([str(signer), "verify", "--print-certs", str(APK)],
                               capture_output=True, text=True, encoding="utf-8",
                               errors="replace", check=True,
                               env={**os.environ, "JAVA_HOME": str(JDK)}).stdout
    if CERT not in signature.lower():
        raise RuntimeError("APK is not signed with the published certificate")
    print(json.dumps({"status": "PASS_SIGNED_FULL_QA", "package": "com.heartoftherain.game",
                      "version": VERSION, "versionCode": CODE, "warnings": receipt.get("warnings"),
                      "apkSha256": receipt.get("apkSha256"), "bytes": receipt.get("bytes"),
                      "scrubbedFiles": scrubbed, "apk": str(APK)}))
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except Exception:
        print("Signed full QA build stopped; private signing material was preserved.", file=sys.stderr)
        raise SystemExit(1)
