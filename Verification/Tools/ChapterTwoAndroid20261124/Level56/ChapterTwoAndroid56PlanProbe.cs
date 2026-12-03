#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.App.Profile;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public sealed partial class ChapterTwoAndroid56Probe {
        public const string PlanFxPolicy56="native_rs_trail_and_guarded_beam_travel_v2";
        public const float PlanFxPositionBound56=.000004f,PlanFxStartBound56=.0000005f;
        public const float PlanBeamTravelBound56=.00000002f;
        public TextAsset checkedPlans;
        [Serializable] public sealed class PlanPacket56 {
            public int version,level;public string definitionSHA256,sourceManifestSHA256,stageCoverageSHA256,policy;
            public PlanRecord56[] plans;
            public PlanRecord56[] rawPlans;
            public SweepExpectedAction56[] sweepActions;public string verificationSHA256,componentControlsSHA256,routesSHA256,fixturesSHA256;
        }
        [Serializable] public sealed class PlanRecord56 {
            public int sourceIndex,seed,actionIndex,rawStepIndex;public string fixture,nativePlanSHA256,rawTurnPath,rawTurnSHA256,rawPlanJsonSHA256,rawPlanJson;
            [NonSerialized] public ProjectionPlan56 androidProjection56;
        }
        [Serializable] public sealed class PlanDelta56 {
            public string policy=PlanFxPolicy56,actualPlanSHA256,nativePlanSHA256,comparisonPlanSHA256;
            public bool rawPlanHashExact;public int changedFxFields;public float maxFxPositionDelta,maxFxStartDelta;
            public int changedBeamTravels,maxBeamTravelUlps;public float maxBeamTravelDelta;
            public bool beamEndpointAndExplicitHitExact=true;
            public string projectedPlanSHA256;public bool projectionExact;
        }
        public sealed partial class Result {
            public string planCoverageSHA256,planComparisonPolicy=AndroidProjectionPolicy56;
            public int nativeCompletePlans;
            public float editorControlFxPositionBound=PlanFxPositionBound56,editorControlFxStartBound=PlanFxStartBound56;
        }
        static bool FinitePlan56(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
        static int FloatBits56(float value)=>BitConverter.ToInt32(BitConverter.GetBytes(value),0);
        public static bool BeamTravelGuard56(ReviewPlan actual,ReviewPlan expected,int index,out float difference,out int ulps) {
            var a=actual.beams[index];var e=expected.beams[index];difference=float.PositiveInfinity;ulps=int.MaxValue;
            if(!FinitePlan56(a.travel)||!FinitePlan56(e.travel)||!FinitePlan56(a.start)||!FinitePlan56(e.start)||a.travel<=0||e.travel<=0)return false;
            difference=Math.Abs(a.travel-e.travel);ulps=Math.Abs(FloatBits56(a.travel)-FloatBits56(e.travel));
            if(difference>PlanBeamTravelBound56||ulps>1||FloatBits56(a.start+a.travel)!=FloatBits56(e.start+e.travel))return false;
            if(a.targetX!=e.targetX||a.targetY!=e.targetY||actual.tiles==null||expected.tiles==null)return false;
            var at=actual.tiles.Where(t=>t.x==a.targetX&&t.y==a.targetY).ToArray();var et=expected.tiles.Where(t=>t.x==e.targetX&&t.y==e.targetY).ToArray();if(at.Length!=1||et.Length!=1)return false;
            float ah=at[0].convertedAt>=0?at[0].convertedAt:at[0].hit,eh=et[0].convertedAt>=0?et[0].convertedAt:et[0].hit;
            return FinitePlan56(ah)&&FinitePlan56(eh)&&ah>0&&eh>0&&FloatBits56(ah)==FloatBits56(eh);
        }
        public static int LoadPlanContracts56(StageBundle stage,string stageSHA,string json,Action<bool,string> check) {
            var packet=JsonUtility.FromJson<PlanPacket56>(json);
            check(packet!=null&&packet.version==1&&packet.level==56&&packet.definitionSHA256==stage.definitionSHA256&&packet.sourceManifestSHA256==stage.sourceManifestSHA256&&packet.stageCoverageSHA256==stageSHA&&packet.policy==PlanFxPolicy56&&packet.plans!=null,"Complete source-bound native56 plan packet required.");
            check(packet.sweepActions!=null&&packet.sweepActions.Select(a=>a.fixture+"/"+a.seed+"/"+a.actionIndex).Distinct().Count()==packet.sweepActions.Length&&packet.sweepActions.All(a=>a.checkpointSHA256!=null&&a.checkpointSHA256.Length==64&&a.nativeRawSHA256!=null&&a.nativeRawSHA256.Length==64&&!string.IsNullOrEmpty(a.nativeRawPath))&&packet.verificationSHA256!=null&&packet.verificationSHA256.Length==64&&packet.componentControlsSHA256!=null&&packet.componentControlsSHA256.Length==64,"Native sweep checkpoint/RNG/raw ledger must be explicit and unique.");
            var required=Enumerable.Range(0,stage.sources.Length).Where(i=>!string.IsNullOrEmpty(stage.sources[i].planSHA256)).ToArray();
            check(packet.plans.Select(p=>p.sourceIndex).OrderBy(i=>i).SequenceEqual(required),"Every non-null native56 source plan must be supplied exactly once.");
            foreach(var p in packet.plans) {
                var source=stage.sources[p.sourceIndex];
                check(source.fixture==p.fixture&&source.seed==p.seed&&source.actionIndex==p.actionIndex&&source.rawStepIndex==p.rawStepIndex&&source.planSHA256==p.nativePlanSHA256&&p.rawTurnSHA256!=null&&p.rawTurnSHA256.Length==64&&!string.IsNullOrEmpty(p.rawTurnPath)&&ProfileJson.Hash(p.rawPlanJson)==p.rawPlanJsonSHA256,"Original native plan/raw-turn provenance differs.");
                var plan=JsonUtility.FromJson<ReviewPlan>(p.rawPlanJson);
                check(plan!=null&&StageHash(plan)==source.planSHA256&&plan.kind==source.powerKind&&plan.effects!=null&&plan.effects.All(f=>f!=null&&FinitePlan56(f.x)&&FinitePlan56(f.y)&&FinitePlan56(f.start)),"Full native typed plan must retain its original immutable plan SHA and finite FX fields.");
                source.nativePlan56=plan;
            }
            check(packet.rawPlans!=null&&packet.rawPlans.Select(p=>p.fixture+"/"+p.seed+"/"+p.actionIndex+"/"+p.rawStepIndex).Distinct().Count()==packet.rawPlans.Length&&packet.rawPlans.Where(p=>p.sourceIndex>=0).Select(p=>p.sourceIndex).OrderBy(i=>i).SequenceEqual(required),"All genuine raw plan identities and the declared subset must be exact.");
            foreach(var p in packet.rawPlans){var plan=JsonUtility.FromJson<ReviewPlan>(p.rawPlanJson);check(plan!=null&&plan.columns==9&&plan.rows==11&&ProfileJson.Hash(p.rawPlanJson)==p.rawPlanJsonSHA256&&StageHash(plan)==p.nativePlanSHA256&&p.rawTurnSHA256!=null&&p.rawTurnSHA256.Length==64,"Every genuine native plan, including non-stage context plans, must retain all original tokens/SHA after typed roundtrip.");}
            return packet.plans.Length;
        }
        public static bool PlanSignature56(ReviewPlan actual,StageSource source,out PlanDelta56 delta) {
#if !UNITY_EDITOR
            bool exact=ExactProjectedPlan56(actual,source.planSHA256,source.androidProjection56==null?null:source.androidProjection56.androidPlanSHA256,out delta);return AndroidProjectionMode56&&exact;
#else
            delta=new PlanDelta56{nativePlanSHA256=source.planSHA256};
            if(actual!=null&&actual.effects!=null&&actual.effects.Any(f=>f==null||!FinitePlan56(f.x)||!FinitePlan56(f.y)||!FinitePlan56(f.start)))return false;
            if(actual!=null&&actual.beams!=null&&actual.beams.Any(b=>b==null||!FinitePlan56(b.travel)||!FinitePlan56(b.start)))return false;
            delta.actualPlanSHA256=actual==null?"":StageHash(actual);
            delta.rawPlanHashExact=delta.actualPlanSHA256==source.planSHA256;
            if(delta.rawPlanHashExact){delta.comparisonPlanSHA256=delta.actualPlanSHA256;return true;}
            var expected=source.nativePlan56;
            if(actual==null||expected==null||actual.effects==null||expected.effects==null||actual.effects.Length!=expected.effects.Length)return false;
            // Substitute only proven floating FX fields in a detached copy. The
            // original complete native hash still checks every other value and
            // all field/array order; the live plan is never changed or rounded.
            var copy=JsonUtility.FromJson<ReviewPlan>(JsonUtility.ToJson(actual));
            for(int i=0;i<actual.effects.Length;i++) {
                var a=actual.effects[i];var e=expected.effects[i];
                if(a==null||e==null||!FinitePlan56(a.x)||!FinitePlan56(a.y)||!FinitePlan56(a.start)||!FinitePlan56(e.x)||!FinitePlan56(e.y)||!FinitePlan56(e.start))return false;
                float dx=Math.Abs(a.x-e.x),dy=Math.Abs(a.y-e.y),dt=Math.Abs(a.start-e.start);
                delta.maxFxPositionDelta=Math.Max(delta.maxFxPositionDelta,Math.Max(dx,dy));delta.maxFxStartDelta=Math.Max(delta.maxFxStartDelta,dt);
                if(dx>PlanFxPositionBound56||dy>PlanFxPositionBound56||dt>PlanFxStartBound56)return false;
                bool eligible=a.clip=="RS_Trail"&&e.clip=="RS_Trail"&&a.atlas==30&&e.atlas==30&&a.order==47&&e.order==47;
                if((dx!=0||dy!=0||dt!=0)&&!eligible)return false;
                delta.changedFxFields+=(a.x==e.x?0:1)+(a.y==e.y?0:1)+(a.start==e.start?0:1);
                if(eligible){copy.effects[i].x=e.x;copy.effects[i].y=e.y;copy.effects[i].start=e.start;}
            }
            if((actual.beams==null)!=(expected.beams==null))return false;
            if(actual.beams!=null) {
                if(actual.beams.Length!=expected.beams.Length)return false;
                for(int i=0;i<actual.beams.Length;i++) {
                    if(actual.beams[i]==null||expected.beams[i]==null)return false;
                    if(FloatBits56(actual.beams[i].travel)==FloatBits56(expected.beams[i].travel))continue;
                    if(!BeamTravelGuard56(actual,expected,i,out float difference,out int ulps)){delta.beamEndpointAndExplicitHitExact=false;return false;}
                    delta.changedBeamTravels++;delta.maxBeamTravelDelta=Math.Max(delta.maxBeamTravelDelta,difference);delta.maxBeamTravelUlps=Math.Max(delta.maxBeamTravelUlps,ulps);copy.beams[i].travel=expected.beams[i].travel;
                }
            }
            delta.comparisonPlanSHA256=StageHash(copy);
            return delta.comparisonPlanSHA256==source.planSHA256;
#endif
        }
        public static bool ExactProjectedPlan56(ReviewPlan actual,string originalNative,string projected,out PlanDelta56 delta){string actualSHA=actual==null?"":StageHash(actual);delta=new PlanDelta56{policy=AndroidProjectionPolicy56,nativePlanSHA256=originalNative,actualPlanSHA256=actualSHA,projectedPlanSHA256=projected,comparisonPlanSHA256=actualSHA,rawPlanHashExact=actualSHA==originalNative,projectionExact=projected!=null&&actualSHA==projected};return delta.projectionExact;}
    }
}
#endif
