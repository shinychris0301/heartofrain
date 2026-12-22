#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Localization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    [InitializeOnLoad]
    public static class HomeEventMotionVerification
    {
        const string Key = "HOTR.HomeEventMotionVerification";
        const string HomeScene = "Assets/HeartOfTheRain/App/Home/Scenes/M55_Home_Review.unity";
        const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly string[] Events = { "cup", "prize-wheel", "team", "video" };
        const double Duration = 1.44;
        static string Output => Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_EVENT_MOTION_OUTPUT") ??
            Path.Combine(Application.dataPath, "..", "..", "Verification", "Evidence", "HomeEventMotion"));
        static Vector2Int ViewportSize => Environment.GetEnvironmentVariable("HOTR_EVENT_MOTION_NARROW") == "1"
            ? new Vector2Int(360, 800) : new Vector2Int(393, 852);
        static readonly List<string> overhangPixels = new List<string>();
        static double deadline;
        static int checks;

        static HomeEventMotionVerification()
        {
            if (!SessionState.GetBool(Key, false)) return;
            deadline = EditorApplication.timeSinceStartup + 45;
            EditorApplication.update += VerifyWhenReady;
        }

        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Use an isolated batch Editor.");
            Directory.CreateDirectory(Output);
            EditorSceneManager.OpenScene(HomeScene);
            var group = ResolutionGroup();
            var count = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
            SessionState.SetInt(Key + ".index", count);
            SessionState.SetInt(Key + ".previous", (int)SelectedSize.GetValue(View));
            var editor = typeof(Editor).Assembly;
            var fixedSize = Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
            var viewport = ViewportSize;
            var size = Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"), Instance, null,
                new object[] { fixedSize, viewport.x, viewport.y, "Home event motion review" }, null);
            group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
            SelectedSize.SetValue(View, count);
            SessionState.SetBool(Key, true);
            EditorApplication.isPlaying = true;
        }

        static EditorWindow View => EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));
        static PropertyInfo SelectedSize => View.GetType().GetProperty("selectedSizeIndex", Instance);

        static object ResolutionGroup()
        {
            var editor = typeof(Editor).Assembly;
            var type = editor.GetType("UnityEditor.GameViewSizes");
            var singleton = typeof(ScriptableSingleton<>).MakeGenericType(type);
            var sizes = singleton.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            var platform = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android ? "Android" : "Standalone";
            var group = Enum.Parse(editor.GetType("UnityEditor.GameViewSizeGroupType"), platform);
            return type.GetMethod("GetGroup").Invoke(sizes, new[] { group });
        }

        static void VerifyWhenReady()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > deadline)
                    throw new TimeoutException($"Home motion fixture stalled at {Screen.width}x{Screen.height}.");
                if (!EditorApplication.isPlaying) return;
                View.Repaint();
                var viewport = ViewportSize;
                if (Screen.width != viewport.x || Screen.height != viewport.y) return;
                var home = UnityEngine.Object.FindFirstObjectByType<HomePage>();
                if (!home || !home.PresentationInteractable) return;
                if (home.GetComponentInChildren<Canvas>().GetComponent<CanvasGroup>().alpha < .99f) return;
                Verify(home);
                Finish(null);
            }
            catch (Exception error) { Finish(error); }
        }


        static void Verify(HomePage home)
        {
            VerifyEventPacking();
            var state = home.State;
            state.dailyVisible = false;
            state.wellworksVisible = true;
            state.prizeWheelVisible = true;
            state.rewardedVisible = false;
            state.dailyStatus = state.teamStatus = state.prizeWheelStatus = "Ready";
            state.wellworksStatus = "Ready";
            state.cupStatus = "0/10";
            state.reduceMotion = false;
            home.ApplyState(state);
            VerifySurface(home, "", "Home", 100, true);
            home.ShowEvents(true);
            VerifySurface(home, "drawer-", "Drawer", 200, false);
            home.ShowEvents(false);
            state.rewardedVisible = state.rewardedEligible = true;
            state.rewardedStatus = "Ready";
            home.ApplyState(state);
            VerifySurface(home, "", "ReadyVideo", 300, false, "video");
        }

        static void VerifySurface(HomePage home, string prefix, string surface, double first, bool verifyPreferences, string only = null)
        {
            var state = home.State;
            var canvas = home.GetComponentInChildren<Canvas>();
            var nodes = (Dictionary<string, RectTransform>)typeof(HomePage).GetField("nodes", Instance).GetValue(home);
            Check(!nodes.ContainsKey(prefix + "daily"), surface + " omits the retired Daily Gift shortcut.");
            Check(!nodes.Keys.Any(id => id.Contains("wellworks")) &&
                !home.GetComponentsInChildren<HomeControlLabel>().Any(label => label.action == "wellworks" || label.action == "drawer-wellworks"),
                surface + " omits Wellworks even with a legacy ready state.");
            int routed = 0;
            UnityEngine.Events.UnityAction<string> record = _ => routed++;
            home.NavigationRequested.AddListener(record);
            try
            {
                home.Request("wellworks");
                home.Request("drawer-wellworks");
            }
            finally { home.NavigationRequested.RemoveListener(record); }
            Check(routed == 0, surface + " ignores both retired Wellworks actions.");
            Canvas.ForceUpdateCanvases();
            var events = Events.Where(id => id != "video" || state.rewardedVisible)
                .Select(id => new EventBadge(nodes, prefix + id, canvas)).ToArray();
            int firstIndex = only == null ? 0 : Array.FindIndex(events, badge => badge.Id == prefix + only);
            Check(firstIndex >= 0, surface + " binds the requested event icon.");
            var motion = typeof(HomePage).GetField("eventMotion", Instance).GetValue(home);
            var motionType = motion.GetType();
            var tick = motionType.GetMethod("Tick", Instance);
            bool Sample(double time, bool visible = true, bool touch = false) =>
                (bool)tick.Invoke(motion, new object[] { time, state, visible, touch });
            bool Quiet() => events.All(badge => !badge.IconMoved && !badge.WheelSpinning && !badge.LightsOn);
            var iconsAndAccents = events.SelectMany(badge =>
                badge.IconGraphics.Cast<Graphic>().Concat(badge.AccentGraphics)).ToArray();

            Check(!Sample(first, false) && Quiet(), surface + " suspends all event animation when hidden.");
            motionType.GetField("nextIndex", Instance).SetValue(motion, firstIndex);
            Check(!Sample(first) && !Sample(first + 1.7) && Quiet(), surface + " delays the first animation.");
            var wheel = events.Single(badge => badge.HasWheel);
            Rect wheelBounds = default;
            var idle = Capture(canvas, surface + "_idle.png", camera =>
            {
                foreach (var badge in events) badge.CheckHitTarget(surface + " idle", camera);
                wheelBounds = wheel.WheelBounds(camera);
            });
            CheckWheelColors(idle, wheelBounds, surface + " idle");
            var plate = CaptureWithout(canvas, iconsAndAccents);
            var backdrop = events.Select(badge => CaptureWithout(canvas, iconsAndAccents.Concat(badge.PanelGraphics))).ToArray();
            var writeSequence = Environment.GetEnvironmentVariable("HOTR_EVENT_MOTION_CAPTURE_SEQUENCE") == "1";

            int eventCount = only == null ? events.Length : 1;
            for (int offset = 0; offset < eventCount; offset++)
            {
                int i = firstIndex + offset;
                var badge = events[i];
                double phase = first + 1.81 + offset * 4.01;
                int maxOverhangingPixels = 0;
                Color32[] mostVisible = null;
                bool accentVisible = false;
                bool raisedWhileSpinning = false;
                var opening = writeSequence ? 24 : 8;
                var folder = Path.Combine(surface, badge.Id);
                if (writeSequence) Directory.CreateDirectory(Path.Combine(Output, folder));

                // Render the live animation at evenly spaced times. The stationary
                // plate and the background establish its actual silhouette.
                Sample(phase);
                for (int sample = 1; sample < opening; sample++)
                {
                    double time = phase + Duration * sample / opening;
                    Check(Sample(time), $"{surface} {badge.Id} animation is active at sample {sample}.");
                    Check(events.All(check => check.PanelUnchanged) &&
                          events.Where(check => check != badge).All(check => !check.IconMoved && !check.WheelSpinning && !check.LightsOn),
                        $"{surface} keeps the panels, labels and neighboring icons stationary at {badge.Id} sample {sample}.");

                    accentVisible |= badge.LightsOn;
                    if (badge.HasWheel)
                    {
                        Check(badge.WheelRectUnchanged,
                            $"{surface} keeps the original wheel rim and pointer attached to the lifting icon.");
                        if (!raisedWhileSpinning && badge.IconMoved && badge.WheelSpinning)
                        {
                            var spinning = Capture(canvas, inspect: camera => wheelBounds = badge.WheelBounds(camera));
                            CheckWheelColors(spinning, wheelBounds, surface + " in motion");
                            raisedWhileSpinning = true;
                        }
                    }
                    if (writeSequence)
                        Capture(canvas, Path.Combine(folder, $"{sample:00}.png"));
                    if (!badge.IconMoved) continue;
                    var posed = CaptureWithout(canvas, events.SelectMany(check => check.AccentGraphics));
                    int overhang = IconPixelsOutsidePanel(backdrop[i], plate, idle, posed);
                    if (overhang <= maxOverhangingPixels) continue;
                    maxOverhangingPixels = overhang;
                    mostVisible = posed;
                }

                Check(accentVisible, $"{surface} {badge.Id} still plays its lighting accent.");
                if (badge.HasWheel)
                    Check(raisedWhileSpinning, $"{surface} spins the original multicolored dial while its whole icon lifts.");
                Check(maxOverhangingPixels >= 5,
                    $"{surface} {badge.Id} animation has only {maxOverhangingPixels} visible foreground pixels beyond the plate.");
                Check(ViewportEdgeUnchanged(idle, mostVisible),
                    $"{surface} {badge.Id} overhang remains within the viewport.");
                overhangPixels.Add($"{surface} {badge.Id}={maxOverhangingPixels}");
                SaveFrame(mostVisible, surface + "_" + badge.Id + "_overhang.png");

                // Hide the foreground while it is still animated. Any visible
                // panel reshaping or baked prop movement would survive this render.
                Check(ContrastPixels(plate, CaptureWithout(canvas, iconsAndAccents), 4) == 0,
                    $"{surface} {badge.Id} backing matches the independently rendered idle plate.");
                Capture(canvas, inspect: camera => badge.CheckHitTarget(surface, camera));
                Check(Sample(phase + 1.50) && Quiet() && badge.PanelUnchanged,
                    $"{surface} {badge.Id} settles back to its original icon pose.");
            }
            Check(ContrastPixels(idle, Capture(canvas), 4) == 0, surface + " returns to the exact idle artwork.");

            if (!verifyPreferences)
            {
                Sample(first + 40, false);
                return;
            }

            Sample(first + 40, false);
            motionType.GetField("nextIndex", Instance).SetValue(motion, 0);
            Check(!Sample(first + 41) && !Sample(first + 42.7), "Returning Home resets the initial delay.");
            Check(Sample(first + 42.81) && Sample(first + 43.38) && events[0].IconMoved,
                "The resumed animation reaches the raised Rain Cup pose.");
            Check(!Sample(first + 43.40, touch: true) && Quiet(), "A touch suspends the animation immediately.");
            state.reduceMotion = true;
            state.cupStatus = "Ready";
            state.teamStatus = state.prizeWheelStatus = "Unavailable";
            Check(!Sample(first + 60) && events.All(badge => !badge.IconMoved) &&
                  events[0].Accents.GetComponentsInChildren<Image>().Count(image => image.enabled) == 1 &&
                  events.Skip(1).All(badge => !badge.LightsOn), "Reduced motion shows a stationary readiness cue.");
            var reduced = Capture(canvas);
            Check(!Sample(first + 70) && ContrastPixels(reduced, Capture(canvas), 4) == 0,
                "The reduced-motion cue stays visually stationary.");
            Check(!Sample(first + 71, false) && Quiet(), "An overlay suspends the reduced-motion cue.");

            state.reduceMotion = false;
            state.cupStatus = "0/10";
            state.teamStatus = state.prizeWheelStatus = "Ready";
            home.SendMessage("OnApplicationFocus", true);
            home.SendMessage("OnApplicationPause", false);
            var update = typeof(HomePage).GetMethod("Update", Instance);
            motionType.GetField("nextIndex", Instance).SetValue(motion, 0);
            motionType.GetField("nextAt", Instance).SetValue(motion, Time.unscaledTimeAsDouble);
            update.Invoke(home, null);
            motionType.GetField("started", Instance).SetValue(motion, Time.unscaledTimeAsDouble - .43 * Duration);
            update.Invoke(home, null);
            Check(events[0].IconMoved && OnDemandRendering.renderFrameInterval == 1,
                "Live Home Update drives the raised Rain Cup at full rendering cadence.");
            home.SetPresentation(true, false);
            update.Invoke(home, null);
            Check(Quiet(), "Taking Home interaction suspends the current icon motion.");
            home.SetPresentation(true, true);
        }

        static void VerifyEventPacking()
        {
            var state = new HomeState { prizeWheelVisible = true, wellworksVisible = true, wellworksStatus = "Ready" };
            var size = ViewportSize;
            var portrait = HomeLayoutEngine.Build(size.x, size.y, state).elements.ToDictionary(element => element.id);
            Check(!portrait.ContainsKey("daily") && !portrait.ContainsKey("wellworks") && portrait["cup"].y < portrait["team"].y &&
                portrait["prize-wheel"].y == portrait["cup"].y && portrait["prize-wheel"].x < portrait["cup"].x,
                "The Wheel fills the former Wellworks slot on Home, level with Rain Cup.");
            var compactFrame = HomeLayoutEngine.Build(600, 320, state, drawer: true);
            var drawer = compactFrame.elements.ToDictionary(element => element.id);
            Check(!portrait.ContainsKey("team-status-art") && !portrait.ContainsKey("team-status") &&
                !drawer.ContainsKey("drawer-team-status-art") && !drawer.ContainsKey("drawer-team-status") &&
                portrait["team"].label == GameLocale.T("Team Quest") && drawer["drawer-team"].label == portrait["team"].label,
                "A Team Quest without a status has only its title on Home and in the drawer.");
            state.teamStatus = "Ready";
            var readyTeam = HomeLayoutEngine.Build(size.x, size.y, state).elements.ToDictionary(element => element.id);
            Check(readyTeam.ContainsKey("team-status-art") && readyTeam["team-status"].text == GameLocale.T("Ready"),
                "A Team Quest with a status keeps its localized text and backing.");
            Check(compactFrame.compact && !drawer.ContainsKey("drawer-daily") && !drawer.ContainsKey("drawer-wellworks") &&
                drawer["drawer-cup"].y < drawer["drawer-team"].y && drawer["drawer-prize-wheel"].y == drawer["drawer-cup"].y &&
                drawer["drawer-prize-wheel"].x < drawer["drawer-cup"].x,
                "The Wheel fills the former Wellworks slot in the compact Events drawer.");
        }

        sealed class EventBadge
        {
            public readonly string Id;
            readonly RectTransform badge;
            readonly Button button;
            readonly GraphicRaycaster raycaster;
            readonly Image wheel;
            public readonly Graphic[] PanelGraphics, IconGraphics, AccentGraphics;
            public readonly RectTransform Accents;
            readonly Pose[] stationary, moving;
            readonly Pose wheelRect;

            public EventBadge(Dictionary<string, RectTransform> nodes, string id, Canvas canvas)
            {
                Id = id;
                badge = nodes[id];
                button = badge.GetComponent<Button>();
                raycaster = canvas.GetComponent<GraphicRaycaster>();
                var plate = nodes[id + "-art"];
                var front = nodes[id + "-front"];
                var icon = nodes[id + "-icon"];
                var title = nodes[id + "-title"];
                var status = nodes[id + "-status"];
                var statusArt = nodes[id + "-status-art"];
                Accents = badge.GetComponentsInChildren<RectTransform>().Single(node => node.name == "Event icon accents");
                var fixedGraphics = new[] { plate, front, title, status, statusArt };
                PanelGraphics = fixedGraphics.SelectMany(node => node.GetComponentsInChildren<Graphic>()).ToArray();
                IconGraphics = icon.GetComponentsInChildren<Graphic>();
                AccentGraphics = Accents.GetComponentsInChildren<Graphic>();
                stationary = fixedGraphics.Prepend(badge).Select(node => new Pose(node)).ToArray();
                moving = icon.GetComponentsInChildren<RectTransform>().Select(node => new Pose(node)).ToArray();
                Check(button && button.IsInteractable() && PanelGraphics.Length >= 4 &&
                    plate.parent == badge && front.parent == badge && icon.parent == badge &&
                    plate.GetSiblingIndex() < icon.GetSiblingIndex() && icon.GetSiblingIndex() < title.GetSiblingIndex() &&
                    icon.GetSiblingIndex() < status.GetSiblingIndex(),
                    id + " has an independent backing, icon, caption and active hit target.");
                Check(IconGraphics.OfType<Image>().Any(image => image.sprite) &&
                    IconGraphics.Concat(AccentGraphics).All(item => !item.raycastTarget && !MaskedByBadge(item.transform, badge)),
                    id + " isolated sprite and accents draw freely without taking taps.");
                if (id.EndsWith("prize-wheel", StringComparison.Ordinal))
                {
                    wheel = nodes[id + "-dial"].GetComponent<Image>();
                    var original = AssetDatabase.LoadAssetAtPath<Sprite>(
                        "Assets/HeartOfTheRain/App/Home/Art/PrizeWheelHomeIllustration.png");
                    Check(wheel && original && wheel.overrideSprite == original &&
                          wheel.rectTransform.parent == icon && wheel.material.HasProperty("_Rotation"),
                        id + " draws the original multicolored Home wheel with an independently rotating dial.");
                    wheelRect = new Pose(wheel.rectTransform);
                }
            }

            public bool IconMoved => moving.Any(pose => !pose.Matches);
            public bool PanelUnchanged => stationary.All(pose => pose.Matches);
            public bool LightsOn => AccentGraphics.Any(graphic => graphic.enabled);
            public bool HasWheel => wheel;
            public bool WheelRectUnchanged => wheelRect.Matches;
            public bool WheelSpinning
            {
                get
                {
                    if (!wheel) return false;
                    var rotation = wheel.material.GetVector("_Rotation");
                    return Mathf.Abs(rotation.x - 1) > .0001f || Mathf.Abs(rotation.y) > .0001f;
                }
            }

            public Rect WheelBounds(Camera camera)
            {
                var corners = new Vector3[4];
                wheel.rectTransform.GetWorldCorners(corners);
                var pixels = corners.Select(corner => RectTransformUtility.WorldToScreenPoint(camera, corner)).ToArray();
                return Rect.MinMaxRect(pixels.Min(p => p.x), pixels.Min(p => p.y),
                    pixels.Max(p => p.x), pixels.Max(p => p.y));
            }

            static bool MaskedByBadge(Transform graphic, Transform badge)
            {
                // Screen and safe-area bounds may clip the page. The badge
                // itself and any descendants must leave the icon unmasked.
                for (var node = graphic; node && (node == badge || node.IsChildOf(badge)); node = node.parent)
                    if (node.GetComponent<Mask>() || node.GetComponent<RectMask2D>()) return true;
                return false;
            }

            public void CheckHitTarget(string phase, Camera camera)
            {
                var pointer = new PointerEventData(EventSystem.current)
                {
                    position = RectTransformUtility.WorldToScreenPoint(camera, badge.TransformPoint(badge.rect.center))
                };
                var hits = new List<RaycastResult>();
                raycaster.Raycast(pointer, hits);
                Check(hits.Count > 0 && hits[0].gameObject == button.gameObject,
                    $"{phase} {Id} native click at {pointer.position} hits " +
                    $"{string.Join(", ", hits.Select(hit => hit.gameObject.name))}; " +
                    $"expected {button.name} (depth {button.targetGraphic.depth}).");
            }
        }

        readonly struct Pose
        {
            readonly RectTransform rect;
            readonly Vector3 position, scale;
            readonly Quaternion rotation;
            readonly Vector2 size;

            public Pose(RectTransform rect)
            {
                this.rect = rect;
                position = rect.localPosition;
                scale = rect.localScale;
                rotation = rect.localRotation;
                size = rect.sizeDelta;
            }

            public bool Matches => (rect.localPosition - position).sqrMagnitude < .00001f &&
                (rect.localScale - scale).sqrMagnitude < .00001f && (rect.sizeDelta - size).sqrMagnitude < .00001f &&
                Quaternion.Angle(rect.localRotation, rotation) < .02f;
        }

        static void SaveFrame(Color32[] pixels, string file)
        {
            var texture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGBA32, false);
            try
            {
                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(Path.Combine(Output, file), texture.EncodeToPNG());
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }

        static bool Changed(Color32 before, Color32 after, int threshold) => Math.Abs(before.r - after.r) >= threshold ||
            Math.Abs(before.g - after.g) >= threshold || Math.Abs(before.b - after.b) >= threshold;

        static int ContrastPixels(Color32[] idle, Color32[] active, int threshold = 16) =>
            idle.Zip(active, (before, after) => Changed(before, after, threshold)).Count(changed => changed);

        static void CheckWheelColors(Color32[] frame, Rect bounds, string phase)
        {
            int red = 0, green = 0, blue = 0, error = 0;
            int width = Screen.width, height = Screen.height;
            for (int y = Mathf.Max(0, Mathf.FloorToInt(bounds.yMin)); y < Mathf.Min(height, bounds.yMax); y++)
                for (int x = Mathf.Max(0, Mathf.FloorToInt(bounds.xMin)); x < Mathf.Min(width, bounds.xMax); x++)
                {
                    var offset = new Vector2((x + .5f - bounds.center.x) / bounds.width,
                        (y + .5f - bounds.center.y) / bounds.height);
                    if (offset.sqrMagnitude > .32f * .32f) continue;
                    var pixel = frame[y * width + x];
                    if (pixel.r > pixel.g + 42 && pixel.r > pixel.b + 42 && pixel.g < 95) red++;
                    if (pixel.g > pixel.r + 32 && pixel.g > pixel.b + 32) green++;
                    if (pixel.b > pixel.r + 36 && pixel.b > pixel.g + 32) blue++;
                    if (pixel.r >= 246 && pixel.b >= 246 && pixel.g <= 16) error++;
                }
            Check(red >= 10 && green >= 10 && blue >= 10 && error == 0,
                $"{phase} renders the multicolored wheel face (red {red}, green {green}, blue {blue}, shader error {error}).");
        }

        static Color32[] CaptureWithout(Canvas canvas, IEnumerable<Graphic> layers)
        {
            var enabled = layers.Where(layer => layer && layer.enabled).Distinct().ToArray();
            try
            {
                foreach (var layer in enabled) layer.enabled = false;
                return Capture(canvas);
            }
            finally
            {
                foreach (var layer in enabled) layer.enabled = true;
            }
        }

        static int IconPixelsOutsidePanel(Color32[] bare, Color32[] plate, Color32[] idle, Color32[] active)
        {
            int width = Screen.width, height = Screen.height, outside = 0;
            for (int row = 1; row < height - 1; row++)
                for (int column = 1; column < width - 1; column++)
                {
                    int index = row * width + column;
                    if (!Changed(active[index], plate[index], 20) || !Changed(active[index], idle[index], 20))
                        continue;
                    // Measure the independently rendered plate. Leave a pixel
                    // around its visible edge for antialiasing and raster alignment.
                    bool plateNearby = false;
                    for (int dy = -1; dy <= 1 && !plateNearby; dy++)
                        for (int dx = -1; dx <= 1 && !plateNearby; dx++)
                        {
                            int neighbor = index + dy * width + dx;
                            plateNearby = Changed(bare[neighbor], plate[neighbor], 4);
                        }
                    if (!plateNearby) outside++;
                }
            return outside;
        }

        static bool ViewportEdgeUnchanged(Color32[] idle, Color32[] active)
        {
            int width = Screen.width, height = Screen.height;
            for (int x = 0; x < width; x++)
                if (Changed(idle[x], active[x], 4) ||
                    Changed(idle[(height - 1) * width + x], active[(height - 1) * width + x], 4)) return false;
            for (int y = 0; y < height; y++)
                if (Changed(idle[y * width], active[y * width], 4) ||
                    Changed(idle[y * width + width - 1], active[y * width + width - 1], 4)) return false;
            return true;
        }

        static Color32[] Capture(Canvas canvas, string file = null, Action<Camera> inspect = null)
        {
            var owner = new GameObject("Home event review camera");
            owner.transform.position = new Vector3(-10000, 0, -10);
            var camera = owner.AddComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            var target = RenderTexture.GetTemporary(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            var originalCamera = canvas.worldCamera;
            float originalDistance = canvas.planeDistance;
            Texture2D texture = null;
            try
            {
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                inspect?.Invoke(camera);
                RenderTexture.active = target;
                texture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGBA32, false);
                texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                texture.Apply();
                if (file != null) File.WriteAllBytes(Path.Combine(Output, file), texture.EncodeToPNG());
                return texture.GetPixels32();
            }
            finally
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = originalCamera;
                canvas.planeDistance = originalDistance;
                camera.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                if (texture) UnityEngine.Object.DestroyImmediate(texture);
                UnityEngine.Object.DestroyImmediate(owner);
                Canvas.ForceUpdateCanvases();
            }
        }

        static void Check(bool condition, string detail)
        {
            checks++;
            if (!condition) throw new InvalidOperationException(detail);
        }

        static void Finish(Exception error)
        {
            EditorApplication.update -= VerifyWhenReady;
            SessionState.EraseBool(Key);
            var summary = $"{(error == null ? "PASS" : "FAIL")}: {checks} native Unity Home checks at {Screen.width}x{Screen.height}. Unity {Application.unityVersion}.";
            summary += Environment.NewLine + "Peak icon pixels beyond the independently rendered plate: " + string.Join(", ", overhangPixels);
            File.WriteAllText(Path.Combine(Output, "Check.txt"), summary + Environment.NewLine + error);
            if (error == null) Debug.Log(summary);
            else Debug.LogException(error);
            SelectedSize.SetValue(View, SessionState.GetInt(Key + ".previous", 0));
            var group = ResolutionGroup();
            group.GetType().GetMethod("RemoveCustomSize").Invoke(group, new object[] { SessionState.GetInt(Key + ".index", 0) });
            EditorApplication.Exit(error == null ? 0 : 1);
        }
    }
}
#endif
