"""Create an isolated, signed RuStore sandbox candidate without changing the submitted APK."""
import hashlib
import json
import os
from pathlib import Path
import shutil

ROOT = Path(__file__).resolve().parents[3]
BASE = Path(r"E:\.verification-cache\HOTR136\Candidate01\Game")
VERSION_CODE = int(os.environ.get("HOTR_DIRECT_TEST_VERSION", "137"))
if VERSION_CODE not in (137, 138, 139, 140, 141, 142, 143, 144, 145, 146, 147, 148, 149, 150, 151, 152, 153, 154, 155, 156, 157, 158, 159, 160):
    raise RuntimeError("UnapprovedSandboxVersion")
HOME = Path(os.environ.get("HOTR_DIRECT_BUILD_ROOT", r"E:\.verification-cache\HOTR137")) / f"DirectSandbox{4 if VERSION_CODE >= 141 else VERSION_CODE - 136:02d}"
GAME = HOME / "Game"
SOURCE = ROOT / "Unity/Assets/HeartOfTheRain"
TARGET = GAME / "Assets/HeartOfTheRain"
KEEP = ("Resources/HOTR_Advertising/Configuration.json", "Resources/HOTR_RuStore", "Resources/HOTR_Server")


def sha(path):
    h = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def kept(rel):
    return any(rel == k or rel == k + ".meta" or rel.startswith(k + "/") for k in KEEP)


def main():
    if VERSION_CODE >= 141:
        if (os.environ.get("HOTR_DIRECT_INCREMENTAL") != "1" or not GAME.is_dir() or
                not (GAME / f"Builds/HeartOfTheRain_DirectSandbox{VERSION_CODE - 1}.apk").is_file() or
                (HOME / f"Release{VERSION_CODE}.json").exists()):
            raise RuntimeError("PinnedIncrementalSandboxRequired")
        changed = (
            "App/RuStore/Runtime/DirectPurchaseLedger.cs",
            "App/RuStore/Runtime/DirectPurchaseCoordinator.cs",
            "App/ShopCheckout86/Runtime/DirectShopCheckoutHost132.cs",
            "App/ShopCheckout86/Runtime/ShopCheckoutUi86.cs",
            "App/RuStore/Editor/DirectPurchase132Verification.cs",
        ) if VERSION_CODE == 141 else (
            "App/ShopCheckout86/Runtime/ShopCheckoutUi86.cs",
            "App/RuStore/Editor/DirectPurchase132Verification.cs",
        ) if VERSION_CODE == 142 else (
            "App/RuStore/Runtime/DirectPurchaseLedger.cs",
            "App/RuStore/Runtime/DirectPurchaseCoordinator.cs",
            "App/ShopCheckout86/Runtime/DirectShopCheckoutHost132.cs",
            "App/ShopCheckout86/Runtime/ShopCheckoutUi86.cs",
            "App/RuStore/Editor/DirectPurchase132Verification.cs",
        ) if VERSION_CODE == 143 else (
            "App/Profile/Runtime/PlayerProfile.cs",
            "App/RuStore/Runtime/DirectPurchaseLedger.cs",
            "App/RuStore/Runtime/DirectPurchaseCoordinator.cs",
            "App/ShopCheckout86/Runtime/DirectShopCheckoutHost132.cs",
            "App/ShopCheckout86/Runtime/ShopCheckoutUi86.cs",
            "App/RuStore/Editor/DirectPurchase132Verification.cs",
        )
        if VERSION_CODE == 145:
            changed = (
                "App/Celebrations/Runtime/VictoryCelebrationPlayer.cs",
                "App/Celebrations/Runtime/ChapterCelebrationPlayer.cs",
                "App/Profile/Runtime/PlayerProfile.cs",
                "App/Profile/Editor/ToolPurchase142Verification.cs",
                "App/RuStore/Runtime/RuStoreBackendClient.cs",
                "App/ServerGameplay/Runtime/ServerGameTransactions.cs",
                "App/PreLevel/Runtime/HomeLevelFlow.cs",
                "App/Localization/Runtime/LocaleCatalog.cs",
                "M47/Runtime/GameplayScreen.cs",
                "M47/Runtime/GameplayHUD.cs",
                "Verification/Editor/M68PlaybackSmoke.cs",
            )
        if VERSION_CODE == 146:
            changed = ("App/PreLevel/Runtime/HomeLevelFlow.cs", "Verification/Editor/M68PlaybackSmoke.cs")
        if VERSION_CODE == 147:
            changed = (
                "App/Launch/Art/App_Icon_R1.png",
                "App/RuStore/Runtime/PayStoreContracts.cs",
                "App/RuStore/Runtime/RuStorePayAdapter.cs",
                "App/RuStore/Runtime/DirectPurchaseLedger.cs",
                "App/RuStore/Runtime/DirectPurchaseCoordinator.cs",
                "App/ShopCheckout86/Runtime/DirectShopCheckoutHost132.cs",
                "App/RuStore/Editor/DirectPurchase132Verification.cs",
            )
        if VERSION_CODE == 148:
            changed = (
                "App/Profile/Runtime/DailyGiftService.cs",
                "App/Profile/Runtime/RainCupService.cs",
                "App/Profile/Runtime/PlayerProfileHost.cs",
                "App/Advertising/Runtime/RewardedShop85.cs",
                "App/Shop/Runtime/ShopPage.cs",
            )
        if VERSION_CODE == 149:
            changed = (
                "App/Advertising/Runtime/YandexRewardedAdsProvider85.cs",
                "App/Advertising/Runtime/RewardedShop85.cs",
            )
        if VERSION_CODE == 150:
            changed = (
                "App/Profile/Runtime/PlayerProfile.cs",
                "App/Advertising/Runtime/YandexRewardedAdsProvider85.cs",
            )
        if VERSION_CODE == 151:
            changed = (
                "App/Advertising/Runtime/YandexRewardedAdsProvider85.cs",
                "App/Advertising/Runtime/RewardedShop85.cs",
                "App/Advertising/Runtime/RewardedAdsLayout85.cs",
            )
        if VERSION_CODE == 152:
            changed = (
                "App/Advertising/Runtime/YandexRewardedAdsProvider85.cs",
                "App/Advertising/Runtime/RewardedShop85.cs",
                "App/Advertising/Runtime/RewardedAdsLayout85.cs",
                "App/ShopCheckout86/Runtime/DirectShopCheckoutHost132.cs",
                "App/Shop/Runtime/ShopPage.cs",
            )
        if VERSION_CODE == 153:
            changed = (
                "App/Launch/Art/App_Icon_R1.png",
                "App/Launch/Editor/AndroidLaunch99.cs",
                "App/Launch/Editor/LaunchSetup.cs",
                "Verification/Editor/Startup99Verification.cs",
            )
        if VERSION_CODE == 154:
            changed = (
                "M46/Runtime/BoardModel.cs",
                "M46/Runtime/BoardContinuation.cs",
                "Verification/Editor/SeekerAlternation145Verification.cs",
            )
        if VERSION_CODE == 155:
            changed = (
                "App/Profile/Runtime/PlayerProfile.cs",
                "App/RuStore/Runtime/DirectPurchaseLedger.cs",
                "App/RuStore/Runtime/DirectPurchaseCoordinator.cs",
                "App/ShopCheckout86/Runtime/DirectShopCheckoutHost132.cs",
                "App/ShopCheckout86/Runtime/ShopCheckoutUi86.cs",
                "App/RuStore/Editor/DirectPurchase132Verification.cs",
            )
        if VERSION_CODE == 156:
            changed = (
                "App/RuStore/Runtime/DirectPurchaseCoordinator.cs",
                "App/RuStore/Editor/DirectPurchase132Verification.cs",
            )
        if VERSION_CODE == 157:
            changed = ("App/ShopCheckout86/Runtime/DirectShopCheckoutHost132.cs",)
        if VERSION_CODE == 158:
            changed = (
                "App/ShopCheckout86/Runtime/DirectShopCheckoutHost132.cs",
                "App/Shop/Runtime/ShopPage.cs",
            )
        if VERSION_CODE == 159:
            changed = (
                "App/PreLevel/Runtime/HomeLevelFlow.cs",
                "App/Celebrations/Runtime/VictoryCelebrationPlayer.cs",
                "Verification/Editor/M68PlaybackSmoke.cs",
            )
        if VERSION_CODE == 160:
            changed = (
                "App/Home/Runtime/HomeLayoutEngine.cs",
                "App/Home/Runtime/HomePage.cs",
                "Verification/Editor/RewardedHome135Verification.cs",
                "Verification/Editor/RewardedHome135Capture.cs",
            )
        for rel in changed:
            src, dst = SOURCE / rel, TARGET / rel
            if not src.is_file() or not dst.is_file() or not (TARGET / (rel + ".meta")).is_file():
                raise RuntimeError("PinnedIncrementalSourceMissing")
            shutil.copy2(src, dst)
        if VERSION_CODE == 153:
            for rel in ("App/Launch/Art/App_Icon_Adaptive_Foreground_R6.png",
                        "App/Launch/Art/App_Icon_Adaptive_Background_R6.png"):
                for suffix in ("", ".meta"):
                    src, dst = SOURCE / (rel + suffix), TARGET / (rel + suffix)
                    if not src.is_file() or dst.exists():
                        raise RuntimeError("PinnedR6IconSourceOrTargetMismatch")
                    shutil.copy2(src, dst)
            source_settings = (ROOT / "Unity/ProjectSettings/ProjectSettings.asset").read_text("utf-8-sig")
            target_settings = GAME / "ProjectSettings/ProjectSettings.asset"
            target_text = target_settings.read_text("utf-8-sig")
            start, end = "  m_BuildTargetPlatformIcons:\n", "  m_BuildTargetBatching:"
            if any(text.count(start) != 1 or text.count(end) != 1 for text in (source_settings, target_text)):
                raise RuntimeError("PinnedIconSettingsSectionMissing")
            replacement = source_settings.split(start, 1)[1].split(end, 1)[0]
            target_text = target_text.split(start, 1)[0] + start + replacement + end + target_text.split(end, 1)[1]
            target_settings.write_text(target_text, "utf-8")
        if VERSION_CODE == 148:
            source_ads = SOURCE / "Resources/HOTR_Advertising/Configuration.json"
            target_ads = GAME / "Assets/HeartOfTheRain/Resources/HOTR_Advertising/Configuration.json"
            shutil.copy2(source_ads, target_ads)
        if VERSION_CODE == 149:
            verification = "Verification/Editor/LocalRewarded143Verification.cs"
            for suffix in ("", ".meta"):
                destination = TARGET / (verification + suffix)
                destination.parent.mkdir(parents=True, exist_ok=True)
                shutil.copy2(SOURCE / (verification + suffix), destination)
        release = json.loads((HOME / f"Release{VERSION_CODE - 1}.json").read_text("utf-8-sig"))
        release["versionCode"] = VERSION_CODE
        (HOME / f"Release{VERSION_CODE}.json").write_text(json.dumps(release, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
        print(json.dumps({"project": str(GAME), "copied": len(changed), "versionCode": VERSION_CODE,
                          "sandbox": True, "incremental": True}, separators=(",", ":")))
        return
    if not BASE.is_dir() or GAME.exists():
        raise RuntimeError("PinnedBaseMissingOrCandidateAlreadyExists")

    def ignore(directory, names):
        rel = Path(directory).relative_to(BASE).as_posix()
        return {n for n in names if (rel + "/" + n).lstrip("./") in
                {"Builds", "Temp", "Logs", "Library/Bee", "Library/PackageCache/.tmp"}}

    HOME.mkdir(parents=True, exist_ok=False)
    shutil.copytree(BASE, GAME, ignore=ignore)
    copied = removed = 0
    for path in SOURCE.rglob("*"):
        if not path.is_file():
            continue
        rel = path.relative_to(SOURCE).as_posix()
        if kept(rel):
            continue
        dest = TARGET / rel
        if dest.is_file() and (rel.endswith(".meta") or
                               dest.stat().st_size == path.stat().st_size and sha(dest) == sha(path)):
            continue
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(path, dest)
        copied += 1
    for path in TARGET.rglob("*"):
        if not path.is_file():
            continue
        rel = path.relative_to(TARGET).as_posix()
        if kept(rel) or (SOURCE / rel).is_file():
            continue
        path.unlink()
        removed += 1

    for path in (GAME / "Assets/csc.rsp", GAME / "ProjectSettings/ProjectSettings.asset"):
        data = path.read_text("utf-8-sig")
        if data.count("HOTR_FIRST_MODERATION130") != 1:
            raise RuntimeError("UnexpectedModerationDefineCount")
        data = data.replace("HOTR_FIRST_MODERATION130", "HOTR_DIRECT_PAY132;HOTR_DIRECT_SANDBOX132")
        path.write_text(data, encoding="utf-8")
    release = json.loads((BASE.parent / "Release136.json").read_text("utf-8-sig"))
    release["versionCode"] = VERSION_CODE
    release["status"] = "DIRECT_SANDBOX137_NOT_PRODUCTION"
    release["note"] = "Signed sandbox-only direct RuStore Pay test. Manual publication; no live-sales approval."
    (HOME / f"Release{VERSION_CODE}.json").write_text(json.dumps(release, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(json.dumps({"project": str(GAME), "copied": copied, "removed": removed,
                      "versionCode": VERSION_CODE, "sandbox": True}, separators=(",", ":")))


if __name__ == "__main__":
    main()
