#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string ChapterFourSourceImpactOption = "HOTR_CHAPTER4_SOURCE_IMPACTS";

        [InitializeOnLoadMethod]
        static void ResumeChapterFourSourceImpacts()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(ChapterFourSourceImpactOption) == "1")
                capture = ChapterFourSourceImpactFrames();
        }

        public static void CaptureChapterFourSourceImpacts()
        {
            Require(Environment.GetEnvironmentVariable(ChapterFourSourceImpactOption) == "1", $"Set {ChapterFourSourceImpactOption}=1");
            capture = ChapterFourSourceImpactFrames();
            CaptureOpenings();
        }

        public static void VerifyChapterFourSourceMechanics()
        {
            string routes=Environment.GetEnvironmentVariable("HOTR_CHAPTER4_SOURCE_ROUTES");
            var assets=ChapterThreeAssets().gameplay;
            int coilCharges=0, voltFlights=0, podFlights=0, bottleDischarges=0, cageChecks=0, cageReleases=0, cameraRetirements=0, jewelContacts=0;
            bool adjacentRelease=false;
            foreach(int number in new[] {151,152,160,186,190,200})
            {
                var level=JsonUtility.FromJson<LevelData>(assets.boards.levels[number-1].text);
                var route=CurrentCampaignReplay.Read(number,explicitDirectory:routes);
                var board=new BoardModel(level,(uint)route.seed);
                foreach(var move in route.actions)
                {
                    if(number==200 && !adjacentRelease)
                        adjacentRelease=VerifyAdjacentCameraRelease(board,ref cageChecks);
                    Require(CampaignReplayRules.Apply(board,move,out var turn,out string error),error);
                    foreach(var step in turn.steps)
                    {
                        foreach(var hit in step.damage)
                        {
                            if(hit.family=="coil")
                            {
                                Require(hit.beforeHP==1 && hit.afterHP==3 || hit.afterHP==hit.beforeHP-1,
                                    "A Coil must advance one contact stage before discharge");
                                coilCharges++;
                            }
                            else if(hit.family=="camera")
                            {
                                Require(step.kind=="power" && hit.afterHP==hit.beforeHP-1,
                                    "Only a power takes one Camera stage");
                                if(hit.afterHP==0)
                                {
                                    Require(step.after.pieces.All(p=>p.FootprintOwnerId!=hit.id),
                                        "A cleared Camera must open its complete footprint");
                                    cameraRetirements++;
                                }
                            }
                            else if(hit.family=="cameraBinding" && hit.afterCoverHP==0)
                                cageReleases++;
                        }
                        foreach(var shot in step.emissions ?? Enumerable.Empty<ChapterEmission>())
                        {
                            Require(shot.launch>shot.contact && shot.arrival>shot.launch,"An emission must launch before impact");
                            if(shot.payload==ChapterPayload.Pod)
                            {
                                Require(step.obstacleContacts.Any(c=>c.x==shot.x && c.y==shot.y && c.time==shot.arrival),
                                    "The pod must damage its recorded landing cell");
                                podFlights++;
                            }
                            else if(shot.payload==ChapterPayload.Volt)
                            {
                                Require(step.created.Any(p=>p.id==shot.targetId && p.family=="volt") &&
                                    step.removed.Any(r=>r.time==shot.arrival && r.cause=="volt_generation"),
                                    "The Volt must replace its recipient at arrival");
                                voltFlights++;
                            }
                        }
                        foreach(var bottle in step.removed.Where(r=>r.piece.family=="syrupbottle"))
                        {
                            var body=bottle.piece;
                            string id=$"bottle_axis/{body.id}";
                            var lane=level.activeCells.Where(c=>body.horizontal?c.y==body.y:c.x==body.x).Select(c=>(c.x,c.y));
                            Require(lane.ToHashSet().SetEquals(step.obstacleContacts.Where(c=>c.activation==id).Select(c=>(c.x,c.y))),
                                "The bottle discharge must cross its entire active row or column");
                            bottleDischarges++;
                        }
                        jewelContacts+=step.collections.Count(c=>c.family=="lockergem");
                    }
                    board=BoardModel.FromCheckpoint(level,board.Checkpoint());
                }
                Require(board.Status=="Won",$"Level {number} source mechanics replay did not clear");
            }
            Require(coilCharges>0 && voltFlights>0 && podFlights>0 && bottleDischarges>0 && cageChecks>0 &&
                cageReleases>0 && cameraRetirements>0 && jewelContacts>0 && adjacentRelease,
                "The replay audit must cover each source mechanism and a playable Camera release");
            Debug.Log($"CHAPTER4_SOURCE_MECHANICS_OK coils={coilCharges} voltFlights={voltFlights} podFlights={podFlights} " +
                $"bottleDischarges={bottleDischarges} blockedTaps={cageChecks} cageReleases={cageReleases} " +
                $"cameraRetirements={cameraRetirements} jewelCollections={jewelContacts} adjacentRelease={adjacentRelease}");
        }

        static bool VerifyAdjacentCameraRelease(BoardModel board,ref int blockedTaps)
        {
            var caged=board.Pieces.Values.FirstOrDefault(p=>p.CameraBound);
            if(caged==null) return false;
            var state=board.Checkpoint();
            var blocked=BoardModel.FromCheckpoint(board.Level,state);
            Require(!blocked.Tap(caged.x,caged.y).accepted && blocked.Moves==board.Moves,
                "A tap on a caged power must preserve the turn budget");
            blockedTaps++;
            foreach(var pair in board.LegalSwaps().Where(pair=>pair.All(c=>board.At(c.x,c.y)?.family=="gem")))
            {
                var released=BoardModel.FromCheckpoint(board.Level,state);
                var turn=released.Swap(pair[0].x,pair[0].y,pair[1].x,pair[1].y);
                if(!turn.steps.Any(step=>step.kind=="match" && step.damage.Any(d=>d.id==caged.id &&
                    d.family=="cameraBinding" && d.beforeCoverHP==1 && d.afterCoverHP==0))) continue;
                var power=released.Pieces.Values.FirstOrDefault(p=>p.id==caged.id);
                if(!released.CanActivatePower(power)) continue;
                Require(released.Tap(power.x,power.y).accepted,"An adjacent match must make the released power playable");
                return true;
            }
            return false;
        }

        static IEnumerator ChapterFourSourceImpactFrames()
        {
            Require(SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null, "Source impact captures need a graphics device.");
            string routeRoot = Environment.GetEnvironmentVariable("HOTR_CHAPTER4_SOURCE_ROUTES");
            bool launcherOnly=Environment.GetEnvironmentVariable("HOTR_CHAPTER4_LAUNCHER_MESH_ONLY")=="1";
            Application.runInBackground = true;
            GameLocale.Select(0);
            var game = new GameObject("Chapter 4 source impact review").AddComponent<GameplayScreen>();
            game.uiAssets = ChapterThreeAssets().gameplay;
            game.initialLevel = launcherOnly ? 152 : 151;
            game.showLevelIntro = false;
            game.ReviewInputBlocked = true;
            game.DeferTerminalPresentation = true;
            game.HintsEnabled = false;
            var report = new EffectFrameReport { renderer = nameof(GameplayScreen), width = CaptureWidth, height = CaptureHeight };
            var recorder = new ChapterFourEffectRecorder(game, report);
            while (Screen.width != CaptureWidth || Screen.height != CaptureHeight || !game.Ready) yield return null;

            if(!launcherOnly)
            {
                ChapterEmission volt = null;
                var coil = RecordReferenceSourceAction(recorder, routeRoot, 151,
                    step => (volt = step.emissions?.FirstOrDefault(e=>e.payload==ChapterPayload.Volt))?.arrival,
                    "Volt-InFlight", -.08f,
                    draws => !draws.Any(d=>d.pieceId==volt.targetId && d.key=="volt" && d.order==10) &&
                        draws.Any(d=>d.key=="volt" && d.order==49 && d.sx>.88f),
                    ("Volt-Landing", .09f, draws => draws.Any(d=>d.pieceId==volt.targetId && d.key=="volt") &&
                        draws.Count(d=>d.bank=="chapterCut" && d.key.StartsWith("volt",StringComparison.Ordinal) && d.sx>.24f)>=7));
                while (coil.MoveNext()) yield return null;
                var voltGoal = game.GetComponentsInChildren<Image>().Single(image=>image.name=="volt");
                Require(voltGoal.sprite && voltGoal.sprite.texture, "The HUD must retain its Volt icon after the renderer trims textures");
            }

            if (!launcherOnly)
            {
                ChapterEmission firstPod = null;
                bool InSocket(DrawSprite d) => d.key == "podCollar" && d.order == 12 && d.pieceId == firstPod.sourceId &&
                    Mathf.Abs(d.x - firstPod.sourceX - .10f) < .02f && Mathf.Abs(d.y - firstPod.sourceY - 1.12f) < .02f;
                var departure = RecordReferenceSourceAction(recorder, routeRoot, 152,
                    step => (firstPod = step.emissions?.FirstOrDefault(e => e.payload == ChapterPayload.Pod && e.socket == 0))?.launch,
                    "Launcher-SeatedPod", -.025f, draws => draws.Any(InSocket),
                    ("Launcher-Departure", .055f, draws => !draws.Any(InSocket) &&
                        draws.Any(d => d.key == "podCollar" && d.order == 49 && d.pieceId == firstPod.sourceId)));
                while (departure.MoveNext()) yield return null;
            }
            var launcher = RecordReferenceSourceAction(recorder, routeRoot, 152,
                step => step.emissions?.FirstOrDefault(e=>e.payload==ChapterPayload.Pod)?.arrival,
                "Launcher-PodWake", -.07f,
                draws => draws.Any(d=>d.key=="podCollar" && d.order==49 && d.sx>.54f) && draws.Count(d=>d.order==48 && d.sy>.018f)>=2,
                ("Launcher-PodContact", .10f, draws => Chips(draws,"podBrass")+Chips(draws,"podEnamel")+Chips(draws,"podLip")>=10));
            while (launcher.MoveNext()) yield return null;
            var bank = (M46AtlasBank)typeof(GameplayScreen).GetField("bank",BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(game);
            var collar = bank.Get(new DrawSprite { bank="chapterCut",key="podCollar" });
            Require(collar.vertices.Length>4 && collar.triangles.Length>6,
                "The live Launcher collar must draw the tight mesh generated from the painted rim");
            var fragment = bank.Get(new DrawSprite { bank="chapterCut",key="podBrass" });
            Require(fragment.vertices.Length==5 && fragment.triangles.Length==9,
                "The Launcher debris must keep its five-vertex cutout");
            Debug.Log("CHAPTER4_LAUNCHER_MESH_OK");
            if(launcherOnly)
            {
                PublishSourceImpactFrames(report);
                yield break;
            }

            Removed chest = null;
            var spirits = RecordReferenceSourceAction(recorder, routeRoot, 153,
                step => (chest = step.removed.FirstOrDefault(r=>r.cause=="ghost_release" &&
                    step.created.Any(p=>p.family=="ironseal" && p.x==r.piece.x && p.y==r.piece.y)))?.time,
                "SpiritBox-BeforeReveal", -.03f,
                draws => draws.All(d=>d.x!=chest.piece.x || d.y!=chest.piece.y || !d.key.StartsWith("ironseal_",StringComparison.Ordinal)),
                ("SpiritBox-KnightReveal", .14f, draws => draws.Any(d=>d.key.StartsWith("ironseal_",StringComparison.Ordinal)) &&
                    draws.Count(d=>d.key.StartsWith("spiritChest",StringComparison.Ordinal) && d.alpha>.5f)>=14));
            while (spirits.MoveNext()) yield return null;

            var carving = RecordReferenceSourceAction(recorder, routeRoot, 160,
                step => step.damage.FindLast(d=>d.family=="sculpture" && d.afterHP==0)?.time,
                "Kingfisher-SandstoneScatter", .18f,
                draws => draws.Count(d=>d.key.StartsWith("sandstone",StringComparison.Ordinal) && d.alpha>.7f && d.sx>.25f)>=7);
            while (carving.MoveNext()) yield return null;

            var camera = RecordReferenceSourceAction(recorder, routeRoot, 160,
                step => step.damage.FindLast(d=>d.family=="camera" && d.afterHP==0)?.time,
                "Camera-LensScatter", .19f,
                draws => Chips(draws,"cameraLens")+Chips(draws,"cameraCorner")+Chips(draws,"cameraFrame")>=7);
            while (camera.MoveNext()) yield return null;

            var coilStates = RecordCoilStates(recorder,routeRoot,189);
            while (coilStates.MoveNext()) yield return null;

            Damage restraint = null;
            var cage = RecordReferenceSourceAction(recorder, routeRoot, 200,
                step => (restraint = step.damage.FirstOrDefault(d => d.family == "cameraBinding" && d.afterCoverHP == 1))?.time,
                "Camera-CageClosed", .045f,
                draws => draws.Any(d => d.key == "cameraBindingGrille" && d.pieceId == restraint.id));
            while (cage.MoveNext()) yield return null;

            var uncage = RecordReferenceSourceAction(recorder, routeRoot, 200,
                step => (restraint = step.damage.FirstOrDefault(d => d.family == "cameraBinding" &&
                    d.beforeCoverHP == 1 && d.afterCoverHP == 0))?.time,
                "Camera-CageRails", .115f,
                draws => draws.All(d => d.key != "cameraBindingGrille" || d.pieceId != restraint.id) &&
                    draws.Count(d => d.key == "cameraFrame" && d.pieceId == restraint.id && d.alpha > .5f) == 3);
            while (uncage.MoveNext()) yield return null;

            PublishSourceImpactFrames(report);
        }

        static void PublishSourceImpactFrames(EffectFrameReport report)
        {
            report.status = "PASS";
            File.WriteAllText(Path.Combine(ScreenshotFolder, "SourceImpactFrames.json"), JsonUtility.ToJson(report, true));
            Debug.Log($"PASS_CHAPTER4_SOURCE_IMPACTS frames={report.frames.Count}");
        }

        static IEnumerator RecordCoilStates(ChapterFourEffectRecorder recorder,string routes,int number)
        {
            var game=recorder.Game;
            var load=recorder.Load(number);
            while(load.MoveNext()) yield return null;
            var coil=game.Model.Pieces.Values.First(p=>p.family=="coil");
            bool Signal(List<DrawSprite> draws) => draws.Any(d=>d.pieceId==coil.id && d.order==12 && d.key=="collectionGlint");
            var opening=recorder.Still("Coil-ReadyToCharge",draws=>Signal(draws) &&
                draws.Any(d=>d.pieceId==coil.id && d.key=="coil" && d.red==1));
            while(opening.MoveNext()) yield return null;
            var route=CurrentCampaignReplay.Read(number,explicitDirectory:routes);
            var model=new BoardModel(game.Model.Level,(uint)route.seed);
            foreach(var move in route.actions)
            {
                var previous=model.Checkpoint();
                Require(CampaignReplayRules.Apply(model,move,out _,out string error),error);
                if (!model.Pieces.Values.Any(p=>p.family=="coil" && p.color==0)) continue;
                game.pendingCheckpoint=previous;
                var restore=recorder.Load(number);
                while(restore.MoveNext()) yield return null;
                Require(game.ReviewReplayMove(move,out string liveError),liveError);
                while(game.Busy) yield return null;
                var spent=recorder.Still("Coil-Spent",draws=>!Signal(draws) &&
                    draws.Any(d=>d.pieceId==coil.id && d.key=="coil" && d.red<.65f));
                while(spent.MoveNext()) yield return null;
                yield break;
            }
            throw new InvalidOperationException($"Level {number} did not reach a settled exhausted Coil");
        }

        static IEnumerator RecordReferenceSourceAction(ChapterFourEffectRecorder recorder, string routes, int number,
            Func<BoardStep,float?> select, string name, float offset, Func<List<DrawSprite>,bool> validate,
            params (string name,float offset,Func<List<DrawSprite>,bool> validate)[] additional)
        {
            var game=recorder.Game;
            var load=recorder.Load(number);
            while (load.MoveNext()) yield return null;
            var route=CurrentCampaignReplay.Read(number,explicitDirectory:routes);
            foreach (var action in route.actions)
            {
                var probe=BoardModel.FromCheckpoint(game.Model.Level,game.Model.Checkpoint());
                Require(CampaignReplayRules.Apply(probe,action,out var turn,out string error),error);
                if (turn.steps.Any(step=>select(step).HasValue))
                {
                    var recorded=recorder.Record(() => Require(game.ReviewReplayMove(action,out string liveError),liveError),
                        select,name,offset,validate,additional);
                    while (recorded.MoveNext()) yield return null;
                    yield break;
                }
                Require(game.ReviewReplayMove(action,out string routeError),routeError);
                while (game.Busy) yield return null;
            }
            throw new InvalidOperationException($"Level {number} did not produce {name}");
        }
    }
}
#endif
