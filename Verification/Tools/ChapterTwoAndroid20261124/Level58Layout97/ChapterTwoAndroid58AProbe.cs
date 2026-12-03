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
        public const string Revision = "level58-layout97-v1";
        public const string Package = "com.hotr.chaptertwo20261123";
        const string ReportName = "Level58ADevice.json";
        const string CommandName = "Level58ACommand.json";

        public GameplayUIAssets uiAssets;
        public TextAsset checkedRoutes;

        [Serializable] sealed class Command { public string id, command; }
        [Serializable] sealed class ScreenCell {
            public int x, y, px, py, id, hp, color, ownerId, coverHP;
            public string family;
            public bool covered, horizontal, reverse;
        }
        [Serializable] sealed class AuthorMove {
            public string kind, before, after;
            public int fromX, fromY, toX, toY;
        }
        [Serializable] sealed class TurnAudit {
            public int turn, moves, crates, emeralds, floor, coveredFloor, sleeveHits, rodHits, gemFalls, powerActivations, powerObstacleHits;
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
            public int crates, emeralds, floor, coveredFloor, emeraldMembers, sleeves, gemCount, powerCount;
            public int checks, auditedFrames, errors, exceptions, assertions, acceptedActions, rejectedAnimations;
            public int sleeveHits, rodHits, clearedEmeralds, clearedCrates, newFloor, gemFalls, powerActivations, powerObstacleHits;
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
        readonly Dictionary<int, HashSet<int>> pendingCrateStages = new Dictionary<int, HashSet<int>>();
        readonly Dictionary<int, int> pendingRodDamage = new Dictionary<int, int>();
        readonly Dictionary<int, int> pendingSleeveDamage = new Dictionary<int, int>();
        readonly Dictionary<int, List<Motion>> pendingGemFalls = new Dictionary<int, List<Motion>>();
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
            report.sleeveHits = report.rodHits = report.clearedEmeralds = report.clearedCrates = report.newFloor = report.gemFalls = 0;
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
                checkpointSHA256 = CheckpointHash(game.Model), crates = game.Model.Goals["crate"],
                emeralds = game.Model.Goals["emerald"], floor = game.Model.Goals["floor"],
                coveredFloor = game.Model.CoveredFloor.Count, sleeveHits = report.sleeveHits, rodHits = report.rodHits,
                gemFalls = report.gemFalls, powerActivations = report.powerActivations, powerObstacleHits = report.powerObstacleHits
            });
            if (report.acceptedActions < route.actions.Length) {
                Need(game.Model.Status == "Playing", "Replay ended before its final route action.");
                report.status = "WAITING_OS_GESTURE";
                game.ReviewInputBlocked = false;
            } else {
                Need(game.Model.Status == "Won" && game.Model.Goals.Values.All(n => n == 0),
                    "The actual route did not clear all goals.");
                Need(report.clearedCrates == Goal(level, "crate") && report.clearedEmeralds == Goal(level, "emerald") &&
                     report.newFloor == Goal(level, "floor"), "The real route did not account for each goal reduction.");
                foreach (string key in new[] { "crateLayerSprite", "sleeveLayerMesh", "shorteningRodMesh", "rainwaterRevealMesh" })
                    Need(report.renderWitnesses.Any(w => w.key == key), "Missing live transition renderer: " + key);
                if (report.gemFalls > 0)
                    Need(report.renderWitnesses.Any(w => w.key == "fallingGem"), "Missing normal tile motion on a raw gravity leg.");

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
            pendingGemFalls.Clear();
            pendingCrateStages.Clear();
            pendingRodDamage.Clear();
            pendingSleeveDamage.Clear();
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
            foreach (var piece in board.Pieces.Values.Where(p => p.family == "crate")) {
                string key = BoardPresentation.BodyKey(piece);
                var draws = Draws().Where(d => d.pieceId == piece.id && d.key == key && d.alpha > .1f).ToArray();
                Need(draws.Length == 1 && FindRenderer(draws[0]), "An opening crate is missing its current layer sprite.");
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
            var roots = board.Pieces.Values.Where(p => p.family == "emerald" && p.IsAnchor).ToArray();
            int sleeves = roots.Count(p => p.coverHP > 0);
            Need(board.Goals["crate"] == board.Pieces.Values.Count(p => p.family == "crate") &&
                 board.Goals["emerald"] == roots.Length && board.Goals["floor"] + board.CoveredFloor.Count == board.Active.Count,
                 "The world obstacles and covered floor disagree with the goals.");
            Need(Emerald.VisibleBases == roots.Length && Emerald.VisibleSleeves == sleeves &&
                 Emerald.VisibleQuads == 2 * roots.Length + sleeves, "Live emerald component counts differ from the settled board.");
            var meshes = EmeraldMeshes().ToDictionary(m => m.name);
            foreach (var root in roots) {
                int direction = root.reverse ? -1 : 1;
                for (int index = 0; index < root.hp; index++) {
                    var member = board.At(root.x + (root.horizontal ? index * direction : 0),
                                          root.y + (root.horizontal ? 0 : index * direction));
                    Need(member != null && member.family == "emerald" && member.ownerId == root.id &&
                         member.hp == root.hp && member.coverHP == root.coverHP && member.color == root.color,
                         "An emerald member differs from its shared root stage.");
                }
                var rod = meshes[$"ID{root.id}/emeraldRod417"].sharedMesh;
                float length = root.horizontal ? rod.bounds.size.x : rod.bounds.size.y;
                Need(Mathf.Abs(length - (root.hp - .37f)) < .025f, "A settled rod has wrong rendered length.");
            }
            Need(meshes.Count == Emerald.VisibleQuads && meshes.Values.All(HasMesh), "An emerald component lacks valid live geometry or material.");
            Need(Field<HashSet<int>>(Floor, "covered").SetEquals(board.CoveredFloor) &&
                 Floor.ActiveCellCount == board.CoveredFloor.Count && Floor.Mesh.vertexCount == board.CoveredFloor.Count * 4 &&
                 Floor.Mesh.GetIndexCount(0) == board.CoveredFloor.Count * 6,
                 "The live Rainwater surface has the wrong covered cells.");
            var floor = Field<Transform>(game, "root").Find("Connected floor region").GetComponent<MeshFilter>();
            Need(HasMesh(floor), "The Rainwater surface lacks valid live geometry or material.");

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
                pendingGemFalls.Clear();
                pendingCrateStages.Clear();
                pendingRodDamage.Clear();
                pendingSleeveDamage.Clear();
                foreach (var step in turn.steps) CheckRaw(step);
            } catch (Exception e) { Fail(e.ToString()); }
        }

        void CheckRaw(BoardStep step) {
            if (step.kind == "power") {
                report.powerActivations++;
                report.powerObstacleHits += step.damage.Count(d => d.family == "crate" || d.family == "emerald");
            }
            foreach (var hit in step.damage) {
                if (hit.family == "crate" && hit.afterHP > 0 && hit.afterHP < hit.beforeHP) {
                    if (!pendingCrateStages.TryGetValue(hit.id, out var stages)) {
                        stages = new HashSet<int>();
                        pendingCrateStages.Add(hit.id, stages);
                    }
                    stages.Add(hit.afterHP);
                }
                if (hit.family != "emerald") continue;
                if (hit.beforeCoverHP > 0) {
                    Need(hit.afterCoverHP == hit.beforeCoverHP - 1 && hit.afterHP == hit.beforeHP,
                         "A sleeve hit moved the emerald core stage.");
                    if (hit.afterCoverHP > 0 && !pendingSleeveDamage.ContainsKey(hit.id))
                        pendingSleeveDamage.Add(hit.id, hit.beforeCoverHP);
                    report.sleeveHits++;
                } else {
                    Need(hit.afterCoverHP == 0 && hit.afterHP == hit.beforeHP - 1,
                         "An exposed core hit did not reduce the length by one.");
                    if (!pendingRodDamage.ContainsKey(hit.id)) pendingRodDamage.Add(hit.id, hit.beforeHP);
                    report.rodHits++;
                }
            }
            int crates = Goal(step.before, "crate") - Goal(step.after, "crate");
            int emeralds = Goal(step.before, "emerald") - Goal(step.after, "emerald");
            int floor = Goal(step.before, "floor") - Goal(step.after, "floor");
            Need(crates == step.removed.Count(r => r.piece.family == "crate") &&
                 emeralds == step.damage.Count(d => d.family == "emerald" && d.afterHP == 0) && floor >= 0,
                 "A raw step did not conserve removed obstacles and Rainwater coverage.");
            var covered = new HashSet<int>((step.before.coveredFloorCells ?? Array.Empty<Cell>()).Select(c => game.Model.Key(c.x, c.y)));
            foreach (var change in step.floorChanges)
                Need(game.Model.Inside(change.x, change.y) && covered.Add(game.Model.Key(change.x, change.y)),
                     "Rainwater covered a void cell or covered the same cell twice in a step.");
            if (step.floorChanges.Count > 0)
                Need(floor == step.floorChanges.Count &&
                     covered.SetEquals(step.after.coveredFloorCells.Select(c => game.Model.Key(c.x, c.y))),
                     "Raw Rainwater placements and goal credits differ.");
            report.clearedCrates += crates;
            report.clearedEmeralds += emeralds;
            report.newFloor += floor;
            foreach (var motion in step.motion.Where(m => !m.spawned)) {
                var prior = step.before.pieces.FirstOrDefault(p => p.id == motion.id);
                if (prior == null) continue;
                Need(prior.family != "crate" && prior.family != "emerald", "An anchored target moved during resolution.");
                if (prior.family != "gem" || motion.toY >= motion.fromY) continue;
                if (!pendingGemFalls.TryGetValue(motion.id, out var legs)) {
                    legs = new List<Motion>();
                    pendingGemFalls.Add(motion.id, legs);
                }
                legs.Add(motion);
                report.gemFalls++;
            }
        }

        EmeraldColumnVisual417 Emerald => Field<EmeraldColumnVisual417>(game, "emeraldVisual");
        ConnectedFloorSurface407 Floor => Field<ConnectedFloorSurface407>(game, "connectedFloor");
        MeshFilter[] EmeraldMeshes() => Field<GameObject>(Emerald, "root").GetComponentsInChildren<MeshFilter>(false);
        static bool HasMesh(MeshFilter filter) {
            if (!filter || !filter.sharedMesh || filter.sharedMesh.vertexCount < 4 || filter.sharedMesh.GetIndexCount(0) < 6)
                return false;
            var renderer = filter.GetComponent<MeshRenderer>();
            return renderer && renderer.enabled && renderer.sharedMaterial && renderer.sharedMaterial.shader &&
                   renderer.sharedMaterial.shader.isSupported;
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
                foreach (var d in Draws().Where(d => d.bank == "body" && d.alpha > .08f)) {
                    string key = d.key;
                    if (key == "emeraldRod417" && pendingRodDamage.TryGetValue(d.pieceId, out int hp) && d.sy + .42f < hp)
                        WitnessEmerald("shorteningRodMesh", d);
                    if (key == "emeraldSleeve419" && pendingSleeveDamage.TryGetValue(d.pieceId, out int cover) && d.atlas < cover)
                        WitnessEmerald("sleeveLayerMesh", d);
                    bool crateStage = pendingCrateStages.TryGetValue(d.pieceId, out var stages) &&
                        stages.Any(stage => key == "crate_" + stage);
                    bool gemFall = pendingGemFalls.TryGetValue(d.pieceId, out var legs) &&
                        legs.Any(m => d.x >= Math.Min(m.fromX, m.toX) - .02f && d.x <= Math.Max(m.fromX, m.toX) + .02f &&
                                      d.y < m.fromY - .03f && d.y > m.toY + .03f);
                    if (!crateStage && !gemFall) continue;
                    key = crateStage ? "crateLayerSprite" : "fallingGem";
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

        void WitnessEmerald(string key, DrawSprite draw) {
            if (report.renderWitnesses.Any(w => w.key == key)) return;
            var mesh = EmeraldMeshes().FirstOrDefault(m => m.name == $"ID{draw.pieceId}/{draw.key}");
            if (HasMesh(mesh)) WitnessMesh(key, mesh.sharedMesh, draw.x, draw.y, draw.pieceId);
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
                report.crates = b.Goals["crate"];
                report.emeralds = b.Goals["emerald"];
                report.floor = b.Goals["floor"];
                report.coveredFloor = b.CoveredFloor.Count;
                report.emeraldMembers = b.Pieces.Values.Count(p => p.family == "emerald");
                report.sleeves = Emerald.VisibleSleeves;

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
                        id = p?.id ?? 0, hp = p?.hp ?? 0, color = p?.color ?? -1, ownerId = p?.ownerId ?? 0, family = p?.family ?? "", covered = b.CoveredFloor.Contains(b.Key(cell.x, cell.y)),
                        coverHP = p?.coverHP ?? 0, horizontal = p?.horizontal ?? false, reverse = p?.reverse ?? false };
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
