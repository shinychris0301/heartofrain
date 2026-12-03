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
    public sealed class ChapterTwoAndroid59CProbe : MonoBehaviour {
        public const string Revision = "level59-render-fix-v1";
        public const string Package = "com.hotr.chaptertwo20261123";
        const string ReportName = "Level59CDevice.json";
        const string CommandName = "Level59CCommand.json";

        public GameplayUIAssets uiAssets;
        public TextAsset checkedRoutes;

        [Serializable] sealed class Command { public string id, command; }
        [Serializable] sealed class ScreenCell {
            public int x, y, px, py, id, hp, color;
            public string family;
        }
        [Serializable] sealed class AuthorMove {
            public string kind, before, after;
            public int fromX, fromY, toX, toY;
        }
        [Serializable] sealed class TurnAudit {
            public int turn, moves, ghosts, violets, millcarts, cartRolls, cartFalls, gemFalls, powerActivations, powerObstacleHits;
            public string fingerprint, checkpointSHA256;
        }
        [Serializable] sealed class RenderWitness {
            public string key, texture;
            public int id, frame, turn;
            public float x, y;
        }
        [Serializable] sealed class EmergenceProof {
            public int seed, turn, actorId, row, fromX, toX, frame, pixelX, pixelY, radius, width, height;
            public float clock, phaseAge;
            public string sourceId, texture;
        }
        [Serializable] sealed class Result {
            public string revision = Revision, package, runId, definitionSHA256, routesSHA256;
            public string turtleWorldTexture, turtleGoalTexture;
            public string commandId = "", status = "INITIALIZING", error = "", modelStatus, fingerprint, checkpointSHA256;
            public string scope = "Live isolated Level 59 GameplayScreen, actual OS gestures and normal-speed playback.";
            public int level, seed, columns, rows, activeCells, width, height, turn, moves;
            public int ghosts, violets, millcarts, ghostBoxes, gemCount, powerCount;
            public int checks, auditedFrames, errors, exceptions, assertions, acceptedActions, rejectedAnimations;
            public int turtlePowerContacts, rollsBelowTop, cartRolls, cartFalls, releasedGhosts, clearedViolets, deliveredCarts, gemFalls, powerActivations, powerObstacleHits;
            public bool manualFresh, replayMode, replayPassed, retryPassed;
            public float boardFirstCellX, boardFirstCellY, columnDX, columnDY, rowDX, rowDY;
            public AuthorMove nextGesture;
            public EmergenceProof emergence;
            public ScreenCell[] cells;
            public List<TurnAudit> actionAudits = new List<TurnAudit>();
            public List<RenderWitness> renderWitnesses = new List<RenderWitness>();
        }

        static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly MethodInfo Position = typeof(GameplayScreen).GetMethod("Position", Private);
        readonly Result report = new Result();
        readonly HashSet<string> commandIds = new HashSet<string>();
        readonly HashSet<int> pendingBoxes = new HashSet<int>();
        readonly List<Motion> pendingCartRolls = new List<Motion>();
        readonly List<Motion> pendingCartFalls = new List<Motion>();
        readonly Dictionary<int, List<Motion>> pendingGemFalls = new Dictionary<int, List<Motion>>();
        readonly HashSet<int> pendingTurtleRollActors = new HashSet<int>();
        Sprite turtleArt, turtleRetract, turtleShell;
        int startingViolets;
        bool observedFocusedShell, emergenceRequested;
        const int FocusSeed = 67723, FocusTurn = 4, FocusActor = 63, FocusRow = 6, FocusFrom = 5, FocusTo = 8;
        const string FocusSource = "turn_4_match_4";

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
            if (packet.runs.Length != seeds.Length || packet.runs.Any(r => r == null || r.level != 59))
                throw new InvalidOperationException("Expected only the current Level 59 routes.");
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
                "The isolated Level 59 assets and replay are required.");
            var definition = uiAssets.boards.levels[58];
            level = JsonUtility.FromJson<LevelData>(definition.text);
            routes = ValidatedRoutes(level, checkedRoutes);
            route = routes[0];
            Need(level.id == "C02_L059" && level.globalLevel == 59 && level.initialPowerUps.Length == 0,
                "Wrong original level definition.");
            report.definitionSHA256 = ProfileJson.Hash(definition.text);
            report.routesSHA256 = ProfileJson.Hash(checkedRoutes.text);
            turtleArt = Resources.Load<Sprite>("HOTR_Turtle51/Turtle_Idle");
            turtleRetract = Resources.Load<Sprite>("HOTR_Turtle51/Turtle_Retracting");
            turtleShell = Resources.Load<Sprite>("HOTR_Turtle51/Turtle_Shell");
            Need(turtleArt && turtleRetract && turtleShell && level.turtleRollVersion == 1,
                 "Expected all approved Turtle artwork and enabled Level 59 Turtle rules.");

            var preview = Instantiate(uiAssets);
            preview.boards = Instantiate(uiAssets.boards);
            preview.boards.levels = uiAssets.boards.levels.Take(59).ToArray();
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            GameLocale.Select(0);
            game = new GameObject("Level 59 owner review").AddComponent<GameplayScreen>();
            game.enabled = false;
            game.uiAssets = preview;
            game.initialLevel = 59;
            game.initialSeed = (uint)route.seed;
            game.showLevelIntro = false;
            game.playbackSpeed = 1;
            game.HintsEnabled = true;
            game.ManualPlaytestProtected = true;
            game.ReviewInputBlocked = true;
            game.LevelLoaded += number => { if (number != 59) Fail("The review left Level 59."); };
            game.ModelTurnAccepted += Accepted;
            game.StepStarted += step => { if (step.kind == "reject") report.rejectedAnimations++; };
            game.enabled = true;

            yield return WaitReady();
            retrySeed = (uint)route.seed;
            Hud.RetryPressed = () => Load(retrySeed);
            Hud.ContinuePressed = () => { route = routes[0]; Load((uint)route.seed); };
            CheckOpening((uint)route.seed);
            HeartOfTheRain.App.Launch.StartupMilestones99.SubmitLogoFrame();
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
                    case "status59": Publish(); break;
                    case "begin59": yield return Begin(); break;
                    case "retry59": yield return Retry(); break;
                    case "restart59":
                        report.replayMode = false;
                        route = routes[0];
                        Load((uint)route.seed);
                        yield return WaitReady();
                        CheckOpening((uint)route.seed);
                        yield return Manual("FinalManualOpeningUnity.png");
                        break;
                    default: throw new InvalidOperationException("Unsupported Level 59 command.");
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
            report.cartRolls = report.cartFalls = report.releasedGhosts = report.clearedViolets = report.deliveredCarts = report.gemFalls = 0;
            report.powerActivations = report.powerObstacleHits = report.turtlePowerContacts = report.rollsBelowTop = 0;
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
            if (game.CurrentSeed == FocusSeed && game.Model.Turn == FocusTurn)
                Need(report.emergence != null, "Missing the exact frame of the Turtle emerging beside grass.");
            report.actionAudits.Add(new TurnAudit {
                turn = game.Model.Turn, moves = game.Model.Moves, fingerprint = Fingerprint(game.Model),
                checkpointSHA256 = CheckpointHash(game.Model), ghosts = game.Model.Goals["ghost"],
                violets = game.Model.Goals["violet"], millcarts = game.Model.Goals["millcart"],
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
                Need(report.releasedGhosts == Goal(level, "ghost") && report.clearedViolets == Goal(level, "violet") &&
                     report.deliveredCarts == Goal(level, "millcart"), "Goal removals or releases did not account for the full route.");
                foreach (string key in new[] { "spiritBoxRelease", "grassRemovalMesh" })
                    Need(report.renderWitnesses.Any(w => w.key == key), "Missing live renderer: " + key);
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

                report.replayPassed = true;
                report.status = "CLEARED_LEVEL59";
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
            report.status = "RETRY_LEVEL59_READY";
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
            pendingBoxes.Clear();
            pendingCartRolls.Clear(); pendingTurtleRollActors.Clear();
            pendingCartFalls.Clear();
            game.Load(58, seed, "level59_qa_retry");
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
            report.status = "MANUAL_LEVEL59_READY";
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
            foreach (var piece in board.Pieces.Values.Where(p => p.family == "millcart" || p.family == "ghostbox")) {
                string key = piece.family == "millcart" ? "turtle_1" : BoardPresentation.BodyKey(piece);
                var draws = Draws().Where(d => d.pieceId == piece.id && d.key == key && d.alpha > .1f).ToArray();
                Need(draws.Length == 1, "Missing unique opening obstacle pose: " + key);
                var renderer = FindRenderer(draws[0]);
                Need(renderer, "Missing actual opening obstacle renderer: " + key);
                if (piece.family != "millcart") continue;
                Need(UsesTurtleArt(renderer.sprite), "An opening Turtle does not display the approved sprite.");
                report.turtleWorldTexture = renderer.sprite.texture.name;
            }
        }

        static bool UsesArt(Sprite sprite, Sprite approved) => sprite && sprite.texture == approved.texture && sprite.rect == approved.rect;
        bool UsesTurtleArt(Sprite sprite) => UsesArt(sprite, turtleArt);

        // The HUD credits a collected goal at the end of its flight.
        bool GoalFlightsPending() => Field<BoardPresentation>(game, "presentation")
            .GoalFlightsPending(Field<float>(game, "clock"));

        void CheckSettled() {
            var board = game.Model;
            board.Validate();
            Need(board.Level.id == level.id && game.CurrentLevel == 59 && board.Active.Count == level.activeCells.Length &&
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
            int violets = board.Pieces.Values.Count(p => p.family == "violet");
            int carts = board.Pieces.Values.Count(p => p.family == "millcart");
            int boxes = board.Pieces.Values.Count(p => p.family == "ghostbox");
            Need(board.Goals["violet"] == violets && board.Goals["millcart"] == carts &&
                 boxes == (board.Goals["ghost"] == 0 ? 0 : level.obstacles.Count(o => o.family == "ghostbox")),
                 "The live obstacles and Spirit Box lifetime disagree with the settled goals.");
            var renderer = Field<Transform>(game, "root").Find("Connected grass bed 413").GetComponent<MeshRenderer>();
            Need(Grass.VisibleCells == violets && Grass.Mesh.vertexCount == violets * 4 &&
                 Grass.Mesh.GetIndexCount(0) == violets * 6 && renderer && renderer.enabled &&
                 renderer.sharedMaterial && renderer.sharedMaterial.shader && renderer.sharedMaterial.shader.isSupported,
                 "The joined grass mesh does not match the live settled grass.");

            var moves = Field<Text>(Hud, "moves");
            var families = Field<string[]>(Hud, "goalFamilies");
            var counters = Field<List<Text>>(Hud, "goalCounters");
            Need(moves && moves.text == board.Moves.ToString() &&
                 families.OrderBy(f => f).SequenceEqual(board.Goals.Keys.OrderBy(f => f)) &&
                 counters.Count == families.Length, "Live HUD and board totals disagree.");
            var goalIndex = Array.IndexOf(families, "millcart");
            Need(goalIndex >= 0 && UsesTurtleArt(Hud.MillCartGoalIcon), "The Turtle goal sprite binding differs.");
            var goalIcon = counters[goalIndex].transform.parent.GetComponentsInChildren<Image>(false)
                .FirstOrDefault(image => image.enabled && UsesTurtleArt(image.sprite));
            Need(goalIcon, "The actual Turtle HUD image is missing the approved sprite.");
            report.turtleGoalTexture = goalIcon.sprite.texture.name;
            Need(Field<BoardPresentation>(game, "presentation").TurtleRoll51, "The approved Level 59 Turtle rules are inactive.");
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
                pendingBoxes.Clear();
                pendingCartRolls.Clear(); pendingTurtleRollActors.Clear();
                pendingCartFalls.Clear();
                startingViolets = Goal(turn.steps[0].before, "violet");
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
                report.powerObstacleHits += step.damage.Count(d => d.family == "ghostbox" || d.family == "violet");
            }
            int ghosts = Goal(step.before, "ghost") - Goal(step.after, "ghost");
            int violets = Goal(step.before, "violet") - Goal(step.after, "violet");
            int carts = Goal(step.before, "millcart") - Goal(step.after, "millcart");
            var boxesBefore = step.before.pieces.Where(p => p.family == "ghostbox").ToArray();
            var boxesAfter = step.after.pieces.Where(p => p.family == "ghostbox").ToArray();
            var delivered = step.removed.Where(r => r.piece.family == "millcart").ToArray();
            Need(ghosts == step.collections.Where(c => c.family == "ghost").Sum(c => c.amount) &&
                 violets == step.removed.Count(r => r.piece.family == "violet") && carts == delivered.Length &&
                 delivered.All(r => step.kind == "cartExit" && r.piece.y == 0),
                 "Goal releases or removals do not conserve their raw credits, or a cart exited above the bottom.");
            foreach (var credit in step.collections.Where(c => c.family == "ghost")) {
                var source = boxesBefore.Single(p => p.x == credit.x && p.y == credit.y);
                pendingBoxes.Add(source.id);
            }
            if (Goal(step.after, "ghost") > 0)
                Need(boxesBefore.Select(p => p.id).OrderBy(id => id).SequenceEqual(boxesAfter.Select(p => p.id).OrderBy(id => id)),
                     "A reusable Spirit Box vanished before the final release.");
            report.releasedGhosts += ghosts;
            report.clearedViolets += violets;
            report.deliveredCarts += carts;
            if (step.turtleRoll != null) {
                var roll = step.turtleRoll;
                Need(step.kind == "cartTravel" && (roll.direction == -1 || roll.direction == 1) &&
                     roll.rollStart > 0 && roll.unrollStart >= roll.rollStart && !string.IsNullOrEmpty(roll.sourceId) &&
                     step.before.pieces.Any(p => p.id == roll.actorId && p.family == "millcart" && p.y == roll.row && p.x == roll.fromX),
                     "A raw Turtle roll has no valid owning actor, row or trigger.");
                pendingTurtleRollActors.Add(roll.actorId);
                foreach (var hit in step.damage.Where(d => d.family == "ghostbox" &&
                         step.after.pieces.Any(p => p.id == d.id && p.family == "ghostbox")))
                    Need(hit.y == roll.row && hit.x == roll.toX + roll.direction &&
                         step.damage.Count(d => d.id == hit.id) == 1,
                         "A surviving Spirit Box was bypassed or struck twice by the same roll.");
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

        ConnectedGrassBed413 Grass => Field<ConnectedGrassBed413>(game, "grassBed");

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
                foreach (var d in Draws().Where(d => d.bank == "body" && d.alpha > .08f)) {
                    ObserveEmergence(d);
                    if (d.key == "ghostbox_open" && pendingBoxes.Contains(d.pieceId))
                        WitnessSprite("spiritBoxRelease", d);
                    if (d.key == "turtle_retract" && pendingTurtleRollActors.Contains(d.pieceId))
                        WitnessSprite("retractingTurtle", d);
                    if (d.key == "turtle_shell" && pendingCartRolls.Any(m => m.fromY < level.rows - 1 && Between(d, m, true)))
                        WitnessSprite("rollingCartBelowTop", d);
                    if (d.key == "turtle_shell" && pendingCartRolls.Any(m => Between(d, m, true)))
                        WitnessSprite("rollingCart", d);
                    if (d.key == "turtle_1" && pendingCartFalls.Any(m => Between(d, m, false)))
                        WitnessSprite("fallingCart", d);
                    if (pendingGemFalls.TryGetValue(d.pieceId, out var legs) && legs.Any(m => Between(d, m, false)))
                        WitnessSprite("fallingGem", d);
                }
                if (Grass.VisibleCells < startingViolets && Grass.Mesh.vertexCount == Grass.VisibleCells * 4 &&
                    !report.renderWitnesses.Any(w => w.key == "grassRemovalMesh"))
                    report.renderWitnesses.Add(new RenderWitness { key = "grassRemovalMesh", texture = Grass.Mesh.name,
                        frame = Time.frameCount, turn = game.Model.Turn, x = startingViolets, y = Grass.VisibleCells });

                report.auditedFrames++;
            } catch (Exception e) { Fail(e.ToString()); }
        }

        static bool ContainsFocusedRoll(BoardStep step) {
            if (step == null) return false;
            var roll = step.turtleRoll;
            if (roll != null && roll.actorId == FocusActor && roll.sourceId == FocusSource &&
                roll.row == FocusRow && roll.fromX == FocusFrom && roll.toX == FocusTo)
                return true;
            return step.playbackTracks != null && step.playbackTracks.Any(track => ContainsFocusedRoll(track.step));
        }

        void ObserveEmergence(DrawSprite draw) {
            if (emergenceRequested || game.CurrentSeed != FocusSeed || game.Model.Turn != FocusTurn ||
                draw.pieceId != FocusActor || Mathf.Abs(draw.y - FocusRow) > .015f)
                return;
            if (draw.key == "turtle_shell" && draw.x > FocusFrom + .2f && draw.x < FocusTo - .2f &&
                ContainsFocusedRoll(Field<BoardStep>(game, "current"))) {
                observedFocusedShell = true;
                return;
            }
            if (!observedFocusedShell || draw.key != "turtle_retract" || Mathf.Abs(draw.x - FocusTo) > .015f ||
                !ContainsFocusedRoll(Field<BoardStep>(game, "current")))
                return;
            var renderer = FindRenderer(draw);
            Need(renderer && UsesArt(renderer.sprite, turtleRetract), "Exact Turtle emergence renderer or approved artwork is missing.");
            var point = ScreenPoint(FocusTo, FocusRow);
            var previous = ScreenPoint(FocusTo - 1, FocusRow);
            var result = new EmergenceProof {
                seed = FocusSeed, turn = FocusTurn, actorId = FocusActor, sourceId = FocusSource,
                row = FocusRow, fromX = FocusFrom, toX = FocusTo, texture = renderer.sprite.texture.name,
                clock = game.VerificationPlaybackClock, phaseAge = game.VerificationPlaybackAge,
                frame = Time.frameCount, pixelX = Mathf.RoundToInt(point.x), pixelY = Mathf.RoundToInt(point.y),
                radius = Mathf.RoundToInt((point - previous).magnitude * .4f), width = Screen.width, height = Screen.height
            };
            emergenceRequested = true;
            StartCoroutine(CaptureEmergence(result));
        }

        IEnumerator CaptureEmergence(EmergenceProof result) {
            yield return new WaitForEndOfFrame();
            Need(Time.frameCount == result.frame, "Emergence readback shifted to a different frame.");
            var screenshot = ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(At("TurtleEmergenceUnity.png"), screenshot.EncodeToPNG()); }
            finally { Destroy(screenshot); }
            report.emergence = result;
        }

        static bool Between(DrawSprite draw, Motion motion, bool horizontal) {
            if (draw.pieceId != motion.id) return false;
            if (horizontal)
                return Mathf.Abs(draw.y - motion.fromY) < .02f && draw.x > Math.Min(motion.fromX, motion.toX) + .03f &&
                    draw.x < Math.Max(motion.fromX, motion.toX) - .03f;
            return draw.x >= Math.Min(motion.fromX, motion.toX) - .02f && draw.x <= Math.Max(motion.fromX, motion.toX) + .02f &&
                draw.y < motion.fromY - .03f && draw.y > motion.toY + .03f;
        }

        void WitnessSprite(string key, DrawSprite draw) {
            if (report.renderWitnesses.Any(w => w.key == key)) return;
            var renderer = FindRenderer(draw);
            if (renderer && (key == "rollingCart" || key == "rollingCartBelowTop"))
                Need(UsesArt(renderer.sprite, turtleShell), "Shell travel used the wrong approved artwork.");
            if (renderer && key == "retractingTurtle")
                Need(UsesArt(renderer.sprite, turtleRetract), "Retraction used the wrong approved artwork.");
            if (renderer && key == "fallingCart")
                Need(UsesTurtleArt(renderer.sprite), "The falling Turtle used the wrong approved artwork.");
            if (renderer) report.renderWitnesses.Add(new RenderWitness {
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
                report.ghosts = b.Goals["ghost"];
                report.violets = b.Goals["violet"];
                report.millcarts = b.Goals["millcart"];
                report.ghostBoxes = b.Pieces.Values.Count(p => p.family == "ghostbox");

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
                        id = p?.id ?? 0, hp = p?.hp ?? 0, color = p?.color ?? -1, family = p?.family ?? "" };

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
            report.status = "FAIL_LEVEL59_ANDROID";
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
