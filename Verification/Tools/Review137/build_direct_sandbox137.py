"""Build the isolated signed RuStore Pay sandbox APK; never print signing material."""
import importlib.util
import json
import os
from pathlib import Path
import re
import subprocess
import time

ROOT = Path(__file__).resolve().parents[3]
VERSION_CODE = int(os.environ.get("HOTR_DIRECT_TEST_VERSION", "137"))
if VERSION_CODE not in (137, 138, 139, 140, 141, 142, 143, 144, 145, 146, 147, 148, 149, 150, 151, 152, 153, 154, 155, 156, 157, 158, 159, 160):
    raise RuntimeError("UnapprovedSandboxVersion")
HOME = Path(os.environ.get("HOTR_DIRECT_BUILD_ROOT", r"E:\.verification-cache\HOTR137")) / f"DirectSandbox{4 if VERSION_CODE >= 141 else VERSION_CODE - 136:02d}"
GAME = HOME / "Game"
EDITOR = Path(r"E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Unity.exe")
ANDROID = EDITOR.parent / "Data/PlaybackEngines/AndroidPlayer"
CUSTODY = Path(os.environ["LOCALAPPDATA"]) / "HeartOfTheRain/ReleaseSigning/RuStore"
GRADLE = Path(r"E:\G129R")
OUT = ROOT / f".verification-cache/Review137/Build{VERSION_CODE - 136:02d}"
RAW = HOME / "Raw"
APK = GAME / f"Builds/HeartOfTheRain_DirectSandbox{VERSION_CODE}.apk"
SIGNER = "7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d"


def signing_module():
    spec = importlib.util.spec_from_file_location("hotr_signing137", ROOT / "Release/Signing/manage_release_signing.py")
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def scrub(password):
    marker = password.encode("ascii")
    count = 0
    for base in (GAME / "Library", GAME / "Temp", GAME / "ProjectSettings", GRADLE, RAW):
        if not base.exists():
            continue
        for path in base.rglob("*"):
            if path.is_file() and path.suffix.lower() in {".gradle", ".properties", ".json", ".txt", ".log", ".yaml", ".yml", ".xml", ".bat", ".cmd", ".rsp", ".cs", ".java", ".kt", ".asset"}:
                data = path.read_bytes()
                if marker in data:
                    path.write_bytes(data.replace(marker, b"<private-signing-password-removed>"))
                    count += 1
    return count


def main():
    incremental = VERSION_CODE >= 141 and os.environ.get("HOTR_DIRECT_INCREMENTAL") == "1"
    if (not GAME.is_dir() or not EDITOR.is_file() or APK.exists() or
            (incremental and not (GAME / f"Builds/HeartOfTheRain_DirectSandbox{VERSION_CODE - 1}.apk").is_file()) or
            (not incremental and (GAME / "Library/Bee").exists())):
        raise RuntimeError("PinnedSandboxCloneRequired")
    rsp = (GAME / "Assets/csc.rsp").read_text("utf-8-sig")
    for symbol in ("HOTR_DIRECT_PAY132", "HOTR_DIRECT_SANDBOX132", "HOTR_RUSTORE_PAY", "HOTR_RUSTORE_SDK_ONLY125", "HOTR_YANDEX_ADS"):
        if symbol not in rsp:
            raise RuntimeError("SandboxFeatureMissing_" + symbol)
    for symbol in ("HOTR_FIRST_MODERATION130", "HOTR_PRODUCTION122", "HOTR_DIAGNOSTICS127"):
        if symbol in rsp:
            raise RuntimeError("UnsafeSandboxFeature_" + symbol)
    release = json.loads((HOME / f"Release{VERSION_CODE}.json").read_text("utf-8-sig"))
    if release.get("versionCode") != VERSION_CODE or release.get("environment") != "sandbox":
        raise RuntimeError("PinnedSandboxReleaseMetadataRequired")
    signing = signing_module()
    password = signing.local_password(CUSTODY)
    if signing.verify(CUSTODY, ANDROID / "OpenJDK", password)["sha256"] != SIGNER:
        raise RuntimeError("ReleaseSignerMismatch")
    OUT.mkdir(parents=True, exist_ok=True)
    RAW.mkdir(parents=True, exist_ok=True)
    env = {k: v for k, v in os.environ.items() if not k.upper().startswith("HOTR_") and not re.search(r"KEYSTORE|KEYALIAS|STOREPASS|KEYPASS", k, re.I)}
    env.update(GRADLE_USER_HOME=str(GRADLE), HOTR_BUILD_CHANNEL="direct_sandbox",
               HOTR_RUSTORE_RELEASE_CONFIG=str(HOME / f"Release{VERSION_CODE}.json"),
               HOTR_DIRECT137_APK=str(APK), HOTR_DIRECT137_OUT=str(OUT), HOTR_DIRECT137_VERSION=f"0.9.{VERSION_CODE}",
               HOTR_RELEASE_SIGNING_PASSWORD=password, HOTR_RELEASE_KEYSTORE=str(CUSTODY / signing.KEYSTORE))
    started = time.time()
    try:
        process = subprocess.run([str(EDITOR), "-batchmode", "-nographics", "-projectPath", str(GAME),
                                  "-buildTarget", "Android", "-executeMethod",
                                  "HeartOfTheRain.App.RuStore.Editor.DirectSandboxBuild137.Run",
                                  "-logFile", str(RAW / "Unity.log")], cwd=GAME, env=env,
                                 stdin=subprocess.DEVNULL, timeout=5400, creationflags=subprocess.CREATE_NO_WINDOW)
    finally:
        env.pop("HOTR_RELEASE_SIGNING_PASSWORD", None)
        scrubbed = scrub(password)
        del password
    receipt = OUT / "Native.json"
    summary = json.loads(receipt.read_text("utf-8")) if receipt.is_file() else {"status": "NO_NATIVE_RECEIPT"}
    print(json.dumps({"unityExit": process.returncode, "seconds": round(time.time() - started),
                      "secretFilesScrubbed": scrubbed, "status": summary.get("status"),
                      "error": summary.get("error"), "errors": summary.get("errors"),
                      "warnings": summary.get("warnings"), "apkSha256": summary.get("apkSha256")}, separators=(",", ":")))
    if process.returncode != 0 or summary.get("status") != "PASS_DIRECT_SANDBOX137":
        raise RuntimeError("DirectSandboxBuildDidNotPass")


if __name__ == "__main__":
    main()
