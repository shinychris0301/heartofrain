#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Home;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    // Real HomePage/UGUI capture. Runs in an isolated Editor, never reads player saves.
    [InitializeOnLoad]
    public static class HomeChapterPortraitReview
    {
        const string Key = "HOTR.HomeChapterPortraitReview";
        static readonly Vector2Int[] Sizes =
        {
            new Vector2Int(720, 1600), new Vector2Int(393, 852),
            new Vector2Int(320, 720)
        };
        [Serializable] sealed class Frame
        {
            public string file, texture;
            public int width, height;
            public Rect uv;
        }
        [Serializable] sealed class Report
        {
            public string utc, unity, status, error;
            public string scope = "Native Unity Play Mode Home UGUI captures, preview state and no saved player data; not an Android build.";
            public List<Frame> frames = new List<Frame>();
        }
        static Report report;
        static int index;
        static double started, readyAt;
        static string Output => Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_HOME_CHAPTER_OUTPUT") ??
            "../Verification/Evidence/GoldenHeart/HomePortrait");
        static HomeChapterPortraitReview()
        {
            if (SessionState.GetBool(Key, false)) Attach();
        }
        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Use an isolated batch Editor.");
            SessionState.SetBool(Key, true);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var home = new GameObject("Home chapter portrait review").AddComponent<HomePage>();
            var data = new SerializedObject(home);
            data.FindProperty("assets").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<HomePageAssets>("Assets/HeartOfTheRain/App/Home/HomePageAssets.asset");
            data.ApplyModifiedPropertiesWithoutUndo();
            SetupSizes();
            EditorApplication.isPlaying = true;
        }
        static object Group()
        {
            var assembly = typeof(Editor).Assembly;
            var type = assembly.GetType("UnityEditor.GameViewSizes");
            var singleton = typeof(ScriptableSingleton<>).MakeGenericType(type);
            var instance = singleton.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            var platform = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android ? "Android" : "Standalone";
            return type.GetMethod("GetGroup").Invoke(instance, new[]
            {
                Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeGroupType"), platform)
            });
        }
        static EditorWindow View() => EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));
        static PropertyInfo Selection(EditorWindow view) => view.GetType().GetProperty(
            "selectedSizeIndex", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        static void SetupSizes()
        {
            var group = Group();
            var view = View();
            SessionState.SetInt(Key + ".previous", (int)Selection(view).GetValue(view));
            int first = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
            SessionState.SetInt(Key + ".first", first);
            var assembly = typeof(Editor).Assembly;
            foreach (var size in Sizes)
            {
                var entry = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"),
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
                    null, new object[]
                    {
                        Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"),
                        size.x, size.y, "HOTR Home portrait"
                    }, null);
                group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { entry });
            }
            Selection(view).SetValue(view, first);
        }
        static void Attach()
        {
            started = readyAt = EditorApplication.timeSinceStartup;
            index = 0;
            report = new Report { utc = DateTime.UtcNow.ToString("o"), unity = Application.unityVersion };
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Tick;
        }
        static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                report.error = message + "\n" + stack;
        }
        static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup - started > 120) throw new TimeoutException("Home capture timed out.");
                if (!string.IsNullOrEmpty(report.error)) throw new InvalidOperationException(report.error);
                if (!EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
                View().Repaint();
                if (Screen.width != Sizes[index].x || Screen.height != Sizes[index].y)
                {
                    readyAt = EditorApplication.timeSinceStartup;
                    return;
                }
                if (EditorApplication.timeSinceStartup - readyAt < 1) return;
                var home = UnityEngine.Object.FindFirstObjectByType<HomePage>();
                if (!home || !home.PresentationVisible) return;
                Directory.CreateDirectory(Output);
                home.State.chapterNumber = 1;
                home.State.currentLevel = 50;
                home.State.completedLevelsInChapter = 49;
                home.ApplyState(home.State);
                CaptureChapter(home, "HomeChapter01_Portrait", "Home", requireFullWidth: true);
                home.State.currentLevel = 51;
                home.State.completedLevelsInChapter = 50;
                home.ApplyState(home.State);
                CaptureChapter(home, "Chapter02_GoldenHeart", "Chapter2_Home", requireFullWidth: false);
                index++;
                if (index == Sizes.Length) { Finish(0); return; }
                var view = View();
                Selection(view).SetValue(view, SessionState.GetInt(Key + ".first", 0) + index);
                readyAt = EditorApplication.timeSinceStartup;
            }
            catch (Exception error) { report.error = error.ToString(); Finish(1); }
        }
        static void CaptureChapter(HomePage home, string expectedTexture, string prefix, bool requireFullWidth)
        {
            string file = $"{prefix}_{Screen.width}x{Screen.height}.png";
            Capture(home, Path.Combine(Output, file));
            var background = home.GetComponentsInChildren<RawImage>().Single(x => x.name == "Chapter artwork");
            if (background.texture.name != expectedTexture)
                throw new InvalidOperationException("Unexpected Home artwork at the chapter boundary: " + background.texture.name);
            var uv = background.uvRect;
            if (uv.x < -.001f || uv.xMax > 1.001f || requireFullWidth && uv.width < .98f)
                throw new InvalidOperationException("Invalid horizontal Home framing: " + uv);
            report.frames.Add(new Frame { file = file, texture = background.texture.name,
                width = Screen.width, height = Screen.height, uv = uv });
        }
        static void Capture(HomePage home, string path)
        {
            var canvas = home.GetComponentInChildren<Canvas>();
            var go = new GameObject("Home capture camera");
            go.transform.position = new Vector3(-10000, 0, -10);
            var camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            var target = RenderTexture.GetTemporary(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            var worldCamera = canvas.worldCamera;
            float distance = canvas.planeDistance;
            Texture2D pixels = null;
            try
            {
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                home.SetChapterBackground(null);
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                pixels = new Texture2D(Screen.width, Screen.height, TextureFormat.RGBA32, false);
                pixels.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                pixels.Apply();
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = worldCamera;
                canvas.planeDistance = distance;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                if (pixels) UnityEngine.Object.Destroy(pixels);
                UnityEngine.Object.Destroy(go);
                Canvas.ForceUpdateCanvases();
            }
        }
        static void Finish(int code)
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            report.status = code == 0 ? "PASS_NATIVE_HOME_PORTRAIT" : "FAIL_NATIVE_HOME_PORTRAIT";
            Directory.CreateDirectory(Output);
            File.WriteAllText(Path.Combine(Output, "Report.json"), JsonUtility.ToJson(report, true));
            var view = View();
            Selection(view).SetValue(view, SessionState.GetInt(Key + ".previous", 0));
            var group = Group();
            for (int i = Sizes.Length - 1; i >= 0; i--)
                group.GetType().GetMethod("RemoveCustomSize").Invoke(group,
                    new object[] { SessionState.GetInt(Key + ".first", 0) + i });
            SessionState.EraseBool(Key);
            SessionState.EraseInt(Key + ".first");
            SessionState.EraseInt(Key + ".previous");
            EditorApplication.Exit(code);
        }
    }
}
#endif
