#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class ComboObstacleAudit301To400
    {
        static readonly int[] PowerKinds = {4, 5, 7, 11, 16, 21};
        static readonly HashSet<string> FlightGoals = new HashSet<string> {
            "crownlion","diamondcase","stormbell","riverfish","lockergem","volt","sculpture","launcher"
        };
        sealed class Observation { public int count, seed, turn, x, y; }
        sealed class Audit
        {
            public readonly SortedDictionary<string,Observation> events = new SortedDictionary<string,Observation>(StringComparer.Ordinal);
            public readonly List<string> failures = new List<string>();
            public readonly List<string> pairCases = new List<string> {"level,seed,window,turn,kindA,kindB,ax,ay,bx,by,before,after,status"};
            public int routes, naturalMoves, naturalCombos, fixtures, restores;
            public string mode, pair, phase;
            public int level, seed, turn;

            public void Record(string family,string effect,int x=-1,int y=-1)
            {
                string key = string.Join(",",level,mode,pair,phase,family,effect);
                if (!events.TryGetValue(key,out var e))
                    events[key]=e=new Observation {seed=seed,turn=turn,x=x,y=y};
                e.count++;
            }

            public void Check(bool ok,string detail)
            {
                if (!ok) throw new InvalidOperationException(detail);
            }
        }

        static bool Obstacle(Piece p) => p.family!="gem" && p.family!="power";
        static string Pair(int a,int b) => Math.Min(a,b)+"+"+Math.Max(a,b);
        static bool Timed(float t) => !float.IsNaN(t) && !float.IsInfinity(t) && t>=0;

        public static void Run()
        {
            string output = Environment.GetEnvironmentVariable("HOTR_COMBO_OBSTACLE_OUTPUT");
            if (string.IsNullOrEmpty(output)) throw new ArgumentException("Set HOTR_COMBO_OBSTACLE_OUTPUT to the expanded route directory.");
            var log=new Audit();
            for (int level=301; level<=400; level++)
            {
                log.level=level;
                string chapter = $"C{(level-1)/50+1:00}_L{level}";
                var data=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Application.dataPath,$"HeartOfTheRain/M47/Data/Levels/{chapter}.json")));
                var standard=LoadRoute(output,$"Level{level}");
                foreach (var replay in new[] {standard}.Concat(data.retryOpeningSeeds.Select(seed=>LoadRoute(output,$"Level{level}-{seed}"))))
                {
                    try { PlayRoute(log,data,replay); }
                    catch (Exception ex) { log.failures.Add($"{level} route {replay.seed} turn {log.turn}: {ex}"); }
                }
                int ordinal=0;
                var baseline=new BoardModel(data,(uint)standard.seed);
                int baselineTurn=0;
                for (int window=0;window<3;window++)
                {
                    int start=standard.actions.Length*window/3;
                    while (baselineTurn<start)
                        log.Check(CampaignReplayRules.Apply(baseline,standard.actions[baselineTurn++],out _,out string error),error);
                    var opening=baseline.Checkpoint();
                    for (int a=0;a<PowerKinds.Length;a++)
                        for (int b=a;b<PowerKinds.Length;b++)
                        {
                            try { CheckPair(log,data,standard,opening,PowerKinds[a],PowerKinds[b],ordinal++,window); }
                            catch (Exception ex) { log.failures.Add($"{level} fixture {PowerKinds[a]}+{PowerKinds[b]} window {window} turn {log.turn}: {ex}"); }
                        }
                }
                if (level%10==0) Debug.Log($"COMBO_OBSTACLE_PROGRESS level={level} routes={log.routes} pairs={log.fixtures} faults={log.failures.Count}");
            }
            File.WriteAllLines(Path.Combine(output,"ObstacleEvents.csv"),new[] {"level,source,pair,phase,family,event,events,firstSeed,firstTurn,x,y"}.Concat(
                log.events.Select(e=>$"{e.Key},{e.Value.count},{e.Value.seed},{e.Value.turn},{e.Value.x},{e.Value.y}")));
            File.WriteAllLines(Path.Combine(output,"Failures.txt"),log.failures);
            File.WriteAllLines(Path.Combine(output,"PairCases.csv"),log.pairCases);
            var totals=$"routes={log.routes} moves={log.naturalMoves} naturalCombos={log.naturalCombos} pairFixtures={log.fixtures} restores={log.restores} faults={log.failures.Count}";
            Debug.Log("COMBO_OBSTACLE_TOTALS "+totals);
            if (log.failures.Count>0) throw new InvalidOperationException(totals+"\n"+log.failures[0]);
            // These dedicated regressions check eligibility/blocked actions, replenishment,
            // release paths and saved state in addition to the naturally encountered events.
            ChapterFourObstacleVerification.Run();
            ChapterFiveGardenVerification.Run();
            ChapterSixObstacleVerification.Run();
            ChapterSevenObstacleVerification.Run();
            ChapterEightObstacleReview.Run();
            var catalog=new TextAsset[400];
            foreach (int n in new[] {360,370}) catalog[n-1]=UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/HeartOfTheRain/M47/Data/Levels/C08_L{n}.json");
            ChapterEightObstacleReview.VerifyProductionVaults(catalog);
            ChapterEightObstacleReview.VerifyProductionCartSpill(JsonUtility.FromJson<LevelData>(File.ReadAllText(
                Path.Combine(Application.dataPath,"HeartOfTheRain/M47/Data/Levels/C08_L363.json"))));
            RunReferenceTargets();
            Debug.Log("COMBO_OBSTACLE_NATIVE_OK "+totals);
        }

        public static void RunReferenceTargets()
        {
            string output=Environment.GetEnvironmentVariable("HOTR_COMBO_OBSTACLE_OUTPUT");
            var log=new Audit();
            var receipts=new List<string>{"level,seed,turn,kindA,kindB,ax,ay,bx,by,goal,beforeCount,afterCount,beforeFingerprint,afterFingerprint"};
            // These two HUD reductions are each visible on one original recording.
            // Exercise the same pair on that authored level, including both Rocket axes.
            foreach (var target in new[]{(350,9,2,2,11,3,2,21,"laser"),(335,15,6,4,4,6,5,11,"watchlantern"),(335,15,6,4,5,6,5,11,"watchlantern")})
            {
                var (level,prefix,ax,ay,kindA,bx,by,kindB,goal)=target;
                var route=LoadRoute(output,$"Level{level}");
                var data=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Application.dataPath,
                    $"HeartOfTheRain/M47/Data/Levels/C{(level-1)/50+1:00}_L{level}.json")));
                var board=new BoardModel(data,(uint)route.seed);
                foreach (var move in route.actions.Take(prefix))
                    log.Check(CampaignReplayRules.Apply(board,move,out _,out string error),error);
                log.Check(board.InjectReviewPower(ax,ay,kindA) && board.InjectReviewPower(bx,by,kindB),"Reference pair placement failed.");
                var before=board.Snapshot();
                string fingerprint=CampaignReplayRules.Fingerprint(board);
                int count=board.Goals[goal];
                log.mode="Reference target";log.pair=Pair(kindA,kindB);
                log.level=level;log.seed=route.seed;log.turn=board.Turn+1;
                var result=board.Swap(ax,ay,bx,by);
                Inspect(log,board,before,result,BoardModel.Combo(kindA,kindB));
                log.Check(board.Goals[goal]==count-1,"Expected a single delivery of "+goal);
                receipts.Add(string.Join(",",level,route.seed,log.turn,kindA,kindB,ax,ay,bx,by,goal,count,board.Goals[goal],fingerprint,CampaignReplayRules.Fingerprint(board)));
            }
            File.WriteAllLines(Path.Combine(output,"ReferencePairGoals.csv"),receipts);
            Debug.Log("COMBO_OBSTACLE_REFERENCE_GOALS_OK L350 Rain Seeker + Bomb reduced Lasers; L335 Rain Seeker + either Rocket reduced Watch Lanterns.");
        }

        static CampaignReplay LoadRoute(string output,string name) =>
            JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(Path.Combine(output,"Routes",name+".json")));

        static void PlayRoute(Audit audit,LevelData data,CampaignReplay route)
        {
            audit.mode="Winning route"; audit.seed=route.seed;
            var board=new BoardModel(data,(uint)route.seed);
            foreach (var move in route.actions)
            {
                var from=board.At(move.ax,move.ay);
                var to=move.kind=="swap" ? board.At(move.bx,move.by) : null;
                bool combo=from?.family=="power" && to?.family=="power";
                int kind=combo ? BoardModel.Combo(from.power,to.power) : -1;
                audit.pair=combo ? Pair(from.power,to.power) : "none";
                audit.turn=board.Turn+1;
                var before=board.Snapshot();
                audit.Check(CampaignReplayRules.Apply(board,move,out var result,out string error),error);
                Inspect(audit,board,before,result,kind);
                if (combo) audit.naturalCombos++;
                audit.naturalMoves++;
            }
            audit.Check(board.Status=="Won" && board.Goals.Values.All(v=>v==0),"Route did not clear all goals.");
            audit.routes++;
        }

        static List<(Piece a,Piece b)> Available(BoardModel board)
        {
            var pairs=new List<(Piece,Piece)>();
            foreach (var tile in board.Pieces.Values.Where(p=>p.family=="gem").OrderBy(p=>p.y).ThenBy(p=>p.x))
            {
                var right=board.At(tile.x+1,tile.y);
                var up=board.At(tile.x,tile.y+1);
                if (right?.family=="gem") pairs.Add((tile,right));
                if (up?.family=="gem") pairs.Add((tile,up));
            }
            return pairs;
        }

        static void CheckPair(Audit audit,LevelData data,CampaignReplay route,BoardCheckpoint opening,int kindA,int kindB,int ordinal,int window)
        {
            audit.mode="Placed pair";audit.seed=route.seed;audit.pair=Pair(kindA,kindB);
            var board=BoardModel.FromCheckpoint(data,opening);
            int prefix=board.Turn;
            while (true)
            {
                var pairs=Available(board);
                for (int i=0;i<pairs.Count;i++)
                {
                    var (a,b)=pairs[(i+ordinal*7+data.globalLevel)%pairs.Count];
                    var test=BoardModel.FromCheckpoint(data,board.Checkpoint());
                    audit.Check(test.InjectReviewPower(a.x,a.y,kindA) && test.InjectReviewPower(b.x,b.y,kindB),"Cannot place test pair.");
                    if (!test.CanActivatePower(test.At(a.x,a.y)) || !test.CanActivatePower(test.At(b.x,b.y))) continue;
                    audit.turn=test.Turn+1;
                    var before=test.Snapshot();
                    string start=CampaignReplayRules.Fingerprint(test);
                    var result=test.Swap(a.x,a.y,b.x,b.y);
                    audit.Check(result.accepted,result.reason);
                    Inspect(audit,test,before,result,BoardModel.Combo(kindA,kindB));
                    audit.pairCases.Add(string.Join(",",data.globalLevel,route.seed,window,audit.turn,kindA,kindB,a.x,a.y,b.x,b.y,start,CampaignReplayRules.Fingerprint(test),test.Status));
                    audit.fixtures++;
                    return;
                }
                audit.Check(prefix<route.actions.Length,"No playable neighboring cells available.");
                audit.Check(CampaignReplayRules.Apply(board,route.actions[prefix++],out _,out string error),error);
            }
        }

        static void Inspect(Audit audit,BoardModel board,BoardSnapshot before,TurnResult result,int combination)
        {
            audit.Check(result.accepted && board.Moves==before.moves-1 && board.Turn==before.turn+1,"Unexpected turn or move cost.");
            audit.Check(board.Status=="Playing" || board.Status=="Won" || board.Status=="Out of moves","Unexpected outcome "+board.Status);
            var merged=combination<0 ? null : result.steps.First(s=>s.powerPlan!=null);
            audit.Check(merged==null || merged.powerPlan.kind==combination,"Input resolved a different combination.");
            if (combination==BoardModel.DoubleGoldenSeekerCombo)
            {
                var group=merged.powerPlan.goldenGroups.Single();
                audit.Check(group.goldenCreated==5 && group.flightCount==(merged.powerPlan.flights?.Length??0) &&
                    group.flightCount<=5,"Double Golden Seeker spawn and target counts disagree.");
            }
            bool validCell(int x,int y) => x>=0 && x<board.Level.columns && y>=0 && y<board.Level.rows && board.Active.Contains(y*board.Level.columns+x);
            int key(Cell p) => p.y*board.Level.columns+p.x;
            var covered=new HashSet<int>((before.coveredFloorCells??Array.Empty<Cell>()).Select(key));
            foreach (var step in result.steps)
            {
                audit.phase=step==merged ? "merged power" : combination>=0 ? "other step in combo turn" : "ordinary move";
                foreach (var d in step.damage)
                {
                    audit.Check(Timed(d.time) && validCell(d.x,d.y),"Invalid damage time or cell.");
                    audit.Record(d.family,d.beforeCoverHP>d.afterCoverHP?"cover damage":"hit",d.x,d.y);
                    if (d.family=="stormbell" || d.family=="crownlion" || d.family=="diamondcase")
                        audit.Check(d.beforeHP==d.afterHP+1,"Unexpected "+d.family+" damage stage.");
                }
                var bellHits=step.damage.Where(d=>d.family=="stormbell").ToArray();
                audit.Check(bellHits.GroupBy(d=>(d.id,d.activation)).All(g=>g.Count()==1),"Bell footprint counted more than once for the same activation.");
                foreach (var gone in step.removed.Where(r=>Obstacle(r.piece))) audit.Record(gone.piece.family,"removed",gone.piece.x,gone.piece.y);
                foreach (var made in step.created.Where(Obstacle)) audit.Record(made.family,"created",made.x,made.y);
                foreach (var goal in step.collections)
                {
                    audit.Check(goal.amount>0 && Timed(goal.launch) && Timed(goal.arrival) && goal.arrival>=goal.launch,"Invalid "+goal.family+" goal flight.");
                    audit.Record(goal.family,"goal flight",goal.x,goal.y);
                }
                if (step.emissions!=null) foreach (var e in step.emissions)
                {
                    audit.Check(e.sourceId>0 && Timed(e.contact) && Timed(e.launch) && Timed(e.arrival) &&
                        e.contact<=e.launch && e.launch<=e.arrival && validCell(e.x,e.y),"Invalid "+e.payload+" emission.");
                    audit.Record(e.payload.ToString(),"emission",e.x,e.y);
                }
                if (board.Goals.ContainsKey("floor"))
                {
                    audit.Check(covered.SetEquals((step.before.coveredFloorCells??Array.Empty<Cell>()).Select(key)),"Floor continuity failed before "+step.kind);
                    foreach (var cell in step.floorChanges)
                    {
                        audit.Check(validCell(cell.x,cell.y) && Timed(cell.time) && covered.Add(key(cell)),"Duplicate or invalid floor event in "+step.kind);
                        audit.Record(board.Level.soilMode?"soil":"syrup","coverage",cell.x,cell.y);
                    }
                    audit.Check(covered.SetEquals((step.after.coveredFloorCells??Array.Empty<Cell>()).Select(key)),"Floor continuity failed after "+step.kind);
                }
                if (step.petalChanges!=null) foreach (var p in step.petalChanges)
                    audit.Record("petal",p.placed?"planted":p.swept?"swept":"cleared",p.x,p.y);
                foreach (var stop in step.laserInterceptions) audit.Record("laser","intercepted power");
                foreach (var power in step.after.pieces.Where(p=>p.family=="power" && p.CameraBound &&
                    !step.before.pieces.Any(old=>old.id==p.id && old.CameraBound)))
                    audit.Record("camera","bound power",power.x,power.y);
                if (step.turtleRoll!=null) audit.Record("millcart","rolled",step.turtleRoll.fromX,step.turtleRoll.row);
                foreach (var goal in step.before.goals)
                {
                    int remaining=step.after.goals.First(g=>g.family==goal.family).count;
                    if (goal.count>remaining) audit.Record(goal.family,"goal decreased");
                    audit.Check(remaining>=0,"Negative goal "+goal.family);
                }
            }
            if (before.diamondKeyCells!=null)
                audit.Check(before.diamondKeyCells.Length-(board.Snapshot().diamondKeyCells?.Length??0)==result.steps.Sum(s=>s.damage.Count(d=>d.family=="diamondkey")),"Rain Key counted twice or missed.");
            foreach (var goal in before.goals.Where(g=>FlightGoals.Contains(g.family)))
            {
                int collected=result.steps.Sum(s=>s.collections.Where(c=>c.family==goal.family).Sum(c=>c.amount));
                audit.Check(goal.count-board.Goals[goal.family]==collected,"Goal count and flights disagree for "+goal.family);
            }
            if (board.Goals.ContainsKey("floor")) audit.Check(board.Goals["floor"]==board.Active.Count-board.CoveredFloor.Count,"Floor coverage and goal disagree.");
            if (board.Goals.ContainsKey("petal")) audit.Check(board.Goals["petal"]==board.Petals.Count,"Petal layer and goal disagree.");
            var checkpoint=board.Checkpoint();
            var restored=BoardModel.FromCheckpoint(board.Level,checkpoint);
            audit.Check(JsonUtility.ToJson(checkpoint)==JsonUtility.ToJson(restored.Checkpoint()),"Checkpoint changed an obstacle, RNG, goal or pending supply.");
            audit.restores++;
        }
    }
}
#endif
