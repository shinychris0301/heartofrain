#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification {
    public sealed partial class ChapterTwoAndroidProbe {
        // Final native facts, dated observation windows and the reviewed born-source cohort are required by the merger and preflight.
        public static bool VaultQualificationReady=>true;
        [Serializable] public sealed class VaultContactExpectation {
            public string fixture,activation,sourceKind,clockConvention;public int seed,actionIndex,rawStepIndex,rawDamageIndex,rootId,x,y,beforeHP,afterHP,beforeColor,afterColor,phaseIndex;
            public float localTime,phasePrefix,sourceTrackStart,sourceLead,sourceHoldAt,sourceHoldFor,contactGlobal;public bool phaseChanged,opened;
        }
        [Serializable] public sealed class VaultRevealExpectation {
            public string fixture,clockConvention;public int seed,actionIndex,rawStepIndex,rootId,phaseIndex;public int[] createdIds,actorIds;public Piece[] createdPayload;
            public float localTime,phasePrefix,sourceTrackStart,sourceLead,sourceHoldAt,sourceHoldFor,contactGlobal;
        }
        [Serializable] public sealed class VaultNoHitExpectation {
            public string fixture,sourceKind,clockConvention;public int seed,actionIndex,rawStepIndex,rootId,hp,color,matchedColor,phaseIndex;
            public float phasePrefix,sourceTrackStart,sourceLead,sourceHoldAt,sourceHoldFor,contactGlobal;
        }
        [Serializable] public sealed class VaultNoHitWitness {public VaultNoHitExpectation expected;public string runFixture;public int modelTurn;public bool rawPassed,compiledPassed,passed;}
        [Serializable] public sealed class VaultContactWitness {public VaultContactExpectation expected;public string runFixture;public int modelTurn;public bool rawPassed,compiledPassed,passed;}
        [Serializable] public sealed class VaultRawAudit {
            public string fixture,activation,sourceKind;public int seed,actionIndex,rawStepIndex,rawDamageIndex,rootId,x,y,beforeHP,afterHP,beforeColor,afterColor;
            public float localTime;public bool phaseChanged,opened,rawPassed;
        }
        [Serializable] public sealed class VaultRevealAudit {
            public string fixture;public int seed,actionIndex,rawStepIndex,rootId;public float localTime;public int[] createdIds,actorIds;public Piece[] createdPayload;public bool rawPassed,compiledPassed;
        }
        [Serializable] public sealed class SafeMeshPart {
            public string name,texture,shader;public int order,vertices;public bool enabled,active,visible,materialOwned,textureOwned;public float alpha;public Vector3 position,scale;public Bounds bounds;
        }
        [Serializable] public sealed class SafeReadout {
            public int frame,turn,seed,worldTurtles,deferredTurtles,worldCoins,deferredCoins,worldCrates,deferredCrates,members,shownHP,shownColor;
            public string fixture,phase,counterText,texture;public float phaseAge,openingAge;public bool visible,opening,textureRetained,cached,previewMaterialSame,counterActive,counterMatches;
            public int counterValue,counterColor;public string counterIconTexture;public Rect counterIconRect;public bool counterIconMatches,counterCenterMatches,rootGeometryMatches;public Color counterInk,counterRim;public float counterScreenX,counterScreenY;public Vector3 rootPosition,rootScale;public long cacheBytes,cacheBudget;public List<SafeMeshPart> parts=new List<SafeMeshPart>();
        }
        void UpdateDeferredCounts() {
            var pieces=game.Model.Pieces.Values;bool hidden=pieces.Any(p=>p.family=="referencevault"&&p.IsAnchor);
            var payload=game.Model.Level.referenceVault?.payload??Array.Empty<ObstacleCell>();
            result.coins=game.Model.Goals.TryGetValue("coin",out int coins)?coins:0;
            result.worldTurtles=pieces.Count(p=>p.family=="millcart"&&p.IsAnchor);result.deferredTurtles=hidden?payload.Count(p=>p.family=="millcart"):0;
            result.worldCoins=pieces.Count(p=>p.family=="coin"&&p.IsAnchor);result.deferredCoins=hidden?payload.Count(p=>p.family=="coin"):0;
            result.worldCrates=pieces.Count(p=>p.family=="crate"&&p.IsAnchor);result.deferredCrates=hidden?payload.Count(p=>p.family=="crate"):0;
            result.vaultMembers=pieces.Count(p=>p.family=="referencevault");
        }
        public static List<VaultRawAudit> ValidateVaultRaw(LevelData level,TurnResult turn,Action<bool,string> check) {
            var output=new List<VaultRawAudit>();var definition=level.referenceVault;
            for(int raw=0;raw<turn.steps.Count;raw++) {
                var step=turn.steps[raw];
                for(int index=0;index<step.damage.Count;index++) {
                    var d=step.damage[index];if(d.family!="referencevault")continue;
                    check(definition!=null,"Vault damage has no authored definition.");
                    var root=step.before.pieces.SingleOrDefault(p=>p.family=="referencevault"&&p.IsAnchor&&p.id==d.id);
                    check(root!=null&&root.x==d.x&&root.y==d.y&&step.before.pieces.Count(p=>p.family=="referencevault"&&p.ownerId==d.id)==definition.width*definition.height,"Vault contact does not own the exact shared footprint.");
                    var prior=step.damage.Take(index).LastOrDefault(p=>p.id==d.id&&p.family=="referencevault");
                    check(d.beforeHP==(prior?.afterHP??root.hp)&&d.beforeColor==(prior?.afterColor??root.color)&&d.beforeHP>0,"Ordered raw-damage-index vault phase chain differs.");
                    int phase=Array.FindIndex(definition.phases,p=>p.color==d.beforeColor);
                    check(phase>=0&&d.activation=="collected_color_"+d.beforeColor,"Vault contact is not an actual collected active color.");
                    bool changed=d.beforeHP==1&&phase+1<definition.phases.Length,opened=d.beforeHP==1&&!changed;
                    int hp=d.beforeHP>1?d.beforeHP-1:changed?definition.phases[phase+1].count:0;
                    int color=changed?definition.phases[phase+1].color:d.beforeColor;
                    check(d.afterHP==hp&&d.afterColor==color,"Vault quota transition is not one active-color credit.");
                    output.Add(new VaultRawAudit{rawStepIndex=raw,rawDamageIndex=index,rootId=d.id,x=d.x,y=d.y,beforeHP=d.beforeHP,afterHP=d.afterHP,beforeColor=d.beforeColor,afterColor=d.afterColor,activation=d.activation,sourceKind=step.kind,localTime=d.time,phaseChanged=changed,opened=opened,rawPassed=true});
                    if(opened) {
                        check(step.removed.Count(r=>r.piece.id==d.id&&r.cause=="safe_open"&&Math.Abs(r.time-d.time)<.0002f)==1&& !step.after.pieces.Any(p=>p.family=="referencevault"&&p.ownerId==d.id),"Final unlock must retire one root and its entire shared footprint exactly once.");
                        var created=step.created.Where(p=>p.x>=definition.x&&p.x<definition.x+definition.width&&p.y>=definition.y&&p.y<definition.y+definition.height).ToArray();
                        check(created.Length==definition.payload.Length&&created.Select(p=>p.id).Distinct().Count()==created.Length&&created.All(p=>!step.before.pieces.Any(b=>b.id==p.id))&&
                            definition.payload.All(e=>created.Count(p=>p.x==e.x&&p.y==e.y&&p.family==e.family&&p.hp==e.hp)==1),"Vault must materialize every exact authored payload cell once with fresh identities.");
                    }
                }
                foreach(var group in output.Where(a=>a.rawStepIndex==raw).GroupBy(a=>a.rootId)) {
                    var last=group.Last();if(last.opened)continue;
                    var members=step.after.pieces.Where(p=>p.family=="referencevault"&&p.ownerId==last.rootId).ToArray();
                    check(members.Length==definition.width*definition.height&&members.All(p=>p.hp==last.afterHP&&p.color==last.afterColor),"Shared vault members differ from the final ordered contact state.");
                }
            }
            return output;
        }
        public static void ValidateVaultNoHitRaw(LevelData level,TurnResult turn,VaultNoHitExpectation e,Action<bool,string> check) {
            check(e.rawStepIndex>=0&&e.rawStepIndex<turn.steps.Count&&e.clockConvention=="whole_turn"&&e.color!=e.matchedColor,"Wrong-color no-hit must own its exact raw source/color.");
            var step=turn.steps[e.rawStepIndex];var members=step.before.pieces.Where(p=>p.family=="referencevault"&&p.ownerId==e.rootId).ToArray();
            check(step.kind==e.sourceKind&&members.Length==level.referenceVault.width*level.referenceVault.height&&members.All(p=>p.hp==e.hp&&p.color==e.color)&&
                members.All(p=>step.after.pieces.Count(a=>a.id==p.id&&a.family==p.family&&a.ownerId==p.ownerId&&a.x==p.x&&a.y==p.y&&a.hp==p.hp&&a.color==p.color)==1)&&
                !step.damage.Any(d=>d.id==e.rootId||members.Any(p=>p.id==d.id))&&!step.removed.Any(r=>members.Any(p=>p.id==r.piece.id))&&step.removed.Any(r=>r.cause=="match"&&r.piece.color==e.matchedColor),"Wrong-color match must preserve every exact shared-root member and quota without a strike/removal.");
        }
        public static void ValidateVaultRevealRaw(LevelData level,TurnResult turn,VaultRevealExpectation e,Action<bool,string> check) {
            check(e.clockConvention=="whole_turn"&&e.rawStepIndex>=0&&e.rawStepIndex<turn.steps.Count,"Reveal must own its actual raw source.");var step=turn.steps[e.rawStepIndex];var definition=level.referenceVault;
            check(definition!=null&&step.removed.Count(r=>r.piece.id==e.rootId&&r.cause=="safe_open"&&Math.Abs(r.time-e.localTime)<.0002f)==1,"Reveal needs exactly one root retirement record, not one removal per member.");
            var before=step.before.pieces.Where(p=>p.family=="referencevault"&&p.ownerId==e.rootId).ToArray();
            check(before.Length==definition.width*definition.height&&!step.after.pieces.Any(p=>before.Any(b=>b.id==p.id)),"Reveal must retire every old shared-member ID in the same source.");
            var created=step.created.Where(p=>p.x>=definition.x&&p.x<definition.x+definition.width&&p.y>=definition.y&&p.y<definition.y+definition.height).OrderBy(p=>p.id).ToArray();
            check(e.createdIds!=null&&e.actorIds!=null&&e.createdPayload!=null&&e.createdIds.SequenceEqual(created.Select(p=>p.id))&&e.actorIds.SequenceEqual(created.Where(p=>p.family=="millcart").Select(p=>p.id))&&e.createdPayload.Length==created.Length&&created.Length==definition.payload.Length&&e.createdPayload.All(p=>created.Count(c=>c.id==p.id&&c.x==p.x&&c.y==p.y&&c.family==p.family&&c.hp==p.hp)==1),"Exact native payload IDs, cells, families, HP and deferred actors must materialize once.");
        }
        void VaultAccepted(TurnResult turn) {
            var actual=ValidateVaultRaw(game.Model.Level,turn,Need);
            if(automating) {
                string name=testingFixture?fixtureName:"Natural_"+game.CurrentSeed;
                var expected=(turtleFixtures.vaultContacts??Array.Empty<VaultContactExpectation>()).Where(e=>e.fixture==name&&e.seed==game.CurrentSeed&&e.actionIndex==requestedActionIndex).ToArray();
                foreach(var e in (turtleFixtures.vaultNoHits??Array.Empty<VaultNoHitExpectation>()).Where(e=>e.fixture==name&&e.seed==game.CurrentSeed&&e.actionIndex==requestedActionIndex)) {
                    ValidateVaultNoHitRaw(game.Model.Level,turn,e,Need);result.vaultNoHitWitnesses.Add(new VaultNoHitWitness{expected=e,runFixture=fixtureName,modelTurn=game.Model.Turn,rawPassed=true});result.vaultNoHitsRequired++;
                }
                Need(expected.Length==actual.Count,"Every ordered native vault credit must appear exactly once, including explicit zero actions.");
                foreach(var e in expected) {
                    var found=actual.Where(a=>a.rawStepIndex==e.rawStepIndex&&a.rawDamageIndex==e.rawDamageIndex&&a.rootId==e.rootId&&a.x==e.x&&a.y==e.y&&a.beforeHP==e.beforeHP&&a.afterHP==e.afterHP&&a.beforeColor==e.beforeColor&&a.afterColor==e.afterColor&&a.activation==e.activation&&a.sourceKind==e.sourceKind&&Math.Abs(a.localTime-e.localTime)<.0002f&&a.phaseChanged==e.phaseChanged&&a.opened==e.opened).ToArray();
                    Need(e.clockConvention=="whole_turn"&&found.Length==1,"Raw damage index/quota/color/root/source fact differs from native.");
                    result.vaultWitnesses.Add(new VaultContactWitness{expected=e,runFixture=fixtureName,modelTurn=game.Model.Turn,rawPassed=true});result.vaultFactsRequired++;
                }
            }
            foreach(var audit in actual) {
                audit.fixture=fixtureName;audit.seed=(int)game.CurrentSeed;audit.actionIndex=requestedActionIndex;result.vaultRaw.Add(audit);
                if(!audit.opened)continue;var definition=game.Model.Level.referenceVault;var step=turn.steps[audit.rawStepIndex];
                var created=step.created.Where(p=>p.x>=definition.x&&p.x<definition.x+definition.width&&p.y>=definition.y&&p.y<definition.y+definition.height).OrderBy(p=>p.id).ToArray();
                if(automating) {
                    string name=testingFixture?fixtureName:"Natural_"+game.CurrentSeed;
                    var native=(turtleFixtures.vaultReveals??Array.Empty<VaultRevealExpectation>()).Where(e=>e.fixture==name&&e.seed==game.CurrentSeed&&e.actionIndex==requestedActionIndex&&e.rawStepIndex==audit.rawStepIndex&&e.rootId==audit.rootId).ToArray();
                    Need(native.Length==1&&Math.Abs(native[0].localTime-audit.localTime)<.0002f,"Actual reveal must have one exact native declaration.");ValidateVaultRevealRaw(game.Model.Level,turn,native[0],Need);
                }
                Need(!result.vaultReveals.Any(a=>a.fixture==fixtureName&&a.seed==game.CurrentSeed),"The same route cannot reveal its vault twice.");
                result.vaultReveals.Add(new VaultRevealAudit{fixture=fixtureName,seed=(int)game.CurrentSeed,actionIndex=requestedActionIndex,rawStepIndex=audit.rawStepIndex,rootId=audit.rootId,localTime=audit.localTime,createdIds=created.Select(p=>p.id).ToArray(),actorIds=created.Where(p=>p.family=="millcart").Select(p=>p.id).ToArray(),createdPayload=created,rawPassed=true});
            }
            UpdateDeferredCounts();
        }
        public static void ValidateVaultCompiled(IList<BoardStep> queue,VaultContactExpectation e,Action<bool,string> check) {
            int owners=0;float prefix=0;
            for(int phase=0;phase<queue.Count;phase++) {
                foreach(var track in QualifiedTracks(queue[phase]).Where(t=>t.step.kind==e.sourceKind&&(t.step.playbackTracks==null||t.step.playbackTracks.Count==0))) {
                    if(e.rawDamageIndex<0||e.rawDamageIndex>=track.step.damage.Count)continue;var d=track.step.damage[e.rawDamageIndex];
                    if(d.family!="referencevault"||d.id!=e.rootId||d.activation!=e.activation||d.beforeHP!=e.beforeHP||d.afterHP!=e.afterHP||d.beforeColor!=e.beforeColor||d.afterColor!=e.afterColor||Math.Abs(d.time-e.localTime)>.0002f)continue;
                    check(track.step.before.pieces.Any(p=>p.id==e.rootId&&p.IsAnchor&&p.family=="referencevault"&&p.x==e.x&&p.y==e.y),"Compiled credit must own the actual source-root snapshot.");
                    check(e.clockConvention=="whole_turn"&&phase==e.phaseIndex&&Math.Abs(prefix-e.phasePrefix)<.0002f&&Math.Abs(prefix+track.start-e.sourceTrackStart)<.0002f&&Math.Abs(track.lead-e.sourceLead)<.0002f&&Math.Abs(track.holdAt-e.sourceHoldAt)<.0002f&&Math.Abs(track.holdFor-e.sourceHoldFor)<.0002f&&Math.Abs(prefix+track.start+BoardPlayback.ClockTime(d.time,track.lead,track.holdAt,track.holdFor)-e.contactGlobal)<.0002f,"Prepared vault source owner/phase/hold/contact clocks differ from native.");owners++;
                }
                prefix+=queue[phase].duration;
            }
            check(owners==1,"Every raw vault damage index needs one exact prepared source owner.");
        }
        public static void ValidateVaultNoHitCompiled(IList<BoardStep> queue,VaultNoHitExpectation e,Action<bool,string> check) {
            int owners=0;float prefix=0;
            for(int phase=0;phase<queue.Count;phase++) {
                foreach(var t in QualifiedTracks(queue[phase]).Where(t=>t.step.kind==e.sourceKind&&(t.step.playbackTracks==null||t.step.playbackTracks.Count==0)&&Math.Abs(prefix+t.start-e.sourceTrackStart)<.0002f)) {
                    check(phase==e.phaseIndex&&Math.Abs(prefix-e.phasePrefix)<.0002f&&Math.Abs(t.lead-e.sourceLead)<.0002f&&Math.Abs(t.holdAt-e.sourceHoldAt)<.0002f&&Math.Abs(t.holdFor-e.sourceHoldFor)<.0002f&&t.step.before.pieces.Any(p=>p.id==e.rootId&&p.IsAnchor&&p.family=="referencevault"&&p.hp==e.hp&&p.color==e.color)&&!t.step.damage.Any(d=>d.id==e.rootId),"No-hit prepared owner/quota/clocks differ.");
                    var times=t.step.removed.Where(r=>r.cause=="match"&&r.piece.color==e.matchedColor).Select(r=>r.time).Distinct().ToArray();
                    check(times.Length==1&&Math.Abs(prefix+t.start+BoardPlayback.ClockTime(times.Single(),t.lead,t.holdAt,t.holdFor)-e.contactGlobal)<.0002f,"No-hit must bind the actual wrong-color contact time.");owners++;
                }
                prefix+=queue[phase].duration;
            }
            check(owners==1,"Wrong-color no-hit needs one exact source owner.");
        }
        public static void ValidateVaultRevealCompiled(IList<BoardStep> queue,VaultRevealExpectation e,VaultContactExpectation credit,Action<bool,string> check) {
            check(credit!=null&&credit.opened&&credit.fixture==e.fixture&&credit.seed==e.seed&&credit.actionIndex==e.actionIndex&&credit.rawStepIndex==e.rawStepIndex&&credit.rootId==e.rootId&&Math.Abs(credit.localTime-e.localTime)<.0002f,"Reveal must bind its actual final ordered quota credit.");
            check(e.clockConvention=="whole_turn"&&e.phaseIndex==credit.phaseIndex&&Math.Abs(e.phasePrefix-credit.phasePrefix)<.0002f&&Math.Abs(e.sourceTrackStart-credit.sourceTrackStart)<.0002f&&Math.Abs(e.sourceLead-credit.sourceLead)<.0002f&&Math.Abs(e.sourceHoldAt-credit.sourceHoldAt)<.0002f&&Math.Abs(e.sourceHoldFor-credit.sourceHoldFor)<.0002f&&Math.Abs(e.contactGlobal-credit.contactGlobal)<.0002f,"Reveal source phase/lead/hold/contact clocks differ from its original final credit.");
            ValidateVaultCompiled(queue,credit,check);
        }
        void VaultStepStarted() {
            if(!automating||game.VerificationStartupPending)return;
            foreach(var w in result.vaultNoHitWitnesses.Where(w=>w.runFixture==fixtureName&&w.expected.seed==game.CurrentSeed&&w.expected.actionIndex==requestedActionIndex&&w.modelTurn==game.Model.Turn&&!w.compiledPassed)){ValidateVaultNoHitCompiled(Read<List<BoardStep>>("queue"),w.expected,Need);w.compiledPassed=true;}
            foreach(var witness in result.vaultWitnesses.Where(w=>w.runFixture==fixtureName&&w.expected.seed==game.CurrentSeed&&w.expected.actionIndex==requestedActionIndex&&w.modelTurn==game.Model.Turn&&!w.compiledPassed)) {
                ValidateVaultCompiled(Read<List<BoardStep>>("queue"),witness.expected,Need);witness.compiledPassed=true;
            }
            string name=testingFixture?fixtureName:"Natural_"+game.CurrentSeed;
            foreach(var r in result.vaultReveals.Where(r=>r.fixture==fixtureName&&r.seed==game.CurrentSeed&&r.actionIndex==requestedActionIndex&&!r.compiledPassed)) {
                var expected=turtleFixtures.vaultReveals.Single(e=>e.fixture==name&&e.seed==r.seed&&e.actionIndex==r.actionIndex&&e.rootId==r.rootId&&e.rawStepIndex==r.rawStepIndex);
                var credit=turtleFixtures.vaultContacts.Single(e=>e.fixture==name&&e.seed==r.seed&&e.actionIndex==r.actionIndex&&e.rootId==r.rootId&&e.rawStepIndex==r.rawStepIndex&&e.opened);
                ValidateVaultRevealCompiled(Read<List<BoardStep>>("queue"),expected,credit,Need);r.compiledPassed=true;
            }
        }
        void CheckVaultAction() {
            foreach(var w in result.vaultNoHitWitnesses.Where(w=>w.runFixture==fixtureName&&w.expected.seed==game.CurrentSeed&&w.expected.actionIndex==requestedActionIndex&&w.modelTurn==game.Model.Turn)){Need(w.rawPassed&&w.compiledPassed,"Wrong-color source no-hit proof incomplete.");if(!w.passed){w.passed=true;result.vaultNoHitsValidated++;}}

            foreach(var witness in result.vaultWitnesses.Where(w=>w.runFixture==fixtureName&&w.expected.seed==game.CurrentSeed&&w.expected.actionIndex==requestedActionIndex&&w.modelTurn==game.Model.Turn)) {
                Need(witness.rawPassed&&witness.compiledPassed,"Vault fact lacks its exact raw and full prepared source proof.");if(!witness.passed){witness.passed=true;result.vaultFactsValidated++;}
            }
            foreach(var r in result.vaultReveals.Where(r=>r.fixture==fixtureName&&r.seed==game.CurrentSeed&&r.actionIndex==requestedActionIndex))Need(r.rawPassed&&r.compiledPassed,"Reveal must retain its exact raw payload and final-credit compiled source.");
        }
        void ObserveSafeReadout() {
            var visual=Read<SafeVisual416>("safeVisual");if(!SafePresentation416.EnabledFor(game.Model.Level)){Need(visual==null,"Unexpected Safe renderer on a no-Safe native component.");return;}Need(visual!=null,"Reviewed Safe416 mesh presentation is missing.");
            var material=(Material)typeof(SafeVisual416).GetField("material",Private).GetValue(visual);
            var node=(GameObject)typeof(SafeVisual416).GetField("root",Private).GetValue(visual);
            var texture=visual.Preview?visual.Preview.texture:null;var bank=Read<M46AtlasBank>("bank");
            var retained=(IEnumerable)typeof(M46AtlasBank).GetField("externalTextures",Private).GetValue(bank);
            var cached=(IDictionary)typeof(M46AtlasBank).GetField("textures",Private).GetValue(bank);
            var current=Read<BoardStep>("current");var shown=SafePresentation416.Visible(Read<BoardSnapshot>("idle"),current,game.VerificationPlaybackAge);
            var locks=Hud.SafeLocks416;Need(locks!=null&&Hud.SafeDesign416,"The actual centered SafeLockHUD416 caller is required; legacy counter fields cannot qualify this level.");
            var text=(Text)typeof(SafeLockHUD416).GetField("count",Private).GetValue(locks);var icon=(Image)typeof(SafeLockHUD416).GetField("icon",Private).GetValue(locks);var rim=(Image)typeof(SafeLockHUD416).GetField("rim",Private).GetValue(locks);var badge=locks.Bounds;
            var row=new SafeReadout{frame=Time.frameCount,turn=game.Model.Turn,seed=(int)game.CurrentSeed,fixture=fixtureName,phase=game.VerificationPlaybackKind,phaseAge=game.VerificationPlaybackAge,
                visible=visual.Visible,opening=visual.Opening,openingAge=visual.OpeningAge,texture=texture?texture.name:"",previewMaterialSame=texture&&material&&material.mainTexture==texture,
                textureRetained=texture&&retained.Cast<object>().Any(t=>ReferenceEquals(t,texture)),cached=cached.Contains("HOTR_Safe416/Safe"),cacheBytes=bank.TextureBytes,cacheBudget=bank.TextureBudget,
                shownHP=shown?.hp??0,shownColor=shown?.color??-1,counterText=text?text.text:"",counterActive=badge&&badge.gameObject.activeInHierarchy,
                counterValue=locks.Remaining,counterColor=locks.PhaseColor,counterIconTexture=icon&&icon.sprite?icon.sprite.texture.name:"",counterIconRect=icon&&icon.sprite?icon.sprite.rect:default,counterInk=text?text.color:Color.clear,counterRim=rim?rim.color:Color.clear,rootPosition=node.transform.localPosition,rootScale=node.transform.localScale,
                worldTurtles=result.worldTurtles,deferredTurtles=result.deferredTurtles,worldCoins=result.worldCoins,deferredCoins=result.deferredCoins,worldCrates=result.worldCrates,deferredCrates=result.deferredCrates,members=result.vaultMembers};
            var iconExpected=shown==null?null:previewAssets.Get("tile"+shown.color);
            row.counterIconMatches=shown==null||icon&&icon.sprite&&iconExpected&&icon.sprite.texture==iconExpected.texture&&icon.sprite.rect==iconExpected.rect;
            var camera=Read<Camera>("view");var boardRoot=Read<Transform>("root");var center=game.Model.Level.referenceVault;
            var expectedScreen=camera.WorldToScreenPoint(boardRoot.TransformPoint((Vector3)Position.Invoke(game,new object[]{center.x+(center.width-1)*.5f,center.y+(center.height-1)*.5f})));
            var actualScreen=RectTransformUtility.WorldToScreenPoint(null,badge.TransformPoint(badge.rect.center));row.counterScreenX=actualScreen.x;row.counterScreenY=actualScreen.y;row.counterCenterMatches=Vector2.Distance(actualScreen,new Vector2(expectedScreen.x,expectedScreen.y))<2;
            var expectedLocal=(Vector3)Position.Invoke(game,new object[]{center.x+(center.width-1)*.5f,center.y+(center.height-1)*.5f});row.rootGeometryMatches=Vector2.Distance(new Vector2(row.rootPosition.x,row.rootPosition.y),new Vector2(expectedLocal.x,expectedLocal.y))<.002f&&Vector3.Distance(row.rootScale,Vector3.one)<.002f;
            row.counterMatches=shown==null?!row.counterActive:row.counterActive&&row.counterText==shown.hp.ToString()&&row.counterValue==shown.hp&&row.counterColor==shown.color;
            foreach(var renderer in node.GetComponentsInChildren<MeshRenderer>(true)) {
                var mesh=renderer.GetComponent<MeshFilter>()?.sharedMesh;float alpha=mesh&&mesh.colors.Length>0?mesh.colors.Max(c=>c.a):0;
                row.parts.Add(new SafeMeshPart{name=renderer.name,texture=renderer.sharedMaterial&&renderer.sharedMaterial.mainTexture?renderer.sharedMaterial.mainTexture.name:"",shader=renderer.sharedMaterial&&renderer.sharedMaterial.shader?renderer.sharedMaterial.shader.name:"",order=renderer.sortingOrder,vertices=mesh?mesh.vertexCount:0,enabled=renderer.enabled,active=renderer.gameObject.activeInHierarchy,visible=renderer.isVisible,materialOwned=renderer.sharedMaterial==material,textureOwned=texture&&renderer.sharedMaterial&&renderer.sharedMaterial.mainTexture==texture,alpha=alpha,position=renderer.transform.localPosition,scale=renderer.transform.localScale,bounds=mesh?mesh.bounds:default});
            }
            result.safeReadout=row;result.safeMeshSamples++;
            if(!row.textureRetained||!row.previewMaterialSame){result.safeRetentionFaults++;Need(false,"Live Safe mesh/preview texture lost the existing atlas retention ownership.");}
            Need(row.parts.Count==3&&row.parts.All(p=>p.materialOwned&&p.textureOwned&&p.vertices>0),"Safe frame/doors lack actual owned textured meshes.");
        }
        void CheckVaultCompletion() {
            Need(VaultQualificationReady&&result.vaultFactsRequired==result.vaultFactsValidated&&result.vaultFactsRequired==result.expectedVaultFacts&&result.vaultWindowsRequired==result.expectedVaultWindows&&result.vaultWindowsValidated==result.vaultWindowsRequired&&result.vaultBeforeValidated==result.vaultBeforeRequired&&result.vaultAfterValidated==result.vaultAfterRequired&&result.vaultDoorOpenRequired==result.vaultDoorOpenValidated&&result.vaultNoHitsRequired==result.vaultNoHitsValidated,"Native Vault fact and physical observation qualification is incomplete.");
        }
    }
}
#endif
