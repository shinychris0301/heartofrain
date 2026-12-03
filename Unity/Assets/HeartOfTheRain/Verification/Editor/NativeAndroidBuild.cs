#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class NativeAndroidBuild
    {
        [Serializable] sealed class ToolPreference
        {
            public string key, value; public bool exists, boolean, enabled;
        }
        [Serializable] sealed class ToolSnapshot
        {
            public ToolPreference[] entries;
        }
        static ToolPreference[] ReadToolPreferences() => new[] {
            "SdkUseEmbedded", "NdkUseEmbedded", "JdkUseEmbedded", "GradleUseEmbedded",
            "AndroidSdkRoot", "AndroidNdkRootR23B", "Jdk11Path", "GradlePath"
        }.Select(key => new ToolPreference {
            key = key, exists = EditorPrefs.HasKey(key), boolean = key.EndsWith("UseEmbedded", StringComparison.Ordinal),
            enabled = key.EndsWith("UseEmbedded", StringComparison.Ordinal) && EditorPrefs.GetBool(key),
            value = key.EndsWith("UseEmbedded", StringComparison.Ordinal) ? "" : EditorPrefs.GetString(key)
        }).ToArray();
        static void RestoreToolPreferences(ToolPreference[] entries)
        {
            foreach (var entry in entries)
            {
                if (!entry.exists) EditorPrefs.DeleteKey(entry.key);
                else if (entry.boolean) EditorPrefs.SetBool(entry.key, entry.enabled);
                else EditorPrefs.SetString(entry.key, entry.value);
            }
        }
        [Serializable] sealed class Report
        {
            public string status, utc, unity, output, error;
            public string scope = "Internal development APK using Launch then the supplied first-start scene; no store signing, publishing or physical-device certification.";
            public int errors, warnings;
            public long bytes;
            public string productName;
            public bool showSplashScreen, showUnityLogo, hasProLicense;
            public bool toolPreferencesRestored = true;
        }
        public static void Run() => Build(false);
        // Non-development build: DEVELOPMENT_BUILD is undefined, so every
        // review/QA script behind that guard must compile out cleanly. It uses
        // the same internal identifier and signing; it is not a store release.
        public static void RunRelease() => Build(true);
        static void Build(bool release)
        {
            string failed = release ? "FAIL_ANDROID_RELEASE_COMPILE_BUILD" : "FAIL_ANDROID_DEVELOPMENT_BUILD";
            string passed = release ? "PASS_ANDROID_RELEASE_COMPILE_BUILD" : "PASS_ANDROID_DEVELOPMENT_BUILD";
            var report = new Report { utc = DateTime.UtcNow.ToString("o"), unity = Application.unityVersion, status = failed };
            if (release) report.scope = "Internal non-development APK proving the release compile (review/QA scripts excluded) using Launch then the supplied first-start scene; same internal identifier and signing as the development build; not a store release.";
            string explicitOutput = Environment.GetEnvironmentVariable("HOTR_NATIVE_ANDROID_OUT");
            string root = Path.GetFullPath(string.IsNullOrEmpty(explicitOutput) ? "../Verification/Evidence/Native" : explicitOutput);
            Directory.CreateDirectory(root);
            string appId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            string company = PlayerSettings.companyName, product = PlayerSettings.productName;
            var backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android);
            var architectures = PlayerSettings.Android.targetArchitectures;
            bool appBundle = EditorUserBuildSettings.buildAppBundle;
            bool customKeystore = PlayerSettings.Android.useCustomKeystore;
            string keystore = PlayerSettings.Android.keystoreName, alias = PlayerSettings.Android.keyaliasName;
            string keystorePassword = PlayerSettings.Android.keystorePass, aliasPassword = PlayerSettings.Android.keyaliasPass;
            Dictionary<PropertyInfo, object> savedTools = null;
            ToolPreference[] savedToolPreferences = null;
            try
            {
                if (Application.unityVersion != "2022.3.62f3") throw new InvalidOperationException("Wrong editor version.");
                if (Environment.GetEnvironmentVariable("HOTR_NATIVE_ANDROID_PINNED_TOOLS") == "1")
                {
                    savedToolPreferences = ReadToolPreferences();
                    File.WriteAllText(Path.Combine(root, "Android_Tool_Preferences_before.json"), JsonUtility.ToJson(new ToolSnapshot { entries = savedToolPreferences }, true));
                    var tools = typeof(AndroidExternalToolsSettings).GetProperties(BindingFlags.Public | BindingFlags.Static)
                        .Where(p => p.CanRead && p.CanWrite && new[] { "sdkRootPath", "ndkRootPath", "jdkRootPath", "gradlePath", "sdkUseEmbedded", "ndkUseEmbedded", "jdkUseEmbedded", "gradleUseEmbedded" }.Contains(p.Name)).ToArray();
                    savedTools = tools.ToDictionary(p => p, p => p.GetValue(null));
                    File.WriteAllText(Path.Combine(root, "Android_Tool_API_before.json"), JsonUtility.ToJson(new ToolSnapshot {
                        entries = savedTools.Select(pair => new ToolPreference { key = pair.Key.Name, value = Convert.ToString(pair.Value),
                            exists = true, boolean = pair.Key.PropertyType == typeof(bool), enabled = pair.Value is bool && (bool)pair.Value }).ToArray()
                    }, true));
                    string toolchain = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines/AndroidPlayer");
                    foreach (var tool in tools.Where(p => p.PropertyType == typeof(bool))) tool.SetValue(null, false);
                    string sdk = Environment.GetEnvironmentVariable("HOTR_NATIVE_ANDROID_SDK");
                    if (string.IsNullOrEmpty(sdk) || !Path.GetFullPath(sdk).StartsWith("E:\\", StringComparison.OrdinalIgnoreCase) || !Directory.Exists(sdk))
                        throw new InvalidOperationException("Select an existing E: copy of the pinned Android SDK.");
                    AndroidExternalToolsSettings.sdkRootPath = Path.GetFullPath(sdk);
                    AndroidExternalToolsSettings.ndkRootPath = Path.Combine(toolchain, "NDK");
                    AndroidExternalToolsSettings.jdkRootPath = Path.Combine(toolchain, "OpenJDK");
                    var gradle = tools.FirstOrDefault(p => p.Name == "gradlePath");
                    if (gradle != null) gradle.SetValue(null, Path.Combine(toolchain, "Tools/gradle"));
                    File.WriteAllText(Path.Combine(root, "Android_Tool_API_selected.json"), JsonUtility.ToJson(new ToolSnapshot {
                        entries = tools.Select(property => new ToolPreference { key = property.Name, value = Convert.ToString(property.GetValue(null)),
                            exists = true, boolean = property.PropertyType == typeof(bool), enabled = property.PropertyType == typeof(bool) && (bool)property.GetValue(null) }).ToArray()
                    }, true));
                }
                if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                    throw new InvalidOperationException("Install Android Build Support and matching SDK/NDK/OpenJDK first.");
                PlayerSettings.companyName = "Heart of the Rain";
                // Keep the approved visible name. Package identity remains the
                // internal verification ID; localization must not fork saves.
                report.productName = PlayerSettings.productName;
                report.showSplashScreen = PlayerSettings.SplashScreen.show;
                report.showUnityLogo = PlayerSettings.SplashScreen.showUnityLogo;
                report.hasProLicense = UnityEditorInternal.InternalEditorUtility.HasPro();
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.heartoftherain.verification");
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                string debugKey = Environment.GetEnvironmentVariable("HOTR_NATIVE_ANDROID_DEBUG_KEY");
                if (!string.IsNullOrEmpty(debugKey))
                {
                    debugKey = Path.GetFullPath(debugKey);
                    if (!debugKey.StartsWith("E:\\", StringComparison.OrdinalIgnoreCase) || !File.Exists(debugKey))
                        throw new InvalidOperationException("Explicit internal debug keystore must exist on E:.");
                    PlayerSettings.Android.useCustomKeystore = true;
                    PlayerSettings.Android.keystoreName = debugKey;
                    PlayerSettings.Android.keyaliasName = "androiddebugkey";
                    PlayerSettings.Android.keystorePass = "android";
                    PlayerSettings.Android.keyaliasPass = "android";
                }
                EditorUserBuildSettings.buildAppBundle = false;
                string filename = release ? "HeartOfTheRain_ReleaseCompile.apk" : "HeartOfTheRain_Development.apk";
                report.output = Path.GetFullPath(string.IsNullOrEmpty(explicitOutput) ? Path.Combine("Builds/Verification", filename) : Path.Combine(root, filename));
                Directory.CreateDirectory(Path.GetDirectoryName(report.output));
                var build = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    scenes = new[] { HeartOfTheRain.App.Launch.LaunchPage.ScenePath, HeartOfTheRain.App.Launch.LaunchPage.GameScenePath },
                    locationPathName = report.output, target = BuildTarget.Android,
                    options = release ? BuildOptions.None : BuildOptions.Development | BuildOptions.AllowDebugging
                });
                report.errors = (int)build.summary.totalErrors;
                report.warnings = (int)build.summary.totalWarnings;
                report.bytes = (long)build.summary.totalSize;
                if (build.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("Android build result: " + build.summary.result);
                report.status = passed;
            }
            catch (Exception ex) { report.error = ex.ToString(); }
            finally
            {
                PlayerSettings.companyName = company; PlayerSettings.productName = product;
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, appId);
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, backend);
                PlayerSettings.Android.targetArchitectures = architectures;
                EditorUserBuildSettings.buildAppBundle = appBundle;
                PlayerSettings.Android.useCustomKeystore = customKeystore;
                PlayerSettings.Android.keystoreName = keystore; PlayerSettings.Android.keyaliasName = alias;
                PlayerSettings.Android.keystorePass = keystorePassword; PlayerSettings.Android.keyaliasPass = aliasPassword;
                if (savedToolPreferences != null)
                {
                    try
                    {
                        // EditorPrefs preserves the original raw choices even
                        // when a newer editor's SDK path fails 2022 validation.
                        RestoreToolPreferences(savedToolPreferences);
                        var restored = ReadToolPreferences();
                        report.toolPreferencesRestored = JsonUtility.ToJson(new ToolSnapshot { entries = restored }) == JsonUtility.ToJson(new ToolSnapshot { entries = savedToolPreferences });
                        File.WriteAllText(Path.Combine(root, "Android_Tool_Preferences_after.json"), JsonUtility.ToJson(new ToolSnapshot { entries = restored }, true));
                        if (!report.toolPreferencesRestored) { report.status = failed; report.error += "\nAndroid tool preferences were not restored."; }
                    }
                    catch (Exception restoration)
                    {
                        report.status = failed; report.toolPreferencesRestored = false;
                        report.error += "\nAndroid tool preference restoration failed: " + restoration.Message;
                    }
                }
                File.WriteAllText(Path.Combine(root, release ? "Android_Release_Build.json" : "Android_Build.json"), JsonUtility.ToJson(report, true));
            }
            if (Application.isBatchMode) EditorApplication.Exit(report.status.StartsWith("PASS", StringComparison.Ordinal) ? 0 : 1);
        }
    }
}
#endif
