#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string GoldenCaptureKey = "HOTR.DoubleGoldenCapture";

        [InitializeOnLoadMethod]
        static void ResumeDoubleGoldenCapture()
        {
            if (SessionState.GetBool(CaptureKey, false) && SessionState.GetBool(GoldenCaptureKey, false))
                capture = CaptureDoubleGolden();
        }

        public static void CheckDoubleGoldenGameplay()
        {
            SessionState.SetBool(GoldenCaptureKey, true);
            capture = CaptureDoubleGolden();
            CaptureOpenings();
        }

        [Serializable] sealed class DoubleGoldenScreenEvidence
        {
            public bool reducedMotion;
            public string fingerprint;
            public int level, fromX, fromY, toX, toY, accepted, settled, beforeMoves, afterMoves, impactCells;
            public List<string> stages = new List<string>();
        }

        static IEnumerator CaptureDoubleGolden()
        {
            Application.runInBackground = true;
            Time.captureDeltaTime = 1f/60f;
            while (Screen.width != CaptureWidth || Screen.height != CaptureHeight) yield return null;
            var game = new GameObject("Golden Seeker pair graphics").AddComponent<GameplayScreen>();
            game.uiAssets = ChapterThreeAssets().gameplay;
            game.initialLevel = 18;
            game.showLevelIntro = false;
            game.HintsEnabled = false;
            game.ReviewInputBlocked = true;
            game.DeferTerminalPresentation = true;
            while (!game.InitializationComplete || game.Busy) yield return null;
            var model = game.Model;
            var pair = model.Pieces.Values.Where(p => p.family == "gem" && model.At(p.x+1,p.y)?.family == "gem")
                .OrderBy(p => Mathf.Abs(p.x - model.Level.columns/2) + Mathf.Abs(p.y - model.Level.rows/2)).First();
            int x = pair.x, y = pair.y;
            Require(model.InjectReviewPower(x,y,16) && model.InjectReviewPower(x+1,y,16),"Prepare two adjacent Golden Seekers.");
            string staged = JsonUtility.ToJson(model.Checkpoint());
            uint seed = game.CurrentSeed;
            var results = new List<DoubleGoldenScreenEvidence>();
            foreach (bool reduced in new[]{ false, true })
            {
                captureDeadline = EditorApplication.timeSinceStartup + 180;
                var row = new DoubleGoldenScreenEvidence {level=18, fromX=x,fromY=y,toX=x+1,toY=y,reducedMotion=reduced};
                game.OpeningRamReducedMotion425 = () => reduced;
                game.pendingCheckpoint = JsonUtility.FromJson<BoardCheckpoint>(staged);
                game.Load(17,seed);
                do { yield return null; } while (!game.InitializationComplete || game.Busy);
                var board=game.Model;
                var root=ArtField<Transform>(game,"root");
                var cam=ArtField<Camera>(game,"view");
                var presentation=ArtField<BoardPresentation>(game,"presentation");
                var bank=ArtField<M46AtlasBank>(game,"bank");
                var hud=game.GetComponent<GameplayHUD>();
                Vector2 Point(int cx,int cy) => cam.WorldToScreenPoint(root.TransformPoint(
                    new Vector3(cx-(board.Level.columns-1)*.5f,cy-(board.Level.rows-1)*.5f)));
                row.beforeMoves=board.Moves;
                Require(board.At(x,y).power==16 && board.At(x+1,y).power==16,"Restore the staged Golden pair.");
                var impactCells=new HashSet<Vector2Int>();
                BoardStep source=null;
                void OnAccepted(TurnResult turn) { row.accepted++;source=turn.steps.Single(s=>s.powerPlan?.kind==BoardModel.DoubleGoldenSeekerCombo); }
                void OnSettled(string status) { row.settled++; }
                game.ModelTurnAccepted+=OnAccepted;game.TurnSettled+=OnSettled;
                var first = CapturePlate(reduced?"ReducedOpening.png":"Opening.png");
                while(first.MoveNext()) yield return first.Current;
                ResumeEditorPause(game,hud);
                game.ReviewInputBlocked=false;
                Require(game.VerificationPlayerGesture(Point(x,y),Point(x+1,y)), "A normal board drag must accept the pair.");
                game.ReviewInputBlocked=true;
                do
                {
                    yield return null;
                    ResumeEditorPause(game,hud);
                    var step=ArtField<BoardStep>(game,"current");
                    float clock=game.VerificationPlaybackClock;
                    var draws=presentation.Sample(step,ArtField<BoardSnapshot>(game,"idle"),clock,ArtField<float>(game,"started"));
                    var golden=draws.Where(d=>d.bank=="originalPower"&&d.atlas==40&&d.alpha>.1f&&bank.Get(d)).ToArray();
                    var impacts=draws.Where(d=>d.bank=="originalPower"&&d.key=="RS_Impact"&&d.alpha>.1f&&bank.Get(d)).ToArray();
                    foreach(var d in impacts) impactCells.Add(new Vector2Int(Mathf.RoundToInt(d.x),Mathf.RoundToInt(d.y)));
                    var history=presentation.history.LastOrDefault(t=>t.step.powerPlan?.kind==BoardModel.DoubleGoldenSeekerCombo);
                    var plan=history?.step.powerPlan;
                    float age=history?.LocalAge(clock)??-1f;
                    string image=null;
                    if(step?.kind=="swap" && step.motion.Count==2 && game.VerificationPlaybackAge>.035f &&
                        golden.Count(d=>d.key=="GS_Idle")==2)
                        image="Swap";
                    else if(plan!=null)
                    {
                        var departing=golden.Where(d=>d.key=="GS_Flight"||d.key=="GS_Dive").ToArray();
                        if(golden.Any(d=>d.key=="GS_Idle" && d.order==23 && d.sx<1.18f && d.sx>.42f)) image="Merge";
                        else if(departing.Length==5 && departing.All(d=>!d.masked) &&
                            departing.Select(d=>new Vector2Int(Mathf.RoundToInt(d.x*100),Mathf.RoundToInt(d.y*100))).Distinct().Count()==5)
                        {
                            if(age<plan.activation && plan.activation-age<.09f) image="FiveFormed";
                            if(age>plan.activation+.62f && age<plan.activation+.77f) image="FiveInFlight";
                        }
                        if(impacts.Length>0) image="Impact";
                    }
                    if(image!=null && !row.stages.Contains(image))
                    {
                        row.stages.Add(image);
                        if(!reduced)
                        {
                            game.playbackSpeed=0;
                            var plate=CapturePlate(image+".png");
                            while(plate.MoveNext()) yield return plate.Current;
                            game.playbackSpeed=1;
                        }
                    }
                } while(game.Busy);
                game.ModelTurnAccepted-=OnAccepted;game.TurnSettled-=OnSettled;
                row.impactCells=impactCells.Count;row.afterMoves=board.Moves;
                row.fingerprint=HeartOfTheRain.M48.CampaignReplayRules.Fingerprint(board);
                string path=Path.Combine(ScreenshotFolder,reduced?"Reduced.json":"Standard.json");
                File.WriteAllText(path,JsonUtility.ToJson(row,true));
                Require(row.accepted==1 && row.settled==1 && row.beforeMoves-row.afterMoves==1,"Exactly one move and settlement.");
                Require(source!=null && source.removed.Count(r=>r.cause=="source" && r.piece.power==16)==2,"Both source powers consumed.");
                Require(source.powerPlan.flights.All(f=>impactCells.Contains(new Vector2Int(f.targetX,f.targetY))) &&
                    row.impactCells==5,"Every reserved target must render its impact.");
                Require(row.stages.Count==5,"Render swap, merge, five formed, five in flight and impact: "+string.Join(", ",row.stages));
                results.Add(row);
            }
            Require(results[0].fingerprint==results[1].fingerprint,"Both motion settings must settle on the same board.");
            Time.captureDeltaTime=0;
            SessionState.EraseBool(GoldenCaptureKey);
            Debug.Log("DOUBLE_GOLDEN_GAMEPLAY_OK 2 pointer drags, five visible Golden flights and five rendered hits on both motion settings.");
        }
    }
}
#endif
