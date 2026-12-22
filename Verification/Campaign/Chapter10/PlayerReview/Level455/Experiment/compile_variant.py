'''Compile an isolated counterfactual from the local Unity Editor response file.
Writes only inside .verification-cache on F:. Does not modify the Unity project.
'''
from pathlib import Path
import hashlib, json, os, re, subprocess, sys
HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[5]
UNITY=ROOT/'Unity'
ASSETS=UNITY/'Assets/HeartOfTheRain'
BUILD=ROOT/'.verification-cache/PlayerReview451_500/L455Analysis/Spatial'
ED=Path('C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Data')
if ROOT.drive.upper()!='F:':raise RuntimeError('Use the F: workspace')
BUILD.mkdir(parents=True,exist_ok=True)
(BUILD/'Temp').mkdir(exist_ok=True)
os.environ.update(TEMP=str(BUILD/'Temp'),TMP=str(BUILD/'Temp'),DOTNET_PROCESSOR_COUNT='2',
                  DOTNET_ADD_GLOBAL_TOOLS_TO_PATH='0',
                  DOTNET_CLI_HOME=str(BUILD/'Home'),DOTNET_CLI_TELEMETRY_OPTOUT='1')
src=max((UNITY/'Library/Bee/artifacts').glob('*/Assembly-CSharp.rsp'),key=lambda f:f.stat().st_mtime)
rsp=src.read_text('utf-8-sig')
assert '-define:UNITY_EDITOR\n' in rsp and '-define:UNITY_2022_3_62' in rsp
def sub(old,new):
 global rsp
 assert rsp.count(old)==1,old
 rsp=rsp.replace(old,new)
def shadow(path,marker,extra):
 original=ASSETS/path
 out=BUILD/original.name
 data=original.read_text(encoding='utf-8-sig')
 assert data.count(marker)==1,marker
 out.write_text(data.replace(marker,extra+marker),encoding='utf8')
 sub('"'+original.relative_to(UNITY).as_posix()+'"','"'+out.as_posix()+'"')
# Only occupied coordinates respond. One pin per activation and coordinate.
# Independent Seeker child activations each get a separate contact.
shadow('M48/Runtime/ChapterNineObstacleRules.cs','            // One line passing through an entire sheet','''
            if (Level.chapterTenVersion == 1) {
                var fastener = pins.FirstOrDefault(q=>q.x==piece.x && q.y==piece.y);
                if (fastener==null || !acceptedDamage.Add(activation+"/sheet/"+sheet+"/"+Key(piece.x,piece.y))) return;
                pins.Remove(fastener);
                WinterEvent(step,"pin",fastener,time,sheet,fastener.index);
                return;
            }
''')
# Reuse existing obstacle target ranking, excluding empty areas of the sheet.
shadow('M46/Runtime/BoardModel.cs','            if(UnderBlueprint(p))return true;','''
            if(Level.chapterTenVersion==1 && UnderBlueprint(p))
                return sheetPins[coveredSheets[Key(p.x,p.y)]].Any(q=>q.x==p.x&&q.y==p.y);
''')
if '--split' not in sys.argv:
 shadow('M46/Runtime/LivePowerPlan.cs','        public bool CanConvert(int x,int y)','''
        public bool CanRepeatPinLane(int x,int y,bool vertical) {
            var p=board.At(x,y);
            return board.Level.chapterTenVersion==1 && p!=null && board.UnderBlueprint(p)
                && board.CanDamageSeekerObstacle(p,-1) && board.HasStackOnPinLane(x,y,vertical);
        }
''')
 path=BUILD/'ChapterNineObstacleRules.cs'
 raw=path.read_text(encoding='utf-8')
 mark='        void HitBlueprint(Piece piece,BoardStep step,float time,string activation,bool direct)'
 assert raw.count(mark)==1
 path.write_text(raw.replace(mark,'''
        public bool HasStackOnPinLane(int x,int y,bool vertical) =>
            sheetPins[coveredSheets[Key(x,y)]].Where(p=>vertical?p.x==x:p.y==y)
                .GroupBy(p=>Key(p.x,p.y)).Any(g=>g.Count()>1);
'''+mark),encoding='utf-8')
 shadow('M46/Runtime/GoldenSeekerComboPlan.cs','if(same)continue;', 'if(same && live?.CanRepeatPinLane(x,y,vertical)==true)same=false;')
rsp=re.sub(r'^-refout:.*\n','',rsp,flags=re.M)
rsp=re.sub(r'^-out:.*$',lambda m:'-out:"'+(BUILD/'Assembly-CSharp.dll').as_posix()+'"',rsp,flags=re.M)
assert [s for s in rsp.splitlines() if s.startswith(('-out:', '-refout:'))]==['-out:"'+(BUILD/'Assembly-CSharp.dll').as_posix()+'"']
(BUILD/'Variant.rsp').write_text(rsp,encoding='utf-8')
process=subprocess.run([ED/'NetCoreRuntime/dotnet.exe',ED/'DotNetSdkRoslyn/csc.dll','@'+str(BUILD/'Variant.rsp')],
                       cwd=UNITY,stdout=subprocess.PIPE,stderr=subprocess.STDOUT)
(BUILD/'Variant.log').write_bytes(process.stdout)
if process.returncode:
 print(process.stdout.decode('utf-8',errors='replace')[:1180]);sys.exit(process.returncode)
print('Managed experiment compiled at',BUILD)
