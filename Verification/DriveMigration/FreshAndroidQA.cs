// Copied into the disposable project's Assets/Editor by BuildAndroid.py.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class FreshAndroidQA
{
    public static void Export()
    {
        string run = Environment.GetEnvironmentVariable("HOTR_FRESH_QA");
        if (string.IsNullOrEmpty(run) ||
            !string.Equals(Path.GetFullPath(Path.Combine(run, "Game", "Assets")),
                           Path.GetFullPath(Application.dataPath), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected a disposable QA project.");
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0 || !scenes[0].EndsWith("/Launch.unity", StringComparison.Ordinal))
            throw new BuildFailedException("Missing launch scene.");
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.heartoftherain.migration500");
        PlayerSettings.bundleVersion += "-migration";
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.Android.useCustomKeystore = false;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)34;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.Mono2x);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject = true;
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = scenes, target = BuildTarget.Android, options = BuildOptions.Development,
            locationPathName = Path.Combine(run, "GeneratedGradle")
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException("QA export failed " + report.summary.result);
        Debug.Log("FRESH_ANDROID_EXPORT_PASS " + Application.unityVersion + " " + string.Join(", ", scenes));
    }
}
