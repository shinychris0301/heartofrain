#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace HeartOfTheRain.Verification {
    public static class ChapterTwoAndroid56Build {
        const string Package="com.hotr.chaptertwo20261123",Review="Assets/HeartOfTheRain/Verification/ChapterTwoAndroid20261124/Level56",Scene=Review+"/Level056Review.unity",Key="E:/HOTR_BuildTemp/ChapterTwo20261123/qa-debug.keystore";
        [Serializable] sealed class Result {
            public string status="FAIL_LEVEL56_QA_PLAYER_EXPORT",error="",unity,generatedProject,revision=ChapterTwoAndroid56Probe.Revision,package=Package;
            public string scope="Qualified isolated Unity6 diagnostic export of canonical2022 sources. Exact56 preflight and IL2CPP/Gradle-project generation only; no APK packaging, Android/player or owner-approval claim.";
            public int versionCode=17,allowedLevel=56,levels=100,errors,warnings,loggedErrors;
        }
        public static bool IsReviewBuild(BuildReport report)=>Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_ANDROID_BUILD")=="1"&&report!=null&&report.summary.platform==BuildTarget.Android&&(report.summary.options&BuildOptions.Development)!=0&&(report.summary.options&BuildOptions.AllowDebugging)==0&&PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)==Package&&PlayerSettings.Android.bundleVersionCode==17&&PlayerSettings.Android.useCustomKeystore&&PlayerSettings.Android.keystoreName==Key&&PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android)=="HOTR_INTERNAL_LEVEL_PREVIEW264"&&EditorBuildSettings.scenes.Count(s=>s.enabled)==1&&EditorBuildSettings.scenes.Single(s=>s.enabled).path==Scene;
        public static void Run() {
            string output=Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_ANDROID_OUTPUT"),generated=Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_ANDROID_GENERATED");var result=new Result{unity=Application.unityVersion,generatedProject=generated};int exit=1;
            Application.LogCallback log=(message,stack,type)=>{if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)result.loggedErrors++;};Application.logMessageReceived+=log;
            try {
                if(Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_ANDROID_BUILD")!="1"||Application.unityVersion!="6000.3.27f1"||Path.GetFullPath(Application.dataPath)!=@"E:\HOTR_BuildTemp\ChapterTwo20261123\Game\Assets"||string.IsNullOrEmpty(output)||string.IsNullOrEmpty(generated)||!Path.GetFullPath(generated).StartsWith(@"E:\HOTR_BuildTemp\ChapterTwo20261123\Build056",StringComparison.OrdinalIgnoreCase)||Directory.Exists(generated))throw new InvalidOperationException("Explicit fresh56 export in the qualified isolated E: projection required.");
                if(!ChapterTwoAndroid56Probe.QualificationReady)throw new InvalidOperationException("Typed56 stage/window/motion qualification remains pending; preparation cannot execute.");
                var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");var routes=AssetDatabase.LoadAssetAtPath<TextAsset>(Review+"/CheckedRoutes.json");var cases=AssetDatabase.LoadAssetAtPath<TextAsset>(Review+"/CheckedCases.json");var stages=AssetDatabase.LoadAssetAtPath<TextAsset>(Review+"/CheckedStages.json");var windows=AssetDatabase.LoadAssetAtPath<TextAsset>(Review+"/CheckedWindows.json");var motion=AssetDatabase.LoadAssetAtPath<TextAsset>(Review+"/CheckedMotion.json");
                var plans=AssetDatabase.LoadAssetAtPath<TextAsset>(Review+"/CheckedPlans.json");var projection=AssetDatabase.LoadAssetAtPath<TextAsset>(Review+"/CheckedProjection.json");ChapterTwoAndroid56Preflight.Validate(ui,routes,cases,stages,windows,motion,plans,projection);
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var probe=new GameObject("Isolated Level56 review").AddComponent<ChapterTwoAndroid56Probe>();probe.uiAssets=ui;probe.checkedRoutes=routes;probe.checkedFixtures=cases;probe.checkedStages=stages;probe.checkedWindows=windows;probe.checkedMotion=motion;probe.checkedPlans=plans;probe.checkedProjection=projection;EditorSceneManager.SaveScene(scene,Scene);
                if(result.loggedErrors!=0)throw new InvalidOperationException("Probe construction logged a Unity error.");
                EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,Package);PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android,"HOTR_INTERNAL_LEVEL_PREVIEW264");PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;PlayerSettings.Android.minSdkVersion=(AndroidSdkVersions)26;PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)36;
                PlayerSettings.Android.useCustomKeystore=true;PlayerSettings.Android.keystoreName=Key;PlayerSettings.Android.keystorePass="android";PlayerSettings.Android.keyaliasName="androiddebugkey";PlayerSettings.Android.keyaliasPass="android";PlayerSettings.Android.bundleVersionCode=17;PlayerSettings.bundleVersion="0.9.175-level56-qa";PlayerSettings.productName="Golden Heart Level56 Review";PlayerSettings.companyName="HeartRainChapterTwoQA";HeartOfTheRain.App.Editor.PortraitBuildPolicy.Configure();
                EditorUserBuildSettings.buildAppBundle=false;EditorUserBuildSettings.development=true;EditorUserBuildSettings.allowDebugging=false;EditorUserBuildSettings.exportAsGoogleAndroidProject=true;
                string tools=Path.Combine(EditorApplication.applicationContentsPath,"PlaybackEngines/AndroidPlayer");
                foreach(var property in typeof(AndroidExternalToolsSettings).GetProperties(System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static).Where(p=>p.CanWrite&&p.PropertyType==typeof(bool)&&new[]{"sdkUseEmbedded","ndkUseEmbedded","jdkUseEmbedded","gradleUseEmbedded"}.Contains(p.Name)))property.SetValue(null,false);
                AndroidExternalToolsSettings.sdkRootPath=Path.Combine(tools,"SDK");AndroidExternalToolsSettings.ndkRootPath=Path.Combine(tools,"NDK");AndroidExternalToolsSettings.jdkRootPath=Path.Combine(tools,"OpenJDK");var gradle=typeof(AndroidExternalToolsSettings).GetProperty("gradlePath",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static);if(gradle!=null&&gradle.CanWrite)gradle.SetValue(null,Path.Combine(tools,"Tools/gradle"));
                AssetDatabase.SaveAssets();var build=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Scene},locationPathName=generated,target=BuildTarget.Android,options=BuildOptions.Development|BuildOptions.AcceptExternalModificationsToPlayer});result.errors=(int)build.summary.totalErrors;result.warnings=(int)build.summary.totalWarnings;
                if(build.summary.result!=BuildResult.Succeeded||result.errors!=0||result.loggedErrors!=0||!File.Exists(Path.Combine(generated,"launcher/build.gradle"))||!File.Exists(Path.Combine(generated,"unityLibrary/src/main/AndroidManifest.xml")))throw new InvalidOperationException("Exact56 IL2CPP/Gradle export or Unity error audit failed.");
                result.status="PASS_LEVEL56_QA_PLAYER_EXPORT";exit=0;
            }catch(Exception error){result.error=error.ToString();Debug.LogException(error);}finally{Application.logMessageReceived-=log;Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"UnityExportReceipt.json"),JsonUtility.ToJson(result,true));}EditorApplication.Exit(exit);
        }
    }
}
#endif
