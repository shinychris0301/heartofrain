"""Export an isolated Android review player in the existing qualified F: projection."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys

HERE = Path(__file__).resolve().parent
DRAFT = HERE.parent.parent
ROOT = DRAFT.parents[2]
WORK = Path("F:/HOTR_BuildTemp/ChapterTwo20261123")
GAME = WORK / "Game"
ENGINE = Path("F:/HeartRainUnity6LTS95/6000.3.27f1/Editor")
KIT = ENGINE / "Data/PlaybackEngines/AndroidPlayer"
FROZEN = DRAFT / "Level073DeviceReview/Android/Build073A/FrozenHarness"
PACKAGE = "com.hotr.campaignassetreview"


def sha(path):
    with path.open("rb") as source:
        return hashlib.file_digest(source, "sha256").hexdigest()


def write(path, obj):
    path.write_text(json.dumps(obj, indent=2) + "\n", encoding="utf8")


def build(run, manual_board=False):
    prefix = "PlayerReview" if manual_board else "AssetReview"
    first_level = 1 if manual_board else 74
    package = "com.hotr.playerboardreview" if manual_board else PACKAGE
    probe_source = DRAFT / "PlayerReview051_100/Android/PlayerBoardProbe.cs" if manual_board else HERE / "CampaignAssetProbe.cs"
    if run.parent != WORK or not run.name.startswith(prefix) or run.exists():
        raise ValueError(f"Specify a new {prefix} directory under the qualified F: build workspace.")
    out = run / "Evidence"
    backup = run / "ProjectionBefore"
    scratch = run / "Temp"
    for folder in (out, backup, scratch):
        folder.mkdir(parents=True)
    env = os.environ.copy()
    env.update(TEMP=str(scratch), TMP=str(scratch), GRADLE_USER_HOME="F:/HOTR_FontGradleCache",
               ANDROID_HOME=str(KIT / "SDK"), ANDROID_USER_HOME=str(WORK / "AndroidUser"),
               JAVA_HOME=str(KIT / "OpenJDK"), HOTR_CHAPTER_TWO_ANDROID_BUILD="1",
               HOTR_CHAPTER_TWO_ANDROID_OUTPUT=str(out), HOTR_CHAPTER_TWO_ANDROID_GENERATED=str(run / "Gradle"),
               JAVA_TOOL_OPTIONS=f"-Djava.io.tmpdir={scratch} -Duser.home={WORK / 'AndroidUser'}")
    archived = {}

    def preserve(target):
        if target not in archived:
            previous = backup / target.relative_to(GAME)
            previous.parent.mkdir(parents=True, exist_ok=True)
            if target.is_file():
                shutil.copy2(target, previous)
            archived[target] = previous

    package_dir = GAME / "Assets/HeartOfTheRain/Verification/ChapterTwoAndroid20261124/CampaignAssetReview"
    if package_dir.exists() or package_dir.with_suffix(".meta").exists():
        raise FileExistsError(package_dir)
    toolctl = [sys.executable, "-B", str(FROZEN / "BuildLevel73Support.py")]
    subprocess.run(toolctl + ["snapshot-tools", str(out / "ToolsBefore.json")], env=env, check=True)
    try:
        (package_dir / "Editor").mkdir(parents=True)
        shutil.copy2(probe_source, package_dir / "CampaignAssetProbe.cs")
        routes = DRAFT / "CheckedReplays.json"
        inputs_for_routes = [] if manual_board else [routes]
        extra_routes = DRAFT / "AssetReview074_100/GameplayReplays.json"
        if not manual_board and extra_routes.is_file():
            inputs_for_routes.append(extra_routes)
        cohort = {}
        for file in inputs_for_routes:
            for route in json.loads(file.read_bytes())["runs"]:
                if 74 <= route["level"] <= 100:
                    cohort.setdefault((route["level"], route["seed"]), route)
        if not manual_board:
            write(package_dir / "CheckedRoutes.json", {"runs": list(cohort.values())})
        source = (FROZEN / "ChapterTwoAndroid73ABuild.cs").read_text("utf-8-sig")
        # Rebase the frozen harness's workspace guards and QA key in the generated copy only.
        source = re.sub(r"\b[A-Z]:(?=[/\\]HOTR_BuildTemp| projection required\.)", WORK.drive, source)
        start = source.index("        [Serializable] sealed class Preflight")
        source = source[:start] + source[source.index("        public static bool IsReviewBuild", start):]
        for old, new in (
            ("ChapterTwoAndroid73ABuild", "CampaignAssetBuild"), ("ChapterTwoAndroid73AProbe", "CampaignAssetProbe"),
            ("com.hotr.chaptertwo20261123", package), ("Level73OrchardLattice", "CampaignAssetReview"),
            ("Level073OrchardLatticeReview.unity", "CampaignAssetReview.unity"), ("==52", "==54"), ("=52", "=54"),
            ("Build073", prefix), ("allowedLevel=73", f"firstLevel={first_level},lastLevel=100"),
            ("LEVEL73", "CAMPAIGN_ASSET"), ("Level 73", f"Levels {first_level}-100"), ("level73a-mono-qa", "campaign-assets-qa"),
            ("Level73 Orchard Lattice QA", "Campaign Asset QA"),
            ("ValidateRoute(ui, routes, output);", "if (!routes || !ui || ui.boards.levels.Length < 100) throw new InvalidOperationException(\"Incomplete campaign inputs.\");")
        ):
            source = source.replace(old, new)
        if manual_board:
            source = source.replace('var routes=AssetDatabase.LoadAssetAtPath<TextAsset>(Review+"/CheckedRoutes.json");', '')
            source = source.replace('!routes || !ui', '!ui').replace('probe.checkedRoutes=routes;', '')
        (package_dir / "Editor/CampaignAssetBuild.cs").write_text(source, encoding="utf8")
        canonical = ROOT / "Unity"
        assets = canonical / "Assets/HeartOfTheRain"
        manifest = json.loads((DRAFT / "ReferenceReview073_100/CaptureManifest.json").read_bytes())
        inputs = {ROOT / x["path"] for x in manifest["renderingFiles"]
                  if x["path"].startswith("Unity/Assets/") and "/Verification/" not in x["path"]}
        runtime_areas = ["M46", "M47", "M48", "App/PreLevel"]
        if manual_board:
            runtime_areas.extend(["Boosters", "App/Localization"])
        for area in runtime_areas:
            inputs.update((assets / area / "Runtime").glob("*.cs"))
        inputs.update((assets / "M46/Resources").rglob("*.png"))
        inputs.update(assets / f"M47/Data/Levels/C{1 if n<=50 else 2:02}_L{n:03}.json" for n in range(first_level, 101))
        inputs.update(Path(str(p) + ".meta") for p in tuple(inputs)
                      if p.suffix != ".meta" and Path(str(p) + ".meta").is_file())
        sources = {}
        for item in sorted(inputs):
            target = GAME / item.relative_to(canonical)
            if item.suffix == ".meta":
                # Unity 6 reserializes import settings. Check resource identity against its canonical GUID.
                if not target.is_file():
                    preserve(target)
                    target.parent.mkdir(parents=True, exist_ok=True)
                    shutil.copy2(item, target)
                guid = next(s for s in item.read_text("utf8").splitlines() if s.startswith("guid:"))
                if guid not in target.read_text("utf8").splitlines():
                    raise ValueError(f"Projection GUID differs: {target}")
                continue
            sources[item.relative_to(ROOT).as_posix()] = sha(item)
            if not target.is_file() or sha(target) != sha(item):
                preserve(target)
                target.parent.mkdir(parents=True, exist_ok=True)
                shutil.copy2(item, target)
        for key in (probe_source, *inputs_for_routes, FROZEN / "ChapterTwoAndroid73ABuild.cs"):
            sources[key.relative_to(ROOT).as_posix()] = sha(key)
        write(out / "CompiledInputs.json", sources)
        for file, signature, ret in (
            ("Advertising/Editor/AdvertisingBuild107.cs", "internal static void Guard(BuildReport report){", "return;"),
            ("ServerGameplay/Editor/StagingServerBuild104.cs", "internal static void Guard(BuildReport report){", "return;"),
            ("ServerGameplay/Editor/SdkCheckoutBuild125.cs", "public static bool GuardIfSelected(BuildReport report){", "return true;")
        ):
            target = GAME / "Assets/HeartOfTheRain/App" / file
            preserve(target)
            code = target.read_text("utf-8-sig")
            if code.count(signature) != 1:
                raise ValueError(f"Unknown QA build hook in {target}")
            target.write_text(code.replace(signature, signature + "\n            if(HeartOfTheRain.Verification.CampaignAssetBuild.IsReviewBuild(report))" + ret), encoding="utf8")
        for name in ("ProjectSettings.asset", "EditorBuildSettings.asset"):
            preserve(GAME / "ProjectSettings" / name)
        args = [str(ENGINE / "Unity.exe"), "-batchmode", "-nographics", "-quit", "-buildTarget", "Android",
                "-projectPath", str(GAME), "-giCustomCacheLocation", str(WORK / "GiCache"), "-executeMethod",
                "HeartOfTheRain.Verification.CampaignAssetBuild.Run", "-logFile", str(out / "Unity.log")]
        subprocess.run(args, env=env, check=True, creationflags=subprocess.CREATE_NO_WINDOW)
    finally:
        subprocess.run(toolctl + ["restore-tools", str(out / "ToolsBefore.json"), str(out / "ToolsAfter.json")], env=env)
        for target, previous in archived.items():
            if previous.exists():
                shutil.copy2(previous, target)
            else:
                target.unlink(missing_ok=True)
        if package_dir.resolve().parent == (GAME / "Assets/HeartOfTheRain/Verification/ChapterTwoAndroid20261124").resolve():
            if package_dir.exists():
                shutil.move(str(package_dir), run / "ProbeSource")
            package_dir.with_suffix(".meta").unlink(missing_ok=True)
    receipt = json.loads((out / "UnityExportReceipt.json").read_bytes())
    if receipt["status"] != "PASS_CAMPAIGN_ASSET_QA_PLAYER_EXPORT" or receipt["errors"] or receipt["loggedErrors"]:
        raise RuntimeError(receipt)
    gradle = KIT / "Tools/gradle/lib/gradle-launcher-9.3.1.jar"
    with (out / "Gradle.log").open("w") as log:
        subprocess.run([str(KIT / "OpenJDK/bin/java.exe"), "-cp", str(gradle), "org.gradle.launcher.GradleMain",
                        "-Dorg.gradle.jvmargs=-Xmx1536m", "--offline", "--no-daemon", "--max-workers=1",
                        "--no-configuration-cache", ":launcher:assembleDebug"], cwd=run / "Gradle", env=env,
                       stdout=log, stderr=subprocess.STDOUT, check=True)
    apk = run / "CampaignAssetReview.apk"
    shutil.copy2(run / "Gradle/launcher/build/outputs/apk/debug/launcher-debug.apk", apk)
    write(out / "Apk.json", {"apk": str(apk), "sha256": sha(apk), "package": package,
                             "unity": receipt["unity"], "compiledInputsSHA256": sha(out / "CompiledInputs.json")})
    # The ~3 GB Gradle export is only an intermediate: the APK is copied out and hashed above, and no later step
    # reads the export. Remove it so review builds do not fill F:. Set HOTR_KEEP_GRADLE_EXPORT=1 to keep it.
    if os.environ.get("HOTR_KEEP_GRADLE_EXPORT") != "1" and apk.is_file() and sha(apk) == json.loads((out / "Apk.json").read_bytes())["sha256"]:
        export = run / "Gradle"
        if export.parent == run and run.parent == WORK:
            shutil.rmtree(export, ignore_errors=True)
            print(f"Removed Gradle export {export}", flush=True)
    print(apk, flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    parser.add_argument("--manual-board", action="store_true")
    args = parser.parse_args()
    build(args.output.resolve(), args.manual_board)
