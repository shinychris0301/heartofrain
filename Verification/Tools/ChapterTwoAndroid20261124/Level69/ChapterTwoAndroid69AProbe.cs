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
    public sealed class ChapterTwoAndroid69AProbe : MonoBehaviour {
        public const string Revision = "level69-concealed-pumpkin-grass-mono-v1";
        public const string Package = "com.hotr.chaptertwo20261123";
        const string ReportName = "Level69ADevice.json";
        const string CommandName = "Level69ACommand.json";
        const string PumpkinPath = "HOTR_ChapterTwoObstacles/Pumpkin_Intact";

        public GameplayUIAssets uiAssets;
        public TextAsset checkedRoutes;

        [Serializable] sealed class Command { public string id, command; }
        [Serializable] sealed class ScreenCell {
            public int x, y, px, py, id, hp, color, ownerId, power;
            public string family;
        }
        [Serializable] sealed class AuthorMove {
            public string kind, before, after;
            public int fromX, fromY, toX, toY;
        }
        [Serializable] sealed class TurnAudit {
            public int turn, moves, pumpkins, grass;
            public string fingerprint, checkpointSHA256;
        }
        [Serializable] sealed class RenderWitness {
            public string key, texture, png;
            public int id, frame, turn;
            public float x, y;
        }
        [Serializable] sealed class Result {
            public string revision = Revision, package, runId, definitionSHA256, routesSHA256, scriptingBackend;
            public int pointerBits;
            public string pumpkinGoalTexture, grassGoalTexture, grassWorldTexture;
            public string commandId = "", status = "INITIALIZING", error = "", modelStatus, fingerprint, checkpointSHA256;
            public string scope = "Live isolated Level 69 GameplayScreen, actual OS gestures and normal-speed playback.";
            public int level, seed, columns, rows, activeCells, width, height, turn, moves;
            public int pumpkins, grass, visiblePumpkins, concealedPumpkins, gemCount, powerCount;
            public int checks, auditedFrames, errors, exceptions, assertions, acceptedActions, rejectedAnimations;
            public int revealedPumpkins, clearedPumpkins, pumpkinHits, pumpkinFalls, clearedGrass;
            public int pumpkinFallsAfterMatch, pumpkinFallsAfterPower;
            public bool manualFresh, replayMode, replayPassed, retryPassed;
            public float boardFirstCellX, boardFirstCellY, columnDX, columnDY, rowDX, rowDY;
            public int[] pumpkinHudBounds;
            public AuthorMove nextGesture;
            public ScreenCell[] cells;
            public List<TurnAudit> actionAudits = new List<TurnAudit>();
            public List<RenderWitness> renderWitnesses = new List<RenderWitness>();
        }

        static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly MethodInfo Position = typeof(GameplayScreen).GetMethod("Position", Private);
        readonly Result report = new Result();
        readonly HashSet<string> commandIds = new HashSet<string>();
        readonly Dictionary<int, Vector2Int> revealedThisTurn = new Dictionary<int, Vector2Int>();
        readonly HashSet<int> damagedThisTurn = new HashSet<int>();
        readonly List<(Motion motion, string source)> fallingPumpkins = new List<(Motion, string)>();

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
            if (packet.runs.Length != seeds.Length || packet.runs.Any(r => r == null || r.level != 69))
                throw new InvalidOperationException("Expected only the current Level 69 routes.");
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
                "The isolated Level 69 assets and replay are required.");
            Need(report.scriptingBackend == "Mono" && report.pointerBits == 32, "Expected the isolated 32-bit Mono QA runtime.");
            var definition = uiAssets.boards.levels[68];
            level = JsonUtility.FromJson<LevelData>(definition.text);
            routes = ValidatedRoutes(level, checkedRoutes);
            route = routes[0];
            Need(level.id == "C02_L069" && level.globalLevel == 69 && level.initialPowerUps.Length == 3,
                "Wrong original level definition.");
            report.definitionSHA256 = ProfileJson.Hash(definition.text);
            report.routesSHA256 = ProfileJson.Hash(checkedRoutes.text);
            Need(level.chapterTwoReferenceVersion == 1 && ConnectedGrassBed413.EnabledFor(level) &&
                 level.concealedPumpkinCells.Length == 52 &&
                 level.goals.Select(g => g.family).OrderBy(f => f).SequenceEqual(new[] { "pumpkin", "violet" }),
                 "The authored concealed Pumpkins and connected grass are required.");
            Need(SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3,
                 "The normal QA launcher must start on OpenGL ES 3.");

            var preview = Instantiate(uiAssets);
            preview.boards = Instantiate(uiAssets.boards);
            preview.boards.levels = uiAssets.boards.levels.Take(69).ToArray();
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            GameLocale.Select(0);
            game = new GameObject("Level 69 owner review").AddComponent<GameplayScreen>();
            game.enabled = false;
            game.uiAssets = preview;
            game.initialLevel = 69;
            game.initialSeed = (uint)route.seed;
            game.showLevelIntro = false;
            game.playbackSpeed = 1;
            game.HintsEnabled = true;
            game.ManualPlaytestProtected = true;
            game.ReviewInputBlocked = true;
            game.LevelLoaded += number => { if (number != 69) Fail("The review left Level 69."); };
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
                    case "status69": Publish(); break;
                    case "begin69": yield return Begin(); break;
                    case "retry69": yield return Retry(); break;
                    case "restart69":
                        report.replayMode = false;
                        route = routes[0];
                        Load((uint)route.seed);
                        yield return WaitReady();
                        CheckOpening((uint)route.seed);
                        yield return Manual("FinalManualOpeningUnity.png");
                        break;
                    default: throw new InvalidOperationException("Unsupported Level 69 command.");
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
            report.revealedPumpkins = report.clearedPumpkins = report.pumpkinHits = report.pumpkinFalls = report.clearedGrass = 0;
            report.pumpkinFallsAfterMatch = report.pumpkinFallsAfterPower = 0;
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
                grass = game.Model.Goals["violet"]
            });
            if (report.acceptedActions < route.actions.Length) {
                Need(game.Model.Status == "Playing", "Replay ended before its final route action.");
                report.status = "WAITING_OS_GESTURE";
                game.ReviewInputBlocked = false;
            } else {
                Need(game.Model.Status == "Won" && game.Model.Goals.Values.All(n => n == 0),
                    "The actual route did not clear all goals.");
                Need(report.revealedPumpkins == level.concealedPumpkinCells.Length &&
                     report.clearedPumpkins == level.goals.Single(g => g.family == "pumpkin").count &&
                     report.pumpkinHits == 2 * report.clearedPumpkins &&
                     report.clearedGrass == level.goals.Single(g => g.family == "violet").count,
                     "All hidden Pumpkin births, both hit layers and each grass removal must be accounted for.");
                foreach (string key in new[] { "revealedPumpkin", "damagedPumpkin", "grassRemoval" })
                    Need(report.renderWitnesses.Any(w => w.key == key), "Missing actual world-stage artwork: " + key);
                if (report.pumpkinFallsAfterMatch > 0)
                    Need(report.renderWitnesses.Any(w => w.key == "pumpkinFallAfterMatch"), "Missing a live Pumpkin fall after a match.");
                if (report.pumpkinFallsAfterPower > 0)
                    Need(report.renderWitnesses.Any(w => w.key == "pumpkinFallAfterPower"), "Missing a live Pumpkin fall after a power hit.");

                report.replayPassed = true;
                report.status = "CLEARED_LEVEL69";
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
            report.status = "RETRY_LEVEL69_READY";
            game.ReviewInputBlocked = false;
            yield return Shot("RetryOpeningUnity.png");
            Publish();
        }

        void Load(uint seed) {
            Hud.Close(false);
            game.SetPause(false);
            game.DeferTerminalPresentation = report.replayMode;
            game.ReviewInputBlocked = true;
            revealedThisTurn.Clear();
            damagedThisTurn.Clear();
            fallingPumpkins.Clear();
            game.Load(68, seed, "level69_qa_retry");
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
            report.status = "MANUAL_LEVEL69_READY";
            game.ReviewInputBlocked = false;
            yield return Shot(name);
            Publish();
        }

        static int Goal(BoardSnapshot snapshot, string family) => snapshot.goals.Single(g => g.family == family).count;

        public static bool IsConcealedReveal(LevelData definition, BoardStep step, Piece pumpkin) {
            if (pumpkin.hp != 2 || !definition.concealedPumpkinCells.Any(c => c.x == pumpkin.x && c.y == pumpkin.y))
                return false;
            var cover = step.removed.SingleOrDefault(r => r.piece.family == "violet" && r.piece.x == pumpkin.x && r.piece.y == pumpkin.y);
            var hit = cover == null ? null : step.damage.SingleOrDefault(d => d.id == cover.piece.id && d.afterHP == 0);
            return hit != null && !step.damage.Any(d => d.id == pumpkin.id && d.activation == hit.activation);
        }

        void CheckOpening(uint seed) {
            var board = game.Model;
            Need(board.Turn == 0 && board.Status == "Playing" && board.Moves == level.movesProposal &&
                 game.CurrentSeed == seed, "Wrong fresh opening or retry seed.");
            var expected = new BoardModel(level, seed);
            Need(CheckpointHash(board) == CheckpointHash(expected), "Fresh live opening does not match authored placements and RNG.");
            if (seed == route.seed)
                Need(Fingerprint(board) == route.actions[0].before, "Opening does not match the native replay.");
            CheckSettled();
            Need(!game.HasStartedWithPowers && !board.Pieces.Values.Any(p => p.family == "gem" || p.family == "pumpkin") &&
                 !Draws().Any(d => d.alpha > .08f && BodyKey(d).StartsWith("pumpkin_", StringComparison.Ordinal)),
                 "The fresh board must keep all Pumpkins concealed and use only its authored in-level powers.");
            foreach (var power in level.initialPowerUps) {
                var piece = board.At(power.x, power.y);
                Need(piece != null && piece.family == "power" && piece.power == power.kind &&
                     Draws().Any(d => d.pieceId == piece.id && d.alpha > .08f && FindRenderer(d)),
                     "An authored opening power is missing at its original cell.");
            }
        }

        static bool UsesArt(Sprite sprite, Sprite approved) => sprite && approved && sprite.texture == approved.texture && sprite.rect == approved.rect;

        // The HUD credits a collected goal at the end of its flight.
        bool GoalFlightsPending() => Field<BoardPresentation>(game, "presentation")
            .GoalFlightsPending(Field<float>(game, "clock"));

        void CheckSettled() {
            var board = game.Model;
            board.Validate();
            Need(board.Level.id == level.id && game.CurrentLevel == 69 && board.Active.Count == level.activeCells.Length &&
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
            var covers = board.Pieces.Values.Where(p => p.family == "violet").ToArray();
            int concealed = level.concealedPumpkinCells.Count(cell => board.At(cell.x, cell.y)?.family == "violet");
            Need(board.Goals["pumpkin"] == concealed + board.Pieces.Values.Count(p => p.family == "pumpkin") &&
                 board.Goals["violet"] == covers.Length, "The hidden and visible Pumpkins and grass must match their goals.");
            var grassNode = Field<Transform>(game, "root").Find("Connected grass bed 413");
            var grassRenderer = grassNode ? grassNode.GetComponent<MeshRenderer>() : null;
            Need(Grass != null && Grass.VisibleCells == covers.Length && Grass.Mesh.vertexCount == covers.Length * 4 &&
                 Grass.Mesh.GetIndexCount(0) == covers.Length * 6 && grassRenderer && grassRenderer.enabled &&
                 grassRenderer.sharedMaterial && grassRenderer.sharedMaterial.shader.isSupported &&
                 grassRenderer.sharedMaterial.mainTexture == Resources.Load<Texture2D>("HOTR_Grass413/Bed"),
                 "The actual connected grass mesh differs from the settled cover.");
            report.grassWorldTexture = grassRenderer.sharedMaterial.mainTexture.name;
            var vertices = Grass.Mesh.vertices;
            var rendered = new HashSet<int>();
            for (int i = 0; i < vertices.Length; i += 4) {
                var center = (vertices[i] + vertices[i + 2]) * .5f;
                int x = Mathf.RoundToInt(center.x + (level.columns - 1) * .5f);
                int y = Mathf.RoundToInt(center.y + (level.rows - 1) * .5f);
                Need(board.Inside(x, y) && rendered.Add(board.Key(x, y)), "Duplicate grass geometry or coverage outside the board.");
            }
            Need(rendered.SetEquals(covers.Select(p => board.Key(p.x, p.y))), "The grass renderer must cover the actual grass cells.");

            var moves = Field<Text>(Hud, "moves");
            var families = Field<string[]>(Hud, "goalFamilies");
            var counters = Field<List<Text>>(Hud, "goalCounters");
            Need(moves && moves.text == board.Moves.ToString() && families.OrderBy(f => f).SequenceEqual(board.Goals.Keys.OrderBy(f => f)) &&
                 counters.Count == families.Length, "Live HUD and board totals disagree.");
            var pumpkinIcon = CheckGoalArt("pumpkin", Resources.Load<Sprite>(PumpkinPath));
            report.pumpkinGoalTexture = pumpkinIcon.sprite.texture.name;
            var corners = new Vector3[4];
            pumpkinIcon.rectTransform.GetWorldCorners(corners);
            var lower = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            var upper = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            report.pumpkinHudBounds = new[] { Mathf.RoundToInt(lower.x), Screen.height - Mathf.RoundToInt(upper.y),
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
                revealedThisTurn.Clear();
                damagedThisTurn.Clear();
                fallingPumpkins.Clear();
                string source = "";
                foreach (var step in turn.steps) {
                    if (step.kind == "match" || step.kind == "power") source = step.kind;
                    CheckRaw(step, source);
                }
            } catch (Exception e) { Fail(e.ToString()); }
        }

        void CheckRaw(BoardStep step, string source) {
            int pumpkins = Goal(step.before, "pumpkin") - Goal(step.after, "pumpkin");
            int grass = Goal(step.before, "violet") - Goal(step.after, "violet");
            Need(pumpkins == step.removed.Count(r => r.piece.family == "pumpkin") &&
                 grass == step.removed.Count(r => r.piece.family == "violet"),
                 "Only actual Pumpkin and grass removals can credit their goals.");
            report.clearedPumpkins += pumpkins;
            report.clearedGrass += grass;
            foreach (var pumpkin in step.created.Where(p => p.family == "pumpkin")) {
                Need(IsConcealedReveal(level, step, pumpkin) && revealedThisTurn.TryAdd(pumpkin.id, new Vector2Int(pumpkin.x, pumpkin.y)),
                     "A covered Pumpkin must appear at its authored cell, intact after the hit on its cover.");
                report.revealedPumpkins++;
            }
            foreach (var hit in step.damage.Where(d => d.family == "pumpkin")) {
                Need((hit.beforeHP == 2 || hit.beforeHP == 1) && hit.afterHP == hit.beforeHP - 1,
                     "A Pumpkin can lose only one layer per hit.");
                if (hit.afterHP == 1) damagedThisTurn.Add(hit.id);
                report.pumpkinHits++;
            }
            foreach (var motion in step.motion.Where(m => !m.spawned && m.toY < m.fromY)) {
                if (!step.before.pieces.Any(p => p.id == motion.id && p.family == "pumpkin")) continue;
                Need(source == "match" || source == "power", "A Pumpkin fall must follow an actual match or power hit.");
                fallingPumpkins.Add((motion, source));
                report.pumpkinFalls++;
                if (source == "match") report.pumpkinFallsAfterMatch++;
                else report.pumpkinFallsAfterPower++;
            }
        }

        List<DrawSprite> Draws() => Field<List<DrawSprite>>(Field<BoardPresentation>(game, "presentation"), "drawBuffer");
        static string BodyKey(DrawSprite draw) => draw.bank == "obstacle" &&
            GameplayVisualR1.TryResolve(draw, out var replacement) ? replacement.bodyKey : draw.key;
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
                foreach (var draw in Draws().Where(d => d.alpha > .08f && !d.uiOverlay)) {
                    var key = BodyKey(draw);
                    if (key != "pumpkin_1" && key != "pumpkin_2") continue;
                    if (key == "pumpkin_2" && revealedThisTurn.TryGetValue(draw.pieceId, out var cell) &&
                        Math.Abs(draw.x - cell.x) < .25f && Math.Abs(draw.y - cell.y) < .25f &&
                        !Field<HashSet<int>>(Grass, "cells").Contains(game.Model.Key(cell.x, cell.y)))
                        WitnessSprite("revealedPumpkin", draw, "Pumpkin_Intact", $"PumpkinReveal_{report.seed}.png");
                    if (key == "pumpkin_1" && damagedThisTurn.Contains(draw.pieceId))
                        WitnessSprite("damagedPumpkin", draw, "Pumpkin_Damaged");
                    foreach (var fall in fallingPumpkins.Where(item => FallingBetween(draw, item.motion)))
                        WitnessSprite(fall.source == "match" ? "pumpkinFallAfterMatch" : "pumpkinFallAfterPower", draw,
                            key == "pumpkin_1" ? "Pumpkin_Damaged" : "Pumpkin_Intact");
                }
                if (Grass.VisibleCells < level.obstacles.Length &&
                    !report.renderWitnesses.Any(w => w.key == "grassRemoval"))
                    report.renderWitnesses.Add(new RenderWitness { key = "grassRemoval", texture = Grass.Mesh.name,
                        frame = Time.frameCount, turn = game.Model.Turn, x = Grass.VisibleCells });
                report.auditedFrames++;
            } catch (Exception e) { Fail(e.ToString()); }
        }

        static bool FallingBetween(DrawSprite draw, Motion motion) => draw.pieceId == motion.id &&
            draw.x >= Math.Min(motion.fromX, motion.toX) - .02f && draw.x <= Math.Max(motion.fromX, motion.toX) + .02f &&
            draw.y < motion.fromY - .03f && draw.y > motion.toY + .03f;

        void WitnessSprite(string key, DrawSprite draw, string textureName, string png = null) {
            if (report.renderWitnesses.Any(w => w.key == key)) return;
            var renderer = FindRenderer(draw);
            if (!renderer || textureName != null && renderer.sprite.texture.name != textureName) return;
            report.renderWitnesses.Add(new RenderWitness {
                key = key, texture = renderer.sprite.texture.name, png = png, id = draw.pieceId, frame = Time.frameCount,
                turn = game.Model.Turn, x = draw.x, y = draw.y
            });
            if (png != null) StartCoroutine(Shot(png));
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
                report.grass = b.Goals["violet"];
                report.visiblePumpkins = b.Pieces.Values.Count(p => p.family == "pumpkin");
                report.concealedPumpkins = level.concealedPumpkinCells.Count(cell => b.At(cell.x, cell.y)?.family == "violet");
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
                        ownerId = p?.ownerId ?? 0, power = p?.power ?? -1 };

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
            report.status = "FAIL_LEVEL69_ANDROID";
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
