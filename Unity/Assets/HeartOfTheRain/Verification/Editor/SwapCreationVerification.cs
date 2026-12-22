#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
namespace HeartOfTheRain.Verification
{
    public static class SwapCreationVerification
    {
        [Serializable] class Report {public string status,utc,scope="Native Unity model and sampled presentation checks; device input/rendering is separate.";public int checks;public List<string> failures=new List<string>();}
        public static void Run(){
            var r=new Report{utc=DateTime.UtcNow.ToString("o")};void Check(bool ok,string n){r.checks++;if(!ok)r.failures.Add(n);}
            try{
                foreach(bool vertical in new[]{false,true})foreach(bool reverse in new[]{false,true})foreach(bool otherEndpoint in new[]{false,true}){
                    var board=new BoardModel(SwapCreationFixtures.Rocket(vertical,reverse));var from=SwapCreationFixtures.From(vertical,reverse);var to=SwapCreationFixtures.To();var source=board.At(from.x,from.y).Copy();int moves=board.Moves;
                    var turn=otherEndpoint?board.Swap(to.x,to.y,from.x,from.y):board.Swap(from.x,from.y,to.x,to.y);string label=vertical+"/"+reverse+"/"+otherEndpoint;
                    Check(turn.accepted,"Accepted fixture "+label);var match=turn.steps.First(s=>s.kind=="match");var made=match.created.Single();
                    Check(made.id==source.id&&made.x==to.x&&made.y==to.y,"Creation anchors to matching swap endpoint "+label);
                    Check(made.power==(vertical?5:4),"Rocket follows gesture axis "+label);
                    Check(board.Moves==moves-1&&board.Turn==1,"Exactly one move/turn "+label);board.Validate();
                    var swap=BoardPlayback.Build(turn.steps,board.Level).First();var view=new BoardPresentation();
                    foreach(float u in new[]{0f,.25f,.5f,.75f,1f}){
                        var pose=view.Sample(swap,swap.before,u*swap.duration,0).Single(d=>d.pieceId==source.id);
                        Check(Math.Abs(pose.x-(from.x+(to.x-from.x)*(u*u*(3-2*u))))<.001f&&Math.Abs(pose.y-(from.y+(to.y-from.y)*(u*u*(3-2*u))))<.001f,"Accepted swap interpolates "+label+"/"+u);
                    }
                    foreach(float jitter in new[]{.067f,.075f,.09f,.10f})
                        Check(BoardPlayback.VisibleAdvance(swap,jitter,0)==jitter,"Moderate jitter preserves elapsed swap time "+label+"/"+jitter);
                    float first=BoardPlayback.VisibleAdvance(swap,.075f,0);
                    float second=BoardPlayback.VisibleAdvance(swap,.075f,first);
                    Check(Math.Abs(first+second-swap.duration-.03f)<.0001f,"A jittered swap leaves the remaining frame time to the next phase "+label);
                    float protectedAge=BoardPlayback.VisibleAdvance(swap,.50f,0);
                    var moving=view.Sample(swap,swap.before,protectedAge,0).Single(d=>d.pieceId==source.id);
                    float travel=Math.Abs(moving.x-from.x)+Math.Abs(moving.y-from.y);
                    Check(protectedAge>0&&protectedAge<swap.duration&&travel>0&&travel<1,"A late first frame still draws a visibly moving swap "+label);
                    Check(BoardPlayback.VisibleAdvance(swap,.50f,protectedAge)==.50f,"An already visible swap consumes the next large frame without an extra hold "+label);
                    var created=view.Sample(match,match.before,.08f,0).Single(d=>d.pieceId==made.id);Check(created.atlas==(vertical?10:9)&&created.x==4&&created.y==4,"Created body uses correct atlas and cell "+label);
                    foreach(var step in new[]{swap,match}){
                        float elapsed=0;int samples=0;
                        while(elapsed<step.duration-.0001f){elapsed+=BoardPlayback.VisibleAdvance(step,.5f,elapsed);if(elapsed<step.duration-.0001f)samples++;}
                        Check(samples>=(step.kind=="swap"?1:2),"Long frame retains intermediate "+step.kind+" poses "+label);
                        Check(BoardPlayback.VisibleAdvance(step,.01f)==.01f,"Normal frame keeps original speed "+step.kind);
                    }
                    Check(BoardPlayback.VisibleAdvance(new BoardStep{kind="gravity",duration=.1f},.5f)==.5f,"Fall clock retains existing catch-up");
                }
                foreach(bool vertical in new[]{false,true}){
                    var board=new BoardModel(SwapCreationFixtures.Rocket(vertical,false,5));var from=SwapCreationFixtures.From(vertical,false);var turn=board.Swap(from.x,from.y,4,4);
                    Check(turn.steps.First(s=>s.kind=="match").created.Single().power==7,"Five-line Orb has priority over gesture Rocket");
                }
                VerifyPendingSwapCue(Check);
                VerifyPlannerWarmup(Check);
            }catch(Exception e){r.failures.Add(e.ToString());}
            r.status=r.failures.Count==0?"PASS_NATIVE_SWAP_CREATION":"FAIL_NATIVE_SWAP_CREATION";string folder=Path.GetFullPath("../Verification/Evidence/SwapCreation");Directory.CreateDirectory(folder);File.WriteAllText(Path.Combine(folder,"Native_Checks.json"),JsonUtility.ToJson(r,true));EditorApplication.Exit(r.failures.Count==0?0:1);
        }

        static void VerifyPlannerWarmup(Action<bool,string> check){
            var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
            if(!ui||!ui.boards)throw new InvalidOperationException("Live M48 asset is missing from planner warmup verification.");
            var method=typeof(PlaybackPreparationJob79).GetMethod("WarmPlanner",BindingFlags.Static|BindingFlags.NonPublic);
            if(method==null)throw new MissingMethodException(typeof(PlaybackPreparationJob79).FullName,"WarmPlanner");
            var warm=(Func<CommandResourcePreparation,Func<bool>,int>)Delegate.CreateDelegate(typeof(Func<CommandResourcePreparation,Func<bool>,int>),method);
            var context=new CommandResourcePreparation(ui.boards);
            var detached=context.Detach();
            var board=new BoardModel(SwapCreationFixtures.Rocket());
            var from=SwapCreationFixtures.From(false,false);
            var to=SwapCreationFixtures.To();
            var turn=board.Swap(from.x,from.y,to.x,to.y);
            var queue=BoardPlayback.Build(turn.steps,board.Level);
            var reference=context.Build(queue);
            string checkpoint=JsonUtility.ToJson(board.Checkpoint());
            string expected=JsonUtility.ToJson(turn);
            var worker=Task.Run(()=>{
                int first=warm(detached,()=>false);
                int preCancelled=warm(detached,()=>true);
                int cancellationChecks=0;
                bool interrupted=false;
                try{warm(detached,()=>++cancellationChecks>=4);}
                catch(OperationCanceledException){interrupted=true;}
                int repeated=warm(detached,()=>false);
                return (first,preCancelled,interrupted,cancellationChecks,repeated);
            });
            if(!worker.Wait(TimeSpan.FromSeconds(10)))throw new TimeoutException("The detached warmup verification did not finish.");
            var result=worker.Result;
            check(result.first==2,"Detached warmup completes both ordinary and Rocket + Bomb samples");
            check(result.preCancelled==0,"A cancelled warmup starts no sample");
            check(result.interrupted&&result.cancellationChecks>=4,"Cancellation interrupts the detached compiler after work begins");
            check(result.repeated==2,"The warmup repeats successfully after cancellation");
            var after=context.Build(queue);
            check(reference.Matches(queue)&&after.Matches(queue)&&reference.All.SetEquals(after.All)&&
                Enumerable.Range(0,reference.Count).All(i=>reference.Phase(i).SetEquals(after.Phase(i))),"Private warmup leaves an accepted turn's resource plan intact");
            check(checkpoint==JsonUtility.ToJson(board.Checkpoint())&&expected==JsonUtility.ToJson(turn),"Private warmup leaves the accepted turn and checkpoint intact");
        }

        static DrawSprite[] PendingCuePoses(BoardPresentation view,BoardSnapshot snapshot,float cueAge){
            // The live draw buffer and its sprites are reused by the next sample.
            return view.SampleLive(null,snapshot,1,0,cueAge).Select(pose=>pose.Copy()).ToArray();
        }

        static bool SameGeometry(DrawSprite a,DrawSprite b){
            return a.x==b.x&&a.y==b.y&&a.sx==b.sx&&a.sy==b.sy&&a.angle==b.angle;
        }

        static bool SameDrawIdentities(DrawSprite[] first,DrawSprite[] second){
            var firstIds=first.Where(p=>p.pieceId!=0).Select(p=>p.pieceId).ToArray();
            var secondIds=second.Where(p=>p.pieceId!=0).Select(p=>p.pieceId).ToArray();
            return first.Length==second.Length&&firstIds.Distinct().Count()==firstIds.Length&&
                secondIds.Distinct().Count()==secondIds.Length&&new HashSet<int>(firstIds).SetEquals(secondIds);
        }

        static void VerifyPendingSwapCue(Action<bool,string> check){
            var from=SwapCreationFixtures.From(false,false);
            var to=SwapCreationFixtures.To();
            var reducedMotion=typeof(BoardPresentation).GetField("ChapterFourReducedMotion",BindingFlags.Instance|BindingFlags.NonPublic);
            if(reducedMotion==null)throw new MissingFieldException(typeof(BoardPresentation).FullName,"ChapterFourReducedMotion");
            foreach(int length in new[]{3,4}){
                var board=new BoardModel(SwapCreationFixtures.Rocket(length:length));
                var turn=board.Swap(from.x,from.y,to.x,to.y);
                var swap=turn.steps.First(s=>s.kind=="swap");
                var match=turn.steps.First(s=>s.kind=="match");
                var touched=new HashSet<int>(match.removed.Where(r=>r.cause=="match"&&r.piece.family=="gem").Select(r=>r.piece.id));
                touched.UnionWith(match.created.Where(p=>p.family=="power").Select(p=>p.id));
                check(turn.accepted&&touched.Count==length&&match.created.Count==length-3,"Pending match fixture has the expected removals and anchor "+length);
                string original=JsonUtility.ToJson(turn);
                var view=new BoardPresentation();
                var baseline=PendingCuePoses(view,swap.after,-1);
                view.SetPendingSwapCue(match);
                check(!PendingCuePoses(view,swap.after,-.04f).Any(p=>p.glow>0),"The cue does not begin early in the swap "+length);
                var lit=PendingCuePoses(view,swap.after,.105f);
                check(touched.SetEquals(lit.Where(p=>p.glow>0).Select(p=>p.pieceId)),"Only matching removals and the matched creation anchor light up "+length);
                check(SameDrawIdentities(baseline,lit),"The match cue reuses the visible sprites "+length);
                reducedMotion.SetValue(view,true);
                var reduced=PendingCuePoses(view,swap.after,.105f);
                check(touched.SetEquals(reduced.Where(p=>p.glow>0).Select(p=>p.pieceId))&&
                    baseline.Where(p=>p.pieceId!=0).All(p=>SameGeometry(p,reduced.Single(d=>d.pieceId==p.pieceId))),"Reduced motion keeps match geometry and its glow "+length);
                view.SetPendingSwapCue(null);
                check(!PendingCuePoses(view,swap.after,.105f).Any(p=>p.glow>0),"Clearing the match cue removes every highlight "+length);
                check(original==JsonUtility.ToJson(turn),"The match cue leaves the accepted turn data intact "+length);
            }

            var comboBoard=new BoardModel(SwapCreationFixtures.Rocket());
            check(comboBoard.InjectReviewPower(from.x,from.y,4)&&comboBoard.InjectReviewPower(to.x,to.y,21),"Rocket and Bomb are available in the cue fixture");
            var comboTurn=comboBoard.Swap(from.x,from.y,to.x,to.y);
            var comboSwap=comboTurn.steps.First(s=>s.kind=="swap");
            var combo=comboTurn.steps.First(s=>s.kind=="power");
            var sources=new HashSet<int>(combo.removed.Where(r=>r.cause=="source"&&r.piece.family=="power").Select(r=>r.piece.id));
            check(comboTurn.accepted&&combo.powerPlan.kind==2&&sources.Count==2,"Pending power fixture accepted a Rocket and Bomb pair");
            var comboView=new BoardPresentation();
            var resting=PendingCuePoses(comboView,comboSwap.after,-1);
            comboView.SetPendingSwapCue(combo);
            var raised=PendingCuePoses(comboView,comboSwap.after,.105f);
            var lowered=PendingCuePoses(comboView,comboSwap.after,.315f);
            check(SameDrawIdentities(resting,raised)&&SameDrawIdentities(resting,lowered),"The power-pair cue does not draw duplicate pieces");
            foreach(var body in resting.Where(p=>p.pieceId!=0)){
                var begin=raised.Single(p=>p.pieceId==body.pieceId);
                var follow=lowered.Single(p=>p.pieceId==body.pieceId);
                if(sources.Contains(body.pieceId))
                    check(begin.y>body.y&&follow.y>body.y&&begin.y!=follow.y&&begin.angle!=follow.angle&&
                        begin.key==body.key&&follow.key==body.key,"The pending power body moves above its cell using its idle atlas "+body.pieceId);
                else check(SameGeometry(body,begin)&&SameGeometry(body,follow),"The pending pair leaves its neighboring pieces still "+body.pieceId);
            }
            reducedMotion.SetValue(comboView,true);
            var still=PendingCuePoses(comboView,comboSwap.after,.105f);
            check(resting.Where(p=>sources.Contains(p.pieceId)).All(p=>SameGeometry(p,still.Single(d=>d.pieceId==p.pieceId))),"Reduced motion keeps both power bodies seated");
            reducedMotion.SetValue(comboView,false);
            comboView.SetPendingSwapCue(null);
            var cleared=PendingCuePoses(comboView,comboSwap.after,.105f);
            check(resting.Where(p=>sources.Contains(p.pieceId)).All(p=>SameGeometry(p,cleared.Single(d=>d.pieceId==p.pieceId))),"Clearing the pair cue restores both ordinary power poses");
        }
    }
}
#endif
