#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class ObstacleParity401Verification {
        [Serializable] sealed class Trial {public uint seed;public string policy,status,error;public int actions,remainingMoves,remainingGoals,maxVacancies;}
        [Serializable] sealed class CandidateTrial {public int level;public bool fallingEggs,laserPowerBarriers;public Trial trial;}
        [Serializable] sealed class Report {
            public string status="FAIL_OBSTACLE_PARITY401",error="",scope="Native Unity Editor production-model and presentation checks. Falling eggs are an inactive Level 41 candidate; current campaign definitions retain legacy rules.";
            public int checks,legacyEggMotions,candidateEggMotions,legacyFirstEggs,candidateFirstEggs,shellBindings,trialFaults;
            public int laserInterceptions,laserPlaybackChecks,legacyCampaignTrials,legacyCampaignFaults;
            public int affectedCandidateFaults;public List<CandidateTrial> affectedCandidates=new List<CandidateTrial>();
            public bool candidateStillUnswappable,checkpointStable;
            public List<Trial> legacyTrials=new List<Trial>(),candidateTrials=new List<Trial>();
        }
        static Report report;
        static void Need(bool value,string why){report.checks++;if(!value)throw new InvalidOperationException(why);}
        static bool IsShell(DrawSprite d)=>d.key!=null&&d.key.StartsWith("eggShell401_",StringComparison.Ordinal);
        static int EggMotions(TurnResult turn)=>turn.steps.Sum(s=>s.motion.Count(m=>s.before.pieces.Any(p=>p.id==m.id&&p.family=="egg")&&(m.fromX!=m.toX||m.fromY!=m.toY)));
        static void LaserChecks(){
            var level=ObstacleFixtures401.Laser();var model=new BoardModel(level);var power=model.At(1,3).Copy();var checkpoint=model.Checkpoint();
            using(var mask=new HeartOfTheRain.M47.ActiveBoardVisual281(level))Need(mask.Surface!=null&&mask.Mask!=null,"Controlled fixture uses a supported native board geometry");
            var turn=model.UseBooster(BoosterKind.Hammer,1,1,new BoosterInventory());Need(turn.accepted,"Laser fixture accepts clear below power");model.Validate();
            var hits=turn.steps.SelectMany(s=>s.laserInterceptions).ToArray();report.laserInterceptions=hits.Length;
            Need(hits.Length==1&&hits[0].powerId==power.id&&Math.Abs(hits[0].y-2.5f)<.001f,"Falling power is intercepted at the left ray");
            Need(turn.steps.All(s=>s.powerPlan==null),"Interception does not activate the removed power");
            Need(model.Pieces.Count==model.Active.Count,"Interception refills the vacated cells");
            var replay=BoardModel.FromCheckpoint(level,checkpoint);replay.UseBooster(BoosterKind.Hammer,1,1,new BoosterInventory());
            Need(CampaignReplayRules.Fingerprint(model)==CampaignReplayRules.Fingerprint(replay),"Laser checkpoint replay is deterministic");
            foreach(bool local in new[]{false,true}){
                var phases=BoardPlayback.Build(turn.steps,level,local,local);var phase=phases.Single(s=>s.laserInterceptions.Count>0);var hit=phase.laserInterceptions.Single();var motion=phase.motion.Single(m=>m.id==power.id);
                var needs=EffectResources.ForSteps(phases.SelectMany(s=>s.playbackTracks==null?new[]{s}:new[]{s}.Concat(s.playbackTracks.Select(t=>t.step))));
                Need(needs.bodies.Contains("collectionGlint"),"Compiled interception tracks carry complete snapshots and flash resource dependencies");
                Need(hit.time>0&&Math.Abs(hit.time-motion.delay-motion.seconds)<.001f&&motion.landing==0,"Interception is timed at contact without landing");
                Need(phase.removed.Count(r=>r.piece.id==power.id&&r.cause=="laser_intercept")==1,"Compiled playback retains exactly one interception removal");
                var view=new BoardPresentation{columns=6,rows=6,laserPowerBarriers=true};view.Add(phase,0);
                Need(view.Sample(phase,phase.before,hit.time-.001f,0).Any(d=>d.pieceId==power.id),"Falling power remains visible before the ray");
                Need(!view.Sample(phase,phase.before,hit.time+.04f,0).Any(d=>d.pieceId==power.id),"Falling power disappears at the ray");
                Need(view.Sample(phase,phase.before,hit.time+.04f,0).Any(d=>d.key=="collectionGlint"),"A short flash marks interception");
                report.laserPlaybackChecks+=5;
            }
            foreach(var fixture in new[]{ObstacleFixtures401.Laser(false),ObstacleFixtures401.Laser(true,5,3),ObstacleFixtures401.Laser(true,1,5),ObstacleFixtures401.Laser(true,1,3,true)}){
                var board=new BoardModel(fixture);var action=board.UseBooster(BoosterKind.Hammer,fixture.initialPowerUps.Length>0?fixture.initialPowerUps[0].x:1,1,new BoosterInventory());
                Need(action.accepted&&action.steps.All(s=>s.laserInterceptions.Count==0),"Legacy, right-of-emitter, non-crossing power and ordinary gems are not intercepted");board.Validate();
            }
            var idle=new BoardModel(level).Snapshot();var renderer=new BoardPresentation{columns=6,rows=6,laserPowerBarriers=true};
            var rays=renderer.Sample(null,idle,0,0).Where(d=>d.bank=="primitive").ToArray();
            Need(rays.Length==2&&rays.All(d=>d.masked&&Math.Abs(d.y-2.5f)<.001f),"Both beam layers are masked between occupied rows");
            renderer.laserPowerBarriers=false;Need(!renderer.Sample(null,idle,0,0).Any(d=>d.bank=="primitive"),"Legacy views do not acquire a decorative hazard");
        }
        static void Probe(LevelData level,bool falling,out BoardModel board,out TurnResult turn){
            board=new BoardModel(level);board.ValidateCampaignOpening();
            int moves=board.Moves;var before=board.Checkpoint();
            var stock=new BoosterInventory();turn=board.UseBooster(BoosterKind.Hammer,6,4,stock);
            Need(turn.accepted,"Egg contact accepted");Need(board.Moves==moves&&stock.hammer==2,"Hammer only charges isolated stock");
            board.Validate();Need(board.Pieces.Count==board.Active.Count,"Egg contact settles with filled active cells");
            Need(board.Goals["egg"]==board.Pieces.Values.Count(p=>p.family=="egg"),"Egg objective counts actual surviving pieces");
            var restored=BoardModel.FromCheckpoint(level,before);var again=restored.UseBooster(BoosterKind.Hammer,6,4,new BoosterInventory());
            Need(again.accepted&&CampaignReplayRules.Fingerprint(restored)==CampaignReplayRules.Fingerprint(board),"Egg transition checkpoint replay is identical");
            int motions=EggMotions(turn);Need(falling?motions>0:motions==0,"Opt-in only changes egg gravity");
        }
        public static void Run(){
            report=new Report();int exit=1;string output=Environment.GetEnvironmentVariable("HOTR_REVIEW401_OUTPUT")??"../Verification/Evidence/GoldenHeart/Review401";
            try{
                LaserChecks();
                var assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");
                var legacy=JsonUtility.FromJson<LevelData>(assets.levels[40].text);
                var candidateAsset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level41_FallingEgg401.json");
                var candidate=JsonUtility.FromJson<LevelData>(candidateAsset.text);
                Need(!legacy.fallingEggs&&candidate.fallingEggs,"Legacy remains fixed; candidate opts into falling eggs");
                Need(candidate.columns==legacy.columns&&candidate.rows==legacy.rows&&candidate.movesProposal==legacy.movesProposal&&candidate.obstacles.Length==legacy.obstacles.Length,"Candidate keeps board, budget and obstacle count");
                var same=JsonUtility.FromJson<LevelData>(candidateAsset.text);same.fallingEggs=false;
                Need(JsonUtility.ToJson(same)==JsonUtility.ToJson(legacy),"Falling flag is the only candidate definition change");
                Probe(legacy,false,out var oldBoard,out var oldTurn);Probe(candidate,true,out var newBoard,out var newTurn);
                foreach(var pair in new[]{Tuple.Create(legacy,oldTurn),Tuple.Create(candidate,newTurn)}){
                    var detached=HeartOfTheRain.M47.PlaybackPreparationJob79.CaptureGeometry(pair.Item1);
                    Need(detached.fallingEggs==pair.Item1.fallingEggs&&detached.anchoredCrates==pair.Item1.anchoredCrates,"Worker capture retains gravity policy");
                    Need(JsonUtility.ToJson(BoardPlayback.Build(pair.Item2.steps,pair.Item1))==JsonUtility.ToJson(BoardPlayback.Build(pair.Item2.steps,detached)),"Detached worker and direct playback compile the same egg paths");
                }
                report.legacyEggMotions=EggMotions(oldTurn);report.candidateEggMotions=EggMotions(newTurn);
                report.legacyFirstEggs=oldBoard.Goals["egg"];report.candidateFirstEggs=newBoard.Goals["egg"];report.checkpointStable=true;
                var egg=newBoard.Pieces.Values.First(p=>p.family=="egg");
                report.candidateStillUnswappable=!egg.Swappable;Need(report.candidateStillUnswappable,"Falling does not make eggs player-swappable");
                var snapshot=new BoardSnapshot{pieces=new[]{new Piece{id=1,x=4,y=6,family="egg",hp=1}},goals=new[]{new Goal{family="egg",count=1}},coveredFloorCells=Array.Empty<Cell>(),moves=18,status="Playing"};
                var step=new BoardStep{kind="match",before=snapshot,after=new BoardSnapshot{pieces=Array.Empty<Piece>(),goals=new[]{new Goal{family="egg",count=0}},coveredFloorCells=Array.Empty<Cell>(),moves=17,status="Won"},duration=.28f};
                step.damage.Add(new Damage{id=1,x=4,y=6,family="egg",beforeHP=1,afterHP=0,time=0});
                step.removed.Add(new Removed{piece=snapshot.pieces[0].Copy(),time=0,cause="obstacle"});
                var view=new BoardPresentation{columns=9,rows=9,bottom=-.5f,left=-.5f,right=8.5f};view.Add(step,0);
                var early=view.Sample(step,snapshot,.12f,0).Where(IsShell).ToArray();
                var late=view.Sample(step,snapshot,.72f,0).Where(IsShell).ToArray();
                Need(early.Length==6&&late.Length==6,"Six separate shell pieces survive the initial flash");
                Need(late.Average(p=>p.y)<early.Average(p=>p.y)-1,"Shell pieces descend over a cell before fading");
                Need(late.All(d=>d.masked&&d.alpha>0&&d.alpha<1),"Late fragments stay masked and fade");
                Need(!view.Sample(step,snapshot,.9f,0).Any(IsShell),"Shell pieces have bounded lifetime");
                Need(!view.Sample(step,snapshot,.3f,0).Any(d=>d.key=="collectionGlint"),"Stationary glint ends with the removed body");
                var chestClosed=assets.bodies.Single(b=>b.key=="ghostbox_1");var chestOpen=assets.bodies.Single(b=>b.key=="ghostbox_open");
                Need(chestClosed.resource=="HOTR_Obstacles401/SpiritChest_Closed"&&chestOpen.resource=="HOTR_Obstacles401/SpiritChest_Open","Reusable chest has distinct intact closed/open artwork");
                var resources=HeartOfTheRain.M48.EffectResources.ForSteps(new[]{step});
                using(var bank=new M46AtlasBank(assets)){
                    var common=bank.CommonResources(snapshot);var required=bank.RequiredResources(new[]{step});
                    foreach(var key in Enumerable.Range(1,6).Select(i=>"eggShell401_"+i)){
                        var binding=assets.bodies.Single(b=>b.key==key);report.shellBindings++;
                        Need(resources.bodies.Contains(key)&&common.Contains(binding.resource)&&required.Contains(binding.resource),"Shell dependency is known before first hit: "+key);
                        var sprite=bank.Get(early.Single(d=>d.key==key));Need(sprite!=null&&sprite.texture.width<=128,"Small native shell sprite loads: "+key);
                    }
                    Need(common.Contains("HOTR_Level41/Egg_Cracked"),"Cracked state is warmed before first contact");
                    var chest=bank.Get(new DrawSprite{bank="body",key="ghostbox_open"});Need(chest!=null&&chest.texture.width<=256,"Open chest imports at bounded native resolution");
                }
                var play=typeof(CampaignPlayerReview400).GetMethod("Play",BindingFlags.Static|BindingFlags.NonPublic);
                foreach(uint seed in new[]{(uint)legacy.tileSeed,(uint)(legacy.tileSeed+7919),(uint)(legacy.tileSeed+15838),(uint)(legacy.tileSeed+23757)})
                foreach(string policy in new[]{"visible","random"})foreach(bool falling in new[]{false,true}){
                    var result=play.Invoke(null,new object[]{falling?candidate:legacy,seed,policy});
                    if(falling&&seed==(uint)legacy.tileSeed&&policy=="visible")File.WriteAllText(Path.Combine(output,"FallingEggRoute401.json"),JsonUtility.ToJson(result,true));
                    var trial=JsonUtility.FromJson<Trial>(JsonUtility.ToJson(result));
                    if(falling)report.candidateTrials.Add(trial);else report.legacyTrials.Add(trial);
                    if(trial.status=="FAULT"||!string.IsNullOrEmpty(trial.error))report.trialFaults++;
                }
                Need(report.trialFaults==0,"Forward-only comparative trials have no model faults");
                foreach(var definition in assets.levels.Take(50)){
                    var level=JsonUtility.FromJson<LevelData>(definition.text);Need(!level.fallingEggs&&!level.laserPowerBarriers,"Current campaign keeps its qualified rule set: "+level.globalLevel);
                    var result=play.Invoke(null,new object[]{level,(uint)level.tileSeed,"visible"});var trial=JsonUtility.FromJson<Trial>(JsonUtility.ToJson(result));report.legacyCampaignTrials++;
                    if(trial.status=="FAULT"||!string.IsNullOrEmpty(trial.error))report.legacyCampaignFaults++;
                    if(level.obstacles.Any(o=>o.family=="egg"||o.family=="laser")){
                        var variant=JsonUtility.FromJson<LevelData>(definition.text);variant.fallingEggs=variant.obstacles.Any(o=>o.family=="egg");variant.laserPowerBarriers=variant.obstacles.Any(o=>o.family=="laser");
                        foreach(int offset in new[]{0,7919,15838}){
                            var variantResult=play.Invoke(null,new object[]{variant,(uint)(variant.tileSeed+offset),"visible"});var checkedTrial=JsonUtility.FromJson<Trial>(JsonUtility.ToJson(variantResult));
                            report.affectedCandidates.Add(new CandidateTrial{level=variant.globalLevel,fallingEggs=variant.fallingEggs,laserPowerBarriers=variant.laserPowerBarriers,trial=checkedTrial});
                            if(checkedTrial.status=="FAULT"||!string.IsNullOrEmpty(checkedTrial.error))report.affectedCandidateFaults++;
                        }
                    }
                }
                Need(report.legacyCampaignTrials==50&&report.legacyCampaignFaults==0,"All fifty current levels retain model invariants");
                Need(report.affectedCandidates.Count==30&&report.affectedCandidateFaults==0,"All ten distinct egg/laser candidate boards retain model invariants, including the combined board");
                report.status="PASS_OBSTACLE_PARITY401_CANDIDATE";exit=0;
            }catch(Exception e){report.error=e.ToString();}
            Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"EggCandidateChecks.json"),JsonUtility.ToJson(report,true));
            Debug.Log(report.status+" checks="+report.checks+" "+report.error);EditorApplication.Exit(exit);
        }
    }
}
#endif
