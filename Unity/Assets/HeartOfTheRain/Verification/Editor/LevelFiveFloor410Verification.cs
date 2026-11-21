#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.App.PreLevel;
using UnityEditor;
using UnityEngine;
namespace HeartOfTheRain.Verification {
    public static class LevelFiveFloor410Verification {
        [Serializable] public sealed class Move {public string kind,label;public int ax,ay,bx,by,expectedGoal;public bool knownGoal;}
        [Serializable] public sealed class Route {public Move[] path;}
        [Serializable] sealed class Row {public int action,moves,unpainted,covered,powerKind,referenceGoal;public bool accepted;public string reason;}
        [Serializable] sealed class Trial {public int trial,actions,moves,remaining;public string status;}
        [Serializable] sealed class Report {public string status="RUNNING",error="",scope="Native Unity Level 5 model, floor timing, checkpoints and bounded ordinary-action paths. No device rendering, full reference parity or human balance claim.";public List<string> checks=new List<string>();public List<Row> referenceMoves=new List<Row>();public List<Trial> trials=new List<Trial>();public int routeActions,routeMovesLeft,firstPower,secondRemaining;public Cell[] referenceFirstCovered;}
        static Report report;
        static void Need(bool condition,string label){if(!condition)throw new InvalidOperationException(label);report.checks.Add(label);}
        static TurnResult Execute(BoardModel b,Move m)=>m.kind=="tap"?b.Tap(m.ax,m.ay):b.Swap(m.ax,m.ay,m.bx,m.by);
        static IEnumerable<Move> Options(BoardModel b){foreach(var p in b.Pieces.Values.Where(p=>p.family=="power").OrderBy(p=>p.id))yield return new Move{kind="tap",ax=p.x,ay=p.y};foreach(var s in b.LegalSwaps())yield return new Move{kind="swap",ax=s[0].x,ay=s[0].y,bx=s[1].x,by=s[1].y};}
        static void Validate(BoardModel b,TurnResult turn,string label){
            Need(turn.accepted,label+" accepted");b.Validate();Need(b.Pieces.Count==59&&b.Pieces.Values.All(p=>b.Inside(p.x,p.y)),label+" settled board is occupied inside its mask");
            foreach(var phase in turn.steps){var before=new HashSet<int>((phase.before.coveredFloorCells??Array.Empty<Cell>()).Select(c=>b.Key(c.x,c.y)));var after=new HashSet<int>((phase.after.coveredFloorCells??Array.Empty<Cell>()).Select(c=>b.Key(c.x,c.y)));
                Need(before.IsSubsetOf(after)&&after.IsSubsetOf(b.Active)&&phase.after.goals.Single(g=>g.family=="floor").count==59-after.Count,label+" "+phase.kind+" exact monotonic floor");
                Need(phase.floorChanges.All(c=>b.Inside(c.x,c.y)&&c.time>=0),label+" "+phase.kind+" timed cells stay inside");
            }
            var state=b.Checkpoint();var copy=BoardModel.FromCheckpoint(b.Level,state);Need(JsonUtility.ToJson(copy.Checkpoint())==JsonUtility.ToJson(state),label+" exact checkpoint roundtrip");
        }
        public static void Run(){string output=Environment.GetEnvironmentVariable("HOTR_REVIEW410_NATIVE_OUTPUT");if(string.IsNullOrEmpty(output)||!Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Explicit E: output required");report=new Report();int exit=1;
            try{
                var assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");var levels=assets.levels.Select(a=>JsonUtility.FromJson<LevelData>(a.text)).ToArray();var level=levels[4];
                Need(level.globalLevel==5&&level.columns==9&&level.rows==11&&level.activeCells.Length==59,"Level 5 9x11 / 59-cell diamond");int[] widths={1,3,5,7,9,9,9,7,5,3,1};Need(Enumerable.Range(0,11).All(y=>level.activeCells.Count(c=>c.y==y)==widths[y]),"All eleven reference row widths match");
                Need(level.movesProposal==25&&level.goals.Length==1&&level.goals[0].family=="floor"&&level.goals[0].count==58,"25 moves and 58 uncovered targets");Need(level.coveredFloorCells.Length==1&&level.coveredFloorCells[0].x==4&&level.coveredFloorCells[0].y==4&&!level.soilMode,"Reference seed at (4,4), spreading floor rather than Soil");
                Need(level.initialTiles.Length==59&&level.obstacles.Length==0&&level.activeColors.Length==4&&level.initialTiles.All(t=>RegularTiles402.Contains(t.color)),"Four regular tile types, no body obstacle");Need(level.floorTransportVersion==1,"Approved floor contact rules active for Level 5");Need(ObstacleIntroductionRules.Plan(level,levels,4,false,false).Length==0,"Floor introduction is not repeated after Level 4");
                var model=new BoardModel(level,4);model.ValidateCampaignOpening();var first=model.Swap(4,6,4,5);Validate(model,first,"Guided square");report.firstPower=model.Pieces.Values.Where(p=>p.family=="power").Select(p=>p.power).DefaultIfEmpty(-1).First();report.referenceFirstCovered=model.Snapshot().coveredFloorCells;
                Need(model.Moves==24&&model.Goals["floor"]==55&&report.firstPower==11,"Guided square leaves 24/55 and creates current Rain Seeker");
                var saved=model.Checkpoint();var seeker=model.At(4,4);Need(seeker!=null&&seeker.family=="power"&&seeker.power==11,"Created seeker settles at reference target (4,4)");var second=model.Tap(4,4);Validate(model,second,"Created seeker tap");report.secondRemaining=model.Goals["floor"];
                var restored=BoardModel.FromCheckpoint(level,saved);var resumed=restored.Tap(4,4);Need(resumed.accepted&&JsonUtility.ToJson(restored.Checkpoint())==JsonUtility.ToJson(model.Checkpoint()),"Seeker target and floor are deterministic after reload");
                var refMoves=JsonUtility.FromJson<Route>(File.ReadAllText(Path.Combine(Path.GetDirectoryName(output),"ReferenceMoves.json")));model=new BoardModel(level,4);foreach(var m in refMoves.path){var turn=Execute(model,m);report.referenceMoves.Add(new Row{action=report.referenceMoves.Count+1,moves=model.Moves,unpainted=model.Goals["floor"],covered=model.CoveredFloor.Count,powerKind=model.At(4,4)?.power??-1,referenceGoal=m.knownGoal?m.expectedGoal:-1,accepted=turn.accepted,reason=turn.reason});if(!turn.accepted)break;}
                model=new BoardModel(level,4);Need(model.InjectReviewPower(1,4,4),"Pickup fixture created");var pickup=model.Tap(1,4);Validate(model,pickup,"Clean-origin rocket pickup");var covered=pickup.steps.First(s=>s.kind=="power").after.coveredFloorCells;Need(covered.Length==5&&covered.All(c=>c.y==4&&c.x>=4),"Level 5 ray carries floor only after contact");
                var priorText=Resources.Load<TextAsset>("HOTR_LegacyLevels410/C01_L005");Need(priorText,"Exact Level 5 predecessor exists");var prior=VersionedLevel117.Resolve(assets,5,ProfileJson.Hash(priorText.text));Need(prior.floorTransportVersion==0&&VersionedLevel117.ResolveGraphics(assets,5,ProfileJson.Hash(priorText.text))==null,"Old Level 5 attempts retain prior rules and geometry");var oldModel=new BoardModel(prior,4);oldModel.InjectReviewPower(1,4,4);Need(oldModel.Tap(1,4).steps.First(s=>s.kind=="power").after.coveredFloorCells.Length==1,"Predecessor behavior remains source-only");
                List<Move> chosen=null;int chosenMoves=-1;
                for(int trial=0;trial<8;trial++){
                    var b=new BoardModel(level,4);var path=new List<Move>();var random=new System.Random(41000+trial);
                    foreach(var prefix in new[]{new Move{kind="swap",ax=4,ay=6,bx=4,by=5},new Move{kind="tap",ax=4,ay=4}}){Validate(b,Execute(b,prefix),"Trial "+trial+" prefix "+path.Count);path.Add(prefix);}
                    while(b.Status=="Playing"&&path.Count<25){var checkpoint=b.Checkpoint();Move best=null;double score=double.NegativeInfinity;
                        foreach(var option in Options(b)){var projected=BoardModel.FromCheckpoint(level,checkpoint);var turn=Execute(projected,option);if(!turn.accepted||projected.Status=="Engine fault"||projected.Status=="Resolution limit")continue;double candidate=(b.Goals["floor"]-projected.Goals["floor"])*100+projected.Pieces.Values.Count(p=>p.family=="power")*8+random.NextDouble()*(trial%2==0?1:35);if(projected.Status=="Won")candidate+=100000;if(candidate>score){score=candidate;best=option;}}
                        Need(best!=null,"Bounded trial has a legal ordinary action");Validate(b,Execute(b,best),"Trial "+trial+" action "+(path.Count+1));path.Add(best);
                    }
                    report.trials.Add(new Trial{trial=trial,actions=path.Count,moves=b.Moves,remaining=b.Goals["floor"],status=b.Status});Need(b.Status=="Won"||b.Status=="Out of moves","Trial ends normally");if(b.Status=="Won"&&(chosen==null||path.Count<chosen.Count)){chosen=path;chosenMoves=b.Moves;}
                }
                Need(chosen!=null,"Default-seed route with guided square and seeker tap clears Level 5");report.routeActions=chosen.Count;report.routeMovesLeft=chosenMoves;
                var replay=new BoardModel(level,4);foreach(var m in chosen)Validate(replay,Execute(replay,m),"Final checked route "+replay.Turn);Need(replay.Status=="Won"&&replay.CoveredFloor.Count==59&&replay.Moves==chosenMoves,"Selected route replays to exact full coverage");File.WriteAllText(Path.Combine(Path.GetDirectoryName(output),"CheckedRoute.json"),JsonUtility.ToJson(new Route{path=chosen.ToArray()},true));report.status="PASS_LEVEL5_NATIVE410";exit=0;
            }catch(Exception e){report.status="FAIL_LEVEL5_NATIVE410";report.error=e.ToString();}
            Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllText(output,JsonUtility.ToJson(report,true));Debug.Log(report.status+" "+report.error);EditorApplication.Exit(exit);
        }
    }
}
#endif
