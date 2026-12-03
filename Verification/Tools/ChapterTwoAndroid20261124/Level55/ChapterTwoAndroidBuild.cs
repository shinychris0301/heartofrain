#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class ChapterTwoAndroidBuild
    {
        const string Package = "com.hotr.chaptertwo20261123";
        const string Scene = "Assets/HeartOfTheRain/Verification/ChapterTwoAndroid20261123/Level055Review.unity";
        const string Replays = "Assets/HeartOfTheRain/Verification/ChapterTwoAndroid20261123/CheckedReplays.json";
        const string RetryReplays = "Assets/HeartOfTheRain/Verification/ChapterTwoAndroid20261123/CheckedRetryReplays.json";
        const string TurtleFixtures = "Assets/HeartOfTheRain/Verification/ChapterTwoAndroid20261123/CheckedTurtleFixtures.json";
        const string Key = "E:/HOTR_BuildTemp/ChapterTwo20261123/qa-debug.keystore";
        [Serializable] sealed class Result
        {
            public string status = "FAIL_ANDROID_QA_BUILD", error = "", unity, package = Package, apk, sha256;
            public string scope = "Isolated qualified Unity6 build projection of canonical Unity2022 sources. Interactive Level55-only diagnostic scene, fresh debug-signed package. No Level56 testing, shipping or provider-enabled release.";
            public string revision=ChapterTwoAndroidProbe.Revision,checkedReplaysSHA256, checkedRetryReplaysSHA256,checkedTurtleFixturesSHA256;
            public int errors, warnings,loggedErrors, levels, allowedLevel = 55,versionCode=12;
            public long bytes;
        }
        public static bool IsReviewBuild(BuildReport report) =>
            Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_ANDROID_BUILD") == "1" &&
            report != null && report.summary.platform == BuildTarget.Android &&
            (report.summary.options & BuildOptions.Development) != 0 &&
            (report.summary.options & BuildOptions.AllowDebugging) == 0 &&
            PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) == Package &&
            PlayerSettings.Android.useCustomKeystore && PlayerSettings.Android.keystoreName == Key &&
            PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android) == "HOTR_INTERNAL_LEVEL_PREVIEW264" &&
            EditorBuildSettings.scenes.Count(scene => scene.enabled) == 1 &&
            EditorBuildSettings.scenes.Single(scene => scene.enabled).path == Scene;

        public static void Run()
        {
            string output = Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_ANDROID_OUTPUT");
            string apk = Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_ANDROID_APK");
            var result = new Result { unity = Application.unityVersion, apk = apk };
            Application.LogCallback observeLog=(message,stack,type)=>{if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)result.loggedErrors++;};
            Application.logMessageReceived+=observeLog;
            int exit = 1;
            try
            {
                if (Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_ANDROID_BUILD") != "1" ||
                    Application.unityVersion != "6000.3.27f1" ||
                    !Path.GetFullPath(Application.dataPath).StartsWith(@"E:\HOTR_BuildTemp\ChapterTwo20261123\", StringComparison.OrdinalIgnoreCase) ||
                    string.IsNullOrEmpty(apk) || !Path.GetFullPath(apk).StartsWith(@"E:\", StringComparison.OrdinalIgnoreCase) || File.Exists(apk))
                    throw new InvalidOperationException("Explicit fresh isolated E: QA build required.");
                var ui = AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
                if (!ui || !ui.boards || ui.boards.levels.Length != 100) throw new InvalidOperationException("Current100-level bank missing.");
                result.levels = ui.boards.levels.Length;
                var replays = AssetDatabase.LoadAssetAtPath<TextAsset>(Replays);
                var retryReplays = AssetDatabase.LoadAssetAtPath<TextAsset>(RetryReplays);
                var turtleFixtures=AssetDatabase.LoadAssetAtPath<TextAsset>(TurtleFixtures);
                if (!replays || !retryReplays||!turtleFixtures) throw new InvalidOperationException("Fresh Level55 clear routes and labelled Turtle fixtures required.");
                if(!ChapterTwoAndroidProbe.VaultQualificationReady)throw new InvalidOperationException("Level55 native Vault/item ownership/render qualification is still pending.");
                ChapterTwoAndroidProbeVerification.ValidateInputs(ui, replays, retryReplays,turtleFixtures);
                using (var hash = SHA256.Create())
                    result.checkedReplaysSHA256 = BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(Replays))).Replace("-", "").ToLowerInvariant();
                using (var hash = SHA256.Create())
                    result.checkedRetryReplaysSHA256 = BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(RetryReplays))).Replace("-", "").ToLowerInvariant();
                using (var hash = SHA256.Create())
                    result.checkedTurtleFixturesSHA256 = BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(TurtleFixtures))).Replace("-", "").ToLowerInvariant();
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var probe = new GameObject("Isolated Level55 interactive review").AddComponent<ChapterTwoAndroidProbe>();
                probe.uiAssets = ui;
                probe.checkedReplays = replays;
                probe.checkedRetryReplays = retryReplays;
                probe.checkedTurtleFixtures=turtleFixtures;
                EditorSceneManager.SaveScene(scene, Scene);
                if(result.loggedErrors!=0)throw new InvalidOperationException("Probe construction logged a Unity error; the QA player must not be packaged.");
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Package);
                PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android, "HOTR_INTERNAL_LEVEL_PREVIEW264");
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26;
                PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
                PlayerSettings.Android.useCustomKeystore = true; PlayerSettings.Android.keystoreName = Key;
                PlayerSettings.Android.keystorePass = "android"; PlayerSettings.Android.keyaliasName = "androiddebugkey";
                PlayerSettings.Android.keyaliasPass = "android";
                PlayerSettings.productName = "Golden Heart Level55 Review"; PlayerSettings.companyName = "HeartRainChapterTwoQA";
                PlayerSettings.bundleVersion = "0.9.171-level55-vault-turtles-qa"; PlayerSettings.Android.bundleVersionCode = 12;
                HeartOfTheRain.App.Editor.PortraitBuildPolicy.Configure();
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.development = true;
                EditorUserBuildSettings.allowDebugging = false;
                string tools = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines/AndroidPlayer");
                foreach (var property in typeof(AndroidExternalToolsSettings).GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                    .Where(property => property.CanWrite && property.PropertyType == typeof(bool) && new[] { "sdkUseEmbedded", "ndkUseEmbedded", "jdkUseEmbedded", "gradleUseEmbedded" }.Contains(property.Name)))
                    property.SetValue(null, false);
                AndroidExternalToolsSettings.sdkRootPath = Path.Combine(tools, "SDK");
                AndroidExternalToolsSettings.ndkRootPath = Path.Combine(tools, "NDK");
                AndroidExternalToolsSettings.jdkRootPath = Path.Combine(tools, "OpenJDK");
                var gradle = typeof(AndroidExternalToolsSettings).GetProperty("gradlePath", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                if (gradle != null && gradle.CanWrite) gradle.SetValue(null, Path.Combine(tools, "Tools/gradle"));
                AssetDatabase.SaveAssets();
                var build = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene },
                    locationPathName = apk, target = BuildTarget.Android, options = BuildOptions.Development });
                result.errors = (int)build.summary.totalErrors; result.warnings = (int)build.summary.totalWarnings;
                if (build.summary.result != BuildResult.Succeeded || result.errors != 0||result.loggedErrors!=0) throw new InvalidOperationException("Android QA build or Unity error audit failed.");
                using (var hash = SHA256.Create()) using (var file = File.OpenRead(apk))
                    result.sha256 = BitConverter.ToString(hash.ComputeHash(file)).Replace("-", "").ToLowerInvariant();
                result.bytes = new FileInfo(apk).Length; result.status = "PASS_ANDROID_QA_BUILD"; exit = 0;
            }
            catch (Exception error) { result.error = error.ToString(); Debug.LogException(error); }
            finally
            {
                Application.logMessageReceived-=observeLog;
                Directory.CreateDirectory(output);
                File.WriteAllText(Path.Combine(output, "BuildReceipt.json"), JsonUtility.ToJson(result, true));
            }
            EditorApplication.Exit(exit);
        }
    }
}
#endif
