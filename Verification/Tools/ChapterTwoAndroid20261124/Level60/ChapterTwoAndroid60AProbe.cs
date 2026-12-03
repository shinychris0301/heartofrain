#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEngine;
using UnityEngine.UI;
using Motion = HeartOfTheRain.M46.Motion;

namespace HeartOfTheRain.Verification {
    public sealed class ChapterTwoAndroid60AProbe : MonoBehaviour {
        public const string Revision = "level60-turtle-egg-visibility-qa3";
        public const string Package = "com.hotr.chaptertwo20261123";
        const string ReportName = "Level60DDevice.json";
        const string CommandName = "Level60DCommand.json";
        const string EggPath = "HOTR_Level41/Egg_Intact";
        const string GuardianPath = "HOTR_Guardian442/Guardian_HP3";
        const string TurtlePath = "HOTR_Turtle51/Turtle_Idle";
        const uint EggCutSeed = 167839;
        const int EggCutTurn = 8, EggCutActor = 87, CrossingEgg = 53, EndpointEgg = 61;
        const string EggCutSource = "turn_8_match_5";

        public GameplayUIAssets uiAssets;
        public TextAsset checkedRoutes;

        [Serializable] sealed class Command { public string id, command; }
        [Serializable] sealed class ScreenCell {
            public int x, y, px, py, id, hp, color, ownerId;
            public bool covered;
            public string family;
        }
        [Serializable] sealed class AuthorMove {
            public string kind, before, after;
            public int fromX, fromY, toX, toY;
        }
        [Serializable] sealed class TurnAudit {
            public int turn, moves, eggs, lasers, emeralds, millcarts, floor, cartRolls, cartFalls, gemFalls, powerActivations, powerObstacleHits;
            public string fingerprint, checkpointSHA256;
        }
        [Serializable] sealed class RenderWitness {
            public string key, texture, sourceId;
            public int id, frame, turn, targetEggId;
            public float x, y, phaseAge;
        }
        [Serializable] sealed class Result {
            public string revision = Revision, package, runId, definitionSHA256, routesSHA256;
            public string turtleWorldTexture, turtleGoalTexture;
            public string commandId = "", status = "INITIALIZING", error = "", modelStatus, fingerprint, checkpointSHA256;
            public string scope = "Live isolated Level 60 GameplayScreen, actual OS gestures and normal-speed playback.";
            public int level, seed, columns, rows, activeCells, width, height, turn, moves;
            public int eggs, lasers, emeralds, millcarts, floor, gemCount, powerCount;
            public int checks, auditedFrames, errors, exceptions, assertions, acceptedActions, rejectedAnimations;
            public int turtlePowerContacts, rollsBelowTop, cartRolls, cartFalls, clearedEggs, clearedLasers, clearedEmeralds, clearedSoil, guardianHits, emeraldHits, eggFalls, deliveredCarts, gemFalls, powerActivations, powerObstacleHits;
            public bool manualFresh, replayMode, replayPassed, retryPassed;
            public float boardFirstCellX, boardFirstCellY, columnDX, columnDY, rowDX, rowDY;
            public AuthorMove nextGesture;
            public ScreenCell[] cells;
            public List<TurnAudit> actionAudits = new List<TurnAudit>();
            public List<RenderWitness> renderWitnesses = new List<RenderWitness>();
        }

        static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly MethodInfo Position = typeof(GameplayScreen).GetMethod("Position", Private);
        readonly Result report = new Result();
        readonly HashSet<string> commandIds = new HashSet<string>();
        readonly List<Motion> pendingEggFalls = new List<Motion>();
        readonly HashSet<int> damagedGuardians = new HashSet<int>();
        readonly Dictionary<int, float> emergingRodLengths = new Dictionary<int, float>();
        readonly List<Motion> pendingCartRolls = new List<Motion>();
        readonly List<Motion> pendingCartFalls = new List<Motion>();
        readonly Dictionary<int, List<Motion>> pendingGemFalls = new Dictionary<int, List<Motion>>();
        readonly HashSet<int> pendingTurtleRollActors = new HashSet<int>();
        int startingSoil;

        LevelData level;
        GameplayScreen game;
        CampaignReplay[] routes;
        CampaignReplay route;
        uint retrySeed;
        bool ready, actionPending;

        static T Field<T>(object instance, string name) =>
            (T)instance.GetType().GetField(name, Private).GetValue(instance);
        GameplayHUD Hud => game.GetComponent<GameplayHUD>();
        string At(string name) => Path.Combine(Application.persistentDataPath, name);
        static string Fingerprint(BoardModel board) => CampaignReplayRules.Fingerprint(board);
        static string CheckpointHash(BoardModel board) => ProfileJson.Hash(JsonUtility.ToJson(board.Checkpoint()));

        public static CampaignReplay[] ValidatedRoutes(LevelData definition, TextAsset routes) {
            var packet = JsonUtility.FromJson<CampaignReplaySet>(routes.text);
            var seeds = new[] { definition.tileSeed }.Concat(definition.retryOpeningSeeds).ToArray();
            if (packet.runs.Length != seeds.Length || packet.runs.Any(r => r == null || r.level != 60))
                throw new InvalidOperationException("Expected only the current Level 60 routes.");
            var ordered = seeds.Select(seed => packet.runs.Single(r => r.seed == seed)).ToArray();
            foreach (var replay in ordered) CampaignValidation.ValidateReplayContract(replay, definition);
            return ordered;
        }

        void Need(bool condition, string reason) {
            report.checks++;
            if (!condition) throw new InvalidOperationException(reason);
        }

        IEnumerator Start() {
            report.runId = Guid.NewGuid().ToString("N");
            report.package = Application.identifier;
            Application.logMessageReceived += OnLog;
            yield return Guard(Drive());
        }

        IEnumerator Guard(IEnumerator routine) {
            var stack = new Stack<IEnumerator>();
            stack.Push(routine);
            while (stack.Count > 0 && report.error.Length == 0) {
                object value = null;
                bool moved = false;
                try {
                    moved = stack.Peek().MoveNext();
                    if (moved) value = stack.Peek().Current;
                } catch (Exception e) { Fail(e.ToString()); }
                if (report.error.Length > 0) yield break;
                if (!moved) stack.Pop();
                else if (value is IEnumerator nested) stack.Push(nested);
                else yield return value;
            }
        }

        IEnumerator Drive() {
            Need(Application.identifier == Package && uiAssets && uiAssets.boards && checkedRoutes,
                "The isolated Level 60 assets and replay are required.");
            var definition = uiAssets.boards.levels[59];
            level = JsonUtility.FromJson<LevelData>(definition.text);
            routes = ValidatedRoutes(level, checkedRoutes);
            route = routes[0];
            Need(level.id == "C02_L060" && level.globalLevel == 60 && level.initialPowerUps.Length == 0,
                "Wrong original level definition.");
            report.definitionSHA256 = ProfileJson.Hash(definition.text);
            report.routesSHA256 = ProfileJson.Hash(checkedRoutes.text);
            Need(level.turtleRollVersion == 1, "The approved Level 60 Turtle rules are required.");

            var preview = Instantiate(uiAssets);
            preview.boards = Instantiate(uiAssets.boards);
            preview.boards.levels = uiAssets.boards.levels.Take(60).ToArray();
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            GameLocale.Select(0);
            game = new GameObject("Level 60 owner review").AddComponent<GameplayScreen>();
            game.enabled = false;
            game.uiAssets = preview;
            game.initialLevel = 60;
            game.initialSeed = (uint)route.seed;
            game.showLevelIntro = false;
            game.playbackSpeed = 1;
            game.HintsEnabled = true;
            game.ManualPlaytestProtected = true;
            game.ReviewInputBlocked = true;
            game.LevelLoaded += number => { if (number != 60) Fail("The review left Level 60."); };
            game.ModelTurnAccepted += Accepted;
            game.StepStarted += step => { if (step.kind == "reject") report.rejectedAnimations++; };
            game.enabled = true;

            yield return WaitReady();
            retrySeed = (uint)route.seed;
            Hud.RetryPressed = () => Load(retrySeed);
            Hud.ContinuePressed = () => { route = routes[0]; Load((uint)route.seed); };
            HeartOfTheRain.App.Launch.StartupMilestones99.SubmitLogoFrame();
            CheckOpening((uint)route.seed);
            ready = true;
            yield return Manual("OpeningUnity.png");

            while (report.error.Length == 0) {
                yield return null;
                if (actionPending && !game.Busy && !GoalFlightsPending()) {
                    yield return new WaitForEndOfFrame();
                    CheckSettled();
                    actionPending = false;
                    if (report.replayMode) yield return CompleteAction();
                    else Publish();
                }
                string path = At(CommandName);
                if (game.Busy || actionPending || !File.Exists(path)) continue;
                Command command;
                try { command = JsonUtility.FromJson<Command>(File.ReadAllText(path)); }
                finally { File.Delete(path); }
                Need(command != null && !string.IsNullOrEmpty(command.id) && command.id.Length == 32 &&
                     command.id.All(c => "0123456789abcdef".Contains(c)) && commandIds.Add(command.id),
                     "Invalid or repeated host command.");
                report.commandId = command.id;
                switch (command.command) {
                    case "status60": Publish(); break;
                    case "begin60": yield return Begin(); break;
                    case "retry60": yield return Retry(); break;
                    case "restart60":
                        report.replayMode = false;
                        route = routes[0];
                        Load((uint)route.seed);
                        yield return WaitReady();
                        CheckOpening((uint)route.seed);
                        yield return Manual("FinalManualOpeningUnity.png");
                        break;
                    default: throw new InvalidOperationException("Unsupported Level 60 command.");
                }
            }
        }

        IEnumerator Begin() {
            Need(game.Model.Turn == 0 && Fingerprint(game.Model) == route.actions[0].before,
                "The OS replay requires the fresh authored opening.");
            report.replayMode = true;
            report.replayPassed = false;
            report.acceptedActions = 0;
            report.actionAudits.Clear();
            report.renderWitnesses.Clear();
            report.cartRolls = report.cartFalls = report.clearedEggs = report.clearedLasers = report.clearedEmeralds = report.clearedSoil = report.deliveredCarts = report.gemFalls = 0;
            report.powerActivations = report.powerObstacleHits = report.turtlePowerContacts = report.rollsBelowTop = 0;
            report.guardianHits = report.emeraldHits = report.eggFalls = 0;
            game.DeferTerminalPresentation = true;
            report.status = "WAITING_OS_GESTURE";
            game.ReviewInputBlocked = false;
            Publish();
            yield break;
        }

        IEnumerator CompleteAction() {
            int index = report.acceptedActions - 1;
            Need(index >= 0 && game.Model.Turn == index + 1 &&
                 game.Model.Moves == route.budget - index - 1 &&
                 Fingerprint(game.Model) == route.actions[index].after,
                 "Actual OS gesture did not settle to the native action result.");
            report.actionAudits.Add(new TurnAudit {
                turn = game.Model.Turn, moves = game.Model.Moves, fingerprint = Fingerprint(game.Model),
                checkpointSHA256 = CheckpointHash(game.Model), eggs = game.Model.Goals["egg"],
                lasers = game.Model.Goals["laser"], emeralds = game.Model.Goals["emerald"],
                millcarts = game.Model.Goals["millcart"], floor = game.Model.Goals["floor"],
                cartRolls = report.cartRolls, cartFalls = report.cartFalls,

                gemFalls = report.gemFalls, powerActivations = report.powerActivations, powerObstacleHits = report.powerObstacleHits
            });
            if (report.acceptedActions < route.actions.Length) {
                Need(game.Model.Status == "Playing", "Replay ended before its final route action.");
                report.status = "WAITING_OS_GESTURE";
                game.ReviewInputBlocked = false;
            } else {
                Need(game.Model.Status == "Won" && game.Model.Goals.Values.All(n => n == 0),
                    "The actual route did not clear all goals.");
                Need(report.clearedEggs == Goal(level, "egg") && report.clearedLasers == Goal(level, "laser") &&
                     report.clearedEmeralds == Goal(level, "emerald") && report.clearedSoil == Goal(level, "floor") &&
                     report.deliveredCarts == Goal(level, "millcart"), "Raw goal transitions did not account for the whole route.");
                foreach (string key in new[] { "guardianReduced", "emeraldReduced", "soilReduced" })
                    Need(report.renderWitnesses.Any(w => w.key == key), "Missing live render transition: " + key);
                if (report.eggFalls > 0)
                    Need(report.renderWitnesses.Any(w => w.key == "fallingEgg"), "A raw egg drop never became a visible sprite.");
                if (report.cartRolls > 0) {
                    Need(report.renderWitnesses.Any(w => w.key == "retractingTurtle"), "No source-owned Turtle retract was observed.");
                    Need(report.renderWitnesses.Any(w => w.key == "rollingCart"), "No source-owned Turtle shell travel was observed.");
                }
                if (report.rollsBelowTop > 0)
                    Need(report.renderWitnesses.Any(w => w.key == "rollingCartBelowTop"), "No live Turtle shell travel below the top row was observed.");
                if (report.cartFalls > 0)
                    Need(report.renderWitnesses.Any(w => w.key == "fallingCart"), "No raw cart drop had a tracked live falling body.");
                if (report.gemFalls > 0)
                    Need(report.renderWitnesses.Any(w => w.key == "fallingGem"), "No raw tile drop had a tracked live regular sprite.");
                if (game.CurrentSeed == EggCutSeed)
                    foreach (string key in new[] { "eggBeforeShell", "shellAcrossClearedEgg", "emergeAfterClearedEgg" })
                        Need(report.renderWitnesses.Any(w => w.key == key), "Missing the live egg clearance sample: " + key);

                report.replayPassed = true;
                report.status = "CLEARED_LEVEL60";
                yield return Shot("ClearUnity.png");
            }
            Publish();
        }

        IEnumerator Retry() {
            Need(report.replayPassed && game.Model.Status == "Won", "Retry must follow the OS clear.");
            int next = Array.IndexOf(routes, route) + 1;
            Need(next > 0 && next < routes.Length, "The native retry route cohort is complete.");
            report.replayMode = false;
            route = routes[next];
            retrySeed = (uint)route.seed;
            Hud.RetryPressed.Invoke();
            yield return WaitReady();
            CheckOpening(retrySeed);
            report.retryPassed = true;
            report.status = "RETRY_LEVEL60_READY";
            game.ReviewInputBlocked = false;
            yield return Shot("RetryOpeningUnity.png");
            Publish();
        }

        void Load(uint seed) {
            Hud.Close(false);
            game.SetPause(false);
            game.DeferTerminalPresentation = report.replayMode;
            game.ReviewInputBlocked = true;
            pendingGemFalls.Clear();
            pendingEggFalls.Clear(); damagedGuardians.Clear(); emergingRodLengths.Clear();
            pendingCartRolls.Clear(); pendingTurtleRollActors.Clear();
            pendingCartFalls.Clear();
            game.Load(59, seed, "level60_qa_retry");
        }

        IEnumerator WaitReady() {
            float deadline = Time.realtimeSinceStartup + 90;
            while ((!game.InitializationComplete || game.Model == null || game.Busy) &&
                   Time.realtimeSinceStartup < deadline) yield return null;
            Need(game.InitializationComplete && game.Model != null && !game.Busy &&
                 string.IsNullOrEmpty(game.StartingPowerError), "The live GameplayScreen did not become ready.");
            yield return new WaitForEndOfFrame();
        }

        IEnumerator Manual(string name) {
            report.status = "MANUAL_LEVEL60_READY";
            game.ReviewInputBlocked = false;
            yield return Shot(name);
            Publish();
        }

        static int Goal(LevelData data, string key) => data.goals.Single(g => g.family == key).count;
        static int Goal(BoardSnapshot snapshot, string key) => snapshot.goals.Single(g => g.family == key).count;

        void CheckOpening(uint seed) {
            var board = game.Model;
            Need(board.Turn == 0 && board.Status == "Playing" && board.Moves == level.movesProposal &&
                 game.CurrentSeed == seed, "Wrong fresh opening or retry seed.");
            var expected = new BoardModel(level, seed);
            Need(CheckpointHash(board) == CheckpointHash(expected), "Fresh live opening does not match authored placements and RNG.");
            if (seed == route.seed)
                Need(Fingerprint(board) == route.actions[0].before, "Opening does not match the native replay.");
            CheckSettled();
            var eggArt = Resources.Load<Texture2D>(EggPath);
            var guardianArt = Resources.Load<Texture2D>(GuardianPath);
            var turtleArt = Resources.Load<Texture2D>(TurtlePath);
            Need(eggArt && guardianArt && turtleArt, "The approved opening world textures are required.");
            foreach (var piece in board.Pieces.Values.Where(p => p.family == "millcart" || p.family == "egg" || p.family == "laser" && p.IsAnchor)) {
                bool guardian = piece.family == "laser";
                string key = piece.family == "millcart" ? "turtle_1" : guardian ? "guardian_3" : "egg_1";
                var draws = Draws().Where(d => d.key == key && d.alpha > .1f &&
                    (guardian ? d.x == piece.x && d.y == piece.y + .5f : d.pieceId == piece.id)).ToArray();
                Need(draws.Length == 1, "Missing unique opening obstacle pose: " + key);
                var renderer = FindRenderer(draws[0]);
                var approved = piece.family == "millcart" ? turtleArt : guardian ? guardianArt : eggArt;
                Need(renderer && renderer.sprite.texture == approved, "The live bank sprite differs from the approved opening texture: " + key);
                if (piece.family == "millcart") report.turtleWorldTexture = renderer.sprite.texture.name;
            }
        }

        static bool UsesArt(Sprite sprite, Sprite approved) => sprite && approved && sprite.texture == approved.texture && sprite.rect == approved.rect;

        // The HUD credits a collected goal at the end of its flight.
        bool GoalFlightsPending() => Field<BoardPresentation>(game, "presentation")
            .GoalFlightsPending(Field<float>(game, "clock"));

        void CheckSettled() {
            var board = game.Model;
            board.Validate();
            Need(board.Level.id == level.id && game.CurrentLevel == 60 && board.Active.Count == level.activeCells.Length &&
                 level.activeCells.All(c => board.Inside(c.x, c.y)), "Live mask differs from the original definition.");
            Need(board.Pieces.Values.All(p => board.Inside(p.x, p.y) &&
                 (p.family != "gem" || p.color == 1 || p.color == 2 || p.color == 4 || p.color == 5)),
                 "A piece escaped the mask or a reserved gem color appeared.");
            var cp = board.Checkpoint();
            Need(JsonUtility.ToJson(cp) == JsonUtility.ToJson(BoardModel.FromCheckpoint(level, cp).Checkpoint()),
                 "A settled board failed the checkpoint/RNG round trip.");
            var inventory = Field<BoosterInventory>(game, "inventory");
            Need(inventory.hammer == 3 && inventory.axe == 3 && inventory.ram == 3 && inventory.atlas == 3,
                 "Normal gestures changed the review booster stock.");
            Need(board.Goals["floor"] == board.Active.Count - board.CoveredFloor.Count,
                 "Settled soil cells do not agree with the floor target.");
            foreach (string family in new[] { "egg", "laser", "emerald", "millcart" })
                Need(board.Goals[family] == board.Pieces.Values.Count(p => p.family == family && p.IsAnchor),
                     "Settled obstacle anchor count differs from goal " + family);
            var soilNode = Field<Transform>(game, "root").Find("Connected soil region");
            var renderer = soilNode ? soilNode.GetComponent<MeshRenderer>() : null;
            Need(Soil != null && Soil.ActiveCellCount == board.Goals["floor"] &&
                 Soil.Mesh.vertexCount == Soil.ActiveCellCount * 4 && renderer && renderer.enabled &&
                 renderer.sharedMaterial && renderer.sharedMaterial.shader && renderer.sharedMaterial.shader.isSupported,
                 "The connected soil mesh differs from the settled floor.");
            Need(Emerald != null && Emerald.VisibleBases == board.Goals["emerald"] &&
                 Emerald.VisibleQuads == 2 * board.Goals["emerald"],
                 "Approved continuous emerald rod/base count differs from the settled board.");

            var moves = Field<Text>(Hud, "moves");
            var families = Field<string[]>(Hud, "goalFamilies");
            var counters = Field<List<Text>>(Hud, "goalCounters");
            Need(moves && moves.text == board.Moves.ToString() &&
                 families.OrderBy(f => f).SequenceEqual(board.Goals.Keys.OrderBy(f => f)) &&
                 counters.Count == families.Length, "Live HUD and board totals disagree.");
            var goalIndex = Array.IndexOf(families, "millcart");
            var turtleGoalArt = Resources.Load<Sprite>(TurtlePath);
            Need(goalIndex >= 0 && UsesArt(Hud.MillCartGoalIcon, turtleGoalArt), "The Turtle goal sprite binding differs.");
            var goalIcon = counters[goalIndex].transform.parent.GetComponentsInChildren<Image>(false)
                .FirstOrDefault(image => image.enabled && UsesArt(image.sprite, turtleGoalArt));
            Need(goalIcon, "The actual Turtle HUD image is missing the approved sprite.");
            report.turtleGoalTexture = goalIcon.sprite.texture.name;
            var guardianCounter = counters[Array.IndexOf(families, "laser")];
            var guardianGoalArt = Resources.Load<Sprite>(GuardianPath);
            Need(guardianCounter.transform.parent.GetComponentsInChildren<Image>(false)
                 .Any(image => image.enabled && UsesArt(image.sprite, guardianGoalArt)), "The Guardian Seal HUD artwork differs.");
            Need(Field<BoardPresentation>(game, "presentation").TurtleRoll51, "The approved Level 60 Turtle rules are inactive.");
            for (int i = 0; i < counters.Count; i++) {
                int count = board.Goals[families[i]];
                Need(counters[i].text == (count == 0 ? "\u2713" : count.ToString()), $"HUD goal {families[i]} differs after flights: shown {counters[i].text}, expected {count}.");
            }
        }

        void Accepted(TurnResult turn) {
            if (!ready) return;
            try {
                actionPending = true;
                game.ReviewInputBlocked = report.replayMode;
                if (!report.replayMode) return;
                int index = report.acceptedActions++;
                Need(index < route.actions.Length && Fingerprint(game.Model) == route.actions[index].after,
                     "An accepted OS move differs from the authored native route.");
                pendingGemFalls.Clear();
                pendingEggFalls.Clear(); damagedGuardians.Clear(); emergingRodLengths.Clear();
                pendingCartRolls.Clear(); pendingTurtleRollActors.Clear();
                pendingCartFalls.Clear();
                var opening = turn.steps[0].before;
                startingSoil = Goal(opening, "floor");
                foreach (var rod in opening.pieces.Where(p => p.family == "emerald" && p.IsAnchor))
                    emergingRodLengths.Add(rod.id, rod.hp - .37f);
                foreach (var step in turn.steps) CheckRaw(step);
                foreach (var contact in turn.steps.SelectMany(step => step.turtlePowerContacts)) {
                    var activations = turn.steps.Where(step => step.turtlePowerTrigger != null &&
                                                               step.turtlePowerTrigger.itemId == contact.itemId).ToArray();
                    Need(activations.Length == 1 && activations[0].turtlePowerTrigger.actorId == contact.actorId &&
                         activations[0].powerActivationId == contact.powerActivationId,
                         "A consumed power did not have exactly one activation from the same Turtle contact.");
                    report.turtlePowerContacts++;
                }
            } catch (Exception e) { Fail(e.ToString()); }
        }

        void CheckRaw(BoardStep step) {
            if (step.kind == "power") {
                report.powerActivations++;
                report.powerObstacleHits += step.damage.Count(d => d.family == "egg" || d.family == "laser" || d.family == "emerald");
            }
            int eggs = Goal(step.before, "egg") - Goal(step.after, "egg");
            int lasers = Goal(step.before, "laser") - Goal(step.after, "laser");
            int emeralds = Goal(step.before, "emerald") - Goal(step.after, "emerald");
            int carts = Goal(step.before, "millcart") - Goal(step.after, "millcart");
            int floor = Goal(step.before, "floor") - Goal(step.after, "floor");
            var delivered = step.removed.Where(r => r.piece.family == "millcart").ToArray();
            Need(eggs == step.removed.Count(r => r.piece.family == "egg" && r.piece.IsAnchor) &&
                 lasers == step.removed.Count(r => r.piece.family == "laser" && r.piece.IsAnchor) &&
                 emeralds == step.removed.Count(r => r.piece.family == "emerald" && r.piece.IsAnchor) &&
                 floor == step.floorChanges.Count && carts == delivered.Length &&
                 delivered.All(r => step.kind == "cartExit" && r.piece.y == 0),
                 "Raw goals do not conserve source-owned removals, soil reductions, or bottom Turtle deliveries.");
            report.clearedEggs += eggs;
            report.clearedLasers += lasers;
            report.clearedEmeralds += emeralds;
            report.clearedSoil += floor;
            report.deliveredCarts += carts;
            foreach (var hit in step.damage) {
                if (hit.family == "laser") { report.guardianHits++; damagedGuardians.Add(100 * hit.y + hit.x); }
                if (hit.family == "emerald") report.emeraldHits++;
            }
            if (step.turtleRoll != null) {
                var roll = step.turtleRoll;
                Need(step.kind == "cartTravel" && (roll.direction == -1 || roll.direction == 1) &&
                     roll.rollStart > 0 && roll.unrollStart >= roll.rollStart && !string.IsNullOrEmpty(roll.sourceId) &&
                     step.before.pieces.Any(p => p.id == roll.actorId && p.family == "millcart" && p.y == roll.row && p.x == roll.fromX),
                     "A raw Turtle roll has no valid owning actor, row or trigger.");
                pendingTurtleRollActors.Add(roll.actorId);
                Need(!step.damage.Any(d => d.family == "laser"),
                     "A Turtle shell struck a power-only Guardian Seal.");
                foreach (var contact in step.turtlePowerContacts)
                    Need(contact.actorId == roll.actorId && contact.y == roll.row &&
                         contact.rollSourceId == roll.sourceId &&
                         step.removed.Count(r => r.piece.id == contact.itemId && r.piece.family == "power" &&
                                                r.cause == "turtle_power") == 1,
                         "A Turtle pass did not consume the exact power item once.");
            }
            foreach (var motion in step.motion.Where(m => !m.spawned)) {
                var prior = step.before.pieces.FirstOrDefault(p => p.id == motion.id);
                if (prior == null) continue;
                if (prior.family == "millcart" && step.kind == "cartTravel") {
                    Need(step.turtleRoll != null && step.turtleRoll.actorId == motion.id && motion.fromY == motion.toY,
                         "A Turtle roll left its row or lost its ownership.");
                    if (motion.fromX != motion.toX) {
                        pendingCartRolls.Add(motion);
                        if (motion.fromY < level.rows - 1) report.rollsBelowTop++;
                        report.cartRolls++;
                    }
                } else if (prior.family == "millcart" && motion.toY < motion.fromY) {
                    pendingCartFalls.Add(motion);
                    report.cartFalls++;
                } else if (prior.family == "egg" && motion.toY < motion.fromY) {
                    pendingEggFalls.Add(motion);
                    report.eggFalls++;
                } else if (prior.family == "gem" && motion.toY < motion.fromY) {
                    if (!pendingGemFalls.TryGetValue(motion.id, out var legs)) {
                        legs = new List<Motion>();
                        pendingGemFalls.Add(motion.id, legs);
                    }
                    legs.Add(motion);
                    report.gemFalls++;
                }
            }
        }

        ConnectedSoil443 Soil => Field<ConnectedSoil443>(game, "soil443");
        EmeraldColumnVisual417 Emerald => Field<EmeraldColumnVisual417>(game, "emeraldVisual");

        List<DrawSprite> Draws() => Field<List<DrawSprite>>(Field<BoardPresentation>(game, "presentation"), "drawBuffer");
        Vector3 LocalPoint(float x, float y) => (Vector3)Position.Invoke(game, new object[] { x, y });
        SpriteRenderer FindRenderer(DrawSprite draw) {
            var sprite = Field<M46AtlasBank>(game, "bank").Get(draw);
            if (!sprite) return null;
            var target = LocalPoint(draw.x, draw.y);
            return Field<List<SpriteRenderer>>(game, "pool").FirstOrDefault(r => r.enabled && r.sprite &&
                r.sprite.texture == sprite.texture && r.sprite.rect == sprite.rect &&
                r.sortingOrder == draw.order && r.maskInteraction == SpriteMaskInteraction.VisibleInsideMask &&
                r.color.a > .02f && (r.transform.localPosition - target).sqrMagnitude < .000004f);
        }

        void LateUpdate() {
            if (!ready || !report.replayMode || !game || !game.InitializationComplete ||
                report.error.Length > 0 || !actionPending) return;
            try {
                var renderers = Field<List<SpriteRenderer>>(game, "pool");
                Need(renderers.Where(r => r.enabled).All(r => r.sprite && r.sharedMaterial && r.sharedMaterial.shader &&
                     r.sharedMaterial.shader.isSupported && !r.sharedMaterial.shader.name.Contains("InternalError")),
                     "An active gameplay renderer has missing artwork or an unsupported material.");
                if (game.CurrentSeed == EggCutSeed && game.Model.Turn == EggCutTurn)
                    CheckRetryEggCut();
                foreach (var d in Draws().Where(d => d.bank == "body" && d.alpha > .08f)) {
                    if (d.key == "egg_1" && pendingEggFalls.Any(m => Between(d, m, false)))
                        WitnessSprite("fallingEgg", d, "Egg_Intact");
                    if ((d.key == "guardian_2" || d.key == "guardian_1") &&
                        damagedGuardians.Contains(100 * Mathf.RoundToInt(d.y - .5f) + Mathf.RoundToInt(d.x)))
                        WitnessSprite("guardianReduced", d, d.key == "guardian_2" ? "Guardian_HP2" : "Guardian_HP1");
                    if (d.key == "emeraldRod417" && Emerald.VisibleBases > 0 &&
                        emergingRodLengths.TryGetValue(d.pieceId, out float fullLength) && d.sy < fullLength - .04f)
                        WitnessMesh("emeraldReduced", "Continuous emerald rod", d.pieceId, d.x, d.y);
                    if (d.key == "turtle_retract" && pendingTurtleRollActors.Contains(d.pieceId))
                        WitnessSprite("retractingTurtle", d, "Turtle_Retracting");
                    if (d.key == "turtle_shell" && pendingCartRolls.Any(m => m.fromY < level.rows - 1 && Between(d, m, true)))
                        WitnessSprite("rollingCartBelowTop", d, "Turtle_Shell");
                    if (d.key == "turtle_shell" && pendingCartRolls.Any(m => Between(d, m, true)))
                        WitnessSprite("rollingCart", d, "Turtle_Shell");
                    if (d.key == "turtle_1" && pendingCartFalls.Any(m => Between(d, m, false)))
                        WitnessSprite("fallingCart", d, "Turtle_Idle");
                    if (pendingGemFalls.TryGetValue(d.pieceId, out var legs) && legs.Any(m => Between(d, m, false)))
                        WitnessSprite("fallingGem", d);
                }
                if (Soil.ActiveCellCount < startingSoil && Soil.Mesh.vertexCount == Soil.ActiveCellCount * 4)
                    WitnessMesh("soilReduced", Soil.Mesh.name, 0, startingSoil, Soil.ActiveCellCount);

                report.auditedFrames++;
            } catch (Exception e) { Fail(e.ToString()); }
        }

        void CheckRetryEggCut() {
            var step = Field<BoardStep>(game, "current");
            float age = Field<float>(game, "clock") - Field<float>(game, "started");
            if (!FindRetryEggCut(step, ref age, out var rollStep)) return;
            var roll = rollStep.turtleRoll;
            var crossed = rollStep.removed.Single(r => r.piece.id == CrossingEgg && r.piece.family == "egg" &&
                                                       r.piece.x == 1 && r.piece.y == 3 && r.cause == "obstacle");
            var endpoint = rollStep.removed.Single(r => r.piece.id == EndpointEgg && r.piece.family == "egg" &&
                                                        r.piece.x == 0 && r.piece.y == 3 && r.cause == "obstacle");
            var draws = Draws();
            var egg = draws.FirstOrDefault(d => d.pieceId == CrossingEgg && IsEggBody(d));
            var turtle = draws.FirstOrDefault(d => d.pieceId == EggCutActor && d.bank == "body" && d.alpha > .08f);
            if (age < crossed.time && egg != null)
                WitnessEggCut("eggBeforeShell", egg, "Egg_Intact", CrossingEgg, age);
            if (age >= crossed.time && turtle != null && turtle.key == "turtle_shell" && Mathf.Abs(turtle.x - 1) <= .45f) {
                Need(egg == null, "The shell-cut egg body obscured the rolling Turtle after the dated hit.");
                WitnessEggCut("shellAcrossClearedEgg", turtle, "Turtle_Shell", CrossingEgg, age);
            }
            if (age >= endpoint.time + .045f && turtle != null && turtle.key == "turtle_retract" &&
                Mathf.Abs(turtle.x) < .02f && Mathf.Abs(turtle.y - 3) < .02f) {
                Need(!draws.Any(d => d.pieceId == EndpointEgg && IsEggBody(d)),
                     "The shell-cut egg body obscured the emerging Turtle after the dated hit.");
                if (WitnessEggCut("emergeAfterClearedEgg", turtle, "Turtle_Retracting", EndpointEgg, age))
                    StartCoroutine(Guard(Shot("RetryEggEndpointUnity.png")));
            }
        }

        static bool FindRetryEggCut(BoardStep step, ref float age, out BoardStep selected) {
            selected = null;
            if (step == null) return false;
            var roll = step.turtleRoll;
            if (roll != null && roll.actorId == EggCutActor && roll.sourceId == EggCutSource && roll.toX == 0 && roll.row == 3) {
                selected = step;
                return true;
            }
            if (step.playbackTracks != null)
                foreach (var track in step.playbackTracks) {
                    if (age < track.start) continue;
                    float childAge = BoardPlayback.TrackAge(track, age);
                    if (!FindRetryEggCut(track.step, ref childAge, out selected)) continue;
                    age = childAge;
                    return true;
                }
            return false;
        }

        static bool IsEggBody(DrawSprite draw) =>
            draw.bank == "body" && draw.alpha > .08f && (draw.key == "egg_1" || draw.key == "eggCracked");

        bool WitnessEggCut(string key, DrawSprite draw, string textureName, int eggId, float age) {
            if (report.renderWitnesses.Any(w => w.key == key)) return false;
            var renderer = FindRenderer(draw);
            if (!renderer || renderer.sprite.texture.name != textureName) return false;
            report.renderWitnesses.Add(new RenderWitness {
                key = key, texture = renderer.sprite.texture.name, id = draw.pieceId, frame = Time.frameCount,
                turn = game.Model.Turn, x = draw.x, y = draw.y, sourceId = EggCutSource, targetEggId = eggId, phaseAge = age
            });
            return true;
        }

        static bool Between(DrawSprite draw, Motion motion, bool horizontal) {
            if (draw.pieceId != motion.id) return false;
            if (horizontal)
                return Mathf.Abs(draw.y - motion.fromY) < .02f && draw.x > Math.Min(motion.fromX, motion.toX) + .03f &&
                    draw.x < Math.Max(motion.fromX, motion.toX) - .03f;
            return draw.x >= Math.Min(motion.fromX, motion.toX) - .02f && draw.x <= Math.Max(motion.fromX, motion.toX) + .02f &&
                draw.y < motion.fromY - .03f && draw.y > motion.toY + .03f;
        }

        void WitnessMesh(string key, string texture, int id, float x, float y) {
            if (report.renderWitnesses.Any(w => w.key == key)) return;
            report.renderWitnesses.Add(new RenderWitness {
                key = key, texture = texture, id = id, frame = Time.frameCount, turn = game.Model.Turn, x = x, y = y
            });
        }

        void WitnessSprite(string key, DrawSprite draw, string textureName = null) {
            if (report.renderWitnesses.Any(w => w.key == key)) return;
            var renderer = FindRenderer(draw);
            if (!renderer || (textureName != null && renderer.sprite.texture.name != textureName)) return;
            report.renderWitnesses.Add(new RenderWitness {
                key = key, texture = renderer.sprite.texture.name, id = draw.pieceId, frame = Time.frameCount,
                turn = game.Model.Turn, x = draw.x, y = draw.y
            });
        }

        Vector2 ScreenPoint(int x, int y) {
            var view = Field<Camera>(game, "view");
            var root = Field<Transform>(game, "root");
            var p = view.WorldToScreenPoint(root.TransformPoint(LocalPoint(x, y)));
            return new Vector2(p.x, Screen.height - p.y);
        }

        void Publish() {
            if (game && game.Model != null) {
                var b = game.Model;
                report.level = game.CurrentLevel;
                report.seed = (int)game.CurrentSeed;
                report.turn = b.Turn;
                report.moves = b.Moves;
                report.modelStatus = b.Status;
                report.fingerprint = Fingerprint(b);
                report.checkpointSHA256 = CheckpointHash(b);
                report.eggs = b.Goals["egg"];
                report.lasers = b.Goals["laser"];
                report.emeralds = b.Goals["emerald"];
                report.millcarts = b.Goals["millcart"];
                report.floor = b.Goals["floor"];

                report.gemCount = b.Pieces.Values.Count(p => p.family == "gem");
                report.powerCount = b.Pieces.Values.Count(p => p.family == "power");
                report.manualFresh = !report.replayMode && b.Turn == 0 && report.seed == routes[0].seed &&
                    report.fingerprint == routes[0].actions[0].before;
                report.width = Screen.width;
                report.height = Screen.height;
                report.columns = level.columns;
                report.rows = level.rows;
                report.activeCells = b.Active.Count;
                var first = ScreenPoint(0, level.rows - 1);
                var col = ScreenPoint(1, level.rows - 1) - first;
                var row = ScreenPoint(0, level.rows - 2) - first;
                report.boardFirstCellX = first.x;
                report.boardFirstCellY = first.y;
                report.columnDX = col.x;
                report.columnDY = col.y;
                report.rowDX = row.x;
                report.rowDY = row.y;
                report.cells = level.activeCells.Select(cell => {
                    var p = b.At(cell.x, cell.y);
                    var v = ScreenPoint(cell.x, cell.y);
                    return new ScreenCell { x = cell.x, y = cell.y, px = Mathf.RoundToInt(v.x), py = Mathf.RoundToInt(v.y),
                        id = p?.id ?? 0, hp = p?.hp ?? 0, color = p?.color ?? -1, family = p?.family ?? "",
                        ownerId = p?.ownerId ?? 0, covered = b.CoveredFloor.Contains(b.Key(cell.x, cell.y)) };

                }).ToArray();
                report.nextGesture = null;
                if (report.replayMode && report.acceptedActions < route.actions.Length) {
                    var a = route.actions[report.acceptedActions];
                    var p = ScreenPoint(a.ax, a.ay);
                    var q = a.kind == "tap" ? p : ScreenPoint(a.bx, a.by);
                    report.nextGesture = new AuthorMove { kind = a.kind, before = a.before, after = a.after,
                        fromX = Mathf.RoundToInt(p.x), fromY = Mathf.RoundToInt(p.y),
                        toX = Mathf.RoundToInt(q.x), toY = Mathf.RoundToInt(q.y) };
                }
            }
            File.WriteAllText(At(ReportName), JsonUtility.ToJson(report, true));
        }

        IEnumerator Shot(string name) {
            yield return new WaitForEndOfFrame();
            var screenshot = ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(At(name), screenshot.EncodeToPNG()); }
            finally { Destroy(screenshot); }
        }

        void Fail(string reason) {
            if (report.error.Length != 0) return;
            report.error = reason;
            report.status = "FAIL_LEVEL60_ANDROID";
            if (game) game.ReviewInputBlocked = true;
            File.WriteAllText(At(ReportName), JsonUtility.ToJson(report, true));
        }

        void OnLog(string message, string stack, LogType type) {
            if (type == LogType.Exception) report.exceptions++;
            else if (type == LogType.Assert) report.assertions++;
            else if (type == LogType.Error) report.errors++;
            else return;
            Fail(message + "\n" + stack);
        }

        void OnDestroy() => Application.logMessageReceived -= OnLog;
    }
}
#endif
