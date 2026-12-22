#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace HeartOfTheRain.App.PreLevel.Editor
{
    public static class PreLevelReview
    {
        const string Root="Assets/HeartOfTheRain/App/PreLevel";
        static readonly string[] StartingBoosterKeys = { "Rocket", "Bomb", "RainbowOrb", "GoldenSeeker" };
        static readonly int[] StartingPowerKinds = { 4, 21, 7, 16 };
        [MenuItem("Heart of the Rain/App/M56/Open Home to Pre-level Review")]
        public static void Open()
        {
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(Root+"/Scenes/M56_Home_PreLevel.unity");
        }
        [MenuItem("Heart of the Rain/App/M56/Validate Pre-level Artwork")]
        public static void ValidateArt()
        {
            int count=0;foreach(string guid in AssetDatabase.FindAssets("t:Texture2D",new[]{Root+"/Art"}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);var t=(TextureImporter)AssetImporter.GetAtPath(path);
                if(!t.sRGBTexture||t.mipmapEnabled||t.textureCompression!=TextureImporterCompression.Uncompressed)throw new System.Exception("Home-style import mismatch: "+path);
                count++;
            }
            var a=AssetDatabase.LoadAssetAtPath<PreLevelAssets>(Root+"/PreLevelAssets.asset");
            if(!a||!a.home||!a.gameplay||!a.gameplay.boards||a.gameplay.boards.levels?.Length!=Profile.CampaignProgression.MaxSupportedLevel)throw new System.Exception("Missing Home/gameplay/level bindings.");
            ValidateStartingBoosterArt(a.gameplay.boards, i => a.Find(StartingBoosterKeys[i]));
            ValidateStartingBoosterLayout();
            Debug.Log("M56 bindings, starting booster artwork and "+count+" sprite imports pass. Inspect Play mode for actual color, font and interaction parity.");
        }
        public static void ValidateStartingBoosterArt(M46Assets boards, Func<int, Sprite> portrait)
        {
            var presentation = new BoardPresentation { columns = StartingPowerKinds.Length, rows = 1 };
            var snapshot = new BoardSnapshot
            {
                pieces = StartingPowerKinds.Select((kind, i) => new Piece { id = i + 1, x = i, family = "power", power = kind }).ToArray(),
                goals = Array.Empty<Goal>()
            };
            var draws = presentation.SampleLive(null, snapshot, 0, 0);
            using (var bank = new M46AtlasBank(boards))
            {
                for (int i = 0; i < StartingBoosterKeys.Length; i++)
                {
                    var expected = bank.Get(draws.Single(draw => draw.pieceId == i + 1));
                    var actual = portrait(i);
                    if (expected) bank.RetainExternalTexture(expected.texture);
                    if (!actual || !expected || actual.rect.size != expected.rect.size ||
                        !SourcePixels(actual).SequenceEqual(SourcePixels(expected)))
                        throw new InvalidOperationException(StartingBoosterKeys[i] + " must match the gameplay idle crop.");
                }
            }
        }

        static Color[] SourcePixels(Sprite sprite)
        {
            // Read authored PNGs so platform-specific atlas compression cannot
            // obscure a wrong source image or frame.
            string path = AssetDatabase.GetAssetPath(sprite.texture);
            var png = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                if (!png.LoadImage(File.ReadAllBytes(path)))
                    throw new InvalidOperationException("Could not decode " + path);
                Rect rect = sprite.rect;
                return png.GetPixels((int)rect.x, (int)rect.y, (int)rect.width, (int)rect.height);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(png);
            }
        }

        static void ValidateStartingBoosterLayout()
        {
            foreach (bool retry in new[] { false, true })
            {
                var frame = PreLevelLayout.Build(393, 852, new PreLevelViewData { retry = retry });
                for (int i = 0; i < StartingBoosterKeys.Length; i++)
                {
                    var icon = frame.elements.Find(element => element.id == "booster-" + i + "-icon");
                    if (icon == null || icon.asset != StartingBoosterKeys[i] || !icon.preserveAspect)
                        throw new InvalidOperationException("Pre-level booster slot " + i + " must show " + StartingBoosterKeys[i] + ".");
                }
            }
        }
        [MenuItem("Heart of the Rain/App/M56/Capture Actual Game View")]
        public static void Capture()
        {
            if(!Application.isPlaying){Debug.LogWarning("Enter Play mode and open the pre-level modal first.");return;}
            string dir=Path.GetFullPath("../ReviewCaptures");Directory.CreateDirectory(dir);
            string path=Path.Combine(dir,"M56_GameView_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss")+".png");
            ScreenCapture.CaptureScreenshot(path);Debug.Log("Queued actual Game view capture: "+path);
        }
    }
    public sealed class PreLevelArtImportPolicy:AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if(!assetPath.StartsWith("Assets/HeartOfTheRain/App/PreLevel/Art/",System.StringComparison.Ordinal))return;
            var t=(TextureImporter)assetImporter;t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;
            t.sRGBTexture=true;t.mipmapEnabled=false;t.alphaIsTransparency=true;t.textureCompression=TextureImporterCompression.Uncompressed;t.crunchedCompression=false;
            t.npotScale=TextureImporterNPOTScale.None;t.maxTextureSize=2048;t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;
            foreach(string name in new[]{"Android","iPhone","Standalone"}){var p=t.GetPlatformTextureSettings(name);p.overridden=false;t.SetPlatformTextureSettings(p);}
            // Owner-approved Android ASTC for the textures listed in AndroidArtCompression.json (review 291 step 4).
            HeartOfTheRain.App.UIClarity.AndroidArtCompression.Apply(t,assetPath);
        }
    }
    [CustomEditor(typeof(HomeLevelFlow))]
    public sealed class FlowInspector:UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();if(!Application.isPlaying)return;var flow=(HomeLevelFlow)target;
            if(GUILayout.Button("Open current level preview"))flow.Open(flow.home.State.currentLevel);
            if(GUILayout.Button("Return Home (review only)"))flow.ReturnHomeForReview();
            EditorGUILayout.HelpBox("Home → pre-level → gameplay includes M57 settings when settingsAssets is assigned. M58 provides the designed life-loss confirmation when endLevelAssets is assigned. M59 opens Try Again automatically after confirmed exit. Reward settlement and persistent inventory remain future milestones. Initial stock and rewards are review values.",MessageType.Info);
        }
    }
}
#endif
