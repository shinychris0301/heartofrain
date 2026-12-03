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
    public sealed class ChapterTwoAndroid64AProbe : MonoBehaviour {
        public const string Revision = "level64-pumpkin-turtle-grass-mono-v1";
        public const string Package = "com.hotr.chaptertwo20261123";
        const string ReportName = "Level64ADevice.json";
        const string CommandName = "Level64ACommand.json";
        const string PumpkinIntactPath = "HOTR_ChapterTwoObstacles/Pumpkin_Intact";
        const string TurtlePath = "HOTR_Turtle51/Turtle_Idle";

        public GameplayUIAssets uiAssets;
        public TextAsset checkedRoutes;

        [Serializable] sealed class Command { public string id, command; }
        [Serializable] sealed class ScreenCell {
            public int x, y, px, py, id, hp, color, ownerId;
            public string family;
        }
        [Serializable] sealed class AuthorMove {
            public string kind, before, after;
            public int fromX, fromY, toX, toY;
        }
        [Serializable] sealed class TurnAudit {
            public int turn, moves, pumpkins, turtles, violets;
            public string fingerprint, checkpointSHA256;
        }
        [Serializable] sealed class RenderWitness {
            public string key, texture;
            public int id, frame, turn;
            public float x, y;
        }
        [Serializable] sealed class Result {
            public string revision = Revision, package, runId, definitionSHA256, routesSHA256, scriptingBackend;
            public int pointerBits;
            public string pumpkinWorldTexture, pumpkinGoalTexture, turtleWorldTexture, turtleGoalTexture, grassGoalTexture, grassWorldTexture;
            public string commandId = "", status = "INITIALIZING", error = "", modelStatus, fingerprint, checkpointSHA256;
            public string scope = "Live isolated Level 64 GameplayScreen, actual OS gestures and normal-speed playback.";
            public int level, seed, columns, rows, activeCells, width, height, turn, moves;
            public int pumpkins, turtles, violets, gemCount, powerCount;
            public int checks, auditedFrames, errors, exceptions, assertions, acceptedActions, rejectedAnimations;
            public int clearedPumpkins, damagedPumpkins, pumpkinFalls, powerPumpkinHits;
            public int clearedGrass, deliveredTurtles, turtleRolls, lowerRowRolls, turtleFalls, shellPowerContacts, shellPumpkinStops, shellPumpkinClears;
            public bool manualFresh, replayMode, replayPassed, retryPassed;
            public float boardFirstCellX, boardFirstCellY, columnDX, columnDY, rowDX, rowDY;
            public int pumpkinHudLeft, pumpkinHudTop, pumpkinHudRight, pumpkinHudBottom;
            public int[] turtleHudBounds;
            public AuthorMove nextGesture;
            public ScreenCell[] cells;
            public List<TurnAudit> actionAudits = new List<TurnAudit>();
            public List<RenderWitness> renderWitnesses = new List<RenderWitness>();
        }

        static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly MethodInfo Position = typeof(GameplayScreen).GetMethod("Position", Private);
        readonly Result report = new Result();
        readonly HashSet<string> commandIds = new HashSet<string>();
        readonly List<Motion> fallingPumpkins = new List<Motion>();
        readonly List<Motion> fallingTurtles = new List<Motion>();
        readonly List<Motion> rollingTurtles = new List<Motion>();
        readonly HashSet<int> retractingTurtles = new HashSet<int>();
        readonly HashSet<int> damagedThisTurn = new HashSet<int>();

        LevelData level;
        GameplayScreen game;
        CampaignReplay[] routes;
        CampaignReplay route;
        uint retrySeed;
        bool ready, actionPending;

        static T Field<T>(object instance, string name) =>
            (T)instance.GetType().GetField(name, Private).GetValue(instance);
        GameplayHUD Hud => game.GetComponent<GameplayHUD>();
        ConnectedGrassBed413 Grass => Field<ConnectedGrassBed413>(game, "grassBed");
        string At(string name) => Path.Combine(Application.persistentDataPath, name);
        static string Fingerprint(BoardModel board) => CampaignReplayRules.Fingerprint(board);
        static string CheckpointHash(BoardModel board) => ProfileJson.Hash(JsonUtility.ToJson(board.Checkpoint()));

        public static CampaignReplay[] ValidatedRoutes(LevelData definition, TextAsset routes) {
            var packet = JsonUtility.FromJson<CampaignReplaySet>(routes.text);
            var seeds = new[] { definition.tileSeed }.Concat(definition.retryOpeningSeeds).ToArray();
            if (packet.runs.Length != seeds.Length || packet.runs.Any(r => r == null || r.level != 64))
                throw new InvalidOperationException("Expected only the current Level 64 routes.");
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
            report.scriptingBackend = Type.GetType("Mono.Runtime") != null ? "Mono" : "Unknown";
            report.pointerBits = IntPtr.Size * 8;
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
                "The isolated Level 64 assets and replay are required.");
            Need(report.scriptingBackend == "Mono" && report.pointerBits == 32, "Expected the isolated 32-bit Mono QA runtime.");
            var definition = uiAssets.boards.levels[63];
            level = JsonUtility.FromJson<LevelData>(definition.text);
            routes = ValidatedRoutes(level, checkedRoutes);
            route = routes[0];
            Need(level.id == "C02_L064" && level.globalLevel == 64 && level.initialPowerUps.Length == 0,
                "Wrong original level definition.");
            report.definitionSHA256 = ProfileJson.Hash(definition.text);
            report.routesSHA256 = ProfileJson.Hash(checkedRoutes.text);
            Need(level.chapterTwoReferenceVersion == 1 && level.turtleRollVersion == 1 && ConnectedGrassBed413.EnabledFor(level) &&
                 level.goals.Select(g => g.family).OrderBy(f => f).SequenceEqual(new[] { "millcart", "pumpkin", "violet" }),
                 "The authored Turtle, Pumpkin and grass rules are required.");
            Need(SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3,
                 "The normal QA launcher must start on OpenGL ES 3.");

            var preview = Instantiate(uiAssets);
            preview.boards = Instantiate(uiAssets.boards);
            preview.boards.levels = uiAssets.boards.levels.Take(64).ToArray();
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            GameLocale.Select(0);
            game = new GameObject("Level 64 owner review").AddComponent<GameplayScreen>();
            game.enabled = false;
            game.uiAssets = preview;
            game.initialLevel = 64;
            game.initialSeed = (uint)route.seed;
            game.showLevelIntro = false;
            game.playbackSpeed = 1;
            game.HintsEnabled = true;
            game.ManualPlaytestProtected = true;
            game.ReviewInputBlocked = true;
            game.LevelLoaded += number => { if (number != 64) Fail("The review left Level 64."); };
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
                    case "status64": Publish(); break;
                    case "begin64": yield return Begin(); break;
                    case "retry64": yield return Retry(); break;
                    case "restart64":
                        report.replayMode = false;
                        route = routes[0];
                        Load((uint)route.seed);
                        yield return WaitReady();
                        CheckOpening((uint)route.seed);
                        yield return Manual("FinalManualOpeningUnity.png");
                        break;
                    default: throw new InvalidOperationException("Unsupported Level 64 command.");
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
            report.clearedPumpkins = report.damagedPumpkins = report.pumpkinFalls = report.powerPumpkinHits = 0;
            report.clearedGrass = report.deliveredTurtles = report.turtleRolls = report.lowerRowRolls = report.turtleFalls = 0;
            report.shellPowerContacts = report.shellPumpkinStops = report.shellPumpkinClears = 0;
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
                checkpointSHA256 = CheckpointHash(game.Model), pumpkins = game.Model.Goals["pumpkin"],
                turtles = game.Model.Goals["millcart"], violets = game.Model.Goals["violet"]
            });
            if (report.acceptedActions < route.actions.Length) {
                Need(game.Model.Status == "Playing", "Replay ended before its final route action.");
                report.status = "WAITING_OS_GESTURE";
                game.ReviewInputBlocked = false;
            } else {
                Need(game.Model.Status == "Won" && game.Model.Goals.Values.All(n => n == 0),
                    "The actual route did not clear all goals.");
                Need(report.clearedPumpkins == level.goals.Single(g => g.family == "pumpkin").count,
                     "Each removed Pumpkin must contribute one goal credit.");
                Need(report.deliveredTurtles == level.goals.Single(g => g.family == "millcart").count &&
                     report.clearedGrass == level.goals.Single(g => g.family == "violet").count,
                     "Each bottom delivery and grass clearance must credit its goal once.");
                Need(report.renderWitnesses.Any(w => w.key == "grassRemovalMesh"), "The joined grass removal must be visible.");
                if (report.turtleRolls > 0)
                    Need(report.renderWitnesses.Any(w => w.key == "rollingTurtle"), "A horizontal shell roll needs a visible witness.");
                if (report.lowerRowRolls > 0)
                    Need(report.renderWitnesses.Any(w => w.key == "rollingTurtleBelowTop"), "The lower-row shell needs a visible witness.");
                if (report.turtleFalls > 0)
                    Need(report.renderWitnesses.Any(w => w.key == "fallingTurtle"), "A Turtle fall needs a visible body witness.");
                Need(report.damagedPumpkins > 0 && report.renderWitnesses.Any(w => w.key == "damagedPumpkin"),
                     "A first Pumpkin hit needs a visible damaged stage.");
                if (report.pumpkinFalls > 0)
                    Need(report.renderWitnesses.Any(w => w.key == "fallingPumpkin"), "A Pumpkin fall needs a visible moving body.");

                report.replayPassed = true;
                report.status = "CLEARED_LEVEL64";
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
            report.status = "RETRY_LEVEL64_READY";
            game.ReviewInputBlocked = false;
            yield return Shot("RetryOpeningUnity.png");
            Publish();
        }

        void Load(uint seed) {
            Hud.Close(false);
            game.SetPause(false);
            game.DeferTerminalPresentation = report.replayMode;
            game.ReviewInputBlocked = true;
            fallingPumpkins.Clear();
            fallingTurtles.Clear();
            rollingTurtles.Clear();
            retractingTurtles.Clear();
            damagedThisTurn.Clear();
            game.Load(63, seed, "level64_qa_retry");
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
            report.status = "MANUAL_LEVEL64_READY";
            game.ReviewInputBlocked = false;
            yield return Shot(name);
            Publish();
        }

        static int Goal(BoardSnapshot snapshot, string family) => snapshot.goals.Single(g => g.family == family).count;

        void CheckOpening(uint seed) {
            var board = game.Model;
            Need(board.Turn == 0 && board.Status == "Playing" && board.Moves == level.movesProposal &&
                 game.CurrentSeed == seed, "Wrong fresh opening or retry seed.");
            var expected = new BoardModel(level, seed);
            Need(CheckpointHash(board) == CheckpointHash(expected), "Fresh live opening does not match authored placements and RNG.");
            if (seed == route.seed)
                Need(Fingerprint(board) == route.actions[0].before, "Opening does not match the native replay.");
            CheckSettled();
            var intact = Resources.Load<Texture2D>(PumpkinIntactPath);
            Need(intact, "The approved Pumpkin opening texture is missing.");
            foreach (var piece in board.Pieces.Values.Where(p => p.family == "pumpkin")) {
                var draws = Draws().Where(d => d.key == "pumpkin_2" && d.alpha > .1f && d.pieceId == piece.id).ToArray();
                Need(draws.Length == 1, "Missing unique intact Pumpkin for its authored actor.");
                var renderer = FindRenderer(draws[0]);
                Need(renderer && renderer.sprite.texture == intact, "The live intact Pumpkin uses different artwork.");
                report.pumpkinWorldTexture = renderer.sprite.texture.name;
            }
            var turtleArt = Resources.Load<Texture2D>(TurtlePath);
            Need(turtleArt, "The approved Turtle artwork is missing.");
            foreach (var piece in board.Pieces.Values.Where(p => p.family == "millcart")) {
                var draws = Draws().Where(d => d.key == "turtle_1" && d.alpha > .1f && d.pieceId == piece.id).ToArray();
                Need(draws.Length == 1, "Missing unique Turtle for its authored actor.");
                var renderer = FindRenderer(draws[0]);
                Need(renderer && renderer.sprite.texture == turtleArt, "The live Turtle uses different artwork.");
                report.turtleWorldTexture = renderer.sprite.texture.name;
            }
        }

        static bool UsesArt(Sprite sprite, Sprite approved) => sprite && approved && sprite.texture == approved.texture && sprite.rect == approved.rect;

        // The HUD credits a collected goal at the end of its flight.
        bool GoalFlightsPending() => Field<BoardPresentation>(game, "presentation")
            .GoalFlightsPending(Field<float>(game, "clock"));

        void CheckSettled() {
            var board = game.Model;
            board.Validate();
            Need(board.Level.id == level.id && game.CurrentLevel == 64 && board.Active.Count == level.activeCells.Length &&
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
            Need(board.Goals["pumpkin"] == board.Pieces.Values.Count(p => p.family == "pumpkin"),
                 "Settled Pumpkin count differs from the goal.");
            int grass = board.Goals["violet"];
            var grassPieces = board.Pieces.Values.Where(p => p.family == "violet").ToArray();
            Need(grass == grassPieces.Length && board.Goals["millcart"] == board.Pieces.Values.Count(p => p.family == "millcart"),
                 "Settled Turtles and grass differ from the current goals.");
            var grassNode = Field<Transform>(game, "root").Find("Connected grass bed 413");
            var grassRenderer = grassNode ? grassNode.GetComponent<MeshRenderer>() : null;
            Need(Grass != null && Grass.VisibleCells == grass && Grass.Mesh.vertexCount == grass * 4 &&
                 Grass.Mesh.GetIndexCount(0) == grass * 6 && grassRenderer && grassRenderer.enabled &&
                 grassRenderer.sharedMaterial && grassRenderer.sharedMaterial.shader.isSupported &&
                 grassRenderer.sharedMaterial.mainTexture == Resources.Load<Texture2D>("HOTR_Grass413/Bed"),
                 "The live connected grass geometry or artwork differs from the settled bed.");
            report.grassWorldTexture = grassRenderer.sharedMaterial.mainTexture.name;
            var vertices = Grass.Mesh.vertices;
            var renderedGrass = new HashSet<int>();
            for (int i = 0; i < vertices.Length; i += 4) {
                var center = (vertices[i] + vertices[i + 2]) * .5f;
                int x = Mathf.RoundToInt(center.x + (level.columns - 1) * .5f);
                int y = Mathf.RoundToInt(center.y + (level.rows - 1) * .5f);
                Need(board.Inside(x, y) && renderedGrass.Add(board.Key(x, y)), "A grass quad is duplicated or outside the live mask.");
            }
            Need(renderedGrass.SetEquals(grassPieces.Select(p => board.Key(p.x, p.y))), "A grass quad is on the wrong settled cell.");
            Need(Field<BoardPresentation>(game, "presentation").TurtleRoll51, "The approved Turtle presentation is inactive.");

            var moves = Field<Text>(Hud, "moves");
            var families = Field<string[]>(Hud, "goalFamilies");
            var counters = Field<List<Text>>(Hud, "goalCounters");
            Need(moves && moves.text == board.Moves.ToString() && families.OrderBy(f => f).SequenceEqual(board.Goals.Keys.OrderBy(f => f)) &&
                 counters.Count == families.Length, "Live HUD and board totals disagree.");
            int pumpkinIndex = Array.IndexOf(families, "pumpkin");
            var expectedArt = Resources.Load<Sprite>(PumpkinIntactPath);
            var icon = counters[pumpkinIndex].transform.parent.GetComponentsInChildren<Image>(false)
                .FirstOrDefault(image => image.enabled && UsesArt(image.sprite, expectedArt));
            Need(icon, "The actual Pumpkin goal image is missing the approved artwork.");
            report.pumpkinGoalTexture = icon.sprite.texture.name;
            var corners = new Vector3[4];
            icon.rectTransform.GetWorldCorners(corners);
            var lower = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            var upper = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            report.pumpkinHudLeft = Mathf.RoundToInt(lower.x);
            report.pumpkinHudTop = Screen.height - Mathf.RoundToInt(upper.y);
            report.pumpkinHudRight = Mathf.RoundToInt(upper.x);
            report.pumpkinHudBottom = Screen.height - Mathf.RoundToInt(lower.y);
            var turtleIcon = CheckGoalArt("millcart", Resources.Load<Sprite>(TurtlePath));
            report.turtleGoalTexture = turtleIcon.sprite.texture.name;
            turtleIcon.rectTransform.GetWorldCorners(corners);
            lower = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            upper = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            report.turtleHudBounds = new[] { Mathf.RoundToInt(lower.x), Screen.height - Mathf.RoundToInt(upper.y),
                Mathf.RoundToInt(upper.x), Screen.height - Mathf.RoundToInt(lower.y) };
            report.grassGoalTexture = CheckGoalArt("violet", Hud.VioletGoalIcon).sprite.texture.name;
            for (int i = 0; i < families.Length; i++) {
                int count = board.Goals[families[i]];
                Need(counters[i].text == (count == 0 ? "\u2713" : count.ToString()), "The settled goal counter differs after its flights.");
            }

            Image CheckGoalArt(string family, Sprite art) {
                var label = counters[Array.IndexOf(families, family)];
                var image = label.transform.parent.GetComponentsInChildren<Image>(false)
                    .FirstOrDefault(candidate => candidate.enabled && UsesArt(candidate.sprite, art));
                Need(image, "The live " + family + " goal icon differs from the approved artwork.");
                return image;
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
                fallingPumpkins.Clear();
                fallingTurtles.Clear();
                rollingTurtles.Clear();
                retractingTurtles.Clear();
                damagedThisTurn.Clear();
                foreach (var step in turn.steps) CheckRaw(step);
                foreach (var contact in turn.steps.SelectMany(step => step.turtlePowerContacts))
                    Need(turn.steps.Count(s => s.kind == "power" && s.powerActivationId == contact.powerActivationId) == 1,
                         "A shell-consumed power item must activate exactly once in the turn.");
            } catch (Exception e) { Fail(e.ToString()); }
        }

        void CheckRaw(BoardStep step) {
            int cleared = Goal(step.before, "pumpkin") - Goal(step.after, "pumpkin");
            Need(cleared == step.removed.Count(r => r.piece.family == "pumpkin"),
                 "A Pumpkin removal did not produce exactly one goal credit.");
            report.clearedPumpkins += cleared;
            int grass = Goal(step.before, "violet") - Goal(step.after, "violet");
            int turtles = Goal(step.before, "millcart") - Goal(step.after, "millcart");
            var delivered = step.removed.Where(r => r.piece.family == "millcart").ToArray();
            Need(grass == step.removed.Count(r => r.piece.family == "violet") && turtles == delivered.Length &&
                 delivered.All(r => step.kind == "cartExit" && r.piece.y == 0),
                 "Grass and bottom Turtle deliveries must credit exactly one goal.");
            report.clearedGrass += grass;
            report.deliveredTurtles += turtles;
            var roll = step.turtleRoll;
            if (roll != null) {
                Need(step.kind == "cartTravel" && (roll.direction == -1 || roll.direction == 1) && roll.rollStart > 0 &&
                     roll.unrollStart >= roll.rollStart && !string.IsNullOrEmpty(roll.sourceId) &&
                     step.before.pieces.Any(p => p.id == roll.actorId && p.family == "millcart" && p.y == roll.row && p.x == roll.fromX),
                     "A Turtle roll lost its source, row or owning actor.");
                retractingTurtles.Add(roll.actorId);
                foreach (var hit in step.damage.Where(d => d.family == "pumpkin")) {
                    Need(hit.y == roll.row && step.damage.Count(d => d.id == hit.id) == 1,
                         "A shell hit leaves its row or damages a Pumpkin twice.");
                    if (hit.afterHP > 0) {
                        Need(hit.x == roll.toX + roll.direction, "A shell crossed a surviving Pumpkin.");
                        report.shellPumpkinStops++;
                    } else {
                        Need(step.removed.Count(r => r.piece.id == hit.id && r.piece.family == "pumpkin") == 1 &&
                             (roll.toX - hit.x) * roll.direction >= 0, "A shell must clear and cross a one-hit Pumpkin.");
                        report.shellPumpkinClears++;
                    }
                }
                foreach (var contact in step.turtlePowerContacts)
                    Need(contact.actorId == roll.actorId && contact.y == roll.row && contact.rollSourceId == roll.sourceId &&
                         step.removed.Count(r => r.piece.id == contact.itemId && r.piece.family == "power" && r.cause == "turtle_power") == 1,
                         "A shell must consume each item at the owned contact.");
                report.shellPowerContacts += step.turtlePowerContacts.Count;
            }
            foreach (var hit in step.damage.Where(damage => damage.family == "pumpkin")) {
                Need((hit.beforeHP == 2 || hit.beforeHP == 1) && hit.afterHP == hit.beforeHP - 1,
                    "A Pumpkin hit must remove only one layer.");
                if (hit.afterHP == 1) {
                    damagedThisTurn.Add(hit.id);
                    report.damagedPumpkins++;
                }
                if (step.kind == "power") report.powerPumpkinHits++;
            }
            foreach (var motion in step.motion.Where(m => !m.spawned)) {
                var prior = step.before.pieces.FirstOrDefault(p => p.id == motion.id);
                if (prior == null) continue;
                if (prior.family == "pumpkin" && motion.toY < motion.fromY) {
                    fallingPumpkins.Add(motion);
                    report.pumpkinFalls++;
                } else if (prior.family == "millcart" && step.kind == "cartTravel") {
                    Need(roll != null && roll.actorId == motion.id && motion.fromY == motion.toY,
                         "A Turtle shell left its roll row.");
                    if (motion.fromX == motion.toX) continue;
                    rollingTurtles.Add(motion);
                    report.turtleRolls++;
                    if (motion.fromY < level.rows - 1) report.lowerRowRolls++;
                } else if (prior.family == "millcart" && motion.toY < motion.fromY) {
                    fallingTurtles.Add(motion);
                    report.turtleFalls++;
                }
            }
        }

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
                foreach (var draw in Draws().Where(d => d.bank == "body" && d.alpha > .08f &&
                                                       (d.key == "pumpkin_1" || d.key == "pumpkin_2"))) {
                    if (draw.key == "pumpkin_1" && damagedThisTurn.Contains(draw.pieceId))
                        WitnessSprite("damagedPumpkin", draw, "Pumpkin_Damaged");
                    if (fallingPumpkins.Any(m => m.id == draw.pieceId && draw.y < m.fromY - .03f && draw.y > m.toY + .03f &&
                        draw.x >= Math.Min(m.fromX, m.toX) - .02f && draw.x <= Math.Max(m.fromX, m.toX) + .02f))
                        WitnessSprite("fallingPumpkin", draw, draw.key == "pumpkin_1" ? "Pumpkin_Damaged" : "Pumpkin_Intact");
                }
                foreach (var draw in Draws().Where(d => d.bank == "body" && d.alpha > .08f)) {
                    if (draw.key == "turtle_retract" && retractingTurtles.Contains(draw.pieceId))
                        WitnessSprite("retractingTurtle", draw, "Turtle_Retracting");
                    if (draw.key == "turtle_shell" && rollingTurtles.Any(m => Between(draw, m, true)))
                        WitnessSprite("rollingTurtle", draw, "Turtle_Shell");
                    if (draw.key == "turtle_shell" && rollingTurtles.Any(m => m.fromY < level.rows - 1 && Between(draw, m, true)))
                        WitnessSprite("rollingTurtleBelowTop", draw, "Turtle_Shell");
                    if (draw.key == "turtle_1" && fallingTurtles.Any(m => Between(draw, m, false)))
                        WitnessSprite("fallingTurtle", draw, "Turtle_Idle");
                }
                if (Grass.VisibleCells < level.goals.Single(g => g.family == "violet").count &&
                    !report.renderWitnesses.Any(w => w.key == "grassRemovalMesh"))
                    report.renderWitnesses.Add(new RenderWitness { key = "grassRemovalMesh", texture = Grass.Mesh.name,
                        frame = Time.frameCount, turn = game.Model.Turn, x = Grass.VisibleCells });
                report.auditedFrames++;
            } catch (Exception e) { Fail(e.ToString()); }
        }

        static bool Between(DrawSprite draw, Motion motion, bool horizontal) {
            if (draw.pieceId != motion.id) return false;
            if (horizontal)
                return Mathf.Abs(draw.y - motion.fromY) < .02f && draw.x > Math.Min(motion.fromX, motion.toX) + .03f &&
                    draw.x < Math.Max(motion.fromX, motion.toX) - .03f;
            return draw.x >= Math.Min(motion.fromX, motion.toX) - .02f && draw.x <= Math.Max(motion.fromX, motion.toX) + .02f &&
                   draw.y < motion.fromY - .03f && draw.y > motion.toY + .03f;
        }

        void WitnessSprite(string key, DrawSprite draw, string textureName) {
            if (report.renderWitnesses.Any(w => w.key == key)) return;
            var renderer = FindRenderer(draw);
            if (!renderer || renderer.sprite.texture.name != textureName) return;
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
                report.pumpkins = b.Goals["pumpkin"];
                report.turtles = b.Goals["millcart"];
                report.violets = b.Goals["violet"];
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
                        ownerId = p?.ownerId ?? 0 };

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
            report.status = "FAIL_LEVEL64_ANDROID";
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
