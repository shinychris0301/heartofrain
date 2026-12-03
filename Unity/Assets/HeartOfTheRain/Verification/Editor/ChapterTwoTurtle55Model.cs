#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoTurtle55Verification
    {
        [Serializable] public sealed class Expectation {
            public int actionIndex,actorId,row,direction,fromX,toX,barrierX,barrierY,barrierHpBefore,barrierHpAfter,blockerActorId;
            public string barrierFamily,sourceKind,sourceId,clockConvention="whole_turn";
            public string sourceActorScope="before";
            public int sourceActorCreatedIndex=-1,sourceVaultRootId,sourceVaultRemovalIndex=-1;
            public float sourceActorCreationTime;
            public bool barrierContact,requireTravel;
            public float rollTrackStart,sourceTrackStart,sourceContactLocalTime,sourceContactGlobal;
        }
        [Serializable] public sealed class Case {
            public string name,definitionJson,definitionSHA256,initialCheckpointJson,initialCheckpointSHA256,caseType="revealed_turtles";
            public int seed;public bool component,recordVideo;public string videoRole;public CampaignReplay route;
            public List<Expectation> expectations=new List<Expectation>();
            public List<ChapterTwoTurtlePowerItems51Verification.Expectation> itemExpectations=new List<ChapterTwoTurtlePowerItems51Verification.Expectation>();
        }
        [Serializable] sealed class Cases { public int version=1,level=55;public string definitionSHA256;public List<Case> cases=new List<Case>(); }
        [Serializable] public sealed class VaultFact {
            public string fixture,activation,sourceKind,clockConvention="whole_turn";
            public int seed,actionIndex,rawStepIndex,rawDamageIndex,rootId,x,y,beforeHP,afterHP,beforeColor,afterColor,phaseIndex;
            public float localTime,phasePrefix,sourceTrackStart,sourceLead,sourceHoldAt,sourceHoldFor,contactGlobal;
            public bool phaseChanged,opened;
        }
        [Serializable] public sealed class VaultReveal {
            public string fixture,clockConvention="whole_turn";public int seed,actionIndex,rawStepIndex,rootId,phaseIndex;
            public int[] createdIds,actorIds;public Piece[] createdPayload;
            public float localTime,phasePrefix,sourceTrackStart,sourceLead,sourceHoldAt,sourceHoldFor,contactGlobal;
        }
        [Serializable] sealed class VaultBundle { public int version=1,level=55;public string definitionSHA256;public string[] declaredCases;public List<VaultFact> contacts=new List<VaultFact>();public List<VaultReveal> reveals=new List<VaultReveal>();public List<VaultNoHit> noHits=new List<VaultNoHit>(); }
        [Serializable] sealed class CommandLedger { public int index,moves,eggs,crates,coins,turtles,liveTurtles,liveCoins,liveCrates;public int[] deliveredActorIds,createdActorIds;public string before,after,checkpointSHA256; }
        [Serializable] sealed class RouteLedger { public int seed,commands,movesLeft,deliveries,checkpointRestorations,vaultCredits;public string status,finalFingerprint;public List<CommandLedger> actions=new List<CommandLedger>(); }
        [Serializable] sealed class ModelReport {
            public string status="RUNNING",error="",unity,definitionSHA256;
            public int checks,approvedPreviousCommands,components,actorSourceChecks,vaultContacts,reveals,powerItemContacts;
            public string scope="Level55 only: retained 90-cell board, color-lock reference vault, exact deferred payload, eggs, colors, seeds and budget; approved Turtle opt-in. Actual native model/compiler and checkpoint/RNG proof. Search inspects future refills and proves reachability, not human balance. No Android, physical-device or owner-approval claim.";
            public List<RouteLedger> routes=new List<RouteLedger>();public List<string> diagnostics=new List<string>();
        }
        sealed class Track { public BoardStep step;public float start,lead,holdAt,holdFor; }
        sealed class Owner { public Track track;public int phase;public float prefix; }
        static ModelReport modelReport;static Cases coverage,components;static VaultBundle vaultFacts;
        static string NativeOutput=>Path.Combine(ReviewRoot,"Native");
        static void Check(bool value,string why){modelReport.checks++;if(!value)throw new InvalidOperationException(why);}
        static int Goal(BoardModel board,string family){board.Goals.TryGetValue(family,out int count);return count;}
        static IEnumerable<Track> Flatten(BoardStep step,float start=0,float lead=0,float holdAt=0,float holdFor=0){
            yield return new Track{step=step,start=start,lead=lead,holdAt=holdAt,holdFor=holdFor};
            foreach(var t in step.playbackTracks??new List<PlaybackTrack>())foreach(var child in Flatten(t.step,start+BoardPlayback.ClockTime(t.start,lead,holdAt,holdFor),t.leadIn,t.holdAt,t.holdFor))yield return child;
        }
        static float EventTime(Track track,float local)=>track.start+BoardPlayback.ClockTime(local,track.lead,track.holdAt,track.holdFor);
        static Owner SourceOwner(List<BoardStep> queue,BoardStep raw){
            var found=new List<Owner>();float prefix=0;
            for(int i=0;i<queue.Count;i++){
                foreach(var t in Flatten(queue[i]).Where(t=>ReferenceEquals(t.step,raw)))found.Add(new Owner{track=t,phase=i,prefix=prefix});prefix+=queue[i].duration;
            }
            if(found.Count==0){prefix=0;for(int i=0;i<queue.Count;i++){
                foreach(var t in Flatten(queue[i]).Where(t=>t.step.kind==raw.kind&&ReferenceEquals(t.step.damage,raw.damage)))found.Add(new Owner{track=t,phase=i,prefix=prefix});prefix+=queue[i].duration;
            }}
            Check(found.Count==1,"Raw source must have one exact compiled owner: "+raw.kind);return found.Single();
        }
        static BoardModel Restore(LevelData level,BoardModel board){
            string checkpoint=JsonUtility.ToJson(board.Checkpoint());var restored=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(checkpoint));
            Check(JsonUtility.ToJson(restored.Checkpoint())==checkpoint,"Settled checkpoint identities/state/RNG changed.");return restored;
        }
        static void Conservation(BoardModel board){
            bool hidden=board.Pieces.Values.Any(p=>p.family=="referencevault");
            foreach(string family in new[]{"coin","crate","millcart"}){
                int deferred=hidden?board.Level.referenceVault.payload.Count(p=>p.family==family):0;
                Check(board.Pieces.Values.Count(p=>p.family==family)+deferred==Goal(board,family),"Live/deferred "+family+" goal conservation failed.");
            }
            Check(board.Pieces.Values.Count(p=>p.family=="egg")==Goal(board,"egg"),"Egg goal conservation failed.");board.Validate();
        }
        static void RecordVault(TurnResult turn,List<BoardStep> queue,LevelData level,string fixture,int seed,int action){
            for(int rawIndex=0;rawIndex<turn.steps.Count;rawIndex++){
                var raw=turn.steps[rawIndex];var changes=raw.damage.Where(d=>d.family=="referencevault").ToArray();
                if(changes.Length==0)continue;
                var root=raw.before.pieces.Single(p=>p.family=="referencevault"&&p.IsAnchor);var owner=SourceOwner(queue,raw);
                var members=raw.before.pieces.Where(p=>p.ownerId==root.id).ToArray();Check(members.Length==30&&members.All(p=>p.hp==root.hp&&p.color==root.color),"Vault before state must share all thirty members.");
                int hp=root.hp,color=root.color;
                foreach(var damage in changes){
                    int phase=Array.FindIndex(level.referenceVault.phases,p=>p.color==color);Check(phase>=0&&damage.id==root.id&&damage.beforeHP==hp&&damage.beforeColor==color,"Vault credit must continue the exact ordered phase chain.");
                    Check(damage.activation=="collected_color_"+color,"Vault must credit its current required color only.");
                    int nextHP=hp-1,nextColor=color;if(hp==1&&phase+1<level.referenceVault.phases.Length){nextHP=level.referenceVault.phases[phase+1].count;nextColor=level.referenceVault.phases[phase+1].color;}
                    Check(damage.afterHP==nextHP&&damage.afterColor==nextColor,"Vault quota transition changed.");hp=nextHP;color=nextColor;
                    vaultFacts.contacts.Add(new VaultFact{fixture=fixture,seed=seed,actionIndex=action,rawStepIndex=rawIndex,rawDamageIndex=raw.damage.IndexOf(damage),rootId=root.id,x=root.x,y=root.y,
                        beforeHP=damage.beforeHP,afterHP=damage.afterHP,beforeColor=damage.beforeColor,afterColor=damage.afterColor,activation=damage.activation,sourceKind=raw.kind,
                        localTime=damage.time,phaseIndex=owner.phase,phasePrefix=owner.prefix,sourceTrackStart=owner.prefix+owner.track.start,sourceLead=owner.track.lead,
                        sourceHoldAt=owner.track.holdAt,sourceHoldFor=owner.track.holdFor,contactGlobal=owner.prefix+EventTime(owner.track,damage.time),phaseChanged=damage.afterColor!=damage.beforeColor,opened=damage.afterHP==0});modelReport.vaultContacts++;
                }
                var after=raw.after.pieces.Where(p=>p.ownerId==root.id).ToArray();Check(after.Length==(hp==0?0:30)&&after.All(p=>p.hp==hp&&p.color==color),"All vault members must retain the final ordered state of this raw step.");
                var opened=raw.removed.Where(r=>r.piece.id==root.id&&r.cause=="safe_open").ToArray();Check(opened.Length==(hp==0?1:0),"Vault footprint must retire exactly once at final quota.");
                if(hp!=0)continue;
                var payload=raw.created.Where(p=>p.family=="coin"||p.family=="crate"||p.family=="millcart").ToArray();
                Check(payload.Length==30&&payload.Select(p=>p.id).Distinct().Count()==30&&!raw.before.pieces.Any(p=>payload.Any(c=>c.id==p.id)),"Reveal must create thirty fresh payload identities exactly once.");
                foreach(var entry in level.referenceVault.payload)Check(payload.Count(p=>p.x==entry.x&&p.y==entry.y&&p.family==entry.family&&p.hp==entry.hp)==1,"Payload identity/family/position/HP differs from authored reveal.");
                Check(payload.Count(p=>p.family=="millcart")==2&&payload.Count(p=>p.family=="coin")==18&&payload.Count(p=>p.family=="crate"&&p.hp==3)==10,"Reveal payload quotas changed.");
                vaultFacts.reveals.Add(new VaultReveal{fixture=fixture,seed=seed,actionIndex=action,rawStepIndex=rawIndex,rootId=root.id,createdIds=payload.Select(p=>p.id).ToArray(),actorIds=payload.Where(p=>p.family=="millcart").Select(p=>p.id).ToArray(),createdPayload=payload,
                    localTime=opened[0].time,phaseIndex=owner.phase,phasePrefix=owner.prefix,sourceTrackStart=owner.prefix+owner.track.start,sourceLead=owner.track.lead,sourceHoldAt=owner.track.holdAt,sourceHoldFor=owner.track.holdFor,contactGlobal=owner.prefix+EventTime(owner.track,opened[0].time)});modelReport.reveals++;
            }
        }
        static bool SourceClaimsActor55(BoardStep source,Contact contact,int actorId)=>
            source.before.pieces.Any(p=>p.id==actorId&&p.family=="millcart"&&p.x==contact.x&&p.y==contact.y)||
            source.created.Any(p=>p.id==actorId&&p.family=="millcart"&&p.x==contact.x&&p.y==contact.y);
        static void BindSourceActor55(Expectation expected,BoardStep source,Contact contact){
            var before=source.before.pieces.SingleOrDefault(p=>p.id==expected.actorId);
            if(before!=null){Check(before.family=="millcart"&&before.hp==1&&before.x==contact.x&&before.y==contact.y,"Before-source actor identity/HP/contact cell differs.");return;}
            Check(source.kind=="match","Only a same-match vault reveal may provide a created actor source.");
            var candidates=source.created.Select((p,i)=>new{p,i}).Where(v=>v.p.id==expected.actorId).ToArray();
            Check(candidates.Length==1&&candidates[0].p.family=="millcart"&&candidates[0].p.hp==1&&candidates[0].p.ownerId==0&&candidates[0].p.x==contact.x&&candidates[0].p.y==contact.y,"Created source actor must retain its unique ID/HP/owner/contact cell.");
            var member=source.before.pieces.Single(p=>p.family=="referencevault"&&p.x==contact.x&&p.y==contact.y);var root=source.before.pieces.Single(p=>p.id==member.ownerId&&p.IsAnchor&&p.family=="referencevault");
            var members=source.before.pieces.Where(p=>p.family=="referencevault"&&p.ownerId==root.id).ToArray();Check(members.Length==30&&members.Select(p=>p.id).Distinct().Count()==30,"Created source needs its actual thirty-member before footprint.");
            var removals=source.removed.Select((r,i)=>new{r,i}).Where(v=>v.r.cause=="safe_open"&&v.r.piece.family=="referencevault"&&v.r.piece.id==root.id).ToArray();
            Check(removals.Length==1&&removals[0].r.time<=contact.time&&source.damage.Any(d=>d.id==root.id&&d.family=="referencevault"&&d.afterHP==0&&d.time==removals[0].r.time),"Created actor source must own the same final quota/reveal before its contact.");
            Check(!source.after.pieces.Any(p=>members.Any(m=>m.id==p.id)),"The same-source reveal must retire all thirty original footprint IDs.");
            expected.sourceActorScope="same_match_vault_created";expected.sourceActorCreatedIndex=candidates[0].i;expected.sourceVaultRootId=root.id;expected.sourceVaultRemovalIndex=removals[0].i;expected.sourceActorCreationTime=removals[0].r.time;
        }
        static List<Expectation> Observe(TurnResult turn,List<BoardStep> queue,int action){
            var output=new List<Expectation>();float prefix=0;
            foreach(var phase in queue){foreach(var roll in Flatten(phase).Where(t=>t.step.turtleRoll!=null)){
                var r=roll.step.turtleRoll;var sources=turn.steps.TakeWhile(s=>!ReferenceEquals(s,roll.step)).Where(s=>s.obstacleContacts.Any(c=>c.activation=="turtle_trigger/"+r.sourceId&&SourceClaimsActor55(s,c,r.actorId))).ToArray();
                Check(sources.Length==1,"One exact revealed actor/source snapshot trigger is required.");var source=sources.Single();var contact=source.obstacleContacts.Single(c=>c.activation=="turtle_trigger/"+r.sourceId&&SourceClaimsActor55(source,c,r.actorId));var owner=SourceOwner(queue,source);
                var expected=new Expectation{actionIndex=action,actorId=r.actorId,row=r.row,direction=r.direction,fromX=r.fromX,toX=r.toX,sourceKind=r.sourceKind,sourceId=r.sourceId,requireTravel=r.fromX!=r.toX,
                    rollTrackStart=prefix+roll.start,sourceTrackStart=owner.prefix+owner.track.start,sourceContactLocalTime=contact.time,sourceContactGlobal=owner.prefix+EventTime(owner.track,contact.time)};BindSourceActor55(expected,source,contact);output.Add(expected);modelReport.actorSourceChecks++;
            }prefix+=phase.duration;}
            Check(output.Select(e=>e.actorId+"/"+e.sourceId).Distinct().Count()==output.Count,"One actor/source retriggered more than once.");return output;
        }
        static void RecordItems(Case data,TurnResult turn,List<BoardStep> queue,int action){
            foreach(var rawRoll in turn.steps.Where(s=>s.turtlePowerContacts.Count>0))foreach(var item in rawRoll.turtlePowerContacts){
                var roll=SourceOwner(queue,rawRoll);var rawPower=turn.steps.Single(s=>s.powerActivationId==item.powerActivationId&&s.powerSourceSnapshot?.id==item.itemId);var power=SourceOwner(queue,rawPower);
                float crossing=roll.prefix+roll.track.start+item.time,start=power.prefix+power.track.start;
                Check(item.alreadyQueued?power.track.lead==0&&start<=crossing+.0002f:power.track.lead>0&&Math.Abs(start-crossing)<.0002f,"A newly struck power must enter its launch sequence at the crossing. An already queued power retains its earlier full windup.");
                Check(rawPower.powerSourceSnapshot.family=="power"&&rawPower.powerSourceSnapshot.power==item.power&&rawPower.powerSourceSnapshot.x==item.x&&rawPower.powerSourceSnapshot.y==item.y,"Detached item source lost its original kind/cell.");
                Check(turn.steps.SelectMany(s=>s.removed).Count(r=>r.piece.id==item.itemId&&r.cause=="turtle_power")==1&&turn.steps.Count(s=>s.powerActivationId==item.powerActivationId)==1,"Consumed power item must retire/fire once.");
                var target=rawRoll.damage.FirstOrDefault(d=>d.id!=item.actorId&&d.time>=item.time);
                data.itemExpectations.Add(new ChapterTwoTurtlePowerItems51Verification.Expectation{actionIndex=action,actorId=item.actorId,row=rawRoll.turtleRoll.row,direction=rawRoll.turtleRoll.direction,fromX=rawRoll.turtleRoll.fromX,toX=rawRoll.turtleRoll.toX,
                    itemId=item.itemId,itemKind=item.power,itemX=item.x,itemY=item.y,rollSourceId=item.rollSourceId,triggerSourceId=item.powerActivationId,alreadyQueued=item.alreadyQueued,contactLocalTime=item.time,
                    rollTrackStart=roll.prefix+roll.track.start,powerTrackStart=start,sourceLeadIn=power.track.lead,sourceHoldAt=power.track.holdAt,sourceHoldFor=power.track.holdFor,downstreamTargetId=target?.id??0,downstreamHitLocalTime=target?.time??-1,clockConvention="whole_turn"});modelReport.powerItemContacts++;
            }
        }
        static void CheckSource(LevelData level){
            string originalPath=Path.Combine(Project,"Verification/Campaign/Chapter2Draft/Level055DeviceReview/BaselineOriginal/Verification/Campaign/Chapter2Draft/C02_L055.json");
            Check(Hash(originalPath)=="32cbe64a553e87895a4b26d320c064da185a1bb5e9e1ee2d02de5f5962b78650","Untouched55 archive identity differs.");
            var old=JsonUtility.FromJson<LevelData>(File.ReadAllText(originalPath));old.turtleRollVersion=1;Check(JsonUtility.ToJson(old)==JsonUtility.ToJson(level),"Only approved Turtle opt-in may change authored55.");
            Check(Hash(Draft(55))==Hash(Path.Combine(Application.dataPath,"HeartOfTheRain/M47/Data/Levels/C02_L055.json")),"Live/draft55 differ.");
            Check(level.globalLevel==55&&level.id=="C02_L055"&&level.columns==9&&level.rows==10&&level.activeCells.Length==90&&level.movesProposal==21&&level.tileSeed==67335&&level.retryOpeningSeeds.SequenceEqual(new[]{167354,267368}),"Authored55 scope/mask/budget/seeds changed.");
            var b=new BoardModel(level);b.ValidateCampaignOpening();Conservation(b);Check(!b.Pieces.Values.Any(p=>p.family=="millcart")&&Goal(b,"millcart")==2,"Turtles must remain deferred before unlock.");
            var checkpoint=JsonUtility.ToJson(b.Checkpoint());Check(!b.Swap(5,9,6,9).accepted&&JsonUtility.ToJson(b.Checkpoint())==checkpoint,"Rejected equal-Drop swap changed state/RNG/cost.");Check(!b.Tap(0,0).accepted&&JsonUtility.ToJson(b.Checkpoint())==checkpoint,"Covered vault tap changed state/RNG/cost.");
            Check(SafePresentation416.ReferenceVault(level)&&SafePresentation416.EnabledFor(level),"Existing approved Safe mesh path must be active.");
        }
        static void Natural(LevelData level,int seed){
            Debug.Log("LEVEL55_ROUTE_SEARCH seed="+seed);var route=ChapterTwoReferenceSolver.FindVerifiedRoute(level,seed,60000,out var diagnostic);modelReport.diagnostics.Add(diagnostic);File.WriteAllText(Path.Combine(NativeOutput,"Search_"+seed+".json"),diagnostic);Check(route!=null,"No current55 clear: "+diagnostic);
            var board=new BoardModel(level,(uint)seed);var row=new RouteLedger{seed=seed};var data=new Case{name="Natural_"+seed,seed=seed,route=route};var actors=new HashSet<int>();var delivered=new HashSet<int>();int creditStart=vaultFacts.contacts.Count,revealStart=vaultFacts.reveals.Count;
            string rawDir=Path.Combine(NativeOutput,"RawTurns");Directory.CreateDirectory(rawDir);
            for(int i=0;i<route.actions.Length;i++){
                board=Restore(level,board);row.checkpointRestorations++;Conservation(board);Check(CampaignReplayRules.Apply(board,route.actions[i],out var turn,out string error),error);
                File.WriteAllText(Path.Combine(rawDir,data.name+"_A"+i+".json"),JsonUtility.ToJson(turn,true));
                var queue=BoardPlayback.Build(turn.steps,level);Check(queue.Count>0,"Compiled55 queue is empty.");RecordVault(turn,queue,level,data.name,seed,i);data.expectations.AddRange(Observe(turn,queue,i));RecordItems(data,turn,queue,i);
                int[] made=turn.steps.SelectMany(s=>s.created).Where(p=>p.family=="millcart").Select(p=>p.id).ToArray();foreach(int id in made)Check(actors.Add(id),"A payload actor was created twice.");
                var exits=turn.steps.Where(s=>s.kind=="cartExit").SelectMany(s=>s.removed).Where(r=>r.piece.family=="millcart").Select(r=>r.piece.id).ToArray();foreach(int id in exits)Check(actors.Contains(id)&&delivered.Add(id),"An actor was invented or delivered twice.");
                Conservation(board);row.actions.Add(new CommandLedger{index=i,moves=board.Moves,eggs=Goal(board,"egg"),crates=Goal(board,"crate"),coins=Goal(board,"coin"),turtles=Goal(board,"millcart"),liveTurtles=board.Pieces.Values.Count(p=>p.family=="millcart"),liveCoins=board.Pieces.Values.Count(p=>p.family=="coin"),liveCrates=board.Pieces.Values.Count(p=>p.family=="crate"),createdActorIds=made,deliveredActorIds=exits,before=route.actions[i].before,after=CampaignReplayRules.Fingerprint(board),checkpointSHA256=TextHash(JsonUtility.ToJson(board.Checkpoint()))});
            }
            Restore(level,board);row.checkpointRestorations++;Check(board.Status=="Won"&&board.Goals.Values.All(v=>v==0)&&actors.Count==2&&delivered.Count==2,"Current55 must clear all goals and two exact payload actors.");
            Check(vaultFacts.contacts.Count-creditStart==35&&vaultFacts.reveals.Count-revealStart==1,"Each route needs all10+15+10 color credits and one payload reveal.");
            row.vaultCredits=35;row.commands=route.actions.Length;row.movesLeft=board.Moves;row.deliveries=delivered.Count;row.status=board.Status;row.finalFingerprint=CampaignReplayRules.Fingerprint(board);modelReport.routes.Add(row);coverage.cases.Add(data);Debug.Log("LEVEL55_ROUTE seed="+seed+" commands="+row.commands);
        }
        static void ApprovedPrevious(){
            baseline=new BaselineReport();foreach(int number in new[]{51,52,53,54}){var routes=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(Project,ApprovedRoutes(number))));var definition=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(number)));foreach(var route in routes.runs)BaselineRoute(definition,route);}
            // Doc 486 (owner-approved chain refill rule): re-recorded 51-54 routes total 74 commands (was 75).
            Check(baseline.approvedCommands==74&&baseline.routes.Count==12,"All approved51-54 routes must be retained.");modelReport.checks+=baseline.checks;modelReport.approvedPreviousCommands=baseline.approvedCommands;
        }
        public static void RunModel(){
            Directory.CreateDirectory(NativeOutput);modelReport=new ModelReport{unity=Application.unityVersion,definitionSHA256=Hash(Draft(55))};coverage=new Cases{definitionSHA256=modelReport.definitionSHA256};components=new Cases{definitionSHA256=modelReport.definitionSHA256};vaultFacts=new VaultBundle{definitionSHA256=modelReport.definitionSHA256};int code=1;
            try{Check(Application.unityVersion=="2022.3.62f3","Canonical Unity2022 required.");var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(55)));CheckSource(level);foreach(int seed in new[]{67335,167354,267368})Natural(level,seed);RunComponents(level);ApprovedPrevious();ExportItemOwnership(level,coverage.cases.Concat(components.cases));modelReport.status="PASS_LEVEL55_MODEL_VAULT_AND_REVEALED_TURTLES";code=0;Debug.Log(modelReport.status+" checks="+modelReport.checks);}
            catch(Exception e){modelReport.status="FAIL_LEVEL55_MODEL_VAULT_AND_REVEALED_TURTLES";modelReport.error=e.ToString();Debug.LogException(e);}
            vaultFacts.declaredCases=coverage.cases.Concat(components.cases).Select(c=>c.name).ToArray();
            vaultFacts.noHits.AddRange(vaultNoHits);
            foreach(var item in new[]{("Verification.json",JsonUtility.ToJson(modelReport,true)),("Coverage.json",JsonUtility.ToJson(coverage,true)),("ComponentScenarios.json",JsonUtility.ToJson(components,true)),("VaultCoverage.json",JsonUtility.ToJson(vaultFacts,true)),("CurrentReplays.json",JsonUtility.ToJson(new CampaignReplaySet{milestone="Current reviewed Turtle55",scope="Authored55 and its two configured retries; no tools, starters, event powers or extra moves.",runs=coverage.cases.Select(c=>c.route).ToArray()},true))})File.WriteAllText(Path.Combine(NativeOutput,item.Item1),item.Item2);
            EditorApplication.Exit(code);
        }
    }
}
#endif
