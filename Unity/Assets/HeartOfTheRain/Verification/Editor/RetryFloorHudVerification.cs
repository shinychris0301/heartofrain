#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification {
    // Uses the production HUD and floor visual in native Play Mode. No profile,
    // attempt, scene asset, level definition, or artwork is written by this fixture.
    [InitializeOnLoad] public static class RetryFloorHudVerification {
        const string SessionKey = "HOTR.RetryFloorHud.Native";
        static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        [Serializable] sealed class Case {
            public int level, initialRainwaterPixels, retryRainwaterPixels, restoredRainwaterPixels;
            public bool replacementBound, disposedIconRetired, fallbackBound, unchangedSpriteRetainsSlot;
        }
        [Serializable] sealed class Report {
            public string status = "RUNNING", error = "", gpu;
            public string scope = "Native Unity Play Mode production GameplayHUD.UpdateState and CoveredFloorVisual255 lifecycle, with GPU readback of the floor objective slot for Levels 6, 49 and 50. The test checks palette selection, same-family sprite replacement, disposal, fallback and rebinding.";
            public int checks;
            public List<Case> cases = new List<Case>();
        }
        static Report report;
        static string output;
        static IEnumerator routine;
        static double deadline;
        static GameplayHUD hud;
        static Camera camera;
        static RenderTexture target;
        static CoveredFloorVisual255 floor;
        static bool done;

        static RetryFloorHudVerification() {
            if(SessionState.GetBool(SessionKey, false)) EditorApplication.update += Tick;
        }
        public static void Run() {
            output = Environment.GetEnvironmentVariable("HOTR_RETRY_HUD_OUTPUT");
            if(string.IsNullOrEmpty(output) || !Path.GetFullPath(output).StartsWith("E:\\", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Explicit E: HOTR_RETRY_HUD_OUTPUT is required");
            SessionState.SetBool(SessionKey, true);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }
        static void Need(bool valid, string message) {
            report.checks++;
            if(!valid) throw new InvalidOperationException(message);
        }
        static Image FloorImage() {
            var goals = (List<GameObject>)typeof(GameplayHUD).GetField("goalObjects", Private).GetValue(hud);
            return goals.Single(g => g.name == "Goal floor").GetComponentsInChildren<Image>()
                .Single(image => image.transform.parent.name == "Objective artwork slot");
        }
        static void UpdateHud(LevelData level) => hud.UpdateState(level.globalLevel, level.movesProposal,
            level.goals, new BoosterInventory(), -1, false, "");
        static int Capture(string name) {
            Canvas.ForceUpdateCanvases();
            var image = FloorImage();
            Need(image.enabled && image.gameObject.activeInHierarchy && image.sprite && image.sprite.texture,
                "Floor image must have a live sprite and texture before readback");
            var corners = new Vector3[4];
            image.rectTransform.GetWorldCorners(corners);
            var lower = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            var upper = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
            int x = Mathf.Clamp(Mathf.FloorToInt(lower.x), 0, target.width - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt(lower.y), 0, target.height - 1);
            int width = Mathf.Clamp(Mathf.CeilToInt(upper.x) - x, 1, target.width - x);
            int height = Mathf.Clamp(Mathf.CeilToInt(upper.y) - y, 1, target.height - y);
            Need(width >= 12 && height >= 12, "Floor objective readback bounds must be on screen");
            var active = RenderTexture.active;
            Texture2D pixels = null;
            try {
                camera.Render();
                RenderTexture.active = target;
                pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
                pixels.ReadPixels(new Rect(x, y, width, height), 0, 0);
                pixels.Apply();
                File.WriteAllBytes(Path.Combine(output, name + ".png"), pixels.EncodeToPNG());
                int rainwater = pixels.GetPixels32().Count(p => p.a > 128 && p.g > p.r + 14 && p.b > p.g + 8 && p.b > 65);
                Need(rainwater >= width * height / 4, "Floor objective renders the blue-green rainwater artwork");
                Color32 center = pixels.GetPixel(width/2,height/2);
                Need(center.r<50 && center.g>130 && center.b>225,
                    "The objective icon uses the shared blue swatch in "+name);
                return rainwater;
            } finally {
                RenderTexture.active = active;
                if(pixels) UnityEngine.Object.Destroy(pixels);
            }
        }
        static IEnumerator Checks() {
            Need(SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null, "A real graphics device is required");
            var assets = AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
            Need(assets && assets.boards && assets.boards.levels.Length == 50, "Production gameplay UI and fifty-level binding are required");
            hud = new GameObject("Retry floor HUD verification").AddComponent<GameplayHUD>();
            hud.assets = assets;
            hud.Build();
            camera = new GameObject("Retry floor HUD camera").AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.transform.position = new Vector3(0, 0, -10);
            target = new RenderTexture(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = target;
            var canvas = hud.GetComponentInChildren<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            foreach(int number in new[] { 6, 49, 50 }) {
                var level = JsonUtility.FromJson<LevelData>(assets.boards.levels[number - 1].text);
                string unchanged = JsonUtility.ToJson(level);
                Need(level.goals.Any(g => g.family == "floor") && ConnectedFloorSurface407.EnabledFor(level),
                    "Current floor level must use the generated rainwater icon");
                var item = new Case { level = number };
                report.cases.Add(item);
                floor = new CoveredFloorVisual255(level);
                hud.CoveredFloorGoalIcon = floor.Tile;
                UpdateHud(level);
                yield return null;
                yield return null;
                Need(FloorImage().sprite == floor.Tile, "Initial objective binds the generated floor icon");
                item.initialRainwaterPixels = Capture("Level" + number + "_Initial");
                var oldIcon = floor.Tile;
                floor.Dispose();
                hud.CoveredFloorGoalIcon = null;
                floor = new CoveredFloorVisual255(level);
                hud.CoveredFloorGoalIcon = floor.Tile;
                UpdateHud(level);
                yield return null;
                yield return null;
                item.disposedIconRetired = !oldIcon;
                Need(item.disposedIconRetired, "The previous generated sprite is actually destroyed");
                item.replacementBound = FloorImage().sprite == floor.Tile;
                Need(item.replacementBound, "Same-family retry must bind the new sprite instead of the disposed icon");
                item.retryRainwaterPixels = Capture("Level" + number + "_Retry");
                Need(Math.Abs(item.initialRainwaterPixels - item.retryRainwaterPixels) <= Math.Max(4, item.initialRainwaterPixels / 20),
                    "Retry preserves the floor icon's rendered rainwater coverage");
                var sameImage = FloorImage();
                hud.CoveredFloorGoalIcon = floor.Tile;
                UpdateHud(level);
                item.unchangedSpriteRetainsSlot = ReferenceEquals(sameImage, FloorImage());
                Need(item.unchangedSpriteRetainsSlot, "Assigning the same sprite must not recreate the objective slot");
                hud.CoveredFloorGoalIcon = null;
                UpdateHud(level);
                item.fallbackBound = FloorImage().sprite == assets.Get(GameplayHUD.GoalSprite("floor"));
                Need(item.fallbackBound, "Clearing a floor icon with unchanged goal families rebinds the fallback");
                hud.CoveredFloorGoalIcon = floor.Tile;
                UpdateHud(level);
                yield return null;
                yield return null;
                Need(FloorImage().sprite == floor.Tile, "Restoring the floor icon replaces the fallback");
                item.restoredRainwaterPixels = Capture("Level" + number + "_Restored");
                Need(JsonUtility.ToJson(level) == unchanged, "HUD lifecycle must preserve the level definition");
                floor.Dispose();
                floor = null;
            }
        }
        static void Tick() {
            if(done || !EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            try {
                if(routine == null) {
                    output = Environment.GetEnvironmentVariable("HOTR_RETRY_HUD_OUTPUT");
                    Directory.CreateDirectory(output);
                    report = new Report { gpu = SystemInfo.graphicsDeviceName };
                    deadline = EditorApplication.timeSinceStartup + 90;
                    routine = Checks();
                }
                if(EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Retry floor HUD verification timed out");
                if(!routine.MoveNext()) Finish(null);
            } catch(Exception error) { Finish(error.ToString()); }
        }
        static void Finish(string error) {
            if(done) return;
            done = true;
            floor?.Dispose();
            if(hud) UnityEngine.Object.Destroy(hud.gameObject);
            if(camera) { camera.targetTexture = null; UnityEngine.Object.Destroy(camera.gameObject); }
            if(target) { target.Release(); UnityEngine.Object.Destroy(target); }
            report.error = error ?? "";
            report.status = error == null ? "PASS_RETRY_FLOOR_HUD" : "FAIL_RETRY_FLOOR_HUD";
            File.WriteAllText(Path.Combine(output, "RetryFloorHudChecks.json"), JsonUtility.ToJson(report, true));
            Debug.Log(report.status + " checks=" + report.checks + " " + report.error);
            SessionState.EraseBool(SessionKey);
            EditorApplication.update -= Tick;
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += () => EditorApplication.Exit(error == null ? 0 : 1);
        }
    }
}
#endif
