#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using HeartOfTheRain.App.Celebrations;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    [InitializeOnLoad]
    public static class DariyaPosePreview
    {
        const string Key = "HOTR.DariyaPosePreview";
        const int Width = 720, Height = 1600, FrameRate = 30;
        const float EntranceSeconds = VictoryPortraitMotion.EntranceSeconds;
        // Midpoint of the visible autumn cutout at half opacity, including the dress feather.
        static readonly Vector2 AutumnPosePivot = new Vector2(.497f, .488f);
        const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        static double deadline;

        [Serializable] sealed class PoseFrame
        {
            public float seconds, centerX, centerY, width, height, opacity;
        }

        [Serializable] sealed class Report
        {
            public string status, error, pose, cue;
            public int width = Width, height = Height, framesPerSecond = FrameRate, frames;
            public float duration = VictoryMotion.Duration, entranceSeconds = EntranceSeconds;
            public float bottomFeatherFraction = DariyaFeatheredPoseImage.FeatherFraction, cueStartSeconds = .18f, cueGain;
            public bool completionInvokedOnce, bottomFeatherVerified;
            public PoseFrame[] measurements;
        }

        static DariyaPosePreview()
        {
            if (!SessionState.GetBool(Key, false)) return;
            deadline = EditorApplication.timeSinceStartup + 40;
            EditorApplication.update += Tick;
        }

        public static void Run()
        {
            if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run this preview in a separate Unity batch process.");
            string input = Environment.GetEnvironmentVariable("HOTR_DARIYA_POSE_PNG");
            string output = Environment.GetEnvironmentVariable("HOTR_DARIYA_POSE_OUTPUT");
            if (string.IsNullOrEmpty(input) || !File.Exists(input) || string.IsNullOrEmpty(output))
                throw new ArgumentException("Supply HOTR_DARIYA_POSE_PNG and HOTR_DARIYA_POSE_OUTPUT.");
            input = Path.GetFullPath(input);
            output = Path.GetFullPath(output);
            if (!input.StartsWith("E:\\", StringComparison.OrdinalIgnoreCase) ||
                !output.StartsWith("E:\\", StringComparison.OrdinalIgnoreCase) || Directory.Exists(output))
                throw new ArgumentException("Use an E: source PNG and a new E: output directory.");

            SessionState.SetString(Key + ".input", input);
            SessionState.SetString(Key + ".output", output);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SelectPortraitView();
            SessionState.SetBool(Key, true);
            EditorApplication.isPlaying = true;
        }

        static EditorWindow GameView => EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));

        static object SizeGroup(string family)
        {
            var editor = typeof(Editor).Assembly;
            var groupType = editor.GetType("UnityEditor.GameViewSizeGroupType");
            var sizesType = editor.GetType("UnityEditor.GameViewSizes");
            var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var sizes = singleton.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            return sizesType.GetMethod("GetGroup").Invoke(sizes, new[] { Enum.Parse(groupType, family) });
        }

        internal static bool HasPortraitFrameSize => Screen.width == Width && Screen.height == Height;

        internal static void SelectPortraitView()
        {
            var editor = typeof(Editor).Assembly;
            string family = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android ? "Android" : "Standalone";
            var group = SizeGroup(family);
            var view = GameView;
            var selected = view.GetType().GetProperty("selectedSizeIndex", Instance);
            SessionState.SetString(Key + ".family", family);
            SessionState.SetInt(Key + ".previous", (int)selected.GetValue(view));
            int added = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
            SessionState.SetInt(Key + ".custom", added);
            var fixedSize = Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
            var size = Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"), Instance, null,
                new object[] { fixedSize, Width, Height, "Dariya pose review" }, null);
            group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
            selected.SetValue(view, added);
            view.Repaint();
        }

        internal static void RestoreView()
        {
            var view = GameView;
            view.GetType().GetProperty("selectedSizeIndex", Instance).SetValue(view, SessionState.GetInt(Key + ".previous", 0));
            var group = SizeGroup(SessionState.GetString(Key + ".family", "Standalone"));
            group.GetType().GetMethod("RemoveCustomSize").Invoke(group, new object[] { SessionState.GetInt(Key + ".custom", 0) });
        }

        static void Tick()
        {
            if (EditorApplication.isPlaying && HasPortraitFrameSize)
            {
                var report = new Report();
                EditorApplication.update -= Tick;
                try { Capture(report); }
                catch (Exception error) { report.error = error.ToString(); }
                Finish(report);
            }
            else if (EditorApplication.timeSinceStartup >= deadline)
            {
                EditorApplication.update -= Tick;
                Finish(new Report { error = $"Portrait view failed to start, current size {Screen.width} × {Screen.height}." });
            }
        }

        static void Capture(Report report)
        {
            string input = SessionState.GetString(Key + ".input", "");
            string output = SessionState.GetString(Key + ".output", "");
            string frames = Directory.CreateDirectory(Path.Combine(output, "Frames")).FullName;
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!source.LoadImage(File.ReadAllBytes(input), true)) throw new InvalidDataException("Invalid pose PNG.");
            source.wrapMode = TextureWrapMode.Clamp;
            source.filterMode = FilterMode.Bilinear;

            // Start the same presenter used by the app. No Home, board, profile or win settlement is opened.
            var owner = new GameObject("Isolated pose preview").AddComponent<EventSystem>();
            int done = 0;
            if (!VictoryCelebrationPlayer.TryPlayStandalone(owner, 1, () => done++))
                throw new InvalidOperationException("The live victory presenter could not start.");
            var player = owner.GetComponent<VictoryCelebrationPlayer>();
            player.enabled = false;
            var type = typeof(VictoryCelebrationPlayer);
            var clock = (VictoryPlaybackSession)type.GetField("clock", Instance).GetValue(player);
            var actor = (RectTransform)type.GetField("actor", Instance).GetValue(player);
            var sample = type.GetMethod("Sample", Instance);
            var canvas = player.GetComponentInChildren<Canvas>();
            if (!actor || !canvas || canvas.name != "Victory animation")
                throw new InvalidOperationException("The live victory hierarchy is missing.");

            // Substitute only the actor for this visual review. The live scrim, glow and stars remain on the canvas.
            actor.gameObject.SetActive(false);
            player.GetComponentInChildren<DariyaFeatheredPoseImage>(true).enabled = false;
            var pose = new GameObject("Dariya pose for approval", typeof(RectTransform)).AddComponent<DariyaFeatheredPoseImage>();
            var rect = pose.rectTransform;
            rect.SetParent(actor.parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = AutumnPosePivot;
            pose.texture = source;
            pose.raycastTarget = false;

            var camera = new GameObject("Pose preview camera").AddComponent<Camera>();
            var target = new RenderTexture(Width, Height, 24);
            var pixels = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.09f, .13f, .20f);
            camera.targetTexture = target;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;

            var assets = M68CelebrationAssets.Load();
            var cue = player.GetComponent<AudioSource>();
            report.pose = Path.GetFileName(input);
            report.cue = Path.GetFileName(AssetDatabase.GetAssetPath(cue.clip));
            report.cueGain = cue.volume;
            report.frames = Mathf.RoundToInt(VictoryMotion.Duration * FrameRate);
            report.measurements = new PoseFrame[report.frames];
            try
            {
                Canvas.ForceUpdateCanvases();
                var safeSize = ((RectTransform)rect.parent).rect.size;
                for (int i = 0; i < report.frames; i++)
                {
                    float time = i / (float)FrameRate;
                    clock.Advance(time - clock.Elapsed, true);
                    sample.Invoke(player, null);
                    float opacity = assets.Clip.samples[M68CelebrationAssets.Frame(VictoryMotion.ClipTime(time))].opacity;
                    VictoryPortraitMotion.Apply(pose, safeSize, AutumnPosePivot, time, opacity);
                    report.measurements[i] = new PoseFrame { seconds = time, centerX = rect.anchoredPosition.x / safeSize.x,
                        centerY = -rect.anchoredPosition.y / safeSize.y, width = rect.sizeDelta.x / safeSize.x,
                        height = rect.sizeDelta.y / safeSize.y, opacity = opacity };
                    Canvas.ForceUpdateCanvases();
                    if (i == report.frames / 2)
                    {
                        var mesh = pose.canvasRenderer.GetMesh();
                        var colors = mesh.colors32;
                        report.bottomFeatherVerified = colors.Length > 4 && colors[0].a == 0 && colors[1].a == 0 &&
                            colors[2].a > 0 && colors[2].a < colors[colors.Length - 1].a;
                    }
                    camera.Render();
                    RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                    File.WriteAllBytes(Path.Combine(frames, $"Frame{i:D4}.png"), pixels.EncodeToPNG());
                }
                player.Finish();
                player.Finish();
                report.completionInvokedOnce = done == 1 && !player.IsVisible;
                var opening = report.measurements[0];
                var settled = report.measurements[Mathf.CeilToInt(EntranceSeconds * FrameRate)];
                var final = report.measurements[report.frames - 1];
                if (!report.completionInvokedOnce || !report.bottomFeatherVerified || opening.centerX >= settled.centerX ||
                    opening.width >= settled.width || !Mathf.Approximately(settled.centerX, .5f) ||
                    !Mathf.Approximately(settled.centerY, .5f) || settled.centerX != final.centerX ||
                    settled.centerY != final.centerY || settled.width != final.width)
                    throw new InvalidOperationException("The preview did not grow, move right and settle at screen center with the feathered portrait, or completion repeated.");
            }
            finally
            {
                RenderTexture.active = previous;
                camera.targetTexture = null;
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
                UnityEngine.Object.DestroyImmediate(pixels);
                UnityEngine.Object.DestroyImmediate(source);
                UnityEngine.Object.DestroyImmediate(camera.gameObject);
            }
        }

        static void Finish(Report report)
        {
            SessionState.EraseBool(Key);
            try { RestoreView(); }
            catch (Exception error) { report.error = report.error ?? error.ToString(); }
            report.status = report.error == null ? "PASS_NATIVE_DARIYA_POSE_PREVIEW" : "FAIL_NATIVE_DARIYA_POSE_PREVIEW";
            string output = Directory.CreateDirectory(SessionState.GetString(Key + ".output", "")).FullName;
            File.WriteAllText(Path.Combine(output, "Preview.json"), JsonUtility.ToJson(report, true));
            EditorApplication.Exit(report.error == null ? 0 : 1);
        }
    }

}
#endif
