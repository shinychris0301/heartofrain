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
    public sealed class ChapterTwoAndroid66AProbe : MonoBehaviour {
        public const string Revision = "level66-cabinet-spirit-emerald-mono-v1";
        public const string Package = "com.hotr.chaptertwo20261123";
        const string ReportName = "Level66ADevice.json";
        const string CommandName = "Level66ACommand.json";
        const string CabinetPath = "HOTR_GameplayR2/Obstacles/Obstacle_Cabinet_Closed";
        const string SpiritBoxPath = "HOTR_Obstacles401/SpiritChest_Closed";
        const string EmeraldRodPath = "HOTR_Emerald417/Rod";
        const string EmeraldBasePath = "HOTR_Emerald417/Atlas";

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
            public int turn, moves, rainlights, ghosts, emeralds;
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
            public string cabinetWorldTexture, spiritBoxWorldTexture, emeraldRodTexture, emeraldBaseTexture, rainlightGoalTexture, spiritGoalTexture, emeraldGoalTexture;
            public string commandId = "", status = "INITIALIZING", error = "", modelStatus, fingerprint, checkpointSHA256;
            public string scope = "Live isolated Level 66 GameplayScreen, actual OS gestures and normal-speed playback.";
            public int level, seed, columns, rows, activeCells, width, height, turn, moves;
            public int rainlights, ghosts, emeralds, gemCount, powerCount;
            public int checks, auditedFrames, errors, exceptions, assertions, acceptedActions, rejectedAnimations;
            public int openedCabinets, retiredCabinets, collectedRainlights, releasedSpirits, retiredSpiritBoxes, cutEmeraldSections, clearedEmeralds;
            public bool manualFresh, replayMode, replayPassed, retryPassed;
            public float boardFirstCellX, boardFirstCellY, columnDX, columnDY, rowDX, rowDY;
            public int[] emeraldHudBounds;
            public AuthorMove nextGesture;
            public ScreenCell[] cells;
            public List<TurnAudit> actionAudits = new List<TurnAudit>();
            public List<RenderWitness> renderWitnesses = new List<RenderWitness>();
        }

        static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly MethodInfo Position = typeof(GameplayScreen).GetMethod("Position", Private);
        readonly Result report = new Result();
        readonly HashSet<string> commandIds = new HashSet<string>();
        readonly HashSet<int> openedCabinetsThisTurn = new HashSet<int>();
        readonly HashSet<int> releasingBoxes = new HashSet<int>();
        readonly Dictionary<int, float> startingRodLengths = new Dictionary<int, float>();

        LevelData level;
        GameplayScreen game;
        CampaignReplay[] routes;
        CampaignReplay route;
        uint retrySeed;
        bool ready, actionPending;

        static T Field<T>(object instance, string name) =>
            (T)instance.GetType().GetField(name, Private).GetValue(instance);
        GameplayHUD Hud => game.GetComponent<GameplayHUD>();
        EmeraldColumnVisual417 Emerald => Field<EmeraldColumnVisual417>(game, "emeraldVisual");
        string At(string name) => Path.Combine(Application.persistentDataPath, name);
        static string Fingerprint(BoardModel board) => CampaignReplayRules.Fingerprint(board);
        static string CheckpointHash(BoardModel board) => ProfileJson.Hash(JsonUtility.ToJson(board.Checkpoint()));

        public static CampaignReplay[] ValidatedRoutes(LevelData definition, TextAsset routes) {
            var packet = JsonUtility.FromJson<CampaignReplaySet>(routes.text);
            var seeds = new[] { definition.tileSeed }.Concat(definition.retryOpeningSeeds).ToArray();
            if (packet.runs.Length != seeds.Length || packet.runs.Any(r => r == null || r.level != 66))
                throw new InvalidOperationException("Expected only the current Level 66 routes.");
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
                "The isolated Level 66 assets and replay are required.");
            Need(report.scriptingBackend == "Mono" && report.pointerBits == 32, "Expected the isolated 32-bit Mono QA runtime.");
            var definition = uiAssets.boards.levels[65];
            level = JsonUtility.FromJson<LevelData>(definition.text);
            routes = ValidatedRoutes(level, checkedRoutes);
            route = routes[0];
            Need(level.id == "C02_L066" && level.globalLevel == 66 && level.initialPowerUps.Length == 0,
                "Wrong original level definition.");
            report.definitionSHA256 = ProfileJson.Hash(definition.text);
            report.routesSHA256 = ProfileJson.Hash(checkedRoutes.text);
            Need(level.chapterTwoReferenceVersion == 1 && level.cabinetColorVersion == 1 && level.ghostReleaseLimitPerTurn == -1 &&
                 EmeraldColumnVisual417.EnabledReference(level) &&
                 level.goals.Select(g => g.family).OrderBy(f => f).SequenceEqual(new[] { "emerald", "ghost", "rainlight" }),
                 "The authored colored cabinets, reusable Spirit Boxes and continuous Emeralds are required.");
            Need(SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3,
                 "The normal QA launcher must start on OpenGL ES 3.");

            var preview = Instantiate(uiAssets);
            preview.boards = Instantiate(uiAssets.boards);
            preview.boards.levels = uiAssets.boards.levels.Take(66).ToArray();
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            GameLocale.Select(0);
            game = new GameObject("Level 66 owner review").AddComponent<GameplayScreen>();
            game.enabled = false;
            game.uiAssets = preview;
            game.initialLevel = 66;
            game.initialSeed = (uint)route.seed;
            game.showLevelIntro = false;
            game.playbackSpeed = 1;
            game.HintsEnabled = true;
            game.ManualPlaytestProtected = true;
            game.ReviewInputBlocked = true;
            game.LevelLoaded += number => { if (number != 66) Fail("The review left Level 66."); };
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
                    case "status66": Publish(); break;
                    case "begin66": yield return Begin(); break;
                    case "retry66": yield return Retry(); break;
                    case "restart66":
                        report.replayMode = false;
                        route = routes[0];
                        Load((uint)route.seed);
                        yield return WaitReady();
                        CheckOpening((uint)route.seed);
                        yield return Manual("FinalManualOpeningUnity.png");
                        break;
                    default: throw new InvalidOperationException("Unsupported Level 66 command.");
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
            report.openedCabinets = report.retiredCabinets = report.collectedRainlights = report.releasedSpirits = 0;
            report.retiredSpiritBoxes = report.cutEmeraldSections = report.clearedEmeralds = 0;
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
                checkpointSHA256 = CheckpointHash(game.Model), rainlights = game.Model.Goals["rainlight"],
                ghosts = game.Model.Goals["ghost"], emeralds = game.Model.Goals["emerald"]
            });
            if (report.acceptedActions < route.actions.Length) {
                Need(game.Model.Status == "Playing", "Replay ended before its final route action.");
                report.status = "WAITING_OS_GESTURE";
                game.ReviewInputBlocked = false;
            } else {
                Need(game.Model.Status == "Won" && game.Model.Goals.Values.All(n => n == 0),
                    "The actual route did not clear all goals.");
                int cabinets = level.obstacles.Count(o => o.family == "cabinet");
                Need(report.openedCabinets == cabinets && report.retiredCabinets == cabinets &&
                     report.collectedRainlights == level.goals.Single(g => g.family == "rainlight").count &&
                     report.releasedSpirits == level.goals.Single(g => g.family == "ghost").count &&
                     report.retiredSpiritBoxes == level.obstacles.Count(o => o.family == "ghostbox") &&
                     report.cutEmeraldSections == level.obstacles.Where(o => o.family == "emerald").Sum(o => o.hp) &&
                     report.clearedEmeralds == level.goals.Single(g => g.family == "emerald").count,
                     "Every cabinet, Spirit Box and Emerald must clear with its original goal credit.");
                foreach (string key in new[] { "openedCabinet", "coloredRainlight", "spiritBoxRelease", "shortenedEmerald" })
                    Need(report.renderWitnesses.Any(w => w.key == key), "Missing actual world-stage artwork: " + key);

                report.replayPassed = true;
                report.status = "CLEARED_LEVEL66";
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
            report.status = "RETRY_LEVEL66_READY";
            game.ReviewInputBlocked = false;
            yield return Shot("RetryOpeningUnity.png");
            Publish();
        }

        void Load(uint seed) {
            Hud.Close(false);
            game.SetPause(false);
            game.DeferTerminalPresentation = report.replayMode;
            game.ReviewInputBlocked = true;
            openedCabinetsThisTurn.Clear();
            releasingBoxes.Clear();
            startingRodLengths.Clear();
            game.Load(65, seed, "level66_qa_retry");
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
            report.status = "MANUAL_LEVEL66_READY";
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
            var cabinet = Resources.Load<Texture2D>(CabinetPath);
            var spirit = Resources.Load<Texture2D>(SpiritBoxPath);
            Need(cabinet && spirit, "The approved Cabinet and Spirit Box textures are required.");
            foreach (var piece in board.Pieces.Values.Where(p => p.IsAnchor && (p.family == "cabinet" || p.family == "ghostbox"))) {
                bool isCabinet = piece.family == "cabinet";
                string key = isCabinet ? "cabinetClosed431" : "ghostbox_1";
                var draws = Draws().Where(d => d.key == key && d.alpha > .1f && d.pieceId == piece.id).ToArray();
                Need(draws.Length == 1, "Missing unique approved opening obstacle: " + key);
                var renderer = FindRenderer(draws[0]);
                Need(renderer && renderer.sprite.texture == (isCabinet ? cabinet : spirit), "Wrong opening artwork for " + key);
                if (isCabinet) report.cabinetWorldTexture = renderer.sprite.texture.name;
                else report.spiritBoxWorldTexture = renderer.sprite.texture.name;
            }
            foreach (var piece in board.Pieces.Values.Where(p => p.family == "emerald" && p.IsAnchor)) {
                var rod = EmeraldMesh(piece.id, "emeraldRod417");
                var basis = EmeraldMesh(piece.id, "emeraldBase417");
                Need(rod && basis && rod.sharedMaterial.mainTexture == Resources.Load<Texture2D>(EmeraldRodPath) &&
                     basis.sharedMaterial.mainTexture == Resources.Load<Texture2D>(EmeraldBasePath), "An Emerald lacks its approved rod or base atlas.");
                report.emeraldRodTexture = rod.sharedMaterial.mainTexture.name;
                report.emeraldBaseTexture = basis.sharedMaterial.mainTexture.name;
            }
        }

        static bool UsesArt(Sprite sprite, Sprite approved) => sprite && approved && sprite.texture == approved.texture && sprite.rect == approved.rect;

        // The HUD credits a collected goal at the end of its flight.
        bool GoalFlightsPending() => Field<BoardPresentation>(game, "presentation")
            .GoalFlightsPending(Field<float>(game, "clock"));

        void CheckSettled() {
            var board = game.Model;
            board.Validate();
            Need(board.Level.id == level.id && game.CurrentLevel == 66 && board.Active.Count == level.activeCells.Length &&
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
            int emeralds = board.Goals["emerald"];
            int boxes = board.Pieces.Values.Count(p => p.family == "ghostbox");
            Need(board.Goals["rainlight"] == board.Pieces.Values.Where(p => p.family == "cabinet" && p.IsAnchor)
                     .Sum(p => BoardModel.CabinetLights431(p.color)) &&
                 emeralds == board.Pieces.Values.Count(p => p.family == "emerald" && p.IsAnchor) &&
                 boxes == (board.Goals["ghost"] == 0 ? 0 : level.obstacles.Count(o => o.family == "ghostbox")),
                 "The live Cabinet lights, Emeralds and reusable Spirit Boxes differ from their model goals.");
            Need(Emerald != null && Emerald.VisibleBases == emeralds && Emerald.VisibleQuads == 2 * emeralds && Emerald.VisibleSleeves == 0,
                 "The live continuous Emerald rod/base mesh count differs from the board.");
            Need(EmeraldRoot().GetComponentsInChildren<MeshRenderer>().All(r => r.enabled && r.sharedMaterial && r.sharedMaterial.shader.isSupported),
                 "An Emerald mesh has no supported material.");

            var moves = Field<Text>(Hud, "moves");
            var families = Field<string[]>(Hud, "goalFamilies");
            var counters = Field<List<Text>>(Hud, "goalCounters");
            Need(moves && moves.text == board.Moves.ToString() && families.OrderBy(f => f).SequenceEqual(board.Goals.Keys.OrderBy(f => f)) &&
                 counters.Count == families.Length, "Live HUD and board totals disagree.");
            var emeraldIcon = CheckGoalArt("emerald", Hud.EmeraldGoalIcon);
            report.emeraldGoalTexture = emeraldIcon.sprite.texture.name;
            var corners = new Vector3[4];
            emeraldIcon.rectTransform.GetWorldCorners(corners);
            var lower = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            var upper = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            report.emeraldHudBounds = new[] { Mathf.RoundToInt(lower.x), Screen.height - Mathf.RoundToInt(upper.y),
                Mathf.RoundToInt(upper.x), Screen.height - Mathf.RoundToInt(lower.y) };
            report.rainlightGoalTexture = CheckGoalArt("rainlight", uiAssets.Get("rainlight")).sprite.texture.name;
            report.spiritGoalTexture = CheckGoalArt("ghost", uiAssets.Get("waterSpirit")).sprite.texture.name;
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
                openedCabinetsThisTurn.Clear();
                releasingBoxes.Clear();
                startingRodLengths.Clear();
                foreach (var draw in Draws().Where(d => d.key == "emeraldRod417" && d.alpha > .08f))
                    startingRodLengths[draw.pieceId] = draw.sy;
                foreach (var step in turn.steps) CheckRaw(step);
            } catch (Exception e) { Fail(e.ToString()); }
        }

        void CheckRaw(BoardStep step) {
            var lights = step.collections.Where(c => c.family == "rainlight").ToArray();
            var spirits = step.collections.Where(c => c.family == "ghost").ToArray();
            int lightCredit = Goal(step.before, "rainlight") - Goal(step.after, "rainlight");
            int spiritCredit = Goal(step.before, "ghost") - Goal(step.after, "ghost");
            int emeraldCredit = Goal(step.before, "emerald") - Goal(step.after, "emerald");
            Need(lightCredit == lights.Sum(c => c.amount) && spiritCredit == spirits.Sum(c => c.amount) &&
                 emeraldCredit == step.removed.Count(r => r.piece.family == "emerald" && r.piece.IsAnchor),
                 "Each released light, Spirit or root removal must credit its goal exactly once.");
            report.collectedRainlights += lightCredit;
            report.releasedSpirits += spiritCredit;
            report.clearedEmeralds += emeraldCredit;
            foreach (var spirit in spirits) {
                var source = step.before.pieces.Single(p => p.family == "ghostbox" && p.x == spirit.x && p.y == spirit.y);
                releasingBoxes.Add(source.id);
            }
            var retiredBoxes = step.removed.Where(r => r.piece.family == "ghostbox").ToArray();
            Need(retiredBoxes.Length == 0 || Goal(step.after, "ghost") == 0 && retiredBoxes.All(r => r.cause == "ghost_release"),
                 "A reusable Spirit Box disappeared before the last Spirit.");
            report.retiredSpiritBoxes += retiredBoxes.Length;
            var hits = step.damage.Where(d => d.family == "cabinet").ToArray();
            foreach (var hit in hits) {
                if (hit.beforeHP == 5) {
                    Need(hit.afterHP == 4 && hit.beforeColor == 15 && hit.afterColor == 15, "Opening a cabinet must retain all four colored lamps.");
                    openedCabinetsThisTurn.Add(hit.id);
                    report.openedCabinets++;
                } else {
                    int clearedBit = hit.beforeColor ^ hit.afterColor;
                    Need(hit.afterHP == hit.beforeHP - 1 && (hit.beforeColor & hit.afterColor) == hit.afterColor &&
                         BoardModel.CabinetLights431(clearedBit) == 1 && lights.Any(c => c.x == hit.x && c.y == hit.y &&
                             BoardModel.CabinetBit431(c.color) == clearedBit), "A cabinet can release only its matching colored lamp.");
                }
            }
            int retired = step.removed.Count(r => r.piece.family == "cabinet" && r.piece.IsAnchor);
            Need(retired == hits.Count(hit => hit.afterHP == 0), "A cabinet must retire with its last light.");
            report.retiredCabinets += retired;
            foreach (var hit in step.damage.Where(d => d.family == "emerald")) {
                Need(hit.beforeHP >= 1 && hit.beforeHP <= 9 && hit.afterHP == hit.beforeHP - 1,
                     "An Emerald strike must grind one section and retain its base until the final hit.");
                report.cutEmeraldSections++;
            }
        }

        Transform EmeraldRoot() => Field<Transform>(game, "root").Find("Chapter 2 approved emerald rods and grinding bases");

        MeshRenderer EmeraldMesh(int id, string key) => EmeraldRoot().GetComponentsInChildren<MeshRenderer>()
            .FirstOrDefault(r => r.enabled && r.name == "ID" + id + "/" + key);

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
                foreach (var draw in Draws().Where(d => d.bank == "body" && d.alpha > .08f && !d.uiOverlay)) {
                    if (draw.key == "cabinetFrame431" && openedCabinetsThisTurn.Contains(draw.pieceId))
                        WitnessSprite("openedCabinet", draw, "Obstacle_Cabinet_OpenEmpty");
                    if (draw.key == "cabinetLight431" && draw.pieceId > 0)
                        WitnessSprite("coloredRainlight", draw, "Obstacle_Rainlight_Child");
                    if (draw.key == "ghostbox_open" && releasingBoxes.Contains(draw.pieceId))
                        WitnessSprite("spiritBoxRelease", draw, "SpiritChest_Open");
                    if (draw.key == "emeraldRod417" && startingRodLengths.TryGetValue(draw.pieceId, out float length) &&
                        draw.sy < length - .04f && !report.renderWitnesses.Any(w => w.key == "shortenedEmerald")) {
                        var renderer = EmeraldMesh(draw.pieceId, "emeraldRod417");
                        if (renderer && renderer.sharedMaterial.mainTexture && renderer.sharedMaterial.mainTexture.name == "Rod" &&
                            Math.Abs(renderer.GetComponent<MeshFilter>().sharedMesh.bounds.size.y - draw.sy) < .005f)
                            report.renderWitnesses.Add(new RenderWitness { key = "shortenedEmerald", texture = "Rod", id = draw.pieceId,
                                frame = Time.frameCount, turn = game.Model.Turn, x = draw.x, y = draw.y });
                    }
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
                report.rainlights = b.Goals["rainlight"];
                report.ghosts = b.Goals["ghost"];
                report.emeralds = b.Goals["emerald"];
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
            report.status = "FAIL_LEVEL66_ANDROID";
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
