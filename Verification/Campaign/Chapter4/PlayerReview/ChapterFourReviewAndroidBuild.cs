using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class ChapterFourReviewAndroidBuild
{
    public static void Run()
    {
        string work = Environment.GetEnvironmentVariable("HOTR_CH4_QA_OUT");
        if (string.IsNullOrEmpty(work) || !Path.GetFullPath(work).StartsWith(@"F:\", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Set an F: output directory.");
        string sdk = Path.Combine(EditorApplication.applicationContentsPath,"PlaybackEngines","AndroidPlayer");
        var toolPaths = new System.Collections.Generic.Dictionary<string,string> {
            ["sdkRootPath"]=Path.Combine(sdk,"SDK"), ["ndkRootPath"]=Path.Combine(sdk,"NDK"),
            ["jdkRootPath"]=Path.Combine(sdk,"OpenJDK"), ["gradlePath"]=Path.Combine(sdk,"Tools","gradle")
        };
        var paths=typeof(AndroidExternalToolsSettings).GetProperties(BindingFlags.Public|BindingFlags.Static)
            .Where(p=>p.CanRead && p.CanWrite && (toolPaths.ContainsKey(p.Name) || p.Name=="gradleUseEmbedded"))
            .ToDictionary(p=>p,p=>p.GetValue(null));
        try
        {
            foreach(var p in paths.Keys)
                p.SetValue(null,toolPaths.TryGetValue(p.Name,out string value)?(object)value:true);
            Build(work);
        }
        finally { foreach(var setting in paths)setting.Key.SetValue(null,setting.Value); }
    }

    static void Build(string work)
    {
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.heartoftherain.chapter4review");
        PlayerSettings.bundleVersion = "0.9.214-review";
        PlayerSettings.Android.bundleVersionCode = int.Parse(Environment.GetEnvironmentVariable("HOTR_CH4_QA_CODE") ?? "1");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)34;
        PlayerSettings.Android.useCustomKeystore = false;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.Mono2x);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.OpenGLES3});
        EditorUserBuildSettings.buildAppBundle=false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject=true;
        string export=Path.Combine(work,"GeneratedGradle");
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),
            target=BuildTarget.Android, locationPathName=export,
            options=BuildOptions.Development
        });
        if (report.summary.result!=BuildResult.Succeeded)
            throw new BuildFailedException("Android review build failed: "+report.summary.result);
        Debug.Log("CHAPTER4_ANDROID_EXPORT_PASS "+export);
    }
}

