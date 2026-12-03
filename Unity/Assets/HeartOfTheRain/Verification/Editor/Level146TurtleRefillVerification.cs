#if UNITY_EDITOR
using System;
using System.Linq;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;
using Motion = HeartOfTheRain.M46.Motion;

namespace HeartOfTheRain.Verification
{
    public static class Level146TurtleRefillVerification
    {
        const int LevelNumber = 146;
        const int GapRow = 2;
        const int TurtleRow = 3;

        public static void Run()
        {
            var assets = AssetDatabase.LoadAssetAtPath<GameplayUIAssets>(
                "Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
            Need(assets && assets.boards && assets.boards.levels.Length >= LevelNumber,
                "The production gameplay catalog is missing Level 146.");
            var level = JsonUtility.FromJson<LevelData>(assets.boards.levels[LevelNumber - 1].text);
            Need(level.globalLevel == LevelNumber && level.UsesTurtleRoll &&
                level.goals.Single(goal => goal.family == "millcart").count == 2,
                "The live slot must load the two-Turtle Level 146 board.");
            var topByColumn = level.activeCells.GroupBy(cell => cell.x)
                .ToDictionary(column => column.Key, column => column.Max(cell => cell.y));
            Need(level.spawnPoints.Length == topByColumn.Count &&
                level.spawnPoints.Select(point => point.x).Distinct().Count() == topByColumn.Count &&
                level.spawnPoints.All(point => topByColumn[point.x] == point.y),
                "Level 146 must refill through the top of each playable column.");

            var archive = Resources.Load<TextAsset>("HOTR_LegacyLevels401/C03_L146");
            Need(archive, "The original Level 146 definition is unavailable for saved attempts.");
            string priorHash = ProfileJson.Hash(archive.text);
            var previous = VersionedLevel117.Resolve(assets.boards, LevelNumber, priorHash);
            var continued = VersionedLevel117.ResolveLocalContinue(assets.boards, LevelNumber, priorHash);
            var legacyEntrances = previous.spawnPoints.Where(point => point.y < topByColumn[point.x])
                .Select(point => (point.x, point.y)).OrderBy(point => point.x);
            Need(legacyEntrances.SequenceEqual(new[] { (0, 1), (8, 1) }) &&
                JsonUtility.ToJson(continued) == JsonUtility.ToJson(level) &&
                VersionedLevel117.ResolveGraphics(assets.boards, LevelNumber, priorHash) == null,
                "The old hash must retain the saved definition and reuse compatible local refill and graphics.");

            var oldOpening = new BoardModel(previous);
            var opening = new BoardModel(level);
            opening.ValidateCampaignOpening();
            Need(JsonUtility.ToJson(oldOpening.Checkpoint()) == JsonUtility.ToJson(opening.Checkpoint()),
                "The refill correction changed the authored opening.");

            foreach (int side in new[] { 0, level.columns - 1 })
            {
                var fixture = NearExit(oldOpening, side, true, out int turtleId);
                var before = BoardModel.FromCheckpoint(previous, fixture);
                string saved = JsonUtility.ToJson(before.Checkpoint());
                var after = BoardModel.FromCheckpoint(continued, JsonUtility.FromJson<BoardCheckpoint>(saved));
                Need(JsonUtility.ToJson(after.Checkpoint()) == saved,
                    $"Column {side}: local Continue changed the saved board before the player acted.");

                var oldTurn = ClearExit(before, side);
                var oldRefills = Falls(oldTurn).Where(move => move.spawned && move.fromX == side);
                Need(oldRefills.Any(move => move.fromY == GapRow) &&
                    oldRefills.Any(move => move.fromY == TurtleRow) &&
                    before.At(side, TurtleRow)?.id == turtleId && before.Goals["millcart"] == 1 &&
                    oldTurn.steps.All(step => step.kind != "cartExit"),
                    $"Column {side}: the legacy board must reproduce the isolated Turtle and both interior births.");

                var newTurn = ClearExit(after, side);
                var falls = Falls(newTurn).ToArray();
                Need(falls.Any(move => move.spawned) && falls.Where(move => move.spawned)
                        .All(move => move.fromY > topByColumn[(int)move.fromX]) &&
                    falls.Any(move => move.id == turtleId && move.fromX == side && move.toX == side &&
                        move.fromY == TurtleRow && move.toY == 0),
                    $"Column {side}: ordinary refills must start above the board and the Turtle must descend across the gap.");

                var deliveries = newTurn.steps.Where(step => step.kind == "cartExit").ToArray();
                Need(deliveries.Length == 1 && deliveries[0].removed.Count(removal => removal.piece.id == turtleId) == 1 &&
                    deliveries[0].before.goals.Single(goal => goal.family == "millcart").count == 1 &&
                    deliveries[0].after.goals.Single(goal => goal.family == "millcart").count == 0 &&
                    after.Goals["millcart"] == 0 && after.Pieces.Values.All(piece => piece.id != turtleId),
                    $"Column {side}: the Turtle must reach the exit and count once.");
                string settled = JsonUtility.ToJson(after.Checkpoint());
                var restored = BoardModel.FromCheckpoint(level, JsonUtility.FromJson<BoardCheckpoint>(settled));
                Need(JsonUtility.ToJson(restored.Checkpoint()) == settled && restored.Goals["millcart"] == 0,
                    $"Column {side}: restoring the cleared checkpoint changed the Turtle receipt.");

                // Clear the upper column as well so a newly spawned gem has to
                // cross the gap behind the Turtle before reaching the lower pair.
                var visualFixture = NearExit(opening, side, false, out int visualTurtleId);
                var visual = BoardModel.FromCheckpoint(level, visualFixture);
                VerifyPlayback(ClearExit(visual, side), level, side, topByColumn[side], visualTurtleId);
            }
            Debug.Log("PASS_LEVEL_146_TURTLE_REFILL lanes=2 topEntrances=9 " +
                "legacyInteriorBirths=4 correctedInteriorBirths=0 deliveries=2 continueRestored=true gapTransit=true");
        }

        static BoardCheckpoint NearExit(BoardModel opening, int side, bool keepUpper, out int turtleId)
        {
            var state = opening.Checkpoint();
            var turtle = state.board.pieces.First(piece => piece.family == "millcart");
            turtle.x = side;
            turtle.y = TurtleRow;
            turtleId = turtle.id;
            var palette = opening.Level.activeColors;
            var ordinary = opening.Level.activeCells
                .Where(cell => cell.x != side || cell.y == 0 || keepUpper && cell.y > TurtleRow)
                .Select(cell => new Piece { id = state.nextId++, x = cell.x, y = cell.y, family = "gem",
                    color = palette[(cell.x + 2 * cell.y) % palette.Length] });
            state.board.pieces = ordinary.Append(turtle).OrderBy(piece => piece.id).ToArray();
            foreach (var goal in state.board.goals)
                goal.count = goal.family == "millcart" ? 1 : 0;
            state.board.coveredFloorCells = opening.Level.activeCells;
            return state;
        }

        static TurnResult ClearExit(BoardModel board, int side)
        {
            var stock = new BoosterInventory { hammer = 1 };
            int moves = board.Moves;
            var turn = board.UseBooster(BoosterKind.Hammer, side, 0, stock);
            Need(turn.accepted && stock.hammer == 0 && board.Moves == moves,
                $"Column {side}: the Hammer must clear the bottom tile and spend its charge once.");
            return turn;
        }

        static void VerifyPlayback(TurnResult turn, LevelData level, int side, int top, int turtleId)
        {
            var queue = BoardPlayback.BuildDetached(turn.steps, PlaybackPreparationJob79.CaptureGeometry(level), false);
            var births = queue.SelectMany(step => step.motion).Where(move => move.spawned && move.fromX == side).ToArray();
            var lowerGemIds = births.Where(move => move.toY < GapRow).Select(move => move.id).ToHashSet();
            Need(lowerGemIds.Count > 0 && births.All(move => move.clipSpawn && move.spawnTop == top),
                $"Column {side}: detached playback must reveal lower-island gems from the physical top entrance.");

            var view = new BoardPresentation { rows = level.rows, columns = level.columns,
                TurtleRoll51 = true, ReferenceChapterTwo = true };
            view.ConfigureGapTransit(level);
            float start = 0;
            bool turtleInGap = false, gemInGap = false;
            foreach (var phase in queue)
            {
                view.Add(phase, start);
                if (phase.motion.Count > 0)
                    for (int frame = 0; frame / 120f < phase.duration; frame++)
                    foreach (var draw in view.Sample(phase, phase.before, start + frame / 120f, start))
                    {
                        if (!draw.gapTransit || !draw.masked || draw.alpha <= 0 ||
                            Mathf.Abs(draw.x - side) > .01f || Mathf.Abs(draw.y - GapRow) > .45f) continue;
                        if (draw.pieceId == turtleId) turtleInGap = true;
                        if (lowerGemIds.Contains(draw.pieceId)) gemInGap = true;
                    }
                start += phase.duration;
            }
            Need(turtleInGap && gemInGap,
                $"Column {side}: playback must keep the falling Turtle and newly spawned gem visible through the internal gap.");
        }

        static System.Collections.Generic.IEnumerable<Motion> Falls(TurnResult turn) =>
            turn.steps.Where(step => step.kind == "gravity").SelectMany(step => step.motion);

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
#endif
