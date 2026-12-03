#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    // Compiled clone inputs/model checks only. Actual Android frames are tested by the probe.
    public static class ChapterTwoAndroidProbeVerification
    {
        [Serializable] sealed class Report
        {
            public string status="PASS_LEVEL54_PROBE_PREFLIGHT",revision=ChapterTwoAndroidProbe.Revision,error="";
            public string scope="Compiled fixed-scope protocol, newly qualified natural clears and labelled Turtle component contacts. No Android/rendering claim.";
            public int checks,routes,actions,fixtures,fixtureActions,expectations,chronologyExpectations,powerItemExpectations;
            public int refillBirths,refillNegativeCases;
            public int cabinetStrikes,cabinetOpenings,cabinetLightCollections,cabinetRetirements,cabinetBeforeHPStages;
            public int cabinetExpectations,cabinetNoHitExpectations;
            public int motionExpectations;
            public int renderWindowExpectations;
            public int gapBirthExpectations;
            public int cornerExpectations,cornerNegativeCases;
            public int siblingStopExecutions,siblingNegativeCases,declaredSiblingBarriers,stationarySiblingUniqueStops,stationarySiblingExecutions;
            public int authoredPowerItems,earnedPowerItems,powerLifecycleNegativeCases;
            public List<ChapterTwoAndroidProbe.PowerItemLifecycle> powerLifecycles=new List<ChapterTwoAndroidProbe.PowerItemLifecycle>();
            public List<ChapterTwoAndroidProbe.SiblingStopAudit> siblingStops=new List<ChapterTwoAndroidProbe.SiblingStopAudit>();
            public List<ChapterTwoAndroidProbe.SpawnColumnAudit> refillColumns=new List<ChapterTwoAndroidProbe.SpawnColumnAudit>();
        }
        public static void ValidateInputs(GameplayUIAssets ui,TextAsset authored,TextAsset retryRoutes,TextAsset fixtures)
        {
            var report=new Report();
            void Persist(){string folder=Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_ANDROID_OUTPUT");if(!string.IsNullOrEmpty(folder)){Directory.CreateDirectory(folder);File.WriteAllText(Path.Combine(folder,"ProbePreflight.json"),JsonUtility.ToJson(report,true));}}
            void Check(bool good,string detail){report.checks++;if(!good){report.status="FAIL_LEVEL54_PROBE_PREFLIGHT";report.error=detail;Persist();throw new InvalidOperationException(detail);}}
            void CheckCabinets(LevelData level,TurnResult turn) {
                foreach(var stage in ChapterTwoAndroidProbe.ValidateCabinetStages(level,turn,Check)) {
                    report.cabinetStrikes++;report.cabinetBeforeHPStages|=1<<(stage.beforeHP-1);
                    if(stage.beforeHP==5)report.cabinetOpenings++;else report.cabinetLightCollections++;
                    if(stage.afterHP==0)report.cabinetRetirements++;
                }
            }
            Check(ui&&ui.boards&&ui.boards.levels.Length>=54&&authored&&retryRoutes&&fixtures,"Revised Level54 inputs missing.");
            foreach(string command in new[]{"run54","restart54","status54","capture54"})
                Check(ChapterTwoAndroidProbe.ValidCommand(new ChapterTwoAndroidProbe.Command{id="a1",command=command}),"Fixed command rejected.");
            foreach(string command in new[]{"run51","run52","run53","run55","run100","advance","load","run54/../55",""})
                Check(!ChapterTwoAndroidProbe.ValidCommand(new ChapterTwoAndroidProbe.Command{id="a1",command=command}),"Out-of-scope command accepted.");
            foreach(string id in new[]{"","../54","one two","a/54",new string('a',65)})
                Check(!ChapterTwoAndroidProbe.ValidCommand(new ChapterTwoAndroidProbe.Command{id=id,command="run54"}),"Unsafe command identifier accepted.");
            Check(!ChapterTwoAndroidProbe.ValidCommand(null),"Null command accepted.");
            const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
            foreach(string name in new[]{"inventory","bank","view","root","current","queue","presentation","cabinetLightMaterial431"})Check(typeof(GameplayScreen).GetField(name,fields)!=null,"Missing actual GameplayScreen field "+name);
            Check(typeof(BoardStep).GetField("powerActivationId")!=null&&typeof(BoardPresentation).GetField("drawBuffer",fields)!=null,"Actual power identity/live render buffer required for chronology proof.");
            foreach(string name in new[]{"moves","goalFamilies","goalCounters"})Check(typeof(GameplayHUD).GetField(name,fields)!=null,"Missing actual HUD field "+name);
            var definition=RegularTiles402.Upgrade(JsonUtility.FromJson<LevelData>(ui.boards.levels[53].text));
            var first=JsonUtility.FromJson<CampaignReplaySet>(authored.text).runs.Single(r=>r.level==54&&r.seed==definition.tileSeed);
            var retries=JsonUtility.FromJson<CampaignReplaySet>(retryRoutes.text).runs.Where(r=>r.level==54&&r.seed!=first.seed).ToArray();
            Check(first.actions.Length>0&&first.actions.Length<=definition.movesProposal&&retries.Length==2&&retries.Select(r=>r.seed).OrderBy(s=>s).SequenceEqual(definition.retryOpeningSeeds.OrderBy(s=>s)),"Fresh route seeds/budget differ.");
            Check(definition.turtleRollVersion==1&&definition.chapterTwoReferenceVersion==1&&definition.id=="C02_L054","Reviewed Turtle opt-in missing.");
            var coverage=JsonUtility.FromJson<ChapterTwoAndroidProbe.TurtleFixtureSet>(fixtures.text);
            Check(coverage!=null&&coverage.cabinetCoverageDeclared&&coverage.cabinetContacts!=null&&coverage.cabinetContacts.Length>0,"Exact native cabinet coverage is required.");
            Check(coverage.cabinetWindowCoverageDeclared&&coverage.cabinetRenderWindows!=null&&coverage.cabinetRenderWindows.Length>0,"Native aggregate cabinet render windows are required.");
            Check(coverage.cornerCoverageDeclared&&coverage.cornerClearances!=null&&coverage.cornerClearances.Length==4,"Source-bound natural and three controlled corner obligations are required.");
            void CheckWindows(TurnResult turn,LevelData level,string name,int seed,int action) {
                var prepared=BoardPlayback.Build(turn.steps,level);
                var expected=coverage.cases.Single(c=>c.name==name).expectations.Where(e=>e.actionIndex==action).ToArray();
                foreach(var sibling in ChapterTwoAndroidProbe.ValidateSiblingSafety(turn,expected,Check)) {
                    report.siblingStopExecutions++;sibling.fixture=name;sibling.seed=seed;sibling.actionIndex=action;
                    if(sibling.fromX==sibling.toX)report.stationarySiblingExecutions++;
                    if(!report.siblingStops.Any(s=>s.fixture==name&&s.seed==seed&&s.actionIndex==action&&s.rawStepIndex==sibling.rawStepIndex&&s.actorId==sibling.actorId&&s.blockerActorId==sibling.blockerActorId))report.siblingStops.Add(sibling);
                    if(report.siblingNegativeCases==0)report.siblingNegativeCases=ChapterTwoAndroidProbe.ValidateSiblingNegativeCases(turn,expected,sibling,Check);
                }
                foreach(var corner in coverage.cornerClearances.Where(e=>e.fixture==name&&e.seed==seed&&e.actionIndex==action)) {
                    ChapterTwoAndroidProbe.ValidateCornerRaw(turn,corner,Check);
                    ChapterTwoAndroidProbe.ValidateCornerCompiled(prepared,corner,Check);report.cornerExpectations++;
                    if(!corner.component&&report.cornerNegativeCases==0)report.cornerNegativeCases=ChapterTwoAndroidProbe.ValidateCornerNegativeCases(turn,prepared,corner,Check);
                }
                foreach(var window in coverage.cabinetRenderWindows.Where(w=>w.fixture==name&&w.seed==seed&&w.actionIndex==action)) {
                    int[] noHitRemoved=null;
                    if(window.noHit) {
                        var noHit=(coverage.cases.Single(c=>c.name==name).cabinetNoHitExpectations??Array.Empty<ChapterTwoAndroidProbe.CabinetNoHitExpectation>()).Single(e=>e.actionIndex==action&&e.id==window.rootId&&e.rawStepIndex==window.noHitRawStepIndex);
                        ChapterTwoAndroidProbe.ValidateCabinetNoHitRaw(turn,noHit,Check);noHitRemoved=turn.steps[noHit.rawStepIndex].removed.Select(r=>r.piece.id).OrderBy(id=>id).ToArray();
                    }
                    ChapterTwoAndroidProbe.ValidateCabinetWindowInitial(turn,window,coverage.cabinetContacts,Check);
                    ChapterTwoAndroidProbe.ValidateCabinetWindowCompiled(prepared,window,coverage.cabinetContacts,Check,noHitRemoved);report.renderWindowExpectations++;
                }
            }
            bool refillNegativesChecked=false;
            foreach(var route in new[]{first}.Concat(retries)) {
                Check(route.level==54&&route.budget==18&&route.expectedStatus=="Won"&&route.actions.All(a=>a.kind=="swap"||a.kind=="tap"),"Natural route uses another level/tool.");
                var board=new BoardModel(definition,(uint)route.seed);
                int routeAction=0;
                Check(board.Level.columns==8&&board.Level.rows==10&&board.Active.Count==76&&board.Moves==18&&board.Goals["rainlight"]==32&&board.Goals["millcart"]==4&&board.Pieces.Values.Count(p=>p.family=="cabinet"&&p.IsAnchor&&p.hp==5)==8,"Wrong authored opening.");
                foreach(var move in route.actions) {
                    Check(CampaignReplayRules.Apply(board,move,out var turn,out string error),error);
                    CheckCabinets(definition,turn);
                    var cabinetFacts=coverage.cabinetContacts.Where(e=>e.fixture=="Natural_"+route.seed&&e.seed==route.seed&&e.actionIndex==routeAction).ToArray();
                    Check(turn.steps.Sum(s=>s.damage.Count(d=>d.family=="cabinet"))==cabinetFacts.Length,"Main cabinet contacts, including zero, differ from native.");
                    foreach(var e in cabinetFacts){ChapterTwoAndroidProbe.ValidateCabinetRaw(turn,e,Check);ChapterTwoAndroidProbe.ValidateCabinetCompiled(BoardPlayback.Build(turn.steps,definition),e,Check);report.cabinetExpectations++;}
                    CheckWindows(turn,definition,"Natural_"+route.seed,route.seed,routeAction);
                    report.refillBirths+=ChapterTwoAndroidProbe.ValidateRefillBirths(definition,turn,Check,report.refillColumns);
                    if(!refillNegativesChecked&&turn.steps.Any(s=>s.motion.Any(m=>m.spawned))) {
                        foreach(int invalid in new[]{0,1,2,3,4,5}) {
                            var bad=JsonUtility.FromJson<TurnResult>(JsonUtility.ToJson(turn));var birth=bad.steps.SelectMany(s=>s.motion).First(m=>m.spawned);
                            int top=definition.activeCells.Where(c=>c.x==(int)birth.fromX).Max(c=>c.y);
                            if(invalid==0)birth.fromY=top; // An active/held entry is not an off-board birth.
                            if(invalid==1)birth.toX=(birth.fromX+1)%definition.columns; // A fresh birth cannot change columns.
                            if(invalid==2)birth.toY=definition.rows; // A destination above the mask is invalid.
                            var owner=bad.steps.Single(s=>s.motion.Contains(birth));
                            if(invalid==3)owner.before.pieces=owner.before.pieces.Concat(new[]{new Piece{id=900001,x=(int)birth.fromX,y=(int)birth.fromY,family="gem",color=1}}).ToArray();
                            if(invalid==4) {
                                var held=new Piece{id=900002,x=(int)birth.toX,y=top,family="gem",color=1};
                                owner.before.pieces=owner.before.pieces.Concat(new[]{held}).ToArray();owner.after.pieces=owner.after.pieces.Concat(new[]{held.Copy()}).ToArray();
                            }
                            if(invalid==5) {
                                var gap=Enumerable.Range(0,definition.columns).SelectMany(x=>Enumerable.Range(0,definition.rows).Where(y=>!definition.activeCells.Any(c=>c.x==x&&c.y==y)&&definition.activeCells.Any(c=>c.x==x&&c.y>y)).Select(y=>new{x,y})).First();
                                birth.fromX=birth.toX=gap.x;birth.fromY=gap.y;birth.toY=definition.activeCells.Where(c=>c.x==gap.x).Min(c=>c.y);
                            }
                            bool rejected=false;
                            try {ChapterTwoAndroidProbe.ValidateRefillBirths(definition,bad,(ok,detail)=>{if(!ok)throw new InvalidOperationException(detail);});}
                            catch(InvalidOperationException){rejected=true;}
                            Check(rejected,"Malformed refill source/destination passed the shared entry validator.");report.refillNegativeCases++;
                        }
                        refillNegativesChecked=true;
                    }
                    Recover(ref board,definition,Check);Check(board.Goals.All(g=>g.Value==board.Pieces.Values.Where(p=>p.IsAnchor&&BoardModel.GoalFamily(p)==g.Key).Sum(BoardModel.GoalUnits)),"Live goal conservation failed.");report.actions++;routeAction++;
                }
                Check(board.Status=="Won"&&board.Goals.Values.All(n=>n==0),"New natural route failed to win.");report.routes++;
            }
            Check(coverage!=null&&coverage.version==1&&coverage.level==54&&coverage.definitionSHA256==ProfileJson.Hash(ui.boards.levels[53].text)&&coverage.cases!=null&&coverage.cases.Length>0,"Coverage does not match current authored definition.");
            Check(coverage.cases.Select(c=>c.name).Distinct().Count()==coverage.cases.Length,"Duplicate fixture names.");
            bool lower=false,power=false,left=false,right=false;
            foreach(var fixture in coverage.cases) {
                if(string.IsNullOrEmpty(fixture.caseType))fixture.caseType=fixture.component?"multi_turtle":"natural";
                fixture.eggExpectations=fixture.eggExpectations??Array.Empty<ChapterTwoAndroidProbe.EggExpectation>();
                fixture.motionExpectations=fixture.motionExpectations??Array.Empty<ChapterTwoAndroidProbe.EggExpectation>();
                fixture.gapBirthExpectations=fixture.gapBirthExpectations??Array.Empty<ChapterTwoAndroidProbe.EggExpectation>();
                fixture.expectations=fixture.expectations??Array.Empty<ChapterTwoAndroidProbe.TurtleExpectation>();
                fixture.chronologyExpectations=fixture.chronologyExpectations??Array.Empty<ChapterTwoAndroidProbe.ChronologyExpectation>();
                fixture.itemExpectations=fixture.itemExpectations??Array.Empty<ChapterTwoAndroidProbe.PowerItemExpectation>();
                fixture.cabinetExpectations=fixture.cabinetExpectations??Array.Empty<ChapterTwoAndroidProbe.CabinetExpectation>();
                fixture.cabinetNoHitExpectations=fixture.cabinetNoHitExpectations??Array.Empty<ChapterTwoAndroidProbe.CabinetNoHitExpectation>();
                Check(fixture.cabinetCoverageDeclared,"Every case must explicitly declare its cabinet contact count.");
                Check(!string.IsNullOrEmpty(fixture.name)&&fixture.name.All(c=>char.IsLetterOrDigit(c)||c=='_')&&fixture.route!=null&&fixture.route.level==54&&fixture.route.actions.Length>0&&
                    (fixture.expectations.Length>0||fixture.caseType=="chronology"&&fixture.chronologyExpectations.Length>0||fixture.caseType=="cabinet"&&(fixture.cabinetExpectations.Length>0||fixture.cabinetNoHitExpectations.Length>0)||fixture.caseType=="gap_refill"&&fixture.gapBirthExpectations.Length>0||fixture.caseType=="corner_clearance"&&coverage.cornerClearances.Any(e=>e.fixture==fixture.name&&e.component)),"Invalid declared mechanical fixture.");
                Check(fixture.expectations.All(e=>e.actorId>0&&!string.IsNullOrEmpty(e.sourceId)&&e.requireTravel==(e.fromX!=e.toX))&&
                    fixture.expectations.Select(e=>e.actionIndex+"/"+e.actorId+"/"+e.sourceId+"/"+e.fromX+"/"+e.toX).Distinct().Count()==fixture.expectations.Length,
                    "Every expectation needs a distinct native sourceId and exact endpoints.");
                var level=definition;
                if(fixture.component) {
                    Check(!string.IsNullOrEmpty(fixture.definitionJson)&&ProfileJson.Hash(fixture.definitionJson)==fixture.definitionSHA256,"Component raw definition SHA differs.");
                    level=RegularTiles402.Upgrade(JsonUtility.FromJson<LevelData>(fixture.definitionJson));
                    Check(level.globalLevel==54&&level.id=="C02_L054"&&level.chapterTwoReferenceVersion==1&&level.turtleRollVersion==1,"Component outside reviewed54 scope.");
                } else Check(string.IsNullOrEmpty(fixture.definitionJson),"Natural prefix must use authored board.");
                var board=new BoardModel(level,(uint)fixture.route.seed);var inventory=new BoosterInventory();
                if(!string.IsNullOrEmpty(fixture.initialCheckpointJson)) {
                    Check(fixture.component&&(fixture.component)&&ProfileJson.Hash(fixture.initialCheckpointJson)==fixture.initialCheckpointSHA256,"Only a labelled power-item/one-cell component may restore its exact qualified initial state.");
                    board=BoardModel.FromGameplayCheckpoint402(level,JsonUtility.FromJson<BoardCheckpoint>(fixture.initialCheckpointJson));
                    Check(CampaignReplayRules.Fingerprint(board)==fixture.route.actions[0].before,"Restored component opening differs from the qualified route.");
                }
                for(int index=0;index<fixture.route.actions.Length;index++) {
                    var move=fixture.route.actions[index];TurnResult turn;
                    if(move.kind=="hammer") {
                        Check(fixture.component&&CampaignReplayRules.Fingerprint(board)==move.before,"Hammer allowed only as explicit sandbox component.");
                        turn=board.UseBooster(BoosterKind.Hammer,move.ax,move.ay,inventory);
                        Check(turn.accepted&&CampaignReplayRules.Fingerprint(board)==move.after,"Sandbox hammer diverged.");
                    } else Check(CampaignReplayRules.Apply(board,move,out turn,out string error),error);
                    CheckCabinets(level,turn);
                    var cabinetFacts=fixture.cabinetExpectations.Where(e=>e.actionIndex==index).ToArray();
                    Check(turn.steps.Sum(s=>s.damage.Count(d=>d.family=="cabinet"))==cabinetFacts.Length,"Fixture cabinet contact count differs from native, including explicit zeros.");
                    foreach(var e in cabinetFacts){ChapterTwoAndroidProbe.ValidateCabinetRaw(turn,e,Check);ChapterTwoAndroidProbe.ValidateCabinetCompiled(BoardPlayback.Build(turn.steps,level),e,Check);report.cabinetExpectations++;}
                    foreach(var e in fixture.cabinetNoHitExpectations.Where(e=>e.actionIndex==index)){ChapterTwoAndroidProbe.ValidateCabinetNoHitRaw(turn,e,Check);report.cabinetNoHitExpectations++;}
                    CheckWindows(turn,level,fixture.name,fixture.route.seed,index);
                    report.refillBirths+=ChapterTwoAndroidProbe.ValidateRefillBirths(level,turn,Check,report.refillColumns);
                    if(fixture.eggCoverageDeclared) {
                        var expectedEggs=fixture.eggExpectations.Where(e=>e.actionIndex==index).ToArray();
                        Check(ChapterTwoAndroidProbe.ExistingEggMotions(turn)==expectedEggs.Length,"Declared existing-egg motion count differs.");
                        foreach(var e in expectedEggs){ChapterTwoAndroidProbe.ValidateEggRaw(turn,e,Check);ChapterTwoAndroidProbe.ValidateEggCompiled(BoardPlayback.Build(turn.steps,level),e,Check);}
                    }
                    if(fixture.motionCoverageDeclared) {
                        var expectedMotions=fixture.motionExpectations.Where(e=>e.actionIndex==index).ToArray();
                        Check(ChapterTwoAndroidProbe.ExistingFamilyMotions(turn,fixture.motionFamily)==expectedMotions.Length,"Declared existing-family motion count differs, including explicit zeros.");
                        foreach(var e in expectedMotions){ChapterTwoAndroidProbe.ValidateEggRaw(turn,e,Check);ChapterTwoAndroidProbe.ValidateEggCompiled(BoardPlayback.Build(turn.steps,level),e,Check);report.motionExpectations++;}
                    }
                    foreach(var e in fixture.gapBirthExpectations.Where(e=>e.actionIndex==index)) {
                        Check(fixture.component&&fixture.caseType=="gap_refill","Top-born gap bodies require an explicitly labelled component.");
                        ChapterTwoAndroidProbe.ValidateGapBirthRaw(level,turn,e,Check);ChapterTwoAndroidProbe.ValidateGapEndpointRaw(turn,e,Check);ChapterTwoAndroidProbe.ValidateEggCompiled(BoardPlayback.Build(turn.steps,level),e,Check);ChapterTwoAndroidProbe.ValidateGapEndpointCompiled(BoardPlayback.Build(turn.steps,level),e,Check);report.gapBirthExpectations++;
                    }
                    foreach(var expected in fixture.expectations.Where(e=>e.actionIndex==index)) {
                        var candidates=turn.steps.Where(s=>s.turtleRoll!=null&&s.turtleRoll.actorId==expected.actorId&&s.turtleRoll.row==expected.row&&s.turtleRoll.direction==expected.direction&&s.turtleRoll.sourceKind==expected.sourceKind&&
                            s.turtleRoll.sourceId==expected.sourceId&&s.turtleRoll.fromX==expected.fromX&&s.turtleRoll.toX==expected.toX).ToArray();
                        Check(candidates.Length==1,"Expected model Turtle interaction must match exactly once: "+fixture.name+"/"+index+"/"+expected.sourceId);
                        bool valid=candidates.Any(step=> {
                            var roll=step.turtleRoll;
                            bool contact=step.before.pieces.Any(p=>p.id==roll.actorId&&p.x==roll.fromX&&p.y==roll.row)&&
                                turn.steps.TakeWhile(s=>s!=step).Any(s=>s.kind==roll.sourceKind&&(roll.sourceKind!="power"||s.powerPlan!=null)&&
                                    s.obstacleContacts.Any(c=>c.activation=="turtle_trigger/"+roll.sourceId&&s.before.pieces.Any(p=>p.id==roll.actorId&&p.x==c.x&&p.y==c.y)));
                            if(!contact)return false;
                            if(string.IsNullOrEmpty(expected.barrierFamily))return true;
                            var contacted=step.before.pieces.FirstOrDefault(p=>p.x==expected.barrierX&&p.y==expected.barrierY);
                            var before=contacted==null?null:contacted.IsAnchor?contacted:step.before.pieces.Single(p=>p.id==contacted.ownerId);
                            var after=before==null?null:step.after.pieces.FirstOrDefault(p=>p.id==before.id);
                            return before!=null&&before.family==expected.barrierFamily&&(expected.blockerActorId==0||before.id==expected.blockerActorId&&after!=null&&after.x==before.x&&after.y==before.y&&after.hp==before.hp)&&before.hp==expected.barrierHpBefore&&(after?.hp??0)==expected.barrierHpAfter&&step.damage.Any(d=>d.id==before.id)==expected.barrierContact&&
                                (after==null||(roll.direction>0?roll.toX<expected.barrierX:roll.toX>expected.barrierX));
                        });
                        Check(valid,"Trigger or barrier metadata mismatch: "+fixture.name);
                        ChapterTwoAndroidProbe.ValidateTurtleCompiled(BoardPlayback.Build(turn.steps,level),expected,Check);
                        lower|=!fixture.component&&expected.sourceKind=="match"&&expected.row<8;power|=!fixture.component&&expected.sourceKind=="power";
                        left|=!fixture.component&&expected.direction==-1&&expected.requireTravel;right|=!fixture.component&&expected.direction==1&&expected.requireTravel;report.expectations++;
                    }
                    foreach(var expected in fixture.chronologyExpectations.Where(e=>e.actionIndex==index)) {
                        Check(fixture.component&&fixture.caseType=="chronology","Chronology board must remain explicitly labelled component.");
                        ChapterTwoAndroidProbe.ValidateChronologyRaw(turn,expected,Check);
                        ChapterTwoAndroidProbe.ValidateChronologyCompiled(BoardPlayback.Build(turn.steps,level),expected,Check);
                        report.chronologyExpectations++;
                    }
                    foreach(var expected in fixture.itemExpectations.Where(e=>e.actionIndex==index)) {
                        Check(fixture.component&&(fixture.component),"Power-item/one-cell board must remain an explicitly labelled component.");
                        ChapterTwoAndroidProbe.ValidatePowerItemRaw(turn,expected,Check);
                        ChapterTwoAndroidProbe.ValidatePowerItemCompiled(BoardPlayback.Build(turn.steps,level),expected,Check);
                        var creator=fixture.expectations.Single(e=>e.actorId==expected.actorId&&e.sourceId==expected.rollSourceId);
                        var lifecycle=ChapterTwoAndroidProbe.ValidatePowerItemLifecycleRaw(turn,expected,creator,Check);
                        ChapterTwoAndroidProbe.ValidatePowerItemLifecycleCompiled(BoardPlayback.Build(turn.steps,level),expected,creator,lifecycle,Check);
                        report.powerLifecycles.Add(lifecycle);
                        if(lifecycle.origin=="authored_pre_action")report.authoredPowerItems++;else {
                            report.earnedPowerItems++;
                            Check(expected.itemId==99&&expected.itemKind==21&&lifecycle.birthRawStepIndex==18&&lifecycle.promotionRawStepIndex==34&&lifecycle.creationPhaseIndex==2&&
                                Math.Abs(lifecycle.creationSourceTrackStart-6.12847042f)<.0002f&&Math.Abs(lifecycle.creationTriggerLocalTime-.05f)<.0002f&&Math.Abs(lifecycle.worldStart-6.17847061f)<.0002f&&Math.Abs(lifecycle.worldEnd-6.47847033f)<.0002f,"Earned99 promotion/source/pre-handoff lifetime differs from native54.");
                            report.powerLifecycleNegativeCases+=ChapterTwoAndroidProbe.ValidatePowerItemLifecycleNegativeCases(turn,expected,creator,lifecycle,Check);
                        }
                        report.powerItemExpectations++;
                    }
                    Recover(ref board,level,Check);report.fixtureActions++;
                }
                Check(board.Status==fixture.route.expectedStatus,"Fixture terminal state differs.");
                Check(inventory.hammer==3-fixture.route.actions.Count(a=>a.kind=="hammer")&&inventory.axe==3&&inventory.ram==3&&inventory.atlas==3,"Fixture mutated unexpected tool stock.");report.fixtures++;
            }

            Check(coverage.cases.Count(c=>!c.component&&c.eggCoverageDeclared)==3,"Every natural route needs an explicit native egg-motion declaration, including zeros.");
            Check(coverage.cases.Count(c=>!c.component&&c.motionCoverageDeclared)==3&&report.motionExpectations>0,"Every natural route needs its qualified existing-family motion declaration.");
            Check(report.gapBirthExpectations>0,"A positive native-qualified top-entry gap-birth component is required.");
            Check(report.cornerExpectations==coverage.cornerClearances.Length+coverage.cornerClearances.Count(e=>!e.component),"Every natural/main duplicate and labelled corner control must pass exact raw/compiled preflight.");
            Check(report.cornerNegativeCases==3,"Wrong source clock, wrong incoming body and the old single diagonal must all be rejected.");
            report.declaredSiblingBarriers=coverage.cases.SelectMany(c=>c.expectations).Count(e=>e.blockerActorId>0&&e.barrierFamily=="millcart");
            report.stationarySiblingUniqueStops=report.siblingStops.Count(s=>s.fromX==s.toX);
            Check(report.expectations>0&&report.siblingStops.Count==16&&report.siblingStopExecutions==30&&report.stationarySiblingUniqueStops==2&&report.stationarySiblingExecutions==4&&report.siblingNegativeCases==2,"All16 generic sibling endings/30 executions and the2 stationary exemplars/4 executions must preserve no-strike safety; push/damage negatives must fail.");
            Check(report.siblingStops.Any(s=>s.seed==67238&&s.actionIndex==2&&s.rawStepIndex==13&&s.actorId==69&&s.blockerActorId==75&&s.blockerX==0&&s.blockerY==6&&s.sourceId=="turn_3_match_6"&&s.beforeHP==1&&s.afterHP==1)&&
                report.siblingStops.Any(s=>s.seed==167257&&s.actionIndex==3&&s.rawStepIndex==27&&s.actorId==75&&s.blockerActorId==69&&s.blockerX==6&&s.blockerY==2&&s.sourceId=="turn_4_match_14"&&s.beforeHP==1&&s.afterHP==1),"Derived raw sibling identities/positions/source/unchanged HP differ from native54.");
            Check(coverage.cases.SelectMany(c=>c.expectations).Any(e=>e.row<definition.rows-1&&e.requireTravel),"A qualified lower-row travel witness is required.");
            Check(report.powerItemExpectations>0,"At least one qualified power-item pass/contact is required.");
            Check(report.authoredPowerItems==4&&report.earnedPowerItems==1&&report.powerLifecycleNegativeCases==3,"Four authored pre-action items and one creation-bound earned item must retain distinct ownership proofs; all forged lifecycle negatives must fail.");
            Check(report.cabinetBeforeHPStages==31&&report.cabinetOpenings>=24&&report.cabinetLightCollections>=96&&report.cabinetRetirements>=24,"Three main clears must exercise every cabinet stage and all96 light collections.");
            Check(report.refillNegativeCases==6&&report.refillBirths>0&&report.refillColumns.Count==definition.columns&&
                report.refillColumns.All(c=>c.count>0&&c.minFromY>=c.topY+1),"All replay births and every active column need strict mask-derived top-entry coverage.");
            Persist();
            Debug.Log($"PASS_LEVEL54_PROBE_PREFLIGHT checks={report.checks} routes={report.routes} actions={report.actions} fixtures={report.fixtures} fixtureActions={report.fixtureActions}");
        }
        static void Recover(ref BoardModel board,LevelData definition,Action<bool,string> check) {
            var state=board.Checkpoint();var restored=BoardModel.FromCheckpoint(definition,JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(state)));
            check(CampaignReplayRules.Fingerprint(board)==CampaignReplayRules.Fingerprint(restored)&&state.random==restored.Checkpoint().random,"Compiled checkpoint/RNG diverged.");board=restored;
        }
    }
}
#endif
