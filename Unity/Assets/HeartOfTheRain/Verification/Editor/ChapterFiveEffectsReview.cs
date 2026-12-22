#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string GardenCaptureFlag = "HOTR_CHAPTER5_EFFECTS";

        [InitializeOnLoadMethod]
        static void ResumeGardenReview()
        {
            if (SessionState.GetBool(CaptureKey,false) && Environment.GetEnvironmentVariable(GardenCaptureFlag)=="1")
                capture = GardenEffectScreens();
        }

        public static void CaptureChapterFiveEffects()
        {
            Require(Environment.GetEnvironmentVariable(GardenCaptureFlag)=="1","Set the Chapter 5 effects capture flag.");
            capture = GardenEffectScreens();
            CaptureOpenings();
        }

        static IEnumerator GardenEffectScreens()
        {
            Require(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null,"Chapter 5 effects require a graphics device.");
            GameLocale.Select(0);
            Application.runInBackground=true;
            var game = new GameObject("Garden obstacle review").AddComponent<GameplayScreen>();
            game.uiAssets=ChapterThreeAssets().gameplay;
            game.initialLevel=201;
            game.showLevelIntro=false;
            game.ReviewInputBlocked=true;
            game.HintsEnabled=false;
            game.DeferTerminalPresentation=true;
            game.SharedToolInventory=new BoosterInventory { hammer=12 };
            var report = new EffectFrameReport { renderer=nameof(GameplayScreen),width=CaptureWidth,height=CaptureHeight };
            var recorder=new ChapterFourEffectRecorder(game,report);
            while (!game.Ready || game.Busy || Screen.width!=CaptureWidth || Screen.height!=CaptureHeight) yield return null;
            if (Environment.GetEnvironmentVariable("HOTR_RESERVOIR_LEVEL356") == "1")
            {
                var sequence = Reservoir356Effects(game, recorder);
                while (sequence.MoveNext()) yield return null;
                report.status = "PASS";
                File.WriteAllText(Path.Combine(ScreenshotFolder, "Reservoir356Effects.json"), JsonUtility.ToJson(report, true));
                Debug.Log("CHAPTER8_RESERVOIR_EFFECT_CAPTURE_OK");
                yield break;
            }
            foreach (string key in new[]{"bloom","bloom_held","bloom_bare","bloom_bare_held","bloomsoil","spiketrap","spiketrap_raised"})
                Require(game.uiAssets.Get(key),"Missing garden art " + key);
            foreach (string key in new[]{"fishcapsule_sealed","fishcapsule","capsule_lid_left","capsule_lid_center",
                "capsule_lid_right","riverfish","riverfish_swollen","riverfish_free"})
                Require(game.uiAssets.Get(key),"Missing reservoir stage art " + key);

            var load=recorder.Load(201);
            while(load.MoveNext()) yield return null;
            bool reviewReservoirStages=Environment.GetEnvironmentVariable("HOTR_CHAPTER5_RESERVOIR_STAGES")=="1";
            // This live tank has an unobstructed observation of all eight contacts and
            // a second surviving capsule with a removable supporting row.
            var reservoir=reviewReservoirStages ? game.Model.At(1,2) :
                game.Model.Pieces.Values.First(p=>p.family=="springreservoir" && p.IsAnchor);
            Require(reservoir?.family=="springreservoir" && reservoir.IsAnchor,"Expected an intact level 201 tank.");
            while (game.Model.At(reservoir.x,reservoir.y)?.family=="springreservoir" && game.Model.At(reservoir.x,reservoir.y).hp>1)
            {
                recorder.Tool(BoosterKind.Hammer,reservoir);
                while(game.Busy)yield return null;
            }
            var spout=recorder.Record(()=>recorder.Tool(BoosterKind.Hammer,reservoir),
                step=>step.emissions?.Find(e=>e.payload==ChapterPayload.ReservoirCapsule)?.launch,
                "Reservoir-Capsules",.19f,draws=>draws.Any(d=>d.key=="fishcapsule_sealed"&&d.order==49),GardenFrames("Capsules",0,.43f));
            while(spout.MoveNext())yield return null;

            if (reviewReservoirStages)
            {
                var stages = CaptureReservoirStages(game, recorder);
                while (stages.MoveNext()) yield return null;
            }

            load=recorder.Load(231);
            while(load.MoveNext())yield return null;
            var first=RecordedSwap(game.Model,5,6,5,5);
            var captureFrame=recorder.Record(()=>Require(game.ReviewReplayMove(first,out string reason),reason),
                step=>step.damage.Find(hit=>hit.activation=="bloom_capture")?.time,
                "Bloom-Capture",.02f,draws=>draws.Any(d=>d.key=="bloomHead_bloom_bare_held" && d.x>4.9f && d.y>=3.9f && d.y<4.2f) &&
                    draws.Any(d=>d.key=="bloomRoot_bloom_bare_held" && d.x==4 && d.y==4),
                GardenFrames("Capture",-.16f,.34f));
            while(captureFrame.MoveNext())yield return null;
            var bloom=game.Model.Pieces.Values.First(p=>p.family=="bloom" && p.power>=0);
            var release=RecordedSwap(game.Model,7,5,7,4);
            var releaseFrame=recorder.Record(()=>Require(game.ReviewReplayMove(release,out string reason),reason),
                step=>step.removed.Find(r=>r.piece.id==bloom.id)?.time,"Bloom-Release",.21f,
                draws=>draws.Any(d=>d.key.StartsWith("bloomBed_") && d.x==bloom.x && d.y==bloom.y),GardenFrames("Release",-.03f,.42f));
            while(releaseFrame.MoveNext())yield return null;
            var returned=game.Model.At(6,3);
            Require(returned?.family=="power","The guided release must land at (6,3).");
            var landed=recorder.Still("Bloom-Landed",draws=>draws.Any(d=>d.pieceId==returned.id && d.x==6 && d.y==3 &&
                d.key==BoardPresentation.Idle(d.atlas) && d.sx>=.95f*BoardPresentation.PowerDisplayScale(d.atlas)));
            while(landed.MoveNext())yield return null;

            load=recorder.Load(235);
            while(load.MoveNext())yield return null;
            var plate=recorder.Still("Briar-Flat",draws=>draws.Count(d=>d.key=="spiketrap" && d.order==6)==36);
            while(plate.MoveNext())yield return null;
            var line=RecordedSwap(game.Model,2,5,1,5);
            var rise=recorder.Record(()=>Require(game.ReviewReplayMove(line,out string reason),reason),
                step=>step.damage.Find(hit=>hit.family=="spiketrap" && hit.x==1 && hit.y==5)?.time,
                "Briar-Rise",.13f,draws=>draws.Count(d=>d.key=="spiketrap_raised")==1 &&
                    draws.Count(d=>d.key=="spiketrap" && d.order==6)==35 &&
                    draws.Where(d=>d.key?.StartsWith("briarLid",StringComparison.Ordinal)==true && d.alpha>0)
                        .Select(d=>d.key).Distinct().Count()==3,
                GardenFrames("Rise",-.05f,.46f).Append(("Briar-LidFlight",.32f,
                    (Func<List<DrawSprite>,bool>)(draws=>draws.Any(d=>d.key?.StartsWith("briarLid",StringComparison.Ordinal)==true &&
                        Mathf.Abs(d.x-1)>.55f && d.alpha>.35f)))).ToArray());
            while(rise.MoveNext())yield return null;
            Require(game.Model.Goals["spiketrap"]==36 && game.Model.Pieces.Values.Count(p=>p.family=="spiketrap")==9,
                "The first Rocket must raise the nine plates in column one.");
            // Place a QA Rocket in the adjacent column to isolate a second strike on the raised row.
            int row=5;
            Require(game.Model.InjectReviewPower(2,row,4),"The second strike needs a regular tile beside the thorns.");
            var model=BoardModel.FromCheckpoint(game.Model.Level,game.Model.Checkpoint());
            string before=HeartOfTheRain.M48.CampaignReplayRules.Fingerprint(model);
            Require(model.Tap(2,row).accepted,"The QA Rocket should be available.");
            var tap=new HeartOfTheRain.M48.ReplayMove { kind="tap",ax=2,ay=row,before=before,
                after=HeartOfTheRain.M48.CampaignReplayRules.Fingerprint(model) };
            var clear=recorder.Record(()=>Require(game.ReviewReplayMove(tap,out string reason),reason),
                step=>step.damage.Find(hit=>hit.family=="spiketrap" && hit.afterHP==0)?.time,
                "Briar-Clear",.18f,draws=>draws.Any(d=>d.bank=="chapterCut" && d.order>=46 &&
                    (d.key=="podBrass" || d.key=="podEnamel" || d.key=="podLip")),GardenFrames("Clear",-.04f,.46f));
            while(clear.MoveNext())yield return null;

            report.status="PASS";
            File.WriteAllText(Path.Combine(ScreenshotFolder,"Effects.json"),JsonUtility.ToJson(report,true));
            Debug.Log("CHAPTER5_GARDEN_EFFECTS_OK "+report.frames.Count+" GameplayScreen event frames");
        }

        static (string,float,Func<List<DrawSprite>,bool>)[] GardenFrames(string name,float start,float end) =>
            Enumerable.Range(0,12).Select(i=>(name+"-"+i.ToString("D2"),Mathf.Lerp(start,end,i/11f),
                (Func<List<DrawSprite>,bool>)(draws=>draws.Count>0))).ToArray();

        static IEnumerator Reservoir356Effects(GameplayScreen game, ChapterFourEffectRecorder recorder)
        {
            bool Chip(DrawSprite d) => d.bank == "body" && d.alpha > .4f &&
                (d.key == "reservoir_ceramic" || d.key == "reservoir_glass" || d.key == "reservoir_brass");
            recorder.CountFragments = draws => draws.Count(Chip);
            foreach (bool reduced in new[] { false, true })
            {
                game.OpeningRamReducedMotion425 = () => reduced;
                var load = recorder.Load(356);
                while (load.MoveNext()) yield return null;
                var tank = game.Model.Pieces.Values.First(p => p.family == "springreservoir" && p.IsAnchor);
                string mode = reduced ? "-Reduced" : "";
                int openingGoal = game.Model.Goals["riverfish"];
                foreach (bool releasingCases in new[] { true, false })
                {
                    var source = releasingCases ? tank : game.Model.Pieces.Values
                        .Where(p => p.family == "fishcapsule" && p.IsAnchor)
                        .OrderBy(p => p.horizontal).ThenBy(p => p.id).First();
                    while (source.hp > 1)
                    {
                        recorder.Tool(BoosterKind.Hammer, source);
                        while (game.Busy) yield return null;
                        source = game.Model.Pieces.Values.Single(p => p.id == source.id);
                    }

                    // Use the two receipts to sample both the launch and the arrival even on short throws.
                    var probe = BoardModel.FromCheckpoint(game.Model.Level, game.Model.Checkpoint());
                    var turn = probe.UseBooster(BoosterKind.Hammer, source.x, source.y, new BoosterInventory { hammer = 1 });
                    var pair = turn.steps.Where(s => s.emissions != null).SelectMany(s => s.emissions)
                        .Where(e => e.sourceId == source.id).OrderBy(e => e.socket).ToArray();
                    Require(pair.Length == 2 && pair[0].targetId != pair[1].targetId, "A reservoir stage must emit two separate bodies.");
                    string stage = releasingCases ? "Case" : "Fish";
                    var last = pair.OrderBy(e => e.arrival).Last();
                    float launch = releasingCases ? pair[0].contact + .11f : pair[1].launch + .008f;
                    var target = new Vector2(last.x + (releasingCases && !last.verticalTarget ? .5f : 0),
                        last.y + (last.verticalTarget ? .5f : 0));
                    var center = new Vector2(source.x + (releasingCases || source.horizontal ? .5f : 0),
                        source.y + (releasingCases || !source.horizontal ? .5f : 0));
                    var axis = releasingCases || source.horizontal ? Vector2.right : Vector2.up;
                    var sample = recorder.Record(() => recorder.Tool(BoosterKind.Hammer, source),
                        step => step.emissions?.Find(e => e.sourceId == source.id)?.contact,
                        "Reservoir356-" + stage + "Release" + mode, launch - pair[0].contact, draws =>
                        {
                            var bodies = draws.Where(d => d.order == 49 && pair.Any(e => e.targetId == d.pieceId)).ToArray();
                            var projected = draws.Where(Chip).Select(d => Vector2.Dot(new Vector2(d.x, d.y) - center, axis));
                            return bodies.Length == 2 && projected.Any(v => v < -.48f) && projected.Any(v => v > .48f) &&
                                (releasingCases || Mathf.Abs(Vector2.Dot(new Vector2(bodies[1].x - bodies[0].x,
                                    bodies[1].y - bodies[0].y), axis)) > .44f);
                        },
                        ("Reservoir356-" + stage + "Landing" + mode, last.arrival - last.contact + .025f,
                        draws => draws.Any(d => d.order == 43 && d.key == "cameraBindingHalo" && d.alpha > .42f &&
                            Mathf.Abs(d.x - target.x) < .001f && Mathf.Abs(d.y - target.y) < .001f &&
                            d.sy > 1.5f && Mathf.Abs(d.sx / d.sy - (releasingCases ? 2 : 1)) < .01f &&
                            Mathf.Abs(d.angle - (last.verticalTarget ? 90 : 0)) < .01f)));
                    while (sample.MoveNext()) yield return null;
                    Require(game.Model.Goals["riverfish"] == openingGoal, "Creating a case or fish must preserve the fish objective.");
                }
            }
        }

        static IEnumerator CaptureReservoirStages(GameplayScreen game, ChapterFourEffectRecorder recorder)
        {
            Piece Find(string family, int hp) => game.Model.Pieces.Values
                .Where(piece => piece.IsAnchor && piece.family == family && piece.hp == hp)
                .OrderBy(piece => piece.id).First();
            IEnumerator Still(string name, Piece target, string bodyKey)
            {
                var root = (Transform)typeof(GameplayScreen).GetField("root",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(game);
                var level = game.Model.Level;
                var board = new Vector3(target.x - (level.columns - 1) * .5f, target.y - (level.rows - 1) * .5f);
                if (target.family == "fishcapsule")
                    board += target.horizontal ? Vector3.right * .5f : Vector3.up * .5f;
                var center = game.GetComponentInChildren<Camera>().WorldToScreenPoint(root.TransformPoint(board));
                Debug.Log($"CHAPTER5_AUDIT {name} id={target.id} xy={target.x},{target.y} horizontal={target.horizontal} " +
                    $"pixel={Mathf.RoundToInt(center.x)},{CaptureHeight-Mathf.RoundToInt(center.y)} hp={target.hp} goal={game.Model.Goals["riverfish"]}");
                return recorder.Still(name, draws => draws.Any(draw => draw.key == bodyKey && draw.pieceId == target.id));
            }
            var capsule = Find("fishcapsule", 2);
            var closed = Still("CapsuleBefore", capsule, "fishcapsule_sealed");
            while (closed.MoveNext()) yield return null;
            var lid = recorder.Record(() => recorder.Tool(BoosterKind.Hammer, capsule),
                step => step.damage.Find(hit => hit.id == capsule.id && hit.afterHP == 1)?.time,
                "CapsuleLid", .19f, draws => draws.Count(d => d.key.StartsWith("capsule_lid_")) == 3 &&
                    draws.Any(d => d.pieceId==capsule.id && d.key=="fishcapsule"));
            while (lid.MoveNext()) yield return null;
            capsule = game.Model.Pieces.Values.Single(piece => piece.id == capsule.id);
            Require(capsule.hp == 1, "The same capsule must survive its first contact.");
            var opened = Still("CapsuleAfter", capsule, "fishcapsule");
            while (opened.MoveNext()) yield return null;
            var launch = recorder.Record(() => recorder.Tool(BoosterKind.Hammer, capsule),
                step => step.emissions?.Find(e => e.payload == ChapterPayload.ReservoirFish)?.launch,
                "FishLaunch", .16f, draws => draws.Any(draw => draw.key == "riverfish" && draw.order == 49));
            while (launch.MoveNext()) yield return null;
            var fish = Find("riverfish", 2);
            var bagged = Still("FishBefore", fish, "riverfish");
            while (bagged.MoveNext()) yield return null;
            recorder.Tool(BoosterKind.Hammer, fish);
            while (game.Busy) yield return null;
            fish = game.Model.Pieces.Values.Single(piece => piece.id == fish.id);
            Require(fish.hp == 1, "The same fish must survive its first contact.");
            var exposed = Still("FishAfter", fish, "riverfish_swollen");
            while (exposed.MoveNext()) yield return null;
            var counter=game.GetComponent<GameplayHUD>().GetComponentsInChildren<UnityEngine.UI.Text>()
                .Single(label=>label.name=="HUD goal-count" && label.transform.parent.name=="Goal riverfish");
            int beforeCollection=game.Model.Goals["riverfish"];
            recorder.FollowAcrossPhaseBoundary=true;
            var collected = recorder.Record(() => recorder.Tool(BoosterKind.Hammer, fish),
                step => step.removed.Find(r => r.piece.id == fish.id)?.time,
                "FishCollection", .38f, draws => draws.Any(d => d.key == "riverfish_free" && d.uiOverlay &&
                    Mathf.Abs(d.x-fish.x)<.01f && Mathf.Abs(d.y-fish.y)<.01f && d.sx>1.3f),
                ("FishFlight", .84f, draws => counter.text==beforeCollection.ToString() &&
                    draws.Any(d => d.key=="riverfish_free" && d.uiOverlay &&
                    Vector2.Distance(new Vector2(d.x,d.y),new Vector2(fish.x,fish.y))>.2f)));
            while (collected.MoveNext()) yield return null;
            recorder.FollowAcrossPhaseBoundary=false;
            float afterArrival=game.VerificationPlaybackClock+.4f;
            while(game.VerificationPlaybackClock<afterArrival)yield return null;
            var counted=recorder.Still("FishCounted",draws=>counter.text==(beforeCollection-1).ToString() &&
                !draws.Any(d=>d.key=="riverfish_free" && d.uiOverlay));
            while(counted.MoveNext())yield return null;
            Debug.Log($"CHAPTER5_AUDIT collected id={fish.id} goal={game.Model.Goals["riverfish"]} " +
                $"hudDuringFlight={beforeCollection} hudAfterArrival={counter.text}");
            var falling = CaptureMovingCapsule(game,recorder);
            while(falling.MoveNext()) yield return null;
        }

        static IEnumerator CaptureMovingCapsule(GameplayScreen game, ChapterFourEffectRecorder recorder)
        {
            var state=game.Model.Checkpoint();
            var level=game.Model.Level;
            foreach(var capsule in state.board.pieces.Where(p=>p.family=="fishcapsule" && p.IsAnchor && p.y>0))
            {
                int row=capsule.y-1;
                var rocket=state.board.pieces.FirstOrDefault(p=>p.y==row && p.family=="gem");
                if(rocket==null) continue;
                var trial=BoardModel.FromCheckpoint(level,state);
                if(!trial.InjectReviewPower(rocket.x,row,4)) continue;
                var turn=trial.Tap(rocket.x,row);
                if(!turn.accepted || !turn.steps.Any(step=>step.motion.Any(m=>m.id==capsule.id && m.toY<m.fromY))) continue;
                Require(game.Model.InjectReviewPower(rocket.x,row,4),"Place the same Rocket below the case.");
                var tap=new HeartOfTheRain.M48.ReplayMove { kind="tap",ax=rocket.x,ay=row,
                    before=HeartOfTheRain.M48.CampaignReplayRules.Fingerprint(game.Model),
                    after=HeartOfTheRain.M48.CampaignReplayRules.Fingerprint(trial) };
                HeartOfTheRain.M46.Motion motion=null;
                var screen=recorder.Record(()=>Require(game.ReviewReplayMove(tap,out string error),error),
                    step=>{
                        motion=step.motion.Find(m=>m.id==capsule.id && m.toY<m.fromY);
                        return motion==null?(float?)null:motion.delay+motion.seconds*.72f;
                    },"FallingCapsule",0,draws=>draws.Any(d=>d.pieceId==capsule.id &&
                        (d.key=="fishcapsule" || d.key=="fishcapsule_sealed") &&
                        d.y>motion.toY+(capsule.horizontal?0:.5f) && d.y<motion.fromY+(capsule.horizontal?0:.5f)));
                while(screen.MoveNext())yield return null;
                Debug.Log($"CHAPTER5_CAPSULE_SCREEN_FALL id={capsule.id} horizontal={capsule.horizontal} from={motion.fromX},{motion.fromY} to={motion.toX},{motion.toY}");
                yield break;
            }
            throw new InvalidOperationException("No supporting Rocket produced a moving two-cell capsule on level 201.");
        }
    }
}
#endif
