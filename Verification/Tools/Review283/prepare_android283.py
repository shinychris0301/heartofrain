"""Prepare an isolated Level 13 Android preview in the existing E: Unity clone."""
from pathlib import Path
import shutil

ROOT = Path(__file__).resolve().parents[3]
CLONE = Path("E:/HOTR_BuildTemp/Review268/Unity")
assert ROOT.drive.upper() == CLONE.drive.upper() == "E:"
SOURCE = ROOT / "Unity/Assets/HeartOfTheRain"
TARGET = CLONE / "Assets/HeartOfTheRain"

FILES = (
    "M46/Runtime/BoardModel.cs",
    "M46/Runtime/BoardPresentation.cs",
    "M46/Runtime/M46AtlasBank.cs",
    "M47/Runtime/GameplayCommandPreparation.cs",
    "M48/Runtime/AdvancedObstacleRulesPure.cs",
    "M48/Runtime/AdvancedObstaclePresentationPure.cs",
    "M48/M48Chapter01Boards.asset",
    "Verification/Editor/Level13Candidate283Verification.cs",
    "Verification/Editor/Level13Candidate283Verification.cs.meta",
    "M47/Data/Levels/C01_L013_EmeraldFloorCandidate_R1.json",
    "M47/Data/Levels/C01_L013_EmeraldFloorCandidate_R1.json.meta",
    "Gameplay/Art/Review281/Resources/HOTR_Level13.meta",
)
for rel in FILES:
    source, target = SOURCE / rel, TARGET / rel
    assert source.is_file(), source
    target.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(source, target)
shutil.copytree(SOURCE / "Gameplay/Art/Review281/Resources/HOTR_Level13",
                TARGET / "Gameplay/Art/Review281/Resources/HOTR_Level13", dirs_exist_ok=True)
# The development preview starts the candidate through the normal Level 13
# GameplayScreen while the main project's Level 13 remains unchanged.
shutil.copy2(SOURCE / "M47/Data/Levels/C01_L013_EmeraldFloorCandidate_R1.json",
             TARGET / "M47/Data/Levels/C01_L013.json")


def once(value, before, after):
    assert value.count(before) == 1, (before, value.count(before))
    return value.replace(before, after)


h = (ROOT / "Verification/Tools/Review282/Level12AndroidHarness.cs.txt").read_text(encoding="utf-8")
h = h.replace("Review282", "Review283").replace("HOTR282", "HOTR283")
h = h.replace("Level 12", "Level 13").replace("LEVEL12", "LEVEL13")
h = once(h, "new System.Random(282012)", "new System.Random(283013)")
h = once(h, "levels[11]", "levels[12]")
h = once(h, "level.globalLevel==12&&level.columns==9&&level.rows==10&&level.movesProposal==30",
         "level.globalLevel==13&&level.columns==9&&level.rows==11&&level.movesProposal==39")
h = once(h, "candidate L12 missing", "candidate L13 missing")
h = once(h, "game.initialLevel=12", "game.initialLevel=13")
h = once(h, "openingMoves==30&&report.openingCells==82&&report.openingGems==28",
         "openingMoves==39&&report.openingCells==99&&report.openingGems==35")
h = once(h, "openingEmeraldBodies==28&&report.openingGoal==4&&b.Goals[\"crate\"]==26",
         "openingEmeraldBodies==60&&report.openingGoal==8&&b.Goals[\"floor\"]==95")
h = once(h, "int budget=30", "int budget=39")
h = once(h, "segments<28", "segments<60")
h = once(h, "segments<20", "segments<40")
h = once(h, "public int acceptedActions,terminalMoves,terminalGoal,terminalCrates,terminalEmpty,errors,exceptions;",
         "public int openingFloor,acceptedActions,terminalMoves,terminalGoal,terminalFloor,terminalEmpty,errors,exceptions;")
h = once(h, "report.openingGoal=b.Goals[\"emerald\"];",
         "report.openingGoal=b.Goals[\"emerald\"];report.openingFloor=b.Goals[\"floor\"];")
h = once(h, "report.terminalCrates=end.Goals[\"crate\"];",
         "report.terminalFloor=end.Goals[\"floor\"];")
h = once(h, "report.terminalCrates==0", "report.terminalFloor==0")
h = once(h, "(Segments(board)-Segments(projected))*75+(board.Goals[\"emerald\"]-projected.Goals[\"emerald\"])*350+\n"
              "                    (board.Goals[\"crate\"]-projected.Goals[\"crate\"])*100+",
         "(Segments(board)-Segments(projected))*80+(board.Goals[\"emerald\"]-projected.Goals[\"emerald\"])*320+\n"
         "                    (board.Goals[\"floor\"]-projected.Goals[\"floor\"])*45+")
h = once(h, "Take(90)", "Take(100)")
h = h.replace("shortenedBars", "shortenedBars")
h = h.replace("Emerald candidate did not clear", "Emerald-floor candidate did not clear")
out = ROOT / "Verification/Tools/Review283/Level13AndroidHarness.cs.txt"
out.write_text(h, encoding="utf-8")
(TARGET / "Verification/Review264/CandidateDeviceHarness264.cs").write_text(h, encoding="utf-8")

build = TARGET / "Verification/Review264/Editor/CandidatePhoneBuild264.cs"
text = build.read_text(encoding="utf-8")
assert "HOTR_REVIEW282_BUILD" in text and "com.heartoftherain.integration282" in text
text = text.replace("Review282", "Review283").replace("REVIEW282", "REVIEW283").replace("HOTR282", "HOTR283")
text = text.replace("integration282", "integration283").replace("0.9.142-level12-preview", "0.9.143-level13-preview")
text = text.replace("Only the Level 12 test harness may compile", "Only the Level 13 test harness may compile")
build.write_text(text, encoding="utf-8")

advertising = TARGET / "App/Advertising/Editor/AdvertisingBuild107.cs"
text = advertising.read_text(encoding="utf-8")
assert "HOTR_REVIEW282_BUILD" in text and "com.heartoftherain.integration282" in text
text = text.replace("HOTR_REVIEW282_BUILD", "HOTR_REVIEW283_BUILD").replace("com.heartoftherain.integration282", "com.heartoftherain.integration283")
advertising.write_text(text, encoding="utf-8")
print("Prepared isolated Level 13 Android preview:", CLONE)
