#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class Level51TurtleVerification
    {
        [Serializable] sealed class ComponentExpectation
        {
            public int actionIndex,row,direction,fromX,toX,barrierX=-1,barrierY=-1,barrierHpBefore,barrierHpAfter;
            public string sourceKind,sourceId,barrierFamily;
            public bool requireTravel,barrierContact;
        }
        [Serializable] sealed class ComponentCase
        {
            public string name,definitionJson,definitionSHA256;
            public bool component=true;
            public CampaignReplay route;
            public ComponentExpectation[] expectations;
        }
        [Serializable] sealed class ComponentBundle
        {
            public int version=1,level=51;
            public string definitionSHA256;
            public List<ComponentCase> cases=new List<ComponentCase>();
        }
        [Serializable] sealed class ObstacleFact
        {
            public string family;
            public int hpBefore,hpAfter,fromX,toX,contacts;
            public bool powerOnly;
        }
        [Serializable] sealed class FinalReport
        {
            public string status,error="",scope="Native Unity Level51-only model/transaction fixtures. Component definitions are separate from the authored board. No Android or human-balance claim.";
            public int checks,cases,cascadeSeed,cascadeRolls;
            public int[] cascadeRows;
            public bool duplicateContactPassed,powerAdjacentIgnored,legacyCheckpointPassed;
            public List<ObstacleFact> obstacles=new List<ObstacleFact>();
        }
        static ComponentBundle components;
        static FinalReport finalReport;
        static string AuthoredFile=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../Verification/Campaign/Chapter2Draft/C02_L051.json"));

        static void RecordComponent(string name,RowFixture fixture,string trigger,TurnResult result,BoardModel board,
            ObstacleCell barrier=null,int before=0,int after=0,bool struck=false)
        {
            if(components==null)return;
            var first=result.steps.First(step=>step.turtleRoll!=null);var meta=first.turtleRoll;
            string definition=JsonUtility.ToJson(fixture.level);
            var opening=new BoardModel(fixture.level,(uint)fixture.level.tileSeed);
            components.cases.Add(new ComponentCase{name=name,definitionJson=definition,definitionSHA256=ProfileJson.Hash(definition),
                route=new CampaignReplay{level=51,seed=fixture.level.tileSeed,budget=23,expectedStatus=board.Status,
                    actions=new[]{new ReplayMove{kind=trigger=="match"?"swap":trigger=="power"?"tap":"hammer",
                        ax=fixture.ax,ay=fixture.ay,bx=fixture.bx,by=fixture.by,before=CampaignReplayRules.Fingerprint(opening),after=CampaignReplayRules.Fingerprint(board)}}},
                expectations=new[]{new ComponentExpectation{actionIndex=0,row=meta.row,direction=meta.direction,sourceKind=meta.sourceKind,sourceId=meta.sourceId,fromX=meta.fromX,toX=meta.toX,
                    requireTravel=meta.fromX!=meta.toX,barrierX=barrier?.x??-1,barrierY=barrier?.y??-1,barrierFamily=barrier?.family,
                    barrierHpBefore=before,barrierHpAfter=after,barrierContact=struck}}});
        }
        static void CheckBarrier(string family,int hp,bool powerOnly,bool shared=false,bool zeroDistance=false)
        {
            var fixture=Fixture(4,1,"match");int x=zeroDistance?5:6;
            var obstacle=new ObstacleCell{x=x,y=4,family=family,hp=hp};
            fixture.level.obstacles=fixture.level.obstacles.Append(obstacle).ToArray();
            int width=shared?2:1,height=shared||family=="laser"?2:1;
            fixture.level.initialTiles=fixture.level.initialTiles.Where(tile=>tile.x<x||tile.x>=x+width||tile.y<4||tile.y>=4+height).ToArray();
            string goal=family=="cabinet"?"rainlight":family;
            int units=family=="cabinet"?4:1;
            var goals=fixture.level.goals.ToList();var existing=goals.FirstOrDefault(item=>item.family==goal);
            if(existing!=null)existing.count+=units;else goals.Add(new Goal{family=goal,count=units});fixture.level.goals=goals.ToArray();
            var board=new BoardModel(fixture.level);int id=board.At(x,4).id;
            var result=Invoke(fixture,board,"match");var roll=result.steps.First(step=>step.turtleRoll!=null);
            var meta=roll.turtleRoll;var remaining=roll.after.pieces.FirstOrDefault(piece=>piece.id==id);
            int after=remaining?.hp??0,contacts=roll.damage.Count(hit=>hit.id==id);
            bool survives=powerOnly||hp>1;
            Need(result.accepted&&meta.toX==(survives?x-1:8),"The shell must continue only if its single strike destroys the obstacle: "+family);
            Need(after==(powerOnly?hp:hp-1)&&contacts==(powerOnly?0:1),"A match-damageable blocker takes one hit; a power-only barrier remains untouched: "+family);
            Need(!roll.after.pieces.GroupBy(piece=>piece.y*9+piece.x).Any(group=>group.Count()>1),"A stopped shell must never overlap a surviving/shared obstacle.");
            if(shared)Need(roll.after.pieces.Where(piece=>piece.ownerId==id).Count()==4&&roll.after.pieces.Where(piece=>piece.ownerId==id).All(piece=>piece.hp==after),"Shared blocker contact must synchronize once across its four members.");
            Need(roll.after.goals.Single(item=>item.family=="millcart").count==1,"An obstacle impact must not collect the Turtle.");
            if(zeroDistance)Need(meta.fromX==meta.toX&&roll.motion.Count==1&&meta.unrollStart>meta.rollStart,"A blocked activation still requires a model-owned retract/impact/emerge cue.");
            finalReport.obstacles.Add(new ObstacleFact{family=family,hpBefore=hp,hpAfter=after,contacts=contacts,powerOnly=powerOnly,fromX=meta.fromX,toX=meta.toX});
            RecordComponent("Barrier_"+family+hp+(zeroDistance?"_Stationary":""),fixture,"match",result,board,obstacle,hp,after,contacts>0);
            BoardModel.FromCheckpoint(fixture.level,board.Checkpoint()).Validate();
        }
        static void CheckTriggerDeduplication()
        {
            const BindingFlags binding=BindingFlags.Instance|BindingFlags.NonPublic;
            var fixture=Fixture(4,1,"hammer");var board=new BoardModel(fixture.level);var actor=board.At(fixture.actorX,4);
            var hit=typeof(BoardModel).GetMethod("Hit",binding);var flush=typeof(BoardModel).GetMethod("FlushTurtleBodyContacts",binding);
            var source=new BoardStep{kind="power",before=board.Snapshot(),after=board.Snapshot()};
            string before=CampaignReplayRules.Fingerprint(board);
            hit.Invoke(board,new object[]{actor,source,.1f,"same_power",true,-1});
            hit.Invoke(board,new object[]{actor,source,.2f,"same_power_child",true,-1});
            Need(source.obstacleContacts.Count==1&&CampaignReplayRules.Fingerprint(board)==before,"Duplicate body contacts within one power wave must queue one non-damaging activation.");
            bool rejected=false;try{board.Checkpoint();}catch(InvalidOperationException){rejected=true;}
            Need(rejected,"A transient unresolved Turtle contact must not be silently checkpointed.");
            var result=new TurnResult{accepted=true};flush.Invoke(board,new object[]{result});
            Need(result.steps.Count==1&&result.steps[0].turtleRoll.sourceId=="same_power","One power wave must produce exactly one pass.");
            var duplicate=new BoardStep{kind="power"};hit.Invoke(board,new object[]{actor,duplicate,.1f,"same_power",true,-1});flush.Invoke(board,new object[]{result});
            Need(result.steps.Count==1,"Replaying the same source identity must not retrigger the shell.");
            var next=new BoardStep{kind="power"};hit.Invoke(board,new object[]{actor,next,.1f,"different_power",true,-1});flush.Invoke(board,new object[]{result});
            Need(result.steps.Count==2&&result.steps.Select(step=>step.turtleRoll.sourceId).Distinct().Count()==2,"A later independent source must be allowed to activate the same actor.");
            board.Checkpoint();finalReport.duplicateContactPassed=true;
            // Neighbor power color clearing is not an ordinary match or a body hit.
            var adjacent=Fixture(4,1,"power");
            adjacent.level.initialPowerUps[0].y=5;
            adjacent.level.initialTiles=adjacent.level.initialTiles.Where(tile=>tile.x!=0||tile.y!=5)
                .Append(new GemCell{x=0,y=4,color=1}).ToArray();
            var neighbor=new BoardModel(adjacent.level);var turn=neighbor.Tap(0,5);
            Need(turn.accepted&&turn.steps.Where(step=>step.turtleRoll!=null).All(step=>step.turtleRoll.sourceKind!="power"),"A nearby power clear must not masquerade as a direct Turtle body hit.");
            finalReport.powerAdjacentIgnored=true;
        }
        static void CheckFallAndLaterMatch()
        {
            // An existing Rocket+TNT clears three roof rows. The first direct
            // body hit rolls before gravity; later real refill matches can
            // trigger the same Turtle on its lower row in the same command.
            var original=JsonUtility.FromJson<LevelData>(File.ReadAllText(AuthoredFile));original.turtleRollVersion=1;
            original.millCartOpeningSwap=Array.Empty<Cell>(); // Synthetic combo fixture has no ordinary-tile lesson.
            original.initialPowerUps=new[]{new OpeningPowerCell{x=7,y=7,kind=21},new OpeningPowerCell{x=8,y=7,kind=4}};
            original.initialTiles=original.initialTiles.Where(tile=>tile.y!=7||tile.x<7).ToArray();
            for(int seed=51023;seed<51279;seed++){
                var board=new BoardModel(original,(uint)seed);var turn=board.Swap(7,7,8,7);
                var rolls=turn.steps.Where(step=>step.turtleRoll!=null).ToArray();
                var first=rolls.FirstOrDefault();
                if(first==null||first.turtleRoll.sourceKind!="power")continue;
                var lower=rolls.FirstOrDefault(step=>step.turtleRoll.sourceKind=="match"&&step.turtleRoll.row<first.turtleRoll.row);
                if(lower==null)continue;
                int firstIndex=turn.steps.IndexOf(first),lowerIndex=turn.steps.IndexOf(lower),actor=first.turtleRoll.actorId;
                Need(turn.accepted&&turn.steps.Skip(firstIndex+1).Take(lowerIndex-firstIndex-1).Any(step=>step.kind=="gravity"&&step.motion.Any(m=>m.id==actor&&m.toY<m.fromY)),"A distinct later trigger must happen after a real model fall.");
                Need(first.turtleRoll.sourceId!=lower.turtleRoll.sourceId&&board.Turn==1&&turn.steps.Count<512&&board.Status!="Resolution limit", "A later match may activate after falling without same-wave or self-trigger loops.");
                var state=board.Checkpoint();var restored=BoardModel.FromCheckpoint(original,state);
                Need(CampaignReplayRules.Fingerprint(board)==CampaignReplayRules.Fingerprint(restored)&&state.random==restored.Checkpoint().random,"The falling/cascade result must retain exact checkpoint/RNG.");
                finalReport.cascadeSeed=seed;finalReport.cascadeRolls=rolls.Length;finalReport.cascadeRows=rolls.Select(step=>step.turtleRoll.row).ToArray();
                File.WriteAllText(Path.Combine(Output,"FallThenMatchTurn.json"),JsonUtility.ToJson(turn,true));
                return;
            }
            throw new InvalidOperationException("No bounded real fall-then-match cascade fixture was found.");
        }
        public static void RunFinal()
        {
            contactReport=new ContactReport{status="IN_PROGRESS",reinforcedPolicyPending=false};finalReport=new FinalReport();
            components=new ComponentBundle{definitionSHA256=ProfileJson.Hash(File.ReadAllText(AuthoredFile))};int exit=1;
            Directory.CreateDirectory(Output);
            try{
                CheckLegacyEdges();
                foreach(int row in Enumerable.Range(0,9))foreach(int direction in new[]{-1,1})foreach(string trigger in new[]{"match","power","hammer"})CheckContact(row,direction,trigger);
                foreach(int row in Enumerable.Range(1,7))foreach(int direction in new[]{-1,1})CheckContact(row,direction,"match",true);
                contactReport.status="PASS_LEVEL51_TURTLE_CONTACTS";
                CheckBarrier("crate",1,false);CheckBarrier("crate",2,false);CheckBarrier("egg",1,false);
                CheckBarrier("ironseal",1,true);CheckBarrier("case",1,true);CheckBarrier("camera",4,true,true);
                CheckBarrier("cabinet",5,false,true);CheckBarrier("crate",2,false,false,true);CheckBarrier("ironseal",1,true,false,true);
                CheckTriggerDeduplication();CheckFallAndLaterMatch();
                finalReport.checks=contactReport.checks;finalReport.cases=contactReport.cases.Count;
                finalReport.legacyCheckpointPassed=true;finalReport.status="PASS_LEVEL51_TURTLE_REGRESSIONS";exit=0;
                Debug.Log(finalReport.status+" checks="+finalReport.checks+" cases="+finalReport.cases+" componentCases="+components.cases.Count+" cascadeSeed="+finalReport.cascadeSeed);
            }catch(Exception error){finalReport.status="FAIL_LEVEL51_TURTLE_REGRESSIONS";finalReport.error=error.ToString();Debug.LogException(error);}
            finally{
                finalReport.checks=contactReport.checks;finalReport.cases=contactReport.cases.Count;
                File.WriteAllText(Path.Combine(Output,"Verification.json"),JsonUtility.ToJson(finalReport,true));
                File.WriteAllText(Path.Combine(Output,"Contacts.json"),JsonUtility.ToJson(contactReport,true));
                File.WriteAllText(Path.Combine(Output,"ComponentScenarios.json"),JsonUtility.ToJson(components,true));
            }
            EditorApplication.Exit(exit);
        }
    }
}
#endif
