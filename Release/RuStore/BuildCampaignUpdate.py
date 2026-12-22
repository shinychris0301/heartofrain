"""Build Golden Heart's campaign update in the existing RuStore Android projection."""
from contextlib import contextmanager
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile
import winreg

ROOT = Path(__file__).resolve().parents[2]
VOLUME = Path(ROOT.anchor)
BUILD_ROOT = VOLUME / "HOTR_BuildTemp"
PROJECT = BUILD_ROOT / "GoldenHeartFullQA371/Game"
WORK = BUILD_ROOT / "IntegratedCampaign361"
ENGINE = VOLUME / "HeartRainUnity6LTS95/6000.3.27f1/Editor"
KIT = ENGINE / "Data/PlaybackEngines/AndroidPlayer"
SOURCE = ROOT / "Unity/Assets"
GAME = SOURCE / "HeartOfTheRain"
PACKAGE = "com.heartoftherain.game"
CERT = "7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d"
CODE = 427
VERSION = "0.9.238"
GAMEPLAY_REFRESH = GAME / "Gameplay/Art/Refresh403"
CHAPTER_FIVE_ART = GAME / "Resources/HOTR_ChapterFive"
CHAPTER_EIGHT_ART = GAME / "Resources/HOTR_ChapterEight"
CHAPTER_NINE_ART = GAME / "Resources/HOTR_ChapterNine"
CHAPTER_TEN_ART = GAME / "Resources/HOTR_ChapterTen"
REVISION_R2 = GAME / "Gameplay/Art/RevisionR2/Resources/HOTR_GameplayR2"
M48_TEXTURES = GAME / "M48/Resources/M48Textures"
RETIRED_GAMEPLAY_ART = {
    REVISION_R2 / "Tiles/Tile_Leaf.png": "0760a739519e53a2a67716c0dd767cac",
    REVISION_R2 / "Tiles/Tile_Heart.png": "4db0c0a16d765e0283c4b4206e433350",
    REVISION_R2 / "Tiles/Tile_Sun.png": "8e48186597c55ba6acc8798e99af0633",
    REVISION_R2 / "Tiles/Tile_WaterDrop.png": "b11a3f9e8f2d57f8bdcc20427308388e",
    REVISION_R2 / "PowerUps/Power_Bomb.png": "b88d344fce7c59ffa33172d177acee69",
    REVISION_R2 / "PowerUps/Power_GoldenSeeker.png": "4332873918fa5cf680044518928fc6d2",
    REVISION_R2 / "PowerUps/Power_RainbowOrb.png": "74ee4cf35c7f55d0b82605dd2660702c",
    REVISION_R2 / "PowerUps/Power_RainSeeker.png": "3e5f9214b1255c59b8d0a724eeb5ca48",
    REVISION_R2 / "PowerUps/Power_Rocket_H.png": "925cafda746d558d91d5b1920be2e1a6",
    REVISION_R2 / "PowerUps/Power_Rocket_V.png": "16fcee2ca6f65aea88db356cbbef9d68",
    REVISION_R2 / "PowerUps/Power_SuperOrb.png": "bc50e5e3e4ef5330a99a8414376431f4",
    REVISION_R2 / "Boosters/Booster_ChannelRam.png": "515df4af0dad5eca9f83f9d5218087e6",
    REVISION_R2 / "Boosters/Booster_DariasAtlas.png": "225c390386d453fd9afc9ed81a26c836",
    REVISION_R2 / "Boosters/Booster_MasonsHammer.png": "941e7bfcdb3d522aa9c1f2e6ec939b18",
    REVISION_R2 / "Boosters/Booster_WoodcuttersAxe.png": "a581d3e6a8f357f1acf09a57541eba6f",
    M48_TEXTURES / "e17816c24d815a308c13f6b045bed3aa.png": "90966457f1ff5380953df0a7b8d9c662",
    M48_TEXTURES / "0131e6eea9585125b54cdf904db6dc4a.png": "279f2ccbf0115390b53cac53c01f0f99",
    M48_TEXTURES / "52f9d7ce752657ee86e7884d8ae4d271.png": "4a0666b2124254858d5c607c72d4b381",
    M48_TEXTURES / "e8628db9872c5418836ed8d99afb3072.png": "716c605f55b15fc39c264ea6aa43467b",
    M48_TEXTURES / "d7e33e5ca0375406a5f1ab0108e98aac.png": "62c614228cde5dc2987f41e688ab1787",
    M48_TEXTURES / "c2de4f2020235a648ebf03e95bfebb16.png": "d0c01a25953652af8f21acdc7dc171ca",
    M48_TEXTURES / "3b83193b2e2153809f45f5ebf57ee9ff.png": "715fac4d5f305e439992f017b871bec6",
    M48_TEXTURES / "261e8f30056654fab60e04fef6bde457.png": "55b4cd1b1aac5896ab2689c97e21b144",
    M48_TEXTURES / "e0d1655f7f4c57448f9fdec274867a0a.png": "4c64269546705c71a5b656ae04d36d46",
    M48_TEXTURES / "0dcacbe2fc475380a4766bd1153863b5.png": "7ea47b707d91599fa05b936ea2d1f3d5",
}
RESTORED_GAMEPLAY_SPRITES = (
    "Tiles/Tile_Leaf.png",
    "Tiles/Tile_Heart.png",
    "Tiles/Tile_Sun.png",
    "Tiles/Tile_WaterDrop.png",
    "PowerUps/Power_Bomb.png",
    "PowerUps/Power_GoldenSeeker.png",
    "PowerUps/Power_RainbowOrb.png",
    "PowerUps/Power_RainSeeker.png",
    "PowerUps/Power_Rocket_H.png",
    "PowerUps/Power_Rocket_V.png",
    "PowerUps/Power_SuperOrb.png",
)
# Journey shares the available chapter and frontier sprites with Home.
CHAPTER_ART = Path("HeartOfTheRain/Resources/GoldenHeart/ChapterIllustrations")
HOME_ART = {CHAPTER_ART / f"Chapter{n:03d}.jpg" for n in range(3, 11)} | {CHAPTER_ART / "Chapter011.png"}
HOME_ART_IMPORTERS = {image.with_name(image.name + ".meta") for image in HOME_ART}
FRONTEND_ART_INPUTS = (
    "App/PreLevel/PreLevelAssets.asset",
    "App/PreLevel/Runtime/HomeLevelFlow.cs",
    "App/FirstStart/FirstStartAssets.asset",
    "App/FirstStart/Runtime/FirstStartPage.cs",
    "App/FirstStart/Runtime/PracticeBoardView.cs",
    "App/GameplayLoadingDesign/GameplayLoadingAssets.cs",
    "App/GameplayLoadingDesign/GameplayLoadingPage.cs",
    "App/GameplayLoadingDesign/GameplayLoadingText.cs",
    "Resources/HOTR_GameplayLoading/Design.asset",
    "App/DailyGiftDesign/DailyGiftDesignAssets.cs",
    "App/DailyGiftDesign/DailyGiftDesignLayout.cs",
    "App/WellworksDesign/WellworksDesignLayout.cs",
    "Resources/HOTR_DailyGift/Design.asset",
    "Resources/HOTR_Wellworks/Design.asset",
    "Resources/HOTR_NoMoves/Design.asset",
    "App/NoMovesDesign/Generated/ContinueOverlay_R3.prefab",
    "App/NoMovesDesign/Art/NM_Dariya_Disappointed.png",
    "App/NoMovesDesign/Art/NM_Dariya_Disappointed.png.meta",
    "App/Settings/Art/GameplaySettingsExit.mat",
    "App/Settings/Art/EnamelAudioActive.mat",
    "App/Settings/Art/EnamelAudioMuted.mat",
    "App/Settings/Art/EnamelBoosterClose.mat",
    "App/Settings/Art/EnamelControl.shader",
    "App/Settings/Art/EnamelExit.mat",
    "App/Settings/Art/SettingsControl.png",
    "App/Settings/Art/SettingsGear.png",
    "App/Home/Resources/HOTR_BlueSwatch395.shader",
)
STARTER_PORTRAITS = tuple(Path(f"App/PreLevel/Art/GameplayIdle_{name}.png")
                          for name in ("Rocket", "Bomb", "RainbowOrb", "GoldenSeeker"))
STARTER_PORTRAIT_IMPORTERS = {Path("HeartOfTheRain") / path.with_suffix(".png.meta")
                              for path in STARTER_PORTRAITS}
UI_PORTRAIT_IMPORTERS = STARTER_PORTRAIT_IMPORTERS | {
    Path("HeartOfTheRain/App/NoMovesDesign/Art/NM_Dariya_Disappointed.png.meta"),
}
CONTROL_ART_IMPORTERS = {Path(f"HeartOfTheRain/App/Settings/Art/{name}.png.meta") for name in ("SettingsControl", "SettingsGear")}
APK = ROOT / f"Release/RuStore/Builds/GoldenHeart_{VERSION}_{CODE}.apk"
REPORT = ROOT / f"Verification/Campaign/Release{CODE}"
sys.path.insert(0, str(ROOT / "Release/Signing"))
import manage_release_signing as signing


def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def write(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def staging_files(root):
    if root.resolve() != root or not root.is_dir():
        return None
    files = set()
    pending = [root]
    while pending:
        for item in pending.pop().iterdir():
            if item.resolve() != item:
                return None
            if item.is_dir():
                pending.append(item)
            elif item.is_file():
                files.add(item)
            else:
                return None
    return files


def discard_restored_staging(run, changed):
    if run.resolve() != run or run.parent != WORK.resolve() or not run.name.startswith("Build-"):
        raise ValueError("Unrecognized release workspace")
    removed = {}
    backup = run / "Before"
    copies = {old: dest for dest, old in changed.items() if old is not None}
    if backup.exists() and staging_files(backup) == copies.keys() and all(
        dest.is_file() and dest.resolve() == dest and sha(old) == sha(dest) for old, dest in copies.items()
    ):
        removed["Before"] = sum(old.stat().st_size for old in copies)
        shutil.rmtree(backup)
    excluded = run / "Excluded"
    if excluded.exists() and staging_files(excluded) == set():
        shutil.rmtree(excluded)
        removed["Excluded"] = 0
    return {"removedLogicalBytes": removed, "rollbackRetained": backup.exists(),
            "quarantineRetained": excluded.exists()}


def scrub(run, gradle, password):
    token = password.encode("ascii")
    if not token:
        raise ValueError("Missing signing token for redaction")
    mask = b"*" * len(token)
    candidates = [*gradle.rglob("*.gradle"), *gradle.rglob("*.properties"), *run.glob("*.log")]
    for file in candidates:
        if not file.is_file():
            continue
        raw = file.read_bytes()
        offset = raw.find(token)
        if offset < 0:
            continue
        # A failed disk write must not truncate the Gradle inputs or the log.
        with file.open("r+b") as stream:
            while offset >= 0:
                stream.seek(offset)
                stream.write(mask)
                offset = raw.find(token, offset + len(token))


@contextmanager
def stock_android_sdk():
    # Unity 2022 and Unity 6 share the external SDK preference on this host.
    # Keep the qualified release SDK selected only while the release editor runs.
    sdk = str(KIT / "SDK")
    if not (KIT / "SDK/platforms/android-36/android.jar").is_file():
        raise FileNotFoundError("The qualified Unity 6 Android SDK is unavailable")
    registry = r"Software\Unity Technologies\Unity Editor 5.x"
    access = winreg.KEY_QUERY_VALUE | winreg.KEY_SET_VALUE
    with winreg.OpenKey(winreg.HKEY_CURRENT_USER, registry, 0, access) as key:
        names = [winreg.EnumValue(key, index)[0] for index in range(winreg.QueryInfoKey(key)[1])]
        sdk_keys = [name for name in names if re.fullmatch(r"AndroidSdkRoot(?:_h\d+)?", name)]
        if len(sdk_keys) != 1:
            raise ValueError("Could not identify the external Android SDK preference")
        name = sdk_keys[0]
        previous, kind = winreg.QueryValueEx(key, name)
        if kind == winreg.REG_BINARY:
            sdk = sdk.encode("utf-8") + b"\0"
        elif kind != winreg.REG_SZ:
            raise ValueError("Unexpected Android SDK preference format")
        winreg.SetValueEx(key, name, 0, kind, sdk)
        try:
            yield
        finally:
            if winreg.QueryValueEx(key, name) == (sdk, kind):
                winreg.SetValueEx(key, name, 0, kind, previous)


def restored_gameplay_art():
    if CODE < 412:
        return set()
    return {REVISION_R2 / path for path in RESTORED_GAMEPLAY_SPRITES}


def campaign_level_count():
    # Frozen submissions carry the frontier from their own runtime source.
    progression = GAME / "App/Profile/Runtime/CampaignProgression.cs"
    [maximum] = re.findall(r"public const int MaxSupportedLevel\s*=\s*(\d+);",
                           progression.read_text(encoding="utf-8-sig"))
    return int(maximum)


def campaign_inputs():
    previous = json.loads((ROOT / "Verification/Evidence/RuStoreFull360/SourceHashes.json").read_bytes())
    files = {SOURCE / row["path"] for row in previous}
    manifest = ROOT / "Verification/Campaign/Chapter2Draft/ReferenceReview073_100/CaptureManifest.json"
    files.update(ROOT / row["path"] for row in json.loads(manifest.read_bytes())["renderingFiles"]
                 if row["path"].startswith("Unity/Assets/") and "/Verification/" not in row["path"])
    for area in ("M46", "M47", "M48", "Boosters"):
        files.update(p for p in (GAME / area).rglob("*") if p.is_file()
                     and not {"Editor", "Scenes", "HOTR_Playtests"}.intersection(p.relative_to(GAME).parts))
    # The tile mipmap importer runs at build time. Its authored levels and the
    # runtime animation assets must be imported together in the projection.
    files.update(p for p in GAMEPLAY_REFRESH.rglob("*")
                 if p.is_file() and p.suffix in {".bytes", ".cginc", ".cs", ".meta", ".png", ".shader"})
    files.update(restored_gameplay_art())
    if CODE >= 411:
        files.update(GAME / path for path in FRONTEND_ART_INPUTS)
    if CODE >= 413:
        files.update(GAME / path for path in STARTER_PORTRAITS)
    if CODE >= 422:
        files.update(SOURCE / path for path in HOME_ART_IMPORTERS)
    # Stage each application's runtime partials together. UI changes from the
    # preceding release depend on social and wallet contracts outside gameplay.
    files.update(p for p in (GAME/"App").rglob("*.cs") if "Editor" not in p.relative_to(GAME).parts)
    files.update(CHAPTER_FIVE_ART.glob("*.png"))
    files.update((GAME / "Resources/HOTR_ChapterSix").glob("*.png"))
    files.update((GAME / "Resources/HOTR_ChapterSeven").glob("*.png"))
    files.update(p for p in CHAPTER_EIGHT_ART.glob("*") if p.is_file())
    files.update(p for p in CHAPTER_NINE_ART.glob("*") if p.is_file())
    files.update(p for p in CHAPTER_TEN_ART.glob("*") if p.is_file())
    files.add(GAME / "App/Launch/Art/GoldenHeart_Loading.png")
    for folder in (GAME / "Resources").glob("HOTR_LegacyLevels*"):
        if folder.is_dir():
            files.update(p for p in folder.rglob("*") if p.is_file())
    files.add(GAME / "App/RuStore/Editor/RuStoreReleasePreflight.cs")
    # Unity compiles the editor assembly in the warm projection before building the player.
    # Stage the current server fixture alongside its changed reward session API.
    files.add(GAME / "App/ServerGameplay/Editor/ServerGameplay83HttpVerification.cs")
    files.update(GAME / path for path in (
        "App/Home/HomePageAssets.asset", "App/FirstStart/Scenes/M65_First_Start.unity",
        "App/FirstStart/FirstStartAssets.asset",
        "App/Journey/JourneyAssets.asset", "App/Journey/Data/JourneyCatalog.json",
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
        "Resources/HOTR_GameplayLoading/Design.asset", "Resources/HOTR_DailyGift/Design.asset",
        "Resources/HOTR_Wellworks/Design.asset",
        "App/Profile/Resources/HOTR_DailyGift/LaunchChest.png",
        "App/PreLevel/Audio/Start_Gameplay.wav", "App/PreLevel/Audio/Booster_Select.wav",
        "M68Celebration/Art/Celebration_Halo.png", "M68Celebration/Data/Effects_Design.json",
        "M68Celebration/Data/Effects_Timeline.json"))
    files.update(GAME / f"App/Home/Resources/HomeEventMatte_{event}.bytes{suffix}"
                 for event in ("daily", "wellworks", "cup", "team") for suffix in ("", ".meta"))
    files.update(SOURCE / image for image in HOME_ART)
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
    retired = set(RETIRED_GAMEPLAY_ART) - restored_gameplay_art()
    retired.update(file.with_suffix(".png.meta") for file in tuple(retired))
    # This editor-only reference fixture is coupled to the native QA project.
    # The qualified release projection already contains its matching editor assembly inputs.
    fixture = GAME / "Verification/Editor/ChapterFinalePortraitPlayVerification.cs"
    return sorted(files - retired - {fixture, fixture.with_suffix(".cs.meta")})


def checked_campaign_inputs():
    inputs = campaign_inputs()
    missing = [file for file in inputs if not file.is_file()]
    if missing:
        raise FileNotFoundError(f"Missing campaign source input: {missing[0]}")

    catalog = GAME / "M48/M48Chapter01Boards.asset"
    level_bindings = catalog.read_text(encoding="utf-8").split("  levels:\n", 1)[1].split("  surfaces:\n", 1)[0]
    guids = re.findall(r"guid: ([a-f0-9]{32})", level_bindings)
    level_count = campaign_level_count()
    if len(guids) != level_count or len(set(guids)) != level_count:
        raise ValueError(f"The live board catalog must bind {level_count} distinct levels")
    included = set(inputs)
    for level, guid in enumerate(guids, 1):
        chapter = (level - 1) // 50 + 1
        level_id = f"C{chapter:02d}_L{level:03d}"
        definition = GAME / f"M47/Data/Levels/{level_id}.json"
        meta = definition.with_suffix(".json.meta")
        if definition not in included or meta not in included or not re.search(
                rf"(?m)^guid: {guid}$", meta.read_text(encoding="utf-8")):
            raise ValueError(f"Wrong live board binding for Level {level}")
        data = json.loads(definition.read_bytes())
        if (data["id"], data["globalLevel"]) != (level_id, level):
            raise ValueError(f"Wrong live board identity for Level {level}")

    refresh = GAMEPLAY_REFRESH / "Resources/HOTR_GameplayRefresh403"
    required = [GAMEPLAY_REFRESH / "Editor/GoldenHeartTileTexturePostprocessor.cs",
                GAMEPLAY_REFRESH / "Editor/TileMipmaps/TileColorGrades.bytes",
                refresh / "PowerUps/PowerUp_RainbowSwirl.png",
                GAME / "M46/Runtime/GameplayApprovedPowerEffects.cs",
                GAME / "M46/Runtime/GameplayOrbCombinations.cs",
                GAME / "M46/Runtime/GameplayRefreshArt.cs",
                GAME / "M47/Runtime/GameplayApprovedPowerRenderer.cs"]
    required.extend(CHAPTER_FIVE_ART / f"{key}.png" for key in ("riverfish_free", "bloom", "spiketrap_raised"))
    if level_count >= 261:
        for key in ("mummy_1", "mummy_2", "mummy_3", "mummy_band", "mummy_free"):
            sprite = GAME / f"Resources/HOTR_ChapterSix/{key}.png"
            required.extend((sprite, sprite.with_suffix(".png.meta")))
    if level_count >= 301:
        for key in ("crownlion_1", "crownlion_2", "guardianCrown", "guardianBrass",
                    "diamondcase", "roseJewel", "diamondkey", "caseGlass", "rainKeyBow", "rainKeyTip", "rainKeyShaft"):
            sprite = GAME / f"Resources/HOTR_ChapterSeven/{key}.png"
            required.extend((sprite, sprite.with_suffix(".png.meta")))
    if CODE >= 411:
        required.extend(GAME / path for path in FRONTEND_ART_INPUTS)
    if level_count >= 351:
        for name in ("stormBell.png", "stormBellClosed.png", "stormBellNiche.png", "StormBellCharge.shader", "StormBellCharge.mat"):
            resource = CHAPTER_EIGHT_ART / name
            required.extend((resource, resource.with_name(resource.name + ".meta")))
    if level_count >= 401:
        for name in ("snow", "snow_figure", "blueprint", "blueprint_pin"):
            sprite = CHAPTER_NINE_ART / f"{name}.png"
            required.extend((sprite, sprite.with_suffix(".png.meta")))
    if level_count >= 451:
        for name in ("coop", "hen", "goldenegg", "feather"):
            sprite = CHAPTER_TEN_ART / f"{name}.png"
            required.extend((sprite, sprite.with_suffix(".png.meta")))
    if CODE >= 413:
        required.extend(GAME / path for path in STARTER_PORTRAITS)
        required.extend(SOURCE / path for path in STARTER_PORTRAIT_IMPORTERS)
    for path in restored_gameplay_art():
        meta = path.with_suffix(".png.meta")
        required.extend((path, meta))
        if not meta.is_file() or not re.search(
                rf"(?m)^guid: {RETIRED_GAMEPLAY_ART[path]}$", meta.read_text(encoding="utf-8-sig")):
            raise ValueError(f"Original gameplay sprite GUID differs for {path}")
    for tile in ("Tile_BlueDrop", "Tile_GoldenSun", "Tile_GreenLeaf", "Tile_RedHeart"):
        required.extend((refresh / f"Tiles/{tile}.png", GAMEPLAY_REFRESH / f"Editor/TileMipmaps/{tile}.bytes"))
    missing = [file for file in required if file not in included]
    if missing:
        raise FileNotFoundError(f"Missing gameplay design input: {missing[0]}")
    return inputs


def main():
    if ROOT.drive.upper() == "C:":
        raise ValueError("Release project and build outputs must stay off the system drive")
    if APK.exists():
        raise FileExistsError(APK)
    inputs = checked_campaign_inputs()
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
               GRADLE_USER_HOME=str(VOLUME/"HOTR_FontGradleCache"),UPM_CACHE_ROOT=str(WORK/"UPM"),
               GRADLE_RO_DEP_CACHE=str(VOLUME/"HOTR_GradleDependencies"),
               JAVA_HOME=str(jdk),ANDROID_HOME=str(KIT/"SDK"),ANDROID_SDK_ROOT=str(KIT/"SDK"),
               ANDROID_USER_HOME=str(WORK/"AndroidUser"),JAVA_TOOL_OPTIONS=f"-Duser.home={WORK/'JavaHome'} -Djava.io.tmpdir={temp}")
    for name in ("HOTR_SERVER_GAMEPLAY_CONFIG","HOTR_SHOP_CHECKOUT86_CONFIG","ANDROID_SDK_HOME"):
        env.pop(name,None)
    for folder in ("AndroidUser","JavaHome","GI","UPM"):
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

    def isolate(item):
        if item.exists():
            if item.resolve() != item:
                raise ValueError(f"Projection exclusion resolves outside its expected path: {item}")
            target = run / "Excluded" / item.relative_to(PROJECT)
            target.parent.mkdir(parents=True, exist_ok=True)
            item.rename(target)
            isolated.append((item, target))

    try:
        staged = {}
        restored = restored_gameplay_art()
        for file in inputs:
            rel=file.relative_to(SOURCE)
            dest=PROJECT/"Assets"/rel
            stage_importer = file.suffix == ".meta" and (
                rel in HOME_ART_IMPORTERS or rel in UI_PORTRAIT_IMPORTERS or rel in CONTROL_ART_IMPORTERS or file.is_relative_to(GAMEPLAY_REFRESH)
                or file.is_relative_to(CHAPTER_FIVE_ART) or file.is_relative_to(GAME / "Resources/HOTR_ChapterSix")
                or file.is_relative_to(GAME / "Resources/HOTR_ChapterSeven")
                or file.is_relative_to(CHAPTER_EIGHT_ART)
                or file.is_relative_to(CHAPTER_NINE_ART)
                or file.is_relative_to(CHAPTER_TEN_ART)
                or file.with_suffix("") in restored)
            if file.suffix==".meta" and dest.exists():
                guid = re.search(rb"(?m)^guid: ([a-f0-9]{32})",file.read_bytes())
                if not guid or guid.group() not in dest.read_bytes():
                    raise ValueError(f"Asset GUID differs for {rel}")
                # Stage shared Home/finale sprite importers and the authored gameplay mipmaps.
                # Other assets retain the qualified Android projection's import settings.
                if not stage_importer:
                    continue
            checksum=sha(file)
            if not dest.is_file() or sha(dest)!=checksum:
                remember(dest)
                shutil.copy2(file,dest)
            if file.suffix!=".meta" or stage_importer:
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
        for item in (quarantine, quarantine.with_suffix(".meta")):
            isolate(item)
        excluded = {file: guid for file, guid in RETIRED_GAMEPLAY_ART.items() if file not in restored}
        # The warm project still has the JPEG with the same GUID and Resources key.
        # Isolate it with its importer until the PNG has been unstaged.
        excluded[SOURCE / CHAPTER_ART / "Chapter011.jpg"] = "5c8cebc75e36400487c08b416063c5da"
        for file, guid in excluded.items():
            dest = PROJECT / "Assets" / file.relative_to(SOURCE)
            meta = dest.with_name(dest.name + ".meta")
            if dest.exists() or meta.exists():
                if not meta.is_file() or not re.search(rb"(?m)^guid: " + guid.encode("ascii") + rb"\r?$", meta.read_bytes()):
                    raise ValueError(f"Retired texture GUID differs for {dest.relative_to(PROJECT)}")
                isolate(dest)
                isolate(meta)
        write(run / "ExcludedAssets.json", {file.relative_to(SOURCE).as_posix(): guid
                                            for file, guid in excluded.items()})
        print(f"Building {VERSION} ({CODE}) with {len(staged)} checked source inputs in {run}",flush=True)
        with stock_android_sdk():
            unity = subprocess.run([str(ENGINE/"Unity.exe"),"-batchmode","-nographics","-projectPath",str(PROJECT),
                                    "-buildTarget","Android","-giCustomCacheLocation",str(WORK/"GI"),"-executeMethod",
                                    "HeartOfTheRain.App.RuStore.Editor.DirectSandboxBuild137.Run","-logFile",str(run/"Unity.log")],
                                   cwd=PROJECT,env=env,creationflags=subprocess.CREATE_NO_WINDOW)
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
    verify(run, unity.returncode, remove_gradle=True)
    write(run / "Cleanup.json", discard_restored_staging(run, changed))


def retained_gradle_apk(run, native, gradle):
    expected_failure = ("FAIL_DIRECT_SANDBOX137", PACKAGE, VERSION, CODE, 1, 0, "", False, False, True)
    if tuple(native[field] for field in ("status", "package", "version", "versionCode", "errors", "bytes",
                                          "apkSha256", "sandbox", "development", "customSigning")) != expected_failure:
        raise ValueError("Unity did not fail solely at the final APK copy")
    if native["error"] != "DirectSandboxBuildFailed":
        raise ValueError("Unexpected Unity build error")
    launcher = gradle / "launcher/build/outputs/apk/release/launcher-release.apk"
    if not launcher.is_file() or launcher.resolve() != launcher:
        raise ValueError("Expected the local Gradle release APK")
    if launcher.stat().st_mtime_ns < (run / "direct-live.json").stat().st_mtime_ns:
        raise ValueError("Gradle release APK predates this build")
    log = (run / "Unity.log").read_text(encoding="utf-8", errors="replace").replace("\\", "/")
    source, output = (re.escape(file.as_posix()) for file in (launcher, APK))
    copy_error = (rf"Copy '{source}' ->\s*'{output}'\s*"
                  rf"(?:System\.IO\.)?IOException: There is not enough space on the disk : '{output}'")
    if not re.search(copy_error, log, re.IGNORECASE) or not re.search(r"MoveFinalPackage\.CopyIfNewerAPKs\b", log):
        raise ValueError("Unity log does not identify the release APK copy failure")
    return launcher


def verify(run, unity_exit=None, remove_gradle=False):
    if run.resolve().parent!=WORK.resolve():raise ValueError("Unrecognized release workspace")
    env=os.environ.copy()
    env.update(JAVA_HOME=str(KIT/"OpenJDK"),JAVA_TOOL_OPTIONS=f"-Duser.home={WORK/'JavaHome'} -Djava.io.tmpdir={run/'Temp'}")
    gradle=PROJECT/"Library/Bee/Android/Prj/IL2CPP/Gradle"
    native=json.loads((run/"Native.json").read_bytes())
    recovered = native["status"] != "PASS_DIRECT_LIVE293"
    if recovered:
        if APK.exists() or unity_exit not in (1, None):
            raise ValueError("Unity did not leave a fresh APK destination for recovery")
        candidate = retained_gradle_apk(run, native, gradle)
    else:
        candidate = APK
    digest = sha(candidate)
    if not recovered and (native["versionCode"], native["errors"], native["development"], native["apkSha256"], unity_exit) not in (
            (CODE, 0, False, digest, 0), (CODE, 0, False, digest, None)):
        raise ValueError("Unity release receipt does not match APK")
    sdk=KIT/"SDK/build-tools/36.0.0"
    def inspect(tool,*args):
        return subprocess.check_output([str(sdk/tool),*map(str,args)],env=env,stderr=subprocess.STDOUT,encoding="utf8",errors="replace")
    badging=inspect("aapt.exe","dump","badging",candidate)
    if any(x not in badging for x in [f"name='{PACKAGE}' versionCode='{CODE}' versionName='{VERSION}'",
            "targetSdkVersion:'36'","sdkVersion:'26'","native-code: 'arm64-v8a'"]) or "application-debuggable" in badging:
        raise ValueError("APK manifest verification failed")
    if CERT not in inspect("apksigner.bat","verify","--print-certs",candidate).lower():raise ValueError("APK signer differs")
    inspect("zipalign.exe","-c","-P","16","4",candidate)
    if CODE >= 422:
        subprocess.run([sys.executable, str(Path(__file__).with_name("VerifyStoryArtwork.py")),
                        str(candidate), "--assets", str(SOURCE), "--inputs", str(run/"Inputs.json"),
                        "--output", str(REPORT/"StoryArtwork.json")], check=True)
    if recovered:
        if candidate.stat().st_dev != APK.parent.stat().st_dev:
            raise ValueError("Signed Gradle APK and final destination are on different volumes")
        candidate.rename(APK)
        if sha(APK) != digest:
            raise ValueError("Published APK differs from the verified Gradle output")
    # Release builds discard the generated export after verifying the published APK.
    if gradle.exists() and (remove_gradle or recovered):
        if gradle.resolve() != PROJECT.resolve() / "Library/Bee/Android/Prj/IL2CPP/Gradle":
            raise ValueError("Unexpected Gradle export location")
        shutil.rmtree(gradle)
    report = dict(package=PACKAGE,version=VERSION,versionCode=CODE,sha256=digest,bytes=APK.stat().st_size,
                  certificate=CERT,arm64=True,aligned16KB=True,debuggable=False,unity="6000.3.27f1",
                  errors=native["errors"],warnings=native["warnings"],gradleExportRetained=gradle.exists())
    if recovered:
        report.update(artifactOrigin="signed-gradle-output", unityExportResult=native["status"],
                      unityCopyError="There is not enough space on the disk",
                      publisherCopy="same-volume move with matching SHA-256", apkVerificationErrors=0)
    write(REPORT / "Build.json", report)
    print(APK,flush=True)


if __name__=="__main__":
    if sys.argv[1:] == ["--check-inputs"]:
        print(f"Verified {len(checked_campaign_inputs())} source inputs and {campaign_level_count()} live levels.")
    elif len(sys.argv)==3 and sys.argv[1]=="--verify":
        verify(Path(sys.argv[2]))
    elif len(sys.argv)==1:
        main()
    else:
        raise SystemExit("Usage: BuildCampaignUpdate.py [--check-inputs | --verify RUN]")
