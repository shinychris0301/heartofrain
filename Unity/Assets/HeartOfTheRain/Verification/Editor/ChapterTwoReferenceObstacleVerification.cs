#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class ChapterTwoReferenceObstacleVerification
    {
        static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        static LevelData Isolated(string family, int hp)
        {
            var cells = Enumerable.Range(0, 36).Select(key => new Cell(key % 6, key / 6)).ToArray();
            return new LevelData
            {
                id = "C02_L091", globalLevel = 91, columns = 6, rows = 6,
                chapterTwoReferenceVersion = 1, tileSeed = 91, movesProposal = 20,
                tilePaletteVersion = 1, activeColors = new[] { 1, 2, 4, 5 },
                activeCells = cells, initialTiles = Array.Empty<GemCell>(), spawnPoints = Array.Empty<Cell>(),
                initialPowerUps = new[] { new OpeningPowerCell { x = 0, y = 0, kind = 4 } },
                obstacles = new[] { new ObstacleCell { x = 3, y = 3, family = family, hp = hp } },
                goals = new[] { new Goal { family = family == "swordrack" ? "sword" : family, count = family == "swordrack" ? 10 : 1 } }
            };
        }

        static void CheckPumpkin()
        {
            var level = Isolated("pumpkin", 2);
            level.obstacles.Single().y = 0;
            var board = new BoardModel(level);
            Check(board.At(3, 0).FallsIn(level), "Versioned reference Pumpkins must use the existing falling-piece transport.");
            var stock = new BoosterInventory { hammer = 2 };
            var first = board.UseBooster(BoosterKind.Hammer, 3, 0, stock);
            var firstHit = first.steps.First(step => step.kind == "booster");
            Check(first.accepted && firstHit.damage.Single().beforeHP == 2 && firstHit.damage.Single().afterHP == 1 &&
                firstHit.removed.Count == 0 && board.Goals["pumpkin"] == 1,
                "First Pumpkin contact must reveal the damaged stage without awarding the goal.");
            board = BoardModel.FromCheckpoint(level, board.Checkpoint());
            Check(board.At(3, 0)?.hp == 1, "Pumpkin damage must survive checkpoint restoration.");
            var second = board.UseBooster(BoosterKind.Hammer, 3, 0, stock);
            Check(second.accepted && second.steps.First(step => step.kind == "booster").removed.Count == 1 &&
                board.At(3, 0) == null && board.Goals["pumpkin"] == 0 && board.Status == "Won" && stock.hammer == 0,
                "Second Pumpkin contact must remove the blocker and award its goal once.");

            var colors = new[,] { { 1, 5, 4, 2, 4 }, { 2, 5, 2, 2, 5 }, { 4, 2, -1, 1, 4 },
                { 1, 2, 2, 5, 1 }, { 4, 5, 2, 5, 2 } };
            var adjacent = Isolated("pumpkin", 2);
            adjacent.columns = adjacent.rows = 5;
            adjacent.activeCells = Enumerable.Range(0, 25).Select(key => new Cell(key % 5, key / 5)).ToArray();
            adjacent.spawnPoints = adjacent.activeCells.Where(cell => cell.y == 4).ToArray();
            adjacent.initialPowerUps = Array.Empty<OpeningPowerCell>();
            adjacent.initialTiles = adjacent.activeCells.Where(cell => colors[cell.y, cell.x] >= 0).Select(cell =>
                new GemCell { x = cell.x, y = cell.y, color = colors[cell.y, cell.x] }).ToArray();
            adjacent.obstacles.Single().x = adjacent.obstacles.Single().y = 2;
            var match = new BoardModel(adjacent).Swap(0, 1, 1, 1).steps.First(item => item.kind == "match");
            Check(match.damage.Count(item => item.family == "pumpkin") == 1 &&
                match.damage.Single(item => item.family == "pumpkin").afterHP == 1,
                "An ordinary match touching two Pumpkin faces must damage it once.");

            level.chapterTwoReferenceVersion = 0;
            bool rejected = false;
            try { new BoardModel(level); } catch (ArgumentException) { rejected = true; }
            Check(rejected, "Pumpkin rules must not become available to unversioned levels.");
        }

        internal static void CheckSwordRack()
        {
            var level = Isolated("swordrack", 11);
            var board = new BoardModel(level);
            var stock = new BoosterInventory { hammer = 10, ram = 1 };
            var opening = board.UseBooster(BoosterKind.Ram, 3, 3, stock);
            var step = opening.steps.First(item => item.kind == "booster");
            Check(opening.accepted && step.damage.Count == 1 && step.damage.Single().beforeHP == 11 &&
                step.damage.Single().afterHP == 10 && step.collections.Count == 0 && board.Goals["sword"] == 10,
                "A broad contact must open the shared rack once without collecting a sword.");
            Check(board.Pieces.Values.Count(piece => piece.family == "swordrack" && piece.hp == 10) == 4 &&
                board.Pieces.Values.Where(piece => piece.family == "swordrack").All(piece => !piece.FallsIn(level)),
                "An open rack must retain four fixed cells with synchronized damage.");

            var damaged = board.Checkpoint();
            damaged.board.pieces = damaged.board.pieces.Where(piece => piece.x != 4 || piece.y != 4).ToArray();
            bool rejected = false;
            try { BoardModel.FromCheckpoint(level, damaged); } catch (InvalidOperationException) { rejected = true; }
            Check(rejected, "A checkpoint missing one Sword Rack cell must be rejected.");

            for (int remaining = 10; remaining > 0; remaining--)
            {
                board = BoardModel.FromCheckpoint(level, board.Checkpoint());
                int x = 3 + remaining % 2, y = 3 + remaining / 2 % 2;
                var turn = board.UseBooster(BoosterKind.Hammer, x, y, stock);
                step = turn.steps.First(item => item.kind == "booster");
                Check(turn.accepted && step.damage.Count == 1 && step.collections.Count(item => item.family == "sword") == 1 &&
                    step.damage.Single().beforeHP == remaining && step.damage.Single().afterHP == remaining - 1 &&
                    board.Goals["sword"] == remaining - 1,
                    "Each distinct contact on any rack member must collect one remaining sword.");
                Check(board.Pieces.Values.Count(piece => piece.family == "swordrack") == (remaining == 1 ? 0 : 4),
                    "The shared rack must retire all four cells together after its final sword.");
                var flight = step.collections.Single(item => item.family == "sword");
                var presentation = new BoardPresentation { ReferenceChapterTwo = true, columns = level.columns, rows = level.rows };
                presentation.Add(step, 0);
                var before = presentation.Sample(step, step.before, flight.launch - .001f, 0)
                    .Where(sprite => sprite.key == "sword_1" && !sprite.uiOverlay).Select(sprite => sprite.Copy()).ToArray();
                var atLaunch = presentation.Sample(step, step.before, flight.launch, 0)
                    .Where(sprite => sprite.key == "sword_1").ToArray();
                var flying = atLaunch.Single(sprite => sprite.uiOverlay);
                Check(before.Length == remaining && atLaunch.Length == remaining &&
                    before.Count(sprite => Mathf.Approximately(sprite.x, flying.x) && Mathf.Approximately(sprite.y, flying.y) &&
                        Mathf.Approximately(sprite.sx, flying.sx) && Mathf.Approximately(sprite.sy, flying.sy)) == 1 &&
                    atLaunch.All(sprite => sprite.uiOverlay || !Mathf.Approximately(sprite.x, flying.x) || !Mathf.Approximately(sprite.y, flying.y)),
                    "A flying sword must preserve the position and scale of the visible sword it replaces at launch.");
            }
            Check(board.Status == "Won" && board.Moves == level.movesProposal && stock.hammer == 0,
                "Rack tools must preserve the move budget and settle exactly ten sword collections.");
            board = BoardModel.FromCheckpoint(level, board.Checkpoint());
            Check(board.Goals["sword"] == 0 && board.Pieces.Values.All(piece => piece.family != "swordrack"),
                "Restoring a retired rack must not restore swords.");
        }

        static void CheckEmeraldOrientations()
        {
            foreach (bool horizontal in new[] { false, true })
                foreach (bool reverse in new[] { false, true })
                    foreach (int length in new[] { 1, 2, 3, 6, 11 })
                    {
                        var level = Isolated("emerald", length);
                        level.columns = level.rows = 12;
                        level.activeCells = Enumerable.Range(0, 144).Select(key => new Cell(key % 12, key / 12)).ToArray();
                        var root = level.obstacles.Single();
                        root.horizontal = horizontal; root.reverse = reverse;
                        root.x = horizontal && reverse ? 11 : 1;
                        root.y = !horizontal && reverse ? 11 : 1;
                        var board = new BoardModel(level);
                        Check(board.Pieces.Values.Count(piece => piece.family == "emerald") == length,
                            "Reference Emerald footprint must match its authored section count and orientation.");
                        var stock = new BoosterInventory { hammer = 1 };
                        var turn = board.UseBooster(BoosterKind.Hammer, root.x, root.y, stock);
                        Check(turn.accepted && board.Pieces.Values.Count(piece => piece.family == "emerald") == length - 1 &&
                            board.Goals["emerald"] == (length == 1 ? 0 : 1),
                            "Reference Emerald contact must remove one end section while retaining the root orientation.");
                        BoardModel.FromCheckpoint(level, board.Checkpoint()).Validate();
                    }
        }

        static void CheckGapRefill()
        {
            var level = Isolated("crate", 1);
            level.globalLevel = 77; level.id = "C02_L077";
            level.anchoredCrates = true;
            level.activeCells = level.activeCells.Where(cell => cell.y != 2).ToArray();
            level.spawnPoints = level.activeCells.Where(cell => cell.y == 5).ToArray();
            level.obstacles.Single().x = 3; level.obstacles.Single().y = 1;
            level.initialTiles = new[] { new GemCell { x = 3, y = 4, color = 1 } };
            var board = new BoardModel(level);
            int fallingId = board.At(3, 4).id;
            var turn = board.UseBooster(BoosterKind.Hammer, 3, 1, new BoosterInventory { hammer = 1 });
            var falling = turn.steps.Where(step => step.kind == "gravity").SelectMany(step => step.motion).ToArray();
            Check(turn.accepted && falling.Any(motion => motion.id == fallingId && motion.fromY == 4 && motion.toY < 2),
                "An existing tile must descend through an inactive mask row into the lower bank.");
            Check(falling.Where(motion => motion.spawned).All(motion => motion.fromY >= 6 && motion.fromX == motion.toX) &&
                falling.Any(motion => motion.spawned && motion.toY < 2),
                "Lower-bank replacement tiles must enter above the real board top and cross the mask gap.");
            Check(turn.steps.All(step => step.after.pieces.All(piece => piece.y != 2)),
                "Gravity must never create an occupant on an inactive gap cell.");
            BoardModel.FromCheckpoint(level, board.Checkpoint()).Validate();
        }

        static void CheckMixedCartRoute()
        {
            var colors = new[,] { { 1, 4, 5, 2, 1, 4, 5, 2, 4 }, { 4, 1, 2, 5, 4, 1, 2, 5, 1 },
                { 1, 2, -1, -1, -1, -1, 2, 4, 5 }, { 5, 1, 2, 1, 5, 2, 5, 1, 2 } };
            var cells = Enumerable.Range(0, 36).Select(key => new Cell(key % 9, key / 9)).ToArray();
            var level = new LevelData
            {
                id = "C02_L064", globalLevel = 64, columns = 9, rows = 4,
                chapterTwoReferenceVersion = 1, tileSeed = 739, movesProposal = 12,
                tilePaletteVersion = 1, activeColors = new[] { 1, 2, 4, 5 }, anchoredCrates = true,
                activeCells = cells, spawnPoints = cells.Where(cell => cell.y == 3).ToArray(),
                initialTiles = cells.Where(cell => colors[cell.y, cell.x] >= 0).Select(cell =>
                    new GemCell { x = cell.x, y = cell.y, color = colors[cell.y, cell.x] }).ToArray(),
                obstacles = new[] {
                    new ObstacleCell { x = 2, y = 2, family = "millcart", hp = 1 },
                    new ObstacleCell { x = 3, y = 2, family = "crate", hp = 1 },
                    new ObstacleCell { x = 4, y = 2, family = "egg", hp = 1 },
                    new ObstacleCell { x = 5, y = 2, family = "pumpkin", hp = 2 } },
                goals = new[] { new Goal { family = "millcart", count = 1 }, new Goal { family = "crate", count = 1 },
                    new Goal { family = "egg", count = 1 }, new Goal { family = "pumpkin", count = 1 } }
            };
            var turn = new BoardModel(level).Swap(0, 2, 1, 2);
            var sweep = turn.steps.First(step => step.kind == "cartTravel");
            Check(turn.accepted && sweep.motion.Single().fromX == 2 && sweep.motion.Single().toX == 4 &&
                sweep.damage.Select(hit => hit.family).SequenceEqual(new[] { "crate", "egg", "pumpkin" }) &&
                sweep.damage.Last().afterHP == 1 && sweep.after.pieces.Single(piece => piece.x == 5 && piece.y == 2).hp == 1,
                "A reference cart must pass cleared mixed blockers and stop after damaging a surviving Pumpkin.");
            var power = JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(level));
            power.initialPowerUps = new[] { new OpeningPowerCell { x = 5, y = 2, kind = 4 } };
            power.obstacles = power.obstacles.Where(piece => piece.family != "pumpkin").ToArray();
            power.goals = power.goals.Where(goal => goal.family != "pumpkin").ToArray();
            sweep = new BoardModel(power).Swap(0, 2, 1, 2).steps.First(step => step.kind == "cartTravel");
            Check(sweep.motion.Single().toX == 4 && sweep.after.pieces.Any(piece => piece.family == "power" && piece.x == 5 && piece.y == 2),
                "A reference cart must stop before an existing power instead of deleting it.");
        }

        static void CheckCurrentCourses()
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Verification/Campaign/Chapter2Draft"));
            foreach (int number in new[] { 51, 52 })
            {
                var level = JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(folder, $"C02_L{number:D3}.json")));
                var board = new BoardModel(level);
                board.ValidateCampaignOpening();
                var opening = board.Swap(level.millCartOpeningSwap[0].x, level.millCartOpeningSwap[0].y,
                    level.millCartOpeningSwap[1].x, level.millCartOpeningSwap[1].y);
                var sweeps = opening.steps.Where(step => step.kind == "cartTravel").Take(number == 51 ? 1 : 3).ToArray();
                Check(opening.accepted && sweeps.Length == (number == 51 ? 1 : 3) &&
                    sweeps.All(step => step.motion.Count == 1 && Math.Abs(step.motion[0].toX - step.motion[0].fromX) == (number == 51 ? 8 : 7)),
                    $"Current Level {number} must reproduce its reference opening sweep.");
                var replay = CampaignPlayerReview400.RecordDraftReplay(level, allowLoss: true);
                File.WriteAllText(Path.Combine(folder, $"ReferenceParity/Level{number}ModelDiagnostic.json"), JsonUtility.ToJson(replay, true));
                Check(replay.expectedStatus == "Won", $"Current Level {number} unaided authored-seed diagnostic failed: {replay.expectedStatus}.");
            }
        }

        static void CheckConcealedPumpkin()
        {
            var level = Isolated("violet", 1);
            level.id = "C02_L069"; level.globalLevel = 69;
            level.obstacles.Single().y = 0;
            level.concealedPumpkinCells = new[] { new Cell(3, 0) };
            level.goals = new[] { new Goal { family = "violet", count = 1 }, new Goal { family = "pumpkin", count = 1 } };
            var board = new BoardModel(level);
            board = BoardModel.FromCheckpoint(level, board.Checkpoint());
            Check(board.Goals["pumpkin"] == 1 && board.At(3, 0).family == "violet",
                "A concealed Pumpkin goal must survive restoring the intact foliage opening.");
            var stock = new BoosterInventory { hammer = 3 };
            var turn = board.UseBooster(BoosterKind.Hammer, 3, 0, stock);
            var step = turn.steps.First(item => item.kind == "booster");
            Check(turn.accepted && board.Goals["violet"] == 0 && board.Goals["pumpkin"] == 1 &&
                board.At(3, 0)?.family == "pumpkin" && board.At(3, 0).hp == 2 &&
                step.created.Single().family == "pumpkin",
                "Removing the cover must reveal one intact Pumpkin without collecting it.");
            string activation = step.damage.Single().activation;
            typeof(BoardModel).GetMethod("Hit", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(board,
                new object[] { board.At(3, 0), step, .9f, activation, true, -1 });
            Check(board.At(3, 0).hp == 2, "The cover's contact must not also damage the revealed Pumpkin.");
            int revealedId = board.At(3, 0).id;
            board = BoardModel.FromCheckpoint(level, board.Checkpoint());
            Check(board.At(3, 0).id == revealedId && board.At(3, 0).hp == 2,
                "Restoring after reveal must preserve the Pumpkin identity without spawning another payload.");
            board.UseBooster(BoosterKind.Hammer, 3, 0, stock);
            board.UseBooster(BoosterKind.Hammer, 3, 0, stock);
            Check(board.Goals["pumpkin"] == 0 && board.Status == "Won" && stock.hammer == 0,
                "Two later contacts must collect the revealed Pumpkin exactly once.");
            BoardModel.FromCheckpoint(level, board.Checkpoint()).Validate();

            var authored = Isolated("crate", 1);
            authored.initialPowerUps[0].kind = 21;
            Check(new BoardModel(authored).At(0, 0).power == 21, "Versioned native opening TNT must be instantiated as authored.");
            authored.chapterTwoReferenceVersion = 0;
            bool rejected = false;
            try { new BoardModel(authored); } catch (ArgumentException) { rejected = true; }
            Check(rejected, "The new authored TNT allowance must preserve unversioned opening-power restrictions.");
        }

        static void CheckPowerCoinExchange()
        {
            var level = Isolated("crate", 1);
            level.id = "C02_L095"; level.globalLevel = 95;
            level.obstacles = new[] { new ObstacleCell { x = 5, y = 5, family = "crate", hp = 1 },
                new ObstacleCell { x = 3, y = 1, family = "coin", hp = 1 },
                new ObstacleCell { x = 3, y = 2, family = "coin", hp = 1 },
                new ObstacleCell { x = 3, y = 3, family = "coin", hp = 1 } };
            level.goals = new[] { new Goal { family = "coin", count = 3 }, new Goal { family = "crate", count = 1 } };
            level.initialTiles = new[] { new GemCell { x = 2, y = 2, color = 1 }, new GemCell { x = 4, y = 3, color = 2 } };
            level.initialPowerUps = level.initialPowerUps.Append(new OpeningPowerCell { x = 2, y = 3, kind = 5 }).ToArray();
            var board = new BoardModel(level);
            int coinId = board.At(3, 3).id;
            Check(!board.Swap(3, 3, 4, 3).accepted && board.Moves == level.movesProposal,
                "An ordinary adjacent gem must not become a legal coin swap in a reference board.");
            Check(board.LegalSwaps().Any(pair => pair[0].x == 2 && pair[0].y == 3 && pair[1].x == 3 && pair[1].y == 3),
                "Reference hints must include a Rocket swap into an adjacent coin.");
            var turn = board.Swap(2, 3, 3, 3);
            var swap = turn.steps.First(step => step.kind == "swap");
            Check(turn.accepted && board.Moves == level.movesProposal - 1 &&
                swap.motion.Any(motion => motion.id == coinId && motion.fromX == 3 && motion.toX == 2) &&
                board.At(2, 3)?.family == "coin" && board.At(2, 3).id == coinId && board.Goals["coin"] == 1,
                "The coin must move into the Rocket origin while the vertical Rocket clears its destination column.");
            int moves = board.Moves;
            Check(!board.Swap(2, 3, 2, 2).accepted && board.Moves == moves,
                "Ordinary gems must remain unable to swap with coins.");
            board = BoardModel.FromCheckpoint(level, board.Checkpoint());
            Check(board.At(2, 3).id == coinId && board.Goals["coin"] == 1,
                "The exchanged coin and remaining objective must survive restoration.");
            level.chapterTwoReferenceVersion = 0;
            var legacy = new BoardModel(level);
            Check(!legacy.Swap(2, 3, 3, 3).accepted && legacy.Moves == level.movesProposal,
                "Unversioned boards must preserve their prior fixed-coin swap rule.");
        }

        static void CheckCoveredBedTransit()
        {
            var level = Isolated("violet", 2);
            level.fallingEggs = true;
            level.spawnPoints = level.activeCells.Where(cell => cell.y == 5).ToArray();
            level.initialTiles = new[] { new GemCell { x = 3, y = 4, color = 1 } };
            level.obstacles = new[] { new ObstacleCell { x = 3, y = 5, family = "violet", hp = 2 },
                new ObstacleCell { x = 3, y = 3, family = "egg", hp = 1 },
                new ObstacleCell { x = 3, y = 1, family = "crate", hp = 1 } };
            level.goals = new[] { new Goal { family = "violet", count = 1 }, new Goal { family = "egg", count = 1 },
                new Goal { family = "crate", count = 1 } };
            var board = new BoardModel(level);
            int egg = board.At(3, 3).id, gem = board.At(3, 4).id;
            var turn = board.UseBooster(BoosterKind.Hammer, 3, 1, new BoosterInventory { hammer = 1 });
            var fall = turn.steps.First(step => step.kind == "gravity");
            Check(turn.accepted && fall.motion.Any(motion => motion.id == egg && motion.toY == 0) &&
                fall.motion.Any(motion => motion.id == gem && motion.toY == 1) &&
                fall.motion.Any(motion => motion.spawned && motion.toX == 3 && motion.fromY >= 6) &&
                fall.after.pieces.Single(piece => piece.x == 3 && piece.y == 5).hp == 2,
                "Existing eggs and gems must fall beneath fixed beds, with replacement pieces born above the real entrance.");
            Check(fall.motion.Where(motion => motion.spawned).All(motion => motion.fromY >= 6) &&
                fall.motion.All(motion => motion.toX != 3 || motion.toY != 5),
                "Covered-bed transport must preserve the occupied bed and never use an internal refill source.");
            BoardModel.FromCheckpoint(level, board.Checkpoint()).Validate();

            level.obstacles[0].family = "ironseal";
            level.goals[0].family = "ironseal";
            fall = new BoardModel(level).UseBooster(BoosterKind.Hammer, 3, 1, new BoosterInventory { hammer = 1 })
                .steps.First(step => step.kind == "gravity");
            Check(fall.motion.All(motion => !motion.spawned || motion.toX != 3),
                "A fixed Iron Seal ceiling must still block direct births into the lower section.");
        }

        static void CheckReferenceGuardians()
        {
            foreach (int direction in new[] { 0, 1 })
            {
                var level = Isolated("laser", 3);
                level.guardianSealVersion442 = 1; level.guardianRayDirection452 = direction; level.laserPowerBarriers = true;
                level.obstacles[0].x = direction == 0 ? 4 : 1; level.obstacles[0].y = 2;
                level.initialPowerUps = new[] { new OpeningPowerCell { x = 0, y = 5, kind = 4 },
                    new OpeningPowerCell { x = 5, y = 5, kind = 5 } };
                var board = new BoardModel(level);
                var contact = typeof(BoardModel).GetMethod("InterceptFallingPower", BindingFlags.Instance | BindingFlags.NonPublic);
                int crossingX = direction == 0 ? 0 : 5, outsideX = direction == 0 ? 5 : 0;
                var step = new BoardStep { kind = "gravity", before = board.Snapshot() };
                bool intercepted = (bool)contact.Invoke(board, new object[] { board.At(crossingX, 5), (float)crossingX, 5f, (float)crossingX, 0f, step });
                Check(intercepted && step.laserInterceptions.Count == 1 && step.laserInterceptions[0].y == 2.5f &&
                    step.removed.Count == 1 && step.removed[0].cause == "laser_intercept",
                    "A reference Guardian must intercept a falling power on its authored side at the shared-row ray.");
                Check(!(bool)contact.Invoke(board, new object[] { board.At(outsideX, 5), (float)outsideX, 5f, (float)outsideX, 0f, step }),
                    "The same Guardian must leave a falling power on the opposite side untouched.");
                level.chapterTwoReferenceVersion = 0;
                bool rejected = false;
                try { new BoardModel(level); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "The generic Guardian footprint must require its explicit Chapter 2 reference version.");
            }
        }

        static void CheckFixedAuthoredPowerRetry()
        {
            var level = Isolated("crate", 1);
            level.retryOpeningStyle = "fixed"; level.retryOpeningSeeds = new[] { 200, 300 };
            level.initialPowerUps[0].kind = 21;
            var opening = new BoardModel(level);
            string snapshot = JsonUtility.ToJson(opening.Snapshot());
            foreach (int seed in level.retryOpeningSeeds)
            {
                var retry = new BoardModel(level, (uint)seed);
                Check(JsonUtility.ToJson(retry.Snapshot()) == snapshot && retry.Pieces.Values.Count(piece => piece.family == "power") == 1,
                    "A fixed reference retry must retain its authored TNT without requiring ordinary tiles or adding another power.");
                BoardModel.FromCheckpoint(level, retry.Checkpoint()).Validate();
            }
        }

        static void CheckReferenceEmeraldCasings()
        {
            foreach (bool horizontal in new[] { false, true })
                foreach (bool reverse in new[] { false, true })
                {
                    var level = Isolated("emerald", 3);
                    level.globalLevel = 58; level.id = "C02_L058"; level.emeraldSleeveLayers = 2;
                    var root = level.obstacles.Single();
                    root.x = horizontal && reverse ? 4 : 1; root.y = !horizontal && reverse ? 4 : 1;
                    root.horizontal = horizontal; root.reverse = reverse; root.color = 3;
                    var board = new BoardModel(level);
                    var stock = new BoosterInventory { hammer = 3 };
                    for (int contact = 0; contact < 3; contact++)
                    {
                        var turn = board.UseBooster(BoosterKind.Hammer, root.x, root.y, stock);
                        var hit = turn.steps.First(step => step.kind == "booster").damage.Single(damage => damage.family == "emerald");
                        Check(turn.accepted && board.Goals["emerald"] == 1 &&
                            (contact < 2 ? hit.beforeHP == 3 && hit.afterHP == 3 && hit.beforeCoverHP == 2 - contact &&
                                hit.afterCoverHP == 1 - contact : hit.beforeHP == 3 && hit.afterHP == 2) &&
                            board.Pieces.Values.Count(piece => piece.family == "emerald") == (contact < 2 ? 3 : 2),
                            "A reference casing must take its two approved sleeve contacts before any Emerald section is removed.");
                        var checkpoint = board.Checkpoint();
                        board = BoardModel.FromCheckpoint(level, checkpoint);
                        Check(JsonUtility.ToJson(board.Checkpoint()) == JsonUtility.ToJson(checkpoint),
                            "Reference casing state, color, orientation and remaining footprint must survive restoration.");
                    }
                }
        }

        static void CheckLevel62PumpkinGravity()
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Verification/Campaign/Chapter2Draft"));
            var level = JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(folder, "C02_L062.json")));
            var board = new BoardModel(level);
            board.ValidateCampaignOpening();
            var before = board.Snapshot();
            var pumpkins = before.pieces.Where(piece => piece.family == "pumpkin").ToArray();
            int fromY = level.rows - 1 - 5, toY = level.rows - 1 - 6;
            var turn = board.Swap(3, fromY, 3, toY);
            var match = turn.steps.First(step => step.kind == "match");
            Check(turn.accepted && pumpkins.Length == 32 && board.Goals["pumpkin"] == 32 &&
                board.Pieces.Values.Count(piece => piece.family == "pumpkin" && piece.hp == 2) == 32,
                "The source-proven Level 62 four-Sun swap must move intact Pumpkins without collecting any of its 32 goals.");
            Check(match.damage.All(damage => damage.family != "pumpkin") && match.created.Any(piece =>
                piece.family == "power" && piece.power == 5 && piece.x == 3 && piece.y == fromY),
                "The exact native first swap must create its vertical Rocket before roof transport.");
            var motions = turn.steps.SelectMany(step => step.motion).ToArray();
            foreach (int column in new[] { 1, 2, 4 })
            {
                foreach (var pumpkin in pumpkins.Where(piece => piece.x == column))
                    Check(board.Pieces.Values.Any(piece => piece.id == pumpkin.id && piece.x == column && piece.y == pumpkin.y - 1) &&
                        motions.Any(motion => motion.id == pumpkin.id && motion.fromY == pumpkin.y && motion.toY == pumpkin.y - 1),
                        "Each of the three observed four-Pumpkin roof columns must descend by one cell with the same identities.");
                var replacement = board.At(column, level.rows - 1);
                Check(replacement?.family == "gem" && RegularTiles402.Contains(replacement.color) &&
                    motions.Any(motion => motion.id == replacement.id && motion.spawned && motion.fromY >= level.rows),
                    "The newly exposed roof cell must receive an ordinary tile from the actual top entrance.");
            }
            var blockedRoof = pumpkins.Single(piece => piece.x == 3 && piece.y == level.rows - 1);
            Check(board.At(3, level.rows - 1)?.id == blockedRoof.id && board.At(3, fromY)?.family == "power",
                "The generated Rocket must retain its own column while the neighboring roof columns fall.");
            var checkpoint = board.Checkpoint();
            Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(level, checkpoint).Checkpoint()) == JsonUtility.ToJson(checkpoint),
                "The moved Pumpkins, top births, Rocket, unchanged goals and RNG must survive exact restoration.");
            Directory.CreateDirectory(Path.Combine(folder, "ReferenceParity"));
            File.WriteAllText(Path.Combine(folder, "ReferenceParity/Level62PumpkinGravity.json"), JsonUtility.ToJson(new PumpkinGravityEvidence
            {
                level = level.globalLevel, before = before, firstMatch = match, checkpoint = checkpoint,
                falls = motions.Where(motion => pumpkins.Any(piece => piece.id == motion.id)).ToArray(),
                births = motions.Where(motion => motion.spawned).ToArray()
            }, true));
        }

        [Serializable] sealed class PumpkinGravityEvidence
        {
            public int level;
            public string scope = "Actual Unity BoardModel recreation of the recorded native Level 62 first swap; no device or refill-color parity claim.";
            public BoardSnapshot before;
            public BoardStep firstMatch;
            public BoardCheckpoint checkpoint;
            public HeartOfTheRain.M46.Motion[] falls, births;
        }

        public static void Run()
        {
            try
            {
                CheckPumpkin();
                CheckSwordRack();
                CheckEmeraldOrientations();
                CheckGapRefill();
                CheckMixedCartRoute();
                CheckConcealedPumpkin();
                CheckPowerCoinExchange();
                CheckCoveredBedTransit();
                CheckReferenceGuardians();
                CheckFixedAuthoredPowerRetry();
                CheckReferenceEmeraldCasings();
                CheckLevel62PumpkinGravity();
                CheckCurrentCourses();
                Debug.Log("PASS_CHAPTER_TWO_REFERENCE_OBSTACLES");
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
