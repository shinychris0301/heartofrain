#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public sealed partial class ChapterTwoAndroidProbe {
        [Serializable] public sealed class PowerItemExpectation {
            public int actionIndex,actorId,row,direction,fromX,toX,itemId,itemKind,itemX,itemY,downstreamTargetId;
            public string rollSourceId,triggerSourceId,clockConvention;
            public float contactLocalTime,rollTrackStart,powerTrackStart,sourceLeadIn,downstreamHitLocalTime;
            public float sourceHoldAt,sourceHoldFor;
            public bool alreadyQueued;
            public int priorTriggerOriginId;
            public float priorTriggerTime;
        }
        [Serializable] public sealed class PowerItemSample {
            public int frame;
            public float wall,elapsed,shellX,sourceAge;
            public bool actualWorldBody,powerStartup,closedShell,noWorldSprite;
            public string startupRenderKind;
        }
        [Serializable] public sealed class PowerItemLifecycle {
            public string origin,sourceKind,sourceId;
            public int birthRawStepIndex=-1,promotionRawStepIndex=-1,creationPhaseIndex=-1;
            public float creationPhasePrefix,creationSourceTrackStart,creationTriggerLocalTime,creationTriggerGlobal,worldStart,worldEnd;
            public bool rawPassed,compiledPassed;
        }
        [Serializable] public sealed class PowerItemAudit {
            public string fixture;
            public PowerItemExpectation expected;
            public bool rawPassed,compiledPassed,seenInitialWorldBody,seenWorldBodyRetired,seenNoWorldSprite;
            public bool seenPowerStartup,seenShellAtContact,seenShellContinue,posePassed,videoRecorded;
            public bool seenHeldStartup,seenResumedPayload;
            public bool startupUsedMesh,startupUsedSprite;
            public bool seenEarnedPreHandoffWorldBody,worldOwnershipCaptured;
            public int preActionTurn,worldOwnerFrame=-1;
            public float worldOwnerElapsed=-1;
            public string worldTextureName;
            public Rect worldOwnerRect;
            public int worldOwnerOrder;
            public PowerItemLifecycle lifecycle;
            public float baseClock=-1,rollStartGlobal,contactGlobal,powerStartGlobal,worldHandoffGlobal,rollEndGlobal,startupBeginGlobal,startupEndGlobal;
            public float payloadHoldAt,payloadHoldFor;
            public int phaseIndex;
            public float phasePrefix,actualPhaseClock=-1;
            public List<PowerItemSample> samples=new List<PowerItemSample>();
            [NonSerialized] public Texture worldTexture;
            [NonSerialized] public Rect worldRect;
            [NonSerialized] public int worldOrder;
        }
        readonly List<PowerItemAudit> activePowerItems=new List<PowerItemAudit>();
        readonly HashSet<int> recordedItemKinds=new HashSet<int>();
        readonly List<MeshRenderer> powerMeshRenderers=new List<MeshRenderer>(48);
        readonly List<Vector3> powerMeshVertices=new List<Vector3>(256);
        readonly List<Vector2> powerMeshUvs=new List<Vector2>(256);
        readonly List<Color32> powerMeshColors=new List<Color32>(256);
        readonly List<int> powerMeshTriangles=new List<int>(384);
        MaterialPropertyBlock powerMeshBlock;
        bool queuedItemVideo,heldItemVideo;

        public static PowerItemLifecycle ValidatePowerItemLifecycleRaw(TurnResult turn,PowerItemExpectation e,TurtleExpectation creator,Action<bool,string> check) {
            var initial=turn.steps.First().before.pieces.SingleOrDefault(p=>p.id==e.itemId);
            if(initial!=null&&initial.family=="power") {
                check(initial.power==e.itemKind&&initial.x==e.itemX&&initial.y==e.itemY,"Authored item must own its exact pre-action kind/cell.");
                return new PowerItemLifecycle{origin="authored_pre_action",rawPassed=true};
            }
            var promotions=turn.steps.Select((step,index)=>new{step,index}).Where(v=>v.step.created.Any(p=>p.id==e.itemId&&p.family=="power")).ToArray();
            check(promotions.Length==1,"Earned item needs one unique engine-created power promotion.");var promotion=promotions.Single();
            var before=promotion.step.before.pieces.SingleOrDefault(p=>p.id==e.itemId);var after=promotion.step.after.pieces.SingleOrDefault(p=>p.id==e.itemId);
            check(before!=null&&before.family=="gem"&&after!=null&&after.family=="power"&&after.power==e.itemKind&&after.x==e.itemX&&after.y==e.itemY&&
                promotion.step.created.Count(p=>p.id==e.itemId&&p.family=="power"&&p.power==e.itemKind&&p.x==e.itemX&&p.y==e.itemY)==1,"Earned ownership must bind the original gem ID's exact power promotion/kind/cell.");
            int rollIndex=turn.steps.FindIndex(s=>s.turtleRoll?.actorId==e.actorId&&s.turtleRoll.sourceId==e.rollSourceId);
            check(creator!=null&&creator.actorId==e.actorId&&creator.sourceId==e.rollSourceId&&creator.sourceKind==promotion.step.kind&&promotion.index<rollIndex&&
                !turn.steps.Skip(promotion.index+1).Take(rollIndex-promotion.index-1).Any(s=>s.motion.Any(m=>m.id==e.itemId)||s.removed.Any(r=>r.piece.id==e.itemId))&&
                promotion.step.obstacleContacts.Any(c=>c.activation=="turtle_trigger/"+e.rollSourceId&&promotion.step.before.pieces.Any(p=>p.id==e.actorId&&p.x==c.x&&p.y==c.y)),"Earned promotion must belong to the real earlier full-contact source, without intervening item transport/removal.");
            return new PowerItemLifecycle{origin="earned_promotion",sourceKind=promotion.step.kind,sourceId=e.rollSourceId,promotionRawStepIndex=promotion.index,
                birthRawStepIndex=turn.steps.FindIndex(s=>s.motion.Any(m=>m.id==e.itemId&&m.spawned)),rawPassed=true};
        }
        public static void ValidatePowerItemLifecycleWindow(PowerItemExpectation e,PowerItemLifecycle life,Action<bool,string> check) {
            check(life.origin=="earned_promotion"&&!e.alreadyQueued&&Math.Abs(life.worldStart-e.rollTrackStart)<.0002f&&Math.Abs(life.worldEnd-e.powerTrackStart)<.0002f&&
                life.worldStart<life.worldEnd&&life.creationTriggerGlobal<=life.worldStart+.0002f,"Earned world ownership needs its exact creation-bound pre-handoff window, never a later source frame.");
        }
        public static void ValidatePowerItemLifecycleCompiled(IList<BoardStep> queue,PowerItemExpectation e,TurtleExpectation creator,PowerItemLifecycle life,Action<bool,string> check) {
            check(life!=null&&life.rawPassed,"Power-item lifecycle raw proof is missing.");if(life.origin=="authored_pre_action"){life.compiledPassed=true;return;}
            ValidateTurtleCompiled(queue,creator,check);int owners=0;float prefix=0;
            for(int phase=0;phase<queue.Count;phase++) {
                foreach(var track in QualifiedTracks(queue[phase]).Where(t=>t.step.kind==life.sourceKind&&(t.step.playbackTracks==null||t.step.playbackTracks.Count==0)&&t.step.created.Any(p=>p.id==e.itemId&&p.family=="power"&&p.power==e.itemKind&&p.x==e.itemX&&p.y==e.itemY))) {
                    var contacts=track.step.obstacleContacts.Where(c=>c.activation=="turtle_trigger/"+life.sourceId&&track.step.before.pieces.Any(p=>p.id==e.actorId&&p.x==c.x&&p.y==c.y)).ToArray();
                    check(contacts.Length==1,"Earned creation owner needs one actual same-actor full-contact trigger.");owners++;
                    life.creationPhaseIndex=phase;life.creationPhasePrefix=prefix;life.creationSourceTrackStart=prefix+track.start;life.creationTriggerLocalTime=contacts[0].time;
                    life.creationTriggerGlobal=prefix+track.start+BoardPlayback.ClockTime(contacts[0].time,track.lead,track.holdAt,track.holdFor);
                }
                prefix+=queue[phase].duration;
            }
            check(owners==1&&creator.sourceId==life.sourceId&&Math.Abs(life.creationSourceTrackStart-creator.sourceTrackStart)<.0002f&&
                Math.Abs(life.creationTriggerLocalTime-creator.sourceContactLocalTime)<.0002f&&Math.Abs(life.creationTriggerGlobal-creator.sourceContactGlobal)<.0002f&&
                Math.Abs(life.creationTriggerGlobal-e.rollTrackStart)<.0002f,"Earned creation source/phase/trigger clocks differ from the native actor/source contract.");
            life.worldStart=e.rollTrackStart;life.worldEnd=e.powerTrackStart;ValidatePowerItemLifecycleWindow(e,life,check);life.compiledPassed=true;
        }
        public static int ValidatePowerItemLifecycleNegativeCases(TurnResult turn,PowerItemExpectation e,TurtleExpectation creator,PowerItemLifecycle life,Action<bool,string> check) {
            check(life.origin=="earned_promotion","Lifecycle negatives require the qualified earned item.");int count=0;
            void Strict(bool ok,string detail){if(!ok)throw new InvalidOperationException(detail);}
            void Reject(Action test){bool rejected=false;try{test();}catch(InvalidOperationException){rejected=true;}check(rejected,"Forged power promotion/source/window passed lifecycle verification.");count++;}
            var bad=JsonUtility.FromJson<TurnResult>(JsonUtility.ToJson(turn));bad.steps[life.promotionRawStepIndex].created.Single(p=>p.id==e.itemId).power=-999;
            Reject(()=>ValidatePowerItemLifecycleRaw(bad,e,creator,Strict));
            var wrong=JsonUtility.FromJson<TurtleExpectation>(JsonUtility.ToJson(creator));wrong.sourceId+="_forged";
            Reject(()=>ValidatePowerItemLifecycleRaw(turn,e,wrong,Strict));
            var window=JsonUtility.FromJson<PowerItemLifecycle>(JsonUtility.ToJson(life));window.worldStart=window.worldEnd+.1f;
            Reject(()=>ValidatePowerItemLifecycleWindow(e,window,Strict));return count;
        }

        public static void ValidatePowerItemRaw(TurnResult turn,PowerItemExpectation e,Action<bool,string> check) {
            var rolls=turn.steps.Where(s=>s.turtleRoll!=null&&s.turtleRoll.actorId==e.actorId&&
                s.turtleRoll.sourceId==e.rollSourceId&&s.turtleRoll.row==e.row&&s.turtleRoll.direction==e.direction&&
                s.turtleRoll.fromX==e.fromX&&s.turtleRoll.toX==e.toX).ToArray();
            check(rolls.Length==1,"Power item needs one exact original Turtle activation.");var roll=rolls.Single();
            var item=roll.before.pieces.SingleOrDefault(p=>p.id==e.itemId);
            check(item!=null&&item.family=="power"&&item.power==e.itemKind&&item.x==e.itemX&&item.y==e.itemY&&
                item.y==e.row&&(e.direction>0?e.itemX>e.fromX&&e.itemX<=e.toX:e.itemX<e.fromX&&e.itemX>=e.toX),
                "The consumed item must be the original power ID/kind on the actual roll path.");
            var contacts=roll.turtlePowerContacts.Where(c=>c.actorId==e.actorId&&c.itemId==e.itemId).ToArray();
            check(contacts.Length==1,"Power item needs one exact engine contact fact.");var contact=contacts.Single();
            check(contact.rollSourceId==e.rollSourceId&&contact.powerActivationId==e.triggerSourceId&&contact.power==e.itemKind&&
                contact.x==e.itemX&&contact.y==e.itemY&&contact.alreadyQueued==e.alreadyQueued&&Math.Abs(contact.time-e.contactLocalTime)<.0002f,
                "Original item/contact/activation identity or crossing clock differs from native qualification.");
            var actorMotion=roll.motion.Single(m=>m.id==e.actorId);
            float crossing=roll.turtleRoll.rollStart+Math.Abs(e.itemX-e.fromX)*actorMotion.seconds/Math.Abs(e.toX-e.fromX);
            check(Math.Abs(crossing-contact.time)<.0002f,"Power item retirement must occur at the moving shell's physical crossing.");
            var removals=turn.steps.SelectMany(s=>s.removed).Where(r=>r.piece.id==e.itemId).ToArray();
            check(removals.Length==1&&removals[0].cause=="turtle_power"&&roll.removed.Contains(removals[0])&&
                Math.Abs(removals[0].time-contact.time)<.0002f,"Power item must retire world ownership exactly once at contact, without a duplicate source body.");
            var sources=turn.steps.Where(s=>s.kind=="power"&&s.powerSourceSnapshot?.id==e.itemId).ToArray();
            check(sources.Length==1,"Traversed item must fire exactly once from its retained original source.");var source=sources.Single();
            var snapshot=source.powerSourceSnapshot;var trigger=source.turtlePowerTrigger;
            check(PowerSource(source)==e.triggerSourceId&&source.powerPlan!=null&&source.powerPlan.kind==e.itemKind&&
                source.powerPlan.originX==e.itemX&&source.powerPlan.originY==e.itemY&&snapshot.family=="power"&&snapshot.power==e.itemKind&&
                snapshot.x==e.itemX&&snapshot.y==e.itemY&&trigger!=null&&trigger.itemId==e.itemId&&trigger.actorId==e.actorId&&
                trigger.rollSourceId==e.rollSourceId&&trigger.powerActivationId==e.triggerSourceId&&trigger.alreadyQueued==e.alreadyQueued,
                "Detached activation must preserve its original kind/cell, engine source ID and exact Turtle contact.");
            if(e.alreadyQueued)check(source.triggerOriginId==e.priorTriggerOriginId&&Math.Abs(source.triggerTime-e.priorTriggerTime)<.0002f,
                "An already queued item must preserve the original triggering source and clock.");
            if(e.downstreamTargetId>0) {
                var target=roll.before.pieces.SingleOrDefault(p=>p.id==e.downstreamTargetId);
                var hits=roll.damage.Where(d=>d.id==e.downstreamTargetId&&Math.Abs(d.time-e.downstreamHitLocalTime)<.0002f).ToArray();
                check(target!=null&&hits.Length==1&&hits[0].beforeHP==target.hp&&hits[0].afterHP==Math.Max(0,target.hp-1),
                    "The original shell must hit its exact qualified downstream target once at the qualified clock.");
                var after=roll.after.pieces.SingleOrDefault(p=>p.id==e.downstreamTargetId);
                if(hits[0].afterHP==0)check(after==null&&roll.removed.Count(r=>r.piece.id==e.downstreamTargetId)==1,
                    "A depleted downstream obstacle must be removed exactly once.");
                else check(after!=null&&after.hp==hits[0].afterHP&&after.x==target.x&&after.y==target.y&&
                    (e.direction>0?e.toX<target.x:e.toX>target.x)&&roll.removed.All(r=>r.piece.id!=target.id),
                    "A surviving reinforced target must keep its identity/HP/position and stop the shell before crossing.");
            }
            if(e.toX==e.itemX)check(roll.after.pieces.Any(p=>p.id==e.actorId&&p.x==e.itemX&&p.y==e.row)&&
                source.after.pieces.Any(p=>p.id==e.actorId&&p.family=="millcart")&&source.removed.All(r=>r.piece.id!=e.actorId),
                "A detached endpoint power must not remove the Turtle occupying its old source cell.");
            check(turn.steps.Where(s=>s.kind=="power").Select(PowerSource).Distinct().Count()==turn.steps.Count(s=>s.kind=="power"),
                "Traversing a queued item must not duplicate an activation or introduce a repeated chain.");
        }

        // Return actual compiled raw-track clocks. Top-level duration prefixes,
        // parent lead-in and child visibility gates are all preserved.
        public static float[] ValidatePowerItemCompiled(IList<BoardStep> queue,PowerItemExpectation e,Action<bool,string> check) {
            check(e.clockConvention=="whole_turn","Item clocks must explicitly use whole_turn compiled coordinates.");
            float rollStart=float.NaN,contactGlobal=float.NaN,powerStart=float.NaN,lead=float.NaN,bodyEnd=float.NaN,startupBegin=float.NaN,startupEnd=float.NaN,holdAt=0,holdFor=0,phasePrefix=0;int rolls=0,powers=0,rollPhase=-1,powerPhase=-1;
            void Walk(BoardStep step,Func<float,float> clock,float gate,PlaybackTrack owningTrack,int phase,float prefix) {
                if(step.turtleRoll?.actorId==e.actorId&&step.turtleRoll.sourceId==e.rollSourceId&&
                    step.turtleRoll.fromX==e.fromX&&step.turtleRoll.toX==e.toX) {
                    rollStart=clock(0);contactGlobal=clock(e.contactLocalTime);bodyEnd=clock(Math.Min(step.duration,step.turtleRoll.unrollStart+.18f));rollPhase=phase;phasePrefix=prefix;rolls++;
                }
                if(step.kind=="power"&&PowerSource(step)==e.triggerSourceId&&step.powerSourceSnapshot?.id==e.itemId) {
                    powerStart=Math.Max(gate,clock(0));lead=owningTrack?.leadIn??0;holdAt=owningTrack?.holdAt??0;holdFor=owningTrack?.holdFor??0;powerPhase=phase;powers++;
                    int atlas=BoardPresentation.PowerAtlas(e.itemKind);
                    var bodies=(step.powerPlan.powers??new ReviewPower[0]).Where(p=>p.atlas==atlas&&p.x==e.itemX&&p.y==e.itemY).ToArray();
                    var effects=(step.powerPlan.effects??new ReviewFx[0]).Where(f=>f.atlas==atlas&&f.order==22&&f.x==e.itemX&&f.y==e.itemY).ToArray();
                    check(bodies.Length+effects.Length>0,"Detached source needs its actual existing startup body/effect phase.");
                    startupBegin=Math.Max(gate,clock(Math.Min(bodies.Length>0?bodies.Min(p=>p.begin):float.MaxValue,effects.Length>0?effects.Min(f=>f.start):float.MaxValue)));
                    startupEnd=clock(Math.Max(bodies.Length>0?bodies.Max(p=>p.end):0,effects.Length>0?effects.Max(f=>f.start+f.duration):0));
                }
                foreach(var track in step.playbackTracks??new List<PlaybackTrack>())
                    Walk(track.step,t=>clock(BoardPlayback.TrackTime(track,t)),Math.Max(gate,clock(track.start)),track,phase,prefix);
            }
            float prefix=0;for(int index=0;index<queue.Count;index++){var step=queue[index];float at=prefix;Walk(step,t=>at+t,prefix,null,index,prefix);prefix+=step.duration;}
            check(rolls==1&&powers==1,"Every consumed item needs one compiled original roll and exact detached power source.");
            check(rollPhase==powerPhase,"The consumed source and its original roll must share their actual compiled parent phase.");
            check(Math.Abs(rollStart-e.rollTrackStart)<.0002f&&Math.Abs(powerStart-e.powerTrackStart)<.0002f&&Math.Abs(lead-e.sourceLeadIn)<.0002f,
                "Actual live roll/power clocks differ from the newly qualified native item fixture.");
            check(Math.Abs(holdAt-e.sourceHoldAt)<.0002f&&Math.Abs(holdFor-e.sourceHoldFor)<.0002f,
                "Actual anticipation hold differs from native source/payload qualification.");
            float contact=contactGlobal;
            if(e.alreadyQueued)check(powerStart<=contact+.0002f,
                "An already queued activation must retain its qualified earlier startup.");
            else check(Math.Abs(powerStart-contact)<.0002f&&lead==0,"Newly consumed power startup must begin at crossing with full normal anticipation.");
            return new[]{rollStart,contact,powerStart,bodyEnd,startupBegin,startupEnd,holdAt,holdFor,(float)rollPhase,phasePrefix};
        }

        bool SelectPowerItemVideo(TurtleFixture fixture) {
            var e=fixture.itemExpectations.First();
            bool selected=fixture.itemExpectations.Length>0;recordedItemKinds.Add(e.itemKind);
            if(e.alreadyQueued&&!queuedItemVideo){selected=true;queuedItemVideo=true;}
            if(!heldItemVideo&&fixture.itemExpectations.Any(item=>item.sourceHoldFor>.045f)){selected=true;heldItemVideo=true;}
            if(selected)foreach(var audit in activePowerItems)audit.videoRecorded=true;
            return selected;
        }
        IEnumerator WaitPowerItemVideo() {
            string path=At("PowerItemVideoReady.json");if(File.Exists(path))File.Delete(path);
            result.status=result.commandState="WAIT_POWER_ITEM_VIDEO";Save();
            float until=Time.realtimeSinceStartup+120;bool accepted=false;
            while(Time.realtimeSinceStartup<until&&!accepted) {
                if(File.Exists(path)) {
                    var request=JsonUtility.FromJson<VideoReady>(File.ReadAllText(path));File.Delete(path);
                    accepted=request!=null&&request.runId==result.runId&&request.commandId==result.commandId&&request.fixture==fixtureName;
                }
                if(!accepted)yield return null;
            }
            Need(accepted,"Host must record the labelled power-item component before its actual handler runs.");
            result.powerItemVideos++;result.recordedFixtures.Add(fixtureName);
            if(turtleFixtures.cases.Single(c=>c.name==fixtureName).caseType=="one_cell")result.oneCellVideoHandshakes++;
            result.commandState="RUNNING";Save();
        }
        void PowerItemStepStarted() {
            if(activePowerItems.Count==0)return;
            // A pure swap head is intentionally published before its worker
            // installs the remaining queue. Validate only the complete tail.
            if(game.VerificationStartupPending){result.itemPrefixDeferrals++;return;}
            foreach(var audit in activePowerItems) {
                if(!audit.compiledPassed) {
                    var times=ValidatePowerItemCompiled(Read<List<BoardStep>>("queue"),audit.expected,Need);
                    audit.rollStartGlobal=times[0];audit.contactGlobal=times[1];audit.powerStartGlobal=times[2];audit.rollEndGlobal=times[3];
                    audit.worldHandoffGlobal=audit.expected.alreadyQueued?Math.Min(times[1],times[2]):times[1];
                    audit.startupBeginGlobal=times[4];audit.startupEndGlobal=times[5];audit.compiledPassed=true;
                    audit.payloadHoldAt=times[6];audit.payloadHoldFor=times[7];audit.phaseIndex=(int)times[8];audit.phasePrefix=times[9];
                    var creator=turtleFixtures.cases.Single(c=>c.name==fixtureName).expectations.Single(v=>v.actorId==audit.expected.actorId&&v.sourceId==audit.expected.rollSourceId);
                    ValidatePowerItemLifecycleCompiled(Read<List<BoardStep>>("queue"),audit.expected,creator,audit.lifecycle,Need);
                    if(audit.lifecycle.origin=="earned_promotion")Need(audit.lifecycle.creationPhaseIndex==audit.phaseIndex,"Earned world proof must use the actual owning roll phase.");
                    result.itemFullQueueChecks++;
                }
                if(audit.baseClock<0&&Read<int>("queueIndex")-1==audit.phaseIndex) {
                    audit.actualPhaseClock=game.VerificationPlaybackClock;
                    audit.baseClock=audit.actualPhaseClock-audit.phasePrefix;
                }
            }
        }
        SpriteRenderer ActualDrawRenderer(DrawSprite draw) {
            if(draw==null)return null;
            var sprite=poseBank.Get(draw);var position=(Vector3)Position.Invoke(game,new object[]{draw.x,draw.y});
            SpriteRenderer found=null;
            foreach(var renderer in poseRenderers)if(renderer.enabled&&renderer.sprite&&renderer.sprite.texture==sprite.texture&&renderer.color.a>.1f&&
                renderer.sprite.rect==sprite.rect&&renderer.sortingOrder==draw.order&&Vector3.Distance(renderer.transform.localPosition,position)<.002f) {
                Need(found==null,"Ambiguous actual SpriteRenderer for a qualified piece/effect draw.");found=renderer;
            }
            return found;
        }
        bool ActualStartupDraw(DrawSprite draw,out string renderKind) {
            renderKind="";if(draw==null)return false;
            if(ActualDrawRenderer(draw)){renderKind="SpriteRenderer";return true;}
            if(draw.masked||draw.glow>0)return false;
            var sprite=poseBank.Get(draw);var texture=sprite.texture;var rect=sprite.textureRect;var pivot=sprite.pivot;float ppu=sprite.pixelsPerUnit;
            var position=(Vector3)Position.Invoke(game,new object[]{draw.x,draw.y});
            float left=-pivot.x/ppu*draw.sx,right=(rect.width-pivot.x)/ppu*draw.sx;
            float bottom=-pivot.y/ppu*draw.sy,top=(rect.height-pivot.y)/ppu*draw.sy;
            float radians=draw.angle*Mathf.Deg2Rad,cos=Mathf.Cos(radians),sin=Mathf.Sin(radians);
            var a=new Vector3(position.x+left*cos-bottom*sin,position.y+left*sin+bottom*cos,0);
            var b=new Vector3(position.x+left*cos-top*sin,position.y+left*sin+top*cos,0);
            var c=new Vector3(position.x+right*cos-top*sin,position.y+right*sin+top*cos,0);
            var d=new Vector3(position.x+right*cos-bottom*sin,position.y+right*sin+bottom*cos,0);
            var uvA=new Vector2(rect.xMin/texture.width,rect.yMin/texture.height);
            var uvB=new Vector2(rect.xMin/texture.width,rect.yMax/texture.height);
            var uvC=new Vector2(rect.xMax/texture.width,rect.yMax/texture.height);
            var uvD=new Vector2(rect.xMax/texture.width,rect.yMin/texture.height);
            Color32 color=new Color(draw.red,draw.green,draw.blue,draw.alpha);
            bool ColorMatches(Color32 actual)=>Math.Abs(actual.r-color.r)<=1&&Math.Abs(actual.g-color.g)<=1&&Math.Abs(actual.b-color.b)<=1&&Math.Abs(actual.a-color.a)<=1;
            var root=Read<Transform>("root");
            if(powerMeshBlock==null)powerMeshBlock=new MaterialPropertyBlock();
            foreach(var renderer in powerMeshRenderers)if(renderer.enabled&&renderer.sortingOrder==draw.order) {
                var node=renderer.transform;
                if(node.parent!=root||Math.Abs(node.localPosition.x)>.001f||Math.Abs(node.localPosition.y)>.001f||
                    Quaternion.Angle(node.localRotation,Quaternion.identity)>.001f||Vector3.Distance(node.localScale,Vector3.one)>.001f)continue;
                renderer.GetPropertyBlock(powerMeshBlock);
                if(powerMeshBlock.GetTexture("_MainTex")!=texture)continue;
                var filter=renderer.GetComponent<MeshFilter>();var mesh=filter?filter.sharedMesh:null;
                if(!mesh||!mesh.isReadable)continue;
                mesh.GetVertices(powerMeshVertices);mesh.GetUVs(0,powerMeshUvs);mesh.GetColors(powerMeshColors);mesh.GetTriangles(powerMeshTriangles,0);
                if(powerMeshUvs.Count!=powerMeshVertices.Count||powerMeshColors.Count!=powerMeshVertices.Count)continue;
                for(int i=0;i+3<powerMeshVertices.Count;i+=4) {
                    int triangle=i/4*6;
                    if(triangle+5>=powerMeshTriangles.Count||powerMeshTriangles[triangle]!=i||powerMeshTriangles[triangle+1]!=i+1||
                        powerMeshTriangles[triangle+2]!=i+2||powerMeshTriangles[triangle+3]!=i||powerMeshTriangles[triangle+4]!=i+2||powerMeshTriangles[triangle+5]!=i+3)continue;
                    if(Vector3.Distance(powerMeshVertices[i],a)>.002f||Vector3.Distance(powerMeshVertices[i+1],b)>.002f||
                        Vector3.Distance(powerMeshVertices[i+2],c)>.002f||Vector3.Distance(powerMeshVertices[i+3],d)>.002f)continue;
                    if(Vector2.Distance(powerMeshUvs[i],uvA)>.00001f||Vector2.Distance(powerMeshUvs[i+1],uvB)>.00001f||
                        Vector2.Distance(powerMeshUvs[i+2],uvC)>.00001f||Vector2.Distance(powerMeshUvs[i+3],uvD)>.00001f)continue;
                    if(!ColorMatches(powerMeshColors[i])||!ColorMatches(powerMeshColors[i+1])||!ColorMatches(powerMeshColors[i+2])||!ColorMatches(powerMeshColors[i+3]))continue;
                    renderKind="MeshRenderer";return true;
                }
            }
            return false;
        }
        void ObservePowerItems() {
            if(activePowerItems.Count==0)return;
            game.GetComponentsInChildren(false,powerMeshRenderers);
            var draws=(IEnumerable<DrawSprite>)LiveDrawBuffer.GetValue(Read<BoardPresentation>("presentation"));
            foreach(var audit in activePowerItems) {
                var e=audit.expected;float elapsed=audit.baseClock<0?-1:game.VerificationPlaybackClock-audit.baseClock;
                var body=draws.FirstOrDefault(d=>d.pieceId==e.itemId&&d.bank=="originalPower"&&d.alpha>.1f);
                var world=ActualDrawRenderer(body);var cell=(Vector3)Position.Invoke(game,new object[]{(float)e.itemX,(float)e.itemY});
                bool exactBody=world&&body.atlas==BoardPresentation.PowerAtlas(e.itemKind)&&Math.Abs(body.x-e.itemX)<.03f&&Math.Abs(body.y-e.itemY)<.03f;
                bool authored=exactBody&&!audit.rawPassed&&game.Model.Turn==audit.preActionTurn;
                bool earned=exactBody&&audit.lifecycle!=null&&audit.lifecycle.origin=="earned_promotion"&&audit.lifecycle.rawPassed&&audit.lifecycle.compiledPassed&&
                    Read<int>("queueIndex")-1==audit.phaseIndex&&ReferenceEquals(Read<BoardStep>("current"),Read<List<BoardStep>>("queue")[audit.phaseIndex])&&elapsed>=audit.lifecycle.worldStart&&elapsed<audit.lifecycle.worldEnd;
                if(authored||earned){audit.seenInitialWorldBody|=authored;audit.seenEarnedPreHandoffWorldBody|=earned;audit.worldTexture=world.sprite.texture;audit.worldRect=world.sprite.rect;audit.worldOrder=world.sortingOrder;audit.worldTextureName=world.sprite.texture.name;audit.worldOwnerRect=world.sprite.rect;audit.worldOwnerOrder=world.sortingOrder;audit.worldOwnershipCaptured=true;if(audit.worldOwnerFrame<0){audit.worldOwnerFrame=Time.frameCount;audit.worldOwnerElapsed=elapsed;}}
                bool afterHandoff=audit.compiledPassed&&elapsed>audit.worldHandoffGlobal+.02f&&elapsed<audit.rollEndGlobal;
                if(afterHandoff)Need(body==null,"The consumed item's idle world draw survived its qualified source/crossing handoff: "+audit.fixture);
                bool noWorldSprite=afterHandoff&&audit.worldOwnershipCaptured&&audit.worldTexture&&!poseRenderers.Any(r=>r.enabled&&r.sprite&&r.sprite.texture==audit.worldTexture&&
                    r.sortingOrder==audit.worldOrder&&r.color.a>.1f&&Vector3.Distance(r.transform.localPosition,cell)<.04f);
                audit.seenWorldBodyRetired|=afterHandoff&&body==null;
                audit.seenNoWorldSprite|=noWorldSprite;
                bool startup=false;string startupRenderKind="";
                if(audit.compiledPassed&&elapsed>=audit.startupBeginGlobal&&elapsed<audit.startupEndGlobal) {
                    int order=e.itemKind==7||e.itemKind==11||e.itemKind==16?22:20;
                    var source=draws.FirstOrDefault(d=>d.bank=="originalPower"&&d.pieceId==0&&d.order==order&&
                        d.atlas==BoardPresentation.PowerAtlas(e.itemKind)&&d.alpha>.2f&&Math.Abs(d.x-e.itemX)<.03f&&Math.Abs(d.y-e.itemY)<.03f);
                    startup=ActualStartupDraw(source,out startupRenderKind);audit.seenPowerStartup|=startup;
                    audit.startupUsedMesh|=startupRenderKind=="MeshRenderer";audit.startupUsedSprite|=startupRenderKind=="SpriteRenderer";
                }
                float sourceAge=float.NaN;
                TryActivePowerAge(Read<BoardStep>("current"),game.VerificationPlaybackAge,e.triggerSourceId,out sourceAge);
                if(audit.payloadHoldFor>.045f) {
                    audit.seenHeldStartup|=startup&&Math.Abs(sourceAge-audit.payloadHoldAt)<.0002f;
                    audit.seenResumedPayload|=startup&&sourceAge>audit.payloadHoldAt+.02f;
                }
                var shell=PoseRenderer("turtle_shell",e.actorId);bool closed=shell&&audit.compiledPassed&&elapsed>=audit.rollStartGlobal&&elapsed<audit.rollEndGlobal;
                if(closed) {
                    float x=shell.transform.localPosition.x;
                    audit.seenShellAtContact|=Math.Abs(x-cell.x)<.35f;
                    audit.seenShellContinue|=e.toX==e.itemX?Math.Abs(x-cell.x)<.04f:(e.direction>0?x>cell.x+.04f:x<cell.x-.04f);
                }
                audit.samples.Add(new PowerItemSample{frame=Time.frameCount,wall=(float)(Wall()-sampleEpoch),elapsed=elapsed,
                    actualWorldBody=world!=null,powerStartup=startup,closedShell=closed,shellX=shell?shell.transform.localPosition.x:0,noWorldSprite=noWorldSprite,
                    sourceAge=float.IsNaN(sourceAge)?-1:sourceAge,startupRenderKind=startupRenderKind});
            }
        }
        static bool TryActivePowerAge(BoardStep step,float age,string source,out float sourceAge) {
            sourceAge=float.NaN;if(step==null)return false;
            if(step.kind=="power"&&PowerSource(step)==source){sourceAge=age;return true;}
            if(step.playbackTracks!=null)foreach(var track in step.playbackTracks)if(age>=track.start) {
                float childAge=BoardPlayback.TrackAge(track,age);
                if(childAge>=0&&childAge<track.step.duration&&TryActivePowerAge(track.step,childAge,source,out sourceAge))return true;
            }
            return false;
        }
        void CheckPowerItemAction() {
            foreach(var audit in activePowerItems) {
                bool ownership=audit.lifecycle!=null&&audit.lifecycle.rawPassed&&audit.lifecycle.compiledPassed&&audit.worldOwnershipCaptured&&
                    (audit.lifecycle.origin=="authored_pre_action"?audit.seenInitialWorldBody&&!audit.seenEarnedPreHandoffWorldBody:audit.lifecycle.origin=="earned_promotion"&&audit.seenEarnedPreHandoffWorldBody&&!audit.seenInitialWorldBody);
                Need(audit.rawPassed&&audit.compiledPassed&&ownership&&audit.seenWorldBodyRetired&&audit.seenNoWorldSprite&&
                    audit.seenPowerStartup&&audit.seenShellAtContact&&audit.seenShellContinue,
                    "Power item lacks original world body, exact contact retirement, source startup or continued visible shell: "+audit.fixture);
                if(audit.payloadHoldFor>.045f)Need(audit.seenHeldStartup&&audit.seenResumedPayload,
                    "Causality-held source must show its actual charge pose and resume its payload clock: "+audit.fixture);
                if(!audit.posePassed){audit.posePassed=true;result.powerItemsValidated++;}
            }
        }
    }
}
#endif
