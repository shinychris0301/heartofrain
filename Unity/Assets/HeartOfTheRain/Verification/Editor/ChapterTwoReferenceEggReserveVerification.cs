#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class ChapterTwoReferenceEggReserveVerification
    {
        static int checks, births, collections, roundTrips;
        static void Check(bool condition, string detail)
        {
            checks++;
            if (!condition) throw new InvalidOperationException(detail);
        }

        static LevelData Fixture(int reserve)
        {
            var cells = Enumerable.Range(0, 36).Select(key => new Cell(key % 6, key / 6)).ToArray();
            int[] colors = { 1, 2, 4, 5 };
            return new LevelData
            {
                id = "C02_L098", globalLevel = 98, columns = 6, rows = 6,
                chapterTwoReferenceVersion = 1, tilePaletteVersion = 1,
                activeColors = colors, tileSeed = 98, movesProposal = 30,
                fallingEggs = true, referenceEggReserve = reserve,
                activeCells = cells, spawnPoints = cells.Where(cell => cell.y == 5).ToArray(),
                initialPowerUps = Array.Empty<OpeningPowerCell>(),
                initialTiles = cells.Where(cell => cell.x != 2 || cell.y != 2).Select(cell =>
                    new GemCell { x = cell.x, y = cell.y, color = colors[(cell.x + 2 * cell.y) % 4] }).ToArray(),
                obstacles = new[] { new ObstacleCell { x = 2, y = 2, family = "egg", hp = 1 } },
                goals = new[] { new Goal { family = "egg", count = 1 + reserve } }
            };
        }

        static void Conservation(BoardModel board)
        {
            Check(board.Goals["egg"] == board.RemainingEggReserve +
                board.Pieces.Values.Count(piece => piece.family == "egg"),
                "Remaining egg goal must equal visible eggs plus finite reserve.");
            board.Validate();
        }

        static BoardModel Restore(LevelData level, BoardModel board)
        {
            string saved = JsonUtility.ToJson(board.Checkpoint());
            var recovered = BoardModel.FromCheckpoint(level, JsonUtility.FromJson<BoardCheckpoint>(saved));
            Check(JsonUtility.ToJson(recovered.Checkpoint()) == saved,
                "Serialized process-death recovery must preserve identities, quota and refill RNG.");
            roundTrips++;
            return recovered;
        }

        static void Reject(LevelData level, BoardCheckpoint state, string message)
        {
            bool rejected = false;
            try { BoardModel.FromCheckpoint(level, state); }
            catch (InvalidOperationException) { rejected = true; }
            Check(rejected, message);
        }

        static void CheckQuota(uint seed)
        {
            var level = Fixture(7);
            var board = new BoardModel(level, seed);
            var stock = new BoosterInventory { hammer = 200 };
            Check(board.RemainingEggReserve == 7 && board.Checkpoint().version == 10,
                "Finite egg supplies require explicit checkpoint version10.");
            Conservation(board);
            var invalid = board.Checkpoint(); invalid.remainingEggReserve = -1;
            Reject(level, invalid, "Negative reserves must be rejected.");
            invalid = board.Checkpoint(); invalid.remainingEggReserve = 8;
            Reject(level, invalid, "A checkpoint must not mint reserve eggs.");
            invalid = board.Checkpoint(); invalid.remainingEggReserve = 6;
            Reject(level, invalid, "A checkpoint must not silently discard an uncollected egg.");
            invalid = board.Checkpoint(); invalid.version = 1;
            Reject(level, invalid, "Legacy checkpoints cannot omit an opted-in reserve.");

            // Exercise weighted ordinary/egg refills while an egg is present.
            for (int i = 0; i < 12 && board.Status == "Playing"; i++)
            {
                var gem = board.Pieces.Values.Where(piece => piece.family == "gem")
                    .OrderByDescending(piece => piece.y).ThenBy(piece => piece.x).FirstOrDefault();
                if (gem == null) break;
                board = CheckTurn(level, board, gem.x, gem.y, stock);
            }
            for (int i = 0; i < 100 && board.Status == "Playing"; i++)
            {
                var egg = board.Pieces.Values.FirstOrDefault(piece => piece.family == "egg");
                Check(egg != null, "A nonempty remaining reserve cannot be stranded with no visible egg.");
                board = CheckTurn(level, board, egg.x, egg.y, stock);
            }
            Check(board.Status == "Won" && board.RemainingEggReserve == 0 && board.Goals["egg"] == 0,
                "Exactly the authored finite supply must clear without an endless egg source.");
            board = Restore(level, board);
            Check(board.Pieces.Values.All(piece => piece.family != "egg"),
                "A completed checkpoint must not recreate eggs or reset its reserve.");
            string won = JsonUtility.ToJson(board.Checkpoint());
            Check(!board.UseBooster(BoosterKind.Hammer, 0, 0, stock).accepted &&
                JsonUtility.ToJson(board.Checkpoint()) == won,
                "Repeated terminal commands must not award or replenish eggs.");
        }

        static BoardModel CheckTurn(LevelData level, BoardModel board, int x, int y, BoosterInventory stock)
        {
            board = Restore(level, board);
            var twin = BoardModel.FromCheckpoint(level, board.Checkpoint());
            var twinStock = new BoosterInventory { hammer = stock.hammer };
            int quotaBefore = board.RemainingEggReserve, goalBefore = board.Goals["egg"];
            string beforeRejected = JsonUtility.ToJson(board.Checkpoint());
            Check(!board.UseBooster(BoosterKind.Hammer, x, y, new BoosterInventory { hammer = 0 }).accepted &&
                JsonUtility.ToJson(board.Checkpoint()) == beforeRejected,
                "Rejected stock spending must not advance egg supply or RNG.");
            var result = board.UseBooster(BoosterKind.Hammer, x, y, stock);
            var twinResult = twin.UseBooster(BoosterKind.Hammer, x, y, twinStock);
            Check(result.accepted && twinResult.accepted &&
                JsonUtility.ToJson(board.Checkpoint()) == JsonUtility.ToJson(twin.Checkpoint()),
                "A recovered accepted command must produce identical quota, pieces and RNG.");
            int created = result.steps.Sum(step => step.motion.Count(motion => motion.spawned &&
                step.after.pieces.Any(piece => piece.id == motion.id && piece.family == "egg")));
            int removed = result.steps.Sum(step => step.removed.Count(item => item.piece.family == "egg"));
            Check(quotaBefore - board.RemainingEggReserve == created,
                "Every born egg must debit the finite supply exactly once.");
            Check(goalBefore - board.Goals["egg"] == removed,
                "Only removed eggs may collect the goal; births must not grant progress.");
            foreach (var step in result.steps)
                foreach (var motion in step.motion.Where(motion => motion.spawned))
                    Check(motion.fromY >= 6 && motion.fromX == motion.toX,
                        "Finite eggs and ordinary tiles must still enter through real top spawns.");
            births += created; collections += removed;
            Conservation(board);
            return board;
        }

        public static void Run()
        {
            try
            {
                checks = births = collections = roundTrips = 0;
                foreach (uint seed in new uint[] { 1, 2, 3, 98, 311, 65021 }) CheckQuota(seed);
                var legacy = Fixture(0);
                var board = new BoardModel(legacy);
                Check(board.Checkpoint().version != 10 && board.RemainingEggReserve == 0,
                    "Unconfigured earlier definitions must keep their checkpoint version and ordinary refill rule.");
                var invalid = Fixture(1); invalid.chapterTwoReferenceVersion = 0;
                bool rejected = false;
                try { new BoardModel(invalid); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "Unversioned levels cannot introduce an egg reserve.");
                string path = Environment.GetEnvironmentVariable("HOTR_REFERENCE_EGG_REPORT");
                if (!string.IsNullOrEmpty(path)) File.WriteAllText(path,
                    "{\"status\":\"PASS\",\"checks\":" + checks + ",\"births\":" + births +
                    ",\"collections\":" + collections + ",\"checkpointRoundTrips\":" + roundTrips + "}");
                Debug.Log("PASS_CHAPTER_TWO_REFERENCE_EGG_RESERVE checks=" + checks + " births=" + births +
                    " collections=" + collections + " checkpointRoundTrips=" + roundTrips);
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                if (Application.isBatchMode) EditorApplication.Exit(1); else throw;
            }
        }
    }
}
#endif
