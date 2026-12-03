#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using System.IO;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class ChapterTwoReferenceSourceVerification
    {
        static int checks;
        static readonly MethodInfo Contact = typeof(BoardModel).GetMethod("Hit", BindingFlags.Instance | BindingFlags.NonPublic);

        static void Check(bool condition, string message)
        {
            checks++;
            if (!condition) throw new InvalidOperationException(message);
        }

        static LevelData Fixture(string family, bool horizontal = false)
        {
            var cells = Enumerable.Range(0, 36).Select(key => new Cell(key % 6, key / 6)).ToArray();
            return new LevelData
            {
                id = "C02_L071", globalLevel = 71, columns = 6, rows = 6,
                chapterTwoReferenceVersion = 1, tilePaletteVersion = 1,
                tileSeed = 7151, movesProposal = 30, floorTransportVersion = 3,
                activeColors = new[] { 1, 2, 4, 5 }, activeCells = cells,
                initialTiles = Array.Empty<GemCell>(), initialPowerUps = Array.Empty<OpeningPowerCell>(),
                spawnPoints = cells.Where(cell => cell.y == 5).ToArray(),
                coveredFloorCells = Array.Empty<Cell>(),
                obstacles = new[] { new ObstacleCell { x = 2, y = 2, family = family, hp = family == "camera" ? 4 : 3, horizontal = horizontal } },
                goals = family == "camera" ? new[] { new Goal { family = family, count = 1 } } :
                    new[] { new Goal { family = family, count = 1 }, new Goal { family = "floor", count = 36 } }
            };
        }

        static BoardStep Hit(BoardModel board, int x, int y, string activation, bool direct, string kind = "verificationContact")
        {
            var step = new BoardStep { kind = kind, before = board.Snapshot() };
            Contact.Invoke(board, new object[] { board.At(x, y), step, .1f, activation, direct, -1 });
            board.Validate();
            return step;
        }

        static void Bottle(bool horizontal)
        {
            var level = Fixture("syrupbottle", horizontal);
            var targets = horizontal ? new[] { new Cell(0, 2), new Cell(5, 2) } : new[] { new Cell(2, 0), new Cell(2, 5) };
            level.obstacles = level.obstacles.Concat(targets.Select(cell => new ObstacleCell
                { x = cell.x, y = cell.y, family = "crate", hp = 1 })).ToArray();
            level.goals = level.goals.Append(new Goal { family = "crate", count = 2 }).ToArray();
            var board = new BoardModel(level);
            int aliasX = horizontal ? 3 : 2, aliasY = horizontal ? 2 : 3;
            int id = board.At(2, 2).id;
            Check(board.At(aliasX, aliasY).ownerId == id && board.CoveredFloor.Count == 0 && board.Goals["floor"] == 36,
                "Bottle footprint or wholly dry opening is incorrect.");
            var step = Hit(board, aliasX, aliasY, "shared-1", false);
            Contact.Invoke(board, new object[] { board.At(2, 2), step, .2f, "shared-1", false, -1 });
            Check(step.damage.Count == 1 && board.At(2, 2).hp == 2 && board.At(aliasX, aliasY).hp == 2,
                "One contact activation must damage a shared bottle only once.");
            Check(board.Goals["syrupbottle"] == 1 && board.CoveredFloor.Count == 0,
                "Partial bottle damage must not collect or create floor coverage.");
            var checkpoint = board.Checkpoint();
            Check(checkpoint.version == 2 && (checkpoint.board.coveredFloorCells?.Length ?? 0) == 0,
                "A pending source needs a floor-capable checkpoint before any coverage exists.");
            board = BoardModel.FromCheckpoint(level, checkpoint);
            Check(board.At(aliasX, aliasY).hp == 2 && board.Goals["floor"] == 36 && board.CoveredFloor.Count == 0,
                "Pending source or zero coverage did not survive restoration.");
            Hit(board, 2, 2, "shared-2", true);
            step = Hit(board, aliasX, aliasY, "shared-3", false);
            Check(board.At(2, 2) == null && board.At(aliasX, aliasY) == null && board.Goals["syrupbottle"] == 0,
                "Final bottle contact must retire both cells and one goal.");
            Check(step.removed.Count(removal => removal.piece.family == "syrupbottle") == 1 &&
                  step.collections.Count(collection => collection.family == "syrupbottle") == 1,
                "One bottle must produce one retirement and one collection.");
            Check(board.Goals["crate"] == 0 && targets.All(cell => board.At(cell.x, cell.y) == null) &&
                step.damage.Count(damage => damage.family == "crate" && damage.beforeHP == 1 && damage.afterHP == 0) == 2,
                "A discharged bottle must hit both ends of its authored row or column in the model transaction.");
            Check(step.obstacleContacts.Count == 6 && step.obstacleContacts.Select(contact => contact.activation).Distinct().Count() == 1 &&
                step.obstacleContacts.All(contact => horizontal ? contact.y == 2 : contact.x == 2) &&
                step.damage.Where(damage => damage.family == "crate").All(damage => damage.activation == "bottle_axis/" + id),
                "The complete axis must retain one recorded, deduplicated contact activation for this bottle.");
            Check(board.CoveredFloor.Count == 2 && board.Goals["floor"] == 34 && step.floorChanges.Count == 2 &&
                  step.floorChanges.All(change => change.time > step.damage[0].time),
                "The vacated footprint must create exactly two covered cells after the model contact.");
            board = BoardModel.FromCheckpoint(level, board.Checkpoint());
            Check(board.CoveredFloor.Count == 2 && board.Goals["floor"] == 34 && board.Goals["syrupbottle"] == 0,
                "Completed source state did not survive restoration.");
            var malformed = board.Checkpoint();
            malformed.board.coveredFloorCells = Array.Empty<Cell>();
            bool rejected = false;
            try { BoardModel.FromCheckpoint(level, malformed); }
            catch (InvalidOperationException) { rejected = true; }
            Check(rejected, "A restore must reject missing coverage even when the source began dry.");
        }

        static void Camera()
        {
            var level = Fixture("camera");
            var board = new BoardModel(level);
            var ignored = Hit(board, 3, 3, "adjacent", false);
            Check(ignored.damage.Count == 0 && board.At(2, 2).hp == 4 && board.Goals["camera"] == 1,
                "Ordinary adjacency must not damage a Camera.");
            var step = Hit(board, 3, 3, "power-1", true);
            Contact.Invoke(board, new object[] { board.At(2, 3), step, .2f, "power-1", true, -1 });
            Check(step.damage.Count == 1 && board.Pieces.Values.Where(piece => piece.family == "camera").All(piece => piece.hp == 3),
                "A broad power footprint must damage a Camera once and synchronize all four cells.");
            board = BoardModel.FromCheckpoint(level, board.Checkpoint());
            Check(board.At(3, 3).hp == 3, "Camera damage did not survive checkpoint restoration.");
            Hit(board, 2, 2, "power-2", true);
            Hit(board, 2, 3, "power-3", true);
            step = Hit(board, 3, 2, "power-4", true);
            Check(board.Goals["camera"] == 0 && board.Pieces.Values.All(piece => piece.family != "camera") &&
                  step.removed.Count == 1 && step.collections.Count == 1,
                "Fourth power contact must retire the shared Camera and collect exactly once.");
            Check(step.floorChanges.Count == 0, "A Camera must not invent an unverified floor source.");
        }

        static void Level73Opening()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Verification/Campaign/Chapter2Draft"));
            var level = JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(root, "C02_L073.json")));
            var board = new BoardModel(level);
            board.ValidateCampaignOpening();
            Check(level.initialPowerUps.Length == 3 && new[] { 2, 4, 6 }.All(x =>
                level.initialPowerUps.Any(rocket => rocket.x == x && rocket.y == 4 && rocket.kind == 4)) &&
                board.Goals["egg"] == 79 && board.Goals["floor"] == 86 && board.Goals["syrupbottle"] == 2,
                "The dry channel needs three horizontal Rockets between its egg banks and upright bottles.");
            var turn = board.Tap(4, 4);
            var contacts = turn.steps.SelectMany(step => step.damage).Where(hit => hit.family == "syrupbottle")
                .GroupBy(hit => hit.id).ToArray();
            Check(turn.accepted && contacts.Length == 2 && contacts.All(hits =>
                hits.Select(hit => hit.afterHP).SequenceEqual(new[] { 2, 1, 0 })),
                "The center Rocket chain must strike both three-hit bottles through all three stages.");
            var discharge = turn.steps.Single(step => step.damage.Any(hit =>
                hit.family == "syrupbottle" && hit.afterHP == 0));
            Check(discharge.after.goals.Single(goal => goal.family == "syrupbottle").count == 0 &&
                discharge.after.goals.Single(goal => goal.family == "egg").count == 63 &&
                new[] { 3, 5 }.All(x => discharge.obstacleContacts.Where(contact =>
                    contact.activation.StartsWith("bottle_axis/") && contact.x == x)
                    .Select(contact => contact.y).Distinct().Count() == level.rows),
                "Both vertical discharges must traverse their ten-cell columns and clear sixteen eggs.");
            Check(new[] { 3, 5 }.All(x => new[] { 4, 5 }.All(y => discharge.after.coveredFloorCells.Any(
                cell => cell.x == x && cell.y == y))), "Each retired bottle must seed its vacated cells.");
            Check(board.Status == "Playing" && (board.LegalSwaps().Count > 0 || board.Pieces.Values.Any(piece => piece.family == "power")) &&
                turn.steps.Any(step => step.motion.Any(motion => motion.spawned)),
                "The cleared columns must refill and leave an available move or power.");
            var checkpoint = board.Checkpoint();
            var restored = BoardModel.FromCheckpoint(level, checkpoint);
            Check(JsonUtility.ToJson(restored.Checkpoint()) == JsonUtility.ToJson(checkpoint),
                "The discharged columns, remaining goals and refill RNG must survive checkpoint restoration.");
        }

        static void MultiCameraBinding()
        {
            var level = Fixture("camera");
            level.cameraBindingVersion = 1;
            level.obstacles = new[] {
                new ObstacleCell { family = "camera", x = 0, y = 2, hp = 4 },
                new ObstacleCell { family = "camera", x = 4, y = 2, hp = 4 }
            };
            level.goals[0].count = 2;
            level.initialPowerUps = new[] {
                new OpeningPowerCell { x = 0, y = 1, kind = 4 },
                new OpeningPowerCell { x = 5, y = 1, kind = 4 }
            };
            var board = new BoardModel(level);
            var advance = typeof(BoardModel).GetMethod("AdvanceCameraBinding", BindingFlags.Instance | BindingFlags.NonPublic);
            var first = new TurnResult();
            advance.Invoke(board, new object[] { first });
            Check(first.steps.Single().damage.Count == 2 && board.At(0,1).ownerId == -board.At(0,2).id &&
                board.At(5,1).ownerId == -board.At(4,2).id, "Each Camera must warn a distinct power.");
            board = BoardModel.FromCheckpoint(level, board.Checkpoint());
            var invalid = board.Checkpoint();
            invalid.board.pieces.Single(piece => piece.x == 5 && piece.y == 1).ownerId = board.At(0,1).ownerId;
            bool duplicateRejected = false;
            try { BoardModel.FromCheckpoint(level, invalid); }
            catch (InvalidOperationException) { duplicateRejected = true; }
            Check(duplicateRejected, "Two warnings from the same Camera must fail checkpoint validation.");
            var second = new TurnResult();
            advance.Invoke(board, new object[] { second });
            Check(second.steps.Single().damage.Count == 2 && board.At(0,1).CameraBound && board.At(5,1).CameraBound,
                "Both surviving warnings must lock on the next move.");
            for (int hit = 0; hit < 4; hit++) Hit(board, 1, 3, "multi/" + hit, true, "power");
            board = BoardModel.FromCheckpoint(level, board.Checkpoint());
            Check(board.Goals["camera"] == 1 && board.At(0,1).ownerId == 0 && board.At(5,1).ownerId == board.At(4,2).id,
                "Breaking one Camera must release only its own power after restore.");
        }

        static void SavedBottleTiming()
        {
            var draft = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Verification/Campaign/Chapter2Draft"));
            var floorTime = typeof(BoardModel).GetMethod("FloorTime409", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (int number in new[] { 74, 75, 79, 80 })
            {
                string json = File.ReadAllText(Path.Combine(draft, $"C02_L{number:D3}.json"));
                // A saved definition predating the opt-in has no field at all.
                string legacy = System.Text.RegularExpressions.Regex.Replace(json, @"""timedSyrupDischarge""\s*:\s*true\s*,", "");
                Check(legacy != json, $"Level {number} must explicitly opt into timed bottle discharge.");
                foreach (bool timed in new[] { true, false })
                {
                    var level = JsonUtility.FromJson<LevelData>(timed ? json : legacy);
                    Check(level.UsesTimedSyrupDischarge == timed, $"Level {number} restored the wrong discharge version.");
                    var board = new BoardModel(level);
                    var bottle = board.Pieces.Values.First(piece => piece.family == "syrupbottle" && piece.IsAnchor);
                    int x = bottle.x, y = bottle.y, key = y * level.columns + x;
                    for (int hit = 0; hit < 2; hit++) Hit(board, x, y, "stage/" + hit, true, "power");
                    board = BoardModel.FromCheckpoint(level, board.Checkpoint());
                    var discharge = Hit(board, x, y, "break", true, "power");
                    var source = discharge.floorChanges.Single(change => change.x == x && change.y == y);
                    float pickup = (float)floorTime.Invoke(board, new object[] { key });
                    Check(timed ? Math.Abs(pickup - (discharge.triggerTime + source.time)) < .00001f : float.IsNegativeInfinity(pickup),
                        $"Level {number} must give its retired bottle the saved transport clock on the final hit.");
                }
            }
        }

        static void AxisSharedOwner()
        {
            var level = Fixture("syrupbottle");
            level.obstacles = level.obstacles.Append(new ObstacleCell { x = 2, y = 4, family = "camera", hp = 4 }).ToArray();
            level.goals = level.goals.Append(new Goal { family = "camera", count = 1 }).ToArray();
            var board = new BoardModel(level);
            Hit(board, 2, 2, "source-a", true);
            Hit(board, 2, 2, "source-b", true);
            var step = Hit(board, 2, 2, "source-c", true);
            Check(step.damage.Count(damage => damage.family == "camera") == 1 &&
                board.Pieces.Values.Where(piece => piece.family == "camera").All(piece => piece.hp == 3) && board.Goals["camera"] == 1,
                "A bottle axis crossing two cells of a shared obstacle must apply one eligible damage contact to its owner.");
            BoardModel.FromCheckpoint(level, board.Checkpoint()).Validate();
        }

        internal static int RunChecks()
        {
            checks = 0;
            Bottle(false); Bottle(true); Camera(); MultiCameraBinding(); AxisSharedOwner(); Level73Opening(); SavedBottleTiming();
            foreach (var family in new[] { "syrupbottle", "camera" })
            {
                var level = Fixture(family); level.chapterTwoReferenceVersion = 0;
                bool rejected = false;
                try { new BoardModel(level); }
                catch (ArgumentException) { rejected = true; }
                Check(rejected, "New obstacle must require the versioned reference model.");
            }
            return checks;
        }

        public static void Run()
        {
            try
            {
                Debug.Log("PASS_CHAPTER_TWO_REFERENCE_SOURCES checks=" + RunChecks());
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
