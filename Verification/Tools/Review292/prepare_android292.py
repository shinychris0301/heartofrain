"""Prepare only the E: test clone for a Level 14 Android gameplay capture."""
from pathlib import Path
import shutil
import sys

ROOT = Path(__file__).resolve().parents[3]
CLONE = Path(sys.argv[1]) if len(sys.argv) == 2 else Path("E:/HOTR_BuildTemp/Review292/Unity")
assert ROOT.drive.upper() == CLONE.drive.upper() == "E:"
assert CLONE.as_posix() in ("E:/HOTR_BuildTemp/Review292/Unity", "E:/HOTR_BuildTemp/Review292/Unity6")
FIXTURE = ROOT / ".verification-cache/Review264/Candidate/Game"
TARGET = CLONE / "Assets/HeartOfTheRain/Verification/Review264"
TARGET.mkdir(parents=True, exist_ok=True)
(TARGET / "Editor").mkdir(exist_ok=True)
for rel in ("CandidateDevice264.unity", "CandidateDevice264.unity.meta", "CandidateDeviceHarness264.cs.meta", "Editor.meta"):
    shutil.copy2(FIXTURE / "Assets/HeartOfTheRain/Verification/Review264" / rel, TARGET / rel)
shutil.copy2(FIXTURE / "Assets/HeartOfTheRain/Verification/Review264/Editor/CandidatePhoneBuild264.cs.meta",
             TARGET / "Editor/CandidatePhoneBuild264.cs.meta")


def one(text, before, after):
    assert text.count(before) == 1, (before, text.count(before))
    return text.replace(before, after)


h = (ROOT / "Verification/Tools/Review283/Level13AndroidHarness.cs.txt").read_text(encoding="utf-8")
h = h.replace("Review283", "Review292").replace("HOTR283", "HOTR292")
h = h.replace("Level 13", "Level 14").replace("LEVEL13", "LEVEL14")
h = h.replace("Emerald-floor", "Violet-pillar").replace("Emerald candidate", "Violet candidate")
h = h.replace("283013", "292014")
for before, after in (
    ("levels[12]", "levels[13]"), ("level.globalLevel==13", "level.globalLevel==14"),
    ("level.movesProposal==39", "level.movesProposal==27"), ("candidate L13 missing", "candidate L14 missing"),
    ("game.initialLevel=13", "game.initialLevel=14"), ("openingMoves==39", "openingMoves==27"),
    ("openingGems==35", "openingGems==11"), ("openingEmeraldBodies==60", "openingEmeraldBodies==22"),
    ("openingGoal==8", "openingGoal==2"), ("openingFloor", "openingViolet"),
    ("terminalFloor", "terminalViolet"), ("Goals[\"floor\"]", "Goals[\"violet\"]"),
    ("==95", "==66"), ("int budget=39", "int budget=27"),
    ("segments<60", "segments<22"), ("segments<40", "segments<11"),
    ("Take(100)", "Take(120)"),
    ("(Segments(board)-Segments(projected))*80+(board.Goals[\"emerald\"]-projected.Goals[\"emerald\"])*320+",
     "(Segments(board)-Segments(projected))*50+(board.Goals[\"emerald\"]-projected.Goals[\"emerald\"])*500+"),
    ("(board.Goals[\"violet\"]-projected.Goals[\"violet\"])*45+",
     "(board.Goals[\"violet\"]-projected.Goals[\"violet\"])*100+"),
    ("PASS_LEVEL14_EMERALD_ANDROID", "PASS_LEVEL14_VIOLET_ANDROID"),
):
    assert before in h, before
    h = h.replace(before, after)
(TARGET / "CandidateDeviceHarness264.cs").write_text(h, encoding="utf-8")

build = Path("E:/HOTR_BuildTemp/Review268/Unity/Assets/HeartOfTheRain/Verification/Review264/Editor/CandidatePhoneBuild264.cs")
text = build.read_text(encoding="utf-8")
for before, after in (
    ("Review283", "Review292"), ("REVIEW283", "REVIEW292"),
    ("integration283", "integration292"), ("Review268\\\\Unity", "Review292\\\\" + CLONE.name),
    ("Level 13", "Level 14"), ("0.9.143-level13-preview", "0.9.146-level14-preview"),
):
    text = text.replace(before, after)
text = one(text, "using UnityEditor;", "using UnityEditor;\nusing UnityEditor.Android;")
toolchain = ("E:\\HeartRainUnity6LTS95\\6000.3.27f1\\Editor\\Data\\PlaybackEngines\\AndroidPlayer"
             if CLONE.name == "Unity6" else
             "C:\\Program Files\\Unity\\Hub\\Editor\\2022.3.62f3\\Editor\\Data\\PlaybackEngines\\AndroidPlayer")
text = one(text, "PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, result.package);",
    'AndroidExternalToolsSettings.sdkRootPath = @"E:\\AndroidDev\\Sdk";\n'
    '                AndroidExternalToolsSettings.ndkRootPath = @"' + toolchain + '\\NDK";\n'
    '                AndroidExternalToolsSettings.jdkRootPath = @"' + toolchain + '\\OpenJDK";\n'
    '                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);\n'
    '                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;\n'
    '                PlayerSettings.stripEngineCode = false; // Retain runtime SpriteMask in this isolated scene.\n'
    '                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, result.package);')
(TARGET / "Editor/CandidatePhoneBuild264.cs").write_text(text, encoding="utf-8")

scene = TARGET / "CandidateDevice264.unity"
scene_text = scene.read_text(encoding="utf-8")
scene_text = scene_text.replace("c7d03e4bd3c548fcad4951d396f0309a", "69e56b6a2a0f4c5b86630d344abc3e5f")
scene.write_text(scene_text, encoding="utf-8")

settings = CLONE / "ProjectSettings/ProjectSettings.asset"
settings_text = settings.read_text(encoding="utf-8")
if "Android: HOTR_INTERNAL_LEVEL_PREVIEW264" not in settings_text:
    assert "scriptingDefineSymbols: {}" in settings_text
    settings_text = settings_text.replace("scriptingDefineSymbols: {}",
        "scriptingDefineSymbols:\n    Android: HOTR_INTERNAL_LEVEL_PREVIEW264")
settings.write_text(settings_text, encoding="utf-8")
shutil.copy2(FIXTURE / "ProjectSettings/EditorBuildSettings.asset", CLONE / "ProjectSettings/EditorBuildSettings.asset")

for rel, marker, result in (
    ("App/Advertising/Editor/AdvertisingBuild107.cs", "internal static void Guard(BuildReport report){", "return;"),
    ("App/ServerGameplay/Editor/StagingServerBuild104.cs", "internal static void Guard(BuildReport report){", "return;"),
    ("App/ServerGameplay/Editor/SdkCheckoutBuild125.cs", "public static bool GuardIfSelected(BuildReport report){", "return false;"),
):
    file = CLONE / "Assets/HeartOfTheRain" / rel
    source = file.read_text(encoding="utf-8")
    assert source.count(marker) == 1, (rel, marker)
    insertion = ("\n#if HOTR_INTERNAL_LEVEL_PREVIEW264\n"
                 "            if(Environment.GetEnvironmentVariable(\"HOTR_REVIEW292_BUILD\")==\"1\" &&\n"
                 "               PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)==\"com.heartoftherain.integration292\")"
                 + result + "\n#endif")
    if insertion not in source:
        source = source.replace(marker, marker + insertion)
        file.write_text(source, encoding="utf-8")
print("Prepared isolated Level 14 Android scene at", CLONE)
