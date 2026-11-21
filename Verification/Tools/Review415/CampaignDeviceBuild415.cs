#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class CampaignDeviceBuild415 {
        const string Folder="Assets/HeartOfTheRain/Verification/Review415/",Scene=Folder+"Campaign415Device.unity";
        static string Package=>Environment.GetEnvironmentVariable("HOTR_REVIEW415_PACKAGE")??"com.heartoftherain.review415";
        static bool IsIsolatedPackage=>Package=="com.heartoftherain.review415"||Package=="com.heartoftherain.review415fresh";
        public static bool IsReviewBuild(BuildReport report)=>
            Environment.GetEnvironmentVariable("HOTR_REVIEW415_BUILD")=="1"&&IsIsolatedPackage&&report!=null&&
            report.summary.platform==BuildTarget.Android&&(report.summary.options&BuildOptions.Development)!=0&&
            (report.summary.options&BuildOptions.AllowDebugging)==0&&PlayerSettings.Android.useCustomKeystore&&
            PlayerSettings.Android.keystoreName=="E:/HOTR_BuildTemp/Review415/review415-debug.keystore"&&
            PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)==Package&&
            PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android)=="HOTR_INTERNAL_LEVEL_PREVIEW264"&&
            EditorBuildSettings.scenes.Count(s=>s.enabled)==1&&EditorBuildSettings.scenes.Any(s=>s.enabled&&s.path==Scene);
        public static void Prepare(){
            if(Environment.GetEnvironmentVariable("HOTR_REVIEW415_BUILD")!="1"||!IsIsolatedPackage)throw new InvalidOperationException("Explicit isolated QA preparation required");
            var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
            var paths=AssetDatabase.LoadAssetAtPath<TextAsset>(Folder+"CheckedRoutes415.json");
            if(!ui||!paths)throw new InvalidOperationException("Current campaign or checked routes missing");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var host=new GameObject("Isolated Level 9 obstacle review").AddComponent<FourTileDeviceReview415>();
            host.uiAssets=ui;host.checkedRoutes=paths;host.referenceFixture=AssetDatabase.LoadAssetAtPath<TextAsset>(Folder+"ReferenceFixture415.json");if(!host.referenceFixture)throw new InvalidOperationException("Controlled reference fixture missing");
            EditorSceneManager.SaveScene(scene,Scene);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,Package);
            PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android,"HOTR_INTERNAL_LEVEL_PREVIEW264");
            PlayerSettings.Android.useCustomKeystore=true;
            PlayerSettings.Android.keystoreName="E:/HOTR_BuildTemp/Review415/review415-debug.keystore";
            PlayerSettings.Android.keystorePass="android";PlayerSettings.Android.keyaliasName="androiddebugkey";
            PlayerSettings.Android.keyaliasPass="android";PlayerSettings.bundleVersion="0.9.170-review415";PlayerSettings.productName="Golden Heart - Level 9 Test";
            PlayerSettings.Android.bundleVersionCode=1;PlayerSettings.Android.minSdkVersion=(AndroidSdkVersions)26;
            PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)36;
            EditorUserBuildSettings.development=true;EditorUserBuildSettings.allowDebugging=false;
            AssetDatabase.SaveAssets();EditorApplication.Exit(0);
        }
        [Serializable] sealed class Receipt {public string status,error,package,apkSha256;public int errors,warnings;public long bytes;}
        public static void Build(){
            var receipt=new Receipt{status="FAILED_ISOLATED_REVIEW415",package=Package};int exit=1;
            string output=Environment.GetEnvironmentVariable("HOTR_REVIEW415_BUILD_OUT"),apk=Environment.GetEnvironmentVariable("HOTR_REVIEW415_APK");
            try{
                if(Environment.GetEnvironmentVariable("HOTR_REVIEW415_BUILD")!="1"||string.IsNullOrEmpty(apk)||
                    !Path.GetFullPath(apk).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase)||File.Exists(apk))throw new InvalidOperationException("New E: QA artifact required");
                PlayerSettings.Android.keystorePass="android";PlayerSettings.Android.keyaliasPass="android";
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Scene},locationPathName=apk,target=BuildTarget.Android,options=BuildOptions.Development});
                receipt.errors=(int)report.summary.totalErrors;receipt.warnings=(int)report.summary.totalWarnings;
                if(report.summary.result!=BuildResult.Succeeded||receipt.errors!=0)throw new InvalidOperationException("QA build failed");
                using(var sha=SHA256.Create())using(var stream=File.OpenRead(apk))receipt.apkSha256=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
                receipt.bytes=new FileInfo(apk).Length;receipt.status="PASS_ISOLATED_REVIEW415";exit=0;
            }catch(Exception e){receipt.error=e.ToString();}
            Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"BuildReceipt.json"),JsonUtility.ToJson(receipt,true));
            EditorApplication.Exit(exit);
        }
    }
}
#endif
