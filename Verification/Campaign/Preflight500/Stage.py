"""Reproduce the 1–500 difficulty study. Uses the current Chapter 10 policy and tutorial branches."""
from pathlib import Path
import sys, hashlib, zipfile, shutil
O=Path(__file__).resolve().parent
S=O.parent
D=S.parents[1]
A=D/'Unity/Assets/HeartOfTheRain'
P=Path(sys.argv[1]).resolve()
apk=Path(sys.argv[2]).resolve()
assert D.drive=='F:' and P.drive=='F:' and apk.drive=='F:' and P!=D and P.is_relative_to(Path('F:/HOTR_BuildTemp'))
with zipfile.ZipFile(apk) as ar:
 raw=ar.read('assets/bin/Data/Managed/Assembly-CSharp.dll')
print('Player assembly',hashlib.sha256(raw).hexdigest())
for name in ['Seq','Difficulty','FreshStudy']:
 t=P/name;t.mkdir(exist_ok=True)
 shutil.copyfile(S/'Chapter10/PlayerReview/Study.csproj.template',t/'Study.csproj')
 (t/'Assembly-CSharp.dll').write_bytes(raw)
shutil.copyfile(O/'Sequential.cs',P/'Seq/Program.cs')
def segment(name,start,end):
 text=(A/'M47/Runtime'/f'{name}.cs').read_text(encoding="utf-8-sig")
 return text[text.index(start):text.index(end,text.index(start))]
# Only the instructions the live game prescribes. The decision policy never looks at a future tile.
lessons='''
using HeartOfTheRain.M46;
sealed class Lessons {
    public readonly BoardModel board;
    int CurrentLevel=>board.Level.globalLevel;
    void ResetHint(){}
    public Lessons(BoardModel value){board=value;BeginMatchLesson();}
    public void Next(TurnResult r){
        if(!EarlyMatchActive)return;
        if(lessonTo==null)lessonFrom=null;
        else AdvanceMatchLesson(r);
    }
    public (int x,int y,int u,int v)? Guide(){
        if(board.LaserOpeningPending442){
            int x=board.Turn==0?2:3,y=board.Turn==0?5:0;
            return (x,y,x+1,y);
        }
        if(board.MillCartOpeningPending){
            var v=board.Level.millCartOpeningSwap;return (v[0].x,v[0].y,v[1].x,v[1].y);
        }
        var p=board.LockerLessonRocket();
        if(p!=null)return (p.x,p.y,p.x,p.y);
        if(lessonFrom==null)return null;
        var end=lessonTo??lessonFrom;
        return (lessonFrom.x,lessonFrom.y,end.x,end.y);
    }
''' + segment('OpeningMatchLesson','Cell lessonFrom,','static readonly string[][] MatchInstructions').replace('int hammerStage;','') + segment('ChapterFourMatchLesson','static bool IsChapterFourMatchLesson','static readonly string[][] chapterFourInstructions') + segment('GardenMatchLesson','static bool IsGardenLesson','static readonly string[][] gardenInstructions') + segment('GardenMatchLesson','void BeginRainKeyLesson()', 'static readonly string[][] rainKeyInstructions') + '}\n'
(P/'Difficulty/Lessons.cs').write_text(lessons,encoding='utf-8')
(P/'FreshStudy/Lessons.cs').write_text(lessons,encoding='utf-8')
player=(S/'Chapter10/PlayerReview/Player.cs').read_text(encoding='utf-8-sig')
def amend(old,new):
 global player
 assert player.count(old)==1,old
 player=player.replace(old,new)
amend('Enumerable.Range(451,50)','Enumerable.Range(1,500)')
amend('n<451','n<1')
amend('451 through 500','1 through 500')
amend('C10_L{n}.json','C{(n-1)/50+1:00}_L{n:000}.json')
amend('!level.IsChapterTen || ','')
amend('IncludeFields=true,IgnoreReadOnlyProperties=true','IncludeFields=true,IgnoreReadOnlyProperties=true,NumberHandling=System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString')
amend('HOTR/visible/451-500/v1','HOTR/preflight/1-500/v1')
amend('int.Parse(args[5]),1,2','int.Parse(args[5]),1,4')
amend('var rand=new Random(t.decisionSeed);','''var rand=new Random(t.decisionSeed);
            TurnResult tool=b.OpeningHammerPending?b.UseFreeOpeningHammer(level.freeOpeningHammerX,level.freeOpeningHammerY):
                b.OpeningRamPending?b.UseFreeOpeningRam():b.OpeningAxePending?b.UseFreeOpeningAxe():
                b.OpeningAtlasPending?b.UseFreeOpeningAtlas():null;
            if(tool!=null)Check(tool.accepted && b.Turn==0 && b.Moves==level.movesProposal,"free lesson");
            var lessons=new Lessons(b);''')
amend('var m=new VisibleBoard(b,opening).Pick(rand,combo,t.style);','''var m=lessons.Guide() is {} g ? new Move(g.x,g.y,g.u,g.v) : new VisibleBoard(b,opening).Pick(rand,combo,t.style);''')
amend('b.Validate();','b.Validate(); lessons.Next(turn);')
amend('if(level.floorTransportVersion>=3)','if(level.floorTransportVersion>=3 && b.Goals.ContainsKey("floor"))')
amend('if (b.Goals.ContainsKey("petal")','if (level.UsesChapterFourReferenceRules && b.Goals.ContainsKey("petal")')
(P/'Difficulty/Player.cs').write_text(player,encoding='utf-8')

source=(A/'Verification/Editor/ChapterTwoReferenceSolver.cs').read_text(encoding="utf-8-sig")
imports='using System.Diagnostics;using System.Globalization;using HeartOfTheRain.M46;using HeartOfTheRain.M48;'
beam=source[source.index('namespace HeartOfTheRain.Verification'):source.index('static string Root =>')]+source[source.index('static ReplayMove Swap('):source.index('static bool Verify(')]
(P/'FreshStudy/Beam.cs').write_text('#pragma warning disable CS0649\n'+imports+'\n'+beam+'} }\n',encoding='utf-8')
shutil.copyfile(O/'PlayerRoutes.cs',P/'FreshStudy/Program.cs')
