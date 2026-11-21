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
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    [InitializeOnLoad]
    public static class ObstacleIntroductionDesignVerification
    {
        const string Key = "HOTR.ObstacleIntroductionDesignVerification";
        const string UiAsset = "Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset";
        const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        static readonly Vector2Int[] Sizes = { new Vector2Int(393, 852), new Vector2Int(320, 568) };
        static readonly string[] Elements = {
            "Obstacle intro arch", "Obstacle intro artwork", "Obstacle intro copy",
            "Obstacle intro title", "Obstacle intro instructions", "Obstacle intro countdown"
        };

        [Serializable]
        sealed class CardResult
        {
            public int level, width, height;
            public string family, locale, screenshot;
            public double minimumVisibleSeconds, observedVisibleSeconds;
            public bool pausedClock, countdownAdvanced;
            public Rect opaqueArtworkScreenBounds;
            public int opaqueSamples, samplesOutsideEnamel;
        }

        [Serializable]
        sealed class Report
        {
            public string status, unity, error;
            public string scope = "Actual Unity GameplayScreen with authored boards and HUD. The foreground is controlled in the Editor. No Android or saved-profile coverage.";
            public int checks, localeCases;
            public List<CardResult> cards = new List<CardResult>();
        }

        sealed class Example
        {
            public int level, locale, size;
            public string family;
        }

        static string Output => Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_OBSTACLE_INTRO_DESIGN_OUTPUT")
            ?? "../Verification/Evidence/ObstacleIntroDesign/Unity");

        static Report report;
        static IEnumerator verify;
        static int lastFrame = -1;
        static int originalLocale;
        static double deadline;
        static GameplayScreen game;

        static ObstacleIntroductionDesignVerification()
        {
            if (!SessionState.GetBool(Key, false)) return;
            report = new Report { unity = Application.unityVersion };
            originalLocale = SessionState.GetInt(Key + ".locale", GameLocale.Current);
            deadline = EditorApplication.timeSinceStartup + 100;
            EditorApplication.update += Tick;
        }

        public static void Run() => Start(false);

        public static void RunNarrowLocaleSweep() => Start(true);

        static void Start(bool localeSweep)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Directory.CreateDirectory(Output);
            var group = ResolutionGroup();
            var editor = typeof(Editor).Assembly;
            var sizeType = editor.GetType("UnityEditor.GameViewSize");
            var kind = Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
            var start = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
            SessionState.SetInt(Key + ".start", start);
            SessionState.SetInt(Key + ".previous", (int)SelectedSize().GetValue(View()));
            SessionState.SetInt(Key + ".locale", GameLocale.Current);
            foreach (var size in Sizes)
            {
                var value = Activator.CreateInstance(sizeType, Instance, null,
                    new object[] { kind, size.x, size.y, "Golden Heart obstacle introduction" }, null);
                group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { value });
            }

            SetSize(localeSweep ? 1 : 0);
            SessionState.SetBool(Key + ".sweep", localeSweep);
            SessionState.SetBool(Key, true);
            EditorApplication.isPlaying = true;
        }

        static object ResolutionGroup()
        {
            var editor = typeof(Editor).Assembly;
            var sizesType = editor.GetType("UnityEditor.GameViewSizes");
            var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var sizes = singleton.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            var groupType = editor.GetType("UnityEditor.GameViewSizeGroupType");
            var group = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android ? "Android" : "Standalone";
            return sizesType.GetMethod("GetGroup").Invoke(sizes, new[] { Enum.Parse(groupType, group) });
        }

        static EditorWindow View() => EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));

        static PropertyInfo SelectedSize() => View().GetType().GetProperty("selectedSizeIndex", Instance);

        static void SetSize(int index)
        {
            var view = View();
            SelectedSize().SetValue(view, SessionState.GetInt(Key + ".start", 0) + index);
            view.Repaint();
        }

        static void Check(bool condition, string message)
        {
            report.checks++;
            if (!condition) throw new InvalidOperationException(message);
        }

        static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > deadline)
                    throw new TimeoutException("Obstacle introduction verification did not finish.");
                if (!EditorApplication.isPlaying || Time.frameCount == lastFrame) return;
                lastFrame = Time.frameCount;
                verify ??= SessionState.GetBool(Key + ".sweep", false) ? VerifyNarrowLocales() : Verify();
                if (!verify.MoveNext()) Finish(null);
            }
            catch (Exception error)
            {
                Finish(error);
            }
        }

        static IEnumerator Verify()
        {
            var assets = AssetDatabase.LoadAssetAtPath<GameplayUIAssets>(UiAsset);
            Check(assets && assets.boards, "The shipping GameplayUIAssets binding is required.");
            var cards = assets.boards.levels.Select(entry => JsonUtility.FromJson<LevelData>(entry.text))
                .SelectMany(level => ObstacleIntroductionRules.Plan(level, level.globalLevel - 1, false, false)
                    .SelectMany(card => Enumerable.Range(0, GameLocale.Codes.Length)
                        .Select(locale => new { level = level.globalLevel, card, locale })))
                .ToArray();
            Check(cards.Length != 0, "Current levels produced no introductions.");
            var longest = cards.OrderByDescending(item => item.card.Instruction(item.locale).Length).First();
            var examples = new[]
            {
                new Example { level = 16, family = "ghostbox", locale = 4 },
                new Example { level = 30, family = "laser", locale = 0 },
                new Example { level = 41, family = "egg", locale = 4 },
                new Example { level = longest.level, family = longest.card.Family, locale = longest.locale, size = 1 },
                new Example { level = 13, family = "emeraldSleeve", locale = 4 }
            };

            foreach (var example in examples)
            {
                SetSize(example.size);
                var size = Sizes[example.size];
                while (Screen.width != size.x || Screen.height != size.y) yield return null;
                GameLocale.Select(example.locale);

                game = new GameObject("Isolated obstacle introduction board").AddComponent<GameplayScreen>();
                game.uiAssets = assets;
                game.initialLevel = example.level;
                game.showLevelIntro = false;
                game.HintsEnabled = false;
                game.ReviewInputBlocked = true;
                while (!game.Ready || !game.InitializationComplete || game.Busy) yield return null;
                var hud = game.GetComponent<GameplayHUD>();
                hud.VerificationObstacleForeground = true;

                var card = ObstacleIntroductionRules.Plan(game.Model.Level, example.level - 1, false, false)
                    .Single(item => item.Family == example.family);
                var expectedSprite = game.ObstacleIntroductionSprite(card.ArtKey);
                Check(expectedSprite, "The authored obstacle sprite is missing for " + card.Family);
                int oldTurn = game.Model.Turn;
                int oldMoves = game.Model.Moves;
                int closed = 0;
                game.ReviewInputBlocked = false;
                hud.ShowObstacleIntroduction(card, () => closed++, expectedSprite);
                yield return null;
                while (hud.ObstacleIntroductionFullyVisibleSeconds < .10 && closed == 0) yield return null;
                Check(hud.ObstacleIntroductionVisible && hud.IsBlocking && !game.CanAct,
                    "The introduction must block ordinary board input throughout the reading window.");

                Canvas.ForceUpdateCanvases();
                var dialog = Element(hud.transform, "Dialog");
                Check(dialog.parent.GetComponent<Image>().raycastTarget, "The full modal shield must intercept taps.");
                Check(!dialog.GetComponentsInChildren<Button>().Any(), "No button should bypass the introduction clock.");
                foreach (string name in Elements)
                    Check(InSafeArea(Element(dialog, name)), name + " extends outside the portrait safe area.");
                Check(InSafeArea(dialog), "The dialog extends outside the portrait safe area.");

                var arch = Element(dialog, Elements[0]).GetComponent<Image>();
                Check(arch && arch.sprite && arch.sprite.name.Contains("MuromDisplayArch"),
                    "The carved arch from the approved concept must be drawn by the live HUD.");
                var artwork = Element(dialog, Elements[1]).GetComponent<Image>();
                Check(artwork && artwork.sprite == expectedSprite && artwork.preserveAspect,
                    "The introduction must show the current board sprite without distortion.");
                bool fittedToNiche = card.Family != "laser" && card.Family != "egg" && card.Family != "ghostbox";
                if (fittedToNiche)
                    Check(artwork.rectTransform.rect.width <= 268.01f && artwork.rectTransform.rect.height <= 204.01f,
                        "General obstacle artwork must fit the 268 × 204 display cap.");

                var countdown = Element(dialog, Elements[5]).GetComponentsInChildren<Image>()
                    .FirstOrDefault(image => image.type == Image.Type.Filled);
                float startingFill = countdown ? countdown.fillAmount : 0;
                string screenshot = $"{example.level:00}_{card.Family}_{GameLocale.Codes[example.locale]}_{size.x}x{size.y}.png";
                var screenshotPath = Path.Combine(Output, screenshot);
                var previousWrite = File.Exists(screenshotPath) ? File.GetLastWriteTimeUtc(screenshotPath) : DateTime.MinValue;
                ScreenCapture.CaptureScreenshot(screenshotPath);
                yield return null;
                CheckText(Element(dialog, Elements[3]), card.Title(example.locale));
                var body = Element(dialog, Elements[4]);
                CheckText(body, card.Instruction(example.locale));
                CheckBodyAboveRail(body, Element(dialog, Elements[5]));
                var (artBounds, opaqueSamples, outside) = InspectArtwork(artwork, arch);
                Check(opaqueSamples > 100 && InSafeArea(artBounds),
                    "Opaque artwork must be rendered and remain inside the portrait safe area.");
                if (fittedToNiche)
                    Check(outside <= opaqueSamples * .02f,
                        $"{outside} of {opaqueSamples} opaque samples for {card.Family} cross the enamel niche.");

                hud.VerificationObstacleForeground = false;
                yield return null;
                yield return null;
                double held = hud.ObstacleIntroductionFullyVisibleSeconds;
                double until = Time.realtimeSinceStartupAsDouble + .20;
                while (Time.realtimeSinceStartupAsDouble < until) yield return null;
                Check(closed == 0 && Math.Abs(hud.ObstacleIntroductionFullyVisibleSeconds - held) < .012,
                    "The actual HUD reading clock must pause while backgrounded.");
                hud.VerificationObstacleForeground = true;
                while (hud.ObstacleIntroductionFullyVisibleSeconds < held + .18 && closed == 0) yield return null;
                bool countdownAdvanced = countdown && countdown.fillAmount < startingFill - .01f;
                if (countdown) Check(countdownAdvanced, "The countdown rail must follow the visible reading clock.");

                double end = Time.realtimeSinceStartupAsDouble + card.ReadSeconds + 2;
                while (closed == 0 && Time.realtimeSinceStartupAsDouble < end) yield return null;
                Check(closed == 1 && !hud.ObstacleIntroductionVisible && !hud.IsBlocking &&
                      hud.LastObstacleIntroductionFamily == card.Family &&
                      hud.LastObstacleIntroductionVisibleSeconds >= card.ReadSeconds,
                    "The pre-start callback may run only once after the full foreground reading time.");
                yield return null;
                Check(closed == 1 && game.Model.Turn == oldTurn && game.Model.Moves == oldMoves,
                    "The introduction cannot spend a move or emit a second completion.");
                Check(File.Exists(screenshotPath) && File.GetLastWriteTimeUtc(screenshotPath) > previousWrite &&
                      new FileInfo(screenshotPath).Length > 0, "The native screenshot was not written.");

                report.cards.Add(new CardResult
                {
                    level = example.level, family = card.Family, locale = GameLocale.Codes[example.locale],
                    width = size.x, height = size.y, screenshot = screenshot,
                    minimumVisibleSeconds = card.ReadSeconds,
                    observedVisibleSeconds = hud.LastObstacleIntroductionVisibleSeconds,
                    pausedClock = true, countdownAdvanced = countdownAdvanced,
                    opaqueArtworkScreenBounds = artBounds, opaqueSamples = opaqueSamples, samplesOutsideEnamel = outside
                });
                UnityEngine.Object.Destroy(game.gameObject);
                game = null;
                yield return null;
            }
        }

        static IEnumerator VerifyNarrowLocales()
        {
            report.scope = "Current authored introduction cards at 320 × 568 in all five app locales. Actual GameplayHUD text boxes and font rendering use one isolated board. No timed dwell or phone lifecycle assertions.";
            var assets = AssetDatabase.LoadAssetAtPath<GameplayUIAssets>(UiAsset);
            Check(assets && assets.boards, "The shipping GameplayUIAssets binding is required.");
            var size = Sizes[1];
            while (Screen.width != size.x || Screen.height != size.y) yield return null;

            game = new GameObject("Isolated obstacle introduction locale sweep").AddComponent<GameplayScreen>();
            game.uiAssets = assets;
            game.initialLevel = 13;
            game.showLevelIntro = false;
            game.HintsEnabled = false;
            game.ReviewInputBlocked = true;
            while (!game.Ready || !game.InitializationComplete || game.Busy) yield return null;
            var hud = game.GetComponent<GameplayHUD>();
            hud.VerificationObstacleForeground = false;
            var sprite = game.ObstacleIntroductionSprite("emeraldSleeve419");
            Check(sprite, "The shared locale fixture sprite is missing.");
            var plans = assets.boards.levels.Select(asset => JsonUtility.FromJson<LevelData>(asset.text))
                .SelectMany(level => ObstacleIntroductionRules.Plan(level, level.globalLevel - 1, false, false)
                    .Select(card => new { level = level.globalLevel, card }))
                .ToArray();
            Check(plans.Length > 0, "No active authored cards were found.");
            var startMoves = game.Model.Moves;
            var startTurn = game.Model.Turn;
            foreach (var plan in plans)
            for (int locale = 0; locale < GameLocale.Codes.Length; locale++)
            {
                GameLocale.Select(locale);
                hud.ShowObstacleIntroduction(plan.card, null, sprite);
                yield return null;
                Canvas.ForceUpdateCanvases();
                Exception failure = null;
                try
                {
                    var dialog = Element(hud.transform, "Dialog");
                    var title = Element(dialog, Elements[3]);
                    var body = Element(dialog, Elements[4]);
                    Check(InSafeArea(title) && InSafeArea(body), "Localized text leaves the safe area.");
                    CheckText(title, plan.card.Title(locale));
                    CheckText(body, plan.card.Instruction(locale));
                    CheckBodyAboveRail(body, Element(dialog, Elements[5]));
                }
                catch (Exception error)
                {
                    failure = error;
                }
                if (failure != null)
                {
                    string label = $"{plan.level:00}_{plan.card.Family}_{GameLocale.Codes[locale]}";
                    ScreenCapture.CaptureScreenshot(Path.Combine(Output, label + "_failure.png"));
                    yield return null;
                    throw new InvalidOperationException("Narrow locale fixture " + label, failure);
                }

                report.localeCases++;
                hud.Close(false);
            }
            Check(game.Model.Moves == startMoves && game.Model.Turn == startTurn,
                "The layout sweep cannot mutate the underlying gameplay.");
        }

        static RectTransform Element(Transform parent, string name)
        {
            var element = parent.GetComponentsInChildren<RectTransform>().SingleOrDefault(node => node.name == name);
            Check(element, "Missing obstacle introduction element: " + name);
            return element;
        }

        static bool InSafeArea(RectTransform rect)
        {
            if (rect.rect.width <= 0 || rect.rect.height <= 0) return false;
            return InSafeArea(ScreenBounds(rect));
        }

        static Rect ScreenBounds(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var screen = corners.Select(corner => RectTransformUtility.WorldToScreenPoint(null, corner)).ToArray();
            return Rect.MinMaxRect(screen.Min(point => point.x), screen.Min(point => point.y),
                screen.Max(point => point.x), screen.Max(point => point.y));
        }

        static bool InSafeArea(Rect bounds)
        {
            var safe = Screen.safeArea;
            return bounds.xMin >= safe.xMin - 1 && bounds.yMin >= safe.yMin - 1 &&
                   bounds.xMax <= safe.xMax + 1 && bounds.yMax <= safe.yMax + 1;
        }

        static (Rect bounds, int samples, int outside) InspectArtwork(Image artwork, Image arch)
        {
            const int resolution = 160;
            var artPixels = SampleSprite(artwork.sprite, resolution);
            var archPixels = SampleSprite(arch.sprite, resolution);
            var artworkRect = ScreenBounds(artwork.rectTransform);
            var archRect = ScreenBounds(arch.rectTransform);
            var minimum = new Vector2(float.MaxValue, float.MaxValue);
            var maximum = new Vector2(float.MinValue, float.MinValue);
            int samples = 0, outside = 0;
            for (int y = 0; y < resolution; y++)
            for (int x = 0; x < resolution; x++)
            {
                if (artPixels[y * resolution + x].a < 192) continue;
                var point = new Vector2(
                    artworkRect.xMin + artworkRect.width * (x + .5f) / resolution,
                    artworkRect.yMin + artworkRect.height * (y + .5f) / resolution);
                minimum = Vector2.Min(minimum, point);
                maximum = Vector2.Max(maximum, point);
                samples++;
                if (!archRect.Contains(point))
                {
                    outside++;
                    continue;
                }

                int archX = Mathf.FloorToInt((point.x - archRect.xMin) / archRect.width * resolution);
                int archY = Mathf.FloorToInt((point.y - archRect.yMin) / archRect.height * resolution);
                var pixel = archPixels[archY * resolution + archX];
                if (pixel.a < 192 || pixel.g <= pixel.r * 1.18f || pixel.b <= pixel.r * 1.12f)
                    outside++;
            }

            return (Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y), samples, outside);
        }

        static Color32[] SampleSprite(Sprite sprite, int resolution)
        {
            var uv = DataUtility.GetOuterUV(sprite);
            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary(resolution, resolution, 0, RenderTextureFormat.ARGB32);
            var pixels = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false);
            try
            {
                Graphics.Blit(sprite.texture, target, new Vector2(uv.z - uv.x, uv.w - uv.y),
                    new Vector2(uv.x, uv.y));
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, resolution, resolution), 0, 0);
                return pixels.GetPixels32();
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(pixels);
            }
        }

        static void CheckText(RectTransform node, string expected)
        {
            var tmp = node.GetComponent<TMP_Text>();
            if (tmp)
            {
                tmp.ForceMeshUpdate();
                Check(tmp.text == expected && !tmp.isTextOverflowing && tmp.textInfo.characterCount > 0,
                    node.name + " has missing or clipped localized text.");
                return;
            }

            var text = node.GetComponent<Text>();
            Check(text && text.text == expected, node.name + " must show the actual localized instruction.");
            Check(expected.All(character => char.IsWhiteSpace(character) || text.font.HasCharacter(character)),
                node.name + " has missing font glyphs.");
            var fitted = text.cachedTextGenerator;
            var settings = text.GetGenerationSettings(node.rect.size);
            settings.resizeTextForBestFit = false;
            settings.fontSize = fitted.fontSizeUsedForBestFit;
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            using (var unclipped = new TextGenerator())
            {
                unclipped.Populate(expected, settings);
                Check(fitted.fontSizeUsedForBestFit > 0 && fitted.lineCount > 0 &&
                      fitted.characterCountVisible >= unclipped.characterCountVisible,
                    $"{node.name} rendered {fitted.characterCountVisible}/{unclipped.characterCountVisible} characters " +
                    $"on {fitted.lineCount}/{unclipped.lineCount} lines at font size {fitted.fontSizeUsedForBestFit} " +
                    $"in {node.rect.width}×{node.rect.height}.");
            }
            var mesh = text.canvasRenderer.GetMesh();
            var bounds = node.rect;
            Check(mesh && mesh.vertexCount > 0, node.name + " has no drawn glyphs.");
            var vertices = mesh.vertices;
            var glyphs = Rect.MinMaxRect(vertices.Min(vertex => vertex.x), vertices.Min(vertex => vertex.y),
                vertices.Max(vertex => vertex.x), vertices.Max(vertex => vertex.y));
            // Font glyph quads include texture padding and can overhang the aligned
            // top or sides. The paper has margins there. The bottom uses the measured
            // height to reserve room for the separate countdown rail.
            Check(glyphs.yMin >= bounds.yMin - 2,
                $"{node.name} extends below its measured line height (glyphs {glyphs}, box {bounds}).");
        }

        static void CheckBodyAboveRail(RectTransform body, RectTransform rail)
        {
            Check(ScreenBounds(body).yMin > ScreenBounds(rail).yMax,
                "The measured instruction area overlaps the countdown rail.");
        }

        static void Finish(Exception error)
        {
            EditorApplication.update -= Tick;
            SessionState.EraseBool(Key);
            SessionState.EraseBool(Key + ".sweep");
            GameLocale.Select(originalLocale);
            report.status = error == null ? "PASS_NATIVE_OBSTACLE_INTRO_DESIGN" : "FAIL_NATIVE_OBSTACLE_INTRO_DESIGN";
            report.error = error?.ToString();
            File.WriteAllText(Path.Combine(Output, "Native_Review.json"), JsonUtility.ToJson(report, true));
            if (error != null) Debug.LogException(error);

            SelectedSize().SetValue(View(), SessionState.GetInt(Key + ".previous", 0));
            var group = ResolutionGroup();
            int start = SessionState.GetInt(Key + ".start", 0);
            for (int i = Sizes.Length - 1; i >= 0; i--)
                group.GetType().GetMethod("RemoveCustomSize").Invoke(group, new object[] { start + i });
            EditorApplication.Exit(error == null ? 0 : 1);
        }
    }
}
#endif
