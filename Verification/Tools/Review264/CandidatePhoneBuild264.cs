#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    // Only copied into the disposable Review264 clone. A different package ID
    // protects the owner's installed production game and its saved profile.
    public static class CandidatePhoneBuild264 {
        [Serializable] sealed class Receipt {
            public string status="FAIL_PHONE_PREVIEW264",package="com.heartoftherain.candidate264",apkSha256,error="";
            public int versionCode=1,errors=-1,warnings=-1;
            public long bytes;
            public bool development=true,customSigning=false;
        }
        static string Hash(string path){
            using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant();
        }
        public static void Run(){
            var result=new Receipt();int exit=1;
            string apk=Environment.GetEnvironmentVariable("HOTR_REVIEW264_PHONE_APK");
            string output=Environment.GetEnvironmentVariable("HOTR_REVIEW264_PHONE_OUT");
            try {
                if(Environment.GetEnvironmentVariable("HOTR_REVIEW264_PHONE")!="1"||
                   string.IsNullOrEmpty(apk)||string.IsNullOrEmpty(output)||File.Exists(apk)||
                   !Path.GetFullPath(apk).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase)||
                   !Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase))
                    throw new BuildFailedException("Isolated E-drive phone preview input required");
                string symbols=PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android);
                if(symbols!="HOTR_INTERNAL_LEVEL_PREVIEW264")
                    throw new BuildFailedException("Phone preview must compile only its test feature");
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,result.package);
                PlayerSettings.bundleVersion="0.9.137-candidate-test";
                PlayerSettings.Android.bundleVersionCode=1;
                PlayerSettings.Android.useCustomKeystore=false;
                PlayerSettings.Android.minSdkVersion=(AndroidSdkVersions)26;
                PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)36;
                EditorUserBuildSettings.buildAppBundle=false;
                var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
                if(scenes.Length!=1||!scenes[0].EndsWith("CandidateDevice264.unity",StringComparison.Ordinal))
                    throw new BuildFailedException("Only the candidate gameplay test scene may be packaged");
                apk=Path.GetFullPath(apk);Directory.CreateDirectory(Path.GetDirectoryName(apk));
                var build=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                    scenes=scenes,locationPathName=apk,target=BuildTarget.Android,options=BuildOptions.Development
                });
                result.errors=(int)build.summary.totalErrors;result.warnings=(int)build.summary.totalWarnings;
                if(build.summary.result!=BuildResult.Succeeded||result.errors!=0||!File.Exists(apk))
                    throw new BuildFailedException("Phone candidate build failed");
                result.bytes=new FileInfo(apk).Length;result.apkSha256=Hash(apk);
                result.status="PASS_ISOLATED_PHONE_PREVIEW264";exit=0;
            } catch(Exception error){result.error=error is BuildFailedException?error.Message:error.GetType().Name;}
            finally {
                if(!string.IsNullOrEmpty(output)){
                    Directory.CreateDirectory(output);
                    File.WriteAllText(Path.Combine(output,"PhoneNative.json"),JsonUtility.ToJson(result,true)+"\n");
                }
            }
            if(Application.isBatchMode)EditorApplication.Exit(exit);
        }
    }
}
#endif
