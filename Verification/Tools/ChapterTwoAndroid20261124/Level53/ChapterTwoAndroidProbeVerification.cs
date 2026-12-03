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
            public string status="PASS_LEVEL53_PROBE_PREFLIGHT",revision=ChapterTwoAndroidProbe.Revision;
            public string scope="Compiled fixed-scope protocol, newly qualified natural clears and labelled Turtle component contacts. No Android/rendering claim.";
            public int checks,routes,actions,fixtures,fixtureActions,expectations,chronologyExpectations,powerItemExpectations;
            public int refillBirths,refillNegativeCases;
            public List<ChapterTwoAndroidProbe.SpawnColumnAudit> refillColumns=new List<ChapterTwoAndroidProbe.SpawnColumnAudit>();
        }
        public static void ValidateInputs(GameplayUIAssets ui,TextAsset authored,TextAsset retryRoutes,TextAsset fixtures)
        {
            var report=new Report();
            void Check(bool good,string detail){report.checks++;if(!good)throw new InvalidOperationException(detail);}
            Check(ui&&ui.boards&&ui.boards.levels.Length>=53&&authored&&retryRoutes&&fixtures,"Revised Level53 inputs missing.");
            foreach(string command in new[]{"run53","restart53","status53","capture53"})
                Check(ChapterTwoAndroidProbe.ValidCommand(new ChapterTwoAndroidProbe.Command{id="a1",command=command}),"Fixed command rejected.");
            foreach(string command in new[]{"run51","run52","run54","run100","advance","load","run53/../54",""})
                Check(!ChapterTwoAndroidProbe.ValidCommand(new ChapterTwoAndroidProbe.Command{id="a1",command=command}),"Out-of-scope command accepted.");
            foreach(string id in new[]{"","../53","one two","a/53",new string('a',65)})
                Check(!ChapterTwoAndroidProbe.ValidCommand(new ChapterTwoAndroidProbe.Command{id=id,command="run53"}),"Unsafe command identifier accepted.");
            Check(!ChapterTwoAndroidProbe.ValidCommand(null),"Null command accepted.");
            const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
            foreach(string name in new[]{"inventory","bank","view","root","current","queue","presentation"})Check(typeof(GameplayScreen).GetField(name,fields)!=null,"Missing actual GameplayScreen field "+name);
            Check(typeof(BoardStep).GetField("powerActivationId")!=null&&typeof(BoardPresentation).GetField("drawBuffer",fields)!=null,"Actual power identity/live render buffer required for chronology proof.");
            foreach(string name in new[]{"moves","goalFamilies","goalCounters"})Check(typeof(GameplayHUD).GetField(name,fields)!=null,"Missing actual HUD field "+name);
            var first=JsonUtility.FromJson<CampaignReplaySet>(authored.text).runs.Single(r=>r.level==53&&r.seed==53027);
            var retries=JsonUtility.FromJson<CampaignReplaySet>(retryRoutes.text).runs.Where(r=>r.level==53&&r.seed!=first.seed).ToArray();
            Check(first.seed==53027&&first.actions.Length>0&&first.actions.Length<=18&&retries.Length==2&&retries.Select(r=>r.seed).OrderBy(s=>s).SequenceEqual(new[]{153046,253060}),"Fresh route seeds/budget differ.");
            var definition=RegularTiles402.Upgrade(JsonUtility.FromJson<LevelData>(ui.boards.levels[52].text));
            Check(definition.turtleRollVersion==1&&definition.chapterTwoReferenceVersion==1&&definition.id=="C02_L053","Reviewed Turtle opt-in missing.");
            bool refillNegativesChecked=false;
            foreach(var route in new[]{first}.Concat(retries)) {
                Check(route.level==53&&route.budget==18&&route.expectedStatus=="Won"&&route.actions.All(a=>a.kind=="swap"||a.kind=="tap"),"Natural route uses another level/tool.");
                var board=new BoardModel(definition,(uint)route.seed);
                Check(board.Active.Count==93&&board.Moves==18&&board.Goals["egg"]==48&&board.Goals["crate"]==21&&board.Goals["millcart"]==3&&board.Pieces.Values.Count(p=>p.family=="crate"&&p.hp==3)==21,"Wrong authored opening.");
                foreach(var move in route.actions) {
                    Check(CampaignReplayRules.Apply(board,move,out var turn,out string error),error);
                    report.refillBirths+=ChapterTwoAndroidProbe.ValidateRefillBirths(definition,turn,Check,report.refillColumns);
                    if(!refillNegativesChecked&&turn.steps.Any(s=>s.motion.Any(m=>m.spawned))) {
                        foreach(int invalid in new[]{0,1,2}) {
                            var bad=JsonUtility.FromJson<TurnResult>(JsonUtility.ToJson(turn));var birth=bad.steps.SelectMany(s=>s.motion).First(m=>m.spawned);
                            int top=definition.activeCells.Where(c=>c.x==(int)birth.fromX).Max(c=>c.y);
                            if(invalid==0)birth.fromY=top; // An active/held entry is not an off-board birth.
                            if(invalid==1)birth.toX=(birth.fromX+1)%definition.columns; // A fresh birth cannot change columns.
                            if(invalid==2)birth.toY=definition.rows; // A destination above the mask is invalid.
                            bool rejected=false;
                            try {ChapterTwoAndroidProbe.ValidateRefillBirths(definition,bad,(ok,detail)=>{if(!ok)throw new InvalidOperationException(detail);});}
                            catch(InvalidOperationException){rejected=true;}
                            Check(rejected,"Malformed refill source/destination passed the shared entry validator.");report.refillNegativeCases++;
                        }
                        refillNegativesChecked=true;
                    }
                    Recover(ref board,definition,Check);Check(board.Goals["egg"]==board.Pieces.Values.Count(p=>p.family=="egg")&&board.Goals["millcart"]==board.Pieces.Values.Count(p=>p.family=="millcart"),"Live goal conservation failed.");report.actions++;
                }
                Check(board.Status=="Won"&&board.Goals.Values.All(n=>n==0),"New natural route failed to win.");report.routes++;
            }
            var coverage=JsonUtility.FromJson<ChapterTwoAndroidProbe.TurtleFixtureSet>(fixtures.text);
            Check(coverage!=null&&coverage.version==1&&coverage.level==53&&coverage.definitionSHA256==ProfileJson.Hash(ui.boards.levels[52].text)&&coverage.cases!=null&&coverage.cases.Length>0,"Coverage does not match current authored definition.");
            Check(coverage.cases.Select(c=>c.name).Distinct().Count()==coverage.cases.Length,"Duplicate fixture names.");
            bool lower=false,power=false,left=false,right=false;
            foreach(var fixture in coverage.cases) {
                if(string.IsNullOrEmpty(fixture.caseType))fixture.caseType=fixture.component?"multi_turtle":"natural";
                fixture.eggExpectations=fixture.eggExpectations??Array.Empty<ChapterTwoAndroidProbe.EggExpectation>();
                fixture.expectations=fixture.expectations??Array.Empty<ChapterTwoAndroidProbe.TurtleExpectation>();
                fixture.chronologyExpectations=fixture.chronologyExpectations??Array.Empty<ChapterTwoAndroidProbe.ChronologyExpectation>();
                fixture.itemExpectations=fixture.itemExpectations??Array.Empty<ChapterTwoAndroidProbe.PowerItemExpectation>();
                Check(!string.IsNullOrEmpty(fixture.name)&&fixture.name.All(c=>char.IsLetterOrDigit(c)||c=='_')&&fixture.route!=null&&fixture.route.level==53&&fixture.route.actions.Length>0&&
                    (fixture.expectations.Length>0||fixture.caseType=="chronology"&&fixture.chronologyExpectations.Length>0),"Invalid declared mechanical fixture.");
                Check(fixture.expectations.All(e=>e.actorId>0&&!string.IsNullOrEmpty(e.sourceId)&&e.requireTravel==(e.fromX!=e.toX))&&
                    fixture.expectations.Select(e=>e.actionIndex+"/"+e.actorId+"/"+e.sourceId+"/"+e.fromX+"/"+e.toX).Distinct().Count()==fixture.expectations.Length,
                    "Every expectation needs a distinct native sourceId and exact endpoints.");
                var level=definition;
                if(fixture.component) {
                    Check(!string.IsNullOrEmpty(fixture.definitionJson)&&ProfileJson.Hash(fixture.definitionJson)==fixture.definitionSHA256,"Component raw definition SHA differs.");
                    level=RegularTiles402.Upgrade(JsonUtility.FromJson<LevelData>(fixture.definitionJson));
                    Check(level.globalLevel==53&&level.id=="C02_L053"&&level.chapterTwoReferenceVersion==1&&level.turtleRollVersion==1,"Component outside reviewed52 scope.");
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
                    report.refillBirths+=ChapterTwoAndroidProbe.ValidateRefillBirths(level,turn,Check,report.refillColumns);
                    if(fixture.eggCoverageDeclared) {
                        var expectedEggs=fixture.eggExpectations.Where(e=>e.actionIndex==index).ToArray();
                        Check(ChapterTwoAndroidProbe.ExistingEggMotions(turn)==expectedEggs.Length,"Declared existing-egg motion count differs.");
                        foreach(var e in expectedEggs){ChapterTwoAndroidProbe.ValidateEggRaw(turn,e,Check);ChapterTwoAndroidProbe.ValidateEggCompiled(BoardPlayback.Build(turn.steps,level),e,Check);}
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
                            var before=step.before.pieces.FirstOrDefault(p=>p.x==expected.barrierX&&p.y==expected.barrierY);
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
                        report.powerItemExpectations++;
                    }
                    Recover(ref board,level,Check);report.fixtureActions++;
                }
                Check(board.Status==fixture.route.expectedStatus,"Fixture terminal state differs.");
                Check(inventory.hammer==3-fixture.route.actions.Count(a=>a.kind=="hammer")&&inventory.axe==3&&inventory.ram==3&&inventory.atlas==3,"Fixture mutated unexpected tool stock.");report.fixtures++;
            }

            Check(coverage.cases.Count(c=>!c.component&&c.eggCoverageDeclared)==3,"Every natural route needs an explicit native egg-motion declaration, including zeros.");
            Check(report.expectations>0&&coverage.cases.SelectMany(c=>c.expectations).Any(e=>e.blockerActorId>0&&e.barrierFamily=="millcart"&&!e.barrierContact),"Exact no-strike adjacent-actor collision witness required.");
            Check(coverage.cases.SelectMany(c=>c.expectations).Any(e=>e.row<10&&e.requireTravel),"A qualified lower-row travel witness is required.");
            Check(coverage.cases.SelectMany(c=>c.expectations).Any(e=>e.barrierFamily=="crate"&&e.barrierHpBefore>=2&&e.barrierHpAfter==e.barrierHpBefore-1&&e.barrierContact),"Qualified reinforced-crate one-hit/brake facts required.");
            Check(report.powerItemExpectations>0,"At least one qualified power-item pass/contact is required.");
            Check(report.refillNegativeCases==3&&report.refillBirths>0&&report.refillColumns.Count==definition.columns&&
                report.refillColumns.All(c=>c.count>0&&c.minFromY>=c.topY+1),"All replay births and every active column need strict mask-derived top-entry coverage.");
            string folder=Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_ANDROID_OUTPUT");
            if(!string.IsNullOrEmpty(folder)){Directory.CreateDirectory(folder);File.WriteAllText(Path.Combine(folder,"ProbePreflight.json"),JsonUtility.ToJson(report,true));}
            Debug.Log($"PASS_LEVEL53_PROBE_PREFLIGHT checks={report.checks} routes={report.routes} actions={report.actions} fixtures={report.fixtures} fixtureActions={report.fixtureActions}");
        }
        static void Recover(ref BoardModel board,LevelData definition,Action<bool,string> check) {
            var state=board.Checkpoint();var restored=BoardModel.FromCheckpoint(definition,JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(state)));
            check(CampaignReplayRules.Fingerprint(board)==CampaignReplayRules.Fingerprint(restored)&&state.random==restored.Checkpoint().random,"Compiled checkpoint/RNG diverged.");board=restored;
        }
    }
}
#endif
