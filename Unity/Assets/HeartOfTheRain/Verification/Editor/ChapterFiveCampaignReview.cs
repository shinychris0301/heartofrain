#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using HeartOfTheRain.App.Celebrations;
using HeartOfTheRain.App.Journey;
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
        [InitializeOnLoadMethod]
        static void ResumeChapterFiveOpenings()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable("HOTR_CHAPTER5_OPENINGS") == "1")
                capture = CampaignOpeningScreens(201, 5);
        }

        public static void CaptureChapterFive()
        {
            capture = CampaignOpeningScreens(201, 5);
            CaptureOpenings();
        }

        static void CheckChapterFiveVaultScreen(GameplayScreen game, LevelData level)
        {
            var presentation = ArtField<BoardPresentation>(game, "presentation");
            var frame = presentation.Sample(null, game.Model.Snapshot(), game.VerificationPlaybackClock,
                game.VerificationPlaybackClock);
            foreach (var actor in game.Model.Pieces.Values.Where(p => p.family == "referencevault" && p.IsAnchor))
            {
                var vault = level.VaultAt(actor.x, actor.y);
                var bank = ArtField<M46AtlasBank>(game, "bank");
                var bodies = frame.Where(p => p.key == "referenceVault416" && p.pieceId == actor.id && p.order == 10);
                var bounds = new Bounds();
                bool first = true;
                foreach (var body in bodies)
                {
                    var size = bank.Get(body).bounds.size;
                    var panel = new Bounds(new Vector3(body.x, body.y), new Vector3(Mathf.Abs(body.sx) * size.x,
                        Mathf.Abs(body.sy) * size.y));
                    if (first) bounds = panel;
                    else bounds.Encapsulate(panel);
                    first = false;
                }
                Require(!first && Mathf.Abs(bounds.center.x - (actor.x + (vault.width - 1) * .5f)) < .002f &&
                    Mathf.Abs(bounds.center.y - (actor.y + (vault.height - 1) * .5f)) < .002f &&
                    Mathf.Abs(bounds.size.x - vault.width) < .002f && Mathf.Abs(bounds.size.y - vault.height) < .002f,
                    $"Level {level.globalLevel} vault does not cover its own footprint");
                Require(!frame.Any(p => p.key == "spiketrap" && p.x >= actor.x && p.x < actor.x+vault.width &&
                    p.y >= actor.y && p.y < actor.y+vault.height), "A closed vault exposed a trap plate");
                Debug.Log($"CHAPTER5_VAULT_SCREEN {level.globalLevel} ({actor.x},{actor.y}) {vault.width}x{vault.height}");
            }
        }

        public static void VerifyChapterFive()
        {
            var assets = ChapterThreeAssets();
            var catalog = assets.gameplay.boards.levels;
            var failures = RuStoreReleasePreflight.CampaignDimensionBlockers();
            foreach (int n in Enumerable.Range(201, 50))
            {
                try
                {
                    var level = JsonUtility.FromJson<LevelData>(catalog[n - 1].text);
                    Require(VersionedLevel117.MatchesNumber(level,n) && level.IsChapterFive, "Catalog identity mismatch");
                    foreach (var goal in level.goals)
                        Require(assets.gameplay.Get(GameplayHUD.GoalSprite(goal.family)), "Missing art for " + goal.family);
                    var seeds = new[] {level.tileSeed}.Concat(level.retryOpeningSeeds).ToArray();
                    Require(seeds.Length == 3 && seeds.Distinct().Count() == 3, "Missing retry seeds");
                    foreach (var seed in seeds)
                    {
                        var board = new BoardModel(level, (uint)seed);
                        board.ValidateCampaignOpening();
                        CheckChapterFourCheckpoint(board);
                        var power = board.Pieces.Values.FirstOrDefault(board.CanActivatePower);
                        var pair = board.LegalSwaps().FirstOrDefault();
                        var move = power != null ? board.Tap(power.x,power.y) : pair == null ? null :
                            board.Swap(pair[0].x,pair[0].y,pair[1].x,pair[1].y);
                        Require(move != null && move.accepted && board.Moves == level.movesProposal-1, "First move or debit failed");
                        CheckChapterFourCheckpoint(board);
                    }
                    Debug.Log($"CHAPTER5_MODEL_OK {n} cells={level.activeCells.Length} seeds=3");
                }
                catch (Exception error)
                {
                    failures.Add(n + " " + error.Message);
                    Debug.LogError($"CHAPTER5_MODEL_FAILURE {n} {error}");
                }
            }
            var frost = new BoardModel(JsonUtility.FromJson<LevelData>(catalog[237].text));
            Require(frost.Tap(1,0).accepted && frost.Goals["frosttrellis"]==0 &&
                frost.Pieces.Values.All(p=>p.family!="frosttrellis"), "The four opening Rockets on level 238 must break all 46 panes");
            ChapterFiveGardenVerification.Run();
            CheckGardenTeachingMoves(catalog);
            CheckChapterFiveSettlement(catalog.Length);
            Require(failures.Count == 0, string.Join("\n", failures));
            Debug.Log("CHAPTER5_VERIFIED 50 levels");
        }

        static void CheckGardenTeachingMoves(TextAsset[] catalog)
        {
            foreach (int number in new[] {231,235})
            {
                var level = JsonUtility.FromJson<LevelData>(catalog[number-1].text);
                foreach (int seed in new[] {level.tileSeed}.Concat(level.retryOpeningSeeds))
                {
                    var board = new BoardModel(level,(uint)seed);
                    var initial = JsonUtility.ToJson(board.Snapshot());
                    Require(board.TryPlaceStartingPowers(new[]{4,21},out _) &&
                        JsonUtility.ToJson(board.Snapshot())==initial, "Starting powers displaced teaching cells");
                    if (number == 235)
                    {
                        var raise = board.Swap(2,5,1,5);
                        Require(raise.accepted && board.FlatTraps.Count==27 && board.Goals["spiketrap"]==36,
                            "The first teaching Rocket should raise nine Briar Plates");
                    }
                    else
                    {
                        var catchPower = board.Swap(5,6,5,5);
                        Require(catchPower.accepted && board.At(4,4)?.power>=0 && board.Goals["bloom"]==29,
                            "The square should create a power and the lower Snap Bloom should capture it");
                        board = BoardModel.FromCheckpoint(level,board.Checkpoint());
                        var release = board.Swap(7,5,7,4);
                        Require(release.accepted && release.steps.SelectMany(s=>s.removed)
                            .Any(r=>r.piece.family=="bloom" && r.piece.power>=0), "Second teaching swipe must release the power");
                    }
                    Require(board.Checkpoint().deferredStartingPowers==null, "Starting powers still pending after the lesson");
                    CheckChapterFourCheckpoint(board);
                }
            }
            Debug.Log("CHAPTER5_TUTORIALS_OK six seeded trials with starting powers");
        }

        static void CheckChapterFiveSettlement(int available)
        {
            Require(CampaignFrontier.DisplayLevel(200,200,available)==201 && !CampaignFrontier.IsBeyondAvailable(201,200,available) &&
                CampaignFrontier.IsBeyondAvailable(available+1,available,available), "Incorrect chapter frontier");
            var art = CelebrationAssets.Load().Chapter(5);
            var journey = AssetDatabase.LoadAssetAtPath<JourneyAssets>("Assets/HeartOfTheRain/App/Journey/JourneyAssets.asset");
            Require(ChapterCelebrationPlayer.Available(5) && art.restoration==journey.home.chapterFiveBackground &&
                art.hook==journey.home.chapterSixBackground && journey.Find("Chapter006")==art.hook, "Chapter 5 finale art mismatch");
            var save = PlayerProfile.New(new int[4]);
            save.completed = 249;
            save.currentLevel = 250;
            var profile = new ProfileService(new MemoryProfileRepository(save));
            for (int chapter = 1; chapter < 5; chapter++)
            {
                profile.OpenChapterChest(chapter);
                profile.AcknowledgeChapterChest(chapter);
            }
            string attempt = Guid.NewGuid().ToString("N");
            profile.Reserve(attempt,250,"chapter-five-settlement",new int[4],0,1);
            profile.CommitStart(attempt);
            Require(profile.Win(attempt).firstClear && profile.Read().completed == 250, "Level 250 did not settle");
            var earned = profile.Read();
            Require(ProfileService.NextChapterChest(earned)==5, "Chapter 5 chest missing");
            profile.OpenChapterChest(5);
            profile.OpenChapterChest(5);
            profile.AcknowledgeChapterChest(5);
            var paid = profile.Read();
            Require(paid.coins==earned.coins+1000 && paid.starting.Zip(earned.starting,(a,b)=>a-b).All(d=>d==3) &&
                paid.tools.Zip(earned.tools,(a,b)=>a-b).All(d=>d==3) && ProfileService.NextChapterChest(paid)==0,
                "Chapter 5 chest must be paid once");
            Debug.Log("CHAPTER5_SETTLEMENT_OK 200->201 250->Home chapter chest");
        }
    }
}
#endif
