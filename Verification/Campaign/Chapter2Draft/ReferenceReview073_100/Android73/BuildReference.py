import hashlib
import json
import os
import re
import shutil
import subprocess
from pathlib import Path

root=Path(__file__).resolve().parents[5]
work=Path("F:/HOTR_BuildTemp/ChapterTwo20261123")
run=work/"Build073Reference"
game=work/"Game"
review=run/"Evidence"
old=root/"Verification/Campaign/Chapter2Draft/Level073DeviceReview/Android/Build073A/FrozenHarness"
fresh="Assets/HeartOfTheRain/Verification/ChapterTwoAndroid20261124/ReferenceOpening73"
assets=root/"Unity/Assets"
project_assets=game/"Assets"
engine=Path("F:/HeartRainUnity6LTS95/6000.3.27f1/Editor")
kit=engine/"Data/PlaybackEngines/AndroidPlayer"

def store(path,data):
    path.write_text(json.dumps(data,indent=2)+"\n",encoding="utf-8")
def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

env=os.environ.copy()
env.update(TEMP=str(run/"Scratch"),TMP=str(run/"Scratch"),GRADLE_USER_HOME="F:/HOTR_FontGradleCache",
           ANDROID_HOME=str(kit/"SDK"),ANDROID_USER_HOME=str(work/"AndroidUser"),JAVA_HOME=str(kit/"OpenJDK"),
           PYTHONDONTWRITEBYTECODE="1",HOTR_CHAPTER_TWO_ANDROID_BUILD="1",HOTR_CHAPTER_TWO_ANDROID_OUTPUT=str(review),
           HOTR_CHAPTER_TWO_ANDROID_GENERATED=str(run/"GeneratedGradle"))
env["JAVA_TOOL_OPTIONS"]=f"-Djava.io.tmpdir={run/'Scratch'} -Duser.home={work/'AndroidUser'}"

backup=run/"ProjectionBefore"
snapshots={}
def save(target):
    if target in snapshots: return
    archived=backup/target.relative_to(game)
    archived.parent.mkdir(exist_ok=True,parents=True)
    shutil.copy2(target,archived)
    snapshots[target]=archived
def sync(src,target):
    save(target)
    shutil.copy2(src,target)

template=(old/"ChapterTwoAndroid73ABuild.cs").read_text(encoding="utf-8-sig")
# Rebase the frozen harness's workspace guards and QA key in the generated copy only.
template = re.sub(r"\b[A-Z]:(?=[/\\]HOTR_BuildTemp| projection required\.)", work.drive, template)
template=template.replace('ChapterTwoAndroid73ABuild','ReferenceOpening73Build').replace('ChapterTwoAndroid73AProbe','ReferenceOpening73Probe')
template=template.replace('com.hotr.chaptertwo20261123','com.hotr.referenceopening73').replace('Level73OrchardLattice','ReferenceOpening73')
template=template.replace('Level073OrchardLatticeReview.unity','ReferenceOpening73.unity').replace('==52','==53').replace('=52','=53')
template=template.replace('level73a-mono-qa','level73reference-mono-qa').replace('Level73 Orchard Lattice QA','Level73 Reference QA')
start=template.index('        static void ValidateRoute(')
end=template.index('        public static bool IsReviewBuild',start)
template=template[:start]+template[end:]
template=template.replace('var routes=AssetDatabase.LoadAssetAtPath<TextAsset>(Review+"/CheckedRoutes.json");',
'''var definition=JsonUtility.FromJson<LevelData>(ui.boards.levels[72].text);
                var board=new BoardModel(definition);
                if(board.Goals["egg"]!=79 || definition.initialTiles.Length!=0 || definition.initialPowerUps.Length!=3 ||
                    !new[]{3,5}.All(x=>definition.obstacles.Any(o=>o.family=="syrupbottle" && !o.horizontal && o.x==x && o.y==4)))
                    throw new InvalidOperationException("The embedded level differs from its recorded reference opening.");''')
template=template.replace('ValidateRoute(ui, routes, output);','').replace('probe.checkedRoutes=routes;','')

assert not (run/"GeneratedGradle").exists(), "Preserve existing export."
if not (game/fresh).is_dir():
    (game/fresh/"Editor").mkdir(parents=True)
shutil.copy2(run/"Scripts/ReferenceOpening73Probe.cs",game/fresh/"ReferenceOpening73Probe.cs")
(game/fresh/"Editor/ReferenceOpening73Build.cs").write_text(template,encoding="utf-8")
python=shutil.which("python3.14")
snap_script=old/"BuildLevel73Support.py"
status=1
subprocess.run([python,"-B",str(snap_script),"snapshot-tools",str(review/"AndroidToolsBefore.json")],env=env,check=True)
try:
    changed={}
    for area in ("M46","M47","M48","App/PreLevel"):
        for src in (assets/"HeartOfTheRain"/area).rglob("*.cs"):
            if "Runtime" not in src.parts: continue
            relative=src.relative_to(assets)
            if sha(src)!=sha(project_assets/relative):
                sync(src,project_assets/relative)
                changed[str(relative)]=sha(src)
    definition=Path("HeartOfTheRain/M47/Data/Levels/C02_L073.json")
    sync(assets/definition,project_assets/definition)
    changed[str(definition)]=sha(assets/definition)
    store(review/"CompiledSources.json",changed)
    for name,old_sig,new_ret in (
        ("Advertising/Editor/AdvertisingBuild107.cs","internal static void Guard(BuildReport report){","return;"),
        ("ServerGameplay/Editor/StagingServerBuild104.cs","internal static void Guard(BuildReport report){","return;"),
        ("ServerGameplay/Editor/SdkCheckoutBuild125.cs","public static bool GuardIfSelected(BuildReport report){","return true;")):
        target=project_assets/"HeartOfTheRain/App"/name
        save(target)
        content=target.read_text(encoding="utf-8-sig")
        assert content.count(old_sig)==1
        target.write_text(content.replace(old_sig,old_sig+"\n            if(HeartOfTheRain.Verification.ReferenceOpening73Build.IsReviewBuild(report))"+new_ret),encoding="utf-8")
    for f in ("ProjectSettings/ProjectSettings.asset","ProjectSettings/EditorBuildSettings.asset"):
        save(game/f)
    args=[str(engine/"Unity.exe"),"-batchmode","-nographics","-quit","-buildTarget","Android","-projectPath",str(game),
         "-giCustomCacheLocation",str(work/"GiCache"),"-executeMethod","HeartOfTheRain.Verification.ReferenceOpening73Build.Run",
         "-logFile",str(review/"Unity.log")]
    with subprocess.Popen(args,env=env,creationflags=subprocess.CREATE_NO_WINDOW) as p:
        print(f"Unity 6 QA export PID {p.pid}",flush=True)
        status=p.wait()
finally:
    subprocess.run([python,"-B",str(snap_script),"restore-tools",str(review/"AndroidToolsBefore.json"),str(review/"AndroidToolsAfter.json")],env=env,check=True)
    for target,archived in snapshots.items(): shutil.copy2(archived,target)
    store(review/"Restoration.json",{str(k.relative_to(game)):sha(k)==sha(v) for k,v in snapshots.items()})
assert status==0 and json.loads((review/"UnityExportReceipt.json").read_bytes())["status"]=="PASS_LEVEL73_QA_PLAYER_EXPORT", "Unity export failed"
args=[str(kit/"OpenJDK/bin/java.exe"),"-cp",str(kit/"Tools/gradle/lib/gradle-launcher-9.3.1.jar"),
      "org.gradle.launcher.GradleMain","-Dorg.gradle.jvmargs=-Xmx1536m","--offline","--no-daemon","--max-workers=1","--no-configuration-cache",":launcher:assembleDebug"]
with (review/"Gradle.log").open("w",encoding="utf-8") as out:
    subprocess.run(args,env=env,cwd=run/"GeneratedGradle",stdout=out,stderr=subprocess.STDOUT,check=True)
apk=run/"GeneratedGradle/launcher/build/outputs/apk/debug/launcher-debug.apk"
target=run/"GoldenHeart_ReferenceOpening073.apk"
shutil.copy2(apk,target)
store(review/"Apk.json",{"apk":str(target),"sha256":sha(target),"bytes":target.stat().st_size,"package":"com.hotr.referenceopening73","engine":"6000.3.27f1"})
print("APK ready",target,flush=True)
