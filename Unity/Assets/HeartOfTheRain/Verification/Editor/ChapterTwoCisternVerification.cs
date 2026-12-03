#if UNITY_EDITOR
using System;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class ChapterTwoCisternVerification
    {
        static LevelData Fixture()
        {
            var tiles = new[,]
            {
                { 1, 5, 4, 2, 4 },
                { 2, 5, 2, 2, 5 },
                { 4, 2, -1, 1, 4 },
                { 1, 2, 2, 5, 1 },
                { 4, 5, 2, 5, 2 }
            };
            var cells = Enumerable.Range(0, 25).Select(key => new Cell(key % 5, key / 5)).ToArray();
            return new LevelData
            {
                id = "C02_L051", globalLevel = 51, columns = 5, rows = 5,
                tileSeed = 37, movesProposal = 20, tilePaletteVersion = 1, floorTransportVersion = 3,
                activeColors = new[] { 1, 2, 4, 5 },
                activeCells = cells, spawnPoints = cells.Where(cell => cell.y == 4).ToArray(),
                initialTiles = cells.Where(cell => tiles[cell.y, cell.x] >= 0)
                    .Select(cell => new GemCell { x = cell.x, y = cell.y, color = tiles[cell.y, cell.x] }).ToArray(),
                coveredFloorCells = new[] { new Cell(0, 0) },
                obstacles = new[] { new ObstacleCell { x = 2, y = 2, family = "cistern", hp = 2 } },
                goals = new[] { new Goal { family = "cistern", count = 1 }, new Goal { family = "floor", count = 24 } }
            };
        }

        static void Check(bool condition, string failure)
        {
            if (!condition) throw new InvalidOperationException(failure);
        }

        static BoardModel Charge(LevelData level)
        {
            for (uint seed = 37; seed < 57; seed++)
            {
                var board = new BoardModel(level, seed);
                board.ValidateCampaignOpening();
                Check(board.At(2, 2).family == "cistern" && !board.At(2, 2).FallsIn(level),
                    "Cistern must occupy one fixed cell.");
                // This L-match touches two orthogonal faces of the same cistern.
                var turn = board.Swap(0, 1, 1, 1);
                Check(turn.accepted, "Fixture swap must be a valid match.");
                var firstMatch = turn.steps.First(step => step.kind == "match");
                var damage = firstMatch.damage.Where(hit => hit.family == "cistern").ToArray();
                Check(damage.Length == 1 && damage[0].beforeHP == 2 && damage[0].afterHP == 1,
                    "A contiguous match must charge the cistern exactly once.");
                Check(firstMatch.floorChanges.Count == 0 && firstMatch.after.goals.Single(goal => goal.family == "cistern").count == 1,
                    "Charging must leave the intact cistern, goal and dry cells in place.");
                if (board.At(2, 2)?.family == "cistern") return board;
            }
            throw new InvalidOperationException("Every fixture seed discharged the cistern during its first cascade.");
        }

        static void VerifyDischarge(BoardModel board)
        {
            var restored = BoardModel.FromCheckpoint(board.Level, board.Checkpoint());
            Check(restored.At(2, 2)?.hp == 1 && restored.Goals["cistern"] == 1, "Checkpoint lost the charged cistern.");
            var stock = new BoosterInventory { hammer = 1 };
            var turn = restored.UseBooster(BoosterKind.Hammer, 2, 2, stock);
            Check(turn.accepted && stock.hammer == 0, "Hammer must deliver a direct contact.");
            var hit = turn.steps.First(step => step.kind == "booster");
            var discharge = hit.damage.Single(damage => damage.family == "cistern");
            Check(discharge.beforeHP == 1 && discharge.afterHP == 0, "Second contact must discharge the cistern.");
            Check(hit.removed.Count(piece => piece.piece.family == "cistern") == 1 &&
                  hit.collections.Count(collection => collection.family == "cistern") == 1 &&
                  restored.Goals["cistern"] == 0, "The cistern objective must settle exactly once.");
            var previous = hit.before.coveredFloorCells.Select(cell => (cell.x, cell.y)).ToHashSet();
            var cross = new[] { (2, 2), (2, 1), (1, 2), (3, 2), (2, 3) }.Where(cell => !previous.Contains(cell)).ToHashSet();
            Check(cross.Count > 0 && cross.SetEquals(hit.floorChanges.Select(cell => (cell.x, cell.y))) &&
                  hit.floorChanges.All(cell => cell.time > discharge.time), "Discharge must wet only the local dry cross after breaking.");
            Check(hit.before.goals.Single(goal => goal.family == "floor").count -
                  hit.after.goals.Single(goal => goal.family == "floor").count == cross.Count,
                "Cistern must debit only newly wet cells from the floor goal.");
            Check(BoardModel.FromCheckpoint(board.Level, restored.Checkpoint()).Goals["cistern"] == 0,
                "Checkpoint must not restore an already discharged cistern.");
        }

        public static void Run()
        {
            try
            {
                var chapterOne = Fixture();
                chapterOne.id = "C01_L049";
                chapterOne.globalLevel = 49;
                bool blocked = false;
                try { new BoardModel(chapterOne); }
                catch (ArgumentException error) when (error.Message.Contains("paired Chapter 2")) { blocked = true; }
                Check(blocked, "Cistern must be restricted to Chapter 2 drafts.");

                var level = Fixture();
                VerifyDischarge(Charge(level));
                var direct = new BoardModel(level);
                Check(direct.InjectReviewPower(1, 2, 21), "Fixture Bomb could not be placed.");
                var blast = direct.Tap(1, 2);
                Check(blast.accepted && blast.steps.Where(step => step.kind == "power").SelectMany(step => step.damage)
                    .Any(hit => hit.family == "cistern" && hit.beforeHP == 2 && hit.afterHP == 1),
                    "A direct Bomb contact must charge an intact cistern.");
                Debug.Log("PASS_CHAPTER_TWO_CISTERN");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else throw;
            }
        }
    }
}
#endif
