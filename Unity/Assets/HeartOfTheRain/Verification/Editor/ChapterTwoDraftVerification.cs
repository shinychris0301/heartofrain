#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string DraftDirectory = "Verification/Campaign/Chapter2Draft";
        const string PreLevelAsset = "Assets/HeartOfTheRain/App/PreLevel/PreLevelAssets.asset";
        static string Root => Path.Combine(Path.GetDirectoryName(Application.dataPath), "..", DraftDirectory);

        [Serializable] sealed class Report
        {
            public string status = "FAIL_CHAPTER_TWO_DRAFT", error = "";
            public string scope = "Unity board-model replays and atlas bindings. No device play, rendered preview, or human difficulty estimate.";
            public List<LevelReport> levels = new List<LevelReport>();
        }

        [Serializable] sealed class LevelReport
        {
            public int level, columns, rows, activeCells, moveBudget, movesUsed, movesRemaining, legalOpeningSwaps;
            public int obstacleRoots, spritesChecked, rainwaterCellsAdded, eggFalls, eggsCleared, topEntryRefills;
            public int cartRolls, cartDeliveries, sealHits, openingCartDistance, openingCartCrates;
            public int openingCartEggs;
            public string difficulty, retryStyle;
            public Goal[] objectives;
            public int[] sampledClearMoves, randomPolicyClearMoves;
            public RetryReport[] retryOpenings;
            public string finalStatus;
            public ReplayMove alternateEggFall;
        }

        [Serializable] sealed class RetryReport
        {
            public int seed, changedTilePositions, legalSwaps, movesUsed, topEntryRefills;
            public bool firstMatchCanReachGoalOrCreatePower;
            public string finalStatus;
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        static LevelData[] ReadDrafts()
        {
            var files = Directory.GetFiles(Root, "C02_L*.json").OrderBy(path => path, StringComparer.Ordinal).ToArray();
            Require(files.Length >= 1 && files.Length <= 50, "Expected one to fifty Chapter 2 drafts.");
            var levels = new LevelData[files.Length];
            for (int i = 0; i < files.Length; i++)
            {
                int number = 51 + i;
                var level = JsonUtility.FromJson<LevelData>(File.ReadAllText(files[i]));
                string expectedId = $"C02_L{number:D3}";
                Require(level != null && level.globalLevel == number && level.id == expectedId &&
                    Path.GetFileNameWithoutExtension(files[i]) == expectedId, $"Expected ordered definition {expectedId}.");
                levels[i] = level;
            }
            return levels;
        }

        static void CheckCells(Cell[] cells, LevelData level, string field)
        {
            Require(cells != null && cells.All(cell => cell != null && cell.x >= 0 && cell.x < level.columns &&
                cell.y >= 0 && cell.y < level.rows) && cells.Select(cell => (cell.x, cell.y)).Distinct().Count() == cells.Length,
                $"Level {level.globalLevel} has invalid or duplicate cells in {field}.");
        }

        static BoardModel Opening(LevelData level)
        {
            Require((level.columns == 8 || level.columns == 9) && level.rows >= 9 && level.rows <= 11 && level.tileSeed > 0,
                $"Level {level.globalLevel} requires eight or nine columns, nine to eleven rows, and a positive seed.");
            Require(new[] { "tutorial", "standard", "hard", "expert" }.Contains(level.difficulty) &&
                new[] { "fixed", "recolored", "anchored", "varied", "shuffled" }.Contains(level.retryOpeningStyle),
                $"Level {level.globalLevel} requires an authored difficulty and retry policy.");
            if (level.retryOpeningStyle == "anchored")
            {
                CheckCells(level.retryPinnedTiles, level, nameof(level.retryPinnedTiles));
                Require(level.retryPinnedTiles.Length >= 4 && level.retryPinnedTiles.All(cell =>
                    level.initialTiles.Any(tile => tile.x == cell.x && tile.y == cell.y)),
                    $"Level {level.globalLevel} has an invalid preserved match pattern.");
            }
            CheckCells(level.activeCells, level, nameof(level.activeCells));
            CheckCells(level.spawnPoints, level, nameof(level.spawnPoints));
            CheckCells(level.deliveryExits, level, nameof(level.deliveryExits));
            CheckCells(level.initialTiles, level, nameof(level.initialTiles));
            CheckCells(level.obstacles, level, nameof(level.obstacles));
            var top = level.activeCells.GroupBy(cell => cell.x).ToDictionary(column => column.Key, column => column.Max(cell => cell.y));
            Require(!level.refillBelowFixedObstacles && level.spawnPoints.Length == top.Count &&
                level.spawnPoints.Select(cell => cell.x).Distinct().Count() == top.Count &&
                level.spawnPoints.All(cell => top.TryGetValue(cell.x, out int row) && cell.y == row),
                $"Level {level.globalLevel}: each occupied column must refill from its own top edge.");
            var retiredFamilies = new[] { "gate", "moss", "pail" };
            Require(!level.obstacles.Select(piece => piece.family).Concat(level.goals.Select(goal => goal.family))
                .Any(family => retiredFamilies.Contains(family)),
                $"Level {level.globalLevel} still includes a retired obstacle or objective.");
            Require(level.tilePaletteVersion == 1 && level.activeColors != null &&
                level.activeColors.OrderBy(color => color).SequenceEqual(RegularTiles402.Allowed) &&
                level.initialTiles.All(tile => RegularTiles402.Contains(tile.color)),
                $"Level {level.globalLevel} must use the four approved regular tiles.");

            var board = new BoardModel(level, (uint)level.tileSeed);
            board.ValidateCampaignOpening();
            Require(level.initialTiles.All(tile => board.At(tile.x, tile.y)?.color == tile.color),
                $"Level {level.globalLevel} did not instantiate the authored tile colors.");
            Require(level.spawnPoints.Length > 0 &&
                level.spawnPoints.Concat(level.deliveryExits).All(cell => board.Inside(cell.x, cell.y)),
                $"Level {level.globalLevel} has no refill sources or has off-board spawns or exits.");
            return board;
        }

        static BoardStep[] CheckMillCartLesson(LevelData level, TurnResult turn)
        {
            var sweeps = turn.steps.SkipWhile(step => step.kind != "match").Skip(1)
                .TakeWhile(step => step.kind == "cartTravel").ToArray();
            int carts = level.goals.Single(goal => goal.family == "millcart").count;
            Require(turn.accepted && sweeps.Length == carts && sweeps.All(sweep =>
                sweep.motion.Count == 1 && sweep.motion[0].fromY == sweep.motion[0].toY &&
                sweep.after.goals.Single(goal => goal.family == "millcart").count == carts) &&
                sweeps.Select(sweep => sweep.motion[0].id).Distinct().Count() == carts,
                $"Level {level.globalLevel} must roll each guided cart horizontally before gravity.");
            if (level.millCartCrateSweep)
            {
                var sweep = sweeps.Single();
                float distance = sweep.motion[0].toX - sweep.motion[0].fromX;
                int expected = level.millCartSweepVersion == 1 ? level.columns - 1 : 5;
                Require((level.millCartSweepVersion == 1 ? distance == -expected : distance == expected) &&
                    sweep.removed.Count(removal => removal.piece.family == "crate") == expected,
                    $"The Level 51 opening cart must break {expected} crates in its authored direction.");
            }
            if (level.millCartEggSweep)
            {
                bool reference = level.chapterTwoReferenceVersion == 1;
                Require(reference ? sweeps.Length == 3 && sweeps.All(sweep =>
                    sweep.motion[0].toX - sweep.motion[0].fromX == 7 &&
                    sweep.removed.Count(removal => removal.piece.family == "egg") == 7) : sweeps.Length == 2 &&
                    sweeps.Select(sweep => Math.Sign(sweep.motion[0].toX - sweep.motion[0].fromX)).Distinct().Count() == 2 &&
                    sweeps.All(sweep => sweep.removed.Count(removal => removal.piece.family == "egg") == 3),
                    reference ? "The Level 52 opening must sweep all three carts rightward through seven eggs each." :
                    "The Level 52 carts must sweep through three eggs each in opposite directions.");
            }
            return sweeps;
        }

        static int CheckRefill(BoardModel board, BoardStep step, IReadOnlyDictionary<int, int> top)
        {
            var previous = step.before.pieces.Select(piece => piece.id).ToHashSet();
            var births = step.after.pieces.Where(piece => (piece.family == "gem" || board.Level.referenceEggReserve > 0 && piece.family == "egg") && !previous.Contains(piece.id))
                .ToDictionary(piece => piece.id);
            var spawns = step.motion.Where(motion => motion.spawned).ToArray();
            Require(spawns.Length == births.Count && spawns.Select(motion => motion.id).Distinct().Count() == births.Count,
                $"Level {board.Level.globalLevel} created a tile without exactly one refill motion.");
            var fixedCells = step.before.pieces.Where(piece => !piece.FallsIn(board.Level) &&
                !(board.Level.chapterTwoReferenceVersion == 1 && piece.family == "violet"))
                .Select(piece => (piece.x, piece.y)).ToHashSet();
            foreach (var motion in spawns)
            {
                Require(births.TryGetValue(motion.id, out var tile) && (tile.family == "gem" ? RegularTiles402.Contains(tile.color) : tile.family == "egg" && board.Level.chapterTwoReferenceVersion == 1 && board.Level.referenceEggReserve > 0 && tile.hp == 1) &&
                    motion.fromX == motion.toX && motion.toX == tile.x && motion.toY == tile.y &&
                    top.TryGetValue(tile.x, out int row) && tile.y <= row && motion.fromY > row &&
                    Enumerable.Range(tile.y, row - tile.y + 1).All(y => (board.Level.chapterTwoReferenceVersion == 1 || board.Inside(tile.x, y)) && !fixedCells.Contains((tile.x, y))),
                    $"Level {board.Level.globalLevel} spawned a tile away from its authored column entrance.");
            }
            return spawns.Length;
        }

        static RetryReport[] VerifyRetryOpenings(LevelData level, IReadOnlyDictionary<int, int> top)
        {
            Require(level.retryOpeningSeeds?.Length == 2, $"Level {level.globalLevel} requires two retry openings.");
            var authored = Opening(level);
            var firstTiles = authored.Snapshot().pieces.Where(piece => piece.family == "gem").ToArray();
            var obstacles = authored.Snapshot().pieces.Where(piece => piece.family != "gem").Select(piece => JsonUtility.ToJson(piece)).ToArray();
            var seenColors = new HashSet<string> { string.Join(",", firstTiles.Select(piece => piece.color)) };
            var firstSwaps = authored.LegalSwaps().Select(swap => (swap[0].x, swap[0].y, swap[1].x, swap[1].y)).ToHashSet();
            var result = new List<RetryReport>();
            foreach (int seed in level.retryOpeningSeeds)
            {
                var retry = new BoardModel(level, (uint)seed);
                retry.ValidateCampaignOpening();
                var pieces = retry.Snapshot().pieces;
                var tiles = pieces.Where(piece => piece.family == "gem").ToArray();
                Require(retry.Moves == authored.Moves && retry.Active.SetEquals(authored.Active) &&
                    retry.Spawns.SetEquals(authored.Spawns) && retry.CoveredFloor.SetEquals(authored.CoveredFloor) &&
                    retry.Goals.OrderBy(goal => goal.Key).SequenceEqual(authored.Goals.OrderBy(goal => goal.Key)) &&
                    pieces.Where(piece => piece.family != "gem").Select(piece => JsonUtility.ToJson(piece)).SequenceEqual(obstacles),
                    $"Level {level.globalLevel} seed {seed} changed level structure on retry.");
                bool sameCounts = tiles.Select(piece => piece.color).OrderBy(color => color)
                    .SequenceEqual(firstTiles.Select(piece => piece.color).OrderBy(color => color));
                string style = level.retryOpeningStyle;
                Require(tiles.Select(piece => (piece.x, piece.y)).SequenceEqual(firstTiles.Select(piece => (piece.x, piece.y))) &&
                    tiles.Select(piece => piece.color).Distinct().Count() == 4 &&
                    (style == "fixed" || seenColors.Add(string.Join(",", tiles.Select(piece => piece.color)))) &&
                    (style != "shuffled" || sameCounts) && (style != "varied" && style != "anchored" || !sameCounts),
                    $"Level {level.globalLevel} seed {seed} does not satisfy its tile generation policy.");

                var checkpoint = retry.Checkpoint();
                string expected = JsonUtility.ToJson(checkpoint);
                Require(JsonUtility.ToJson(new BoardModel(level, (uint)seed).Checkpoint()) == expected &&
                    JsonUtility.ToJson(BoardModel.FromCheckpoint(level, checkpoint).Checkpoint()) == expected,
                    $"Level {level.globalLevel} seed {seed} does not reproduce its opening or RNG state.");
                var swaps = retry.LegalSwaps();
                var retrySwaps = swaps.Select(swap => (swap[0].x, swap[0].y, swap[1].x, swap[1].y)).ToHashSet();
                if (style == "recolored")
                    Require(retrySwaps.SetEquals(firstSwaps), $"Level {level.globalLevel} lost its match pattern after recoloring.");
                if (style == "anchored")
                {
                    var anchors = level.retryPinnedTiles.Select(cell => (cell.x, cell.y)).ToHashSet();
                    Require(anchors.All(cell => retry.At(cell.x, cell.y)?.color == authored.At(cell.x, cell.y)?.color) &&
                        firstSwaps.Any(swap => anchors.Contains((swap.Item1, swap.Item2)) && anchors.Contains((swap.Item3, swap.Item4)) &&
                            retrySwaps.Contains(swap)), $"Level {level.globalLevel} lost its protected opening move.");
                }
                var row = new RetryReport
                {
                    seed = seed,
                    changedTilePositions = tiles.Where((piece, index) => piece.color != firstTiles[index].color).Count(),
                    legalSwaps = swaps.Count,
                    firstMatchCanReachGoalOrCreatePower = swaps.Any(swap =>
                    {
                        var trial = new BoardModel(level, (uint)seed);
                        var turn = trial.Swap(swap[0].x, swap[0].y, swap[1].x, swap[1].y);
                        if (level.MillCartSweepCourse && level.millCartOpeningSwap?.Length == 2)
                        {
                            CheckMillCartLesson(level, turn);
                            return true;
                        }
                        var match = turn.steps.FirstOrDefault(step => step.kind == "match");
                        return match != null && (match.damage.Count > 0 || match.floorChanges.Count > 0 ||
                            match.created.Any(piece => piece.family == "power"));
                    })
                };
                Require((style == "fixed" ? row.changedTilePositions == 0 : row.changedTilePositions >= 6) && row.legalSwaps > 0 &&
                    row.firstMatchCanReachGoalOrCreatePower, $"Level {level.globalLevel} seed {seed} lacks a useful retry opening.");

                var replay = CampaignPlayerReview400.RecordDraftReplay(level, seed, allowLoss: true);
                foreach (var action in replay.actions)
                {
                    Require(CampaignReplayRules.Apply(retry, action, out var turn, out string error),
                        $"Level {level.globalLevel} seed {seed}: {error}");
                    foreach (var step in turn.steps) row.topEntryRefills += CheckRefill(retry, step, top);
                }
                Require(retry.Status == replay.expectedStatus && row.topEntryRefills > 0,
                    $"Level {level.globalLevel} seed {seed} did not replay the retry through refill.");
                row.movesUsed = replay.actions.Length;
                row.finalStatus = retry.Status;
                result.Add(row);
            }
            return result.ToArray();
        }

        static void CheckSprites(BoardModel board, M46AtlasBank atlas, HashSet<string> inspected)
        {
            foreach (var piece in board.Pieces.Values.Where(piece => piece.IsAnchor && piece.family != "power"))
            {
                if (piece.family == "violet" && ConnectedGrassBed413.EnabledFor(board.Level))
                {
                    string resource = piece.hp > 1 && ConnectedGrassBed413.StartsWithFlowers(board.Level)
                        ? "HOTR_Flowers447/Flowers" : "HOTR_Grass413/Bed";
                    if (inspected.Add(resource)) Require(Resources.Load<Texture2D>(resource),
                        $"Level {board.Level.globalLevel} has no garden-bed artwork at {resource}.");
                    continue;
                }
                string key = BoardPresentation.BodyKey(piece);
                if (!inspected.Add(key)) continue;
                var sprite = atlas.Get(new DrawSprite { bank = "body", key = key });
                Require(sprite && sprite.texture && sprite.rect.width > 0 && sprite.rect.height > 0,
                    $"Level {board.Level.globalLevel} has no sprite for {key}.");
            }
        }

        static ReplayMove OpeningEggFall(LevelData level, HashSet<int> eggs)
        {
            var opening = new BoardModel(level, (uint)level.tileSeed);
            string before = CampaignReplayRules.Fingerprint(opening);
            foreach (var cells in opening.LegalSwaps())
            {
                var a = cells[0];
                var b = cells[1];
                var trial = new BoardModel(level, (uint)level.tileSeed);
                var turn = trial.Swap(a.x, a.y, b.x, b.y);
                if (!turn.accepted || !turn.steps.Any(step =>
                    step.motion.Any(motion => eggs.Contains(motion.id) && motion.toY < motion.fromY))) continue;
                trial.Validate();
                return new ReplayMove
                {
                    kind = "swap", ax = a.x, ay = a.y, bx = b.x, by = b.y, before = before,
                    after = CampaignReplayRules.Fingerprint(trial)
                };
            }
            return null;
        }

        static LevelReport Verify(LevelData level, CampaignReplay replay, M46AtlasBank atlas)
        {
            var board = Opening(level);
            CampaignValidation.ValidateReplayContract(replay, level);
            Require(replay.seed == level.tileSeed, $"Level {level.globalLevel} must clear on its authored seed.");

            var sprites = new HashSet<string>();
            CheckSprites(board, atlas, sprites);
            var top = level.spawnPoints.ToDictionary(cell => cell.x, cell => cell.y);
            int initialCoverage = board.CoveredFloor.Count;
            var eggs = board.Pieces.Values.Where(piece => piece.family == "egg").Select(piece => piece.id).ToHashSet();
            var result = new LevelReport
            {
                level = level.globalLevel, columns = level.columns, rows = level.rows, activeCells = board.Active.Count,
                moveBudget = board.Moves, legalOpeningSwaps = board.LegalSwaps().Count,
                obstacleRoots = level.obstacles.Length, objectives = level.goals,
                difficulty = level.difficulty, retryStyle = level.retryOpeningStyle
            };
            if (level.MillCartSweepCourse && level.millCartOpeningSwap?.Length == 2)
                Require(board.MillCartOpeningPending && result.legalOpeningSwaps == 1,
                    $"Level {level.globalLevel} must offer exactly one guided first move.");
            foreach (var action in replay.actions)
            {
                int moves = board.Moves;
                Require(CampaignReplayRules.Apply(board, action, out var turn, out string error), $"Level {level.globalLevel}: {error}");
                if (level.MillCartSweepCourse && level.millCartOpeningSwap?.Length == 2 && moves == result.moveBudget)
                {
                    var sweeps = CheckMillCartLesson(level, turn);
                    result.openingCartDistance = (int)sweeps.Sum(sweep => Math.Abs(sweep.motion[0].toX - sweep.motion[0].fromX));
                    result.openingCartCrates = sweeps.Sum(sweep => sweep.removed.Count(removal => removal.piece.family == "crate"));
                    result.openingCartEggs = sweeps.Sum(sweep => sweep.removed.Count(removal => removal.piece.family == "egg"));
                }
                board.Validate();
                Require(board.Moves == moves - 1, $"Level {level.globalLevel} charged an incorrect move count.");
                foreach (var step in turn.steps)
                {
                    result.topEntryRefills += CheckRefill(board, step, top);
                    if (step.kind == "cartTravel") result.cartRolls += step.motion.Count;
                    if (step.kind == "cartExit") result.cartDeliveries += step.removed.Count;
                    result.sealHits += step.damage.Count(hit => hit.family == "ironseal");
                    result.eggFalls += step.motion.Count(motion => eggs.Contains(motion.id) && motion.toY < motion.fromY);
                    foreach (var removal in step.removed.Where(entry => entry.piece.family == "egg"))
                    {
                        Require(removal.cause == "obstacle",
                            $"Level {level.globalLevel} cleared an egg outside normal obstacle damage.");
                        result.eggsCleared++;
                    }
                }
                CheckSprites(board, atlas, sprites);
            }
            Require(board.Status == "Won" && board.Goals.Values.All(count => count == 0),
                $"Level {level.globalLevel} did not clear every objective.");
            if (level.MillCartSweepCourse && level.millCartOpeningSwap?.Length == 2)
                Require(result.cartDeliveries == level.goals.Single(goal => goal.family == "millcart").count && !board.MillCartOpeningPending,
                    $"The Level {level.globalLevel} clear must collect every cart by gravity.");
            Require(result.topEntryRefills > 0, $"Level {level.globalLevel} did not exercise top-edge refill.");
            Require(result.eggsCleared == level.goals.Where(goal => goal.family == "egg").Sum(goal => goal.count),
                $"Level {level.globalLevel} did not clear the required eggs.");
            if (level.fallingEggs && eggs.Count > 0 && result.eggFalls == 0)
                result.alternateEggFall = OpeningEggFall(level, eggs);
            if (!level.soilMode && board.Goals.ContainsKey("floor"))
            {
                result.rainwaterCellsAdded = board.CoveredFloor.Count - initialCoverage;
                Require(result.rainwaterCellsAdded == level.goals.Single(goal => goal.family == "floor").count,
                    $"Level {level.globalLevel} did not cover all rainwater targets.");
            }
            result.movesUsed = replay.actions.Length;
            result.movesRemaining = board.Moves;
            result.spritesChecked = sprites.Count;
            result.finalStatus = board.Status;
            result.retryOpenings = VerifyRetryOpenings(level, top);
            // Include the three seed offsets used by the Chapter 1 player diagnostic.
            var sharedOffsets = new[] { 0, 7919, 15838 };
            result.sampledClearMoves = new[] { 1, 2, 3, 4, 7919, 15838 }
                .Select(offset => CampaignPlayerReview400.SampleDraftClear(level, (uint)level.tileSeed + (uint)offset)).ToArray();
            result.randomPolicyClearMoves = sharedOffsets
                .Select(offset => CampaignPlayerReview400.SampleDraftClear(level, (uint)level.tileSeed + (uint)offset, "random")).ToArray();
            return result;
        }

        public static void Record()
        {
            var levels = ReadDrafts();
            // Capture only after every draft passes its opening and unaided play.
            var runs = new List<CampaignReplay>();
            var errors = new List<string>();
            foreach (var level in levels)
            {
                try
                {
                    Opening(level);
                    runs.Add(CampaignPlayerReview400.RecordDraftReplay(level));
                }
                catch (Exception error)
                {
                    errors.Add($"Level {level.globalLevel}: {error.Message}");
                }
            }
            Require(errors.Count == 0, string.Join("\n", errors));
            var set = new CampaignReplaySet
            {
                milestone = "Golden Heart Chapter 2 drafts",
                scope = "Original Chapter 2 drafts. Authored-seed simulation, independent of the live campaign.",
                runs = runs.ToArray()
            };
            File.WriteAllText(Path.Combine(Root, "CheckedReplays.json"), JsonUtility.ToJson(set, true) + "\n");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        public static void Run()
        {
            var report = new Report();
            string output = Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_DRAFT_REPORT");
            if (!string.IsNullOrWhiteSpace(output))
            {
                output = Path.GetFullPath(output);
                Require(string.Equals(Path.GetPathRoot(output), @"E:\", StringComparison.OrdinalIgnoreCase),
                    "Draft verification reports must be saved on E:.");
            }
            try
            {
                var levels = ReadDrafts();
                var archive = JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(Root, "CheckedReplays.json")));
                Require(archive?.runs != null && archive.runs.All(replay => replay != null) &&
                    archive.runs.Select(replay => replay.level).OrderBy(number => number).SequenceEqual(levels.Select(level => level.globalLevel)),
                    "Each Chapter 2 draft needs exactly one checked replay.");

                var preLevel = AssetDatabase.LoadAssetAtPath<PreLevelAssets>(PreLevelAsset);
                var campaign = preLevel && preLevel.gameplay ? preLevel.gameplay.boards : null;
                Require(campaign && campaign.levels.Length == 50 && campaign.levels.Select((asset, index) =>
                    asset && asset.name == $"C01_L{index + 1:D3}").All(matches => matches),
                    "The live campaign should contain only the 50 approved Chapter 1 boards during draft review.");
                using (var atlas = new M46AtlasBank(campaign))
                    foreach (var level in levels)
                        report.levels.Add(Verify(level, archive.runs.Single(replay => replay.level == level.globalLevel), atlas));
                report.status = "PASS_CHAPTER_TWO_DRAFT";
            }
            catch (Exception error)
            {
                report.error = error.ToString();
            }

            if (!string.IsNullOrWhiteSpace(output))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                File.WriteAllText(output, JsonUtility.ToJson(report, true) + "\n");
            }
            if (report.error.Length > 0) Debug.LogError(report.error);
            else Debug.Log($"{report.status} ({report.levels.Count} drafts)");
            if (Application.isBatchMode) EditorApplication.Exit(report.error.Length == 0 ? 0 : 1);
        }
    }
}
#endif
