#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEngine;
using Motion=HeartOfTheRain.M46.Motion;
using Proof=HeartOfTheRain.Verification.ChapterTwoTurtle55VisualVerification;
using Fact=HeartOfTheRain.Verification.ChapterTwoTurtle55Verification.VaultFact;
using Reveal=HeartOfTheRain.Verification.ChapterTwoTurtle55Verification.VaultReveal;
using NoHit=HeartOfTheRain.Verification.ChapterTwoTurtle55Verification.VaultNoHit;

namespace HeartOfTheRain.Verification {
 public static partial class ChapterTwoTurtle55VisualVerification {
  [Serializable] public sealed class VaultNoHit {}
  [Serializable] public sealed class VaultFacts {public int version,level;public string definitionSHA256;public string[] declaredCases;public Fact[] contacts;public Reveal[] reveals;public NoHit[] noHits;}
  [Serializable] public sealed class VaultWindow {
   public string fixture,clockConvention;public int seed,actionIndex,rootId,x,y,beforeHP,beforeColor,afterHP,afterColor,noHitIndex=-1;
   public int[] contactIndices,sourcePhaseIndices;public bool beforePreInputAllowed,requiredBefore,requiredAfter,beforeObservationIdle,afterObservationIdle,revealed;
   public int beforeObservationPhaseIndex,afterObservationPhaseIndex;public float beforeObservationPhasePrefix,beforeStart,beforeEnd,afterObservationPhasePrefix,afterClockAnchorPrefix,afterStart,afterEnd,revealGlobal,doorDoneGlobal;
  }
  [Serializable] public sealed class VaultWindowSet {public int version,level;public string definitionSHA256,vaultCoverageSHA256;public VaultWindow[] windows;public VaultWindow[] groups=>windows;}
  [Serializable] public sealed class VaultWitness {public VaultWindow expected;public bool rawPassed,compiledPassed,beforeSeen,afterSeen,beforeFromPreInput;public float beforeAge,afterAge;public string beforeFrame,afterFrame;}
  [Serializable] public sealed class VaultVisualReport {public string coverageSHA256,windowsSHA256;public List<VaultWitness> windows=new List<VaultWitness>();}
  [Serializable] public sealed class DatedLeg {public float fromX,fromY,toX,toY,start,end;}
  [Serializable] public sealed class FallExpectation {public string family,clockConvention;public bool spawned;public int color,actionIndex,rawStepIndex,id,hpBefore,hpAfter,phaseIndex;public float fromX,fromY,toX,toY,phasePrefix,ownerTrackStart,motionLead,motionStart,motionEnd,motionHoldAt,motionHoldFor;public List<DatedLeg> compiledLegs;public bool allowEndpoint;public int endpointPhaseIndex;public float endpointPhasePrefix,endpointClockAnchorPrefix,endpointStart,endpointEnd,endpointX,endpointY;}
  [Serializable] public sealed class TurtleExpectation {public int actionIndex,actorId,row,direction,fromX,toX;public string sourceKind,sourceId,clockConvention,sourceActorScope="before";public int sourceActorCreatedIndex=-1,sourceVaultRootId,sourceVaultRemovalIndex=-1;public float sourceActorCreationTime,rollTrackStart,sourceTrackStart,sourceContactLocalTime,sourceContactGlobal;}
  [Serializable] public sealed class MotionLoader {public string definitionSHA256,motionCoverageSHA256,eggCoverageSHA256;public string[] cases;public int turtles,eggs,combined;}public static MotionLoader motionLoader;
  static Component[] clockCases;static ChapterTwoTurtle55ScreenObserver.FallSet motionCases;public static Component activeComponent;
  public static VaultFacts vaultFacts;public static VaultWindowSet vaultWindows;static VaultVisualReport vaultGpu=new VaultVisualReport();
  public static string Fixture(string name,int runSeed)=>name=="Natural"?"Natural_"+runSeed:name;
  public static string HashFile(string path)=>ProfileJson.Hash(File.ReadAllText(path));
  public static VaultFacts ReadVaultFacts(out VaultWindowSet windows){
   var facts=JsonUtility.FromJson<VaultFacts>(File.ReadAllText(Path.Combine(Native,"VaultCoverage.json")));windows=JsonUtility.FromJson<VaultWindowSet>(File.ReadAllText(Path.Combine(Native,"VaultRenderWindows.json")));
   if(facts.level!=55||windows.level!=55||facts.definitionSHA256!=HashFile(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L055.json"))||windows.definitionSHA256!=facts.definitionSHA256||windows.vaultCoverageSHA256!=HashFile(Path.Combine(Native,"VaultCoverage.json")))throw new InvalidOperationException("Fresh source/coverage-bound55 Safe windows required.");return facts;
  }
  public static void LoadClockCases(){
   clockCases=JsonUtility.FromJson<Bundle>(File.ReadAllText(Path.Combine(Native,"Coverage.json"))).cases.Concat(JsonUtility.FromJson<Bundle>(File.ReadAllText(Path.Combine(Native,"ComponentScenarios.json"))).cases).ToArray();
   motionCases=JsonUtility.FromJson<ChapterTwoTurtle55ScreenObserver.FallSet>(File.ReadAllText(Path.Combine(Native,"MotionCoverage.json")));var eggs=JsonUtility.FromJson<ChapterTwoTurtle55ScreenObserver.FallSet>(File.ReadAllText(Path.Combine(Native,"EggCoverage.json")));
   string expectedHash=HashFile(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L055.json"));
   if(motionCases.level!=55||eggs.level!=55||motionCases.definitionSHA256!=expectedHash||eggs.definitionSHA256!=expectedHash)throw new InvalidOperationException("Separate source-bound dated55 Turtle/Egg packets required.");
   var names=clockCases.Select(c=>c.name).OrderBy(n=>n).ToArray();
   if(!motionCases.cases.Select(c=>c.name).OrderBy(n=>n).SequenceEqual(names)||!eggs.cases.Select(c=>c.name).OrderBy(n=>n).SequenceEqual(names)||motionCases.cases.Any(c=>c.motionExpectations==null)||eggs.cases.Any(c=>c.eggExpectations==null))throw new InvalidOperationException("Every native case must explicitly declare both motionExpectations and eggExpectations, including empty arrays.");
   int turtleCount=motionCases.cases.Sum(c=>c.motionExpectations.Length),eggCount=eggs.cases.Sum(c=>c.eggExpectations.Length);
   foreach(var c in motionCases.cases){var matched=eggs.cases.Single(e=>e.name==c.name);if(c.motionExpectations.Any(e=>e.family!="millcart")||matched.eggExpectations.Any(e=>e.family!="egg"))throw new InvalidOperationException("Native fall channels must retain their exact families.");c.motionExpectations=c.motionExpectations.Concat(matched.eggExpectations).ToArray();}
   if(motionCases.cases.Sum(c=>c.motionExpectations.Length)!=turtleCount+eggCount)throw new InvalidOperationException("Dated packet loader dropped Turtle/Egg obligations.");
   motionLoader=new MotionLoader{definitionSHA256=expectedHash,motionCoverageSHA256=HashFile(Path.Combine(Native,"MotionCoverage.json")),eggCoverageSHA256=HashFile(Path.Combine(Native,"EggCoverage.json")),cases=names,turtles=turtleCount,eggs=eggCount,combined=turtleCount+eggCount};
  }
  static void LoadVaultFacts(){vaultFacts=ReadVaultFacts(out vaultWindows);LoadClockCases();vaultGpu=new VaultVisualReport{coverageSHA256=HashFile(Path.Combine(Native,"VaultCoverage.json")),windowsSHA256=HashFile(Path.Combine(Native,"VaultRenderWindows.json"))};}
  public static Fact[] FactsFor(VaultFacts facts,string name,int runSeed,int index)=>facts.contacts.Where(e=>e.fixture==Fixture(name,runSeed)&&e.seed==runSeed&&e.actionIndex==index).ToArray();
  public static VaultWindow[] WindowsFor(VaultWindowSet windows,string name,int runSeed,int index)=>windows.groups.Where(e=>e.fixture==Fixture(name,runSeed)&&e.seed==runSeed&&e.actionIndex==index).ToArray();
  static bool Same(Damage d,Fact e)=>d.id==e.rootId&&d.family=="referencevault"&&d.beforeHP==e.beforeHP&&d.afterHP==e.afterHP&&d.beforeColor==e.beforeColor&&d.afterColor==e.afterColor&&d.activation==e.activation&&Math.Abs(d.time-e.localTime)<.0002f;
  public static void ValidateRawVault(TurnResult turn,Fact e,Action<bool,string> need){
   need(e.clockConvention=="whole_turn"&&e.rawStepIndex>=0&&e.rawStepIndex<turn.steps.Count,"Exact Safe source rawstep required.");var s=turn.steps[e.rawStepIndex];need(e.rawDamageIndex>=0&&e.rawDamageIndex<s.damage.Count&&Same(s.damage[e.rawDamageIndex],e),"Safe rawDamageIndex/order/root/HP/color fact differs.");
   var root=s.before.pieces.Single(p=>p.id==e.rootId);need(root.family=="referencevault"&&root.IsAnchor&&s.before.pieces.Count(p=>p.ownerId==root.id)==30,"Safe fact must bind shared thirty-member root.");
  }
  public static void ValidateCompiledVault(List<BoardStep> queue,Fact e,Action<bool,string> need){
   var phase=queue[e.phaseIndex];float prefix=queue.Take(e.phaseIndex).Sum(p=>p.duration);need(Math.Abs(prefix-e.phasePrefix)<.0002f,"Safe source phase prefix differs.");
   var owners=Tracks(phase).Where(t=>t.step.kind==e.sourceKind&&Math.Abs(prefix+t.start-e.sourceTrackStart)<.0002f&&Math.Abs(t.lead-e.sourceLead)<.0002f&&Math.Abs(t.holdAt-e.sourceHoldAt)<.0002f&&Math.Abs(t.holdFor-e.sourceHoldFor)<.0002f&&e.rawDamageIndex<t.step.damage.Count&&Same(t.step.damage[e.rawDamageIndex],e)).ToArray();
   need(owners.Length==1&&Math.Abs(prefix+BoardPlayback.TrackTime(Playback(owners[0]),e.localTime)-e.contactGlobal)<.0002f,"Safe fact needs exact unique compiled owner/ordinal/whole-turn clock.");
  }
  public static void ValidateReveals(TurnResult turn,VaultFacts facts,string name,int runSeed,int index,Action<bool,string> need){
   foreach(var e in facts.reveals.Where(e=>e.fixture==Fixture(name,runSeed)&&e.seed==runSeed&&e.actionIndex==index)){
    var s=turn.steps[e.rawStepIndex];var oldMembers=s.before.pieces.Where(p=>p.family=="referencevault"&&p.ownerId==e.rootId).Select(p=>p.id).ToArray();need(oldMembers.Length==30&&s.removed.Count(r=>r.piece.id==e.rootId&&r.cause=="safe_open")==1&&s.after.pieces.All(p=>!oldMembers.Contains(p.id)),"Reveal needs one root removal record and absence of all thirty old memberIDs.");
    var payload=s.created.Where(p=>e.createdIds.Contains(p.id)).ToArray();need(payload.Length==30&&e.createdIds.Distinct().Count()==30&&e.actorIds.Length==2&&payload.Count(p=>p.family=="coin")==18&&payload.Count(p=>p.family=="crate"&&p.hp==3)==10&&payload.Count(p=>p.family=="millcart")==2,"Reveal needs exact fresh30payload including18coins/10HP3crates/2Turtles.");
    need(!s.before.pieces.Any(p=>e.createdIds.Contains(p.id))&&e.createdPayload.All(p=>payload.Count(q=>q.id==p.id&&q.x==p.x&&q.y==p.y&&q.family==p.family&&q.hp==p.hp)==1),"Hidden actor/payload IDs existed before creation or changed geometry.");
   }
  }
  public static void ValidateNoHits(TurnResult turn,List<BoardStep> queue,VaultFacts facts,string name,int runSeed,int index,Action<bool,string> need){
   foreach(var e in facts.noHits??Array.Empty<NoHit>())if(e.fixture==Fixture(name,runSeed)&&e.seed==runSeed&&e.actionIndex==index){
    need(e.clockConvention=="whole_turn"&&e.matchedColor!=e.color,"Wrong-color Safe negative needs distinct matched/required colors.");var raw=turn.steps[e.rawStepIndex];var before=raw.before.pieces.Where(p=>p.ownerId==e.rootId).ToArray();var after=raw.after.pieces.Where(p=>p.ownerId==e.rootId).ToArray();need(raw.kind==e.sourceKind&&before.Length==30&&after.Length==30&&before.All(p=>p.hp==e.hp&&p.color==e.color)&&after.All(p=>p.hp==e.hp&&p.color==e.color)&&!raw.damage.Any(d=>d.id==e.rootId)&&!raw.removed.Any(r=>r.piece.id==e.rootId),"Wrong-color source altered shared Safe state or damaged/removed its root.");
    var phase=queue[e.phaseIndex];float prefix=queue.Take(e.phaseIndex).Sum(p=>p.duration);need(Math.Abs(prefix-e.phasePrefix)<.0002f,"Wrong-color source phase changed.");var own=Tracks(phase).Where(t=>t.step.kind==e.sourceKind&&Math.Abs(prefix+t.start-e.sourceTrackStart)<.0002f&&Math.Abs(t.lead-e.sourceLead)<.0002f&&Math.Abs(t.holdAt-e.sourceHoldAt)<.0002f&&Math.Abs(t.holdFor-e.sourceHoldFor)<.0002f&&t.step.before.pieces.Any(p=>p.id==e.rootId&&p.hp==e.hp&&p.color==e.color)&&!t.step.damage.Any(d=>d.id==e.rootId)).ToArray();need(own.Length==1,"Wrong-color no-hit source requires one qualified compiled owner.");
   }
  }
  public static void ValidateWindows(TurnResult turn,List<BoardStep> queue,VaultFacts facts,VaultWindow[] windows,Action<bool,string> need){
   foreach(var w in windows){var b=turn.steps.First().before.pieces.SingleOrDefault(p=>p.id==w.rootId);var a=turn.steps.Last().after.pieces.SingleOrDefault(p=>p.id==w.rootId);need(w.clockConvention=="whole_turn"&&b!=null&&b.hp==w.beforeHP&&b.color==w.beforeColor&&(w.afterHP<=0?a==null:a!=null&&a.hp==w.afterHP&&a.color==w.afterColor),"Safe aggregate window initial/final states differ from its own command.");
    need((w.contactIndices??Array.Empty<int>()).All(i=>i>=0&&i<facts.contacts.Length&&facts.contacts[i].rootId==w.rootId&&facts.contacts[i].seed==w.seed&&facts.contacts[i].fixture==w.fixture&&facts.contacts[i].actionIndex==w.actionIndex),"Window borrows another root/action source contact.");float end=queue.Sum(p=>p.duration),anchor=queue.Take(queue.Count-1).Sum(p=>p.duration);need(w.afterObservationIdle&&w.afterObservationPhaseIndex==-1&&Math.Abs(w.afterObservationPhasePrefix-end)<.0002f&&Math.Abs(w.afterClockAnchorPrefix-anchor)<.0002f&&w.afterStart>=Math.Max(end,w.doorDoneGlobal)+TileFall.LandingSeconds-.0002f&&w.afterEnd>w.afterStart,"Final Safe window must own its exact same-command idle/door-complete clock.");
   }
  }
  static void ValidateVaultTurn(TurnResult turn,List<BoardStep> phases){
   ValidateTurtleClocks(turn,phases,context,seed,action,(ok,msg)=>Need(report,ok,msg));foreach(var e in FactsFor(vaultFacts,context,seed,action)){ValidateRawVault(turn,e,(ok,msg)=>Need(report,ok,msg));ValidateCompiledVault(phases,e,(ok,msg)=>Need(report,ok,msg));report.vaultContacts++;}ValidateReveals(turn,vaultFacts,context,seed,action,(ok,msg)=>Need(report,ok,msg));ValidateNoHits(turn,phases,vaultFacts,context,seed,action,(ok,msg)=>Need(report,ok,msg));ValidateWindows(turn,phases,vaultFacts,WindowsFor(vaultWindows,context,seed,action),(ok,msg)=>Need(report,ok,msg));
  }
  static void CheckGpuSafeMeshes(){
   if(safeGpu==null||!safeGpu.Visible)return;var renderers=safeParent.GetComponentsInChildren<MeshRenderer>().Where(m=>m.enabled).ToArray();var approved=Resources.Load<Texture2D>("HOTR_Safe416/Safe");Need(report,renderers.Length==3&&renderers.Select(m=>m.sharedMaterial).Distinct().Count()==1&&renderers.All(m=>m.sharedMaterial.mainTexture==approved&&m.GetComponent<MeshFilter>().sharedMesh.vertexCount>0),"GPU Safe must use actual frame+two door meshes with one approved retained material.");
  }
  static void CheckVaultRenders(List<BoardStep> phases,TurnResult turn){
   var view=View();float prefix=0;foreach(var p in phases){view.Add(p,prefix);prefix+=p.duration;}
   foreach(var w in WindowsFor(vaultWindows,context,seed,action)){
    var witness=new VaultWitness{expected=w,rawPassed=true,compiledPassed=true};vaultGpu.windows.Add(witness);
    foreach(bool after in new[]{false,true}){if(after?!w.requiredAfter:!w.requiredBefore)continue;float at=after?(w.afterStart+w.afterEnd)*.5f:(w.beforeStart+w.beforeEnd)*.5f;int pi=after?w.afterObservationPhaseIndex:w.beforeObservationPhaseIndex;
     BoardStep phase=pi<0?null:phases[pi];float start=pi<0?0:phases.Take(pi).Sum(p=>p.duration);var idle=turn.steps.Last().after;var visible=SafePresentation416.Visible(idle,phase,at-start);int hp=after?w.afterHP:w.beforeHP,color=after?w.afterColor:w.beforeColor;
     Need(report,hp<=0?visible==null:visible!=null&&visible.id==w.rootId&&visible.hp==hp&&visible.color==color,"Independent Safe window expected HP/color differs from full-history visual state.");Render(view,phase,at-start,0,"","Safe_"+w.rootId+(after?"_After":"_Before"),idle,start);report.vaultRenderStates++;if(after){witness.afterSeen=true;witness.afterAge=at;}else{witness.beforeSeen=true;witness.beforeAge=at;}
    }report.vaultWindows++;
    if(w.revealed){int pi=Array.FindIndex(phases.ToArray(),p=>Tracks(p).Any(t=>t.step.removed.Any(r=>r.piece.id==w.rootId&&r.cause=="safe_open")));Need(report,pi>=0,"Opening Safe source phase missing.");float start=phases.Take(pi).Sum(p=>p.duration);float at=w.revealGlobal+.22f;Render(view,phases[pi],at-start,0,"","SafeDoors_"+w.rootId,stepStart:start);Need(report,safeGpu.Opening&&safeGpu.OpeningAge>.1f&&safeGpu.OpeningAge<.44f,"Actual GPU folding door state absent.");}
   }
  }

  static bool SourceActorCandidate(BoardStep source,TurtleExpectation e,int x,int y){
   if(e.sourceActorScope=="before")return source.before.pieces.Any(p=>p.id==e.actorId&&p.x==x&&p.y==y);
   return e.sourceActorScope=="same_match_vault_created"&&source.kind=="match"&&!source.before.pieces.Any(p=>p.id==e.actorId)&&e.sourceActorCreatedIndex>=0&&e.sourceActorCreatedIndex<source.created.Count&&source.created[e.sourceActorCreatedIndex].id==e.actorId&&source.created[e.sourceActorCreatedIndex].x==x&&source.created[e.sourceActorCreatedIndex].y==y;
  }
  public static Piece ResolveSourceActor(BoardStep source,TurtleExpectation e,int x,int y,float contact,Action<bool,string> need){
   if(e.sourceActorScope=="before"){
    need(e.sourceActorCreatedIndex==-1&&e.sourceVaultRootId==0&&e.sourceVaultRemovalIndex==-1&&e.sourceActorCreationTime==0,"Before-source actor must not borrow created-source metadata.");var found=source.before.pieces.Where(p=>p.id==e.actorId&&p.family=="millcart"&&p.x==x&&p.y==y).ToArray();need(found.Length==1,"Ordinary source must contain its own actor/contact snapshot.");return found.Single();
   }
   need(e.sourceActorScope=="same_match_vault_created"&&e.sourceKind=="match"&&source.kind=="match"&&!source.before.pieces.Any(p=>p.id==e.actorId),"Created-source exception is55 same-match only and must lack a before actor.");need(e.sourceActorCreatedIndex>=0&&e.sourceActorCreatedIndex<source.created.Count,"Declared same-source actor ordinal is missing.");var actor=source.created[e.sourceActorCreatedIndex];
   need(actor.id==e.actorId&&actor.family=="millcart"&&actor.hp==1&&actor.ownerId==0&&actor.x==x&&actor.y==y&&source.created.Count(p=>p.id==e.actorId)==1,"Created source must select one fresh HP1/unowned actor at CONTACT coords, not later roll endpoints.");
   var roots=source.before.pieces.Where(p=>p.family=="referencevault"&&p.IsAnchor&&x>=p.x&&x<p.x+5&&y>=p.y&&y<p.y+6).ToArray();need(roots.Length==1&&roots[0].id==e.sourceVaultRootId,"Contact cell must belong to its own before Safe5x6 root.");var root=roots.Single();var members=source.before.pieces.Where(p=>p.family=="referencevault"&&p.ownerId==root.id).ToArray();
   need(members.Length==30&&members.Select(p=>p.x+100*p.y).Distinct().Count()==30&&members.All(p=>p.x>=root.x&&p.x<root.x+5&&p.y>=root.y&&p.y<root.y+6)&&source.after.pieces.All(p=>!members.Any(m=>m.id==p.id)),"All thirty same-source Safe memberIDs must retire; after is used only for absence, never actor lookup.");
   need(e.sourceVaultRemovalIndex>=0&&e.sourceVaultRemovalIndex<source.removed.Count,"Declared same-source Safe removal ordinal missing.");var removal=source.removed[e.sourceVaultRemovalIndex];need(removal.piece.id==root.id&&removal.cause=="safe_open"&&source.removed.Count(r=>r.piece.id==root.id&&r.cause=="safe_open")==1&&Math.Abs(removal.time-e.sourceActorCreationTime)<.0002f&&removal.time<=contact+.00001f,"Actor creation must bind the single same-source Safe-open time at or before contact.");
   var payload=source.created.Where(p=>p.x>=root.x&&p.x<root.x+5&&p.y>=root.y&&p.y<root.y+6&&(p.family=="coin"||p.family=="crate"||p.family=="millcart")).ToArray();need(payload.Length==30&&payload.Count(p=>p.family=="coin")==18&&payload.Count(p=>p.family=="crate"&&p.hp==3)==10&&payload.Count(p=>p.family=="millcart")==2&&payload.Any(p=>p.id==actor.id),"Born contact must be part of the exact thirty-member revealed payload.");return actor;
  }
public static void ValidateTurtleClocks(TurnResult turn,List<BoardStep> queue,string name,int runSeed,int index,Action<bool,string> need) {
            var data=clockCases.Single(c=>c.name==Fixture(name,runSeed));var facts=(data.expectations??Array.Empty<TurtleExpectation>()).Where(e=>e.actionIndex==index).ToArray();
            need(turn.steps.Count(s=>s.turtleRoll!=null)==facts.Length,"Every exact raw Turtle activation requires one native clock fact.");
            foreach(var e in facts){
                var raw=turn.steps.Where(s=>s.turtleRoll!=null&&s.turtleRoll.actorId==e.actorId&&s.turtleRoll.sourceId==e.sourceId).ToArray();need(raw.Length==1,"Native actor/source identity must resolve once.");var roll=raw.Single().turtleRoll;
                need(roll.row==e.row&&roll.direction==e.direction&&roll.fromX==e.fromX&&roll.toX==e.toX&&roll.sourceKind==e.sourceKind&&e.clockConvention=="whole_turn","Exact55 actor row/direction/endpoints/source kind changed.");
                int owners=0;float prefix=0;
                for(int pi=0;pi<queue.Count;pi++){
                    var tracks=Tracks(queue[pi]).ToArray();foreach(var r in tracks.Where(t=>t.step.turtleRoll!=null&&t.step.turtleRoll.actorId==e.actorId&&t.step.turtleRoll.sourceId==e.sourceId)){
                        var contacts=tracks.Where(t=>t.step.kind==e.sourceKind&&(t.step.playbackTracks==null||t.step.playbackTracks.Count==0)).SelectMany(t=>t.step.obstacleContacts.Where(c=>c.activation=="turtle_trigger/"+e.sourceId&&SourceActorCandidate(t.step,e,c.x,c.y)).Select(c=>new{t,c})).ToArray();
                        need(contacts.Length==1,"Prepared Turtle source must match its own actor snapshot/contact.");var c=contacts.Single();ResolveSourceActor(c.t.step,e,c.c.x,c.c.y,c.c.time,need);owners++;
                        need(Math.Abs(prefix+r.start-e.rollTrackStart)<.0002f&&Math.Abs(prefix+c.t.start-e.sourceTrackStart)<.0002f&&Math.Abs(c.c.time-e.sourceContactLocalTime)<.0002f&&Math.Abs(prefix+BoardPlayback.TrackTime(Playback(c.t),c.c.time)-e.sourceContactGlobal)<.0002f,"Prepared Turtle four whole-turn clocks differ from native qualified fact.");
                    }prefix+=queue[pi].duration;
                }need(owners==1,"Exact Turtle activation has multiple or missing prepared owners.");
            }
        }
public static Tuple<Track,Motion,BoardStep> FindFallOwner(List<BoardStep> queue,FallExpectation e,Action<bool,string> need) {
            need(e.clockConvention=="whole_turn"&&e.compiledLegs!=null&&e.compiledLegs.Count>0,"Dated fall needs explicit whole-turn path legs.");var matches=new List<Tuple<Track,Motion,BoardStep>>();float prefix=0;
            for(int pi=0;pi<queue.Count;pi++){
                if(pi==e.phaseIndex)foreach(var t in Tracks(queue[pi]))foreach(var m in t.step.motion.Where(m=>m.id==e.id&&m.spawned==e.spawned)){
                    var track=new Track{step=t.step,start=prefix+t.start,lead=t.lead,holdAt=t.holdAt,holdFor=t.holdFor};
                    if(Math.Abs(track.start-e.ownerTrackStart)>.0002f||Math.Abs(prefix-e.phasePrefix)>.0002f||Math.Abs(track.lead-e.motionLead)>.0002f||Math.Abs(track.holdAt-e.motionHoldAt)>.0002f||Math.Abs(track.holdFor-e.motionHoldFor)>.0002f)continue;
                    var legs=m.path??new List<FallLeg>{new FallLeg{fromX=m.fromX,fromY=m.fromY,toX=m.toX,toY=m.toY,delay=m.delay,seconds=m.seconds}};
                    for(int first=0;first<legs.Count;first++)if(first+e.compiledLegs.Count<=legs.Count){bool same=true;for(int i=0;i<e.compiledLegs.Count;i++){var a=legs[first+i];var b=e.compiledLegs[i];same&=a.fromX==b.fromX&&a.fromY==b.fromY&&a.toX==b.toX&&a.toY==b.toY&&Math.Abs(BoardPlayback.TrackTime(Playback(track),a.delay)-b.start)<.0002f&&Math.Abs(BoardPlayback.TrackTime(Playback(track),a.delay+a.seconds)-b.end)<.0002f;}if(same)matches.Add(Tuple.Create(track,m,queue[pi]));}
                }prefix+=queue[pi].duration;
            }var gravity=matches.Where(m=>m.Item1.step.kind=="gravity").ToArray();if(gravity.Length>0)matches=gravity.ToList();need(matches.Count==1,"Dated fall needs one exact raw-step/phase/path owner.");return matches.Single();
        }

  public static ChapterTwoTurtle55ScreenObserver.FallSet ReadMotionCases(){LoadClockCases();return motionCases;}
  [Serializable] sealed class MotionWitness {public string fixture;public int seed;public FallExpectation expected;public float age,x,y;}
  [Serializable] sealed class MotionReport {public List<MotionWitness> witnesses=new List<MotionWitness>();}
  static MotionReport motionReport=new MotionReport();
  static void CheckDeclaredActorFalls(TurnResult turn,List<BoardStep> phases){
   foreach(var e in motionCases.cases.Single(c=>c.name==Fixture(context,seed)).motionExpectations.Where(e=>e.actionIndex==action)){
    var raw=turn.steps[e.rawStepIndex];var before=raw.before.pieces.SingleOrDefault(p=>p.id==e.id);var after=raw.after.pieces.SingleOrDefault(p=>p.id==e.id);Need(report,!e.spawned&&before!=null&&after!=null&&before.family==e.family&&after.family==e.family&&before.hp==e.hpBefore&&after.hp==e.hpAfter,"Existing dated55 fall must keep actual family/ID/HP.");
    var owner=FindFallOwner(phases,e,(ok,msg)=>Need(report,ok,msg));var leg=e.compiledLegs.First(l=>l.end>l.start);float whole=(leg.start+leg.end)*.5f,age=whole-e.phasePrefix;TileFall.Position(owner.Item2,BoardPlayback.TrackAge(Playback(owner.Item1),whole),out float x,out float y);var view=View();view.Add(owner.Item3,0);
    var body=view.Sample(owner.Item3,owner.Item3.before,age,0).SingleOrDefault(d=>d.pieceId==e.id&&d.bank=="body"&&d.alpha>.1f&&(e.family=="millcart"?IsTurtle(d):d.key==BoardPresentation.BodyKey(new Piece{family=e.family,hp=e.hpAfter,color=e.color})));Need(report,body!=null&&Math.Abs(body.x-x)<.015f&&Math.Abs(body.y-y)<.015f,"Own dated55 body/path missing.");if(e.family=="millcart")Need(report,body.key=="turtle_1"&&Math.Abs(body.angle)<.001f,"Falling actor must be upright.");
    motionReport.witnesses.Add(new MotionWitness{fixture=Fixture(context,seed),seed=seed,expected=e,age=age,x=x,y=y});Render(view,owner.Item3,age,e.family=="millcart"?e.id:0,"","DeclaredFall_"+e.family+"_"+e.id+"_Raw"+e.rawStepIndex);report.declaredActorMotions++;
   }
  }
  [Serializable] sealed class BornMesh {public string name,texture;public int order;public bool visible;public float alphaMin,alphaMax,width;}
  [Serializable] sealed class BornFrame {public string fixture,sourceId,role,scope;public int seed,actionIndex,actorId,createdIndex,rootId,removalIndex,actorOrder;public float phaseAge,wholeTurn,creationLocalTime,creationWholeTurn,contactTime,actorX,actorY,actorAlpha,safeOpeningAge;public string actorKey;public List<BornMesh> safeMeshes=new List<BornMesh>();}
  [Serializable] sealed class BornFrames {public string scope="Exact same-match birth frames and actual mesh/actor draw orders. Presence of an SR/draw/pose does not assert unobscured body pixels.";public List<BornFrame> frames=new List<BornFrame>();}
  static BornFrames bornFrames=new BornFrames();
  static void CheckBornActorFrames(BoardStep phase,int phaseIndex){
   var expected=clockCases.Single(c=>c.name==Fixture(context,seed)).expectations??Array.Empty<TurtleExpectation>();
   foreach(var e in expected.Where(e=>e.actionIndex==action&&e.sourceActorScope=="same_match_vault_created")){
    var owners=Tracks(phase).Where(t=>t.step.turtleRoll!=null&&t.step.turtleRoll.actorId==e.actorId&&t.step.turtleRoll.sourceId==e.sourceId).ToArray();if(owners.Length==0)continue;Need(report,owners.Length==1,"Born actor pose must keep unique actor/source roll owner.");var t=owners.Single();var r=t.step.turtleRoll;var motion=t.step.motion.Single(m=>m.id==e.actorId);float prefix=e.rollTrackStart-t.start;var sources=Tracks(phase).Where(q=>q.step.kind==e.sourceKind&&(q.step.playbackTracks==null||q.step.playbackTracks.Count==0)&&q.step.obstacleContacts.Any(c=>c.activation=="turtle_trigger/"+e.sourceId&&Math.Abs(c.time-e.sourceContactLocalTime)<.0002f&&SourceActorCandidate(q.step,e,c.x,c.y))).ToArray();Need(report,sources.Length==1,"Born frame needs its exact source clock.");float birth=BoardPlayback.TrackTime(Playback(sources.Single()),e.sourceActorCreationTime);
    var times=new[]{Math.Max(0,birth-.006f),t.start+r.rollStart*.5f,t.start+r.rollStart+motion.seconds*.25f,t.start+r.unrollStart+.06f};var roles=new[]{"BeforeBirth","Retract","Shell","Emerge"};var view=View();view.Add(phase,0);
    for(int i=0;i<times.Length;i++){
     float age=times[i];Render(view,phase,age,0,e.sourceId,"Born_"+e.actorId+"_"+roles[i]);var body=view.Sample(phase,phase.before,age,0).SingleOrDefault(d=>d.pieceId==e.actorId&&IsTurtle(d));var row=new BornFrame{fixture=Fixture(context,seed),seed=seed,actionIndex=action,actorId=e.actorId,sourceId=e.sourceId,scope=e.sourceActorScope,createdIndex=e.sourceActorCreatedIndex,rootId=e.sourceVaultRootId,removalIndex=e.sourceVaultRemovalIndex,creationLocalTime=e.sourceActorCreationTime,creationWholeTurn=prefix+birth,contactTime=e.sourceContactGlobal,role=roles[i],phaseAge=age,wholeTurn=age+prefix,actorKey=body?.key,actorX=body?.x??0,actorY=body?.y??0,actorOrder=body?.order??0,actorAlpha=body?.alpha??0,safeOpeningAge=safeGpu?.OpeningAge??-1};
     if(safeParent)foreach(var renderer in safeParent.GetComponentsInChildren<MeshRenderer>(true)){var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;var colors=mesh.colors;row.safeMeshes.Add(new BornMesh{name=renderer.name,order=renderer.sortingOrder,visible=renderer.enabled&&renderer.gameObject.activeInHierarchy,texture=renderer.sharedMaterial.mainTexture?.name,width=mesh.bounds.size.x,alphaMin=colors.Length==0?0:colors.Min(c=>c.a),alphaMax=colors.Length==0?0:colors.Max(c=>c.a)});}
     bornFrames.frames.Add(row);
    }
   }
  }
  static void ValidateGapTurn(TurnResult turn,List<BoardStep> phases){}
  static void CheckGapRenders(BoardPresentation view,BoardStep phase,int phaseIndex){}
  static void SaveVaultGpu(){File.WriteAllText(Path.Combine(Output,"GPU","SafeWitnesses.json"),JsonUtility.ToJson(vaultGpu,true));File.WriteAllText(Path.Combine(Output,"GPU","MotionWitnesses.json"),JsonUtility.ToJson(motionReport,true));File.WriteAllText(Path.Combine(Output,"GPU","MotionLoader.json"),JsonUtility.ToJson(motionLoader,true));File.WriteAllText(Path.Combine(Output,"GPU","BornActorFrames.json"),JsonUtility.ToJson(bornFrames,true));}
 }
 public sealed partial class ChapterTwoTurtle55ScreenObserver {
  Proof.VaultFacts vaultFacts;Proof.VaultWindowSet vaultWindows;public Proof.Component currentComponent;public BoardStep[] preparedVaultPhases=Array.Empty<BoardStep>();
  readonly Proof.VaultVisualReport vaultReport=new Proof.VaultVisualReport();Proof.VaultWitness[] actionVaults=Array.Empty<Proof.VaultWitness>();bool vaultsCompiled;
  static readonly System.Reflection.FieldInfo SafeField=typeof(GameplayScreen).GetField("safeVisual",Proof.Hidden),SafeRoot=typeof(SafeVisual416).GetField("root",Proof.Hidden),GameRoot=typeof(GameplayScreen).GetField("root",Proof.Hidden),GameCamera=typeof(GameplayScreen).GetField("view",Proof.Hidden);
  readonly Dictionary<int,int> safeMaterials=new Dictionary<int,int>();
  public void LoadVaultFacts(){vaultFacts=Proof.ReadVaultFacts(out vaultWindows);Proof.LoadClockCases();vaultReport.coverageSHA256=Proof.HashFile(Path.Combine(Proof.Native,"VaultCoverage.json"));vaultReport.windowsSHA256=Proof.HashFile(Path.Combine(Proof.Native,"VaultRenderWindows.json"));}
  public bool VaultComplete=>report.vaultContacts==vaultFacts.contacts.Length&&vaultReport.windows.Count==vaultWindows.groups.Length&&vaultReport.windows.All(w=>w.rawPassed&&w.compiledPassed&&(!w.expected.requiredBefore||w.beforeSeen)&&(!w.expected.requiredAfter||w.afterSeen));
  public bool VaultActionPending=>accepted!=null&&(!vaultsCompiled||actionVaults.Any(w=>w.expected.requiredAfter&&!w.afterSeen));
  public void BindGapFalls(Proof.Component c){}
  public bool SafeActualState(int hp,int color){
   var safe=(SafeVisual416)SafeField.GetValue(game);var hud=game.GetComponent<GameplayHUD>().SafeLocks416;Need(safe!=null&&hud!=null,"Actual approved Safe416 object and Counter416 required.");
   if(hp<=0)return !safe.Visible&&!hud.Visible;
   if(!safe.Visible||!hud.Visible||hud.Remaining!=hp||hud.PhaseColor!=color)return false;
   var node=(GameObject)SafeRoot.GetValue(safe);var meshes=node.GetComponentsInChildren<MeshRenderer>().Where(m=>m.enabled&&m.gameObject.activeInHierarchy).ToArray();var texture=Resources.Load<Texture2D>("HOTR_Safe416/Safe");Need(meshes.Length==3&&meshes.Select(m=>m.sharedMaterial).Distinct().Count()==1&&meshes.All(m=>m.sharedMaterial.mainTexture==texture&&m.GetComponent<MeshFilter>().sharedMesh.vertexCount>0),"Actual Safe is not its approved three meshes/material/texture.");
   int id=node.GetInstanceID(),material=meshes[0].sharedMaterial.GetInstanceID();if(safeMaterials.TryGetValue(id,out int prior))Need(prior==material,"Safe material instance was recreated during sampling.");else safeMaterials.Add(id,material);
   var root=(Transform)GameRoot.GetValue(game);var camera=(Camera)GameCamera.GetValue(game);var world=root.TransformPoint((Vector3)Position.Invoke(game,new object[]{2f,2.5f}));var expected=camera.WorldToScreenPoint(world);var actual=RectTransformUtility.WorldToScreenPoint(null,hud.Bounds.TransformPoint(hud.Bounds.rect.center));Need(Vector2.Distance(actual,new Vector2(expected.x,expected.y))<2,"Counter416 is not centered on the5x6 Safe.");return true;
  }
  void VaultBeforeAction(){
   vaultsCompiled=false;preparedVaultPhases=Array.Empty<BoardStep>();actionVaults=Proof.WindowsFor(vaultWindows,context,(int)game.CurrentSeed,action).Select(w=>new Proof.VaultWitness{expected=w}).ToArray();vaultReport.windows.AddRange(actionVaults);
   foreach(var w in actionVaults)if(w.expected.beforePreInputAllowed&&w.expected.requiredBefore){Need(SafeActualState(w.expected.beforeHP,w.expected.beforeColor),"Causal same-action pre-input Safe state absent.");w.beforeSeen=true;w.beforeFromPreInput=true;Queue("Safe_"+w.expected.rootId+"_Before",null,0,"safe_before");}
  }
  void VaultAccepted(TurnResult turn){Proof.ValidateReveals(turn,vaultFacts,context,(int)game.CurrentSeed,action,Need);foreach(var e in Proof.FactsFor(vaultFacts,context,(int)game.CurrentSeed,action)){Proof.ValidateRawVault(turn,e,Need);report.vaultContacts++;}foreach(var w in actionVaults)w.rawPassed=true;}
  void BindCompiledVaults(){
   if(vaultsCompiled||game.VerificationStartupPending)return;var queue=(List<BoardStep>)typeof(GameplayScreen).GetField("queue",Proof.Hidden).GetValue(game);preparedVaultPhases=queue.ToArray();
   foreach(var e in Proof.FactsFor(vaultFacts,context,(int)game.CurrentSeed,action))Proof.ValidateCompiledVault(queue,e,Need);Proof.ValidateTurtleClocks(accepted,queue,context,(int)game.CurrentSeed,action,Need);Proof.ValidateNoHits(accepted,queue,vaultFacts,context,(int)game.CurrentSeed,action,Need);Proof.ValidateWindows(accepted,queue,vaultFacts,actionVaults.Select(w=>w.expected).ToArray(),Need);foreach(var w in actionVaults)w.compiledPassed=true;vaultsCompiled=true;
  }
  void ObserveVaults(BoardStep phase,float age,IEnumerable<DrawSprite> all){BindCompiledVaults();if(!vaultsCompiled)return;foreach(var w in actionVaults){
   var e=w.expected;foreach(bool after in new[]{false,true}){if(after?(!e.requiredAfter||w.afterSeen||e.afterObservationIdle):(!e.requiredBefore||w.beforeSeen||e.beforeObservationIdle))continue;int pi=after?e.afterObservationPhaseIndex:e.beforeObservationPhaseIndex;float prefix=after?e.afterObservationPhasePrefix:e.beforeObservationPhasePrefix;if(pi<0||pi>=preparedVaultPhases.Length||!ReferenceEquals(phase,preparedVaultPhases[pi]))continue;ObserveVaultWindow(w,after,age+prefix);}
   if(e.revealed){float whole=age+preparedVaultPhases.Take(Array.IndexOf(preparedVaultPhases,phase)).Sum(p=>p.duration);if(whole>e.revealGlobal+.1f&&whole<e.revealGlobal+.4f){var safe=(SafeVisual416)SafeField.GetValue(game);Need(safe.Opening,"Actual Safe door folding did not start on its own reveal clock.");var node=(GameObject)SafeRoot.GetValue(safe);var doors=node.GetComponentsInChildren<MeshFilter>().Where(m=>m.name=="Left safe door"||m.name=="Right safe door").ToArray();Need(doors.Length==2&&doors.All(m=>m.sharedMesh.bounds.size.x>0&&m.sharedMesh.bounds.size.x<1.88f),"Actual Safe door meshes did not fold inward.");Queue("Safe_"+e.rootId+"_Doors",null,age,"safe_doors");}}
  }}
  void ObserveVaultWindow(Proof.VaultWitness w,bool after,float whole){var e=w.expected;float start=after?e.afterStart:e.beforeStart,end=after?e.afterEnd:e.beforeEnd;if(whole<start||whole>=end)return;if(!SafeActualState(after?e.afterHP:e.beforeHP,after?e.afterColor:e.beforeColor))return;if(after){w.afterSeen=true;w.afterAge=whole;}else{w.beforeSeen=true;w.beforeAge=whole;}Queue("Safe_"+e.rootId+(after?"_After":"_Before"),null,game.VerificationPlaybackAge,after?"safe_after":"safe_before");report.vaultRenderStates++;}
  void ObserveVaultsIdle(){if(accepted==null||game.VerificationStartupPending)return;BindCompiledVaults();if(!vaultsCompiled)return;Need(game.Model.Turn==acceptedModelTurn,"Safe idle proof cannot borrow another action.");foreach(var w in actionVaults.Where(w=>w.expected.afterObservationIdle&&!w.afterSeen))ObserveVaultWindow(w,true,game.VerificationPlaybackAge+w.expected.afterClockAnchorPrefix);}
  void ValidateVaultAction(){Need(vaultsCompiled&&actionVaults.All(w=>w.rawPassed&&w.compiledPassed&&(!w.expected.requiredBefore||w.beforeSeen)&&(!w.expected.requiredAfter||w.afterSeen)),"Actual Safe mandatory before/final states incomplete.");report.vaultWindows+=actionVaults.Length;}
  void SaveVaults(){File.WriteAllText(Path.Combine(ChapterTwoTurtle55ScreenCapture.Output,"SafeWitnesses.json"),JsonUtility.ToJson(vaultReport,true));}
 }
}
#endif
