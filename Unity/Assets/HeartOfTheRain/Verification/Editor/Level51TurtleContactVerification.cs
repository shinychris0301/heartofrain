#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class Level51TurtleVerification
    {
        [Serializable] sealed class RowContact
        {
            public int row,direction,fromX,toX,rolls,steps;
            public string trigger,status,sourceId;
            public bool edge,checkpointPassed;
        }
        [Serializable] sealed class ContactReport
        {
            public string status,error="",scope="Native Unity model contacts/transactions and playback metadata. Isolated Level51 fixtures; no device/rendering claim.";
            public int checks,oldEdgeSkips;
            public bool reinforcedPolicyPending=true;
            public List<RowContact> cases=new List<RowContact>();
        }
        static ContactReport contactReport;
        sealed class RowFixture { public LevelData level;public int ax,ay,bx,by,actorX; }
        static HashSet<int> Matched(int[,] colors)
        {
            var result=new HashSet<int>();
            for(int y=0;y<9;y++)for(int x=0;x<9;x++){
                int c=colors[x,y];if(c<0)continue;
                if(x<7&&colors[x+1,y]==c&&colors[x+2,y]==c)for(int d=0;d<3;d++)result.Add(y*9+x+d);
                if(y<7&&colors[x,y+1]==c&&colors[x,y+2]==c)for(int d=0;d<3;d++)result.Add((y+d)*9+x);
                if(x<8&&y<8&&colors[x+1,y]==c&&colors[x,y+1]==c&&colors[x+1,y+1]==c){result.Add(y*9+x);result.Add(y*9+x+1);result.Add((y+1)*9+x);result.Add((y+1)*9+x+1);}
            }
            return result;
        }
        static RowFixture Fixture(int row,int direction,string trigger,bool edge=false,bool enabled=true)
        {
            int actorX=edge?(direction>0?0:8):trigger=="match"?4:direction>0?2:6;
            var cells=Enumerable.Range(0,81).Select(key=>new Cell(key%9,key/9)).ToArray();
            var obstacles=new List<ObstacleCell>{new ObstacleCell{x=actorX,y=row,family="millcart",hp=1}};
            if(row>0)foreach(int x in new[]{0,actorX,8}.Distinct())obstacles.Add(new ObstacleCell{x=x,y=row-1,family="crate",hp=2});
            var powers=trigger=="power"?new[]{new OpeningPowerCell{x=actorX==0?8:0,y=row,kind=4}}:Array.Empty<OpeningPowerCell>();
            var level=new LevelData{id="C02_L051",globalLevel=51,columns=9,rows=9,tileSeed=51023,movesProposal=23,
                tilePaletteVersion=1,chapterTwoReferenceVersion=1,turtleRollVersion=enabled?1:0,millCartCrateSweep=true,millCartSweepVersion=1,
                anchoredCrates=true,activeColors=new[]{1,2,4,5},activeCells=cells,spawnPoints=Array.Empty<Cell>(),
                initialPowerUps=powers,obstacles=obstacles.ToArray(),mossRegrowth=new GrowthRule{enabled=false}};
            level.goals=new[]{new Goal{family="millcart",count=1}}.Concat(row>0?new[]{new Goal{family="crate",count=obstacles.Count-1}}:Array.Empty<Goal>()).ToArray();
            int side=edge?(actorX==0?1:7):actorX-direction;
            int start=Math.Min(row,6),middle=start+1,giver=edge?(actorX==0?2:6):side-direction;
            int[] palette={1,2,4,5};var colors=new int[9,9];var random=new System.Random(7151+row*17+direction);
            bool found=false;
            for(int attempt=0;attempt<20000&&!found;attempt++){
                foreach(var cell in cells)colors[cell.x,cell.y]=obstacles.Any(o=>o.x==cell.x&&o.y==cell.y)||powers.Any(p=>p.x==cell.x&&p.y==cell.y)?-1:
                    trigger=="match"?palette[random.Next(4)]:palette[(cell.x+2*cell.y)%4];
                if(trigger=="match"){
                    colors[side,start]=1;colors[side,middle]=2;colors[side,start+2]=1;colors[giver,middle]=1;
                    if(Matched(colors).Count!=0)continue;
                    colors[side,middle]=1;colors[giver,middle]=2;
                    var matched=Matched(colors);colors[side,middle]=2;colors[giver,middle]=1;
                    if(!matched.SetEquals(new[]{start*9+side,middle*9+side,(start+2)*9+side}))continue;
                }
                found=Matched(colors).Count==0;
            }
            Need(found,"Unable to prepare a stable native contact fixture.");
            level.initialTiles=cells.Where(cell=>colors[cell.x,cell.y]>=0).Select(cell=>new GemCell{x=cell.x,y=cell.y,color=colors[cell.x,cell.y]}).ToArray();
            return new RowFixture{level=level,ax=trigger=="match"?giver:trigger=="power"?(actorX==0?8:0):actorX,
                ay=trigger=="match"?middle:row,bx=side,by=middle,actorX=actorX};
        }
        static TurnResult Invoke(RowFixture fixture,BoardModel board,string trigger,BoosterInventory stock=null)
        {
            if(trigger=="match")return board.Swap(fixture.ax,fixture.ay,fixture.bx,fixture.by);
            if(trigger=="power")return board.Tap(fixture.ax,fixture.ay);
            return board.UseBooster(BoosterKind.Hammer,fixture.ax,fixture.ay,stock);
        }
        static void CheckContact(int row,int direction,string trigger,bool edge=false)
        {
            var fixture=Fixture(row,direction,trigger,edge);var board=new BoardModel(fixture.level);
            int actor=board.At(fixture.actorX,row).id;var stock=new BoosterInventory{hammer=1,axe=0,ram=0,atlas=0};
            var result=Invoke(fixture,board,trigger,stock);
            var rolls=result.steps.Where(step=>step.turtleRoll!=null).ToArray();
            Need(result.accepted&&rolls.Length>0,"A qualifying contact must activate on every row and direction.");
            var first=rolls[0];var meta=first.turtleRoll;var motion=first.motion.Single(m=>m.id==actor);
            string source=trigger=="match"?"match":trigger=="power"?"power":"booster";
            Need(meta.actorId==actor&&meta.row==row&&meta.direction==direction&&meta.sourceKind==source&&!string.IsNullOrEmpty(meta.sourceId),"Activation metadata must retain its real contact source, row and direction.");
            Need(meta.fromX==fixture.actorX&&meta.toX==(direction>0?8:0)&&motion.fromY==row&&motion.toY==row&&motion.delay==.18f,
                "The shell must roll along its current row toward the requested/available boundary.");
            Need(first.after.goals.Single(goal=>goal.family=="millcart").count==1&&first.after.pieces.Any(piece=>piece.id==actor&&piece.hp==1),
                "A contact/roll must retain the actor and its goal until a separate bottom delivery.");
            Need(result.steps.All(step=>step.damage.All(hit=>hit.id!=actor))&&rolls.All(step=>step.damage.GroupBy(hit=>hit.id).All(group=>group.Count()==1)),
                "Activating must not damage the Turtle or repeatedly damage an obstacle within one pass.");
            Need(rolls.Select(step=>step.turtleRoll.actorId+"/"+step.turtleRoll.sourceId).Distinct().Count()==rolls.Length&&result.steps.Count<512,
                "Same-source contacts must deduplicate without a self-retrigger chain.");
            foreach(var roll in rolls){
                Need(roll.duration>=roll.turtleRoll.unrollStart+.18f-.0001f,"Every activation must retain retraction/travel/emergence time.");
                foreach(var removed in roll.removed.Where(item=>item.piece.family=="gem"))
                    Need(Math.Abs(removed.time-(.18f+Math.Abs(removed.piece.x-roll.turtleRoll.fromX)*.12f))<.0001f,"Gem contact must align with constant-speed row travel.");
            }
            Need(result.steps.Count(step=>step.kind=="cartExit")==(row==0?1:0)&&board.Goals["millcart"]==(row==0?0:1),"Only bottom delivery may collect the Turtle, once.");
            Need(board.Moves==(trigger=="hammer"?23:22)&&stock.hammer==(trigger=="hammer"?0:1),"A tool must spend its stock once; an ordinary command spends one move.");
            var checkpoint=board.Checkpoint();var restored=BoardModel.FromCheckpoint(fixture.level,JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(checkpoint)));
            Need(CampaignReplayRules.Fingerprint(board)==CampaignReplayRules.Fingerprint(restored)&&checkpoint.random==restored.Checkpoint().random,"Contact checkpoint/RNG recovery diverged.");
            var playback=BoardPlayback.Build(result.steps,fixture.level);
            var playbackRolls=PlaybackSteps(playback).Where(step=>step.turtleRoll!=null).ToArray();
            Need(playbackRolls.Length==rolls.Length&&playbackRolls.All(step=>step.motion.Any(m=>m.id==step.turtleRoll.actorId)),"Active playback tracks must preserve the model-owned Turtle metadata/motion.");
            contactReport.cases.Add(new RowContact{row=row,direction=direction,trigger=trigger,edge=edge,fromX=meta.fromX,toX=meta.toX,
                rolls=rolls.Length,steps=result.steps.Count,status=board.Status,sourceId=meta.sourceId,checkpointPassed=true});
            RecordComponent("Row"+row+"_"+(direction>0?"Right":"Left")+"_"+trigger+(edge?"_Edge":""),fixture,trigger,result,board);
        }
        static System.Collections.Generic.IEnumerable<BoardStep> PlaybackSteps(System.Collections.Generic.IEnumerable<BoardStep> source){
            foreach(var step in source){yield return step;if(step.playbackTracks!=null)foreach(var child in PlaybackSteps(step.playbackTracks.Select(track=>track.step)))yield return child;}
        }
        static void CheckLegacyEdges()
        {
            foreach(int direction in new[]{-1,1}){
                var fixture=Fixture(4,direction,"match",true,false);var board=new BoardModel(fixture.level);
                var result=Invoke(fixture,board,"match");int match=result.steps.FindIndex(step=>step.kind=="match");
                Need(result.accepted&&match>=0&&result.steps[match+1].kind!="cartTravel","The unflagged edge reproduction must retain its original missed initial activation.");
                contactReport.oldEdgeSkips++;
            }
            var level=LowerRow(true);level.turtleRollVersion=0;
            Need(new BoardModel(level).Tap(0,4).steps.All(step=>step.turtleRoll==null&&step.kind!="cartTravel"),"Unflagged saved definitions must retain direct-hit protection.");
            level.turtleRollVersion=1;level.globalLevel=52;level.id="C02_L052";
            bool rejected=false;try{new BoardModel(level);}catch(ArgumentException){rejected=true;}
            Need(rejected,"Turtle flag must reject use outside Level51; this is a scope guard, not Level52 gameplay coverage.");
        }
        public static void RunContacts()
        {
            contactReport=new ContactReport();int exit=1;
            try{
                CheckLegacyEdges();
                foreach(int row in Enumerable.Range(0,9))foreach(int direction in new[]{-1,1})foreach(string trigger in new[]{"match","power","hammer"})CheckContact(row,direction,trigger);
                foreach(int row in Enumerable.Range(1,7))foreach(int direction in new[]{-1,1})CheckContact(row,direction,"match",true);
                contactReport.status="PASS_LEVEL51_TURTLE_CONTACTS";exit=0;Debug.Log(contactReport.status+" checks="+contactReport.checks+" cases="+contactReport.cases.Count);
            }catch(Exception error){contactReport.status="FAIL_LEVEL51_TURTLE_CONTACTS";contactReport.error=error.ToString();Debug.LogException(error);}
            finally{Directory.CreateDirectory(Output);File.WriteAllText(Path.Combine(Output,"Contacts.json"),JsonUtility.ToJson(contactReport,true));}
            EditorApplication.Exit(exit);
        }
    }
}
#endif
