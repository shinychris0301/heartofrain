"""Build Golden Heart's campaign update in the existing RuStore Android projection."""
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[2]
PROJECT = Path("E:/HOTR_BuildTemp/GoldenHeartFullQA371/Game")
WORK = Path("E:/HOTR_BuildTemp/IntegratedCampaign361")
ENGINE = Path("E:/HeartRainUnity6LTS95/6000.3.27f1/Editor")
KIT = ENGINE / "Data/PlaybackEngines/AndroidPlayer"
SOURCE = ROOT / "Unity/Assets"
GAME = SOURCE / "HeartOfTheRain"
PACKAGE = "com.heartoftherain.game"
CERT = "7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d"
CODE = 402
VERSION = "0.9.213"
HOME_ART_IMPORTERS = {Path(f"HeartOfTheRain/Resources/GoldenHeart/ChapterIllustrations/Chapter{n:03d}.jpg.meta") for n in (3,4)}
APK = ROOT / f"Release/RuStore/Builds/GoldenHeart_{VERSION}_{CODE}.apk"
REPORT = ROOT / f"Verification/Campaign/Release{CODE}"
sys.path.insert(0, str(ROOT / "Release/Signing"))
import manage_release_signing as signing


def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def write(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def scrub(run, gradle, password):
    token=password.encode("ascii")
    candidates=[*gradle.rglob("*.gradle"),*gradle.rglob("*.properties"),*run.glob("*.log")]
    for f in candidates:
        if f.is_file():
            raw=f.read_bytes()
            if token in raw:f.write_bytes(raw.replace(token,b"REDACTED"))


def campaign_inputs():
    previous = json.loads((ROOT / "Verification/Evidence/RuStoreFull360/SourceHashes.json").read_bytes())
    files = {SOURCE / row["path"] for row in previous}
    manifest = ROOT / "Verification/Campaign/Chapter2Draft/ReferenceReview073_100/CaptureManifest.json"
    files.update(ROOT / row["path"] for row in json.loads(manifest.read_bytes())["renderingFiles"]
                 if row["path"].startswith("Unity/Assets/") and "/Verification/" not in row["path"])
    for area in ("M46", "M47", "M48", "Boosters"):
        files.update(p for p in (GAME / area).rglob("*") if p.is_file()
                     and not {"Editor", "Scenes", "HOTR_Playtests"}.intersection(p.relative_to(GAME).parts))
    # Stage each application's runtime partials together. UI changes from the
    # preceding release depend on social and wallet contracts outside gameplay.
    files.update(p for p in (GAME/"App").rglob("*.cs") if "Editor" not in p.relative_to(GAME).parts)
    for folder in (GAME / "Resources").glob("HOTR_LegacyLevels*"):
        if folder.is_dir():
            files.update(p for p in folder.rglob("*") if p.is_file())
    files.add(GAME / "App/RuStore/Editor/RuStoreReleasePreflight.cs")
    # Unity compiles the editor assembly in the warm projection before building the player.
    # Stage the current server fixture alongside its changed reward session API.
    files.add(GAME / "App/ServerGameplay/Editor/ServerGameplay83HttpVerification.cs")
    files.update(GAME / path for path in (
        "App/Home/HomePageAssets.asset", "App/FirstStart/Scenes/M65_First_Start.unity",
        "App/Settings/GameplaySettingsAssets.asset",
        "App/Celebrations/Resources/M67_CelebrationAssets.asset",
        "App/Celebrations/Fonts/Lobster_Victory_Title_Bitmap.asset",
        "App/Celebrations/Fonts/Lobster-Regular.ttf",
        "Branding/Fonts/OptionF/OptionFBitmapOutline.shader",
        "App/Home/Resources/HOTR_HomeEventBody.shader", "App/Home/Resources/HOTR_HomeEventBody.shader.meta",
        "App/Home/Art/R4_Daily.png", "App/Home/Art/R4_Cup.png", "App/Home/Art/R4_Wellworks.png",
        "App/Home/Art/R4_Team.png", "App/Home/Art/R3_Medallion.png", "App/Home/Art/PrizeWheelHomeIllustration.png",
        "App/Home/Art/R3_Wellworks.png", "App/Home/Art/R3_Cup.png", "App/Home/Art/R3_Gift.png",
        "App/Home/Art/R3_Teams.png", "App/Home/Art/R3_Ribbon.png", "App/Home/Art/R3_Header.png",
        "App/Home/Art/Rewarded_Video_Icon.png",
        "App/Celebrations/Resources/M68_RuntimeAssets.asset", "App/PreLevel/PreLevelAssets.asset",
        "App/Profile/Resources/HOTR_DailyGift/LaunchChest.png",
        "App/PreLevel/Audio/Start_Gameplay.wav", "App/PreLevel/Audio/Booster_Select.wav",
        "M68Celebration/Art/Celebration_Halo.png", "M68Celebration/Data/Effects_Design.json",
        "M68Celebration/Data/Effects_Timeline.json",
        "Resources/GoldenHeart/ChapterIllustrations/Chapter003.jpg","Resources/GoldenHeart/ChapterIllustrations/Chapter004.jpg"))
    files.update(GAME / f"App/Home/Resources/HomeEventMatte_{event}.bytes{suffix}"
                 for event in ("daily", "wellworks", "cup", "team") for suffix in ("", ".meta"))
    files.update(GAME / f"Resources/GoldenHeart/ChapterIllustrations/Chapter{n:03d}.jpg" for n in range(5, 11))
    files.add(SOURCE / "StreamingAssets/ThirdPartyNotices/Lobster-OFL.txt")
    files.update(p for p in (GAME / "M68Celebration/Resources/M68Dariya").rglob("*")
                 if p.is_file() and p.suffix in (".png", ".shader"))
    for file in list(files):
        if file.suffix != ".meta" and file.with_name(file.name+".meta").is_file():
            files.add(file.with_name(file.name+".meta"))
        for parent in file.parents:
            if parent == SOURCE:
                break
            meta = parent.with_name(parent.name+".meta")
            if meta.is_file():
                files.add(meta)
    return sorted(files)


def main():
    if APK.exists():
        raise FileExistsError(APK)
    REPORT.mkdir(parents=True, exist_ok=True)
    WORK.mkdir(parents=True, exist_ok=True)
    run = Path(tempfile.mkdtemp(prefix="Build-", dir=WORK))
    temp = run/"Temp"
    temp.mkdir()
    for name in ("TMP", "TEMP", "TMPDIR"):
        os.environ[name] = str(temp)
    config = json.loads((ROOT / ".runtime/Release360/direct-live-360.json").read_bytes())
    if (config["packageName"], config["environment"], config["signingCertificateSha256"]) != (PACKAGE,"production",CERT):
        raise ValueError("Unexpected previous release configuration")
    config["versionCode"] = CODE
    write(run/"direct-live.json", config)
    settings = ROOT/"Unity/ProjectSettings/ProjectSettings.asset"
    project_settings = settings.read_text(encoding="utf-8-sig")
    if f"  AndroidBundleVersionCode: {CODE}\n" not in project_settings or f"  bundleVersion: {VERSION}\n" not in project_settings:
        raise ValueError("Canonical project version differs from the requested build")
    provider = PROJECT/"Assets/HeartOfTheRain/Resources/HOTR_Advertising/Configuration.json"
    defines = (PROJECT/"Assets/csc.rsp").read_text(encoding="utf-8-sig")
    if "HOTR_DIRECT_LIVE293" not in defines or "HOTR_INTERNAL_LEVEL_PREVIEW264" in defines:
        raise ValueError("Expected the qualified direct-live project")
    private = Path(os.environ["LOCALAPPDATA"])/"HeartOfTheRain/ReleaseSigning/RuStore"
    password = signing.local_password(private)
    jdk = KIT/"OpenJDK"
    if signing.verify(private,jdk,password)["sha256"] != CERT:
        raise ValueError("Release certificate mismatch")
    env = os.environ.copy()
    env.update(HOTR_RELEASE_SIGNING_PASSWORD=password,HOTR_RELEASE_KEYSTORE=str(private/"heartoftherain-release.keystore"),
               HOTR_RUSTORE_RELEASE_CONFIG=str(run/"direct-live.json"),HOTR_DIRECT137_VERSION=VERSION,
               HOTR_DIRECT137_APK=str(APK),HOTR_DIRECT137_OUT=str(run),HOTR_BUILD_CHANNEL="direct_live",
               GRADLE_USER_HOME="E:/HOTR_FontGradleCache",JAVA_HOME=str(jdk),ANDROID_HOME="E:/AndroidDev/Sdk",
               ANDROID_USER_HOME=str(WORK/"AndroidUser"),JAVA_TOOL_OPTIONS=f"-Duser.home={WORK/'JavaHome'} -Djava.io.tmpdir={temp}")
    for name in ("HOTR_SERVER_GAMEPLAY_CONFIG","HOTR_SHOP_CHECKOUT86_CONFIG","ANDROID_SDK_HOME"):
        env.pop(name,None)
    for folder in ("AndroidUser","JavaHome","GI"):
        (WORK/folder).mkdir(exist_ok=True)
    backup = run/"Before"
    changed = {}
    directories = set()
    def remember(dest):
        if dest in changed:
            return
        old = backup/dest.relative_to(PROJECT)
        if dest.is_file():
            old.parent.mkdir(parents=True,exist_ok=True)
            shutil.copy2(dest,old)
            changed[dest]=old
        else:
            changed[dest]=None
        for directory in dest.parents:
            if directory.exists():
                break
            directories.add(directory)
        dest.parent.mkdir(parents=True,exist_ok=True)
    quarantine = PROJECT/"Assets/HeartOfTheRain/Verification/Review470"
    isolated = []
    gradle = PROJECT/"Library/Bee/Android/Prj/IL2CPP/Gradle"
    try:
        staged = {}
        for file in campaign_inputs():
            rel=file.relative_to(SOURCE)
            dest=PROJECT/"Assets"/rel
            if file.suffix==".meta" and dest.exists():
                guid = re.search(rb"(?m)^guid: ([a-f0-9]{32})",file.read_bytes())
                if not guid or guid.group() not in dest.read_bytes():
                    raise ValueError(f"Asset GUID differs for {rel}")
                # The canal painting now supplies a Sprite subasset for Home and the finale.
                # Stage that importer while retaining the projection's other platform overrides.
                if rel not in HOME_ART_IMPORTERS:
                    continue
            checksum=sha(file)
            if not dest.is_file() or sha(dest)!=checksum:
                remember(dest)
                shutil.copy2(file,dest)
            if file.suffix!=".meta" or rel in HOME_ART_IMPORTERS:
                staged[rel.as_posix()]=checksum
        write(run/"Inputs.json",staged)
        remember(provider)
        for name in ("EditorBuildSettings.asset","ProjectSettings.asset"):
            dest=PROJECT/"ProjectSettings"/name
            remember(dest)
            if name=="EditorBuildSettings.asset":
                shutil.copy2(settings.with_name(name),dest)
            else:
                product=re.search(r"(?m)^  productName: [^\r\n]+",project_settings).group()
                data=dest.read_bytes()
                result,count=re.subn(rb"(?m)^  productName: [^\r\n]+",lambda _:product.encode(),data)
                if count!=1:raise ValueError("Product-name field missing")
                dest.write_bytes(result)
        for item in (quarantine,quarantine.with_suffix(".meta")):
            if item.exists():
                target=run/"Excluded"/item.name
                target.parent.mkdir(exist_ok=True)
                item.rename(target)
                isolated.append((item,target))
        print(f"Building {VERSION} ({CODE}) with {len(staged)} checked source inputs in {run}",flush=True)
        subprocess.run([str(ENGINE/"Unity.exe"),"-batchmode","-nographics","-projectPath",str(PROJECT),
                        "-buildTarget","Android","-giCustomCacheLocation",str(WORK/"GI"),"-executeMethod",
                        "HeartOfTheRain.App.RuStore.Editor.DirectSandboxBuild137.Run","-logFile",str(run/"Unity.log")],
                       cwd=PROJECT,env=env,check=True,creationflags=subprocess.CREATE_NO_WINDOW)
    finally:
        env.pop("HOTR_RELEASE_SIGNING_PASSWORD",None)
        try:
            scrub(run,gradle,password)
        finally:
            for dest,old in changed.items():
                if old:shutil.copy2(old,dest)
                else:dest.unlink(missing_ok=True)
            for directory in sorted(directories,key=lambda p:len(p.parts),reverse=True):
                if directory.is_dir() and not any(directory.iterdir()):directory.rmdir()
            for old,new in isolated:new.rename(old)
    verify(run)


def verify(run):
    if run.resolve().parent!=WORK.resolve():raise ValueError("Unrecognized release workspace")
    env=os.environ.copy()
    env.update(JAVA_HOME=str(KIT/"OpenJDK"),JAVA_TOOL_OPTIONS=f"-Duser.home={WORK/'JavaHome'} -Djava.io.tmpdir={run/'Temp'}")
    gradle=PROJECT/"Library/Bee/Android/Prj/IL2CPP/Gradle"
    native=json.loads((run/"Native.json").read_bytes())
    if (native["status"],native["versionCode"],native["errors"],native["development"],native["apkSha256"])!=(
            "PASS_DIRECT_LIVE293",CODE,0,False,sha(APK)):
        raise ValueError("Unity release receipt does not match APK")
    sdk=KIT/"SDK/build-tools/36.0.0"
    def inspect(tool,*args):
        return subprocess.check_output([str(sdk/tool),*map(str,args)],env=env,stderr=subprocess.STDOUT,encoding="utf8",errors="replace")
    badging=inspect("aapt.exe","dump","badging",APK)
    if any(x not in badging for x in [f"name='{PACKAGE}' versionCode='{CODE}' versionName='{VERSION}'",
            "targetSdkVersion:'36'","sdkVersion:'26'","native-code: 'arm64-v8a'"]) or "application-debuggable" in badging:
        raise ValueError("APK manifest verification failed")
    if CERT not in inspect("apksigner.bat","verify","--print-certs",APK).lower():raise ValueError("APK signer differs")
    inspect("zipalign.exe","-c","-P","16","4",APK)
    write(REPORT/"Build.json",dict(package=PACKAGE,version=VERSION,versionCode=CODE,sha256=sha(APK),bytes=APK.stat().st_size,
          certificate= CERT,arm64=True,aligned16KB=True,debuggable=False,unity="6000.3.27f1",errors=native["errors"],warnings=native["warnings"]))
    # This export is generated solely for the verified APK. Keep the APK, native build logs and source receipts.
    if gradle.exists() and gradle.resolve()==PROJECT.resolve()/"Library/Bee/Android/Prj/IL2CPP/Gradle":
        shutil.rmtree(gradle)
    print(APK,flush=True)


if __name__=="__main__":
    if len(sys.argv)==3 and sys.argv[1]=="--verify":
        verify(Path(sys.argv[2]))
    else:main()
