#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
using HeartOfTheRain.App.Profile;
using UnityEngine;
namespace HeartOfTheRain.Verification {
    public sealed partial class ChapterTwoAndroid56Probe {
        public const string AndroidProjectionPolicy56="reviewed_android_exact_v1";
        public const string AndroidProjectionReviewSHA56="7339ab599eca361d58068d9b4f87a235539671dd3dbb656b445e0e311c30f484";
        public const string AndroidProjectionAssetSHA56="50c745b9e699cca3687b923af23ea7c4cb58941168b21f9adedfb827a43d8325";
        public static bool AndroidProjectionMode56=>Application.platform==RuntimePlatform.Android&&!Application.isEditor;
        public TextAsset checkedProjection;
        [Serializable] public sealed class AndroidProjection56 {
            public int version,level;public string policy,reviewSHA256,comparisonSHA256,referenceApkSHA256,referenceSweepReceiptSHA256,referenceSweepManifestSHA256,engine,architecture;
            public string sourceManifestSHA256,definitionSHA256,routesSHA256,fixturesSHA256,stageCoverageSHA256,stageWindowsSHA256,motionCoverageSHA256,planCoverageSHA256;
            public ProjectionTurn56[] turns;public ProjectionPlan56[] plans;public ProjectionSource56[] sources;
        }
        [Serializable] public sealed class ProjectionTurn56 {public string fixture,nativeRawFileSHA256,nativeCheckpointSHA256,androidRawSHA256;public int seed,actionIndex;}
        [Serializable] public sealed class ProjectionPlan56 {public string fixture,nativePlanSHA256,androidPlanSHA256;public int nativeIndex,sourceIndex,seed,actionIndex,rawStepIndex;}
        [Serializable] public sealed class ProjectionSource56 {public string fixture,kind,nativeBeforeSHA256,nativeAfterSHA256,nativePlanSHA256,nativeEventSHA256,androidPlanSHA256,androidEventSHA256;public int sourceIndex,seed,actionIndex,rawStepIndex;}
        public sealed partial class Result {
            public string androidProjectionSHA256,androidProjectionReviewSHA256,signatureValidationMode;
            public int nativeDeclaredStagePlans,allNativePlans;public bool runtimeGeneralFloatToleranceUsed=false;
        }
        AndroidProjection56 androidProjection56;PlanPacket56 nativePlans56;
        readonly Dictionary<string,string> reviewedAndroidTurns56=new Dictionary<string,string>();
        static string RequiredEventHash56(StageSource source)=>AndroidProjectionMode56?(source.androidProjection56==null?"UNQUALIFIED_ANDROID_SOURCE":source.androidProjection56.androidEventSHA256):source.eventSHA256;
        public static AndroidProjection56 LoadAndroidProjection56(StageBundle stage,PlanPacket56 nativePlans,CaseSet caseSet,string json,string routesSHA,string fixturesSHA,string stageSHA,string windowsSHA,string motionSHA,string plansSHA,Action<bool,string> check) {
            check(ProfileJson.Hash(json)==AndroidProjectionAssetSHA56,"Exact immutable reviewed Android projection payload required.");var p=JsonUtility.FromJson<AndroidProjection56>(json);
            check(p!=null&&p.version==1&&p.level==56&&p.policy==AndroidProjectionPolicy56&&p.reviewSHA256==AndroidProjectionReviewSHA56&&p.comparisonSHA256=="0e8c13857397480b361fc9faa558789a01bb01a3a6c96c2a5e0c242fe0d89928"&&p.referenceSweepReceiptSHA256=="cc4996e67c38334687ef30fae7a199c854e92e5333aebfe66afd2adcc7b9cd73"&&p.referenceApkSHA256=="7a6bb69b6ed46f13304fc7391410759b52ba0549f8285d225221883f8ca30f69"&&p.engine=="6000.3.27f1"&&p.architecture=="arm64-v8a"&&Application.unityVersion==p.engine,"Final independently reviewed source Android ABI/engine/provenance required.");
            check(!AndroidProjectionMode56||IntPtr.Size==8,"Reviewed Android projection requires the qualified64-bit player.");
            check(p.sourceManifestSHA256==stage.sourceManifestSHA256&&p.definitionSHA256==stage.definitionSHA256&&p.definitionSHA256==caseSet.definitionSHA256&&p.routesSHA256==routesSHA&&p.fixturesSHA256==fixturesSHA&&p.stageCoverageSHA256==stageSHA&&p.stageWindowsSHA256==windowsSHA&&p.motionCoverageSHA256==motionSHA&&p.planCoverageSHA256==plansSHA,"Projection source/definition/cohort/native packet hashes differ.");
            check(p.sources!=null&&p.sources.Select(s=>s.sourceIndex).OrderBy(i=>i).SequenceEqual(Enumerable.Range(0,stage.sources.Length)),"All exact native source identities required in projection.");
            foreach(var s in p.sources){var e=stage.sources[s.sourceIndex];check(s.fixture==e.fixture&&s.seed==e.seed&&s.actionIndex==e.actionIndex&&s.rawStepIndex==e.rawStepIndex&&s.kind==e.kind&&s.nativeBeforeSHA256==e.beforeSHA256&&s.nativeAfterSHA256==e.afterSHA256&&s.nativePlanSHA256==e.planSHA256&&s.nativeEventSHA256==e.eventSHA256&&s.androidEventSHA256!=null&&s.androidEventSHA256.Length==64&&(e.planSHA256.Length==0?s.androidPlanSHA256=="":s.androidPlanSHA256!=null&&s.androidPlanSHA256.Length==64),"Projection may not change native source identity/state/schema or lose original hashes.");e.androidProjection56=s;}
            check(p.plans!=null&&p.plans.Select(s=>s.nativeIndex).OrderBy(i=>i).SequenceEqual(Enumerable.Range(0,nativePlans.rawPlans.Length)),"Every genuine native plan requires an exact Android projection.");
            foreach(var s in p.plans){var e=nativePlans.rawPlans[s.nativeIndex];check(s.fixture==e.fixture&&s.seed==e.seed&&s.actionIndex==e.actionIndex&&s.rawStepIndex==e.rawStepIndex&&s.sourceIndex==e.sourceIndex&&s.nativePlanSHA256==e.nativePlanSHA256&&s.androidPlanSHA256!=null&&s.androidPlanSHA256.Length==64,"Genuine plan original/Android identity/hash mismatch.");e.androidProjection56=s;}
            check(p.turns!=null&&p.turns.Select(s=>SweepTurnKey56(s.fixture,s.seed,s.actionIndex)).OrderBy(s=>s).SequenceEqual(nativePlans.sweepActions.Select(s=>SweepTurnKey56(s.fixture,s.seed,s.actionIndex)).OrderBy(s=>s)),"Every exact native action requires its reviewed whole Android turn.");
            foreach(var s in p.turns){var e=nativePlans.sweepActions.Single(a=>a.fixture==s.fixture&&a.seed==s.seed&&a.actionIndex==s.actionIndex);check(s.nativeRawFileSHA256==e.nativeRawSHA256&&s.nativeCheckpointSHA256==e.checkpointSHA256&&s.androidRawSHA256!=null&&s.androidRawSHA256.Length==64,"Native full checkpoint/RNG or reviewed raw-turn identity may not be replaced.");}
            return p;
        }
    }
}
#endif
