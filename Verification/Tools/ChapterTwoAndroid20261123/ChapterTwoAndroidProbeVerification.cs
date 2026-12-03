#if UNITY_EDITOR
using System;
using System.IO;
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
            public string status="PASS_LEVEL51_PROBE_PREFLIGHT",revision=ChapterTwoAndroidProbe.Revision;
            public string scope="Compiled fixed-scope protocol, newly qualified natural clears and labelled Turtle component contacts. No Android/rendering claim.";
            public int checks,routes,actions,fixtures,fixtureActions,expectations,chronologyExpectations,powerItemExpectations;
        }
        public static void ValidateInputs(GameplayUIAssets ui,TextAsset authored,TextAsset retryRoutes,TextAsset fixtures)
        {
            var report=new Report();
            void Check(bool good,string detail){report.checks++;if(!good)throw new InvalidOperationException(detail);}
            Check(ui&&ui.boards&&ui.boards.levels.Length>=51&&authored&&retryRoutes&&fixtures,"Revised Level51 inputs missing.");
            foreach(string command in new[]{"run51","restart51","status51","capture51"})
                Check(ChapterTwoAndroidProbe.ValidCommand(new ChapterTwoAndroidProbe.Command{id="a1",command=command}),"Fixed command rejected.");
            foreach(string command in new[]{"run52","run100","advance","load","run51/../52",""})
                Check(!ChapterTwoAndroidProbe.ValidCommand(new ChapterTwoAndroidProbe.Command{id="a1",command=command}),"Out-of-scope command accepted.");
            foreach(string id in new[]{"","../51","one two","a/51",new string('a',65)})
                Check(!ChapterTwoAndroidProbe.ValidCommand(new ChapterTwoAndroidProbe.Command{id=id,command="run51"}),"Unsafe command identifier accepted.");
            Check(!ChapterTwoAndroidProbe.ValidCommand(null),"Null command accepted.");
            const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
            foreach(string name in new[]{"inventory","bank","view","root","current","queue","presentation"})Check(typeof(GameplayScreen).GetField(name,fields)!=null,"Missing actual GameplayScreen field "+name);
            Check(typeof(BoardStep).GetField("powerActivationId")!=null&&typeof(BoardPresentation).GetField("drawBuffer",fields)!=null,"Actual power identity/live render buffer required for chronology proof.");
            foreach(string name in new[]{"moves","goalFamilies","goalCounters"})Check(typeof(GameplayHUD).GetField(name,fields)!=null,"Missing actual HUD field "+name);
            var first=JsonUtility.FromJson<CampaignReplaySet>(authored.text).runs.Single(r=>r.level==51&&r.seed==51023);
            var retries=JsonUtility.FromJson<CampaignReplaySet>(retryRoutes.text).runs.Where(r=>r.level==51&&r.seed!=first.seed).ToArray();
            Check(first.seed==51023&&first.actions.Length>0&&first.actions.Length<=23&&retries.Length==2&&retries.Select(r=>r.seed).OrderBy(s=>s).SequenceEqual(new[]{151042,251056}),"Fresh route seeds/budget differ.");
            var definition=RegularTiles402.Upgrade(JsonUtility.FromJson<LevelData>(ui.boards.levels[50].text));
            Check(definition.turtleRollVersion==1&&definition.chapterTwoReferenceVersion==1&&definition.id=="C02_L051","Reviewed Turtle opt-in missing.");
            foreach(var route in new[]{first}.Concat(retries)) {
                Check(route.level==51&&route.budget==23&&route.expectedStatus=="Won"&&route.actions.All(a=>a.kind=="swap"||a.kind=="tap"),"Natural route uses another level/tool.");
                var board=new BoardModel(definition,(uint)route.seed);
                Check(board.Active.Count==81&&board.Moves==23&&board.Goals["crate"]==44&&board.Goals["millcart"]==1,"Wrong authored opening.");
                foreach(var move in route.actions) {
                    Check(CampaignReplayRules.Apply(board,move,out var turn,out string error),error);Recover(ref board,definition,Check);report.actions++;
                }
                Check(board.Status=="Won"&&board.Goals.Values.All(n=>n==0),"New natural route failed to win.");report.routes++;
            }
            var coverage=JsonUtility.FromJson<ChapterTwoAndroidProbe.TurtleFixtureSet>(fixtures.text);
            Check(coverage!=null&&coverage.version==1&&coverage.level==51&&coverage.definitionSHA256==ProfileJson.Hash(ui.boards.levels[50].text)&&coverage.cases!=null&&coverage.cases.Length>0,"Coverage does not match current authored definition.");
            Check(coverage.cases.Select(c=>c.name).Distinct().Count()==coverage.cases.Length,"Duplicate fixture names.");
            bool lower=false,power=false,left=false,right=false;
            foreach(var fixture in coverage.cases) {
                fixture.expectations=fixture.expectations??Array.Empty<ChapterTwoAndroidProbe.TurtleExpectation>();
                fixture.chronologyExpectations=fixture.chronologyExpectations??Array.Empty<ChapterTwoAndroidProbe.ChronologyExpectation>();
                fixture.itemExpectations=fixture.itemExpectations??Array.Empty<ChapterTwoAndroidProbe.PowerItemExpectation>();
                Check(!string.IsNullOrEmpty(fixture.name)&&fixture.name.All(c=>char.IsLetterOrDigit(c)||c=='_')&&fixture.route!=null&&fixture.route.level==51&&fixture.route.actions.Length>0&&
                    (fixture.expectations.Length>0||fixture.caseType=="chronology"&&fixture.chronologyExpectations.Length>0),"Invalid labelled Turtle/chronology fixture.");
                Check(fixture.expectations.All(e=>!string.IsNullOrEmpty(e.sourceId)&&e.requireTravel==(e.fromX!=e.toX))&&
                    fixture.expectations.Select(e=>e.actionIndex+"/"+e.sourceId+"/"+e.fromX+"/"+e.toX).Distinct().Count()==fixture.expectations.Length,
                    "Every expectation needs a distinct native sourceId and exact endpoints.");
                var level=definition;
                if(fixture.component) {
                    Check(!string.IsNullOrEmpty(fixture.definitionJson)&&ProfileJson.Hash(fixture.definitionJson)==fixture.definitionSHA256,"Component raw definition SHA differs.");
                    level=RegularTiles402.Upgrade(JsonUtility.FromJson<LevelData>(fixture.definitionJson));
                    Check(level.globalLevel==51&&level.id=="C02_L051"&&level.chapterTwoReferenceVersion==1&&level.turtleRollVersion==1,"Component outside revised51 scope.");
                } else Check(string.IsNullOrEmpty(fixture.definitionJson),"Natural prefix must use authored board.");
                var board=new BoardModel(level,(uint)fixture.route.seed);var inventory=new BoosterInventory();
                if(!string.IsNullOrEmpty(fixture.initialCheckpointJson)) {
                    Check(fixture.component&&(fixture.caseType=="power_item"||fixture.caseType=="one_cell")&&ProfileJson.Hash(fixture.initialCheckpointJson)==fixture.initialCheckpointSHA256,"Only a labelled power-item/one-cell component may restore its exact qualified initial state.");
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
                    foreach(var expected in fixture.expectations.Where(e=>e.actionIndex==index)) {
                        var candidates=turn.steps.Where(s=>s.turtleRoll!=null&&s.turtleRoll.row==expected.row&&s.turtleRoll.direction==expected.direction&&s.turtleRoll.sourceKind==expected.sourceKind&&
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
                            return before!=null&&before.family==expected.barrierFamily&&before.hp==expected.barrierHpBefore&&(after?.hp??0)==expected.barrierHpAfter&&step.damage.Any(d=>d.id==before.id)==expected.barrierContact&&
                                (after==null||(roll.direction>0?roll.toX<expected.barrierX:roll.toX>expected.barrierX));
                        });
                        Check(valid,"Trigger or barrier metadata mismatch: "+fixture.name);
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
                        Check(fixture.component&&(fixture.caseType=="power_item"||fixture.caseType=="one_cell"),"Power-item/one-cell board must remain an explicitly labelled component.");
                        ChapterTwoAndroidProbe.ValidatePowerItemRaw(turn,expected,Check);
                        ChapterTwoAndroidProbe.ValidatePowerItemCompiled(BoardPlayback.Build(turn.steps,level),expected,Check);
                        report.powerItemExpectations++;
                    }
                    Recover(ref board,level,Check);report.fixtureActions++;
                }
                Check(board.Status==fixture.route.expectedStatus,"Fixture terminal state differs.");
                Check(inventory.hammer==3-fixture.route.actions.Count(a=>a.kind=="hammer")&&inventory.axe==3&&inventory.ram==3&&inventory.atlas==3,"Fixture mutated unexpected tool stock.");report.fixtures++;
            }
            Check(lower&&power&&left&&right,"Coverage lacks lower-row match, direct power or travel direction.");
            Check(report.chronologyExpectations>0,"Existing ordinary gem fall and later power rehit component missing.");
            Check(report.powerItemExpectations>0&&coverage.cases.Where(c=>c.caseType=="power_item").SelectMany(c=>c.itemExpectations).Select(e=>e.itemKind).Distinct().OrderBy(k=>k).SequenceEqual(new[]{4,5,7,11,16,21}),"All six standalone power-item kinds need qualified native contact fixtures.");
            Check(coverage.cases.SelectMany(c=>c.itemExpectations).Any(e=>e.sourceHoldFor>.045f),"Sibling consumed powers need an explicit native-qualified anticipation-hold witness.");
            Check(new[]{-1,1}.All(direction=>coverage.cases.Where(c=>c.component&&c.caseType=="one_cell").SelectMany(c=>c.expectations).Any(e=>e.direction==direction&&Math.Abs(e.toX-e.fromX)==1)),"Current native-qualified one_cell components in both directions required.");
            string folder=Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_ANDROID_OUTPUT");
            if(!string.IsNullOrEmpty(folder)){Directory.CreateDirectory(folder);File.WriteAllText(Path.Combine(folder,"ProbePreflight.json"),JsonUtility.ToJson(report,true));}
            Debug.Log($"PASS_LEVEL51_PROBE_PREFLIGHT checks={report.checks} routes={report.routes} actions={report.actions} fixtures={report.fixtures} fixtureActions={report.fixtureActions}");
        }
        static void Recover(ref BoardModel board,LevelData definition,Action<bool,string> check) {
            var state=board.Checkpoint();var restored=BoardModel.FromCheckpoint(definition,JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(state)));
            check(CampaignReplayRules.Fingerprint(board)==CampaignReplayRules.Fingerprint(restored)&&state.random==restored.Checkpoint().random,"Compiled checkpoint/RNG diverged.");board=restored;
        }
    }
}
#endif
