#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using HeartOfTheRain.App.Advertising;
using HeartOfTheRain.App.Advertising.Editor;
using HeartOfTheRain.App.ServerGameplay;
using HeartOfTheRain.App.ServerGameplay.Editor;
using HeartOfTheRain.App.ShopCheckout86;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Android;
using UnityEngine;

namespace HeartOfTheRain.App.RuStore.Editor {
    // Explicit signed direct-Pay channels; the live channel has additional
    // production, commercial-ad, and VK-hiding gates.
    public static class DirectSandboxBuild137 {
        public const string Channel="direct_sandbox", Define="HOTR_DIRECT_SANDBOX132";
        public const string LiveChannel="direct_live", LiveDefine="HOTR_DIRECT_LIVE293";
        const string Package="com.heartoftherain.game", Origin="https://api.novamind-it.ru";
        static string[] Defines(){
            var values=PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android).Split(';').ToList();
            if(File.Exists("Assets/csc.rsp"))values.AddRange(File.ReadAllText("Assets/csc.rsp").Replace("-define:","").Trim().Split(';'));
            return values.ToArray();
        }
        public static bool GuardIfSelected(BuildReport report){
            var defines=Defines();string channel=Environment.GetEnvironmentVariable("HOTR_BUILD_CHANNEL");
            bool selected=defines.Contains("HOTR_DIRECT_PAY132")||defines.Contains(Define)||channel==Channel;
            if(!selected)return false;
            if(report==null)throw new BuildFailedException("DirectSandboxBuildReportRequired");
            var errors=Validate(report,defines,channel);
            if(errors.Length!=0)throw new BuildFailedException("Direct Pay build blocked: "+string.Join(",",errors));
            return true;
        }
        static string[] Validate(BuildReport report,string[] defines,string channel){
            var errors=new System.Collections.Generic.List<string>();
            bool live=channel==LiveChannel;
            if((!live&&channel!=Channel)||!defines.Contains("HOTR_DIRECT_PAY132")||
               (live?(!defines.Contains(LiveDefine)||!defines.Contains("HOTR_HIDE_VK293")||defines.Contains(Define)):
                     (!defines.Contains(Define)||defines.Contains(LiveDefine)))||
               !defines.Contains("HOTR_RUSTORE_PAY")||!defines.Contains("HOTR_RUSTORE_SDK_ONLY125")||
               !defines.Contains("HOTR_YANDEX_ADS")||defines.Contains("HOTR_FIRST_MODERATION130")||
               defines.Contains("HOTR_PRODUCTION122")||defines.Contains("HOTR_RUSTORE_REVIEW129")||
               defines.Contains("HOTR_DIAGNOSTICS127")||defines.Contains("HOTR_INTERSTITIAL_DEMO129"))errors.Add("DirectExplicitFeatureSetRequired");
            if(report.summary.platform!=BuildTarget.Android||report.summary.options!=BuildOptions.None||
               !PlayerSettings.Android.useCustomKeystore||PlayerSettings.Android.keyaliasName!="heartoftherain-release")
                errors.Add("DirectSandboxSignedNonDebugAndroidRequired");
            if(Application.unityVersion!="6000.3.27f1"||PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)!=Package||
               (int)PlayerSettings.Android.minSdkVersion!=26||(int)PlayerSettings.Android.targetSdkVersion!=36||
               PlayerSettings.Android.bundleVersionCode<137||
               PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android)!=ScriptingImplementation.IL2CPP||
               PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)
                errors.Add("DirectSandboxPinnedIdentityRequired");
            if(ShopCheckoutHost86.FirstModerationPurchasesDisabled)errors.Add("DirectSandboxCheckoutCompiledOut");
            CheckoutConfiguration86 checkout;ServerGameplayConfiguration server;RewardedAdsConfiguration85 ads;string ignored;
            if(!CheckoutConfiguration86.TryRead(out checkout)||checkout==null||!checkout.enabled||!checkout.sandbox||
               checkout.productionEnabled||checkout.packageName!=Package||checkout.backendOrigin!=Origin||
               checkout.Verification!=CommerceVerificationMode125.SdkClientReported)
                errors.Add("DirectSandboxCheckoutBindingInvalid");
            if(!ServerGameplayConfiguration.TryRead(out server,out ignored)||server==null||
               server.mode!="ManagedGuestServer"||server.productionEnabled||server.origin!=Origin)
                errors.Add("DirectSandboxStagingBindingInvalid");
            if(!RewardedAdsConfiguration85.TryRead(out ads,out ignored)||ads==null||!ads.enabled||
               ads.privacyUrl!=Origin+"/privacy")errors.Add("DirectSandboxAdvertisingBindingInvalid");
            RuStoreReleaseConfiguration release=null;
            try{release=JsonUtility.FromJson<RuStoreReleaseConfiguration>(File.ReadAllText(Environment.GetEnvironmentVariable(RuStoreReleasePreflight.ConfigVariable)));}
            catch(Exception){errors.Add("DirectSandboxReleaseConfigMissing");}
            if(release!=null){
                if(release.environment!=(live?"production":"sandbox")||release.packageName!=Package||release.backendOrigin!=Origin||
                   release.versionCode!=PlayerSettings.Android.bundleVersionCode||
                   release.verificationMode!=CommerceVerification125.SdkClientReported||
                   checkout==null||release.consoleApplicationId!=checkout.consoleAppId)
                    errors.Add("DirectSandboxReleaseMetadataInvalid");
                var releaseErrors=RuStoreReleasePreflight.Validate(release);
                // Direct local-wallet purchases never ask the staging backend to
                // credit an SDK report. The generic server-credit gate stays intact.
                if(live)releaseErrors.Remove("client_reported_backend_credit_disallowed");
                errors.AddRange(releaseErrors);
                errors.AddRange(SdkVendorBindings125.ActualBindingErrors(release.consoleApplicationId,release.paymentReturnScheme));
            }
            if(live){
                if(ads==null||ads.rewardedUnitId!=AdvertisingConfiguration107.RewardedUnitId||
                   ads.interstitialUnitId!=AdvertisingConfiguration107.InterstitialUnitId)
                    errors.Add("DirectLiveCommercialAdUnitsRequired");
                errors.AddRange(RuStoreReleasePreflight.CampaignDimensionBlockers());
            }
            errors.AddRange(SdkCheckoutBuild125.ActualToolchainErrors());
            errors.AddRange(SdkVendorBindings125.ActualPackageErrors());
            errors.AddRange(AdvertisingCombinedBoundary126.ActualErrors());
            return errors.Distinct().ToArray();
        }

#if HOTR_DIRECT_PAY132 && (HOTR_DIRECT_SANDBOX132 || HOTR_DIRECT_LIVE293)
        [Serializable] sealed class Receipt {
            public string status="FAIL_DIRECT_SANDBOX137",package,version,apkSha256,error;
            public int versionCode,errors=-1,warnings=-1;public long bytes;
            public bool sandbox,development=false,purchasesEnabled=true,customSigning;
        }
        static string Hash(string path){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant();}
        static void ClearDeprecatedIconsForLive(){
            // API 26+ uses the existing two-layer adaptive icon. Unity 6 warns
            // when legacy/round slots are populated; leave adaptive art intact.
#pragma warning disable CS0618
            foreach(var kind in new[]{AndroidPlatformIconKind.Legacy,AndroidPlatformIconKind.Round}){
#pragma warning restore CS0618
                var slots=PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android,kind);
                foreach(var slot in slots)slot.SetTexture(null);
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android,kind,slots);
            }
        }
        public static void Run(){
            var receipt=new Receipt();int exit=1;
            string output=Environment.GetEnvironmentVariable("HOTR_DIRECT137_OUT");
            string originalStore=PlayerSettings.Android.keystoreName,originalAlias=PlayerSettings.Android.keyaliasName;
            bool originalCustom=PlayerSettings.Android.useCustomKeystore;
            try{
                bool live=Environment.GetEnvironmentVariable("HOTR_BUILD_CHANNEL")==LiveChannel;
                if(!live&&Environment.GetEnvironmentVariable("HOTR_BUILD_CHANNEL")!=Channel||ShopCheckoutHost86.FirstModerationPurchasesDisabled)
                    throw new BuildFailedException("DirectSandboxExplicitProfileRequired");
                receipt.sandbox=!live;
                string config=Environment.GetEnvironmentVariable(RuStoreReleasePreflight.ConfigVariable);
                if(string.IsNullOrEmpty(config)||!File.Exists(config))throw new BuildFailedException("DirectSandboxReleaseConfigMissing");
                var release=JsonUtility.FromJson<RuStoreReleaseConfiguration>(File.ReadAllText(config));
                if(release==null||release.environment!=(live?"production":"sandbox")||release.versionCode<(live?293:137))
                    throw new BuildFailedException("DirectSandboxReleaseConfigInvalid");
                var releaseErrors=RuStoreReleasePreflight.Validate(release);
                if(live)releaseErrors.Remove("client_reported_backend_credit_disallowed");
                if(releaseErrors.Count!=0)throw new BuildFailedException("DirectReleaseConfigInvalid");
                string password=Environment.GetEnvironmentVariable("HOTR_RELEASE_SIGNING_PASSWORD");
                string store=Environment.GetEnvironmentVariable("HOTR_RELEASE_KEYSTORE");
                string apk=Environment.GetEnvironmentVariable("HOTR_DIRECT137_APK");
                receipt.version=Environment.GetEnvironmentVariable("HOTR_DIRECT137_VERSION");
                if(string.IsNullOrEmpty(password)||string.IsNullOrEmpty(store)||!File.Exists(store)||
                   string.IsNullOrEmpty(apk)||File.Exists(apk)||string.IsNullOrEmpty(receipt.version))
                    throw new BuildFailedException("DirectSandboxSigningOrFreshOutputMissing");
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,release.packageName);
                PlayerSettings.Android.bundleVersionCode=release.versionCode;
                PlayerSettings.bundleVersion=receipt.version;
                PlayerSettings.Android.minSdkVersion=(AndroidSdkVersions)release.minimumApiLevel;
                PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)release.targetApiLevel;
                PlayerSettings.Android.keystoreName=store;
                PlayerSettings.Android.keyaliasName="heartoftherain-release";
                PlayerSettings.Android.useCustomKeystore=true;
                PlayerSettings.Android.keystorePass=password;
                PlayerSettings.Android.keyaliasPass=password;
                receipt.customSigning=true;receipt.package=release.packageName;receipt.versionCode=release.versionCode;
                if(live)ClearDeprecatedIconsForLive();
                EditorUserBuildSettings.buildAppBundle=false;
                apk=Path.GetFullPath(apk);Directory.CreateDirectory(Path.GetDirectoryName(apk));
                var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
                if(scenes.Length==0)throw new BuildFailedException("DirectSandboxScenesMissing");
                var build=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=apk,target=BuildTarget.Android,options=BuildOptions.None});
                receipt.errors=(int)build.summary.totalErrors;receipt.warnings=(int)build.summary.totalWarnings;
                if(build.summary.result!=BuildResult.Succeeded||receipt.errors!=0||!File.Exists(apk))
                    throw new BuildFailedException("DirectSandboxBuildFailed");
                receipt.bytes=new FileInfo(apk).Length;receipt.apkSha256=Hash(apk);
                receipt.status=live?"PASS_DIRECT_LIVE293":"PASS_DIRECT_SANDBOX137";exit=0;
            }catch(BuildFailedException e){receipt.error=e.Message;}
            catch(Exception){receipt.error="DirectSandboxUnexpectedBuildFailure";}
            finally{
                PlayerSettings.Android.keystorePass=PlayerSettings.Android.keyaliasPass="";
                PlayerSettings.Android.keystoreName=originalStore;PlayerSettings.Android.keyaliasName=originalAlias;
                PlayerSettings.Android.useCustomKeystore=originalCustom;
                if(!string.IsNullOrEmpty(output)){Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"Native.json"),JsonUtility.ToJson(receipt,true)+"\n");}
            }
            if(Application.isBatchMode)EditorApplication.Exit(exit);
        }
#endif
    }
}
#endif
