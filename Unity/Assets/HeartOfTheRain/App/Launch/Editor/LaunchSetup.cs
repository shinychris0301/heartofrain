#if UNITY_EDITOR
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Launch;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HeartOfTheRain.App.Launch.Editor
{
    public static class LaunchSetup
    {
        public const string Art="Assets/HeartOfTheRain/App/Launch/Art/";
        public const string LoadingPath=Art+"GoldenHeart_Loading.png";
        // Retained for archived Russian launch verification; not bound in this scene.
        public const string TitlePath=Art+"Title_Logo_RU_R1.png";
        public const string LogoEnglishPath=Art+"GoldenHeart_Logo.png";
        public const string LogoRussianPath=Art+"GoldenHeart_Logo_RU.png";
        // Unity 6 marks these slots obsolete, but they remain part of the
        // approved Android launcher configuration. Keep their existing values.
#pragma warning disable CS0618
        public static PlatformIconKind LegacyIconKind=>AndroidPlatformIconKind.Legacy;
#pragma warning restore CS0618
        public static void Configure()
        {
            foreach(var name in new[]{"App_Icon_R1","App_Icon_Adaptive_Foreground_R6","App_Icon_Adaptive_Background_R6","GoldenHeart_Loading","GoldenHeart_Logo","GoldenHeart_Logo_RU"})
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(Art+name+".png");
                importer.textureType=TextureImporterType.Default;importer.sRGBTexture=true;importer.mipmapEnabled=false;importer.isReadable=false;
                importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.alphaIsTransparency=name=="App_Icon_Adaptive_Foreground_R6"||name.StartsWith("GoldenHeart_Logo");
                if(name=="GoldenHeart_Loading")
                {
                    // The opaque painting fills the screen. Preserve its source pixels on Android.
                    var android=importer.GetPlatformTextureSettings("Android");
                    android.overridden=true;
                    android.maxTextureSize=importer.maxTextureSize;
                    android.format=TextureImporterFormat.RGB24;
                    android.textureCompression=TextureImporterCompression.Uncompressed;
                    android.compressionQuality=100;
                    android.crunchedCompression=false;
                    importer.SetPlatformTextureSettings(android);
                }
                importer.SaveAndReimport();
            }
            ConfigureIcons();
            // No scene or first-run routing change is required for a launcher icon.
            Directory.CreateDirectory(Path.GetDirectoryName(LaunchPage.ScenePath));
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=new GameObject("Launch camera").AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.035f,.085f,.16f);camera.orthographic=true;
            var launch=new GameObject("Golden Heart Launch").AddComponent<LaunchPage>();
            launch.keyArt=AssetDatabase.LoadAssetAtPath<Texture2D>(LoadingPath);
            // Binding both localized 1280x640 marks in the first scene stalled
            // Unity's Android async scene reader before Awake on realme and LDPlayer.
            // The Russian release mark is sufficient for this RuStore launch.
            launch.logoEnglish=null;
            launch.logoRussian=AssetDatabase.LoadAssetAtPath<Texture2D>(LogoRussianPath);
            launch.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/HeartOfTheRain/App/Profile/Art/ProfileBlack.ttf");
            BindLoadingBar(launch);
            EditorSceneManager.SaveScene(scene,LaunchPage.ScenePath);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(LaunchPage.ScenePath,true)}.Concat(EditorBuildSettings.scenes.Where(s=>s.path!=LaunchPage.ScenePath)).ToArray();
            AssetDatabase.SaveAssets();
        }
        public static void ConfigureIcons()
        {
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"App_Icon_R1.png");
            var foreground=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"App_Icon_Adaptive_Foreground_R6.png");
            var background=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"App_Icon_Adaptive_Background_R6.png");
            if(!icon||!foreground||!background)throw new System.InvalidOperationException("Android launcher icon textures are missing.");
#pragma warning disable CS0618
            foreach(var kind in new[]{AndroidPlatformIconKind.Legacy,AndroidPlatformIconKind.Round})
#pragma warning restore CS0618
            {
                var slots=PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android,kind);
                foreach(var slot in slots)slot.SetTexture(icon);
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android,kind,slots);
            }
            var adaptiveKind=AndroidPlatformIconKind.Adaptive;
            var adaptiveSlots=PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android,adaptiveKind);
            foreach(var slot in adaptiveSlots)
            {
                if(slot.maxLayerCount!=2)throw new System.InvalidOperationException("Expected two layers in every Android adaptive icon slot.");
                slot.SetTextures(foreground,background);
            }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android,adaptiveKind,adaptiveSlots);
            AssetDatabase.SaveAssets();
        }
        public static void ConfigureLoadingBar()
        {
            var scene=EditorSceneManager.OpenScene(LaunchPage.ScenePath);
            BindLoadingBar(Object.FindFirstObjectByType<LaunchPage>());
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
        static void BindLoadingBar(LaunchPage launch)
        {
            launch.loadingTrack=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"Loading_Track.png");
            launch.loadingFill=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"Loading_Fill.png");
            launch.loadingFrame=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"Loading_Frame.png");
            if(!launch.loadingTrack||!launch.loadingFill||!launch.loadingFrame)throw new System.InvalidOperationException("Missing loading-bar sprites.");
        }
    }
}
#endif
