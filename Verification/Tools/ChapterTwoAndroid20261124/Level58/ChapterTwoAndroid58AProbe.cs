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
    public sealed class ChapterTwoAndroid58AProbe : MonoBehaviour {
        public const string Revision = "level58-clover-v1";
        public const string Package = "com.hotr.chaptertwo20261123";
        const string ReportName = "Level58ADevice.json";
        const string CommandName = "Level58ACommand.json";

        public GameplayUIAssets uiAssets;
        public TextAsset checkedRoutes;

        [Serializable] sealed class Command { public string id, command; }
        [Serializable] sealed class ScreenCell {
            public int x, y, px, py, id, hp, color, ownerId;
            public string family;
            public bool covered;
        }
        [Serializable] sealed class AuthorMove {
            public string kind, before, after;
            public int fromX, fromY, toX, toY;
        }
        [Serializable] sealed class TurnAudit {
            public int turn, moves, eggs, violets, floor, coveredFloor, flowerHits, eggFalls, powerActivations, powerObstacleHits;
            public string fingerprint, checkpointSHA256;
        }
        [Serializable] sealed class RenderWitness {
            public string key, texture;
            public int id, frame, turn;
            public float x, y;
        }
        [Serializable] sealed class Result {
            public string revision = Revision, package, runId, definitionSHA256, routesSHA256;
            public string commandId = "", status = "INITIALIZING", error = "", modelStatus, fingerprint, checkpointSHA256;
            public string scope = "Live isolated Level 58 GameplayScreen, actual OS gestures and normal-speed playback.";
            public int level, seed, columns, rows, activeCells, width, height, turn, moves;
            public int eggs, violets, floor, coveredFloor, flowerBeds, gemCount, powerCount;
            public int checks, auditedFrames, errors, exceptions, assertions, acceptedActions, rejectedAnimations;
            public int flowerHits, clearedViolets, clearedEggs, newFloor, eggFalls, powerActivations, powerObstacleHits;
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
        readonly HashSet<int> pendingFlowerHits = new HashSet<int>();
        readonly Dictionary<int, List<Motion>> pendingEggFalls = new Dictionary<int, List<Motion>>();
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
            if (packet.runs.Length != seeds.Length || packet.runs.Any(r => r == null || r.level != 58))
                throw new InvalidOperationException("Expected only the current Level 58 routes.");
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
                "The isolated Level 58 assets and replay are required.");
            var definition = uiAssets.boards.levels[57];
            level = JsonUtility.FromJson<LevelData>(definition.text);
            routes = ValidatedRoutes(level, checkedRoutes);
            route = routes[0];
            Need(level.id == "C02_L058" && level.globalLevel == 58 && level.initialPowerUps.Length == 0,
                "Wrong original level definition.");
            report.definitionSHA256 = ProfileJson.Hash(definition.text);
            report.routesSHA256 = ProfileJson.Hash(checkedRoutes.text);

            var preview = Instantiate(uiAssets);
            preview.boards = Instantiate(uiAssets.boards);
            preview.boards.levels = uiAssets.boards.levels.Take(58).ToArray();
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            GameLocale.Select(0);
            game = new GameObject("Level 58 owner review").AddComponent<GameplayScreen>();
            game.enabled = false;
            game.uiAssets = preview;
            game.initialLevel = 58;
            game.initialSeed = (uint)route.seed;
            game.showLevelIntro = false;
            game.playbackSpeed = 1;
            game.HintsEnabled = true;
            game.ManualPlaytestProtected = true;
            game.ReviewInputBlocked = true;
            game.LevelLoaded += number => { if (number != 58) Fail("The review left Level 58."); };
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
                    case "status58": Publish(); break;
                    case "begin58": yield return Begin(); break;
                    case "retry58": yield return Retry(); break;
                    case "restart58":
                        report.replayMode = false;
                        route = routes[0];
                        Load((uint)route.seed);
                        yield return WaitReady();
                        CheckOpening((uint)route.seed);
                        yield return Manual("FinalManualOpeningUnity.png");
                        break;
                    default: throw new InvalidOperationException("Unsupported Level 58 command.");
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
            report.flowerHits = report.clearedViolets = report.clearedEggs = report.newFloor = report.eggFalls = 0;
            report.powerActivations = report.powerObstacleHits = 0;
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
                violets = game.Model.Goals["violet"], floor = game.Model.Goals["floor"],
                coveredFloor = game.Model.CoveredFloor.Count, flowerHits = report.flowerHits,
                eggFalls = report.eggFalls, powerActivations = report.powerActivations, powerObstacleHits = report.powerObstacleHits
            });
            if (report.acceptedActions < route.actions.Length) {
                Need(game.Model.Status == "Playing", "Replay ended before its final route action.");
                report.status = "WAITING_OS_GESTURE";
                game.ReviewInputBlocked = false;
            } else {
                Need(game.Model.Status == "Won" && game.Model.Goals.Values.All(n => n == 0),
                    "The actual route did not clear all goals.");
                Need(report.clearedViolets == Goal(level, "violet") && report.clearedEggs == Goal(level, "egg") &&
                     report.newFloor == Goal(level, "floor"), "The real route did not account for each goal reduction.");
                foreach (string key in new[] { "flowerToGrassMesh", "rainwaterRevealMesh", "eggCracked" })
                    Need(report.renderWitnesses.Any(w => w.key == key), "Missing live transition renderer: " + key);
                if (report.eggFalls > 0)
                    Need(report.renderWitnesses.Any(w => w.key == "fallingEgg"), "Missing moving egg renderer on a raw gravity leg.");

                report.replayPassed = true;
                report.status = "CLEARED_LEVEL58";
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
            report.status = "RETRY_LEVEL58_READY";
            game.ReviewInputBlocked = false;
            yield return Shot("RetryOpeningUnity.png");
            Publish();
        }

        void Load(uint seed) {
            Hud.Close(false);
            game.SetPause(false);
            game.DeferTerminalPresentation = report.replayMode;
            game.ReviewInputBlocked = true;
            pendingEggFalls.Clear();
            pendingFlowerHits.Clear();
            game.Load(57, seed, "level58_qa_retry");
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
            report.status = "MANUAL_LEVEL58_READY";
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
            Need(board.CoveredFloor.SetEquals(level.coveredFloorCells.Select(c => board.Key(c.x, c.y))),
                "The live opening covered the wrong starting Rainwater cells.");
            foreach (var piece in board.Pieces.Values.Where(p => p.family == "egg")) {
                string key = BoardPresentation.BodyKey(piece);
                var draws = Draws().Where(d => d.pieceId == piece.id && d.key == key && d.alpha > .1f).ToArray();
                Need(draws.Length == 1 && FindRenderer(draws[0]), "An opening egg is missing its current sprite.");
            }
        }

        // The HUD credits a collected goal at the end of its flight.
        bool GoalFlightsPending() => Field<BoardPresentation>(game, "presentation")
            .GoalFlightsPending(Field<float>(game, "clock"));

        void CheckSettled() {
            var board = game.Model;
            board.Validate();
            Need(board.Level.id == level.id && game.CurrentLevel == 58 && board.Active.Count == level.activeCells.Length &&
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
            int eggs = board.Pieces.Values.Count(p => p.family == "egg");
            int violets = board.Pieces.Values.Count(p => p.family == "violet");
            int flowers = board.Pieces.Values.Count(p => p.family == "violet" && p.hp > 1);
            Need(board.Goals["egg"] == eggs && board.Goals["violet"] == violets &&
                 board.Goals["floor"] + board.CoveredFloor.Count == board.Active.Count,
                 "The live obstacles and covered floor disagree with the model goals.");
            var grassMesh = Grass.Mesh;
            Need(Grass.VisibleCells == violets && Grass.FlowerCells447 == flowers && Grass.FlowerTexture447 &&
                 grassMesh.vertexCount == violets * 4 && grassMesh.GetIndexCount(0) == (violets - flowers) * 6 &&
                 grassMesh.GetIndexCount(1) == flowers * 6,
                 "The rendered grass and flower stages do not match the settled board.");
            Need(Field<HashSet<int>>(Floor, "covered").SetEquals(board.CoveredFloor) &&
                 Floor.ActiveCellCount == board.CoveredFloor.Count && Floor.Mesh.vertexCount == board.CoveredFloor.Count * 4 &&
                 Floor.Mesh.GetIndexCount(0) == board.CoveredFloor.Count * 6,
                 "The live Rainwater surface has the wrong covered cells.");
            foreach (string name in new[] { "Connected floor region", "Connected grass bed 413" }) {
                var node = Field<Transform>(game, "root").Find(name);
                var renderer = node ? node.GetComponent<MeshRenderer>() : null;
                Need(renderer && renderer.enabled && renderer.sharedMaterials.All(m => m && m.shader && m.shader.isSupported),
                     "A joined board renderer lacks its supported material: " + name);
            }

            var moves = Field<Text>(Hud, "moves");
            var families = Field<string[]>(Hud, "goalFamilies");
            var counters = Field<List<Text>>(Hud, "goalCounters");
            Need(moves && moves.text == board.Moves.ToString() &&
                 families.OrderBy(f => f).SequenceEqual(board.Goals.Keys.OrderBy(f => f)) &&
                 counters.Count == families.Length, "Live HUD and board totals disagree.");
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
                pendingEggFalls.Clear();
                pendingFlowerHits.Clear();
                foreach (var step in turn.steps) CheckRaw(step);
            } catch (Exception e) { Fail(e.ToString()); }
        }

        void CheckRaw(BoardStep step) {
            if (step.kind == "power") {
                report.powerActivations++;
                report.powerObstacleHits += step.damage.Count(d => d.family == "violet" || d.family == "egg");
            }
            foreach (var damage in step.damage.Where(d => d.family == "violet")) {
                Need(damage.beforeHP >= 1 && damage.beforeHP <= 2 && damage.afterHP == damage.beforeHP - 1,
                     "A flower/grass layer did not take exactly one eligible hit.");
                if (damage.beforeHP == 2) {
                    pendingFlowerHits.Add(damage.id);
                    report.flowerHits++;
                }
            }
            int violets = Goal(step.before, "violet") - Goal(step.after, "violet");
            int eggs = Goal(step.before, "egg") - Goal(step.after, "egg");
            int floor = Goal(step.before, "floor") - Goal(step.after, "floor");
            Need(violets == step.removed.Count(r => r.piece.family == "violet") &&
                 eggs == step.removed.Count(r => r.piece.family == "egg") && floor >= 0,
                 "A raw step did not conserve its removed targets and Rainwater goal.");
            var covered = new HashSet<int>(step.before.coveredFloorCells.Select(c => game.Model.Key(c.x, c.y)));
            foreach (var change in step.floorChanges)
                Need(game.Model.Inside(change.x, change.y) && covered.Add(game.Model.Key(change.x, change.y)),
                     "Rainwater changed a void cell or covered the same cell twice in a step.");
            if (step.floorChanges.Count > 0)
                Need(floor == step.floorChanges.Count &&
                     covered.SetEquals(step.after.coveredFloorCells.Select(c => game.Model.Key(c.x, c.y))),
                     "Raw Rainwater placements and goal credits differ.");
            report.clearedViolets += violets;
            report.clearedEggs += eggs;
            report.newFloor += floor;
            foreach (var motion in step.motion.Where(m => !m.spawned && m.toY < m.fromY)) {
                var prior = step.before.pieces.FirstOrDefault(p => p.id == motion.id && p.family == "egg");
                if (prior == null) continue;
                Need(step.after.pieces.Any(p => p.id == prior.id && p.family == "egg" && p.x == motion.toX && p.y == motion.toY),
                     "A falling egg lost its identity or destination.");
                if (!pendingEggFalls.TryGetValue(motion.id, out var legs)) {
                    legs = new List<Motion>();
                    pendingEggFalls.Add(motion.id, legs);
                }
                legs.Add(motion);
                report.eggFalls++;
            }
        }

        ConnectedGrassBed413 Grass => Field<ConnectedGrassBed413>(game, "grassBed");
        ConnectedFloorSurface407 Floor => Field<ConnectedFloorSurface407>(game, "connectedFloor");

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
                    string key = d.key;
                    if (key == "violet_1" && d.order == 10 && pendingFlowerHits.Contains(d.pieceId) &&
                        Grass.Mesh.GetIndexCount(0) > 0 &&
                        Field<HashSet<int>>(Grass, "cells").Contains(game.Model.Key(Mathf.RoundToInt(d.x), Mathf.RoundToInt(d.y))))
                        WitnessMesh("flowerToGrassMesh", Grass.Mesh, d.x, d.y, d.pieceId);
                    if (key == "egg_1" && pendingEggFalls.TryGetValue(d.pieceId, out var legs) &&
                        legs.Any(m => d.x >= Math.Min(m.fromX, m.toX) - .02f && d.x <= Math.Max(m.fromX, m.toX) + .02f &&
                                      d.y < m.fromY - .03f && d.y > m.toY + .03f))
                        key = "fallingEgg";
                    if (key != "eggCracked" && key != "fallingEgg") continue;
                    if (report.renderWitnesses.Any(w => w.key == key)) continue;
                    var renderer = FindRenderer(d);
                    if (renderer) report.renderWitnesses.Add(new RenderWitness {
                        key = key, texture = renderer.sprite.texture.name, id = d.pieceId,
                        frame = Time.frameCount, turn = game.Model.Turn, x = d.x, y = d.y
                    });
                }
                if (report.newFloor > 0 && Floor.RevealingCellCount > 0 && Floor.Mesh.GetIndexCount(0) > 0)
                    WitnessMesh("rainwaterRevealMesh", Floor.Mesh, Floor.RevealingCellCount, Floor.ActiveCellCount);
                report.auditedFrames++;
            } catch (Exception e) { Fail(e.ToString()); }
        }

        void WitnessMesh(string key, Mesh mesh, float x, float y, int actor = 0) {
            if (report.renderWitnesses.Any(w => w.key == key)) return;
            report.renderWitnesses.Add(new RenderWitness { key = key, texture = mesh.name,
                id = actor, frame = Time.frameCount, turn = game.Model.Turn, x = x, y = y });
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
                report.violets = b.Goals["violet"];
                report.floor = b.Goals["floor"];
                report.coveredFloor = b.CoveredFloor.Count;
                report.flowerBeds = Grass.FlowerCells447;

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
                        id = p?.id ?? 0, hp = p?.hp ?? 0, color = p?.color ?? -1, ownerId = p?.ownerId ?? 0, family = p?.family ?? "", covered = b.CoveredFloor.Contains(b.Key(cell.x, cell.y)) };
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
            report.status = "FAIL_LEVEL58_ANDROID";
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
