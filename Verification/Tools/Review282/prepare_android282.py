"""Sync reviewed Level 12 files to the existing E: Android preview clone.

The clone has a separate development package and scene. Production signing,
services and the live app package are not inputs to this preview.
"""
from pathlib import Path
import shutil

ROOT = Path(__file__).resolve().parents[3]
CLONE = Path("E:/HOTR_BuildTemp/Review268/Unity")
assert ROOT.drive.upper() == CLONE.drive.upper() == "E:"
assert (CLONE / "ProjectSettings/ProjectVersion.txt").is_file()
SOURCE = ROOT / "Unity/Assets/HeartOfTheRain"
TARGET = CLONE / "Assets/HeartOfTheRain"

FILES = (
    "M46/Runtime/BoardModel.cs",
    "M46/Runtime/BoardPresentation.cs",
    "M46/Runtime/M46AtlasBank.cs",
    "M47/Runtime/GameplayScreen.cs",
    "M47/Runtime/GameplayCommandPreparation.cs",
    "M47/Runtime/ActiveBoardVisual281.cs",
    "M47/Data/Levels/C01_L012.json",
    "M48/Runtime/AdvancedObstacleRulesPure.cs",
    "M48/Runtime/AdvancedObstaclePresentationPure.cs",
    "M48/M48Chapter01Boards.asset",
    "App/Localization/Runtime/LocaleCatalog.cs",
    "App/Profile/Runtime/VersionedLevel117.cs",
    "Verification/Editor/LegacyGraphicsBuildGuard117.cs",
    "Verification/Editor/LegacyGraphicsBuildGuard117Verification.cs",
    "Verification/Editor/VersionedLevel117Verification.cs",
    "Verification/Editor/Level12Emerald282Verification.cs",
    "Verification/Editor/Level12Emerald282Verification.cs.meta",
    "Resources/HOTR_LegacyLevels282.meta",
    "Gameplay/Art/Review281/Resources/HOTR_Level12.meta",
)
for rel in FILES:
    source, dest = SOURCE / rel, TARGET / rel
    assert source.is_file(), source
    dest.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(source, dest)
for rel in ("Resources/HOTR_LegacyLevels282", "Gameplay/Art/Review281/Resources/HOTR_Level12"):
    source, dest = SOURCE / rel, TARGET / rel
    assert source.is_dir(), source
    shutil.copytree(source, dest, dirs_exist_ok=True)


def replace_once(text, before, after):
    count = text.count(before)
    assert count == 1, (before, count)
    return text.replace(before, after)


harness = (ROOT / "Verification/Tools/Review281/Level11AndroidHarness.cs.txt").read_text(encoding="utf-8")
harness = harness.replace("Review281", "Review282").replace("HOTR281", "HOTR282")
harness = harness.replace("Level 11", "Level 12").replace("LEVEL11", "LEVEL12")
harness = replace_once(harness, "new System.Random(281011)", "new System.Random(282012)")
harness = replace_once(harness, "levels[10]", "levels[11]")
harness = replace_once(harness, "level.globalLevel==11", "level.globalLevel==12")
harness = replace_once(harness, "candidate L11 missing", "candidate L12 missing")
harness = replace_once(harness, "game.initialLevel=11", "game.initialLevel=12")
harness = replace_once(harness, "openingCells==86&&report.openingGems==36", "openingCells==82&&report.openingGems==28")
harness = replace_once(harness, "openingEmeraldBodies==50&&report.openingGoal==5", "openingEmeraldBodies==28&&report.openingGoal==4&&b.Goals[\"crate\"]==26")
harness = replace_once(harness, "segments<50", "segments<28")
harness = replace_once(harness, "segments<35", "segments<20")
harness = replace_once(harness, "public int acceptedActions,terminalMoves,terminalGoal,terminalEmpty,errors,exceptions;",
                       "public int acceptedActions,terminalMoves,terminalGoal,terminalCrates,terminalEmpty,errors,exceptions;")
harness = replace_once(harness, "report.terminalMoves=end.Moves;report.terminalGoal=end.Goals[\"emerald\"];",
                       "report.terminalMoves=end.Moves;report.terminalGoal=end.Goals[\"emerald\"];report.terminalCrates=end.Goals[\"crate\"];" )
harness = replace_once(harness, "report.terminalGoal==0&&report.terminalEmpty==0", "report.terminalGoal==0&&report.terminalCrates==0&&report.terminalEmpty==0")
harness = replace_once(harness, "(Segments(board)-Segments(projected))*100+(board.Goals[\"emerald\"]-projected.Goals[\"emerald\"])*300+",
                       "(Segments(board)-Segments(projected))*75+(board.Goals[\"emerald\"]-projected.Goals[\"emerald\"])*350+\n                    (board.Goals[\"crate\"]-projected.Goals[\"crate\"])*100+")
harness = harness.replace("shortenedColumns", "shortenedBars")
out = ROOT / "Verification/Tools/Review282/Level12AndroidHarness.cs.txt"
out.write_text(harness, encoding="utf-8")
(TARGET / "Verification/Review264/CandidateDeviceHarness264.cs").write_text(harness, encoding="utf-8")

build = (TARGET / "Verification/Review264/Editor/CandidatePhoneBuild264.cs")
text = build.read_text(encoding="utf-8")
assert "HOTR_REVIEW281_BUILD" in text and "com.heartoftherain.integration281" in text
text = text.replace("Review281", "Review282").replace("REVIEW281", "REVIEW282").replace("HOTR281", "HOTR282")
text = text.replace("integration281", "integration282").replace("0.9.141-level11-preview", "0.9.142-level12-preview")
text = text.replace("Only the Level 11 test harness may compile", "Only the Level 12 test harness may compile")
build.write_text(text, encoding="utf-8")

advertising = TARGET / "App/Advertising/Editor/AdvertisingBuild107.cs"
text = advertising.read_text(encoding="utf-8")
assert "HOTR_REVIEW281_BUILD" in text and "com.heartoftherain.integration281" in text
text = text.replace("HOTR_REVIEW281_BUILD", "HOTR_REVIEW282_BUILD").replace("com.heartoftherain.integration281", "com.heartoftherain.integration282")
advertising.write_text(text, encoding="utf-8")

print("Synced Level 12 and isolated Android harness to", CLONE)
