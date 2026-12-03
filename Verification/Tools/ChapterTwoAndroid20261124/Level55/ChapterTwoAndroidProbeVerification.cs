#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using HeartOfTheRain.App.Profile;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class ChapterTwoAndroidProbeVerification {
        [Serializable] sealed class Report {
            public string status="RUNNING",error="",revision=ChapterTwoAndroidProbe.Revision;
            public string scope="Compiled exact55 model/protocol/source/clock/checkpoint and negative controls only. No GPU, Android player or owner-approval claim.";
            public int checks,routes,actions,fixtures,fixtureActions,expectations,powerItemExpectations,itemOwnershipExpectations,itemCreationFacts,powerWorldMotionLegs,itemLifecycleNegativeCases,eggWitnesses,motionWitnesses,vaultFacts,reveals,vaultNoHits,vaultWindows,vaultBeforeRequired,vaultAfterRequired,vaultNegativeCases,refillBirths,refillNegativeCases,siblingSafetyExecutions,siblingNegativeCases,createdSourceNegativeCases,createdSourceExpectations;
            public List<ChapterTwoAndroidProbe.SpawnColumnAudit> spawnColumns=new List<ChapterTwoAndroidProbe.SpawnColumnAudit>();
        }
        public static void ValidateInputs(GameplayUIAssets ui,TextAsset authored,TextAsset retries,TextAsset fixtures) {
            var report=new Report();
            void Persist(){string path=Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_ANDROID_OUTPUT");if(!string.IsNullOrEmpty(path)){Directory.CreateDirectory(path);File.WriteAllText(Path.Combine(path,"ProbePreflight.json"),JsonUtility.ToJson(report,true));}}
            void Check(bool good,string why){report.checks++;if(!good)throw new InvalidOperationException(why);}
            try {
                Check(ChapterTwoAndroidProbe.VaultQualificationReady,"Final native55 vault/item lineage/render packet integration is pending; this scaffold cannot package.");
                Check(ui&&ui.boards&&ui.boards.levels.Length>=55&&authored&&retries&&fixtures,"Native55 inputs missing.");
                foreach(string verb in new[]{"run55","restart55","status55","capture55"})Check(ChapterTwoAndroidProbe.ValidCommand(new ChapterTwoAndroidProbe.Command{id="a1",command=verb}),"Allowed55 command rejected.");
                foreach(string verb in new[]{"run54","run56","restart54","status56","run",""})Check(!ChapterTwoAndroidProbe.ValidCommand(new ChapterTwoAndroidProbe.Command{id="a1",command=verb}),"Out-of-scope command accepted.");
                foreach(string id in new[]{"","../55","a b","a/55",new string('x',65)})Check(!ChapterTwoAndroidProbe.ValidCommand(new ChapterTwoAndroidProbe.Command{id=id,command="run55"}),"Unsafe command identifier accepted.");
                const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
                foreach(string field in new[]{"inventory","bank","view","root","current","queue","presentation","safeVisual"})Check(typeof(GameplayScreen).GetField(field,flags)!=null,"Missing actual scene field: "+field);
                foreach(string field in new[]{"moves","goalFamilies","goalCounters"})Check(typeof(GameplayHUD).GetField(field,flags)!=null,"Missing actual HUD field: "+field);
                Check(typeof(GameplayHUD).GetProperty("SafeLocks416")!=null&&typeof(SafeLockHUD416).GetField("count",flags)!=null&&typeof(SafeLockHUD416).GetField("icon",flags)!=null,"Actual SafeLockHUD416 counter/icon API is missing.");
                var level=RegularTiles402.Upgrade(JsonUtility.FromJson<LevelData>(ui.boards.levels[54].text));
                Check(level.globalLevel==55&&level.id=="C02_L055"&&level.turtleRollVersion==1&&level.columns==9&&level.rows==10&&level.activeCells.Length==90&&level.movesProposal==21,"Current55 source scope changed.");
                var routes=JsonUtility.FromJson<CampaignReplaySet>(retries.text).runs;
                Check(routes.Length==3&&routes.All(r=>r.level==55&&r.expectedStatus=="Won")&&routes.Select(r=>r.seed).OrderBy(x=>x).SequenceEqual(new[]{level.tileSeed}.Concat(level.retryOpeningSeeds).OrderBy(x=>x)),"Exactly authored plus both current retry routes are required.");
                var first=JsonUtility.FromJson<CampaignReplaySet>(authored.text).runs.Single(r=>r.seed==level.tileSeed&&r.level==55);
                Check(JsonUtility.ToJson(first)==JsonUtility.ToJson(routes.Single(r=>r.seed==first.seed)),"Authored route differs from qualified retry bundle.");
                var coverage=JsonUtility.FromJson<ChapterTwoAndroidProbe.TurtleFixtureSet>(fixtures.text);
                Check(coverage!=null&&coverage.version==1&&coverage.level==55&&coverage.definitionSHA256==ProfileJson.Hash(ui.boards.levels[54].text)&&coverage.vaultCoverageDeclared&&coverage.vaultContacts!=null&&coverage.vaultReveals!=null,"Exact current vault/source fixture packet is required.");
                Check(coverage.cases!=null&&coverage.cases.Length>0&&coverage.cases.Select(c=>c.name).Distinct().Count()==coverage.cases.Length,"Unique native cases are required.");
                Check(coverage.vaultNoHits!=null&&coverage.vaultRenderWindows!=null&&coverage.cases.All(c=>c.itemExpectations!=null&&c.itemOwnershipExpectations!=null&&c.eggExpectations!=null&&c.motionExpectations!=null),"Every typed native channel needs an explicit declaration, including empty arrays.");
                bool refillNegatives=false,siblingNegatives=false,createdNegatives=false,vaultChainNegative=false,vaultRevealNegative=false,vaultNoHitNegative=false,vaultWindowNegative=false;
                var itemNegativeOrigins=new HashSet<string>();
                void Reject(Action test,string why){bool rejected=false;try{test();}catch(InvalidOperationException){rejected=true;}Check(rejected,why);}
                void Strict(bool good,string why){if(!good)throw new InvalidOperationException(why);}
                void Run(string name,LevelData definition,CampaignReplay route,bool component,string checkpoint) {
                    var board=string.IsNullOrEmpty(checkpoint)?new BoardModel(definition,(uint)route.seed):BoardModel.FromCheckpoint(definition,JsonUtility.FromJson<BoardCheckpoint>(checkpoint));
                    var native=coverage.cases.Single(c=>c.name==name);var creationLedger=new HashSet<string>();
                    string CreationKey(ChapterTwoAndroidProbe.ItemOwnershipExpected o)=>o.itemId+"/"+o.promotionActionIndex+"/"+o.promotionRawStepIndex+"/"+o.promotionCreatedIndex;
                    Check(native.itemOwnershipExpectations.Length==native.itemExpectations.Length&&native.itemOwnershipExpectations.All(o=>o.fixture==name&&o.seed==route.seed&&native.itemExpectations.Count(e=>e.itemId==o.itemId&&e.actorId==o.actorId&&e.actionIndex==o.actionIndex)==1),"Every consumed item needs exactly one same-case lineage declaration.");
                    for(int action=0;action<route.actions.Length;action++) {
                        string serialized=JsonUtility.ToJson(board.Checkpoint());var restored=BoardModel.FromCheckpoint(definition,JsonUtility.FromJson<BoardCheckpoint>(serialized));
                        Check(serialized==JsonUtility.ToJson(restored.Checkpoint()),"Checkpoint state/IDs/RNG changed.");board=restored;
                        Check(CampaignReplayRules.Fingerprint(board)==route.actions[action].before,"Current action opening differs from native.");
                        Check(CampaignReplayRules.Apply(board,route.actions[action],out var turn,out string error),error);
                        Check(CampaignReplayRules.Fingerprint(board)==route.actions[action].after,"Current action terminal fingerprint differs.");
                        var queue=BoardPlayback.Build(turn.steps,definition);Check(queue.Count>0,"Compiled action queue is empty.");
                        var expected=(native.expectations??Array.Empty<ChapterTwoAndroidProbe.TurtleExpectation>()).Where(e=>e.actionIndex==action).ToArray();
                        Check(turn.steps.Count(s=>s.turtleRoll!=null&&s.turtleRoll.actorId>0)==expected.Length,"Native actor/source activation count differs.");
                        foreach(var e in expected){
                            ChapterTwoAndroidProbe.ValidateTurtleCompiled(queue,e,Check,definition);report.expectations++;
                            if(e.sourceActorScope=="same_match_vault_created") {
                                report.createdSourceExpectations++;
                                if(!createdNegatives){var source=turn.steps.Single(s=>s.kind==e.sourceKind&&s.obstacleContacts.Any(c=>ChapterTwoAndroidProbe.TurtleSourceContactMatches(s,c,e)));report.createdSourceNegativeCases+=ChapterTwoAndroidProbe.ValidateCreatedSourceNegativeCases(definition,source,e,Check);createdNegatives=true;}
                            }
                        }
                        var siblings=ChapterTwoAndroidProbe.ValidateSiblingSafety(turn,expected,Check,definition);report.siblingSafetyExecutions+=siblings.Count;
                        if(!siblingNegatives&&siblings.Count>0){report.siblingNegativeCases+=ChapterTwoAndroidProbe.ValidateSiblingNegativeCases(turn,expected,siblings[0],Check,definition);siblingNegatives=true;}
                        var actualVault=ChapterTwoAndroidProbe.ValidateVaultRaw(definition,turn,Check);
                        var credits=coverage.vaultContacts.Where(e=>e.fixture==name&&e.seed==route.seed&&e.actionIndex==action).ToArray();
                        Check(actualVault.Count==credits.Length,"Vault raw credit count differs, including explicit zero.");
                        foreach(var e in credits) {
                            Check(actualVault.Count(a=>a.rawStepIndex==e.rawStepIndex&&a.rawDamageIndex==e.rawDamageIndex&&a.rootId==e.rootId&&a.x==e.x&&a.y==e.y&&a.beforeHP==e.beforeHP&&a.afterHP==e.afterHP&&a.beforeColor==e.beforeColor&&a.afterColor==e.afterColor&&a.activation==e.activation&&a.sourceKind==e.sourceKind&&a.opened==e.opened&&a.phaseChanged==e.phaseChanged&&Math.Abs(a.localTime-e.localTime)<.0002f)==1,"Ordered raw vault fact differs.");
                            ChapterTwoAndroidProbe.ValidateVaultCompiled(queue,e,Check);report.vaultFacts++;
                        }
                        if(!vaultChainNegative&&credits.Length>0){var bad=JsonUtility.FromJson<TurnResult>(JsonUtility.ToJson(turn));bad.steps[credits[0].rawStepIndex].damage[credits[0].rawDamageIndex].afterHP++;Reject(()=>ChapterTwoAndroidProbe.ValidateVaultRaw(definition,bad,Strict),"Forged quota credit passed the shared-root ordered chain.");report.vaultNegativeCases++;vaultChainNegative=true;}
                        var reveals=coverage.vaultReveals.Where(e=>e.fixture==name&&e.seed==route.seed&&e.actionIndex==action).ToArray();
                        Check(reveals.Length==actualVault.Count(a=>a.opened),"Every raw final unlock needs one exact payload declaration.");
                        foreach(var e in reveals){ChapterTwoAndroidProbe.ValidateVaultRevealRaw(definition,turn,e,Check);ChapterTwoAndroidProbe.ValidateVaultRevealCompiled(queue,e,credits.Single(c=>c.opened&&c.rootId==e.rootId&&c.rawStepIndex==e.rawStepIndex),Check);report.reveals++;}
                        if(!vaultRevealNegative&&reveals.Length>0){var bad=JsonUtility.FromJson<TurnResult>(JsonUtility.ToJson(turn));var e=reveals[0];var raw=bad.steps[e.rawStepIndex];raw.removed.Add(raw.removed.Single(r=>r.piece.id==e.rootId&&r.cause=="safe_open"));Reject(()=>ChapterTwoAndroidProbe.ValidateVaultRevealRaw(definition,bad,e,Strict),"Duplicate Safe retirement passed reveal qualification.");report.vaultNegativeCases++;vaultRevealNegative=true;}
                        foreach(var e in coverage.vaultNoHits.Where(e=>e.fixture==name&&e.seed==route.seed&&e.actionIndex==action)) {
                            ChapterTwoAndroidProbe.ValidateVaultNoHitRaw(definition,turn,e,Check);ChapterTwoAndroidProbe.ValidateVaultNoHitCompiled(queue,e,Check);report.vaultNoHits++;
                            if(!vaultNoHitNegative){var bad=JsonUtility.FromJson<TurnResult>(JsonUtility.ToJson(turn));bad.steps[e.rawStepIndex].after.pieces.First(p=>p.family=="referencevault"&&p.ownerId==e.rootId).hp--;Reject(()=>ChapterTwoAndroidProbe.ValidateVaultNoHitRaw(definition,bad,e,Strict),"Wrong-color damage to one shared member passed no-hit qualification.");report.vaultNegativeCases++;vaultNoHitNegative=true;}
                        }
                        foreach(var w in coverage.vaultRenderWindows.Where(w=>w.fixture==name&&w.seed==route.seed&&w.actionIndex==action)) {
                            ChapterTwoAndroidProbe.ValidateVaultWindowRaw(turn,w,coverage.vaultContacts,coverage.vaultNoHits,Check);ChapterTwoAndroidProbe.ValidateVaultWindowCompiled(queue,w,coverage.vaultContacts,coverage.vaultNoHits,Check);report.vaultWindows++;if(w.requiredBefore)report.vaultBeforeRequired++;if(w.requiredAfter)report.vaultAfterRequired++;
                            if(!vaultWindowNegative&&w.afterObservationIdle){var bad=JsonUtility.FromJson<ChapterTwoAndroidProbe.VaultWindowExpected>(JsonUtility.ToJson(w));bad.afterClockAnchorPrefix=bad.afterObservationPhasePrefix+.5f;Reject(()=>ChapterTwoAndroidProbe.ValidateVaultWindowCompiled(queue,bad,coverage.vaultContacts,coverage.vaultNoHits,Strict),"Forged idle queue-end clock passed its exact last-phase anchor.");report.vaultNegativeCases++;vaultWindowNegative=true;}
                        }
                        foreach(var e in (native.eggExpectations??Array.Empty<ChapterTwoAndroidProbe.EggExpectation>()).Where(e=>e.actionIndex==action)){ChapterTwoAndroidProbe.ValidateEggRaw(turn,e,Check);ChapterTwoAndroidProbe.ValidateEggCompiled(queue,e,Check);report.eggWitnesses++;}
                        foreach(var e in (native.motionExpectations??Array.Empty<ChapterTwoAndroidProbe.EggExpectation>()).Where(e=>e.actionIndex==action)){ChapterTwoAndroidProbe.ValidateEggRaw(turn,e,Check);ChapterTwoAndroidProbe.ValidateEggCompiled(queue,e,Check);report.motionWitnesses++;}
                        foreach(var o in native.itemOwnershipExpectations.Where(o=>o.promotionActionIndex==action)) {
                            var raw=ChapterTwoAndroidProbe.ValidateItemCreationRaw(turn,o,Check);ChapterTwoAndroidProbe.ValidateItemCreationCompiled(queue,o,raw.kind,Check);Check(creationLedger.Add(CreationKey(o)),"One item promotion was declared twice.");report.itemCreationFacts++;
                        }
                        foreach(var e in native.itemExpectations.Where(e=>e.actionIndex==action)) {
                            ChapterTwoAndroidProbe.ValidatePowerItemRaw(turn,e,Check);var o=native.itemOwnershipExpectations.Single(o=>o.itemId==e.itemId&&o.actorId==e.actorId&&o.actionIndex==action);var trigger=expected.Single(t=>t.actorId==e.actorId&&t.sourceId==e.rollSourceId);
                            Check(o.promotionActionIndex<0||o.promotionActionIndex<=action&&creationLedger.Contains(CreationKey(o)),"A prior/current item promotion cannot be borrowed from an unexecuted or different action.");
                            var life=ChapterTwoAndroidProbe.ValidatePowerItemLifecycleRaw(turn,e,trigger,Check,o);ChapterTwoAndroidProbe.ValidatePowerItemLifecycleCompiled(queue,e,trigger,life,Check);report.powerItemExpectations++;report.itemOwnershipExpectations++;report.powerWorldMotionLegs+=o.worldLegs.Length;
                            if(itemNegativeOrigins.Add(o.originMode)){report.itemLifecycleNegativeCases+=ChapterTwoAndroidProbe.ValidatePowerItemLifecycleNegativeCases(turn,e,trigger,life,Check);var bad=JsonUtility.FromJson<ChapterTwoAndroidProbe.ItemOwnershipExpected>(JsonUtility.ToJson(o));bad.preHandoffStaticPhasePrefix+=.5f;var invalid=ChapterTwoAndroidProbe.ValidatePowerItemLifecycleRaw(turn,e,trigger,Check,bad);Reject(()=>ChapterTwoAndroidProbe.ValidatePowerItemLifecycleCompiled(queue,e,trigger,invalid,Strict),"Forged native world-body phase clock passed ownership qualification.");report.itemLifecycleNegativeCases++;}
                        }
                        report.refillBirths+=ChapterTwoAndroidProbe.ValidateRefillBirths(definition,turn,Check,report.spawnColumns);
                        var birthOwner=turn.steps.FindIndex(s=>s.motion.Any(m=>m.spawned));
                        if(!refillNegatives&&birthOwner>=0) {
                            int motionIndex=turn.steps[birthOwner].motion.FindIndex(m=>m.spawned);
                            foreach(int invalid in new[]{0,1,2,3,4}) {
                                var bad=JsonUtility.FromJson<TurnResult>(JsonUtility.ToJson(turn));var source=bad.steps[birthOwner];var m=source.motion[motionIndex];int top=definition.activeCells.Where(c=>c.x==m.fromX).Max(c=>c.y);
                                if(invalid==0)m.fromY=top;
                                if(invalid==1)m.fromX=(m.fromX+1)%definition.columns;
                                if(invalid==2)m.toY=-1;
                                if(invalid==3)source.before.pieces=source.before.pieces.Concat(new[]{new Piece{id=900001,x=(int)m.fromX,y=(int)m.fromY,family="gem",color=1}}).ToArray();
                                if(invalid==4){var held=new Piece{id=900002,x=(int)m.toX,y=top,family="gem",color=1};source.before.pieces=source.before.pieces.Concat(new[]{held}).ToArray();source.after.pieces=source.after.pieces.Concat(new[]{held.Copy()}).ToArray();}
                                bool rejected=false;try{ChapterTwoAndroidProbe.ValidateRefillBirths(definition,bad,(ok,why)=>{if(!ok)throw new InvalidOperationException(why);});}catch(InvalidOperationException){rejected=true;}
                                Check(rejected,"Malformed lower/cross-column/inactive/occupied/held birth passed.");report.refillNegativeCases++;
                            }
                            refillNegatives=true;
                        }
                        bool hidden=board.Pieces.Values.Any(p=>p.family=="referencevault"&&p.IsAnchor);
                        foreach(var goal in board.Goals) {
                            int live=board.Pieces.Values.Where(p=>p.IsAnchor&&BoardModel.GoalFamily(p)==goal.Key).Sum(BoardModel.GoalUnits);
                            int deferred=hidden?(definition.referenceVault?.payload??Array.Empty<ObstacleCell>()).Count(p=>p.family==goal.Key):0;
                            Check(goal.Value==live+deferred,"World plus deferred goal conservation changed.");
                        }
                        if(component)report.fixtureActions++;else report.actions++;
                    }
                    Check(board.Status==route.expectedStatus,"Actual route status differs from qualified expected terminal.");
                    if(!component)Check(board.Goals.Values.All(n=>n==0),"Natural route did not clear all four goals.");
                }
                foreach(var route in routes){Run("Natural_"+route.seed,level,route,false,null);report.routes++;}
                foreach(var c in coverage.cases) {
                    var definition=level;if(c.component){Check(ProfileJson.Hash(c.definitionJson)==c.definitionSHA256,"Component definition hash changed.");definition=RegularTiles402.Upgrade(JsonUtility.FromJson<LevelData>(c.definitionJson));}
                    Check(definition.globalLevel==55&&definition.id=="C02_L055"&&definition.turtleRollVersion==1,"Component escaped55 scope.");
                    if(!string.IsNullOrEmpty(c.initialCheckpointJson))Check(ProfileJson.Hash(c.initialCheckpointJson)==c.initialCheckpointSHA256,"Component initial checkpoint hash changed.");
                    Run(c.name,definition,c.route,true,c.initialCheckpointJson);report.fixtures++;
                }
                var mainNames=new HashSet<string>(routes.Select(r=>"Natural_"+r.seed));
                int Expected(Func<ChapterTwoAndroidProbe.TurtleFixture,int> count)=>coverage.cases.Sum(count)+coverage.cases.Where(c=>mainNames.Contains(c.name)).Sum(count);
                int ExpectedFacts(Func<ChapterTwoAndroidProbe.VaultContactExpectation,bool> predicate)=>coverage.vaultContacts.Count(predicate)+coverage.vaultContacts.Count(c=>mainNames.Contains(c.fixture)&&predicate(c));
                int expectedReveals=coverage.vaultReveals.Length+coverage.vaultReveals.Count(r=>mainNames.Contains(r.fixture));
                int expectedNoHits=coverage.vaultNoHits.Length+coverage.vaultNoHits.Count(r=>mainNames.Contains(r.fixture));
                int expectedWindows=coverage.vaultRenderWindows.Length+coverage.vaultRenderWindows.Count(w=>mainNames.Contains(w.fixture));
                int expectedBefore=coverage.vaultRenderWindows.Count(w=>w.requiredBefore)+coverage.vaultRenderWindows.Count(w=>mainNames.Contains(w.fixture)&&w.requiredBefore);
                int expectedAfter=coverage.vaultRenderWindows.Count(w=>w.requiredAfter)+coverage.vaultRenderWindows.Count(w=>mainNames.Contains(w.fixture)&&w.requiredAfter);
                int expectedCreated=Expected(c=>c.expectations.Count(e=>e.sourceActorScope=="same_match_vault_created"));
                Check(report.routes==3&&report.fixtures==coverage.cases.Length&&report.expectations==Expected(c=>c.expectations.Length)&&report.powerItemExpectations==Expected(c=>c.itemExpectations.Length)&&report.itemOwnershipExpectations==report.powerItemExpectations&&report.itemCreationFacts==Expected(c=>c.itemOwnershipExpectations.Count(o=>o.promotionActionIndex>=0))&&report.powerWorldMotionLegs==Expected(c=>c.itemOwnershipExpectations.Sum(o=>o.worldLegs.Length)),"Complete dynamic actor/item/creation/transport execution totals differ from the actual packet.");
                Check(report.eggWitnesses==Expected(c=>c.eggExpectations.Length)&&report.motionWitnesses==Expected(c=>c.motionExpectations.Length)&&report.vaultFacts==ExpectedFacts(_=>true)&&report.reveals==expectedReveals&&report.vaultNoHits==expectedNoHits&&report.vaultWindows==expectedWindows&&report.vaultBeforeRequired==expectedBefore&&report.vaultAfterRequired==expectedAfter,"Native explicit family/source/window execution totals differ; empty or silent-default channels cannot qualify.");
                Check(report.createdSourceExpectations==expectedCreated&&(expectedCreated==0||report.createdSourceNegativeCases==9)&&report.refillNegativeCases==5&&(report.vaultFacts==0||vaultChainNegative)&&(report.reveals==0||vaultRevealNegative)&&(report.vaultNoHits==0||vaultNoHitNegative)&&(report.vaultWindows==0||vaultWindowNegative),"Every applicable source, quota, no-hit, reveal, clock and refill negative control must execute.");
                report.status="PASS_LEVEL55_PROBE_PREFLIGHT";Persist();
            } catch(Exception error) {report.status="FAIL_LEVEL55_PROBE_PREFLIGHT";report.error=error.ToString();Persist();throw;}
        }
    }
}
#endif
