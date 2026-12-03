#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class Level51TurtleVerification
    {
        [Serializable] sealed class BaselineReport
        {
            public string status, scope = "Actual native Unity BoardModel contacts on isolated Level51 lower-row fixtures. No device or rendering claim.", error = "";
            public bool lowerAdjacentAccepted, directRocketAccepted, directHammerAccepted;
            public int lowerAdjacentRolls, directRocketRolls, lowerAdjacentRow, rocketFinalRow;
            public string lowerAdjacentTerminal, directRocketTerminal, hammerReason;
        }
        static void Need(bool value, string detail) { if(contactReport!=null)contactReport.checks++;if (!value) throw new InvalidOperationException(detail); }
        static string Output => Environment.GetEnvironmentVariable("HOTR_LEVEL51_TURTLE_OUTPUT") ??
            Path.GetFullPath(Path.Combine(Application.dataPath, "../../Verification/Campaign/Chapter2Reference/Level51Review/Turtle/Before"));

        static LevelData LowerRow(bool power)
        {
            var cells = Enumerable.Range(0, 81).Select(key => new Cell(key % 9, key / 9)).ToArray();
            var obstacles = Enumerable.Range(0, 9).Select(x => new ObstacleCell { x = x, y = 3, family = "crate", hp = 2 })
                .Append(new ObstacleCell { x = 4, y = 4, family = "millcart", hp = 1 }).ToArray();
            var level = new LevelData
            {
                id = "C02_L051", globalLevel = 51, columns = 9, rows = 9, tileSeed = 51023, movesProposal = 23,
                tilePaletteVersion = 1, chapterTwoReferenceVersion = 1, millCartCrateSweep = true, millCartSweepVersion = 1,
                anchoredCrates = true, activeColors = new[] { 1, 2, 4, 5 }, activeCells = cells,
                spawnPoints = Array.Empty<Cell>(), obstacles = obstacles,
                initialPowerUps = power ? new[] { new OpeningPowerCell { x = 0, y = 4, kind = 4 } } : Array.Empty<OpeningPowerCell>(),
                goals = new[] { new Goal { family = "crate", count = 9 }, new Goal { family = "millcart", count = 1 } },
                mossRegrowth = new GrowthRule { enabled = false }
            };
            int[] palette = { 1, 2, 4, 5 };
            level.initialTiles = cells.Where(cell => !obstacles.Any(o => o.x == cell.x && o.y == cell.y) &&
                !level.initialPowerUps.Any(p => p.x == cell.x && p.y == cell.y)).Select(cell => new GemCell
                { x = cell.x, y = cell.y, color = !power && cell.x == 3 && (cell.y == 4 || cell.y == 6) ? 1 : palette[(cell.x + 2 * cell.y) % 4] }).ToArray();
            return level;
        }
        public static void RunBaseline()
        {
            var report = new BaselineReport(); int exit = 1;
            try
            {
                var adjacent = new BoardModel(LowerRow(false));
                var contact = adjacent.Swap(2, 5, 3, 5);
                report.lowerAdjacentAccepted = contact.accepted;
                report.lowerAdjacentRolls = contact.steps.Count(step => step.kind == "cartTravel");
                var movement = contact.steps.Where(step => step.kind == "cartTravel").SelectMany(step => step.motion).FirstOrDefault();
                report.lowerAdjacentRow = movement == null ? -1 : (int)movement.fromY;
                report.lowerAdjacentTerminal = adjacent.Status;
                Need(contact.accepted && movement != null && movement.fromY == 4 && movement.toX == 8,
                    "The baseline must record the existing working lower-row ordinary-match case honestly.");
                var rocket = new BoardModel(LowerRow(true));
                var hit = rocket.Tap(0, 4);
                report.directRocketAccepted = hit.accepted;
                report.directRocketRolls = hit.steps.Count(step => step.kind == "cartTravel");
                report.rocketFinalRow = rocket.Pieces.Values.Single(piece => piece.family == "millcart").y;
                report.directRocketTerminal = rocket.Status;
                Need(hit.accepted && report.directRocketRolls == 0 && rocket.At(4, 4)?.family == "millcart" && rocket.Goals["millcart"] == 1,
                    "The baseline must reproduce the ignored direct Rocket body hit.");
                var hammer = new BoardModel(LowerRow(false)); var stock = new BoosterInventory { hammer = 1 };
                var tool = hammer.UseBooster(BoosterKind.Hammer, 4, 4, stock);
                report.directHammerAccepted = tool.accepted; report.hammerReason = tool.reason;
                Need(!tool.accepted && stock.hammer == 1 && hammer.At(4, 4)?.family == "millcart",
                    "The baseline must reproduce the rejected direct Hammer target without stock loss.");
                report.status = "PASS_LEVEL51_TURTLE_BASELINE_REPRODUCED"; exit = 0;
                Debug.Log(report.status);
            }
            catch (Exception error) { report.status = "FAIL_LEVEL51_TURTLE_BASELINE"; report.error = error.ToString(); Debug.LogException(error); }
            finally { Directory.CreateDirectory(Output); File.WriteAllText(Path.Combine(Output, "Baseline.json"), JsonUtility.ToJson(report, true)); }
            EditorApplication.Exit(exit);
        }
    }
}
#endif
