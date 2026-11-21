"""Prepare a narrow v305 release snapshot from the verified v298 source."""
import hashlib
import json
import shutil
from pathlib import Path

root = Path(__file__).resolve().parents[3]
snapshot = root / ".verification-cache/Live293/Game"
backup = root / "Verification/Evidence/Review284/Release298SourceBackup"
assets = snapshot / "Assets/HeartOfTheRain"
main = root / "Unity/Assets/HeartOfTheRain"
settings = snapshot / "ProjectSettings/ProjectSettings.asset"
assert "bundleVersion: 0.9.132" in settings.read_text(encoding="utf-8")
assert "AndroidBundleVersionCode: 298" in settings.read_text(encoding="utf-8")


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def save_prior(path):
    relative = path.relative_to(snapshot)
    target = backup / relative
    target.parent.mkdir(parents=True, exist_ok=True)
    if not target.exists():
        shutil.copy2(path, target)


def replace_once(path, before, after):
    text = path.read_text(encoding="utf-8")
    assert text.count(before) == 1, f"Expected one insertion point in {path}: {before[:80]}"
    save_prior(path)
    path.write_text(text.replace(before, after), encoding="utf-8", newline="")


def copy_from_main(relative):
    source = main / relative
    target = assets / relative
    assert source.is_file() and not target.exists(), relative
    target.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(source, target)


flow = assets / "App/PreLevel/Runtime/HomeLevelFlow.cs"
replace_once(flow,
    "PreLevelSession session;PreLevelModal modal;GameplayScreen gameplay;",
    "PreLevelSession session;PreLevelModal modal;CampaignFrontierNotice frontierNotice;GameplayScreen gameplay;")
replace_once(flow,
    "session=new PreLevelSession(profile.Ready?profile.Service.Read().starting:assets.initialStock);SyncTools();modal=gameObject.AddComponent<PreLevelModal>();modal.home=home;modal.assets=assets;modal.Requested=Handle;",
    "session=new PreLevelSession(profile.Ready?profile.Service.Read().starting:assets.initialStock);SyncTools();modal=gameObject.AddComponent<PreLevelModal>();modal.home=home;modal.assets=assets;modal.Requested=Handle;\n            frontierNotice=gameObject.AddComponent<CampaignFrontierNotice>();frontierNotice.home=home;frontierNotice.assets=assets;")
replace_once(flow,
    "if(session==null||gameplay||session.View.busy||completion.IsOpen||(loading&&loading.IsVisible))return;\n            if(Server&&Server.Busy)",
    "if(session==null||gameplay||session.View.busy||completion.IsOpen||(loading&&loading.IsVisible))return;\n            int available=assets.gameplay.boards.levels.Length;\n            if(level>available){\n                if(CampaignFrontier.IsBeyondAvailable(level,home.State.completedLevelsInChapter,available))frontierNotice.Show();\n                return;\n            }\n            if(Server&&Server.Busy)")
replace_once(flow,
    "int index=Mathf.Clamp(level-1,0,assets.gameplay.boards.levels.Length-1);",
    "int index=Mathf.Clamp(level-1,0,available-1);")
replace_once(flow,
    "}else{\n                home.SetPresentation(true,true);\n                home.PlayRewardReveal(result.coins,result.stars,result.completedBefore);\n            }\n        }\n        void RevealCompletedRewards",
    "}else RevealCompletedRewards(result);\n        }\n        void RevealCompletedRewards")
replace_once(flow,
    "home.PlayRewardReveal(result.coins,result.stars,result.completedBefore);\n        }\n        void ConfirmExit",
    "home.PlayRewardReveal(result.coins,result.stars,result.completedBefore);\n            if(result.firstClear&&result.level==assets.gameplay.boards.levels.Length)\n                StartCoroutine(ShowFrontierAfterReward());\n        }\n        System.Collections.IEnumerator ShowFrontierAfterReward(){\n            while(home&&home.RewardRevealPlaying)yield return null;\n            if(home&&home.PresentationInteractable&&frontierNotice)frontierNotice.Show();\n        }\n        void ConfirmExit")

host = assets / "App/Profile/Runtime/PlayerProfileHost.cs"
replace_once(host, "state.currentLevel=p.currentLevel;",
    "state.currentLevel=HeartOfTheRain.App.PreLevel.CampaignFrontier.DisplayLevel(p.completed,p.currentLevel,50);")

locales = assets / "App/Localization/Runtime/LocaleCatalog.cs"
replace_once(locales,
    '{"Level {0}",new[]{"Level {0}","Nivel {0}","Niveau {0}","Level {0}","Уровень {0}"}},',
    '{"Level {0}",new[]{"Level {0}","Nivel {0}","Niveau {0}","Level {0}","Уровень {0}"}},\n'
    '{"Level 50 complete",new[]{"Level 50 complete","Nivel 50 completado","Niveau 50 terminé","Level 50 abgeschlossen","Уровень 50 пройден"}},\n'
    '{"A new version will be released soon",new[]{"A new version will be released soon","Pronto saldrá una nueva versión","Une nouvelle version sera bientôt disponible","Eine neue Version erscheint bald","Скоро выйдет новая версия"}},')

completion = assets / "App/LevelComplete/Runtime/LevelCompleteSession.cs"
assert digest(completion) == digest(backup / completion.relative_to(snapshot)) if (backup / completion.relative_to(snapshot)).exists() else True
save_prior(completion)
shutil.copy2(main / completion.relative_to(assets), completion)

for relative in (
    "App/PreLevel/Runtime/CampaignFrontierNotice.cs",
    "App/PreLevel/Runtime/CampaignFrontierNotice.cs.meta",
    "Verification/Editor/CampaignFrontier284Verification.cs",
    "Verification/Editor/CampaignFrontier284Verification.cs.meta",
    "Verification/Editor/ReleaseTexturePolicy284.cs",
    "Verification/Editor/ReleaseTexturePolicy284.cs.meta",
):
    copy_from_main(relative)

replace_once(settings, "  bundleVersion: 0.9.132", "  bundleVersion: 0.9.138")
replace_once(settings, "  AndroidBundleVersionCode: 298", "  AndroidBundleVersionCode: 305")

manifest = []
for prior in backup.rglob("*"):
    if prior.is_file():
        destination = snapshot / prior.relative_to(backup)
        manifest.append({"path": str(prior.relative_to(backup)), "before": digest(prior), "after": digest(destination)})
out = root / "Verification/Evidence/Review284/ReleaseSnapshotPatch.json"
out.write_text(json.dumps({"source": "verified v298 isolated release snapshot", "version": "0.9.138",
                           "code": 305, "files": sorted(manifest, key=lambda row: row["path"])}, indent=2) + "\n", encoding="utf-8")
print(f"Prepared release v305 source; {len(manifest)} existing files backed up; new assets copied")
