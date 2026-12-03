#if UNITY_EDITOR
using System;
using System.Linq;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
using Motion = HeartOfTheRain.M46.Motion;

namespace HeartOfTheRain.Verification
{
    public static class Level138TurtleRefillVerification
    {
        const int TurtleColumn = 1;
        const int TurtleRow = 7;

        public static void Run()
        {
            var assets = AssetDatabase.LoadAssetAtPath<GameplayUIAssets>(
                "Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
            Need(assets && assets.boards && assets.boards.levels.Length >= 138,
                "The production gameplay catalog is missing Level 138.");
            string definition = assets.boards.levels[137].text;
            var revised = JsonUtility.FromJson<LevelData>(definition);
            Need(revised.globalLevel == 138 && revised.UsesTurtleRoll,
                "The production slot must load the Level 138 Turtle board.");

            var topByColumn = revised.activeCells.GroupBy(cell => cell.x)
                .ToDictionary(column => column.Key, column => column.Max(cell => cell.y));
            Need(revised.spawnPoints.Length == topByColumn.Count &&
                revised.spawnPoints.Select(point => point.x).Distinct().Count() == topByColumn.Count &&
                revised.spawnPoints.All(point => topByColumn[point.x] == point.y),
                "Level 138 must have one refill entrance at the top of each playable column.");

            var archive = Resources.Load<TextAsset>("HOTR_LegacyLevels400/C03_L138");
            Need(archive, "The original Level 138 definition is unavailable for saved attempts.");
            string priorHash = ProfileJson.Hash(archive.text);
            var previous = VersionedLevel117.Resolve(assets.boards, 138, priorHash);
            var continued = VersionedLevel117.ResolveLocalContinue(assets.boards, 138, priorHash);
            Need(previous.spawnPoints.Length == 17 &&
                JsonUtility.ToJson(continued) == JsonUtility.ToJson(revised) &&
                VersionedLevel117.ResolveGraphics(assets.boards, 138, priorHash) == null,
                "The old hash must restore the exact definition and reuse the compatible local refill and graphics.");

            int fixtureCount = 0;
            foreach (int seed in new[] { revised.tileSeed }.Concat(revised.retryOpeningSeeds))
            {
                var opening = new BoardModel(revised, (uint)seed);
                var previousOpening = new BoardModel(previous, (uint)seed);
                opening.ValidateCampaignOpening();
                previousOpening.ValidateCampaignOpening();
                Need(opening.Active.SetEquals(previousOpening.Active) &&
                    JsonUtility.ToJson(opening.Checkpoint()) == JsonUtility.ToJson(previousOpening.Checkpoint()),
                    $"The refill correction changed the opening on seed {seed}.");

                var state = NearExit(opening, out int turtleId);
                var before = BoardModel.FromCheckpoint(previous, JsonUtility.FromJson<BoardCheckpoint>(state));
                var after = BoardModel.FromCheckpoint(continued, JsonUtility.FromJson<BoardCheckpoint>(state));
                Need(JsonUtility.ToJson(after.Checkpoint()) == state,
                    $"Seed {seed} changed the saved board before the player acted.");
                var initialTurn = ClearExit(before);
                var fixedTurn = ClearExit(after);
                var previousFalls = Falls(initialTurn);
                var revisedFalls = Falls(fixedTurn);
                Need(new[] { 2, 6 }.All(row => previousFalls.Any(motion =>
                        motion.spawned && motion.fromX == TurtleColumn && motion.fromY == row)),
                    $"Seed {seed} failed to reproduce the two interior refill sources.");
                Need(before.Goals["millcart"] == 1 && initialTurn.steps.All(step => step.kind != "cartExit"),
                    $"Seed {seed} failed to reproduce the Turtle remaining above the refill gaps.");
                Need(revisedFalls.Any(motion => motion.spawned) && revisedFalls.Where(motion => motion.spawned)
                        .All(motion => motion.fromY > topByColumn[(int)motion.fromX]),
                    $"Seed {seed} spawned a tile from inside the revised board.");
                Need(revisedFalls.Any(motion => motion.id == turtleId && motion.fromX == TurtleColumn &&
                        motion.fromY == TurtleRow && motion.toX == TurtleColumn && motion.toY == 0),
                    $"Seed {seed} did not let the Turtle fall through the two mask gaps.");
                VerifyPlayback(fixedTurn, revised, topByColumn, turtleId);

                var exits = fixedTurn.steps.Where(step => step.kind == "cartExit").ToArray();
                Need(exits.Length == 1 && exits[0].removed.Count(removal => removal.piece.id == turtleId) == 1 &&
                    exits[0].before.goals.Single(goal => goal.family == "millcart").count == 1 &&
                    exits[0].after.goals.Single(goal => goal.family == "millcart").count == 0 &&
                    after.Goals["millcart"] == 0 && after.Pieces.Values.All(piece => piece.id != turtleId),
                    $"Seed {seed} did not settle exactly one Turtle receipt.");
                string settled = JsonUtility.ToJson(after.Checkpoint());
                var restored = BoardModel.FromCheckpoint(revised, JsonUtility.FromJson<BoardCheckpoint>(settled));
                Need(JsonUtility.ToJson(restored.Checkpoint()) == settled && restored.Goals["millcart"] == 0,
                    $"Seed {seed} changed the settled Turtle receipt after serialization.");
                fixtureCount++;
            }
            Debug.Log($"PASS_LEVEL_138_TURTLE_REFILL fixtures={fixtureCount} topEntrances={topByColumn.Count} " +
                "interiorSourcesBefore=true interiorSourcesAfter=false turtleReceiptsPerFixture=1 restored=true");
        }

        static void VerifyPlayback(TurnResult turn, LevelData level,
            System.Collections.Generic.Dictionary<int, int> topByColumn, int turtleId)
        {
            var queue = BoardPlayback.BuildDetached(turn.steps, PlaybackPreparationJob79.CaptureGeometry(level), false);
            var births = queue.SelectMany(step => step.motion).Where(move => move.spawned).ToArray();
            Need(births.Any(move => move.toY < 7 && move.fromX == TurtleColumn) &&
                births.All(move => move.clipSpawn && move.spawnTop == topByColumn[(int)move.fromX]),
                "Detached playback clipped a gem at the top of a lower island.");
            var view = new BoardPresentation { rows = level.rows, columns = level.columns, TurtleRoll51 = true,
                ReferenceChapterTwo = true };
            view.ConfigureGapTransit(level);
            var active = level.activeCells.Select(point => (point.x, point.y)).ToHashSet();
            bool turtleInGap = false, gemInGap = false;
            float start = 0;
            foreach (var phase in queue)
            {
                view.Add(phase, start);
                if (phase.motion.Count > 0)
                    for (int frame = 0; frame / 120f < phase.duration; frame++)
                    foreach (var draw in view.Sample(phase, phase.before, start + frame / 120f, start))
                    {
                        if (!draw.gapTransit || draw.pieceId == 0 || !draw.masked) continue;
                        int x = Mathf.RoundToInt(draw.x), y = Mathf.RoundToInt(draw.y);
                        if (active.Contains((x, y))) continue;
                        Need(active.Any(point => point.x == x && point.y > y) &&
                            active.Any(point => point.x == x && point.y < y),
                            "A moving body was drawn outside an internal gap.");
                        if (draw.pieceId == turtleId) turtleInGap = true;
                        if (births.Any(move => move.id == draw.pieceId)) gemInGap = true;
                    }
                start += phase.duration;
            }
            Need(turtleInGap && gemInGap, "Playback hid the falling Turtle or gem within an internal gap.");
        }

        static string NearExit(BoardModel board, out int turtleId)
        {
            // Recreate a late position with a Turtle above the side lane and only its last tile to clear.
            var checkpoint = board.Checkpoint();
            var turtle = checkpoint.board.pieces.Single(piece => piece.family == "millcart");
            turtle.x = TurtleColumn;
            turtle.y = TurtleRow;
            turtleId = turtle.id;
            var colors = board.Level.activeColors;
            int[] clearedLane = { 1, 4, 5, TurtleRow, 8 };
            var ordinary = board.Level.activeCells
                .Where(cell => cell.x != TurtleColumn || !clearedLane.Contains(cell.y))
                .Select(cell => new Piece { id = checkpoint.nextId++, x = cell.x, y = cell.y, family = "gem",
                    color = colors[(cell.x + 2 * cell.y) % colors.Length] });
            checkpoint.board.pieces = ordinary.Append(turtle).OrderBy(piece => piece.id).ToArray();
            foreach (var goal in checkpoint.board.goals)
                if (goal.family != "millcart") goal.count = 0;
            return JsonUtility.ToJson(checkpoint);
        }

        static TurnResult ClearExit(BoardModel board)
        {
            var stock = new BoosterInventory { hammer = 1 };
            var turn = board.UseBooster(BoosterKind.Hammer, TurtleColumn, 0, stock);
            Need(turn.accepted && stock.hammer == 0 && board.Moves == board.Level.movesProposal,
                "The legal Hammer action did not clear the final tile beneath the Turtle.");
            return turn;
        }

        static Motion[] Falls(TurnResult turn) => turn.steps.Where(step => step.kind == "gravity")
            .SelectMany(step => step.motion).ToArray();

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
#endif
