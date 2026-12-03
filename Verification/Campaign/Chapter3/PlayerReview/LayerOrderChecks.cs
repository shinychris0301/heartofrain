#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class LayerOrderChecks
    {
        [Serializable] sealed class Survey
        {
            public string unity, error;
            public List<Stage> levels = new List<Stage>();
        }

        [Serializable] sealed class Stage
        {
            public int level, mudCells, coveredMudCells, toolChecks, concealedPumpkins, concealedChecks, vaults, vaultChecks, sleevedBars, sleeveChecks;
            public string[] covers;
        }

        static LevelData Load(int level)
        {
            var path = Path.Combine(Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_SOURCE"),
                $"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C{(level - 1) / 50 + 1:00}_L{level:000}.json");
            return JsonUtility.FromJson<LevelData>(File.ReadAllText(path));
        }

        static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        static void KnightOverSoil()
        {
            var level = Load(143);
            var board = new BoardModel(level, (uint)level.tileSeed);
            var stock = new BoosterInventory();
            const int x = 0, y = 5;
            int key = board.Key(x, y);
            Check(board.At(x, y)?.family == "ironseal" && !board.CoveredFloor.Contains(key), "Missing Knight over soil");
            int knights = board.Goals["ironseal"];
            var first = board.UseBooster(BoosterKind.Hammer, x, y, stock);
            Check(first.accepted, "The first Hammer was refused");
            var impact = first.steps.First(s => s.kind == "booster");
            Check(impact.removed.Any(r => r.piece.family == "ironseal" && r.piece.x == x && r.piece.y == y),
                "The Hammer missed the Knight");
            Check(!impact.floorChanges.Any(c => c.x == x && c.y == y),
                "The Hammer that removed the Knight also removed its soil");
            Check(board.Goals["ironseal"] <= knights - 1 && !board.CoveredFloor.Contains(key),
                "The exposed soil was lost before a second contact");
            board = BoardModel.FromCheckpoint(level, board.Checkpoint());
            var next = board.UseBooster(BoosterKind.Hammer, x, y, stock);
            Check(next.accepted && next.steps.First(s => s.kind == "booster").floorChanges.Any(c => c.x == x && c.y == y),
                "A later Hammer could not clear the exposed soil after restore");
            Debug.Log("LAYER_ORDER Knight over soil, two Hammers and checkpoint passed");
        }

        static Stage Inspect(int number)
        {
            var level = Load(number);
            var board = new BoardModel(level, (uint)level.tileSeed);
            var row = new Stage
            {
                level = number, concealedPumpkins = level.concealedPumpkinCells?.Length ?? 0,
                vaults = board.Pieces.Values.Count(p => p.IsAnchor && (p.family == "safe" || p.family == "referencevault")),
                sleevedBars = board.Pieces.Values.Count(p => p.IsAnchor && p.family == "emerald" && p.coverHP > 0),
                covers = Array.Empty<string>()
            };
            foreach (var cover in board.Pieces.Values.Where(p => p.IsAnchor && (p.family == "safe" || p.family == "referencevault")))
            {
                ContainerPayload(level, cover.x, cover.y);
                row.vaultChecks++;
            }
            foreach (var cell in level.concealedPumpkinCells ?? Array.Empty<Cell>())
            {
                ConcealedPumpkin(level, cell);
                row.concealedChecks++;
            }
            foreach (var bar in board.Pieces.Values.Where(p => p.IsAnchor && p.family == "emerald" && p.coverHP > 0))
            {
                var copy = BoardModel.FromCheckpoint(level, board.Checkpoint());
                var move = copy.UseBooster(BoosterKind.Hammer, bar.x, bar.y, new BoosterInventory());
                Check(move.accepted, "Could not hit an Emerald sleeve");
                var contact = move.steps.First(s => s.kind == "booster").damage.First(d => d.id == bar.id);
                Check(contact.beforeCoverHP == bar.coverHP && contact.afterCoverHP == bar.coverHP - 1 &&
                    contact.beforeHP == contact.afterHP, "A single hit cut the sleeve and its bar");
                row.sleeveChecks++;
            }
            if (!level.soilMode) return row;
            var mud = new HashSet<int>(board.Active.Except(board.CoveredFloor));
            var covers = board.Pieces.Where(cell => mud.Contains(cell.Key) && !cell.Value.IsMatchPiece &&
                (cell.Value.family != "power" || cell.Value.CameraBound)).ToDictionary(cell => cell.Key, cell => cell.Value);
            row.mudCells = mud.Count;
            row.coveredMudCells = covers.Count;
            row.covers = covers.Values.Select(p => p.family).Distinct().OrderBy(f => f).ToArray();
            var opening = board.Checkpoint();

            // Each tool starts at the exact opening. A stroke through several
            // cells of the same cabinet must leave all of its underlying mud.
            foreach (var tool in new[] { BoosterKind.Hammer, BoosterKind.Axe, BoosterKind.Ram })
            {
                var points = tool == BoosterKind.Hammer ? covers.Keys :
                    covers.Keys.GroupBy(key => tool == BoosterKind.Axe ? key % level.columns : key / level.columns)
                        .Select(group => group.First()).AsEnumerable();
                foreach (int key in points)
                {
                    board = BoardModel.FromCheckpoint(level, opening);
                    var input = board.UseBooster(tool, key % level.columns, key / level.columns, new BoosterInventory());
                    if (!input.accepted) continue; // A closed vault can reject an isolated Hammer.
                    var stroke = input.steps.First(s => s.kind == "booster");
                    foreach (var change in stroke.floorChanges)
                    {
                        // Pods and bottle discharges are new contacts emitted by the struck obstacle.
                        if (covers.ContainsKey(board.Key(change.x, change.y)))
                            Check(stroke.obstacleContacts.Any(c => c.activation.Contains("/pod/") &&
                                Math.Abs(c.time - change.time) < .001f && Math.Abs(c.x - change.x) <= 1 && Math.Abs(c.y - change.y) <= 1) ||
                                stroke.removed.Any(r => r.piece.family == "syrupbottle" && Math.Abs(r.time + .1f - change.time) < .001f &&
                                (r.piece.x == change.x && r.piece.y == change.y || r.piece.horizontal && r.piece.x + 1 == change.x &&
                                r.piece.y == change.y || !r.piece.horizontal && r.piece.x == change.x && r.piece.y + 1 == change.y)),
                                $"L{number} {tool} reached mud through a cover at {change.x},{change.y}");
                    }
                    board.Validate();
                    row.toolChecks++;
                }
            }
            return row;
        }

        static void RocketOverSoil()
        {
            var level = Load(143);
            var board = new BoardModel(level, (uint)level.tileSeed);
            var source = board.Pieces.Values.First(p => p.family == "gem" && p.x == 0 && p.y > 5);
            Check(board.InjectReviewPower(source.x, source.y, 5), "Missing vertical Rocket fixture");
            var turn = board.Tap(source.x, source.y);
            var first = turn.steps.First(s => s.kind == "power");
            Check(first.removed.Any(r => r.piece.family == "ironseal" && r.piece.x == 0 && r.piece.y == 5) &&
                !first.floorChanges.Any(c => c.x == 0 && c.y == 5), "Rocket crossed both layers with one contact");
        }

        static void ToolEffectsOnEmptyMud()
        {
            var level = Load(34);
            var board = new BoardModel(level, 1727076828u);
            const int x = 3, y = 0;
            var stock = new BoosterInventory { hammer = 10 };
            for (int i = 0; i < 5; i++)
                Check(board.UseBooster(BoosterKind.Hammer, x, y, stock).accepted, "Could not remove the covering cabinet");
            Check(board.At(x, y) == null && !board.CoveredFloor.Contains(board.Key(x, y)), "Expected bare mud");
            var uncovered = board.Checkpoint();
            foreach (var tool in new[] { BoosterKind.Hammer, BoosterKind.Axe, BoosterKind.Ram })
            {
                var retry = BoardModel.FromCheckpoint(level, uncovered);
                var move = retry.UseBooster(tool, x, y, new BoosterInventory());
                var stroke = move.steps.First(s => s.kind == "booster");
                Check(move.accepted && stroke.floorChanges.Any(c => c.x == x && c.y == y), "Tool could not clear bare mud");
                var draws = new List<DrawSprite>();
                BoosterTimeline.Effects(draws, stroke, BoosterPlan.HitTime(tool, x, y, level.rows) + .06f);
                Check(draws.Any(d => d.key == "Contact" && d.x == x && d.y == y), "Missing impact on bare mud");
            }
            Debug.Log("LAYER_ORDER Level 34 empty mud Hammer, Axe and Ram impact frames passed");
        }

        static void ConcealedPumpkin(LevelData level, Cell cell)
        {
            var board = new BoardModel(level, (uint)level.tileSeed);
            var stock = new BoosterInventory { hammer = 8 };
            int count = board.Goals["pumpkin"];
            for (int i = 0; i < 3; i++)
            {
                var hit = board.UseBooster(BoosterKind.Hammer, cell.x, cell.y, stock);
                Check(hit.accepted, "The Hammer missed the foliage over a Pumpkin");
                var first = hit.steps.First(s => s.kind == "booster");
                var exposed = first.created.FirstOrDefault(p => p.family == "pumpkin" && p.x == cell.x && p.y == cell.y);
                if (exposed == null) continue;
                Check(exposed.hp == 2 && !first.damage.Any(d => d.id == exposed.id) &&
                    first.after.goals.First(g => g.family == "pumpkin").count == count, "Foliage contact also collected its Pumpkin");
                return;
            }
            throw new InvalidOperationException("The concealed Pumpkin never became exposed");
        }

        // Isolate the final color contact so every authored vault footprint,
        // including both on 135, is tested with a second hit in that same wave.
        static void ContainerPayload(LevelData level, int x, int y)
        {
            var board = new BoardModel(level, (uint)level.tileSeed);
            var cover = board.At(x, y);
            var step = new BoardStep { kind = "power", before = board.Snapshot() };
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var begin = typeof(BoardModel).GetMethod("BeginLayerContact", flags);
            var collect = typeof(BoardModel).GetMethod("CollectSafeColor", flags);
            var hit = typeof(BoardModel).GetMethod("Hit", flags);
            const string wave = "container-color-contact";
            begin.Invoke(board, new object[] { step, wave });
            for (int i = 0; i < 500 && board.At(x,y)?.id == cover.id; i++)
                collect.Invoke(board, new object[] { cover.color, step, .1f });
            Check(board.At(x,y)?.id != cover.id, "Container did not open on " + level.globalLevel);
            var coin = step.created.First(p => p.family == "coin" && step.before.pieces.Any(old =>
                old.x == p.x && old.y == p.y && (old.id == cover.id || old.ownerId == cover.id)));
            int before = board.Goals["coin"];
            hit.Invoke(board, new object[] { board.At(coin.x,coin.y), step, .2f, wave, true, -1 });
            Check(board.Goals["coin"] == before && board.At(coin.x,coin.y)?.id == coin.id, "The opening wave consumed a hidden coin");
            board = BoardModel.FromCheckpoint(level, board.Checkpoint());
            var next = board.UseBooster(BoosterKind.Hammer, coin.x, coin.y, new BoosterInventory());
            Check(next.accepted && board.Goals["coin"] < before, "A later hit could not collect the exposed coin");
        }

        public static void Run()
        {
            var survey = new Survey { unity = Application.unityVersion };
            try
            {
                KnightOverSoil();
                RocketOverSoil();
                ToolEffectsOnEmptyMud();
                foreach (int level in Enumerable.Range(1, 150)) survey.levels.Add(Inspect(level));
            }
            catch (Exception error)
            {
                survey.error = error.ToString();
                Debug.LogException(error);
            }
            File.WriteAllText(Path.Combine(Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_OUTPUT"),
                "AllLevels.json"), JsonUtility.ToJson(survey, true));
            EditorApplication.Exit(string.IsNullOrEmpty(survey.error) ? 0 : 1);
        }
    }
}
#endif
