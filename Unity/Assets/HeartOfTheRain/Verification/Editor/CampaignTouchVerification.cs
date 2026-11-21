#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HeartOfTheRain.Verification {
    [InitializeOnLoad]
    public static class CampaignTouchVerification {
        const string Key = "HOTR.CampaignTouchVerification";
        const string GameplayAssetsPath = "Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset";
        const string PreviewAssetsPath = "Assets/HeartOfTheRain/App/PreLevel/PreLevelAssets.asset";
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly MethodInfo ScreenCell = typeof(GameplayScreen).GetMethod("ScreenCell", Hidden);
        static readonly MethodInfo OverControls = typeof(GameplayScreen).GetMethod("OverControls", Hidden);
        static readonly MethodInfo PlayerTap = typeof(GameplayScreen).GetMethod("PlayerTap", Hidden);
        static readonly MethodInfo PlayerSwap = typeof(GameplayScreen).GetMethod("PlayerSwap", Hidden);

        [Serializable] sealed class RouteReport { public Route[] levels; }
        [Serializable] sealed class Route { public int level; public string sha256; public Clear clear; }
        [Serializable] sealed class Clear { public uint seed; public string status; public Move[] path; }
        [Serializable] sealed class Move { public string kind, before, after; public int ax, ay, bx, by; }
        [Serializable] sealed class LevelResult {
            public int level, columns, rows, cells, obstacleAnchors, maskProbes, openingMoves;
            public int turns, freeActions, remaining, objectives, renderedSprites, guideGraphics;
            public string status = "Running", sha256;
            public string[] obstaclePositions, mask, objectiveArtwork;
        }
        [Serializable] sealed class Report {
            public string status = "Running", unity, failure, currentStep;
            public string scope = "All authored routes on the actual Unity GameplayScreen. Screen-to-cell mapping and control bounds are verified before invoking player tap and swap handlers. Guided tools use their actual UI buttons. Animation playback runs at 3x. This isolated scene bypasses OS touch, profile settlement and providers. GPU masks and authored obstacle anchors are checked at every opening, and the live board is checked after every action.";
            public int width, height, levelsCleared, turns, freeActions, mappedActions, maskProbes, obstacleAnchors, objectiveIcons;
            public List<string> errors = new List<string>();
            public List<string> partialTouchBounds = new List<string>();
            public List<string> focusChanges = new List<string>();
            public List<string> resumedPauses = new List<string>();
            public List<string> priorFailures = new List<string>();
            public List<LevelResult> levels = new List<LevelResult>();
        }

        static IEnumerator review;
        static Report report;
        static GameplayScreen game;
        static PreLevelAssets previewAssets;
        static PlayerActionRecord lastAction;
        static int lastFrame;
        static string Destination => Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_CAMPAIGN_TOUCH_OUTPUT"));

        static CampaignTouchVerification() {
            if (!SessionState.GetBool(Key, false)) return;
            report = new Report { unity = Application.unityVersion };
            Application.logMessageReceived += RecordError;
            Application.focusChanged += RecordFocus;
            EditorApplication.update += Tick;
        }

        public static void Run() {
            if (!Application.isBatchMode) throw new InvalidOperationException("Use an isolated batch Unity process.");
            SessionState.SetBool(Key, true);
            SessionState.SetFloat(Key + ".Started", (float)EditorApplication.timeSinceStartup);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetPortraitSize();
            EditorApplication.isPlaying = true;
        }

        static void SetPortraitSize(bool restore = false) {
            var assembly = typeof(Editor).Assembly;
            var sizes = assembly.GetType("UnityEditor.GameViewSizes");
            var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizes).GetProperty("instance").GetValue(null);
            var groupType = assembly.GetType("UnityEditor.GameViewSizeGroupType");
            var group = sizes.GetMethod("GetGroup").Invoke(singleton, new[] { Enum.Parse(groupType,
                EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android ? "Android" : "Standalone") });
            var view = EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));
            var selected = view.GetType().GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            const string name = "Golden Heart campaign audit";
            var descriptions = (string[])group.GetType().GetMethod("GetDisplayTexts").Invoke(group, null);
            int index = Array.FindIndex(descriptions, label => label.StartsWith(name, StringComparison.Ordinal));
            if (restore) {
                int prior = SessionState.GetInt(Key + ".PortraitSelection", 0);
                if (index >= 0) group.GetType().GetMethod("RemoveCustomSize").Invoke(group, new object[] { index });
                selected.SetValue(view, Mathf.Clamp(prior, 0, descriptions.Length - (index < 0 ? 1 : 2)));
                return;
            }
            int selection = (int)selected.GetValue(view);
            SessionState.SetInt(Key + ".PortraitSelection", selection == index ? 0 : selection < index || index < 0 ? selection : selection - 1);
            if (index < 0) {
                index = descriptions.Length;
                var size = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"),
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new object[] {
                        Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), 720, 1600, name
                    }, null);
                group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
            }
            selected.SetValue(view, index);
        }

        static void RecordError(string message, string stack, LogType kind) {
            if (kind == LogType.Error || kind == LogType.Assert || kind == LogType.Exception)
                report.errors.Add(message + "\n" + stack);
        }

        static void RecordFocus(bool focused) => report.focusChanges.Add($"{report.currentStep} focus={focused} frame={Time.frameCount}.");

        static void ResumeBackgroundPause() {
            if (!game || !game.InitializationComplete || !Field<bool>(game, "pause")) return;
            var hud = game.GetComponent<GameplayHUD>();
            var modal = Field<RectTransform>(hud, "modal");
            if (!modal || !modal.GetComponentsInChildren<Text>().Any(text => text.text == GameLocale.T("Take a breath"))) return;
            var resume = modal.GetComponentsInChildren<Button>().FirstOrDefault(button => button.GetComponentsInChildren<Text>()
                .Any(text => text.text == GameLocale.T("Resume")));
            Require(resume, "The standalone focus pause dialog has no Resume button.");
            report.resumedPauses.Add($"{report.currentStep} frame={Time.frameCount} focused={Application.isFocused} board={game.Model.Status} turn={game.Model.Turn}.");
            Click(resume);
        }

        static void Tick() {
            try {
                Require(EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + ".Started", 0) < 1500,
                    "Campaign timeout at " + report.currentStep);
                if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
                if (report.errors.Count > 0) throw new InvalidOperationException("A logged runtime error interrupted the campaign.");
                EditorApplication.QueuePlayerLoopUpdate();
                if (Time.frameCount == lastFrame) return;
                lastFrame = Time.frameCount;
                ResumeBackgroundPause();
                if (review == null) review = Flatten(Play());
                if (!review.MoveNext()) Finish(true);
            } catch (Exception error) {
                report.failure = error.ToString();
                Finish(false);
            }
        }

        static void Save() {
            Directory.CreateDirectory(Destination);
            File.WriteAllText(Path.Combine(Destination, "CampaignTouch.json"), JsonUtility.ToJson(report, true));
        }

        static void Finish(bool success) {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= RecordError;
            Application.focusChanged -= RecordFocus;
            SessionState.SetBool(Key, false);
            report.status = success ? "PASS_UNITY_CAMPAIGN_TOUCH" : "FAIL_UNITY_CAMPAIGN_TOUCH";
            Save();
            SetPortraitSize(restore: true);
            EditorApplication.Exit(success ? 0 : 1);
        }

        static IEnumerator Flatten(IEnumerator root) {
            var stack = new Stack<IEnumerator>();
            stack.Push(root);
            while (stack.Count > 0) {
                var current = stack.Peek();
                if (!current.MoveNext()) stack.Pop();
                else if (current.Current is IEnumerator nested) stack.Push(nested);
                else yield return null;
            }
        }

        static void Require(bool valid, string reason) {
            if (!valid) throw new InvalidOperationException(reason);
        }

        static T Field<T>(object owner, string name) =>
            (T)owner.GetType().GetField(name, Hidden).GetValue(owner);

        static IEnumerator Await(Func<bool> condition, string description, float timeout = 30) {
            report.currentStep = description;
            float until = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < until) yield return null;
            if (condition()) yield break;
            var hud = game ? game.GetComponent<GameplayHUD>() : null;
            string action = lastAction == null ? "none" : $"{lastAction.kind} accepted={lastAction.accepted} reason={lastAction.reason}";
            string board = game && game.Model != null ? $"{game.Model.Status} turn={game.Model.Turn} moves={game.Model.Moves} " +
                $"busy={game.Busy} paused={Field<bool>(game, "pause")} hudBlocking={hud.IsBlocking} " +
                $"playback={game.VerificationPlaybackKind} age={game.VerificationPlaybackAge} timeScale={Time.timeScale}" : "missing";
            throw new InvalidOperationException($"{description} timed out. Board {board}. Focused={Application.isFocused}. Last action {action}.");
        }

        static Vector2 CellCenter(float x, float y) {
            var level = game.Model.Level;
            var position = new Vector3(x - (level.columns - 1) * .5f, y - (level.rows - 1) * .5f);
            var world = Field<Transform>(game, "root").TransformPoint(position);
            return Field<Camera>(game, "view").WorldToScreenPoint(world);
        }

        static void InspectMask(LevelResult row, BoardModel board) {
            const int cellSize = 64, border = 15;
            var root = Field<Transform>(game, "root");
            var mask = root.Find("Active-cell mask").GetComponent<SpriteMask>();
            var surface = root.Find("Board surface").GetComponent<SpriteRenderer>();
            var authored = Field<ActiveBoardVisual281>(game, "activeBoardVisual");
            Require(authored != null && mask.sprite == authored.Mask && surface.sprite == authored.Surface,
                "The rendered board is using the wrong mask or tray.");
            var texture = mask.sprite.texture;
            Require(texture.width == board.Level.columns * cellSize + 2 * border &&
                texture.height == board.Level.rows * cellSize + 2 * border && mask.sprite.pixelsPerUnit == cellSize,
                "The board's rendered mask dimensions differ from the authored size.");
            var pixels = ReadPixels(texture);
            int[] offsets = { 1, cellSize / 2, cellSize - 2 };
            for (int y = 0; y < board.Level.rows; y++) for (int x = 0; x < board.Level.columns; x++) {
                bool playable = board.Inside(x, y);
                foreach (int dy in offsets) foreach (int dx in offsets) {
                    int pixel = (border + y * cellSize + dy) * texture.width + border + x * cellSize + dx;
                    Require((pixels[pixel].a > 127) == playable, $"Mask mismatch at ({x}, {y}).");
                    row.maskProbes++;
                }
                if (playable) Require(Screen.safeArea.Contains(CellCenter(x, y)), $"Cell ({x}, {y}) is outside the safe area.");
                var mappedCell = (Cell)ScreenCell.Invoke(game, new object[] { CellCenter(x, y) });
                Require(playable ? mappedCell?.x == x && mappedCell?.y == y : mappedCell == null,
                    $"Rendered cell ({x}, {y}) differs from the input map.");
            }
        }

        static Color32[] ReadPixels(Texture2D texture) {
            var target = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            var readable = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
            try {
                Graphics.Blit(texture, target);
                RenderTexture.active = target;
                readable.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
                return readable.GetPixels32();
            } finally {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(readable);
            }
        }

        static void InspectOpening(LevelData expected, LevelResult row, BoardModel board) {
            board.ValidateCampaignOpening();
            Require(board.Level.globalLevel == expected.globalLevel && board.Level.columns == expected.columns &&
                board.Level.rows == expected.rows && board.Moves == expected.movesProposal && board.Turn == 0,
                "The starting board or move budget differs from the authored asset.");
            Require(board.Active.SetEquals(expected.activeCells.Select(c => board.Key(c.x, c.y))),
                "The live active cells differ from the authored mask.");
            var obstacles = expected.obstacles ?? Array.Empty<ObstacleCell>();
            var anchors = board.Pieces.Values.Where(p => p.IsAnchor && p.family != "gem" && p.family != "power");
            string Placement(Cell cell, string family) => $"{family}:{cell.x},{cell.y}";
            row.obstaclePositions = anchors.Select(p => Placement(p, p.family)).OrderBy(s => s).ToArray();
            Require(row.obstaclePositions.SequenceEqual(obstacles.Select(o => Placement(o, o.family)).OrderBy(s => s)),
                "The live obstacle anchor positions differ from the authored layout.");
            row.obstacleAnchors = row.obstaclePositions.Length;
            row.mask = Enumerable.Range(0, expected.rows).Reverse().Select(y =>
                new string(Enumerable.Range(0, expected.columns).Select(x => board.Inside(x, y) ? '#' : '.').ToArray())).ToArray();
            var hud = game.GetComponent<GameplayHUD>();
            var counters = Field<List<Text>>(hud, "goalCounters");
            var families = Field<string[]>(hud, "goalFamilies");
            var objects = Field<List<GameObject>>(hud, "goalObjects");
            Require(counters.Count == expected.goals.Length && families.Length == counters.Count && objects.Count == counters.Count,
                "The rendered objective slots differ from the authored goals.");
            var owned = new List<Object>();
            row.objectiveArtwork = new string[families.Length];
            try {
                for (int i = 0; i < families.Length; i++) {
                    var art = objects[i].transform.Find("Objective artwork slot")?.GetComponentInChildren<Image>();
                    string family = families[i];
                    Require(art && art.sprite && board.Goals.TryGetValue(family, out int count) &&
                        counters[i].text == count.ToString(), "Objective icon or count is missing: " + family);
                    var preview = previewAssets.GoalSprite(expected, family, owned);
                    var actual = art.sprite;
                    Require(preview && preview.rect == actual.rect, "Start panel and gameplay icon bounds differ: " + family);
                    bool same = preview.texture == actual.texture || family == "floor" && preview.name == actual.name &&
                        ReadPixels(preview.texture).SequenceEqual(ReadPixels(actual.texture));
                    Require(same, "Start panel and gameplay show different artwork: " + family);
                    row.objectiveArtwork[i] = family + ":" + actual.name;
                }
            } finally {
                foreach (var resource in owned) Object.Destroy(resource);
            }
            row.objectives = counters.Count;
            row.renderedSprites = game.ActiveSpriteCount;
            Require(row.renderedSprites > 0 && string.IsNullOrEmpty(game.StartingPowerError), "The opening did not render.");
            InspectMask(row, board);
        }

        static Cell InputCell(int x, int y) {
            var point = CellCenter(x, y);
            Cell AtPlayablePoint(Vector2 candidate) {
                if ((bool)OverControls.Invoke(game, new object[] { candidate })) return null;
                var cell = (Cell)ScreenCell.Invoke(game, new object[] { candidate });
                return cell?.x == x && cell?.y == y ? cell : null;
            }
            var center = AtPlayablePoint(point);
            if (center != null) return center;

            var camera = Field<Camera>(game, "view");
            var root = Field<Transform>(game, "root");
            var hud = game.GetComponent<GameplayHUD>();
            string obstruction = $"{report.currentStep} cell ({x},{y}) point={point} safe={Screen.safeArea} " +
                $"camera={camera.rect} root={root.localPosition} hudBlocking={hud.IsBlocking} " +
                $"playback={game.VerificationPlaybackKind} frame={Time.frameCount}.";
            float[] offsets = { -.4f, 0, .4f };
            foreach (float dy in offsets) foreach (float dx in offsets) {
                var inset = CellCenter(x + dx, y + dy);
                var cell = AtPlayablePoint(inset);
                if (cell == null) continue;
                report.partialTouchBounds.Add(obstruction + $" Reachable inset={inset}.");
                return cell;
            }
            throw new InvalidOperationException(obstruction + " No sampled point in the cell was reachable.");
        }

        static void Click(Button button) {
            Require(button && button.gameObject.activeInHierarchy && button.IsInteractable(), "A guided tool button is unavailable.");
            var point = RectTransformUtility.WorldToScreenPoint(null, button.transform.position);
            var press = new PointerEventData(EventSystem.current) {
                button = PointerEventData.InputButton.Left, position = point, pressPosition = point
            };
            ExecuteEvents.Execute(button.gameObject, press, ExecuteEvents.pointerClickHandler);
        }

        static IEnumerator Play() {
            report.currentStep = "Starting the portrait Play Mode scene";
            yield return Await(() => Screen.width == 720 && Screen.height == 1600, report.currentStep);
            report.width = Screen.width;
            report.height = Screen.height;
            var source = Environment.GetEnvironmentVariable("HOTR_CAMPAIGN_TOUCH_ROUTES");
            var recorded = JsonUtility.FromJson<RouteReport>(File.ReadAllText(source)).levels;
            var ui = AssetDatabase.LoadAssetAtPath<GameplayUIAssets>(GameplayAssetsPath);
            previewAssets = AssetDatabase.LoadAssetAtPath<PreLevelAssets>(PreviewAssetsPath);
            Require(ui && previewAssets && previewAssets.gameplay == ui && ui.boards && ui.boards.levels.Length == 50 && recorded.Length == 50,
                "Expected the linked start panel, all 50 authored levels and verified routes.");
            int start = 1;
            if (int.TryParse(Environment.GetEnvironmentVariable("HOTR_CAMPAIGN_TOUCH_START"), out int requestedStart)) start = requestedStart;
            Require(start >= 1 && start <= recorded.Length, "Invalid resume level.");
            if (start > 1) {
                var previous = JsonUtility.FromJson<Report>(File.ReadAllText(Path.Combine(Destination, "CampaignTouch.json")));
                Require(previous.levelsCleared >= start - 1 && previous.levels.Take(start - 1)
                    .Select((row, i) => row.status == "Won" && row.sha256 == recorded[i].sha256).All(passed => passed),
                    "Resume requires a verified and matching successful prefix.");
                report = previous;
                report.priorFailures ??= new List<string>();
                if (!string.IsNullOrEmpty(report.failure)) {
                    report.priorFailures.Add(report.currentStep + ": " + report.failure);
                    report.priorFailures.AddRange(report.errors);
                }
                report.errors.Clear();
                report.levels.RemoveRange(start - 1, report.levels.Count - (start - 1));
                report.levelsCleared = report.levels.Count;
                report.turns = report.levels.Sum(row => row.turns);
                report.freeActions = report.levels.Sum(row => row.freeActions);
                report.maskProbes = report.levels.Sum(row => row.maskProbes);
                report.obstacleAnchors = report.levels.Sum(row => row.obstacleAnchors);
                report.objectiveIcons = report.levels.Sum(row => row.objectives);
                report.status = "Running";
                report.failure = null;
                report.mappedActions = recorded.Take(start - 1).Sum(row => row.clear.path.Count(action => action.kind != "atlas"));
                report.partialTouchBounds ??= new List<string>();
                report.focusChanges ??= new List<string>();
                report.resumedPauses ??= new List<string>();
            }
            game = new GameObject("Campaign playthrough").AddComponent<GameplayScreen>();
            Application.runInBackground = true;
            game.uiAssets = ui;
            game.initialLevel = start;
            game.initialSeed = recorded[start - 1].clear.seed;
            game.showLevelIntro = false;
            game.HintsEnabled = false;
            game.DeferTerminalPresentation = true;
            game.ReviewInputBlocked = true;
            game.playbackSpeed = 3;
            game.PlayerActionCompleted += action => lastAction = action;
            for (int index = start - 1; index < recorded.Length; index++) {
                var route = recorded[index];
                var text = ui.boards.levels[index].text;
                var expected = JsonUtility.FromJson<LevelData>(text);
                int level = index + 1;
                Require(route.level == level && route.clear.status == "Won" && route.clear.path.Length > 0 &&
                    route.sha256 == HeartOfTheRain.App.Profile.ProfileJson.Hash(text), "Verified route provenance differs at level " + level);
                Require(route.clear.seed == (uint)expected.tileSeed, "Expected an authored-seed route.");
                var row = new LevelResult { level = level, columns = expected.columns, rows = expected.rows,
                    cells = expected.activeCells.Length, openingMoves = expected.movesProposal, sha256 = route.sha256 };
                report.levels.Add(row);
                if (index >= start) game.Load(index, route.clear.seed, "campaign-touch-verification");
                yield return Await(() => game.InitializationComplete && !game.Busy, $"Level {level} opening");
                yield return null;
                var board = game.Model;
                var hud = game.GetComponent<GameplayHUD>();
                InspectOpening(expected, row, board);
                game.ReviewInputBlocked = false;
                yield return null;
                var guides = hud.GetComponentsInChildren<MaskableGraphic>().Where(graphic => graphic is RamSpotlight425 ||
                    graphic is RamTutorialCard425 || graphic is HammerFrame418).ToArray();
                Require(guides.All(graphic => graphic.GetComponent<CanvasRenderer>()), "A visible tutorial graphic lacks its rendering component.");
                row.guideGraphics = guides.Length;
                for (int indexInRoute = 0; indexInRoute < route.clear.path.Length; indexInRoute++) {
                    var action = route.clear.path[indexInRoute];
                    string step = $"Level {level} action {indexInRoute + 1} ({action.kind})";
                    yield return Await(() => game.CanAct && !game.Busy, step + " readiness");
                    int movesBefore = board.Moves, turnBefore = board.Turn;
                    bool free = board.OpeningHammerPending || board.OpeningRamPending || board.OpeningAxePending || board.OpeningAtlasPending;
                    if (!string.IsNullOrEmpty(action.before)) Require(action.before == CampaignReplayRules.Fingerprint(board), step + " starts from a different state.");
                    report.currentStep = step + " input";
                    lastAction = null;
                    var toolButtons = Field<Button[]>(hud, "boosterButtons");
                    if (board.GuidedOpeningRamPending) {
                        Click(toolButtons[2]);
                        Require(hud.OpeningRamExplanationSeen425, step + " did not open the Ram explanation.");
                        Click(toolButtons[2]);
                        yield return Await(() => hud.OpeningRamTargetReady425, step + " Ram aim");
                    }
                    if (board.GuidedOpeningAxePending) {
                        Click(toolButtons[1]);
                        Require(hud.OpeningAxeExplanationSeen432, step + " did not open the Axe explanation.");
                        Click(toolButtons[1]);
                        yield return Await(() => hud.OpeningAxeTargetReady432, step + " Axe aim");
                    }
                    if (action.kind == "atlas") {
                        Click(toolButtons[3]);
                        yield return Await(() => hud.OpeningAtlasExplanationSeen441, step + " Atlas explanation");
                        yield return null;
                        Click(Field<RectTransform>(hud, "atlasConfirm441").GetComponent<Button>());
                    } else {
                        Require(action.kind == "tap" || action.kind == "swap", step + " has an unsupported route action.");
                        Cell from = InputCell(action.ax, action.ay);
                        if (action.kind == "swap") {
                            Cell to = InputCell(action.bx, action.by);
                            PlayerSwap.Invoke(game, new object[] { from.x, from.y, to.x, to.y });
                        } else PlayerTap.Invoke(game, new object[] { from.x, from.y });
                        Require(lastAction != null && lastAction.accepted, step + " was not accepted: " + lastAction?.reason);
                        report.mappedActions++;
                    }
                    bool FreeActionComplete() => !board.OpeningHammerPending && !board.OpeningRamPending && !board.OpeningAxePending && !board.OpeningAtlasPending;
                    yield return Await(() => !game.Busy && (free ? FreeActionComplete() : board.Turn == turnBefore + 1), step + " settlement");
                    Require(board.Moves == movesBefore - (free ? 0 : 1) && board.Turn == turnBefore + (free ? 0 : 1),
                        step + " charged the wrong number of moves.");
                    if (!string.IsNullOrEmpty(action.after)) Require(action.after == CampaignReplayRules.Fingerprint(board), step + " settled to a different state.");
                    board.Validate();
                    Require(board.Pieces.Keys.All(board.Active.Contains) && board.CoveredFloor.IsSubsetOf(board.Active),
                        step + " left pieces outside the board.");
                    if (free) row.freeActions++; else row.turns++;
                }
                Require(board.Status == "Won" && board.Goals.Values.All(value => value == 0), $"Level {level} did not clear all objectives.");
                game.ReviewInputBlocked = true;
                row.status = board.Status;
                row.remaining = board.Moves;
                report.levelsCleared++;
                report.turns += row.turns;
                report.freeActions += row.freeActions;
                report.maskProbes += row.maskProbes;
                report.obstacleAnchors += row.obstacleAnchors;
                report.objectiveIcons += row.objectives;
                Save();
            }
        }
    }
}
#endif
