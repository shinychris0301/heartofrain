"""Repackage the last working v319 source as signed v321 for in-place rollback.

The user's Android data remains in place. The original v319 APK and Unity source
are never overwritten. Project, build, logs and temporary files stay on E:.
"""
from __future__ import annotations

import json
import os
from pathlib import Path
import re
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[3]
WORK = Path(r"E:\HOTR_BuildTemp\SafeRestore321")
GAME = WORK / "Game"
APK = WORK / "Builds" / "HeartOfTheRain_SafeRestore321.apk"
REPORT = ROOT / "Verification" / "Evidence" / "GoldenHeart" / "SafeRestore321"
EDITOR = Path(r"E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Unity.exe")
JDK = EDITOR.parent / "Data" / "PlaybackEngines" / "AndroidPlayer" / "OpenJDK"
SDK = EDITOR.parent / "Data" / "PlaybackEngines" / "AndroidPlayer" / "SDK"
CERT = "7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d"
CODE, VERSION = 321, "0.9.154"

sys.path.insert(0, str(ROOT / "Release" / "Signing"))
import manage_release_signing as signing  # noqa: E402


def main() -> int:
    if any(path.drive.upper() != "E:" for path in (ROOT, WORK, GAME, APK, REPORT, EDITOR)):
        raise RuntimeError("All project and output paths must be on E:")
    if not GAME.is_dir() or APK.exists():
        raise RuntimeError("Fresh isolated rollback build required")
    settings = (GAME / "ProjectSettings" / "ProjectSettings.asset").read_text("utf-8-sig")
    if "bundleVersion: 0.9.152" not in settings or "AndroidBundleVersionCode: 319" not in settings:
        raise RuntimeError("Rollback source is not the last working v319 snapshot")
    REPORT.mkdir(parents=True, exist_ok=True)
    APK.parent.mkdir(parents=True, exist_ok=True)
    (WORK / "Temp").mkdir(parents=True, exist_ok=True)
    config = json.loads((ROOT / "Release" / "RuStore" / "direct-live-319.json").read_text("utf-8"))
    if config["environment"] != "production" or config["versionCode"] != 319:
        raise RuntimeError("Unexpected rollback template")
    config["versionCode"] = CODE
    config_path = WORK / "direct-live-321.json"
    config_path.write_text(json.dumps(config, indent=2) + "\n", "utf-8")

    custody = Path(os.environ["LOCALAPPDATA"]) / "HeartOfTheRain" / "ReleaseSigning" / "RuStore"
    password = signing.local_password(custody)
    if signing.verify(custody, JDK, password)["sha256"] != CERT:
        raise RuntimeError("Published certificate mismatch")
    env = {key: value for key, value in os.environ.items()
           if not key.upper().startswith("HOTR_") and not re.search(r"KEYSTORE|KEYALIAS|STOREPASS|KEYPASS", key, re.I)}
    env.update({
        "GRADLE_USER_HOME": r"E:\HOTR_FontGradleCache", "JAVA_HOME": str(JDK),
        "TEMP": str(WORK / "Temp"), "TMP": str(WORK / "Temp"), "TMPDIR": str(WORK / "Temp"),
        "HOTR_BUILD_CHANNEL": "direct_live", "HOTR_RUSTORE_RELEASE_CONFIG": str(config_path),
        "HOTR_DIRECT137_APK": str(APK), "HOTR_DIRECT137_OUT": str(REPORT),
        "HOTR_DIRECT137_VERSION": VERSION, "HOTR_RELEASE_SIGNING_PASSWORD": password,
        "HOTR_RELEASE_KEYSTORE": str(custody / signing.KEYSTORE),
    })
    try:
        result = subprocess.run(
            [str(EDITOR), "-batchmode", "-nographics", "-projectPath", str(GAME),
             "-buildTarget", "Android", "-executeMethod",
             "HeartOfTheRain.App.RuStore.Editor.DirectSandboxBuild137.Run",
             "-logFile", str(REPORT / "Unity6Restore321.log")],
            cwd=GAME, env=env, stdin=subprocess.DEVNULL, timeout=7200,
            creationflags=subprocess.CREATE_NO_WINDOW)
    finally:
        env.pop("HOTR_RELEASE_SIGNING_PASSWORD", None)
        marker = password.encode("ascii")
        for base in (GAME / "Library", GAME / "Temp", GAME / "ProjectSettings", REPORT):
            if base.exists():
                for path in base.rglob("*"):
                    if path.is_file() and path.suffix.lower() in {
                            ".gradle", ".properties", ".json", ".txt", ".log", ".xml",
                            ".bat", ".cmd", ".rsp", ".cs", ".asset"}:
                        data = path.read_bytes()
                        if marker in data:
                            path.write_bytes(data.replace(marker, b"<private-signing-password-removed>"))
        del password
    receipt = json.loads((REPORT / "Native.json").read_text("utf-8"))
    if result.returncode or receipt.get("status") != "PASS_DIRECT_LIVE293" or \
            receipt.get("versionCode") != CODE or receipt.get("version") != VERSION or \
            receipt.get("errors") != 0:
        print(json.dumps({"exit": result.returncode, "status": receipt.get("status"),
                          "error": receipt.get("error")}))
        return 1
    aapt = SDK / "build-tools" / "36.0.0" / "aapt.exe"
    signer = SDK / "build-tools" / "36.0.0" / "apksigner.bat"
    badge = subprocess.run([str(aapt), "dump", "badging", str(APK)], capture_output=True,
                           text=True, encoding="utf-8", errors="replace", check=True).stdout
    if f"name='com.heartoftherain.game' versionCode='{CODE}' versionName='{VERSION}'" not in badge:
        raise RuntimeError("Rollback APK identity mismatch")
    signature = subprocess.run([str(signer), "verify", "--print-certs", str(APK)],
                               capture_output=True, text=True, encoding="utf-8",
                               errors="replace", check=True,
                               env={**os.environ, "JAVA_HOME": str(JDK)}).stdout
    if CERT not in signature.lower():
        raise RuntimeError("Rollback certificate mismatch")
    print(json.dumps({"status": "PASS_SIGNED_SAFE_RESTORE", "version": VERSION,
                      "versionCode": CODE, "apkSha256": receipt["apkSha256"],
                      "bytes": receipt["bytes"], "apk": str(APK)}))
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except Exception:
        print("Safe restore build stopped; private signing material was preserved.", file=sys.stderr)
        raise SystemExit(1)
