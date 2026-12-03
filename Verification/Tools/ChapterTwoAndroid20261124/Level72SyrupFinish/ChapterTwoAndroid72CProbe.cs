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
    public sealed class ChapterTwoAndroid72CProbe : MonoBehaviour {
        public const string Revision = "level72-syrup-finish-mono-v1";
        public const string Package = "com.hotr.chaptertwo20261123";
        const string ReportName = "Level72CDevice.json";
        const string CommandName = "Level72CCommand.json";
        const string Bottle = "syrupbottle";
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
            public int turn, moves, crates, bottles, floor;
            public string fingerprint, checkpointSHA256;
        }
        [Serializable] sealed class RenderWitness {
            public string key, texture, png, hudText, hudTexture;
            public int id, frame, turn;
            public int[] actorIds;
            public float x, y, age, contact, arrival;
        }
        [Serializable] sealed class Result {
            public string revision = Revision, package, runId, definitionSHA256, routesSHA256, scriptingBackend;
            public int pointerBits;
            public string bottleWorldTexture, crateGoalTexture, bottleGoalTexture, floorGoalTexture;
            public string commandId = "", status = "INITIALIZING", error = "", modelStatus, fingerprint, checkpointSHA256;
            public string scope = "Live isolated Level 72 GameplayScreen, actual OS gestures and normal-speed playback.";
            public int level, seed, columns, rows, activeCells, width, height, turn, moves;
            public int crates, bottles, floor, gemCount, powerCount;
            public int checks, auditedFrames, errors, exceptions, assertions, acceptedActions, rejectedAnimations;
            public int clearedCrates, crateHits, bottleHits, clearedBottles, bottleFlights, axisDischarges, axisContacts, coveredFloor;
            public int bottlePhaseSamples, floorFrameSamples, bottleFlightSamples;
            public int openingDurabilityMarkers, durabilityPhaseSamples, shatterPhaseSamples, simultaneousShatterFrames;
            public bool manualFresh, replayMode, replayPassed, retryPassed;
            public float boardFirstCellX, boardFirstCellY, columnDX, columnDY, rowDX, rowDY;
            public int[] bottleHudBounds;
            public Cell[] coveredFloorCells;
            public AuthorMove nextGesture;
            public ScreenCell[] cells;
            public List<TurnAudit> actionAudits = new List<TurnAudit>();
            public List<RenderWitness> renderWitnesses = new List<RenderWitness>();
        }

        static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly MethodInfo Position = typeof(GameplayScreen).GetMethod("Position", Private);
        readonly Result report = new Result();
        readonly HashSet<string> commandIds = new HashSet<string>();
        readonly Dictionary<int, float> flightArrivals = new Dictionary<int, float>();

        LevelData level;
        GameplayScreen game;
        CampaignReplay[] routes;
        CampaignReplay route;
        uint retrySeed;
        bool ready, actionPending;

        static T Field<T>(object instance, string name) =>
            (T)instance.GetType().GetField(name, Private).GetValue(instance);
        GameplayHUD Hud => game.GetComponent<GameplayHUD>();
        ConnectedFloorSurface407 Water => Field<ConnectedFloorSurface407>(game, "connectedFloor");
        string At(string name) => Path.Combine(Application.persistentDataPath, name);
        static string Fingerprint(BoardModel board) => CampaignReplayRules.Fingerprint(board);
        static string CheckpointHash(BoardModel board) => ProfileJson.Hash(JsonUtility.ToJson(board.Checkpoint()));

        public static CampaignReplay[] ValidatedRoutes(LevelData definition, TextAsset routes) {
            var packet = JsonUtility.FromJson<CampaignReplaySet>(routes.text);
            var seeds = new[] { definition.tileSeed }.Concat(definition.retryOpeningSeeds).ToArray();
            if (packet.runs.Length != seeds.Length || packet.runs.Any(r => r == null || r.level != 72))
                throw new InvalidOperationException("Expected only the current Level 72 routes.");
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
                "The isolated Level 72 assets and replay are required.");
            Need(report.scriptingBackend == "Mono" && report.pointerBits == 32, "Expected the isolated 32-bit Mono QA runtime.");
            var definition = uiAssets.boards.levels[71];
            level = JsonUtility.FromJson<LevelData>(definition.text);
            routes = ValidatedRoutes(level, checkedRoutes);
            route = routes[0];
            Need(level.id == "C02_L072" && level.globalLevel == 72 && level.initialPowerUps.Length == 0,
                "Wrong original level definition.");
            report.definitionSHA256 = ProfileJson.Hash(definition.text);
            report.routesSHA256 = ProfileJson.Hash(checkedRoutes.text);
            Need(level.chapterTwoReferenceVersion == 1 && level.floorTransportVersion == 3 &&
                 level.anchoredCrates && ConnectedFloorSurface407.EnabledFor(level) &&
                 level.goals.Select(g => g.family).OrderBy(f => f).SequenceEqual(new[] { "crate", "floor", Bottle }),
                 "Rain Chain needs anchored crates, Syrup Bottles and connected Rainwater.");
            Need(SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3,
                 "The normal QA launcher must start on OpenGL ES 3.");

            var preview = Instantiate(uiAssets);
            preview.boards = Instantiate(uiAssets.boards);
            preview.boards.levels = uiAssets.boards.levels.Take(72).ToArray();
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            GameLocale.Select(0);
            game = new GameObject("Level 72 owner review").AddComponent<GameplayScreen>();
            game.enabled = false;
            game.uiAssets = preview;
            game.initialLevel = 72;
            game.initialSeed = (uint)route.seed;
            game.showLevelIntro = false;
            game.playbackSpeed = 1;
            game.HintsEnabled = true;
            game.ManualPlaytestProtected = true;
            game.ReviewInputBlocked = true;
            game.LevelLoaded += number => { if (number != 72) Fail("The review left Level 72."); };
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
                    case "status72": Publish(); break;
                    case "begin72": yield return Begin(); break;
                    case "retry72": yield return Retry(); break;
                    case "restart72":
                        report.replayMode = false;
                        route = routes[0];
                        Load((uint)route.seed);
                        yield return WaitReady();
                        CheckOpening((uint)route.seed);
                        yield return Manual("FinalManualOpeningUnity.png");
                        break;
                    default: throw new InvalidOperationException("Unsupported Level 72 command.");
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
            report.clearedCrates = report.crateHits = report.bottleHits = report.clearedBottles =
                report.bottleFlights = report.axisDischarges = report.axisContacts = report.coveredFloor = 0;
            report.bottlePhaseSamples = report.floorFrameSamples = report.bottleFlightSamples = 0;
            report.durabilityPhaseSamples = report.shatterPhaseSamples = report.simultaneousShatterFrames = 0;
            flightArrivals.Clear();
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
                bottles = game.Model.Goals[Bottle], floor = game.Model.Goals["floor"]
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
                     report.bottleHits == level.obstacles.Where(o => o.family == Bottle).Sum(o => o.hp) &&
                     report.clearedBottles == level.goals.Single(g => g.family == Bottle).count &&
                     report.bottleFlights == report.clearedBottles && report.axisDischarges == report.clearedBottles &&
                     report.coveredFloor == level.goals.Single(g => g.family == "floor").count,
                     "Every crate and bottle layer, discharge, flight and Rainwater credit must be observed.");
                report.replayPassed = true;
                report.status = "CLEARED_LEVEL72";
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
            report.status = "RETRY_LEVEL72_READY";
            game.ReviewInputBlocked = false;
            yield return Shot("RetryOpeningUnity.png");
            Publish();
        }

        void Load(uint seed) {
            Hud.Close(false);
            game.SetPause(false);
            game.DeferTerminalPresentation = report.replayMode;
            game.ReviewInputBlocked = true;
            game.Load(71, seed, "level72_qa_retry");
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
            report.status = "MANUAL_LEVEL72_READY";
            game.ReviewInputBlocked = false;
            yield return Shot(name);
            Publish();
        }

        static int Goal(BoardSnapshot snapshot, string family) => snapshot.goals.Single(g => g.family == family).count;

        static string BottleTexture(int hp) => hp == 3 ? "SyrupBottle" : "SyrupBottle_HP" + hp;
        public static string BottleResource(int hp) => "HOTR_ChapterTwoObstacles/" + BottleTexture(hp);

        void CheckOpening(uint seed) {
            var board = game.Model;
            Need(board.Turn == 0 && board.Status == "Playing" && board.Moves == level.movesProposal &&
                 game.CurrentSeed == seed, "Wrong fresh opening or retry seed.");
            var expected = new BoardModel(level, seed);
            Need(CheckpointHash(board) == CheckpointHash(expected), "Fresh live opening differs from the approved placements and RNG.");
            if (seed == route.seed)
                Need(Fingerprint(board) == route.actions[0].before, "Opening does not match the native replay.");
            CheckSettled();
            Need(!game.HasStartedWithPowers && !board.Pieces.Values.Any(p => p.family == "power") && board.CoveredFloor.Count == 0,
                "The review must start dry with no starting power-ups.");
            var approved = Resources.Load<Texture2D>(BottleResource(3));
            var roots = board.Pieces.Values.Where(p => p.family == Bottle && p.IsAnchor).ToArray();
            foreach (var root in roots) {
                var draw = BottleBody(root.id);
                var renderer = draw == null ? null : FindRenderer(draw);
                Need(renderer && approved && renderer.sprite.texture == approved, "An opening bottle has the wrong approved artwork.");
                report.bottleWorldTexture = renderer.sprite.texture.name;
            }
            report.openingDurabilityMarkers = roots.Length;
        }

        static bool UsesArt(Sprite sprite, Sprite approved) =>
            sprite && approved && sprite.texture == approved.texture && sprite.rect == approved.rect;

        BoardPresentation Presentation => Field<BoardPresentation>(game, "presentation");
        bool GoalFlightsPending() => Presentation.GoalFlightsPending(Field<float>(game, "clock"));

        void CheckSettled() {
            var board = game.Model;
            board.Validate();
            Need(board.Level.id == level.id && game.CurrentLevel == 72 && board.Active.Count == level.activeCells.Length &&
                 level.activeCells.All(c => board.Inside(c.x, c.y)), "Live mask differs from the approved definition.");
            Need(board.Pieces.Values.All(p => board.Inside(p.x, p.y) &&
                 (p.family != "gem" || p.color == 1 || p.color == 2 || p.color == 4 || p.color == 5)),
                 "A piece escaped the mask or a reserved gem color appeared.");
            var checkpoint = board.Checkpoint();
            Need(JsonUtility.ToJson(checkpoint) == JsonUtility.ToJson(BoardModel.FromCheckpoint(level, checkpoint).Checkpoint()),
                 "A settled board failed the checkpoint and RNG round trip.");
            var inventory = Field<BoosterInventory>(game, "inventory");
            Need(inventory.hammer == 3 && inventory.axe == 3 && inventory.ram == 3 && inventory.atlas == 3,
                 "Normal gestures changed the review booster stock.");

            var pieces = board.Pieces.Values.Where(p => p.family == Bottle).ToArray();
            var roots = pieces.Where(p => p.IsAnchor).ToArray();
            Need(board.Goals[Bottle] == roots.Length && pieces.Length == roots.Length * 2 &&
                 board.Goals["crate"] == board.Pieces.Values.Count(p => p.family == "crate") &&
                 board.Goals["floor"] + board.CoveredFloor.Count == board.Active.Count,
                 "Settled bottle, crate or Rainwater counters differ from the board.");
            foreach (var root in roots) {
                var member = board.At(root.x + (root.horizontal ? 1 : 0), root.y + (root.horizontal ? 0 : 1));
                Need(member != null && member.family == Bottle && member.ownerId == root.id && member.hp == root.hp &&
                     member.horizontal == root.horizontal, "The two-cell bottle footprint lost its owner, orientation or HP.");
                var body = BottleBody(root.id);
                CheckBottleBody(root, root.hp, body);
                CheckDurability(body, root.hp);
            }
            Need(Draws().Count(d => d.order == 10 && d.key.StartsWith(Bottle + "_", StringComparison.Ordinal) &&
                 !d.uiOverlay && d.alpha > .1f) == roots.Length, "An expired or duplicate bottle body remains in the live board.");
            Need(Draws().Count(d => IsDurabilityMarker(d) && d.alpha > .1f) == roots.Length,
                "A settled bottle has a duplicate or stale durability marker.");
            CheckWater(board.CoveredFloor);

            var moves = Field<Text>(Hud, "moves");
            var families = Field<string[]>(Hud, "goalFamilies");
            var counters = Field<List<Text>>(Hud, "goalCounters");
            Need(moves && moves.text == board.Moves.ToString() && families.OrderBy(f => f).SequenceEqual(board.Goals.Keys.OrderBy(f => f)) &&
                 counters.Count == families.Length, "Live HUD and board totals disagree.");
            var icon = CheckGoalArt(Bottle, uiAssets.Get("syrupbottle_3"));
            report.bottleGoalTexture = icon.sprite.texture.name;
            var corners = new Vector3[4];
            icon.rectTransform.GetWorldCorners(corners);
            var lower = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            var upper = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            report.bottleHudBounds = new[] { Mathf.RoundToInt(lower.x), Screen.height - Mathf.RoundToInt(upper.y),
                Mathf.RoundToInt(upper.x), Screen.height - Mathf.RoundToInt(lower.y) };
            report.crateGoalTexture = CheckGoalArt("crate", uiAssets.Get("crate_1")).sprite.texture.name;
            report.floorGoalTexture = CheckGoalArt("floor", Hud.CoveredFloorGoalIcon).sprite.texture.name;
            for (int i = 0; i < families.Length; i++)
                Need(counters[i].text == Counter(board.Goals[families[i]]), "The settled HUD count differs after its flights.");
        }

        static string Counter(int count) => count == 0 ? "\u2713" : count.ToString();

        Text GoalCounter(string family) {
            var families = Field<string[]>(Hud, "goalFamilies");
            return Field<List<Text>>(Hud, "goalCounters")[Array.IndexOf(families, family)];
        }

        Image CheckGoalArt(string family, Sprite approved) {
            var image = GoalCounter(family).transform.parent.GetComponentsInChildren<Image>(false)
                .FirstOrDefault(candidate => candidate.enabled && candidate.color.a > .1f && candidate.sprite &&
                    candidate.sprite.texture && UsesArt(candidate.sprite, approved));
            Need(image, "The live " + family + " goal icon differs from the approved artwork.");
            return image;
        }

        void CheckWater(HashSet<int> covered) {
            var node = Field<Transform>(game, "root").Find("Connected floor region");
            var renderer = node ? node.GetComponent<MeshRenderer>() : null;
            Need(Water != null && Field<HashSet<int>>(Water, "covered").SetEquals(covered) &&
                 Water.ActiveCellCount == covered.Count && Water.Mesh.vertexCount == covered.Count * 4 &&
                 (covered.Count == 0 || Water.Mesh.GetIndexCount(0) == covered.Count * 6) &&
                 renderer && renderer.enabled && renderer.sharedMaterial && renderer.sharedMaterial.shader.isSupported,
                 "The rendered Rainwater mesh differs from the exact visible coverage.");
        }

        void Accepted(TurnResult turn) {
            if (!ready) return;
            try {
                actionPending = true;
                game.ReviewInputBlocked = report.replayMode;
                if (!report.replayMode) return;
                int index = report.acceptedActions++;
                Need(index < route.actions.Length && Fingerprint(game.Model) == route.actions[index].after,
                    "An accepted OS move differs from the native route.");
                foreach (var step in turn.steps) CheckRaw(step);
            } catch (Exception e) { Fail(e.ToString()); }
        }

        void CheckRaw(BoardStep step) {
            int crates = Goal(step.before, "crate") - Goal(step.after, "crate");
            int bottles = Goal(step.before, Bottle) - Goal(step.after, Bottle);
            int water = Goal(step.before, "floor") - Goal(step.after, "floor");
            var flights = step.collections.Where(c => c.family == Bottle).ToArray();
            Need(crates == step.removed.Count(r => r.piece.family == "crate") && water == step.floorChanges.Count &&
                 bottles == step.removed.Count(r => r.piece.family == Bottle && r.piece.IsAnchor) &&
                 bottles == flights.Sum(c => c.amount), "Each removal, bottle flight and wetted cell needs exactly one goal credit.");
            report.clearedCrates += crates;
            report.clearedBottles += bottles;
            report.bottleFlights += flights.Sum(c => c.amount);
            report.coveredFloor += water;
            var before = step.before.pieces.ToDictionary(p => p.id);
            Need(!step.motion.Any(m => before.TryGetValue(m.id, out var actor) && (actor.family == Bottle || actor.family == "crate")),
                 "Anchored barriers must not move.");
            foreach (var hit in step.damage.Where(d => d.family == "crate" || d.family == Bottle)) {
                Need(hit.beforeHP >= 1 && hit.afterHP == hit.beforeHP - 1 && !string.IsNullOrEmpty(hit.activation),
                    "One damage contact must remove exactly one durability layer.");
                if (hit.family == "crate") {
                    report.crateHits++;
                    continue;
                }
                report.bottleHits++;
                var root = before[hit.id];
                Need(root.family == Bottle && root.IsAnchor && root.x == hit.x && root.y == hit.y &&
                     step.damage.Count(d => d.id == hit.id && d.activation == hit.activation) == 1,
                     "Bottle damage must resolve to its unique owner exactly once per activation.");
                if (hit.afterHP > 0) continue;
                var axis = step.obstacleContacts.Where(c => c.activation == "bottle_axis/" + root.id).ToArray();
                var expected = level.activeCells.Where(c => root.horizontal ? c.y == root.y : c.x == root.x)
                    .Select(c => game.Model.Key(c.x, c.y)).ToHashSet();
                Need(axis.Length == expected.Count && expected.SetEquals(axis.Select(c => game.Model.Key(c.x, c.y))) &&
                    axis.All(c => c.time >= hit.time), "The final bottle hit must discharge along exactly its authored row or column.");
                report.axisDischarges++;
                report.axisContacts += axis.Length;
            }
        }

        List<DrawSprite> Draws() => Field<List<DrawSprite>>(Presentation, "drawBuffer");
        DrawSprite BottleBody(int id) => Draws().FirstOrDefault(d => d.pieceId == id && d.bank == "body" && d.order == 10 &&
            d.key.StartsWith(Bottle + "_", StringComparison.Ordinal) && !d.uiOverlay && d.alpha > .1f);

        static bool IsDurabilityMarker(DrawSprite draw) => draw.bank == "primitive" && draw.key == "syrupBottleDurability" &&
            draw.order == 12 && !draw.uiOverlay;

        DrawSprite CheckDurability(DrawSprite body, int lit) {
            var marker = Draws().SingleOrDefault(d => IsDurabilityMarker(d) && d.pieceId == body.pieceId && d.alpha > .1f);
            var renderer = marker == null ? null : FindRenderer(marker);
            var rotation = Quaternion.Euler(0, 0, -body.angle);
            var local = rotation * new Vector3(marker == null ? 0 : marker.x - body.x, marker == null ? 0 : marker.y - body.y, 0);
            Need(renderer && marker.masked && marker.atlas == lit &&
                 renderer.sprite.texture.name == "Syrup Bottle durability " + lit &&
                 renderer.sprite.texture.width == 144 && renderer.sprite.texture.height == 50 &&
                 Math.Abs(marker.angle - body.angle) < .02f && Math.Abs(local.x) < .02f &&
                 Math.Abs(local.y + .64f * body.sy) < .02f,
                 "The visible marked bottle stage must match its HP, orientation and body position.");
            return marker;
        }

        void CheckBottleBody(Piece bottle, int hp, DrawSprite draw) {
            var renderer = draw == null ? null : FindRenderer(draw);
            Need(renderer && draw.key == Bottle + "_" + hp && renderer.sprite.texture.name == BottleTexture(hp) &&
                 Math.Abs(draw.x - bottle.x - (bottle.horizontal ? .5f : 0)) < .02f &&
                 Math.Abs(draw.y - bottle.y - (bottle.horizontal ? 0 : .5f)) < .02f &&
                 Math.Abs(draw.angle - (bottle.horizontal ? -90 : 0)) < .02f,
                 "Bottle sprite must match its exact durability, two-cell center and authored orientation.");
        }

        Vector3 LocalPoint(float x, float y) => (Vector3)Position.Invoke(game, new object[] { x, y });
        SpriteRenderer FindRenderer(DrawSprite draw) {
            var sprite = Field<M46AtlasBank>(game, "bank").Get(draw);
            if (!sprite) return null;
            var position = LocalPoint(draw.x, draw.y);
            return Field<List<SpriteRenderer>>(game, "pool").FirstOrDefault(r => r.enabled && r.sprite &&
                r.sprite.texture == sprite.texture && r.sprite.rect == sprite.rect &&
                r.sortingOrder == draw.order && r.maskInteraction == SpriteMaskInteraction.VisibleInsideMask &&
                r.color.a > .02f && (r.transform.localPosition - position).sqrMagnitude < .000004f &&
                Quaternion.Angle(r.transform.localRotation, Quaternion.Euler(0, 0, draw.angle)) < .15f);
        }

        void LateUpdate() {
            if (!ready || !report.replayMode || !game || !game.InitializationComplete ||
                report.error.Length > 0 || !actionPending) return;
            try {
                var renderers = Field<List<SpriteRenderer>>(game, "pool");
                Need(renderers.Where(r => r.enabled).All(r => r.sprite && r.sharedMaterial && r.sharedMaterial.shader &&
                    r.sharedMaterial.shader.isSupported && !r.sharedMaterial.shader.name.Contains("InternalError")),
                    "An active gameplay renderer has missing artwork or an unsupported material.");
                var phase = Field<BoardStep>(game, "current");
                if (phase != null) ObservePhase(phase, game.VerificationPlaybackAge);
                report.auditedFrames++;
            } catch (Exception e) { Fail(e.ToString()); }
        }

        void ObservePhase(BoardStep phase, float age) {
            if (phase.floorChanges.Count != 0) {
                var coverage = (phase.before.coveredFloorCells ?? Array.Empty<Cell>()).Select(c => game.Model.Key(c.x, c.y)).ToHashSet();
                coverage.UnionWith(phase.floorChanges.Where(c => c.time <= age + .00001f)
                    .Select(c => game.Model.Key(c.x, c.y)));
                CheckWater(coverage);
                report.floorFrameSamples++;
                if (coverage.Count > 0)
                    Witness("floorGrowth", null, age, phase.floorChanges.Min(c => c.time), -1, null, Water.Mesh.name);
            }
            foreach (var group in phase.damage.Where(d => d.family == Bottle).GroupBy(d => d.id)) {
                var bottle = phase.before.pieces.Single(p => p.id == group.Key && p.IsAnchor);
                var hit = group.Where(d => d.time <= age).OrderBy(d => d.time).LastOrDefault();
                if (hit == null) continue;
                float elapsed = age - hit.time;
                var body = BottleBody(bottle.id);
                if (elapsed >= .24f && hit.afterHP == 0) {
                    Need(body == null && !Draws().Any(d => IsDurabilityMarker(d) && d.pieceId == bottle.id && d.alpha > .1f),
                        "A fully retired Syrup Bottle or its durability marker is still shown.");
                } else {
                    int hp = elapsed < .10f ? hit.beforeHP : Math.Max(1, hit.afterHP);
                    CheckBottleBody(bottle, hp, body);
                    int lit = elapsed < .10f ? hit.beforeHP : hit.afterHP;
                    var marker = CheckDurability(body, lit);
                    string orientation = bottle.horizontal ? "Horizontal" : "Vertical";
                    Witness("bottleDurability" + lit + orientation, marker, age, hit.time, -1, null,
                        FindRenderer(marker).sprite.texture.name);
                    report.durabilityPhaseSamples++;
                    if (hit.afterHP > 0 && elapsed >= .10f && hp < 3)
                        Witness("bottleHP" + hp, body, age, hit.time, -1, null, BottleTexture(hp));
                }
                report.bottlePhaseSamples++;
            }
            foreach (var stream in Draws().Where(d => d.bank == "primitive" && d.key == "syrupBottleStream" &&
                d.order == 26 && d.alpha >= .16f)) {
                var owner = phase.before.pieces.FirstOrDefault(p => p.id == stream.pieceId && p.family == Bottle && p.IsAnchor);
                if (owner == null) continue;
                var arrival = phase.obstacleContacts.FirstOrDefault(c => c.activation == "bottle_axis/" + owner.id &&
                    Math.Abs(stream.x - c.x) < .02f && Math.Abs(stream.y - c.y) < .02f &&
                    age >= c.time && age - c.time < .28f && Math.Abs(stream.age - (age - c.time)) < .006f);
                if (arrival == null) continue;
                var inner = Draws().FirstOrDefault(d => d.key == stream.key && d.order == 27 && d.pieceId == stream.pieceId &&
                    d.alpha >= .16f && Math.Abs(d.age - stream.age) < .006f && Math.Abs(d.x - stream.x) < .02f &&
                    Math.Abs(d.y - stream.y) < .02f);
                Need(stream.masked && stream.sy >= .219f && Math.Abs(stream.angle - (owner.horizontal ? 0 : 90)) < .02f &&
                     inner != null && inner.masked && inner.sy >= .073f && FindRenderer(inner) && FindRenderer(stream),
                    "The bottle's dated axis must render both syrup streams in the authored direction.");
                Witness(owner.horizontal ? "bottleStreamHorizontal" : "bottleStreamVertical",
                    stream, age, arrival.time, -1, null, FindRenderer(stream).sprite.texture.name);
            }
            foreach (var draw in Draws().Where(d => d.key == "soilCrumb443" && d.order == 29 &&
                d.masked && d.alpha >= .16f && d.age >= .06f && d.age < .51f)) {
                var hit = phase.damage.FirstOrDefault(d => d.family == Bottle && d.afterHP == 0 &&
                    d.id == draw.pieceId && Math.Abs(d.time + draw.age - age) < .006f);
                if (hit == null) continue;
                var renderer = FindRenderer(draw);
                Need(renderer, "The final bottle hit must render its uncorking pieces.");
                Witness("bottleUncork", draw, age, hit.time, -1, null, renderer.sprite.texture.name);
            }
            ObserveShatter(phase, age);
            var flights = phase.collections.Where(c => c.family == Bottle).OrderBy(c => c.arrival).ToArray();
            float now = Field<float>(game, "clock");
            float start = Field<float>(game, "started");
            foreach (var flight in flights)
                flightArrivals[game.Model.Key(flight.x, flight.y)] = start + flight.arrival;
            if (flightArrivals.Count == 0) return;
            int expected = level.goals.Single(g => g.family == Bottle).count -
                flightArrivals.Values.Count(arrival => arrival <= now + .00001f);
            string text = GoalCounter(Bottle).text;
            if (flightArrivals.Values.All(arrival => Math.Abs(arrival - now) > .0002f))
                Need(text == Counter(expected), "Bottle goal credits must align with their exact collection arrivals.");
            var texture = CheckGoalArt(Bottle, uiAssets.Get("syrupbottle_3")).sprite.texture.name;
            report.bottleFlightSamples++;
            foreach (var flight in flights) {
                string suffix = $"_{flight.x}_{flight.y}";
                if (age >= flight.launch + .16f && age < flight.arrival - .025f)
                    Witness("bottleBeforeArrival" + suffix, null, age, flight.launch, flight.arrival, text, texture, flight);
                if (age >= flight.arrival)
                    Witness("bottleAfterArrival" + suffix, null, age, flight.launch, flight.arrival, text, texture, flight);
            }
        }

        void ObserveShatter(BoardStep phase, float age) {
            var sources = new List<DrawSprite>();
            foreach (var hit in phase.damage.Where(d => d.family == Bottle && d.afterHP == 0 &&
                age - d.time >= .13f && age - d.time <= .28f)) {
                var effects = Draws().Where(d => d.pieceId == hit.id && d.masked && d.alpha >= .15f &&
                    Math.Abs(hit.time + .085f + d.age - age) < .006f).ToArray();
                var ripple = effects.FirstOrDefault(d => d.bank == "primitive" && d.key == "cameraBindingHalo" && d.order == 30);
                var glint = effects.FirstOrDefault(d => d.bank == "body" && d.key == "collectionGlint" && d.order == 30);
                var brass = effects.FirstOrDefault(d => d.bank == "primitive" && d.key == "cameraBindingFitting" && d.order == 31);
                var glass = effects.FirstOrDefault(d => d.bank == "primitive" && d.key == "soilCrumb443" && d.order == 31);
                var bead = effects.FirstOrDefault(d => d.bank == "body" && d.order == 32);
                Need(ripple != null && glint != null && brass != null && glass != null && bead != null &&
                     FindRenderer(ripple) && FindRenderer(glint) && FindRenderer(brass) && FindRenderer(glass) && FindRenderer(bead),
                     "The dated final hit must show its ripple, flash, brass, glass and water droplets.");
                report.shatterPhaseSamples++;
                sources.Add(ripple);
                Witness($"bottleShatter_{hit.x}_{hit.y}", ripple, age, hit.time, -1, null,
                    FindRenderer(ripple).sprite.texture.name);
            }
            if (sources.Count >= 2) {
                report.simultaneousShatterFrames++;
                var ripple = sources[0];
                Witness("bottleSimultaneousShatter", ripple, age, age - ripple.age - .085f, -1, null,
                    FindRenderer(ripple).sprite.texture.name, actors: sources.Select(d => d.pieceId).Distinct().ToArray());
            }
        }

        void Witness(string key, DrawSprite body, float age, float contact, float arrival, string counter,
            string texture, Cell source = null, int[] actors = null) {
            if (report.renderWitnesses.Any(w => w.key == key)) return;
            string png = $"{key}_{report.seed}.png";
            report.renderWitnesses.Add(new RenderWitness { key = key, texture = texture, png = png, hudText = counter,
                id = body?.pieceId ?? 0, actorIds = actors, frame = Time.frameCount, turn = game.Model.Turn,
                x = body?.x ?? source?.x ?? 0, y = body?.y ?? source?.y ?? 0, age = age, contact = contact, arrival = arrival });
            StartCoroutine(Shot(png));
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
                report.bottles = b.Goals[Bottle];
                report.floor = b.Goals["floor"];
                report.coveredFloorCells = b.Snapshot().coveredFloorCells;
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
            report.status = "FAIL_LEVEL72_ANDROID";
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
