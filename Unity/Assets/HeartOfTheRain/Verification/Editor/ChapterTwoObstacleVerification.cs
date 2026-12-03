#if UNITY_EDITOR
using System;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class ChapterTwoObstacleVerification
    {
        static LevelData Fixture(bool drop = false, bool hole = false)
        {
            var tiles = new[,]
            {
                { 1, 4, 5, 2, 1 },
                { 4, 1, -1, 5, 4 },
                { 1, 2, -1, 4, 2 },
                { 5, 1, 2, 1, 4 }
            };
            var mask = Enumerable.Range(0, 20).Select(key => new Cell(key % 5, key / 5))
                .Where(cell => !hole || cell.x != 3 || cell.y != 2).ToArray();
            return new LevelData
            {
                id = "C02_L051", globalLevel = 51, columns = 5, rows = 4, tileSeed = 739,
                movesProposal = 12, tilePaletteVersion = 1, activeColors = new[] { 1, 2, 4, 5 },
                activeCells = mask, spawnPoints = mask.Where(cell => cell.y == 3).ToArray(),
                initialTiles = mask.Where(cell => tiles[cell.y, cell.x] >= 0)
                    .Select(cell => new GemCell { x = cell.x, y = cell.y, color = tiles[cell.y, cell.x] }).ToArray(),
                obstacles = new[]
                {
                    new ObstacleCell { family = "ironseal", x = 2, y = drop ? 2 : 1, hp = 2 },
                    new ObstacleCell { family = "millcart", x = 2, y = drop ? 1 : 2, hp = 1 }
                },
                goals = new[] { new Goal { family = "ironseal", count = 1 }, new Goal { family = "millcart", count = 1 } }
            };
        }

        static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        static LevelData SweepFixture(int endCrateHp = 2)
        {
            var level = Fixture();
            var tiles = new[,]
            {
                { 1, 4, 5, 2, 1, 4, 5, 2, 4 },
                { 4, 1, 2, 5, 4, 1, 2, 5, 1 },
                { 1, 2, -1, -1, 4, -1, 2, 4, 5 },
                { 5, 1, 2, 1, 5, 2, 5, 1, 2 }
            };
            level.columns = 9;
            level.anchoredCrates = true;
            level.millCartCrateSweep = true;
            level.activeCells = Enumerable.Range(0, 36).Select(key => new Cell(key % 9, key / 9)).ToArray();
            level.spawnPoints = level.activeCells.Where(cell => cell.y == 3).ToArray();
            level.initialTiles = level.activeCells.Where(cell => tiles[cell.y, cell.x] >= 0)
                .Select(cell => new GemCell { x = cell.x, y = cell.y, color = tiles[cell.y, cell.x] }).ToArray();
            level.obstacles = new[]
            {
                new ObstacleCell { family = "millcart", x = 2, y = 2, hp = 1 },
                new ObstacleCell { family = "crate", x = 3, y = 2, hp = 1 },
                new ObstacleCell { family = "crate", x = 5, y = 2, hp = endCrateHp }
            };
            level.goals = new[] { new Goal { family = "crate", count = 2 }, new Goal { family = "millcart", count = 1 } };
            return level;
        }

        static Piece InSnapshot(BoardSnapshot board, int x, int y) =>
            board.pieces.SingleOrDefault(piece => piece.x == x && piece.y == y);

        static void CheckCrateSweep()
        {
            var board = new BoardModel(SweepFixture());
            board.ValidateCampaignOpening();
            var turn = board.Swap(0, 2, 1, 2);
            Check(turn.accepted, "The crate-sweep opening swap must be legal.");
            var roll = turn.steps.Single(step => step.kind == "cartTravel");
            var motion = roll.motion.Single();
            Check(motion.fromX == 2 && motion.toX == 4 && motion.toY == 2, "A surviving crate must stop the cart in the preceding cell.");
            Check(roll.damage.Count == 2 && roll.damage[0].x == 3 && roll.damage[0].afterHP == 0 &&
                roll.damage[1].x == 5 && roll.damage[1].beforeHP == 2 && roll.damage[1].afterHP == 1 &&
                roll.damage[0].time < roll.damage[1].time, "The cart must hit each crate once in travel order.");
            Check(InSnapshot(roll.after, 5, 2)?.hp == 1 && InSnapshot(roll.after, 6, 2)?.family == "gem" &&
                roll.after.goals.Single(goal => goal.family == "crate").count == 1 &&
                roll.after.goals.Single(goal => goal.family == "millcart").count == 1,
                "A crate hit counts only the destroyed crate and leaves later cells alone.");

            var fullRoute = new BoardModel(SweepFixture(endCrateHp: 1));
            var sweep = fullRoute.Swap(0, 2, 1, 2).steps.Single(step => step.kind == "cartTravel");
            Check(sweep.motion.Single().toX == 7 && sweep.damage.Count == 2 && sweep.damage.All(hit => hit.afterHP == 0) &&
                InSnapshot(sweep.after, 8, 2)?.family == "gem", "The cart can sweep through both crates, up to five cells.");

            var nearBlocker = SweepFixture();
            nearBlocker.obstacles.Single(obstacle => obstacle.x == 3).hp = 2;
            var braked = new BoardModel(nearBlocker).Swap(0, 2, 1, 2).steps.Single(step => step.kind == "cartTravel");
            Check(braked.motion.Count == 0 && braked.damage.Single().x == 3 && InSnapshot(braked.after, 2, 2)?.family == "millcart",
                "A neighboring reinforced crate takes one hit without cart travel.");
        }

        static void CheckProtectedCart()
        {
            var board = new BoardModel(SweepFixture());
            var stock = new BoosterInventory { hammer = 1 };
            Check(!board.UseBooster(BoosterKind.Hammer, 2, 2, stock).accepted && stock.hammer == 1,
                "An attempted Hammer hit on the cart must retain the tool.");
            Check(board.InjectReviewPower(0, 2, 4), "Could not place the control Rocket next to the protected cart.");
            var power = board.Tap(0, 2);
            var powerStep = power.steps.First(step => step.kind == "power");
            Check(power.accepted && powerStep.damage.All(hit => hit.family != "millcart") &&
                InSnapshot(powerStep.after, 2, 2)?.family == "millcart", "A Rocket must leave the cart intact while clearing its route.");

            var drop = Fixture(drop: true);
            drop.millCartCrateSweep = true;
            var exiting = new BoardModel(drop);
            var delivery = exiting.UseBooster(BoosterKind.Hammer, 2, 0, stock);
            Check(delivery.accepted && stock.hammer == 0 && exiting.Goals["millcart"] == 0 &&
                delivery.steps.Count(step => step.kind == "cartExit") == 1, "Clearing the space below still delivers the cart once.");
        }

        static void CheckGuidedCartSwap()
        {
            var level = SweepFixture();
            Check(new BoardModel(level).LegalSwaps().Any(pair => pair[0].x == 4 && pair[0].y == 0 && pair[1].x == 5 && pair[1].y == 0),
                "The test requires an otherwise valid alternate swap.");
            level.millCartOpeningSwap = new[] { new Cell(0, 2), new Cell(1, 2) };
            var board = new BoardModel(level);
            board = BoardModel.FromCheckpoint(level, board.Checkpoint());
            var stock = new BoosterInventory { hammer = 1 };
            Check(board.MillCartOpeningPending && board.LegalSwaps().Count == 1 &&
                !board.Swap(4, 0, 5, 0).accepted && !board.Tap(5, 2).accepted &&
                !board.UseBooster(BoosterKind.Hammer, 3, 2, stock).accepted && stock.hammer == 1 && board.Turn == 0 &&
                board.Moves == level.movesProposal, "Blocked lesson actions must leave moves and stock untouched.");
            Check(board.Swap(1, 2, 0, 2).accepted && board.Turn == 1 && board.Moves == level.movesProposal - 1 &&
                !BoardModel.FromCheckpoint(level, board.Checkpoint()).MillCartOpeningPending,
                "The highlighted swap accepts either direction and finishes the lesson across restore.");
        }

        static void CheckReferenceFullRowSweep()
        {
            var palette = new[] { 1, 2, 4, 5 };
            var mask = Enumerable.Range(0, 81).Select(key => new Cell(key % 9, key / 9)).ToArray();
            var level = new LevelData
            {
                id = "C02_L051", globalLevel = 51, columns = 9, rows = 9, tileSeed = 51023,
                movesProposal = 23, tilePaletteVersion = 1, activeColors = palette,
                chapterTwoReferenceVersion = 1, millCartSweepVersion = 1,
                millCartCrateSweep = true, anchoredCrates = true,
                millCartOpeningSwap = new[] { new Cell(7, 7), new Cell(8, 7) },
                activeCells = mask, spawnPoints = mask.Where(cell => cell.y == 8).ToArray(),
                initialTiles = mask.Where(cell => cell.y >= 4 && cell.y <= 7).Select(cell =>
                    new GemCell { x = cell.x, y = cell.y, color = palette[(cell.x + 2 * cell.y) % 4] }).ToArray(),
                obstacles = mask.Where(cell => cell.y < 4 || cell.y == 8 && cell.x < 8).Select(cell =>
                    new ObstacleCell { x = cell.x, y = cell.y, family = "crate", hp = cell.y == 8 ? 1 : 2 })
                    .Append(new ObstacleCell { x = 8, y = 8, family = "millcart", hp = 1 }).ToArray(),
                goals = new[] { new Goal { family = "crate", count = 44 }, new Goal { family = "millcart", count = 1 } }
            };
            level.initialTiles.Single(cell => cell.x == 8 && cell.y == 4).color = 2;
            level.initialTiles.Single(cell => cell.x == 8 && cell.y == 5).color = 1;
            level.initialTiles.Single(cell => cell.x == 8 && cell.y == 6).color = 1;
            level.initialTiles.Single(cell => cell.x == 8 && cell.y == 7).color = 4;
            level.initialTiles.Single(cell => cell.x == 7 && cell.y == 7).color = 1;

            var board = new BoardModel(level);
            board.ValidateCampaignOpening();
            var savedOpening = board.Checkpoint();
            board = BoardModel.FromCheckpoint(level, savedOpening);
            var turn = board.Swap(7, 7, 8, 7);
            Check(turn.accepted, "The reference opening must accept the highlighted match below the cart.");
            var sweep = turn.steps.First(step => step.kind == "cartTravel");
            var motion = sweep.motion.Single();
            Check(motion.fromX == 8 && motion.toX == 0 && motion.fromY == 8 && motion.toY == 8,
                "The reference cart must traverse all eight cells from right to left.");
            Check(sweep.damage.Select(hit => hit.x).SequenceEqual(Enumerable.Range(0, 8).Reverse()) &&
                sweep.damage.All(hit => hit.family == "crate" && hit.beforeHP == 1 && hit.afterHP == 0) &&
                sweep.damage.Zip(sweep.damage.Skip(1), (before, after) => before.time < after.time).All(ordered => ordered),
                "The full-row sweep must destroy all eight top crates once, in contact order.");
            Check(sweep.after.pieces.Count(piece => piece.family == "crate" && piece.hp == 2) == 36 &&
                sweep.after.goals.Single(goal => goal.family == "crate").count == 36 &&
                sweep.after.goals.Single(goal => goal.family == "millcart").count == 1,
                "The opening sweep must retain all 36 reinforced bottom crates and the cart objective.");
            Check(!BoardModel.FromCheckpoint(level, board.Checkpoint()).MillCartOpeningPending,
                "Restoring after the full-row sweep must not repeat the guided opening.");

            var laterCourse = JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(level));
            laterCourse.id = "C02_L088";
            laterCourse.globalLevel = 88;
            Check(new BoardModel(laterCourse).Swap(7, 7, 8, 7).accepted,
                "The versioned reference cart rules must also support later Chapter 2 courses.");
        }

        static LevelData EggSweepFixture()
        {
            var level = Fixture();
            var tiles = new[,]
            {
                { 1, 4, 5, 2, 2, 4, 5, 2, 4 },
                { 4, 1, 2, 5, 1, 2, 1, 5, 1 },
                { 1, -1, -1, -1, 1, -1, -1, -1, 5 },
                { 5, 1, 2, 1, 4, 2, 5, 1, 2 },
                { 1, 4, 5, 2, 1, 4, 5, 2, 4 }
            };
            level.id = "C02_L052";
            level.globalLevel = 52;
            level.columns = 9;
            level.rows = 5;
            level.fallingEggs = true;
            level.millCartEggSweep = true;
            level.millCartOpeningSwap = new[] { new Cell(4, 3), new Cell(4, 4) };
            level.activeCells = Enumerable.Range(0, 45).Select(key => new Cell(key % 9, key / 9)).ToArray();
            level.spawnPoints = level.activeCells.Where(cell => cell.y == 4).ToArray();
            level.initialTiles = level.activeCells.Where(cell => tiles[cell.y, cell.x] >= 0)
                .Select(cell => new GemCell { x = cell.x, y = cell.y, color = tiles[cell.y, cell.x] }).ToArray();
            level.obstacles = new[]
            {
                new ObstacleCell { family = "millcart", x = 3, y = 2, hp = 1 },
                new ObstacleCell { family = "millcart", x = 5, y = 2, hp = 1 },
                new ObstacleCell { family = "egg", x = 1, y = 2, hp = 1 },
                new ObstacleCell { family = "egg", x = 2, y = 2, hp = 1 },
                new ObstacleCell { family = "egg", x = 6, y = 2, hp = 1 },
                new ObstacleCell { family = "egg", x = 7, y = 2, hp = 2 }
            };
            level.goals = new[] { new Goal { family = "egg", count = 4 }, new Goal { family = "millcart", count = 2 } };
            return level;
        }

        static void CheckEggSweep()
        {
            var board = new BoardModel(EggSweepFixture());
            board.ValidateCampaignOpening();
            Check(board.MillCartOpeningPending && board.LegalSwaps().Count == 1, "The egg course must use its guided opening.");
            var turn = board.Swap(4, 3, 4, 4);
            var rolls = turn.steps.Where(step => step.kind == "cartTravel").ToArray();
            Check(turn.accepted && rolls.Length == 2 && !board.MillCartOpeningPending, "The guided match must trigger both carts once.");
            var left = rolls.Single(step => step.motion.Single().fromX == 3);
            var right = rolls.Single(step => step.motion.Single().fromX == 5);
            Check(left.motion.Single().toX == 0 && right.motion.Single().toX == 6 &&
                rolls.SelectMany(step => step.damage).All(hit => hit.family == "egg"), "The two carts must roll outward through eligible eggs.");
            Check(left.damage.Select(hit => hit.x).SequenceEqual(new[] { 2, 1 }) &&
                right.damage.Select(hit => hit.x).SequenceEqual(new[] { 6, 7 }) &&
                InSnapshot(right.after, 7, 2)?.hp == 1 && InSnapshot(right.after, 8, 2)?.family == "gem",
                "The left cart clears both eggs and the right stops before the surviving egg.");

            var crateBlocker = EggSweepFixture();
            crateBlocker.obstacles.Single(obstacle => obstacle.x == 1).family = "crate";
            crateBlocker.goals[0].count--;
            crateBlocker.goals = crateBlocker.goals.Append(new Goal { family = "crate", count = 1 }).ToArray();
            var mixed = new BoardModel(crateBlocker).Swap(4, 3, 4, 4).steps.Single(step => step.kind == "cartTravel" && step.motion.Single().fromX == 3);
            Check(mixed.motion.Single().toX == 2 && InSnapshot(mixed.after, 1, 2)?.family == "crate" &&
                mixed.damage.All(hit => hit.family != "crate"), "The egg course stops before a wooden crate without striking it.");

            var drop = Fixture(drop: true);
            drop.id = "C02_L052";
            drop.globalLevel = 52;
            drop.millCartEggSweep = true;
            drop.initialTiles.Single(tile => tile.x == 0 && tile.y == 0).color = 5;
            drop.initialTiles.Single(tile => tile.x == 1 && tile.y == 0).color = 2;
            drop.initialTiles.Single(tile => tile.x == 1 && tile.y == 1).color = 5;
            var exiting = new BoardModel(drop);
            var stock = new BoosterInventory { hammer = 1 };
            Check(!exiting.UseBooster(BoosterKind.Hammer, 2, 1, stock).accepted && stock.hammer == 1,
                "A direct Hammer must preserve the egg-course cart and tool stock.");
            var delivery = exiting.Swap(1, 0, 1, 1);
            Check(delivery.accepted && delivery.steps.All(step => step.kind != "cartTravel") &&
                delivery.steps.Count(step => step.kind == "cartExit") == 1 && exiting.Goals["millcart"] == 0,
                "A match directly below the cart uses gravity and delivers it once.");
        }

        static void CheckCartDropFromMatch()
        {
            var level = Fixture(drop: true);
            level.millCartCrateSweep = true;
            var lowerRow = new[] { 1, 1, 2, 1, 4 };
            foreach (var gem in level.initialTiles.Where(gem => gem.y == 0)) gem.color = lowerRow[gem.x];
            var board = new BoardModel(level);
            board.ValidateCampaignOpening();
            var turn = board.Swap(3, 0, 2, 0);
            Check(turn.accepted && turn.steps.All(step => step.kind != "cartTravel") &&
                turn.steps.Count(step => step.kind == "cartExit") == 1 && board.Goals["millcart"] == 0,
                "Clearing the tile immediately below the cart must drop it to the exit instead of rolling sideways.");
        }

        static void CheckRoll()
        {
            var board = new BoardModel(Fixture());
            board.ValidateCampaignOpening();
            int cartId = board.At(2, 2).id;
            Check(board.At(2, 2).FallsIn(board.Level) && !board.At(2, 2).Swappable, "Cart must fall but cannot be swapped.");
            Check(!board.At(2, 1).FallsIn(board.Level), "Iron Seal must hold its cell.");
            var turn = board.Swap(0, 2, 1, 2);
            Check(turn.accepted, "The opening match must be legal.");

            var roll = turn.steps.Single(step => step.kind == "cartTravel");
            var movement = roll.motion.Single();
            Check(movement.id == cartId && movement.fromX == 2 && movement.toX == 4 &&
                movement.fromY == 2 && movement.toY == 2 && !movement.spawned, "Roll must move two cells away from the match.");
            Check(roll.removed.Count == 2 && roll.removed.All(removal => removal.cause == "cart" && removal.piece.family == "gem") &&
                roll.after.goals.Single(goal => goal.family == "millcart").count == 1, "Roll clears ordinary tiles without collecting the cart.");
            Check(turn.steps.SelectMany(step => step.damage).All(hit => hit.family != "ironseal") &&
                board.At(2, 1).hp == 2, "Ordinary matches beside the iron seal must not damage it.");

            var blocked = new BoardModel(Fixture(hole: true));
            var blockedTurn = blocked.Swap(0, 2, 1, 2);
            Check(blockedTurn.accepted && blockedTurn.steps.TakeWhile(step => step.kind != "gravity")
                .All(step => step.kind != "cartTravel"), "A cart cannot cross a mask hole.");
        }

        static void CheckGoalSettlement()
        {
            var board = new BoardModel(Fixture(drop: true));
            int cartId = board.At(2, 1).id;
            var stock = new BoosterInventory { hammer = 2 };
            var drop = board.UseBooster(BoosterKind.Hammer, 2, 0, stock);
            Check(drop.accepted && stock.hammer == 1, "The accepted Hammer should spend exactly one unit.");
            Check(drop.steps.Where(step => step.kind == "gravity").SelectMany(step => step.motion)
                .Any(motion => motion.id == cartId && motion.toX == 2 && motion.toY == 0 && !motion.spawned), "Cart must fall into the lane's bottom cell.");
            Check(drop.steps.Single(step => step.kind == "cartExit").removed.Single().piece.id == cartId &&
                board.Goals["millcart"] == 0, "Cart arrival settles one goal in its own step.");
            var restored = BoardModel.FromCheckpoint(board.Level, board.Checkpoint());
            Check(restored.Goals["millcart"] == 0 && restored.Pieces.Values.All(piece => piece.id != cartId),
                "A restored board must not resurrect the collected cart.");

            var direct = new BoardModel(Fixture());
            Check(direct.InjectReviewPower(0, 1, 4), "Could not place the control Rocket.");
            var power = direct.Tap(0, 1);
            var hits = power.steps.SelectMany(step => step.damage).Where(hit => hit.family == "ironseal").ToArray();
            Check(power.accepted && hits.Length == 1 && hits[0].beforeHP == 2 && hits[0].afterHP == 1 &&
                direct.Goals["ironseal"] == 1, "One direct Rocket contact cracks the Iron Seal without collecting it.");
            var hammer = direct.UseBooster(BoosterKind.Hammer, 2, 1, stock);
            Check(hammer.accepted && stock.hammer == 0 && direct.Goals["ironseal"] == 0,
                "A second direct contact clears the seal and consumes the targeted tool once.");

            var cart = new BoardModel(Fixture());
            var directCart = cart.UseBooster(BoosterKind.Hammer, 2, 2, new BoosterInventory { hammer = 1 });
            Check(directCart.accepted && cart.Goals["millcart"] == 0 &&
                directCart.steps.All(step => step.kind != "cartExit"), "A direct hit may break the cart without its exit step.");
        }

        public static void Run()
        {
            try
            {
                CheckRoll();
                CheckGoalSettlement();
                CheckCrateSweep();
                CheckProtectedCart();
                CheckGuidedCartSwap();
                CheckReferenceFullRowSweep();
                CheckEggSweep();
            CheckCartDropFromMatch();
                Debug.Log("PASS_CHAPTER_TWO_OBSTACLES");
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
