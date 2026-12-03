"""Package the exact Level 70 Unity export using the closed Level 68 Gradle cache."""
import argparse
import datetime
import hashlib
import importlib.util
import json
import os
from pathlib import Path
import shutil
import stat
import subprocess
import sys


HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("closed_cache_guard", HERE.parent / "Level59/Level59Storage.py")
guard = importlib.util.module_from_spec(spec)
spec.loader.exec_module(guard)
WORK = guard.BASE
REVIEW = guard.ROOT / "Verification/Campaign/Chapter2Draft"
OLD_REVIEW = REVIEW / "Level068DeviceReview/Android/Build068A"
LEVEL70 = REVIEW / "Level070DeviceReview"
BINDING_REVIEW = LEVEL70 / "CameraBindingReview"
ART_REVIEW = BINDING_REVIEW / "ArtReview"
NEW_REVIEW = ART_REVIEW / "EffectReview/Android/Build070G"
OLD_PROJECT = WORK / "Build068A/GeneratedGradle"
NEW_PROJECT = WORK / "Build070G/GeneratedGradle"
ENGINE = Path("E:/HeartRainUnity6LTS95/6000.3.27f1/Editor/Data/PlaybackEngines/AndroidPlayer")
APK = WORK / "GoldenHeart_Level070_Build070G.apk"
RESTORE = WORK / "Build070G/Level68OverlayBackup"
APK_RELATIVE = "launcher/build/outputs/apk/debug/launcher-debug.apk"
OUTPUT_METADATA = ("launcher/build/outputs/apk/debug/output-metadata.json",
                   "launcher/build/outputs/logs/manifest-merger-debug-report.txt",
                   "build/reports/problems/problems-report.html")


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def write(path, record):
    with path.open("x", encoding="utf-8") as stream:
        json.dump(record, stream, indent=2)
        stream.write("\n")


def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def records(root):
    guard.validate_ancestry(root)
    rows = {}
    for folder, directories, files in os.walk(root, followlinks=False):
        parent = Path(folder)
        directories[:] = sorted(d for d in directories if d not in {"build", ".gradle", ".cxx"})
        for name in directories:
            if (parent / name).lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT:
                raise RuntimeError(f"Unexpected linked directory {parent / name}")
        for name in sorted(files):
            path = parent / name
            info = path.lstat()
            if not stat.S_ISREG(info.st_mode) or info.st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT:
                raise RuntimeError(f"Unexpected linked input {path}")
            rows[path.relative_to(root).as_posix()] = (info.st_size, sha(path))
    return rows


def identity(path):
    guard.validate_ancestry(path)
    info = path.lstat()
    if info.st_nlink != 1 or not stat.S_ISREG(info.st_mode):
        raise RuntimeError(f"Overlay must move a single-link regular file: {path}")
    return (info.st_size, info.st_birthtime_ns, info.st_mtime_ns, info.st_file_attributes, sha(path))


def move(source, destination):
    if source.drive.lower() != "e:" or destination.drive.lower() != "e:" or destination.exists():
        raise RuntimeError(f"Unsafe or occupied same-volume rename: {source} to {destination}")
    guard.validate_ancestry(source)
    destination.parent.mkdir(parents=True, exist_ok=True)
    guard.validate_ancestry(destination.parent)
    source.rename(destination)


def run_gradle():
    scratch = WORK / "Build070G/Scratch/Gradle"
    scratch.mkdir(parents=True, exist_ok=True)
    java = ENGINE / "OpenJDK/bin/java.exe"
    command = [str(java), "-cp", str(ENGINE / "Tools/gradle/lib/gradle-launcher-9.3.1.jar"),
               "org.gradle.launcher.GradleMain", "-Dorg.gradle.jvmargs=-Xmx1536m", "--offline", "--no-daemon",
               "--max-workers=1", "--no-configuration-cache", ":launcher:assembleDebug"]
    env = os.environ.copy()
    env.update(TEMP=str(scratch), TMP=str(scratch), JAVA_HOME=str(ENGINE / "OpenJDK"),
               ANDROID_HOME=str(ENGINE / "SDK"), ANDROID_USER_HOME=str(WORK / "AndroidUser"),
               GRADLE_USER_HOME="E:/HOTR_FontGradleCache",
               JAVA_TOOL_OPTIONS=f"-Djava.io.tmpdir={scratch.as_posix()} -Duser.home={(WORK / 'AndroidUser').as_posix()}")
    started = datetime.datetime.now(datetime.timezone.utc)
    with (NEW_REVIEW / "Gradle.stdout.log").open("xb") as stdout, (NEW_REVIEW / "Gradle.stderr.log").open("xb") as stderr:
        with subprocess.Popen(command, cwd=OLD_PROJECT, env=env, stdout=stdout, stderr=stderr,
                              creationflags=subprocess.CREATE_NO_WINDOW) as process:
            write(NEW_REVIEW / "PackagingLaunch.json", {"pid": process.pid, "utc": started.isoformat(), "versionCode": 46,
                  "arguments": command, "project": str(OLD_PROJECT), "strategy": "audited temporary same-volume overlay"})
            print(f"Level 70 incremental Gradle PID {process.pid}", flush=True)
            result = process.wait()
    if result != 0 or "BUILD SUCCESSFUL" not in (NEW_REVIEW / "Gradle.stdout.log").read_text(errors="replace"):
        raise RuntimeError(f"Gradle failed with exit {result}")
    return result


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--package-authorized", action="store_true")
    args = parser.parse_args()
    approval = read(REVIEW / "Level068DeviceReview/Approval/OwnerApproval.json")
    if (approval["approvedLevel"], approval["build"], approval["versionCode"]) != (68, "Build068A", 38):
        raise RuntimeError("Exact approved Level 68 identity expected.")
    previous_apk = Path(approval["apk"])
    if previous_apk.parent != WORK or sha(previous_apk) != approval["apkSHA256"]:
        raise RuntimeError("The approved APK changed before review.")
    prior = read(REVIEW / "Level069DeviceReview/Approval/OwnerApproval.json")
    prior_apk = Path(prior["apk"])
    if (prior["approvedLevel"], prior["build"], prior["versionCode"], prior["authorizedNextLevel"]) != (69, "Build069A", 39, 70) or \
       prior_apk.parent != WORK or sha(prior_apk) != prior["apkSHA256"]:
        raise RuntimeError("The approved Level 69 APK and latest level authorization must match.")
    earlier_installers = {}
    for label, code, base in (("Build070A", 40, LEVEL70), ("Build070B", 41, LEVEL70),
                              ("Build070C", 42, BINDING_REVIEW), ("Build070D", 43, BINDING_REVIEW),
                              ("Build070E", 44, BINDING_REVIEW), ("Build070F", 45, ART_REVIEW)):
        receipt = read(base / "Android" / label / "ApkIdentity.json")
        path = Path(receipt["apk"])
        if receipt["versionCode"] != code or path != WORK / f"GoldenHeart_Level070_{label}.apk" or sha(path) != receipt["sha256"]:
            raise RuntimeError(f"Earlier signed {label} changed before packaging.")
        earlier_installers[path] = receipt["sha256"]
    old_frozen = read(OLD_REVIEW / "GeneratedGradleInputs.json")
    old = records(OLD_PROJECT)
    if old != {r["path"]: (r["bytes"], r["sha256"]) for r in old_frozen["files"]}:
        raise RuntimeError("The original generated project differs from its approved input manifest.")
    if not NEW_PROJECT.is_dir() or not (NEW_REVIEW / "UnityExportReceipt.json").is_file():
        raise RuntimeError("The isolated Level 70 export must finish before comparison.")
    new = records(NEW_PROJECT)
    old_moves = [key for key in sorted(old) if old[key] != new.get(key)]
    new_moves = [key for key in sorted(new) if new[key] != old.get(key)]
    plan = {"previousProject": str(OLD_PROJECT), "candidateProject": str(NEW_PROJECT),
            "donorLevel68ApkSHA256": approval["apkSHA256"], "priorLevel69ApkSHA256": prior["apkSHA256"],
            "earlierLevel70Apks": {path.name: digest for path, digest in earlier_installers.items()},
            "oldFiles": len(old), "newFiles": len(new),
            "oldMoves": old_moves, "newMoves": new_moves, "oldLogicalBytes": sum(old[k][0] for k in old_moves),
            "newLogicalBytes": sum(new[k][0] for k in new_moves), "freeBefore": shutil.disk_usage("E:/").free}
    print(json.dumps(plan), flush=True)
    if not args.package_authorized:
        return
    if plan["freeBefore"] < 730_000_000 or RESTORE.exists() or APK.exists() or (OLD_PROJECT / APK_RELATIVE).exists():
        raise RuntimeError("Fresh overlay and enough space for the signed APK and incremental staging are required.")
    guard.no_active_cache_owners([OLD_PROJECT, NEW_PROJECT, WORK / "Game"])
    export = read(NEW_REVIEW / "UnityExportReceipt.json")
    restoration = read(NEW_REVIEW / "Restoration.json")
    model = read(NEW_REVIEW / "FrozenNativeInputs/Verification.json")
    source_path = NEW_REVIEW / "ProductionSourceManifest.json"
    source = read(source_path)
    if (export["status"], export["versionCode"], export["graphicsApi"]) != ("PASS_LEVEL70_QA_PLAYER_EXPORT", 46, "OpenGLES3") or \
       not restoration["cloneProductionGuardsRestored"] or not restoration["androidToolPreferencesRestored"] or \
       model["sourceManifestSHA256"] != sha(source_path) or sha(NEW_REVIEW.parent.parent / "SourceManifest.json") != sha(source_path):
        raise RuntimeError("The exact Level 70 Unity export and restored projection are required.")
    for item in source["files"]:
        if sha(guard.ROOT / item["path"]) != item["sha256"]:
            raise RuntimeError(f"Changed canonical input {item['path']}")
    frozen = NEW_REVIEW / "GeneratedGradleInputs.json"
    write(frozen, {"status": "FROZEN_LEVEL70_EXPORTED_GRADLE_INPUTS", "project": str(NEW_PROJECT),
                   "files": [{"path": path, "bytes": size, "sha256": digest} for path, (size, digest) in sorted(new.items())]})
    shutil.copy2(Path(__file__), NEW_REVIEW / "AsRun_Package-Level70UsingLevel68Cache.py")

    old_auxiliary = [file for file in OUTPUT_METADATA if (OLD_PROJECT / file).is_file()]
    steps = [(OLD_PROJECT / path, RESTORE / "Original" / path) for path in old_moves + old_auxiliary]
    steps.extend((NEW_PROJECT / path, OLD_PROJECT / path) for path in new_moves)
    move_log = [(start, end, identity(start)) for start, end in steps]
    write(NEW_REVIEW / "OverlayPlan.json", {**plan, "renames": [
        {"original": str(start), "temporary": str(end), "fingerprint": original} for start, end, original in move_log]})
    completed = []
    try:
        for start, end, original in move_log:
            move(start, end)
            completed.append((start, end, original))
        if records(OLD_PROJECT) != new:
            raise RuntimeError("The overlaid project does not match every exact Level 70 input.")
        exit_code = run_gradle()
        if records(OLD_PROJECT) != new:
            raise RuntimeError("Gradle changed a frozen Level 70 input.")
        staged_apk = OLD_PROJECT / APK_RELATIVE
        digest = sha(staged_apk)
        move(staged_apk, APK)
        if sha(APK) != digest:
            raise RuntimeError("The signed APK changed during its same-volume rename.")
    finally:
        problems = []
        incomplete = OLD_PROJECT / APK_RELATIVE
        if incomplete.is_file():
            move(incomplete, RESTORE / "CandidateOutputs" / APK_RELATIVE)
        for path in OUTPUT_METADATA:
            current = OLD_PROJECT / path
            if current.is_file() and any(start == current for start, _, _ in completed):
                move(current, RESTORE / "CandidateOutputs" / path)
        for start, end, original in reversed(completed):
            try:
                before = identity(end)
                move(end, start)
                if before != original or identity(start) != original:
                    problems.append(f"Temporary payload or dates changed: {start}")
            except (OSError, RuntimeError) as error:
                problems.append(str(error))
        old_restored = records(OLD_PROJECT) == old and sha(previous_apk) == approval["apkSHA256"]
        prior_restored = sha(prior_apk) == prior["apkSHA256"]
        earlier_restored = all(sha(path) == digest for path, digest in earlier_installers.items())
        new_restored = records(NEW_PROJECT) == new
        write(NEW_REVIEW / "OverlayRestoration.json", {
              "status": "PASS_BOTH_GENERATED_MANIFESTS_RESTORED" if old_restored and new_restored and prior_restored and earlier_restored and not problems else "FAIL_OVERLAY_RESTORATION",
              "previousTreeRestored": old_restored, "candidateTreeRestored": new_restored, "problems": problems,
              "oldPresent": len(old), "newPresent": len(new), "renamesRestored": len(completed),
              "previousGeneratedManifestSHA256": sha(OLD_REVIEW / "GeneratedGradleInputs.json"),
              "candidateGeneratedManifestSHA256": sha(frozen), "donorLevel68ApkSHA256": approval["apkSHA256"],
              "priorLevel69ApkSHA256": prior["apkSHA256"], "priorApkVerified": prior_restored,
              "earlierLevel70ApksVerified": earlier_restored})
        if not old_restored or not new_restored or not prior_restored or not earlier_restored or problems:
            raise RuntimeError("A generated tree did not restore exactly. See OverlayRestoration.json.")
    write(NEW_REVIEW / "BuildReceipt.json", {"status": "PASS_ANDROID_QA_BUILD", "error": "", "unity": export["unity"],
          "canonicalEngine": "2022.3.62f3", "package": export["package"], "allowedLevel": 70, "versionCode": 46,
          "scriptingBackend": export["scriptingBackend"], "architecture": export["architecture"], "revision": export["revision"],
          "apk": str(APK), "sha256": digest, "bytes": APK.stat().st_size, "errors": export["errors"],
          "loggedErrors": export["loggedErrors"], "warnings": export["warnings"], "processExitCode": exit_code,
          "processExitCodeObserved": True, "packagingMethod": "exact_export_overlay_and_incremental_gradle",
          "sourceManifestSHA256": sha(source_path), "generatedInputsSHA256": sha(frozen)})
    subprocess.run(["powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File",
                    str(HERE / "Verify-Level70Apk.ps1")], check=True, creationflags=subprocess.CREATE_NO_WINDOW)


if __name__ == "__main__":
    main()
