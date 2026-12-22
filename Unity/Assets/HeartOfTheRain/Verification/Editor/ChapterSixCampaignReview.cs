#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Celebrations;
using HeartOfTheRain.App.Journey;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.App.RuStore.Editor;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        static IEnumerator ChapterSixScreens()
        {
            switch (Environment.GetEnvironmentVariable("HOTR_CHAPTER6_SPROUT"))
            {
                case "1": return LinenSproutScreens();
                case "parity": return LinenSproutParityScreens();
                case "orb-rocket": return OrbRocket261Screens();
                default: return CampaignOpeningScreens(251, 6);
            }
        }

        [InitializeOnLoadMethod]
        static void ResumeChapterSixCapture()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable("HOTR_CHAPTER6_OPENINGS") == "1")
                capture = ChapterSixScreens();
        }

        public static void CaptureChapterSix()
        {
            capture = ChapterSixScreens();
            CaptureOpenings();
        }

        public static void VerifyBeforeChapterSix()
        {
            VerifyChapterFive();
            ChapterFourPlayability.VerifyRetainedRoutes();
        }

        public static void VerifyChapterSix()
        {
            ChapterSixObstacleVerification.Run();
            var assets = ChapterThreeAssets();
            var catalog = assets.gameplay.boards.levels;
            var failures = RuStoreReleasePreflight.CampaignDimensionBlockers();
            foreach (int number in Enumerable.Range(251, 50))
            {
                try
                {
                    var level = JsonUtility.FromJson<LevelData>(catalog[number - 1].text);
                    Require(VersionedLevel117.MatchesNumber(level, number) && level.IsChapterSix, "Catalog identity");
                    foreach (var goal in level.goals)
                        Require(assets.gameplay.Get(GameplayHUD.GoalSprite(goal.family)), "Missing goal icon " + goal.family);
                    var seeds = new[] {level.tileSeed}.Concat(level.retryOpeningSeeds).ToArray();
                    Require(seeds.Length == 3 && seeds.Distinct().Count() == 3, "Retry seeds");
                    foreach (int seed in seeds)
                    {
                        var board = new BoardModel(level, (uint)seed);
                        board.ValidateCampaignOpening();
                        CheckChapterFourCheckpoint(board);
                        var pair = board.LegalSwaps().FirstOrDefault();
                        var power = board.Pieces.Values.FirstOrDefault(board.CanActivatePower);
                        var move = power != null ? board.Tap(power.x, power.y) : pair == null ? null :
                            board.Swap(pair[0].x, pair[0].y, pair[1].x, pair[1].y);
                        Require(move != null && move.accepted && board.Moves == level.movesProposal - 1, "First move");
                        CheckChapterFourCheckpoint(board);
                    }
                    Debug.Log($"CHAPTER6_MODEL_OK {number} cells={level.activeCells.Length} seeds=3");
                }
                catch (Exception error)
                {
                    failures.Add(number + " " + error.Message);
                    Debug.LogError($"CHAPTER6_MODEL_FAILURE {number} {error}");
                }
            }
            var intro = JsonUtility.FromJson<LevelData>(catalog[260].text);
            Require(ObstacleIntroductionRules.Plan(intro, 260, false, false).Single().Family == "mummy" &&
                ObstacleIntroductionRules.Plan(intro, 260, true, true).Length == 0, "Level 261 first-visit card");
            CheckChapterSixSettlement(catalog.Length);
            Require(failures.Count == 0, string.Join("\n", failures));
            Debug.Log("CHAPTER6_VERIFIED 50 levels");
        }

        static void CheckChapterSixSettlement(int available)
        {
            Require(CampaignFrontier.DisplayLevel(250,250,available)==251 &&
                !CampaignFrontier.IsBeyondAvailable(251,250,available) &&
                CampaignFrontier.IsBeyondAvailable(301,300,300), "250-save upgrade and original level 300 frontier");
            var art = CelebrationAssets.Load().Chapter(6);
            var journey = AssetDatabase.LoadAssetAtPath<JourneyAssets>("Assets/HeartOfTheRain/App/Journey/JourneyAssets.asset");
            Require(ChapterCelebrationPlayer.Available(6) && art.restoration==journey.Find("Chapter006") &&
                art.hook==journey.Find("Chapter007"), "Shared Chapter 6 finale art");
            var save = PlayerProfile.New(new int[4]);
            save.completed = 299;
            save.currentLevel = 300;
            var profile = new ProfileService(new MemoryProfileRepository(save));
            for (int chapter = 1; chapter < 6; chapter++)
            {
                profile.OpenChapterChest(chapter);
                profile.AcknowledgeChapterChest(chapter);
            }
            string attempt = Guid.NewGuid().ToString("N");
            profile.Reserve(attempt,300,"chapter-six-settlement",new int[4],0,1);
            profile.CommitStart(attempt);
            Require(profile.Win(attempt).firstClear && profile.Read().completed==300, "Level 300 first clear");
            var earned = profile.Read();
            Require(ProfileService.NextChapterChest(earned)==6, "Chapter 6 chest");
            profile.OpenChapterChest(6);
            profile.OpenChapterChest(6);
            profile.AcknowledgeChapterChest(6);
            var paid = profile.Read();
            Require(paid.coins==earned.coins+1000 && paid.starting.Zip(earned.starting,(a,b)=>a-b).All(d=>d==3) &&
                paid.tools.Zip(earned.tools,(a,b)=>a-b).All(d=>d==3) && ProfileService.NextChapterChest(paid)==0,
                "Once-only Chapter 6 chest");
            Debug.Log("CHAPTER6_SETTLEMENT_OK 250->251 300->Home");
        }

        static IEnumerator OrbRocket261Screens()
        {
            GameLocale.Select(0);
            var game=new GameObject("Orb and Rocket refill").AddComponent<GameplayScreen>();
            game.uiAssets=ChapterThreeAssets().gameplay;
            game.initialLevel=261;
            var level=JsonUtility.FromJson<LevelData>(game.uiAssets.boards.levels[260].text);
            game.initialSeed=(uint)level.retryOpeningSeeds[0];
            game.showLevelIntro=false;
            game.ReviewInputBlocked=true;
            game.HintsEnabled=false;
            var report=new EffectFrameReport { renderer=nameof(GameplayScreen),width=CaptureWidth,height=CaptureHeight };
            var recorder=new ChapterFourEffectRecorder(game,report);
            while (!game.Ready || game.Busy || Screen.width!=CaptureWidth || Screen.height!=CaptureHeight) yield return null;
            ChapterSixObstacleVerification.PlaceSourcePowers261(game.Model);
            var before=game.Model.Checkpoint();
            var swap=RecordedSwap(game.Model,5,8,6,8);
            Action play=()=>Require(game.ReviewReplayMove(swap,out string reason),reason);
            var frame=recorder.Record(play,step=>step.kind=="orbRocketMerge"?(float?)0:null,
                "L261-Merge",.12f,draws=>draws.Any(d=>d.key=="ORC_Merge_Left" && d.x==6 && d.y==8));
            while(frame.MoveNext())yield return null;
            game.pendingCheckpoint=before;
            var load=recorder.Load(261);
            while(load.MoveNext())yield return null;
            frame=recorder.Record(play,step=>step.created.Any(p=>p.x==5 && p.y==9 && p.power==7)?(float?)0:null,
                "L261-SecondOrb",.15f,draws=>draws.Any(d=>d.atlas==19 && d.x==5 && d.y==9));
            while(frame.MoveNext())yield return null;
            game.pendingCheckpoint=before;
            load=recorder.Load(261);
            while(load.MoveNext())yield return null;
            frame=recorder.Record(play,step=>
            {
                var conversion=step.playbackTracks?.FirstOrDefault(track=>track.step.powerPlan?.kind==8);
                return conversion==null?(float?)null:BoardPlayback.TrackTime(conversion,conversion.step.powerPlan.primary-.04f);
            },"L261-Converted",0,draws=>draws.Count(d=>d.bank=="originalPower" && (d.atlas==9 || d.atlas==10))>=12);
            while(frame.MoveNext())yield return null;
            report.status="PASS";
            File.WriteAllText(Path.Combine(ScreenshotFolder,"OrbRocketFrames.json"),JsonUtility.ToJson(report,true));
            Debug.Log("ORB_ROCKET_261_GAMEPLAY_OK");
        }

        static IEnumerator LinenSproutParityScreens()
        {
            GameLocale.Select(0);
            var game = new GameObject("Linen Sprout source interactions").AddComponent<GameplayScreen>();
            game.uiAssets = ChapterThreeAssets().gameplay;
            game.initialLevel = 264;
            game.showLevelIntro = false;
            game.ReviewInputBlocked = true;
            game.HintsEnabled = false;
            var report = new EffectFrameReport { renderer=nameof(GameplayScreen), width=CaptureWidth, height=CaptureHeight };
            var recorder = new ChapterFourEffectRecorder(game, report);
            while (!game.Ready || game.Busy || Screen.width!=CaptureWidth || Screen.height!=CaptureHeight) yield return null;
            var swap = RecordedSwap(game.Model,3,5,3,4);
            var contact = recorder.Record(() => Require(game.ReviewReplayMove(swap,out string reason),reason),
                step => step.damage.Find(d=>d.family=="mummy" && d.beforeHP==3 && d.x==2 && d.y==3)?.time,
                "L264-Adjacent",.14f,draws=>draws.Any(d=>d.key=="mummy_band"));
            while (contact.MoveNext()) yield return null;
            var load = recorder.Load(291);
            while (load.MoveNext()) yield return null;
            Require(game.Model.InjectReviewPower(5,8,21),"Recreate the source player's opening Bomb.");
            swap = RecordedSwap(game.Model,5,8,5,7);
            var wave = recorder.Record(() => Require(game.ReviewReplayMove(swap,out string reason),reason),
                step => step.kind=="reelDischarge" ? step.damage.Find(d=>d.family=="mummy" && d.x==3 && d.y==8)?.time : null,
                "L291-FirstRefill",-.10f,draws=>draws.Count(d=>d.key=="mummy_3" && d.x==3)==5,
                ("L291-ReelContact",.14f,draws=>draws.Count(d=>d.key=="mummy_2" && d.x==3)==2 &&
                    draws.Any(d=>d.key=="mummy_band")));
            while (wave.MoveNext()) yield return null;
            report.status="PASS";
            File.WriteAllText(Path.Combine(ScreenshotFolder,"SproutParityFrames.json"),JsonUtility.ToJson(report,true));
            Debug.Log("CHAPTER6_SPROUT_PARITY_FRAMES_OK");
        }

        static IEnumerator LinenSproutScreens()
        {
            GameLocale.Select(0);
            Application.runInBackground=true;
            var game = new GameObject("Linen Sprout review").AddComponent<GameplayScreen>();
            game.uiAssets=ChapterThreeAssets().gameplay;
            game.initialLevel=261;
            game.showLevelIntro=false;
            game.ReviewInputBlocked=true;
            game.HintsEnabled=false;
            game.SharedToolInventory=new BoosterInventory { hammer=3 };
            var report = new EffectFrameReport { renderer=nameof(GameplayScreen),width=CaptureWidth,height=CaptureHeight };
            var recorder=new ChapterFourEffectRecorder(game,report);
            while (!game.Ready || game.Busy || Screen.width!=CaptureWidth || Screen.height!=CaptureHeight) yield return null;
            int id=game.Model.Pieces.Values.Where(p=>p.family=="mummy").OrderBy(p=>p.y).ThenBy(p=>p.x).First().id;
            for (int stage=3;stage>=1;stage--)
            {
                var sprout=game.Model.Pieces.Values.Single(p=>p.id==id);
                Require(sprout.hp==stage,"Unexpected Linen Sprout stage");
                var still=recorder.Still($"Sprout-{stage}",draws=>draws.Any(d=>d.key=="mummy_"+stage && d.pieceId==id));
                while(still.MoveNext())yield return null;
                var hit=recorder.Record(()=>recorder.Tool(BoosterKind.Hammer,sprout),
                    step=>step.damage.Find(d=>d.id==id && d.beforeHP==stage)?.time,
                    $"Sprout-Unwrap-{stage}",.14f,draws=>draws.Any(d=>d.key=="mummy_band") &&
                        (stage!=1 || draws.Any(d=>d.key=="mummy_free")));
                while(hit.MoveNext())yield return null;
            }
            Require(game.Model.Pieces.Values.All(p=>p.id!=id) && game.Model.Goals["mummy"]==39,"Exactly one collected sprout");
            report.status="PASS";
            File.WriteAllText(Path.Combine(ScreenshotFolder,"Effects.json"),JsonUtility.ToJson(report,true));
            Debug.Log("CHAPTER6_LINEN_SPROUT_OK");
        }
    }
}
#endif
