#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoTurtle53Verification
    {
        static LevelData Controlled(LevelData source,string name,List<ObstacleCell> obstacles,OpeningPowerCell[] powers)
        {
            var level=JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(source));level.name="Level53 controlled "+name;level.millCartOpeningSwap=Array.Empty<Cell>();level.obstacles=obstacles.ToArray();level.initialPowerUps=powers;
            level.goals=obstacles.GroupBy(o=>o.family).Select(g=>new Goal{family=g.Key,count=g.Count()}).ToArray();
            level.initialTiles=level.activeCells.Where(c=>!obstacles.Any(o=>o.x==c.x&&o.y==c.y)&&!powers.Any(p=>p.x==c.x&&p.y==c.y)).Select(c=>new GemCell{x=c.x,y=c.y,color=new[]{1,2,4,5}[(c.x+2*c.y)%4]}).ToArray();return level;
        }
        static Case ControlledCommand(LevelData definition,string name,int x,int y,out BoardModel board,out TurnResult turn,out List<BoardStep> queue)
        {
            board=new BoardModel(definition);board.ValidateCampaignOpening();var checkpoint=JsonUtility.ToJson(board.Checkpoint());string before=CampaignReplayRules.Fingerprint(board);
            turn=board.Tap(x,y);Check(turn.accepted&&board.Moves==17&&turn.steps.Count<512,"Controlled53 command must be a finite normal power tap.");queue=BoardPlayback.Build(turn.steps,definition);
            var text=JsonUtility.ToJson(definition);var result=new Case{name=name,caseType="multi_turtle",component=true,recordVideo=true,videoRole="actor_collision",seed=definition.tileSeed,definitionJson=text,definitionSHA256=TextHash(text),initialCheckpointJson=checkpoint,initialCheckpointSHA256=TextHash(checkpoint),route=new CampaignReplay{level=53,seed=definition.tileSeed,budget=18,expectedStatus=board.Status,actions=new[]{new ReplayMove{kind="tap",ax=x,ay=y,before=before,after=CampaignReplayRules.Fingerprint(board)}}},expectations=Observe(turn,queue,0)};
            string settled=JsonUtility.ToJson(board.Checkpoint());var geometry=PlaybackPreparationJob79.CaptureGeometry(definition);Check(geometry.globalLevel==53&&geometry.turtleRollVersion==1&&QueueSignature(queue)==QueueSignature(BoardPlayback.BuildDetached(turn.steps,geometry,false)),"Controlled53 live/detached source clocks differ.");Check(JsonUtility.ToJson(board.Checkpoint())==settled,"Compilation changed controlled model/RNG.");Conservation(board);Restore(definition,board);
            string directory=Path.Combine(NativeOutput,"ComponentTurns");Directory.CreateDirectory(directory);File.WriteAllText(Path.Combine(directory,name+".json"),JsonUtility.ToJson(turn,true));return result;
        }
        static void AnnotateActorBlock(Case data,BoardStep step)
        {
            var r=step.turtleRoll;var blocker=step.before.pieces.SingleOrDefault(p=>p.family=="millcart"&&p.id!=r.actorId&&p.y==r.row&&p.x==r.toX+r.direction);if(blocker==null)return;
            Check(step.after.pieces.Any(p=>p.id==blocker.id&&p.hp==blocker.hp)&&!step.damage.Any(d=>d.id==blocker.id)&&!step.removed.Any(p=>p.piece.id==blocker.id),"A sibling Turtle must block without a strike, movement or collection.");
            var e=data.expectations.Single(v=>v.actorId==r.actorId&&v.sourceId==r.sourceId);e.barrierFamily="millcart";e.barrierX=blocker.x;e.barrierY=blocker.y;e.barrierHpBefore=blocker.hp;e.barrierHpAfter=blocker.hp;e.barrierContact=false;e.blockerActorId=blocker.id;modelReport.sharedRowBlockers++;
        }
        static void SharedRowComponent(LevelData source,bool roof)
        {
            string name=roof?"SharedRowBlockedAndFall":"SharedRowFollowers";var obstacles=new List<ObstacleCell>();int row=roof?10:6;
            foreach(int x in roof?new[]{6,7,8}:new[]{3,4,5}){obstacles.Add(new ObstacleCell{x=x,y=row,family="millcart",hp=1});if(!roof)obstacles.Add(new ObstacleCell{x=x,y=row-1,family="crate",hp=2});}
            int px=roof?7:0,py=roof?8:6;var level=Controlled(source,name,obstacles,new[]{new OpeningPowerCell{x=px,y=py,kind=roof?21:4}});
            var data=ControlledCommand(level,name,px,py,out var board,out var turn,out var queue);var power=turn.steps.First(s=>s.kind=="power");var first=turn.steps.Where(s=>s.turtleRoll!=null&&s.turtleRoll.sourceId==power.powerActivationId).ToArray();Check(first.Length==3&&first.Select(s=>s.turtleRoll.actorId).Distinct().Count()==3,"One shared-row source must activate exactly its own three actors.");
            foreach(var step in first){var r=step.turtleRoll;Check(r.row==row&&step.before.pieces.Any(p=>p.id==r.actorId&&p.x==r.fromX&&p.y==r.row),"Shared-row activation changed actor/source position.");AnnotateActorBlock(data,step);
                Check(!step.damage.Any(d=>d.family=="millcart")&&step.after.goals.Single(g=>g.family=="millcart").count==3,"Shells cannot damage or collect sibling actors.");
                if(roof)Check(r.fromX==r.toX&&step.damage.Count==0,"All three original roof cells are boxed by another actor or the inactive mask; do not invent a push.");
                else Check(r.direction==-1&&r.toX==r.fromX-3,"Shared-row followers must stop before the earlier actor's owned cell.");
                var fact=data.expectations.Single(e=>e.actorId==r.actorId&&e.sourceId==r.sourceId);Check(fact.rollTrackStart+.0002f>=fact.sourceContactGlobal,"Shared-row actor starts before its own source contact.");modelReport.actorSourceChecks++;
            }
            if(roof){var ids=first.Select(s=>s.turtleRoll.actorId).ToArray();var falls=turn.steps.Where(s=>s.kind=="gravity").SelectMany(s=>s.motion).Where(m=>ids.Contains(m.id)&&!m.spawned&&m.fromY>m.toY).ToArray();Check(falls.Length>=3&&falls.Select(m=>m.id).Distinct().Count()==3,"All three unsupported original roof actors must have genuine owned fall motions.");modelReport.turtleFallWitnesses+=falls.Length;}
            components.cases.Add(data);modelReport.components++;
        }
        static void HP3ItemStages(LevelData source)
        {
            const string name="ThreeItemsHP3Stages";var obstacles=new List<ObstacleCell>();foreach(int y in new[]{2,4,6}){obstacles.Add(new ObstacleCell{x=4,y=y,family="millcart",hp=1});obstacles.Add(new ObstacleCell{x=4,y=y-1,family="crate",hp=2});obstacles.Add(new ObstacleCell{x=1,y=y,family="crate",hp=3});obstacles.Add(new ObstacleCell{x=5,y=y,family="case",hp=1});}
            var level=Controlled(source,name,obstacles,new[]{new OpeningPowerCell{x=4,y=8,kind=5}}.Concat(new[]{2,4,6}.Select(y=>new OpeningPowerCell{x=2,y=y,kind=4})).ToArray());var data=ControlledCommand(level,name,4,8,out var board,out var turn,out var queue);data.videoRole="power_item_and_hp3";
            var sourceStep=turn.steps.First(s=>s.kind=="power");var first=turn.steps.Where(s=>s.turtleRoll!=null&&s.turtleRoll.sourceId==sourceStep.powerActivationId).ToArray();Check(first.Length==3,"HP3/item stage scene must retain its three distinct first actor passes.");
            foreach(var step in first){var r=step.turtleRoll;var crate=step.before.pieces.Single(p=>p.family=="crate"&&p.x==1&&p.y==r.row);Check(r.fromX==4&&r.toX==2&&step.turtlePowerContacts.Count==1&&step.damage.Count(d=>d.id==crate.id&&d.beforeHP==3&&d.afterHP==2)==1,"First pass must consume its item, strike HP3 once and stop at the survivor.");
                var stages=turn.steps.SelectMany(s=>s.damage).Where(d=>d.id==crate.id).ToArray();Check(stages.Length>=2&&stages[0].beforeHP==3&&stages[0].afterHP==2&&stages[1].beforeHP==2&&stages[1].afterHP==1,"Original HP3 crate must keep its two successive surviving stages before any later retirement.");modelReport.hp3StageChecks++;
                var e=data.expectations.Single(e=>e.actorId==r.actorId&&e.sourceId==r.sourceId);e.barrierFamily="crate";e.barrierX=1;e.barrierY=r.row;e.barrierHpBefore=3;e.barrierHpAfter=2;e.barrierContact=true;
                var item=step.turtlePowerContacts.Single();Check(turn.steps.Count(s=>s.powerSourceSnapshot?.id==item.itemId&&s.powerActivationId==item.powerActivationId)==1&&turn.steps.SelectMany(s=>s.removed).Count(p=>p.piece.id==item.itemId&&p.cause=="turtle_power")==1,"HP3 scene item must retire/fire once at its original cell.");
                float prefix=0;int owners=0;foreach(var phase in queue){var tracks=Flatten(phase).ToArray();var roll=tracks.SingleOrDefault(t=>ReferenceEquals(t.step,step));if(roll!=null){var power=tracks.Single(t=>t.step.powerActivationId==item.powerActivationId&&t.step.powerSourceSnapshot?.id==item.itemId);data.itemExpectations.Add(new ChapterTwoTurtlePowerItems51Verification.Expectation{actionIndex=0,actorId=item.actorId,row=item.y,direction=r.direction,fromX=r.fromX,toX=r.toX,itemId=item.itemId,itemKind=item.power,itemX=item.x,itemY=item.y,rollSourceId=item.rollSourceId,triggerSourceId=item.powerActivationId,alreadyQueued=item.alreadyQueued,contactLocalTime=item.time,rollTrackStart=prefix+roll.start,powerTrackStart=prefix+power.start,sourceLeadIn=power.lead,sourceHoldAt=power.holdAt,sourceHoldFor=power.holdFor,downstreamTargetId=crate.id,downstreamHitLocalTime=step.damage.Single(d=>d.id==crate.id).time,clockConvention="whole_turn"});Check(power.lead>0&&Math.Abs(power.start-roll.start-item.time)<.0002f,"HP3 item's source must enter its launch sequence at its own Turtle crossing.");owners++;}prefix+=phase.duration;}Check(owners==1,"HP3 consumed item lost its unique compiled owner.");
            }
            components.cases.Add(data);modelReport.components++;
        }
        static float ProductionRemovalHold(Removed r)=>(float)typeof(BoardPlayback).GetMethod("RemovalBodyHold",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,new object[]{r});
        static void ValidateCompiledDeliveries(TurnResult turn,List<BoardStep> queue)
        {
            var raw=turn.steps.Where(s=>s.kind=="cartExit").SelectMany(s=>s.removed).Where(r=>r.piece.family=="millcart").ToArray();
            var compiled=queue.SelectMany(s=>s.removed).Where(r=>r.piece.family=="millcart").ToArray();Check(raw.Select(r=>r.piece.id).OrderBy(x=>x).SequenceEqual(compiled.Select(r=>r.piece.id).OrderBy(x=>x)),"Compilation must retain each raw actor exit/removal exactly once.");
            Check(queue.SelectMany(s=>s.collections).Count(c=>c.family=="millcart")==turn.steps.SelectMany(s=>s.collections).Count(c=>c.family=="millcart"),"Compilation cannot duplicate or invent actor collection events.");
            foreach(var phase in queue)foreach(var track in Flatten(phase).Where(t=>t.step.kind=="cartExit"))foreach(var r in track.step.removed.Where(r=>r.piece.family=="millcart")){
                var owned=phase.removed.Single(v=>v.piece.id==r.piece.id);float retired=owned.time+ProductionRemovalHold(owned);Check(phase.duration+.0002f>=retired,"Parent phase ends before an actor-specific retirement.");
                var ends=Flatten(phase).Where(t=>t.step.kind=="gravity").SelectMany(t=>t.step.motion.Where(m=>m.id==r.piece.id&&m.toX==r.piece.x&&m.toY==r.piece.y).Select(m=>t.start+BoardPlayback.ClockTime(m.delay+m.seconds,t.lead,t.holdAt,t.holdFor))).ToArray();
                if(ends.Length>0)Check(track.start+.0002f>=ends.Max(),"Actor retirement starts before its final owned fall arrives.");modelReport.compiledActorExits++;
                foreach(var born in phase.motion.Where(m=>m.spawned)){
                    var death=phase.removed.FirstOrDefault(v=>v.piece.id==born.id);bool clear=true;float badTime=0;
                    for(float age=track.start;age<retired;age+=.005f){if(age<born.delay||death!=null&&age>=death.time+ProductionRemovalHold(death))continue;TileFall.Position(born,age,out float x,out float y);modelReport.deliveryClearanceSamples++;if(Math.Abs(x-r.piece.x)<.60f&&Math.Abs(y-r.piece.y)<.60f){clear=false;badTime=age;break;}}
                    Check(clear,"Top birth entered a held actor cell: actor"+r.piece.id+" tile"+born.id+" age"+badTime);
                }
            }
        }
    }
}
#endif
