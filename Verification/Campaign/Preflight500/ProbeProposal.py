"""Generate and exercise a proposed change without modifying the Unity project."""
from pathlib import Path
import difflib,subprocess,shutil

O=Path(__file__).resolve().parent
repo=O.parents[2]
work=Path("F:/HOTR_BuildTemp/Preflight500Release")
src=repo/"Unity/Assets/HeartOfTheRain/M47/Runtime/PlaybackPreparationJob79.cs"
text=src.read_text(encoding="utf-8-sig")
def method(source):
    start=source.index('        public static LevelData CaptureGeometry(')
    return source[start:source.index('        public static bool TryCreatePureSwapPrefix',start)]
old=method(text)
new=old[:old.index('            bool preserveIdentity=')]+old[old.index('            // Both the swap'):]
new=new[:new.index('                id=preserveIdentity?')]+'''                id=source.id,chapterTwoReferenceVersion=source.chapterTwoReferenceVersion,turtleRollVersion=turtle?1:0,
                chapterThreeReferenceVersion=source.chapterThreeReferenceVersion,
                chapterFourVersion=source.chapterFourVersion,
'''+new[new.index('                chapterFiveVersion='):]
new=new.replace('                chapterTenVersion=source.chapterTenVersion,','''                chapterSevenVersion=source.chapterSevenVersion,
                chapterEightVersion=source.chapterEightVersion,
                chapterNineVersion=source.chapterNineVersion,
                chapterTenVersion=source.chapterTenVersion,''').replace('blueprints=source.IsChapterTen?', 'blueprints=source.UsesChapterNineObstacles?')
assert new.count("chapterTenVersion=")==1 and "preserveIdentity" not in new
name=src.relative_to(repo).as_posix()
updated=text.replace(old,new)
patch=''.join(difflib.unified_diff(text.splitlines(True),updated.splitlines(True),'a/'+name,'b/'+name))
(O/'PlaybackGeometry.patch').write_text(patch,encoding="utf-8",newline="\n")
# Keep the signed build, active source and baseline receipts intact. Only the control in the diagnostic executable changes.
runner=work/"GeometryProposal"
runner.mkdir(exist_ok=True)
for f in ['Assembly-CSharp.dll','Study.csproj']:
    shutil.copyfile(work/'Seq425'/f,runner/f)
code=(O/'CheckPlayback.cs').read_text(encoding='utf-8')
code=code[:code.index("    LevelData FullControl(")]+code[code.index("    var fullControl="):]
code=code.replace("FullControl(","Proposed.CaptureGeometry(").replace('Playback425/','GeometryProposal/')
(runner/'Program.cs').write_text(code+"""\nstatic class Proposed {
    // The test driver is a separate assembly. Call the runtime\'s internal method through this adapter.
    public static IEnumerable<ReferenceVaultDefinition> AllReferenceVaults(this LevelData source) =>
        (IEnumerable<ReferenceVaultDefinition>)typeof(LevelData).GetMethod("AllReferenceVaults",
            System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(source,null);
"""+method(updated)+"}\n",encoding='utf-8')
subprocess.run(["dotnet","run","--project",str(runner/'Study.csproj'),"--configuration","Release","--artifacts-path",
    str(work/'BuildChecks/GeometryProposal'),"--",str(repo),str(work)],check=True)
for name in ("Phases.json","Issues.json"):
    if (runner/name).read_bytes()!=(work/"Playback425"/name).read_bytes():
        raise ValueError(f"{name} differs from in-memory control")
print("Proposed method matches all control outcomes")
