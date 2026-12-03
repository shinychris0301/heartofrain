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

namespace HeartOfTheRain.Verification {
    public sealed class ChapterTwoAndroid70GProbe : MonoBehaviour {
        public const string Revision = "level70-camera-binding-mono-v7";
        public const string Package = "com.hotr.chaptertwo20261123";
        const string ReportName = "Level70GDevice.json";
        const string CommandName = "Level70GCommand.json";
        const string CameraPath = "HOTR_ChapterTwoObstacles/Camera";
        const string CratePath = "HOTR_Obstacles325/Crate_HP3";
        const string CameraBinding = "cameraBinding";
        const string TargetMarker = "cameraBindingTarget";
        const string BoundMarker = "cameraBindingLatch";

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
            public int turn, moves, crates, cameras, soil;
            public string fingerprint, checkpointSHA256;
        }
        [Serializable] sealed class RenderWitness {
            public string key, texture, png, hudText, hudTexture, effectKey;
            public int id, frame, turn;
            public float x, y, age, contact, arrival, opacity, width, height;
        }
        [Serializable] sealed class Result {
            public string revision = Revision, package, runId, definitionSHA256, routesSHA256, scriptingBackend;
            public int pointerBits;
            public string crateWorldTexture, cameraWorldTexture, crateGoalTexture, cameraGoalTexture, soilGoalTexture;
            public string commandId = "", status = "INITIALIZING", error = "", modelStatus, fingerprint, checkpointSHA256;
            public string scope = "Live isolated Level 70 GameplayScreen, actual OS gestures and normal-speed playback.";
            public int level, seed, columns, rows, activeCells, width, height, turn, moves;
            public int crates, cameras, soil, gemCount, powerCount;
            public int checks, auditedFrames, errors, exceptions, assertions, acceptedActions, rejectedAnimations;
            public int clearedCrates, crateHits, cameraHits, clearedCameras, cameraFlights, clearedSoil;
            public int adjacentCameraMatches, cameraSoilClears;
            public int cameraPhaseSamples, cameraRepeatSamples, cameraBeforeArrivalSamples, cameraAfterArrivalSamples;
            public int cameraWarnings, cameraBindings, adjacentReleases, powerReleases, retirementReleases, bindingFrameSamples;
            public int cameraConsumedWarningSamples;
            public bool manualFresh, replayMode, replayPassed, retryPassed;
            public float boardFirstCellX, boardFirstCellY, columnDX, columnDY, rowDX, rowDY;
            public int[] cameraHudBounds;
            public Cell[] clearSoilCells;
            public AuthorMove nextGesture;
            public ScreenCell[] cells;
            public List<TurnAudit> actionAudits = new List<TurnAudit>();
            public List<RenderWitness> renderWitnesses = new List<RenderWitness>();
        }

        static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly MethodInfo Position = typeof(GameplayScreen).GetMethod("Position", Private);
        readonly Result report = new Result();
        readonly HashSet<string> commandIds = new HashSet<string>();
        readonly HashSet<int> damagedCrates = new HashSet<int>();

        LevelData level;
        GameplayScreen game;
        CampaignReplay[] routes;
        CampaignReplay route;
        uint retrySeed;
        bool ready, actionPending;

        static T Field<T>(object instance, string name) =>
            (T)instance.GetType().GetField(name, Private).GetValue(instance);
        GameplayHUD Hud => game.GetComponent<GameplayHUD>();
        ConnectedSoil443 Soil => Field<ConnectedSoil443>(game, "soil443");
        string At(string name) => Path.Combine(Application.persistentDataPath, name);
        static string Fingerprint(BoardModel board) => CampaignReplayRules.Fingerprint(board);
        static string CheckpointHash(BoardModel board) => ProfileJson.Hash(JsonUtility.ToJson(board.Checkpoint()));

        public static CampaignReplay[] ValidatedRoutes(LevelData definition, TextAsset routes) {
            var packet = JsonUtility.FromJson<CampaignReplaySet>(routes.text);
            var seeds = new[] { definition.tileSeed }.Concat(definition.retryOpeningSeeds).ToArray();
            if (packet.runs.Length != seeds.Length || packet.runs.Any(r => r == null || r.level != 70))
                throw new InvalidOperationException("Expected only the current Level 70 routes.");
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
                "The isolated Level 70 assets and replay are required.");
            Need(report.scriptingBackend == "Mono" && report.pointerBits == 32, "Expected the isolated 32-bit Mono QA runtime.");
            var definition = uiAssets.boards.levels[69];
            level = JsonUtility.FromJson<LevelData>(definition.text);
            routes = ValidatedRoutes(level, checkedRoutes);
            route = routes[0];
            Need(level.id == "C02_L070" && level.globalLevel == 70 && level.initialPowerUps.Length == 0,
                "Wrong original level definition.");
            report.definitionSHA256 = ProfileJson.Hash(definition.text);
            report.routesSHA256 = ProfileJson.Hash(checkedRoutes.text);
            Need(level.chapterTwoReferenceVersion == 1 && level.cameraBindingVersion == 1 &&
                 level.anchoredCrates && ConnectedSoil443.EnabledFor(level) &&
                 level.goals.Select(g => g.family).OrderBy(f => f).SequenceEqual(new[] { "camera", "crate", "floor" }),
                 "The authored reinforced crates, Camera and connected Soil are required.");
            Need(SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3,
                 "The normal QA launcher must start on OpenGL ES 3.");

            var preview = Instantiate(uiAssets);
            preview.boards = Instantiate(uiAssets.boards);
            preview.boards.levels = uiAssets.boards.levels.Take(70).ToArray();
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            GameLocale.Select(0);
            game = new GameObject("Level 70 owner review").AddComponent<GameplayScreen>();
            game.enabled = false;
            game.uiAssets = preview;
            game.initialLevel = 70;
            game.initialSeed = (uint)route.seed;
            game.showLevelIntro = false;
            game.playbackSpeed = 1;
            game.HintsEnabled = true;
            game.ManualPlaytestProtected = true;
            game.ReviewInputBlocked = true;
            game.LevelLoaded += number => { if (number != 70) Fail("The review left Level 70."); };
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
                    case "status70": Publish(); break;
                    case "begin70": yield return Begin(); break;
                    case "retry70": yield return Retry(); break;
                    case "restart70":
                        report.replayMode = false;
                        route = routes[0];
                        Load((uint)route.seed);
                        yield return WaitReady();
                        CheckOpening((uint)route.seed);
                        yield return Manual("FinalManualOpeningUnity.png");
                        break;
                    default: throw new InvalidOperationException("Unsupported Level 70 command.");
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
            report.clearedCrates = report.crateHits = report.cameraHits = report.clearedCameras = report.cameraFlights = report.clearedSoil = 0;
            report.adjacentCameraMatches = report.cameraSoilClears = 0;
            report.cameraPhaseSamples = report.cameraRepeatSamples = report.cameraBeforeArrivalSamples = report.cameraAfterArrivalSamples = 0;
            report.cameraWarnings = report.cameraBindings = report.adjacentReleases = report.powerReleases =
                report.retirementReleases = report.bindingFrameSamples = 0;
            report.cameraConsumedWarningSamples = 0;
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
                checkpointSHA256 = CheckpointHash(game.Model), crates = game.Model.Goals["crate"],
                cameras = game.Model.Goals["camera"], soil = game.Model.Goals["floor"]
            });
            if (report.acceptedActions < route.actions.Length) {
                Need(game.Model.Status == "Playing", "Replay ended before its final route action.");
                report.status = "WAITING_OS_GESTURE";
                game.ReviewInputBlocked = false;
            } else {
                Need(game.Model.Status == "Won" && game.Model.Goals.Values.All(n => n == 0),
                    "The actual route did not clear all goals.");
                Need(report.clearedCrates == level.goals.Single(g => g.family == "crate").count &&
                     report.crateHits == level.obstacles.Where(o => o.family == "crate").Sum(o => o.hp) &&
                     report.cameraHits == level.obstacles.Single(o => o.family == "camera").hp &&
                     report.clearedCameras == 1 && report.cameraFlights == 1 &&
                     report.clearedSoil == level.goals.Single(g => g.family == "floor").count,
                     "All three crate layers, four Camera hits, one flight and each Soil clearance are required.");
                foreach (string key in new[] { "damagedCrate", "soilRemoval", "cameraHP3", "cameraHP2", "cameraHP1" })
                    Need(report.renderWitnesses.Any(w => w.key == key), "Missing actual world-stage artwork: " + key);
                Need(report.cameraPhaseSamples > 0 && report.cameraBeforeArrivalSamples > 0 && report.cameraAfterArrivalSamples > 0,
                     "Each run needs rendered Camera durability and dated goal-arrival observations.");

                report.replayPassed = true;
                report.status = "CLEARED_LEVEL70";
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
            report.status = "RETRY_LEVEL70_READY";
            game.ReviewInputBlocked = false;
            yield return Shot("RetryOpeningUnity.png");
            Publish();
        }

        void Load(uint seed) {
            Hud.Close(false);
            game.SetPause(false);
            game.DeferTerminalPresentation = report.replayMode;
            game.ReviewInputBlocked = true;
            damagedCrates.Clear();
            game.Load(69, seed, "level70_qa_retry");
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
            report.status = "MANUAL_LEVEL70_READY";
            game.ReviewInputBlocked = false;
            yield return Shot(name);
            Publish();
        }

        static int Goal(BoardSnapshot snapshot, string family) => snapshot.goals.Single(g => g.family == family).count;

        public static bool IsCameraPowerHit(BoardStep step, Damage hit) {
            return step.kind == "power" && !string.IsNullOrEmpty(hit.activation) && hit.beforeHP >= 1 && hit.beforeHP <= 4 &&
                   hit.afterHP == hit.beforeHP - 1 &&
                   step.before.pieces.Any(p => p.id == hit.id && p.IsAnchor && p.family == "camera" && p.x == hit.x && p.y == hit.y) &&
                   step.damage.Count(d => d.id == hit.id && d.activation == hit.activation) == 1;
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
            Need(!game.HasStartedWithPowers && !board.Pieces.Values.Any(p => p.family == "power"),
                 "The review must start without authoring or granting a power item.");
            var crateTexture = Resources.Load<Texture2D>(CratePath);
            foreach (var piece in board.Pieces.Values.Where(p => p.family == "crate")) {
                var draw = Draws().SingleOrDefault(d => BodyKey(d) == "crate_3" && d.pieceId == piece.id && d.alpha > .1f);
                var renderer = draw == null ? null : FindRenderer(draw);
                Need(renderer && renderer.sprite.texture == crateTexture, "An authored crate is missing its intact artwork.");
                report.crateWorldTexture = renderer.sprite.texture.name;
            }
            report.cameraWorldTexture = CameraRenderer(board.Pieces.Values.Single(p => p.family == "camera" && p.IsAnchor), 4).sprite.texture.name;
        }

        static bool UsesArt(Sprite sprite, Sprite approved) => sprite && approved && sprite.texture == approved.texture && sprite.rect == approved.rect;

        // The HUD credits a collected goal at the end of its flight.
        bool GoalFlightsPending() => Field<BoardPresentation>(game, "presentation")
            .GoalFlightsPending(Field<float>(game, "clock"));

        void CheckSettled() {
            var board = game.Model;
            board.Validate();
            Need(board.Level.id == level.id && game.CurrentLevel == 70 && board.Active.Count == level.activeCells.Length &&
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
            CheckSettledCameraMarkers();
            var cameras = board.Pieces.Values.Where(p => p.family == "camera").ToArray();
            Need(board.Goals["camera"] == cameras.Count(p => p.IsAnchor) && cameras.Length == 4 * board.Goals["camera"] &&
                 board.Goals["crate"] == board.Pieces.Values.Count(p => p.family == "crate"),
                 "The Camera footprint, reinforced crates and settled goal counts must agree.");
            var camera = cameras.SingleOrDefault(p => p.IsAnchor);
            if (camera != null) {
                Need(cameras.All(p => p.hp == camera.hp && p.ownerId == camera.id &&
                     p.x >= camera.x && p.x <= camera.x + 1 && p.y >= camera.y && p.y <= camera.y + 1),
                     "The surviving Camera must keep its original two-by-two footprint and one durability.");
                CameraRenderer(camera, camera.hp);
            } else {
                Need(!Draws().Any(d => d.order == 10 && !d.uiOverlay && d.alpha > .1f && BodyKey(d).StartsWith("camera_", StringComparison.Ordinal)),
                    "A retired Camera body remains in the live board.");
            }
            var soilNode = Field<Transform>(game, "root").Find("Connected soil region");
            var soilRenderer = soilNode ? soilNode.GetComponent<MeshRenderer>() : null;
            Need(board.Goals["floor"] == board.Active.Count - board.CoveredFloor.Count &&
                 Soil != null && Soil.ActiveCellCount == board.Goals["floor"] && Soil.Mesh.vertexCount == Soil.ActiveCellCount * 4 &&
                 soilRenderer && soilRenderer.enabled && soilRenderer.sharedMaterial && soilRenderer.sharedMaterial.shader.isSupported,
                 "The actual connected Soil mesh differs from the settled cover.");
            var vertices = Soil.Mesh.vertices;
            var rendered = new HashSet<int>();
            for (int i = 0; i < vertices.Length; i += 4) {
                var center = (vertices[i] + vertices[i + 2]) * .5f;
                int x = Mathf.RoundToInt(center.x + (level.columns - 1) * .5f);
                int y = Mathf.RoundToInt(center.y + (level.rows - 1) * .5f);
                Need(board.Inside(x, y) && rendered.Add(board.Key(x, y)), "Duplicate Soil geometry or coverage outside the board.");
            }
            Need(rendered.SetEquals(board.Active.Except(board.CoveredFloor)), "The Soil renderer must cover the actual bare cells.");

            var moves = Field<Text>(Hud, "moves");
            var families = Field<string[]>(Hud, "goalFamilies");
            var counters = Field<List<Text>>(Hud, "goalCounters");
            Need(moves && moves.text == board.Moves.ToString() && families.OrderBy(f => f).SequenceEqual(board.Goals.Keys.OrderBy(f => f)) &&
                 counters.Count == families.Length, "Live HUD and board totals disagree.");
            var cameraIcon = CheckGoalArt("camera", Resources.Load<Sprite>(CameraPath));
            report.cameraGoalTexture = cameraIcon.sprite.texture.name;
            var corners = new Vector3[4];
            cameraIcon.rectTransform.GetWorldCorners(corners);
            var lower = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            var upper = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            report.cameraHudBounds = new[] { Mathf.RoundToInt(lower.x), Screen.height - Mathf.RoundToInt(upper.y),
                Mathf.RoundToInt(upper.x), Screen.height - Mathf.RoundToInt(lower.y) };
            report.crateGoalTexture = CheckGoalArt("crate", uiAssets.Get("crate_1")).sprite.texture.name;
            report.soilGoalTexture = CheckGoalArt("floor", Hud.CoveredFloorGoalIcon).sprite.texture.name;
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
                damagedCrates.Clear();
                foreach (var step in turn.steps) CheckRaw(step);
            } catch (Exception e) { Fail(e.ToString()); }
        }

        void CheckRaw(BoardStep step) {
            int crates = Goal(step.before, "crate") - Goal(step.after, "crate");
            int cameras = Goal(step.before, "camera") - Goal(step.after, "camera");
            int soil = Goal(step.before, "floor") - Goal(step.after, "floor");
            int flights = step.collections.Where(c => c.family == "camera").Sum(c => c.amount);
            Need(crates == step.removed.Count(r => r.piece.family == "crate") && soil == step.floorChanges.Count &&
                 cameras == step.removed.Count(r => r.piece.family == "camera" && r.piece.IsAnchor) && cameras == flights,
                 "All crate, Camera and Soil credits must come from their exact removal events and one Camera flight.");
            report.clearedCrates += crates;
            report.clearedCameras += cameras;
            report.cameraFlights += flights;
            report.clearedSoil += soil;
            Need(!step.motion.Any(m => step.before.pieces.Any(p => p.id == m.id && (p.family == "crate" || p.family == "camera"))),
                 "The mounted Camera and anchored crates must keep their positions until removed.");
            foreach (var hit in step.damage.Where(d => d.family == "crate")) {
                Need(hit.beforeHP >= 1 && hit.beforeHP <= 3 && hit.afterHP == hit.beforeHP - 1,
                     "A crate hit must drop exactly one layer.");
                if (hit.afterHP > 0) damagedCrates.Add(hit.id);
                report.crateHits++;
            }
            foreach (var hit in step.damage.Where(d => d.family == "camera")) {
                Need(IsCameraPowerHit(step, hit) && hit.beforeHP == 4 - report.cameraHits,
                     "The Camera can lose exactly one layer from each separate direct power contact.");
                report.cameraHits++;
            }
            var original = level.obstacles.Single(o => o.family == "camera");
            var priorCamera = step.before.pieces.SingleOrDefault(p => p.family == "camera" && p.IsAnchor);
            var nextCamera = step.after.pieces.SingleOrDefault(p => p.family == "camera" && p.IsAnchor);
            CheckCameraBindingRaw(step, priorCamera);
            bool InFootprint(Cell cell) => cell.x >= original.x && cell.x <= original.x + 1 &&
                                           cell.y >= original.y && cell.y <= original.y + 1;
            if (priorCamera != null && step.kind == "match" && step.removed.Any(item => item.cause == "match" &&
                step.before.pieces.Any(p => p.family == "camera" && Math.Abs(item.piece.x - p.x) + Math.Abs(item.piece.y - p.y) == 1))) {
                Need(nextCamera != null && nextCamera.hp == priorCamera.hp, "An adjacent ordinary match damaged the power-only Camera.");
                report.adjacentCameraMatches++;
            }
            foreach (var cell in step.floorChanges.Where(InFootprint)) {
                Need(nextCamera == null && step.removed.Where(r => r.piece.family == "camera").All(r => cell.time + .0002f >= r.time),
                     "The Camera's Soil cannot clear before the final power hit removes it.");
                report.cameraSoilClears++;
            }
        }

        static int BindingState(Piece piece) => piece.CameraBound ? 1 : piece.CameraTargeted ? 2 : 0;

        void CheckCameraBindingRaw(BoardStep step, Piece camera) {
            var changes = step.damage.Where(d => d.family == CameraBinding).ToArray();
            if (changes.Length == 0) return;
            Need(camera != null && changes.Select(d => d.id).Distinct().Count() == changes.Length,
                "Each Camera transition needs one actor and one owning Camera.");
            var retirement = step.damage.SingleOrDefault(d => d.family == "camera" && d.afterHP == 0);
            foreach (var change in changes) {
                var before = step.before.pieces.Single(p => p.id == change.id && p.family == "power");
                var after = step.after.pieces.Single(p => p.id == change.id && p.family == "power");
                int from = BindingState(before), to = BindingState(after);
                Need(change.beforeCoverHP == from && change.afterCoverHP == to &&
                     change.beforeHP == change.afterHP && before.power == after.power &&
                     (before.x, before.y) == (after.x, after.y) && (before.x, before.y) == (change.x, change.y) &&
                     (from == 0 || before.CameraBindingOwnerId == camera.id) &&
                     (to == 0 || after.CameraBindingOwnerId == camera.id),
                     "Camera binding must preserve the exact underlying power-up.");
                if (step.kind == CameraBinding) {
                    Need((from == 0 && to == 2 && Math.Abs(change.time - .34f) < .001f) ||
                         (from == 2 && to == 1 && Math.Abs(change.time - .12f) < .001f),
                         "A Camera marker may bind only after its earlier warning.");
                    if (to == 2) report.cameraWarnings++;
                    else report.cameraBindings++;
                } else {
                    bool ownerContact = retirement != null && retirement.activation == change.activation &&
                        Math.Abs(retirement.time - change.time) < .001f;
                    Need(to == 0 && (ownerContact || (from == 1 && (step.kind == "match" || step.kind == "power"))),
                        "Only an adjacent match, a power strike or Camera retirement can release a marker.");
                    if (ownerContact) report.retirementReleases++;
                    else if (step.kind == "match") report.adjacentReleases++;
                    else report.powerReleases++;
                }
            }
        }

        static bool IsCameraMarker(DrawSprite draw) => draw.key == TargetMarker || draw.key == BoundMarker;
        static string MarkerKey(int binding) => binding == 1 ? BoundMarker : TargetMarker;
        static string MarkerTexture(int binding) => binding == 1 ? "Forged Camera restraints" : "Camera target corners";

        SpriteRenderer CheckMarker(DrawSprite draw, int binding, bool settled = false) {
            var renderer = draw == null ? null : FindRenderer(draw);
            Need(renderer && draw.key == MarkerKey(binding) && draw.masked &&
                 renderer.sprite.texture.name == MarkerTexture(binding),
                 "The live Camera marker does not match the current target or cage.");
            var size = VisibleSize(renderer);
            float lower = settled ? .68f : .20f;
            float upper = settled ? 1.35f : 1.75f;
            Need(size.x >= lower && size.y >= lower && size.x <= upper && size.y <= upper,
                 "The live Camera marker bounds do not fit its power-up cell.");
            return renderer;
        }

        void CheckSettledCameraMarkers() {
            var marked = game.Model.Pieces.Values.Where(p => p.CameraBindingOwnerId != 0).ToArray();
            var markers = Draws().Where(d => IsCameraMarker(d) && d.alpha > .1f).ToArray();
            Need(markers.Length == marked.Length && marked.Count(p => p.CameraTargeted) <= 1,
                "Settled Camera marks differ from the power-up states.");
            foreach (var power in marked) {
                var draw = markers.SingleOrDefault(d => d.pieceId == power.id &&
                    Math.Abs(d.x - power.x) < .02f && Math.Abs(d.y - power.y) < .02f);
                int binding = BindingState(power);
                CheckMarker(draw, binding, settled: true);
                if (report.replayMode) {
                    string key = binding == 1 ? "cameraBoundMarker" : "cameraTargetMarker";
                    WitnessSprite(key, draw, MarkerTexture(binding), $"{key}_{game.CurrentSeed}.png");
                }
            }
        }

        void ObserveBindingPhase() {
            var phase = Field<BoardStep>(game, "current");
            if (phase == null) return;
            float age = game.VerificationPlaybackAge;
            foreach (var change in phase.damage.Where(d => d.family == CameraBinding &&
                         Math.Abs(d.time - age) > .01f)) {
                ObserveBindingEffects(phase, change, age);
                int state = age < change.time ? change.beforeCoverHP : change.afterCoverHP;
                var draw = Draws().SingleOrDefault(d => d.pieceId == change.id && IsCameraMarker(d) && d.alpha > .1f);
                var removal = phase.removed.FirstOrDefault(r => r.piece.id == change.id && r.time <= age);
                if (removal != null && !Draws().Any(body => body.pieceId == change.id && body.bank == "originalPower" &&
                    (body.order == 9 || body.order == 10) && body.alpha > .1f)) {
                    Need(draw == null, "The Camera marker remained after its power-up disappeared.");
                    if (state != 0) {
                        report.cameraConsumedWarningSamples++;
                        string key = "cameraConsumedWarning";
                        if (!report.renderWitnesses.Any(w => w.key == key)) {
                            string png = $"{key}_{report.seed}.png";
                            report.renderWitnesses.Add(new RenderWitness { key = key, png = png, id = change.id,
                                frame = Time.frameCount, turn = game.Model.Turn, x = change.x, y = change.y,
                                age = age, contact = removal.time, arrival = change.time });
                            StartCoroutine(Shot(png));
                        }
                    }
                    report.bindingFrameSamples++;
                    continue;
                }
                if (state == 0) Need(draw == null, "The Camera marker remained outside its timed window.");
                else CheckMarker(draw, state);
                report.bindingFrameSamples++;
            }
        }

        DrawSprite EffectDraw(string key, int order, int id, float since) => Draws().FirstOrDefault(d =>
            d.key == key && d.order == order && d.pieceId == id && d.alpha >= .16f &&
            Math.Abs(d.age - since) < .006f);

        DrawSprite BindingFittings(int id, float since) {
            var fittings = Draws().Where(d => d.key == "cameraBindingFitting" && d.order == 26 &&
                d.pieceId == id && d.alpha >= .16f && Math.Abs(d.age - since) < .006f).ToArray();
            if (fittings.Length != 0)
                Need(fittings.Length == 4 && fittings.All(d => FindRenderer(d)),
                    "Camera binding must animate all four visible fittings.");
            return fittings.FirstOrDefault();
        }

        void ObserveBindingEffects(BoardStep phase, Damage change, float age) {
            float since = age - change.time;
            if (change.afterCoverHP == 2) {
                if (since >= -.32f && since < 0) {
                    var owner = phase.before.pieces.SingleOrDefault(p => p.family == "camera" && p.IsAnchor);
                    if (owner != null) {
                        var charge = EffectDraw("cameraBindingHalo", 27, owner.id, since);
                        if (charge != null)
                            Need(Math.Abs(charge.x - owner.x - .5f) < .02f && Math.Abs(charge.y - owner.y - .5f) < .02f,
                                "Camera precharge must sit on the actual lens.");
                        WitnessCameraEffect("cameraAimCharge", charge, age, change.time);
                    }
                    if (since >= -.22f && since <= -.03f) {
                        var beam = EffectDraw("cameraBindingBeam", 24, change.id, since);
                        var core = EffectDraw("cameraBindingBeam", 25, change.id, since);
                        if (beam != null && core != null)
                            Need(FindRenderer(core) && core.sy < beam.sy && Math.Abs(core.x - beam.x) < .01f &&
                                Math.Abs(core.y - beam.y) < .01f && Math.Abs(core.angle - beam.angle) < .01f,
                                "Camera targeting pulse must render two aligned rails.");
                        WitnessCameraEffect("cameraAimPulse", beam != null && core != null ? beam : null, age, change.time);
                    }
                }
                if (since >= 0 && since < .15f)
                    WitnessCameraEffect("cameraAimArrival", EffectDraw("cameraBindingHalo", 27, change.id, since), age, change.time);
            } else if (change.afterCoverHP == 1) {
                if (since >= -.10f && since < 0)
                    WitnessCameraEffect("cameraLockApproach", BindingFittings(change.id, since), age, change.time);
                if (since >= 0 && since < .17f)
                    WitnessCameraEffect("cameraLockClose", EffectDraw("cameraBindingHalo", 27, change.id, since), age, change.time);
            } else if (change.beforeCoverHP == 1 && change.afterCoverHP == 0 && since >= .02f && since < .27f) {
                WitnessCameraEffect("cameraLockRelease", BindingFittings(change.id, since), age, change.time);
            }
        }

        List<DrawSprite> Draws() => Field<List<DrawSprite>>(Field<BoardPresentation>(game, "presentation"), "drawBuffer");
        static string BodyKey(DrawSprite draw) => draw.bank == "obstacle" &&
            GameplayVisualR1.TryResolve(draw, out var replacement) ? replacement.bodyKey : draw.key;
        static string CameraTexture(int hp) => hp == 4 ? "Camera" : "Camera_HP" + hp;
        SpriteRenderer CameraRenderer(Piece camera, int hp) {
            var draw = Draws().SingleOrDefault(d => d.pieceId == camera.id && BodyKey(d) == "camera_" + hp && d.alpha > .1f &&
                Math.Abs(d.x - (camera.x + .5f)) < .02f && Math.Abs(d.y - (camera.y + .5f)) < .02f);
            var renderer = draw == null ? null : FindRenderer(draw);
            Need(renderer && renderer.sprite.texture.name == CameraTexture(hp), "The Camera must show its actual durability artwork at the authored center.");
            return renderer;
        }
        Vector3 LocalPoint(float x, float y) => (Vector3)Position.Invoke(game, new object[] { x, y });
        SpriteRenderer FindRenderer(DrawSprite draw) {
            var sprite = Field<M46AtlasBank>(game, "bank").Get(draw);
            if (!sprite) return null;
            var target = LocalPoint(draw.x, draw.y);
            var scale = new Vector3(draw.sx, draw.sy, 1);
            return Field<List<SpriteRenderer>>(game, "pool").FirstOrDefault(r => r.enabled && r.sprite &&
                r.sprite.texture == sprite.texture && r.sprite.rect == sprite.rect &&
                r.sortingOrder == draw.order && r.maskInteraction == SpriteMaskInteraction.VisibleInsideMask &&
                r.color.a > .02f && (r.transform.localPosition - target).sqrMagnitude < .000004f &&
                (r.transform.localScale - scale).sqrMagnitude < .000004f);
        }

        static Vector2 VisibleSize(SpriteRenderer renderer) {
            var world = Vector3.Scale(renderer.sprite.bounds.size, renderer.transform.localScale);
            return new Vector2(Math.Abs(world.x), Math.Abs(world.y));
        }

        void WitnessCameraEffect(string key, DrawSprite draw, float age, float contact) {
            if (draw == null || report.renderWitnesses.Any(w => w.key == key)) return;
            var renderer = FindRenderer(draw);
            Need(renderer && draw.masked && draw.alpha >= .16f,
                "Camera animation is missing its masked live sprite: " + key);
            var size = VisibleSize(renderer);
            Need(size.x > 0 && size.y > 0 && size.x <= level.columns + level.rows && size.y <= level.rows,
                "Camera animation rendered with invalid bounds: " + key);
            string png = $"{key}_{report.seed}.png";
            report.renderWitnesses.Add(new RenderWitness { key = key, effectKey = draw.key,
                texture = renderer.sprite.texture.name, png = png, id = draw.pieceId, frame = Time.frameCount,
                turn = game.Model.Turn, x = draw.x, y = draw.y, age = age, contact = contact,
                opacity = renderer.color.a, width = size.x, height = size.y });
            StartCoroutine(Shot(png));
        }

        void LateUpdate() {
            if (!ready || !report.replayMode || !game || !game.InitializationComplete ||
                report.error.Length > 0 || !actionPending) return;
            try {
                var renderers = Field<List<SpriteRenderer>>(game, "pool");
                Need(renderers.Where(r => r.enabled).All(r => r.sprite && r.sharedMaterial && r.sharedMaterial.shader &&
                     r.sharedMaterial.shader.isSupported && !r.sharedMaterial.shader.name.Contains("InternalError")),
                     "An active gameplay renderer has missing artwork or an unsupported material.");
                ObserveCameraPhase();
                ObserveBindingPhase();
                foreach (var draw in Draws().Where(d => d.alpha > .08f && !d.uiOverlay)) {
                    var key = BodyKey(draw);
                    if ((key == "crate_1" || key == "crate_2") && damagedCrates.Contains(draw.pieceId))
                        WitnessSprite("damagedCrate", draw, key == "crate_1" ? "Crate_HP1" : "Crate_HP2");
                    if (draw.order == 10 && draw.pieceId > 0 && key.StartsWith("camera_", StringComparison.Ordinal) &&
                        int.TryParse(key.Substring("camera_".Length), out int hp) && hp >= 1 && hp <= 3)
                        WitnessSprite("cameraHP" + hp, draw, CameraTexture(hp), $"CameraHP{hp}_{report.seed}.png");
                }
                if (Soil.ActiveCellCount < level.goals.Single(g => g.family == "floor").count &&
                    !report.renderWitnesses.Any(w => w.key == "soilRemoval"))
                    report.renderWitnesses.Add(new RenderWitness { key = "soilRemoval", texture = Soil.Mesh.name,
                        frame = Time.frameCount, turn = game.Model.Turn, x = Soil.ActiveCellCount });
                report.auditedFrames++;
            } catch (Exception e) { Fail(e.ToString()); }
        }

        void ObserveCameraPhase() {
            var phase = Field<BoardStep>(game, "current");
            if (phase == null) return;
            float age = game.VerificationPlaybackAge;
            var hits = phase.damage.Where(d => d.family == "camera").OrderBy(d => d.time).ToArray();
            if (hits.Length == 0) return;
            var start = phase.before.pieces.Single(p => p.family == "camera" && p.IsAnchor);
            var hit = hits.LastOrDefault(d => d.time <= age);
            float since = hit == null ? -1 : age - hit.time;
            int hp = hit == null ? start.hp : since < .10f ? hit.beforeHP : Math.Max(1, hit.afterHP);
            bool retired = hit?.afterHP == 0 && since >= .24f;
            var draw = Draws().FirstOrDefault(d => d.pieceId == start.id && d.order == 10 && !d.uiOverlay &&
                d.alpha > .1f && BodyKey(d).StartsWith("camera_", StringComparison.Ordinal));
            Need(retired ? draw == null : draw != null && BodyKey(draw) == "camera_" + hp && FindRenderer(draw),
                 "The Camera body does not follow its actual current hit's durability and retirement time.");
            report.cameraPhaseSamples++;
            if (hit != null && since >= .034f && since < .23f) {
                var halo = EffectDraw("cameraBindingHalo", 23, start.id, since);
                var chip = EffectDraw("cameraBindingFitting", 25, start.id, since);
                if (halo != null)
                    Need(Math.Abs(halo.x - start.x - .5f) < .02f && Math.Abs(halo.y - start.y - .5f) < .02f,
                        "Camera impact must flare on the actual lens.");
                if (chip != null) Need(FindRenderer(chip), "Camera impact must render the detached fitting.");
                WitnessCameraEffect(hit.afterHP == 0 ? "cameraRetirementHalo" : "cameraImpactHalo",
                    halo != null && chip != null ? halo : null, age, hit.time);
            }
            if (retired && since < .49f)
                WitnessCameraEffect("cameraRetirementScatter", EffectDraw("cameraBindingFitting", 25, start.id, since), age, hit.time);
            if (hit != null && hit != hits[0] && since < .10f) {
                report.cameraRepeatSamples++;
                TimingWitness("cameraRepeatedHit", draw, null, age, hit.time, -1);
            }
            var flight = phase.collections.SingleOrDefault(c => c.family == "camera");
            if (flight == null) return;
            var families = Field<string[]>(Hud, "goalFamilies");
            var label = Field<List<Text>>(Hud, "goalCounters")[Array.IndexOf(families, "camera")];
            var icon = label.transform.parent.GetComponentsInChildren<Image>(false).FirstOrDefault(image =>
                image.enabled && image.color.a > .1f && image.sprite && image.sprite.texture &&
                image.sprite.texture.name == report.cameraGoalTexture);
            Need(icon, "The Camera HUD must retain its approved icon throughout the actual goal flight.");
            var actual = label.text;
            bool arrived = age >= flight.arrival;
            Need(actual == (arrived ? "\u2713" : "1"), "The Camera HUD count differs from the actual goal-flight arrival.");
            if (retired && !arrived && age < flight.arrival - .03f) {
                report.cameraBeforeArrivalSamples++;
                TimingWitness("cameraBeforeArrival", draw, actual, age, hits.Last().time, flight.arrival, icon.sprite.texture.name);
            }
            if (arrived) {
                report.cameraAfterArrivalSamples++;
                TimingWitness("cameraAfterArrival", draw, actual, age, hits.Last().time, flight.arrival, icon.sprite.texture.name);
            }
        }

        void TimingWitness(string key, DrawSprite draw, string hudText, float age, float contact, float arrival, string hudTexture = null) {
            if (report.renderWitnesses.Any(w => w.key == key)) return;
            string png = $"{key}_{report.seed}.png";
            report.renderWitnesses.Add(new RenderWitness { key = key, texture = draw == null ? null : FindRenderer(draw).sprite.texture.name,
                png = png, hudText = hudText, hudTexture = hudTexture, id = draw?.pieceId ?? 0, frame = Time.frameCount, turn = game.Model.Turn,
                x = draw?.x ?? 0, y = draw?.y ?? 0, age = age, contact = contact, arrival = arrival });
            StartCoroutine(Shot(png));
        }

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
                report.crates = b.Goals["crate"];
                report.cameras = b.Goals["camera"];
                report.soil = b.Goals["floor"];
                report.clearSoilCells = b.Snapshot().coveredFloorCells;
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
            report.status = "FAIL_LEVEL70_ANDROID";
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
