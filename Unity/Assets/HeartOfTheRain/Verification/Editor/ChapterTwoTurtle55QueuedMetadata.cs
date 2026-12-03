#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class ChapterTwoTurtle55QueuedMetadata {
        [Serializable] sealed class Binding { public string path,sha256;public long bytes; }
        [Serializable] sealed class Case { public string name;public int seed;public CampaignReplay route;public List<ChapterTwoTurtlePowerItems51Verification.Expectation> itemExpectations; }
        [Serializable] sealed class Cases { public int version,level;public string definitionSHA256;public List<Case> cases; }
        [Serializable] sealed class CommandLedger { public int index;public string before,after,checkpointSHA256; }
        [Serializable] sealed class RouteLedger { public int seed;public List<CommandLedger> actions; }
        [Serializable] sealed class ModelLedger { public List<RouteLedger> routes; }
        [Serializable] sealed class Record {
            public string fixture,rollSourceId,triggerSourceId,parentSourceId,clockConvention="whole_turn",rawTurnSHA256,beforeCheckpointSHA256,afterCheckpointSHA256;
            public int seed,actionIndex,actorId,itemId,itemKind,itemX,itemY,rollRawStepIndex,powerRawStepIndex,parentRawStepIndex,phaseIndex,parentPhaseIndex;
            public int originalPriorTriggerOriginId,priorTriggerOriginId;
            public float originalPriorTriggerTime,priorTriggerTime,parentPlanHitLocalTime,phasePrefix,parentPhasePrefix,parentTrackStart,powerTrackStart,rollTrackStart,crossingGlobal,sourceLeadIn,sourceHoldAt,sourceHoldFor;
            public bool originalQueuedSourceRetained,parentPlanHitMatches,compiledMetadataRetained,startupPrecedesCrossing,checkpointRngPreserved,rawTurnUnchangedByCompilation;
        }
        [Serializable] sealed class Packet {
            public int version=1,level=55,checks,replayedActions,checkpointRestorations;
            public string status="RUNNING",error="",unity,sourceManifestSHA256,definitionSHA256,coverageSHA256,currentReplaysSHA256,itemOwnershipCoverageSHA256,nativeReceiptSHA256;
            public string scope="Additive QA metadata for exactly two already-queued Level55 items. Actual canonical Unity replay proves the original parent-plan hit, retained raw and compiled trigger identity/time, earlier startup, and checkpoint/RNG preservation. Only priorTriggerOriginId/priorTriggerTime may be overlaid into the matching derived Android expectations. Frozen native packets and production are unchanged; no GPU, Android-player or owner-approval claim.";
            public List<Record> records=new List<Record>();public List<Binding> inputs=new List<Binding>();
        }
        [Serializable] sealed class Summary {public string status,error,packetSHA256,sourceManifestSHA256,scope;public int checks,records,replayedActions,checkpointRestorations;}
        sealed class Track {public BoardStep step;public float start,lead,holdAt,holdFor,windup;}
        sealed class Owner {public Track track;public int phase;public float prefix;}
        static Packet report;
        static string Project=>Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
        static string Native=>Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level55Review/Native");
        static string Output=>Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level55Review/QueuedMetadataSupplement");
        static string Sha(byte[] bytes){using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
        static string Hash(string path)=>Sha(File.ReadAllBytes(path));
        static string TextHash(string text)=>Sha(Encoding.UTF8.GetBytes(text));
        static void Need(bool value,string why){report.checks++;if(!value)throw new InvalidOperationException(why);}
        static void Bind(string path){report.inputs.Add(new Binding{path=path.Substring(Project.Length+1).Replace('\\','/'),sha256=Hash(path),bytes=new FileInfo(path).Length});}
        static IEnumerable<Track> Tracks(BoardStep step,float start=0,float lead=0,float holdAt=0,float holdFor=0,float windup=0) {
            yield return new Track{step=step,start=start,lead=lead,holdAt=holdAt,holdFor=holdFor,windup=windup};
            foreach(var child in step.playbackTracks??new List<PlaybackTrack>())foreach(var track in Tracks(child.step,start+BoardPlayback.ClockTime(child.start,lead,holdAt,holdFor),child.leadIn,child.holdAt,child.holdFor,child.windup))yield return track;
        }
        static Owner Own(IList<BoardStep> queue,BoardStep source) {
            var owners=new List<Owner>();float prefix=0;
            for(int i=0;i<queue.Count;i++){foreach(var track in Tracks(queue[i]).Where(t=>ReferenceEquals(t.step,source)))owners.Add(new Owner{track=track,phase=i,prefix=prefix});prefix+=queue[i].duration;}
            Need(owners.Count==1,"Queued source needs its unique actual compiled raw-step owner.");return owners.Single();
        }
        static void Qualify(Case fixture,ChapterTwoTurtlePowerItems51Verification.Expectation expected,int action,TurnResult turn,List<BoardStep> queue,string rawHash,string beforeCheckpoint,string afterCheckpoint) {
            Need(expected.alreadyQueued&&expected.priorTriggerOriginId==0&&expected.priorTriggerTime==0,"Supplement must repair only the two frozen queued metadata defaults.");
            var sources=turn.steps.Where(s=>s.kind=="power"&&s.powerActivationId==expected.triggerSourceId&&s.powerSourceSnapshot?.id==expected.itemId).ToArray();
            Need(sources.Length==1,"Queued item must have one exact original detached source.");var source=sources.Single();int powerIndex=turn.steps.IndexOf(source);
            var rolls=turn.steps.Where(s=>s.turtleRoll?.actorId==expected.actorId&&s.turtleRoll.sourceId==expected.rollSourceId).ToArray();Need(rolls.Length==1,"Queued item must retain its exact actor/full roll source.");var roll=rolls.Single();int rollIndex=turn.steps.IndexOf(roll);
            var contacts=roll.turtlePowerContacts.Where(c=>c.itemId==expected.itemId&&c.actorId==expected.actorId).ToArray();Need(contacts.Length==1,"Queued item must have exactly one traversal contact.");var contact=contacts.Single();
            Need(contact.alreadyQueued&&contact.powerActivationId==expected.triggerSourceId&&contact.rollSourceId==expected.rollSourceId&&contact.power==expected.itemKind&&contact.x==expected.itemX&&contact.y==expected.itemY&&Math.Abs(contact.time-expected.contactLocalTime)<.0002f,"Queued contact differs from the frozen native expectation.");
            Need(source.triggerOriginId>0&&source.triggerTime>0&&source.turtlePowerTrigger!=null&&source.turtlePowerTrigger.alreadyQueued&&source.turtlePowerTrigger.itemId==expected.itemId&&source.turtlePowerTrigger.actorId==expected.actorId&&source.turtlePowerTrigger.rollSourceId==expected.rollSourceId&&source.turtlePowerTrigger.powerActivationId==expected.triggerSourceId,"Original queued trigger was lost during Turtle ownership transfer.");
            Need(source.powerPlan!=null&&source.powerPlan.kind==expected.itemKind&&source.powerSourceSnapshot.family=="power"&&source.powerSourceSnapshot.power==expected.itemKind&&source.powerSourceSnapshot.x==expected.itemX&&source.powerSourceSnapshot.y==expected.itemY,"Detached queued source lost its original item kind/cell.");
            var parents=turn.steps.Take(rollIndex).Where(s=>s.kind=="power"&&s.removed.Any(r=>r.cause=="source"&&r.piece.id==source.triggerOriginId)).ToArray();Need(parents.Length==1,"Queued trigger must come from one actual earlier power source, before Turtle traversal.");var parent=parents.Single();int parentIndex=turn.steps.IndexOf(parent);
            var hits=parent.powerPlan.tiles.Where(t=>t.x==expected.itemX&&t.y==expected.itemY&&Math.Abs(t.hit-source.triggerTime)<.0002f).ToArray();Need(hits.Length==1,"Original trigger time must equal the preceding immutable parent plan's exact item-cell hit.");
            var parentItem=parent.before.pieces.SingleOrDefault(p=>p.id==expected.itemId);Need(parentItem!=null&&parentItem.family=="power"&&parentItem.power==expected.itemKind&&parentItem.x==expected.itemX&&parentItem.y==expected.itemY,"Earlier parent plan must genuinely encounter that same power item.");
            Need(parentIndex<rollIndex&&rollIndex<powerIndex&&source.removed.All(r=>r.piece.id!=expected.itemId)&&turn.steps.SelectMany(s=>s.removed).Count(r=>r.piece.id==expected.itemId&&r.cause=="turtle_power")==1,"Queued item must retire once at traversal and fire once later in raw resolution.");
            var powerOwner=Own(queue,source);var rollOwner=Own(queue,roll);var parentOwner=Own(queue,parent);
            float powerStart=powerOwner.prefix+powerOwner.track.start,rollStart=rollOwner.prefix+rollOwner.track.start,crossing=rollStart+contact.time;
            float priorStart=parentOwner.prefix+parentOwner.track.start+BoardPlayback.ClockTime(source.triggerTime-parent.triggerTime,parentOwner.track.lead,parentOwner.track.holdAt,parentOwner.track.holdFor,parentOwner.track.windup)/* Doc 486: a combo parent (e.g. Orb+Rocket) maps through its compressed wind-up, as TrackTime does */;
            Need(powerOwner.track.step.triggerOriginId==source.triggerOriginId&&powerOwner.track.step.triggerTime==source.triggerTime,"Compiled leaf must retain the original raw queued trigger origin/time.");
            Need(Math.Abs(powerStart-expected.powerTrackStart)<.0002f&&Math.Abs(rollStart-expected.rollTrackStart)<.0002f&&Math.Abs(powerOwner.track.lead-expected.sourceLeadIn)<.0002f&&Math.Abs(powerOwner.track.holdAt-expected.sourceHoldAt)<.0002f&&Math.Abs(powerOwner.track.holdFor-expected.sourceHoldFor)<.0002f,"Frozen qualified whole-turn startup/roll/lead/hold clocks changed.");
            Need(Math.Abs(powerStart-priorStart)<.0002f&&powerStart<crossing-.0002f,"Queued activation must retain its original parent-mapped startup before shell crossing.");
            var motion=roll.motion.Single(m=>m.id==expected.actorId);float physical=roll.turtleRoll.rollStart+Math.Abs(expected.itemX-roll.turtleRoll.fromX)*motion.seconds/Math.Abs(roll.turtleRoll.toX-roll.turtleRoll.fromX);
            Need(Math.Abs(physical-contact.time)<.0002f,"Existing queued traversal must still retire at the physical constant-speed shell crossing.");
            report.records.Add(new Record{fixture=fixture.name,seed=fixture.seed,actionIndex=action,actorId=expected.actorId,itemId=expected.itemId,itemKind=expected.itemKind,itemX=expected.itemX,itemY=expected.itemY,rollSourceId=expected.rollSourceId,triggerSourceId=expected.triggerSourceId,
                rollRawStepIndex=rollIndex,powerRawStepIndex=powerIndex,parentRawStepIndex=parentIndex,parentSourceId=parent.powerActivationId,originalPriorTriggerOriginId=expected.priorTriggerOriginId,originalPriorTriggerTime=expected.priorTriggerTime,priorTriggerOriginId=source.triggerOriginId,priorTriggerTime=source.triggerTime,parentPlanHitLocalTime=hits.Single().hit,
                phaseIndex=powerOwner.phase,phasePrefix=powerOwner.prefix,parentPhaseIndex=parentOwner.phase,parentPhasePrefix=parentOwner.prefix,parentTrackStart=parentOwner.prefix+parentOwner.track.start,powerTrackStart=powerStart,rollTrackStart=rollStart,crossingGlobal=crossing,sourceLeadIn=powerOwner.track.lead,sourceHoldAt=powerOwner.track.holdAt,sourceHoldFor=powerOwner.track.holdFor,
                rawTurnSHA256=rawHash,beforeCheckpointSHA256=TextHash(beforeCheckpoint),afterCheckpointSHA256=TextHash(afterCheckpoint),originalQueuedSourceRetained=true,parentPlanHitMatches=true,compiledMetadataRetained=true,startupPrecedesCrossing=true,checkpointRngPreserved=true,rawTurnUnchangedByCompilation=true});
        }
        public static void Run() {
            Directory.CreateDirectory(Output);report=new Packet{unity=Application.unityVersion};int exit=1;
            try {
                Need(Application.unityVersion=="2022.3.62f3","Canonical Unity2022 is required for this native supplement.");
                string manifest=Path.Combine(Project,"Verification/Campaign/Chapter2Draft/Level055DeviceReview/SourceManifest.json"),definition=Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L055.json"),coverage=Path.Combine(Native,"Coverage.json"),replays=Path.Combine(Native,"CurrentReplays.json"),ownership=Path.Combine(Native,"ItemOwnershipCoverage.json"),receipt=Path.Combine(Native,"NativeReceipt.json");
                report.sourceManifestSHA256=Hash(manifest);report.definitionSHA256=Hash(definition);report.coverageSHA256=Hash(coverage);report.currentReplaysSHA256=Hash(replays);report.itemOwnershipCoverageSHA256=Hash(ownership);report.nativeReceiptSHA256=Hash(receipt);
                Need(report.sourceManifestSHA256=="9277c9af5b8ce31fb76b2c37ca8e2b67f97d7735723885c25cf471db486f3993","Frozen production93 source epoch changed.");
                foreach(string path in new[]{manifest,definition,coverage,replays,ownership,receipt,Path.Combine(Native,"Verification.json")})Bind(path);
                var packet=JsonUtility.FromJson<Cases>(File.ReadAllText(coverage));var fixture=packet.cases.Single(c=>c.name=="Natural_267368")/* Doc 486: re-recorded routes; was Natural_167354 */;var queued=fixture.itemExpectations.Where(e=>e.alreadyQueued).ToArray();
                Need(packet.version==1&&packet.level==55&&packet.definitionSHA256==report.definitionSHA256&&queued.Length==2&&queued.Select(e=>e.itemId).OrderBy(x=>x).SequenceEqual(new[]{238,408})/* Doc 486: was {294,542} */,"Supplement must cover exactly the two frozen native queued item identities.");
                var route=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(replays)).runs.Single(r=>r.seed==fixture.seed);Need(JsonUtility.ToJson(route)==JsonUtility.ToJson(fixture.route),"Queued case route differs from the unchanged published replay.");
                var expectedLedger=JsonUtility.FromJson<ModelLedger>(File.ReadAllText(Path.Combine(Native,"Verification.json"))).routes.Single(r=>r.seed==fixture.seed);var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(definition));var board=new BoardModel(level,(uint)fixture.seed);
                for(int action=0;action<route.actions.Length;action++) {
                    string before=JsonUtility.ToJson(board.Checkpoint());board=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(before));report.checkpointRestorations++;Need(JsonUtility.ToJson(board.Checkpoint())==before,"Checkpoint/RNG restoration changed.");Need(CampaignReplayRules.Fingerprint(board)==route.actions[action].before,"Actual replay opening differs from frozen action.");
                    Need(CampaignReplayRules.Apply(board,route.actions[action],out var turn,out string error),error);board.Validate();report.replayedActions++;
                    string raw=JsonUtility.ToJson(turn,true),after=JsonUtility.ToJson(board.Checkpoint());string rawPath=Path.Combine(Native,"RawTurns",fixture.name+"_A"+action+".json");Bind(rawPath);
                    Need(TextHash(raw)==Hash(rawPath),"Actual source turn differs from the immutable native raw packet.");Need(CampaignReplayRules.Fingerprint(board)==route.actions[action].after&&TextHash(after)==expectedLedger.actions.Single(a=>a.index==action).checkpointSHA256,"Replay terminal state/IDs/RNG differs from the original passed ledger.");
                    var queue=BoardPlayback.Build(turn.steps,level);Need(queue.Count>0&&JsonUtility.ToJson(board.Checkpoint())==after&&JsonUtility.ToJson(turn,true)==raw,"Compilation changed the raw model turn, checkpoint or RNG.");
                    foreach(var expected in queued.Where(e=>e.actionIndex==action)){Qualify(fixture,expected,action,turn,queue,TextHash(raw),before,after);File.WriteAllText(Path.Combine(Output,fixture.name+"_A"+action+"_ReplayedRaw.json"),raw);}
                }
                Need(board.Status==route.expectedStatus&&board.Status=="Won"&&report.records.Count==2&&report.replayedActions==8,"Exact queued route and both source contracts must finish.");
                foreach(var input in report.inputs)Need(Hash(Path.Combine(Project,input.path))==input.sha256,"A frozen input was changed by the supplement.");
                report.status="PASS_LEVEL55_QUEUED_ITEM_METADATA_SUPPLEMENT";exit=0;
            } catch(Exception error){report.status="FAIL_LEVEL55_QUEUED_ITEM_METADATA_SUPPLEMENT";report.error=error.ToString();Debug.LogException(error);}
            string output=Path.Combine(Output,"QueuedMetadata.json");File.WriteAllText(output,JsonUtility.ToJson(report,true));File.WriteAllText(Path.Combine(Output,"Verification.json"),JsonUtility.ToJson(new Summary{status=report.status,error=report.error,packetSHA256=Hash(output),sourceManifestSHA256=report.sourceManifestSHA256,scope=report.scope,checks=report.checks,records=report.records.Count,replayedActions=report.replayedActions,checkpointRestorations=report.checkpointRestorations},true));Debug.Log(report.status+" checks="+report.checks);EditorApplication.Exit(exit);
        }
    }
}
#endif
