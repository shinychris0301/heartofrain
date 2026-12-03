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
    public sealed class ChapterTwoAndroid61AProbe : MonoBehaviour {
        public const string Revision = "level61-pumpkin-restored-v2";
        public const string Package = "com.hotr.chaptertwo20261123";
        const string ReportName = "Level61BDevice.json";
        const string CommandName = "Level61BCommand.json";
        const string PumpkinIntactPath = "HOTR_ChapterTwoObstacles/Pumpkin_Intact";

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
            public int turn, moves, pumpkins;
            public string fingerprint, checkpointSHA256;
        }
        [Serializable] sealed class RenderWitness {
            public string key, texture;
            public int id, frame, turn;
            public float x, y;
        }
        [Serializable] sealed class Result {
            public string revision = Revision, package, runId, definitionSHA256, routesSHA256;
            public string pumpkinWorldTexture, pumpkinGoalTexture;
            public string commandId = "", status = "INITIALIZING", error = "", modelStatus, fingerprint, checkpointSHA256;
            public string scope = "Live isolated Level 61 GameplayScreen, actual OS gestures and normal-speed playback.";
            public int level, seed, columns, rows, activeCells, width, height, turn, moves;
            public int pumpkins, gemCount, powerCount;
            public int checks, auditedFrames, errors, exceptions, assertions, acceptedActions, rejectedAnimations;
            public int clearedPumpkins, damagedPumpkins, pumpkinFalls, powerPumpkinHits;
            public bool manualFresh, replayMode, replayPassed, retryPassed;
            public float boardFirstCellX, boardFirstCellY, columnDX, columnDY, rowDX, rowDY;
            public int pumpkinHudLeft, pumpkinHudTop, pumpkinHudRight, pumpkinHudBottom;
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
        string At(string name) => Path.Combine(Application.persistentDataPath, name);
        static string Fingerprint(BoardModel board) => CampaignReplayRules.Fingerprint(board);
        static string CheckpointHash(BoardModel board) => ProfileJson.Hash(JsonUtility.ToJson(board.Checkpoint()));

        public static CampaignReplay[] ValidatedRoutes(LevelData definition, TextAsset routes) {
            var packet = JsonUtility.FromJson<CampaignReplaySet>(routes.text);
            var seeds = new[] { definition.tileSeed }.Concat(definition.retryOpeningSeeds).ToArray();
            if (packet.runs.Length != seeds.Length || packet.runs.Any(r => r == null || r.level != 61))
                throw new InvalidOperationException("Expected only the current Level 61 routes.");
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
                "The isolated Level 61 assets and replay are required.");
            var definition = uiAssets.boards.levels[60];
            level = JsonUtility.FromJson<LevelData>(definition.text);
            routes = ValidatedRoutes(level, checkedRoutes);
            route = routes[0];
            Need(level.id == "C02_L061" && level.globalLevel == 61 && level.initialPowerUps.Length == 0,
                "Wrong original level definition.");
            report.definitionSHA256 = ProfileJson.Hash(definition.text);
            report.routesSHA256 = ProfileJson.Hash(checkedRoutes.text);
            Need(level.chapterTwoReferenceVersion == 1 && level.goals.Length == 1 && level.goals[0].family == "pumpkin",
                 "The Pumpkin mechanic and its goal are required.");

            var preview = Instantiate(uiAssets);
            preview.boards = Instantiate(uiAssets.boards);
            preview.boards.levels = uiAssets.boards.levels.Take(61).ToArray();
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            GameLocale.Select(0);
            game = new GameObject("Level 61 owner review").AddComponent<GameplayScreen>();
            game.enabled = false;
            game.uiAssets = preview;
            game.initialLevel = 61;
            game.initialSeed = (uint)route.seed;
            game.showLevelIntro = false;
            game.playbackSpeed = 1;
            game.HintsEnabled = true;
            game.ManualPlaytestProtected = true;
            game.ReviewInputBlocked = true;
            game.LevelLoaded += number => { if (number != 61) Fail("The review left Level 61."); };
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
                    case "status61": Publish(); break;
                    case "begin61": yield return Begin(); break;
                    case "retry61": yield return Retry(); break;
                    case "restart61":
                        report.replayMode = false;
                        route = routes[0];
                        Load((uint)route.seed);
                        yield return WaitReady();
                        CheckOpening((uint)route.seed);
                        yield return Manual("FinalManualOpeningUnity.png");
                        break;
                    default: throw new InvalidOperationException("Unsupported Level 61 command.");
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
                checkpointSHA256 = CheckpointHash(game.Model), pumpkins = game.Model.Goals["pumpkin"]
            });
            if (report.acceptedActions < route.actions.Length) {
                Need(game.Model.Status == "Playing", "Replay ended before its final route action.");
                report.status = "WAITING_OS_GESTURE";
                game.ReviewInputBlocked = false;
            } else {
                Need(game.Model.Status == "Won" && game.Model.Goals.Values.All(n => n == 0),
                    "The actual route did not clear all goals.");
                Need(report.clearedPumpkins == level.goals[0].count, "Each removed Pumpkin must contribute one goal credit.");
                Need(report.damagedPumpkins > 0 && report.renderWitnesses.Any(w => w.key == "damagedPumpkin"),
                     "A first Pumpkin hit needs a visible damaged stage.");
                if (report.pumpkinFalls > 0)
                    Need(report.renderWitnesses.Any(w => w.key == "fallingPumpkin"), "A Pumpkin fall needs a visible moving body.");

                report.replayPassed = true;
                report.status = "CLEARED_LEVEL61";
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
            report.status = "RETRY_LEVEL61_READY";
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
            damagedThisTurn.Clear();
            game.Load(60, seed, "level61_qa_retry");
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
            report.status = "MANUAL_LEVEL61_READY";
            game.ReviewInputBlocked = false;
            yield return Shot(name);
            Publish();
        }

        static int Pumpkins(BoardSnapshot snapshot) => snapshot.goals.Single(g => g.family == "pumpkin").count;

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
        }

        static bool UsesArt(Sprite sprite, Sprite approved) => sprite && approved && sprite.texture == approved.texture && sprite.rect == approved.rect;

        // The HUD credits a collected goal at the end of its flight.
        bool GoalFlightsPending() => Field<BoardPresentation>(game, "presentation")
            .GoalFlightsPending(Field<float>(game, "clock"));

        void CheckSettled() {
            var board = game.Model;
            board.Validate();
            Need(board.Level.id == level.id && game.CurrentLevel == 61 && board.Active.Count == level.activeCells.Length &&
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
            var moves = Field<Text>(Hud, "moves");
            var families = Field<string[]>(Hud, "goalFamilies");
            var counters = Field<List<Text>>(Hud, "goalCounters");
            Need(moves && moves.text == board.Moves.ToString() && families.Length == 1 && families[0] == "pumpkin" &&
                 counters.Count == 1, "Live HUD and board totals disagree.");
            var expectedArt = Resources.Load<Sprite>(PumpkinIntactPath);
            var icon = counters[0].transform.parent.GetComponentsInChildren<Image>(false)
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
            int count = board.Goals["pumpkin"];
            Need(counters[0].text == (count == 0 ? "\u2713" : count.ToString()), "The Pumpkin HUD target differs after goal flights.");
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
                damagedThisTurn.Clear();
                foreach (var step in turn.steps) CheckRaw(step);
            } catch (Exception e) { Fail(e.ToString()); }
        }

        void CheckRaw(BoardStep step) {
            int cleared = Pumpkins(step.before) - Pumpkins(step.after);
            Need(cleared == step.removed.Count(r => r.piece.family == "pumpkin"),
                 "A Pumpkin removal did not produce exactly one goal credit.");
            report.clearedPumpkins += cleared;
            foreach (var hit in step.damage.Where(damage => damage.family == "pumpkin")) {
                Need((hit.beforeHP == 2 || hit.beforeHP == 1) && hit.afterHP == hit.beforeHP - 1,
                    "A Pumpkin hit must remove only one layer.");
                if (hit.afterHP == 1) {
                    damagedThisTurn.Add(hit.id);
                    report.damagedPumpkins++;
                }
                if (step.kind == "power") report.powerPumpkinHits++;
            }
            foreach (var motion in step.motion.Where(m => !m.spawned && m.toY < m.fromY)) {
                if (!step.before.pieces.Any(p => p.id == motion.id && p.family == "pumpkin")) continue;
                fallingPumpkins.Add(motion);
                report.pumpkinFalls++;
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
                report.auditedFrames++;
            } catch (Exception e) { Fail(e.ToString()); }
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
            report.status = "FAIL_LEVEL61_ANDROID";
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
