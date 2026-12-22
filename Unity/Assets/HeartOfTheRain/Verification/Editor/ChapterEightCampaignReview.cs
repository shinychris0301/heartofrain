#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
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
        const string EightOpeningFlag = "HOTR_CHAPTER8_OPENINGS";

        [InitializeOnLoadMethod]
        static void ResumeChapterEightOpenings()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(EightOpeningFlag) == "1")
                capture = ChapterEightScreens();
        }

        public static void CaptureChapterEight()
        {
            Environment.SetEnvironmentVariable(EightOpeningFlag, "1");
            capture = ChapterEightScreens();
            CaptureOpenings();
        }

        static IEnumerator ChapterEightScreens() => CampaignOpeningScreens(351, 8);

        public static void VerifyChapterEight()
        {
            var blockers = RuStoreReleasePreflight.CampaignDimensionBlockers();
            Require(blockers.Count == 0, string.Join("\n", blockers));
            ChapterEightObstacleReview.Run();

            var assets = ChapterThreeAssets();
            var catalog = assets.gameplay.boards.levels;
            ChapterEightObstacleReview.VerifyProductionVaults(catalog);
            ChapterEightObstacleReview.VerifyProductionCartSpill(JsonUtility.FromJson<LevelData>(catalog[362].text));
            string snapshots = Path.Combine(ScreenshotFolder, "Snapshots");
            Directory.CreateDirectory(snapshots);
            foreach (int number in Enumerable.Range(351, 50))
            {
                var level = JsonUtility.FromJson<LevelData>(catalog[number - 1].text);
                Require(level.IsChapterEight && VersionedLevel117.MatchesNumber(level, number), $"Level {number} binding");
                Require(level.activeColors.SequenceEqual(new[] { 1, 2, 4, 5 }), $"Level {number} regular colors");
                var seeds = new[] { level.tileSeed }.Concat(level.retryOpeningSeeds ?? Array.Empty<int>()).ToArray();
                Require(seeds.Length == 3 && seeds.Distinct().Count() == 3, $"Level {number} retry seeds");
                foreach (int seed in seeds)
                {
                    var board = new BoardModel(level, (uint)seed);
                    board.ValidateCampaignOpening();
                    if (seed == level.tileSeed)
                        File.WriteAllText(Path.Combine(snapshots, $"Level{number}.json"), JsonUtility.ToJson(board.Snapshot()));
                    CheckChapterFourCheckpoint(board);
                    var turn = PlayFirstChapterEightInput(board);
                    Require(turn != null && turn.accepted && board.Moves == level.movesProposal - 1 &&
                        board.Status != "Engine fault" && board.Status != "Resolution limit", $"Level {number} first move, seed {seed}");
                    CheckChapterFourCheckpoint(board);
                }
                CheckChapterEightLegacyResume(assets.gameplay.boards, number, "HOTR_LegacyLevelsChapterEight");
                CheckChapterEightLegacyResume(assets.gameplay.boards, number, "HOTR_LegacyLevelsChapterEightCounts");
                CheckChapterEightLegacyResume(assets.gameplay.boards, number, "HOTR_LegacyLevelsChapterEightLayouts");
                Debug.Log($"CHAPTER8_MODEL_OK {number} cells={level.activeCells.Length} seeds=3 sha256={ProfileJson.Hash(catalog[number-1].text)}");
            }
            CheckChapterEightUnknownConfig(assets.gameplay.boards);

            var introduction = JsonUtility.FromJson<LevelData>(catalog[350].text);
            var card = ObstacleIntroductionRules.Plan(introduction, 350, false, false)
                .Single(c => c.Family == "stormbell");
            Require(assets.gameplay.Get(card.ArtKey) && assets.gameplay.Get(GameplayHUD.GoalSprite("stormbell")),
                "The production Storm Bell introduction and goal require their sprites.");
            CheckChapterEightSettlement(catalog.Length);
            Debug.Log("CHAPTER8_VERIFIED 50 levels, 150 openings and first inputs, 150 archived checkpoint restores, Chapter 8 unlock and one-time settlement.");
        }

        static TurnResult PlayFirstChapterEightInput(BoardModel board)
        {
            var power = board.Pieces.Values.FirstOrDefault(board.CanActivatePower);
            if (power != null) return board.Tap(power.x, power.y);
            var pair = board.LegalSwaps().FirstOrDefault();
            return pair == null ? null : board.Swap(pair[0].x, pair[0].y, pair[1].x, pair[1].y);
        }

        static void CheckChapterEightLegacyResume(M46Assets assets, int number, string folder)
        {
            string path = $"{folder}/C08_L{number:D3}";
            var archived = Resources.Load<TextAsset>(path);
            Require(archived, $"Missing saved configuration {path}");
            string hash = ProfileJson.Hash(archived.text);
            var original = JsonUtility.FromJson<LevelData>(archived.text);
            var resolved = VersionedLevel117.ResolveLocalContinue(assets, number, hash);
            Require(JsonUtility.ToJson(resolved) == JsonUtility.ToJson(original) &&
                VersionedLevel117.ResolveGraphics(assets, number, hash) == null,
                $"Saved configuration {path} must retain its definition and generated graphics");

            var previous = new BoardModel(original, (uint)original.tileSeed);
            var turn = PlayFirstChapterEightInput(previous);
            Require(turn != null && turn.accepted, $"Saved configuration {path} first input");
            string checkpoint = JsonUtility.ToJson(previous.Checkpoint());
            var restored = BoardModel.FromCheckpoint(resolved, JsonUtility.FromJson<BoardCheckpoint>(checkpoint));
            Require(JsonUtility.ToJson(restored.Checkpoint()) == checkpoint,
                $"Saved configuration {path} checkpoint changed on local Continue");
        }

        static void CheckChapterEightUnknownConfig(M46Assets assets)
        {
            var anotherLevel = Resources.Load<TextAsset>("HOTR_LegacyLevelsChapterEightCounts/C08_L352");
            Require(anotherLevel, "Missing neighboring archived configuration");
            foreach (string config in new[] { new string('0', 64), ProfileJson.Hash(anotherLevel.text) })
            {
                RejectUnavailableChapterEightConfig(() => VersionedLevel117.ResolveLocalContinue(assets, 351, config));
                RejectUnavailableChapterEightConfig(() => VersionedLevel117.ResolveGraphics(assets, 351, config));
            }
        }

        static void RejectUnavailableChapterEightConfig(Action resolve)
        {
            try
            {
                resolve();
            }
            catch (InvalidOperationException)
            {
                return;
            }
            throw new InvalidOperationException("Chapter 8 accepted an unavailable saved configuration");
        }

        [Serializable]
        sealed class ChapterEightTrial
        {
            public int level, budget, movesUsed;
            public uint seed;
            public string status, error, definitionSHA256;
        }

        [Serializable]
        sealed class ChapterEightTrials
        {
            public ChapterEightTrial[] trials;
        }

        public static void SampleChapterEight()
        {
            var catalog = ChapterThreeAssets().gameplay.boards.levels;
            string requested = Environment.GetEnvironmentVariable("HOTR_CHAPTER8_LEVELS");
            var numbers = string.IsNullOrEmpty(requested) ? Enumerable.Range(351, 50).ToArray() :
                requested.Split(',').Select(int.Parse).ToArray();
            var levels = numbers.Select(n => JsonUtility.FromJson<LevelData>(catalog[n - 1].text)).ToArray();
            var hashes = numbers.ToDictionary(n => n, n => ProfileJson.Hash(catalog[n - 1].text));
            var cases = (from level in levels
                         from attempt in Enumerable.Range(1, 8)
                         let id = $"c080000000000000{level.globalLevel:D8}{attempt:D8}"
                         select (level, seed: ProfileService.AttemptSeed(id))).ToArray();
            var results = new ChapterEightTrial[cases.Length];
            Parallel.For(0, cases.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, index =>
            {
                var (level, seed) = cases[index];
                var row = new ChapterEightTrial { level = level.globalLevel, budget = level.movesProposal,
                    seed = seed, definitionSHA256 = hashes[level.globalLevel] };
                try
                {
                    int moves = CampaignPlayerReview400.SampleDraftClear(level, seed);
                    row.movesUsed = moves > 0 ? moves : row.budget;
                    row.status = moves > 0 ? "Won" : "Out of moves";
                }
                catch (Exception error)
                {
                    row.status = "Fault";
                    row.error = error.ToString();
                }
                results[index] = row;
            });
            File.WriteAllText(Path.Combine(ScreenshotFolder, "ForwardPlayer.json"),
                JsonUtility.ToJson(new ChapterEightTrials { trials = results }, true));
            int wins = results.Count(row => row.status == "Won"), faults = results.Count(row => row.status == "Fault");
            Debug.Log($"CHAPTER8_FORWARD {results.Length} attempts, {wins} wins, {faults} faults.");
            Require(faults == 0, "One or more forward-only attempts failed in the model.");
        }

        static void CheckChapterEightSettlement(int available)
        {
            Require(CampaignFrontier.DisplayLevel(350, 350, available) == 351 &&
                !CampaignFrontier.IsBeyondAvailable(351, 350, available) &&
                CampaignFrontier.DisplayLevel(400, 400, available) == 401 &&
                CampaignFrontier.IsBeyondAvailable(401, 400, available), "Chapter 8 unlock and Chapter 9 frontier");
            var art = CelebrationAssets.Load().Chapter(8);
            var journey = AssetDatabase.LoadAssetAtPath<JourneyAssets>("Assets/HeartOfTheRain/App/Journey/JourneyAssets.asset");
            Require(ChapterCelebrationPlayer.Available(8) && art.restoration == journey.Find("Chapter008") &&
                art.hook == journey.Find("Chapter009"), "Chapter 8 finale and Chapter 9 frontier artwork");

            var oldSave = PlayerProfile.New(new int[4]);
            oldSave.completed = oldSave.currentLevel = 350;
            var oldProfile = new ProfileService(new MemoryProfileRepository(oldSave));
            string opening = Guid.NewGuid().ToString("N");
            oldProfile.Reserve(opening, 351, "chapter-eight-opening", new int[4], 0, 1);
            oldProfile.CommitStart(opening);
            Require(oldProfile.Win(opening).firstClear && oldProfile.Read().currentLevel == 352,
                "A save retained at the former level cap can start and settle level 351.");

            var save = PlayerProfile.New(new int[4]);
            save.completed = 399;
            save.currentLevel = 400;
            var profile = new ProfileService(new MemoryProfileRepository(save));
            for (int chapter = 1; chapter < 8; chapter++)
            {
                profile.OpenChapterChest(chapter);
                profile.AcknowledgeChapterChest(chapter);
            }
            string final = Guid.NewGuid().ToString("N");
            profile.Reserve(final, 400, "chapter-eight-finale", new int[4], 0, 1);
            profile.CommitStart(final);
            Require(profile.Win(final).firstClear, "Level 400 first clear");
            var earned = profile.Read();
            Require(earned.completed == 400 && earned.currentLevel == 400 && earned.pendingChapterOpening == 9 &&
                ProfileService.NextChapterChest(earned) == 8, "Level 400 earned the Chapter 9 story and Chapter 8 chest.");
            profile.AcknowledgeChapterOpening(9);
            profile.OpenChapterChest(8);
            profile.OpenChapterChest(8);
            profile.AcknowledgeChapterChest(8);
            var paid = profile.Read();
            Require(paid.coins == earned.coins + 1000 && paid.starting.Zip(earned.starting, (a, b) => a - b).All(d => d == 3) &&
                paid.tools.Zip(earned.tools, (a, b) => a - b).All(d => d == 3) && ProfileService.NextChapterChest(paid) == 0,
                "Chapter 8 chest paid once.");
        }
    }
}
#endif
