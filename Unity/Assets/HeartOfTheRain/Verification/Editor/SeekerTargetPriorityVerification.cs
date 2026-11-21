#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class SeekerTargetPriorityVerification {
        const int Rain=11, Gold=16, Rocket=4, Bomb=21, Orb=7;
        const int Width=9, Moves=20;
        static readonly int[] Colors={1,2,4,5};
        static readonly Vector2Int Origin=new Vector2Int(4,4), Partner=new Vector2Int(5,4);
        static readonly Vector2Int[] Crates={new Vector2Int(2,3),new Vector2Int(7,6)};
        static readonly Vector2Int[] OtherPowers={new Vector2Int(2,7),new Vector2Int(7,2)};

        [Serializable] sealed class Report {
            public string status="FAIL_NATIVE_SEEKER_TARGET_PRIORITY", error="";
            public int checks;
            public List<Scenario> scenarios=new List<Scenario>();
        }

        [Serializable] sealed class Scenario {
            public string name;
            public Vector2Int[] landings;
        }

        public static void Run() {
            string output=Environment.GetEnvironmentVariable("HOTR_SEEKER_TARGET_OUTPUT");
            if(string.IsNullOrWhiteSpace(output)||!Path.IsPathRooted(output)||
               !Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase)) {
                Debug.LogError("An E: JSON path in HOTR_SEEKER_TARGET_OUTPUT is required.");
                EditorApplication.Exit(1);
                return;
            }
            var report=new Report();
            try {
                foreach(int kind in new[]{Rain,Gold}) {
                    TestTap(kind,true,report);
                    TestTap(kind,false,report);
                    TestNoLanding(kind,report);
                }
                foreach(int kind in new[]{Rain,Gold})
                    foreach(int partner in new[]{Rocket,Bomb,Rain,Orb})
                        TestCombo(kind,partner,report);
                TestLockedSafe(report);
                TestExposedSoil(report);
                TestAlreadyQueuedPower(report);
                TestUnsupportedCombo(report);
                report.status="PASS_NATIVE_SEEKER_TARGET_PRIORITY";
            } catch(Exception error) {
                report.error=error.ToString();
                Debug.LogError(report.error);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.WriteAllText(output,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status.StartsWith("PASS",StringComparison.Ordinal)?0:1);
        }

        static void TestTap(int kind,bool obstacles,Report report) {
            var level=Fixture(obstacles?Crates.Select(Crate).ToArray():Array.Empty<ObstacleCell>());
            var board=new BoardModel(level);
            AddPower(board,Origin,kind,report);
            AddPower(board,OtherPowers[0],Rocket,report);
            AddPower(board,OtherPowers[1],Bomb,report);
            int source=board.At(Origin.x,Origin.y).id;
            var restored=BoardModel.FromCheckpoint(level,board.Checkpoint());
            var turn=board.Tap(Origin.x,Origin.y);
            string label=kind==Rain?"Rain Seeker":"Gold Seeker";
            label+=obstacles?" prioritizes obstacles":" chains existing powers";
            var step=FirstPower(board,turn,kind,label,report);
            var flights=Flights(step.powerPlan);
            var landings=Record(label,flights,report);
            var expected=obstacles?Crates:OtherPowers;
            Need(flights.Length==(kind==Rain?1:2)&&landings.All(expected.Contains),label+" lands on the right category",report);
            foreach(var flight in flights) {
                var piece=step.before.pieces.Single(p=>p.x==flight.targetX&&p.y==flight.targetY);
                if(obstacles) {
                    Need(step.damage.Any(d=>d.id==piece.id&&d.time>=flight.start+flight.travel-.0001f),
                        label+" applies damage at the selected obstacle",report);
                } else {
                    var chained=turn.steps.Where(s=>s.removed.Any(r=>r.cause=="source"&&r.piece.id==piece.id)).ToArray();
                    Need(chained.Length==1&&chained[0].triggerOriginId==source&&
                         Math.Abs(chained[0].triggerTime-flight.start-flight.travel)<.0001f,
                         label+" queues the selected power once at landing",report);
                }
            }
            var replay=FirstPower(restored,restored.Tap(Origin.x,Origin.y),kind,label+" after reload",report);
            Need(Flights(replay.powerPlan).Select(Target).SequenceEqual(landings)&&
                 JsonUtility.ToJson(restored.Checkpoint())==JsonUtility.ToJson(board.Checkpoint()),
                 label+" replays the same selection and settled state from a save",report);
        }

        static void TestCombo(int kind,int partnerKind,Report report) {
            var obstacles=Crates.Select(Crate).ToArray();
            // The only Sun cells sit in one corner. Their launch crosses leave
            // both crates and powers available to the converted orb seekers.
            var sparse=partnerKind==Orb?new[]{Origin,Partner,OtherPowers[0],OtherPowers[1],
                new Vector2Int(0,0),new Vector2Int(1,0),new Vector2Int(2,0),new Vector2Int(3,0),
                new Vector2Int(8,0),new Vector2Int(0,7),new Vector2Int(7,8)}:null;
            var level=Fixture(obstacles,occupied:sparse);
            if(sparse!=null)foreach(var tile in level.initialTiles)tile.color=tile.y==0&&tile.x<4?4:Colors[(tile.x+2*tile.y)%2];
            var board=new BoardModel(level);
            AddPower(board,Origin,kind,report);
            AddPower(board,Partner,partnerKind,report);
            AddPower(board,OtherPowers[0],Rocket,report);
            AddPower(board,OtherPowers[1],Bomb,report);
            int combo=BoardModel.Combo(kind,partnerKind);
            string label="Seeker combination "+combo;
            var step=FirstPower(board,board.Swap(Origin.x,Origin.y,Partner.x,Partner.y),combo,label,report);
            var flights=Flights(step.powerPlan);
            var landings=Record(label,flights,report);
            int expected=combo==12||combo==13?1:combo==14?3:combo==15||combo==19?4:combo==20?7:2;
            Need(flights.Length==expected,label+" preserves its eligible flight count",report);
            Need(landings.Count(Crates.Contains)==Math.Min(expected,Crates.Length),
                label+" uses obstacle landings first",report);
            Need(landings.Count(OtherPowers.Contains)==Math.Min(Math.Max(0,expected-Crates.Length),OtherPowers.Length),
                label+" uses available power landings before regular tiles",report);
            if(combo==17)Need(landings.Select(p=>p.y).Distinct().Count()==flights.Length,
                label+" preserves separate horizontal Rocket lanes",report);
        }

        static void TestNoLanding(int kind,Report report) {
            var crate=new Vector2Int(4,5);
            var jar=new Vector2Int(8,8);
            var level=Fixture(new[]{Crate(crate),new ObstacleCell{x=jar.x,y=jar.y,family="pail",hp=1}},
                active:new[]{Origin,crate,jar});
            var board=new BoardModel(level);
            AddPower(board,Origin,kind,report);
            var step=FirstPower(board,board.Tap(Origin.x,Origin.y),kind,"Masked no-target case",report);
            var landings=Record("Masked no-target case "+kind,Flights(step.powerPlan),report);
            Need(landings.Length==0,"No flight targets the launch cross, delivery jar or inactive cells",report);
            Need(step.damage.Count==1&&step.damage[0].family=="crate"&&step.damage[0].x==crate.x&&
                 step.damage[0].y==crate.y,"Takeoff still hits the adjacent crate once",report);
        }

        static void TestLockedSafe(Report report) {
            var board=new BoardModel(Fixture(new[]{new ObstacleCell{x=4,y=4,family="safe",hp=20,color=2}}));
            var source=new Vector2Int(2,2);
            var target=new Vector2Int(2,4);
            AddPower(board,source,Rain,report);
            AddPower(board,target,Rocket,report);
            var step=FirstPower(board,board.Tap(source.x,source.y),Rain,"Locked Safe",report);
            Need(Record("Locked Safe",Flights(step.powerPlan),report).SequenceEqual(new[]{target}),
                "The seeker skips a color-locked Safe body and activates the available power",report);
        }

        static void TestExposedSoil(Report report) {
            var target=new Vector2Int(5,6);
            var level=Fixture(Array.Empty<ObstacleCell>());
            level.soilMode=true;
            level.coveredFloorCells=level.activeCells.Where(c=>c.x!=target.x||c.y!=target.y).ToArray();
            level.goals=new[]{new Goal{family="floor",count=1}};
            var board=new BoardModel(level);
            AddPower(board,Origin,Rain,report);
            AddPower(board,OtherPowers[0],Rocket,report);
            var step=FirstPower(board,board.Tap(Origin.x,Origin.y),Rain,"Exposed Soil",report);
            Need(Record("Exposed Soil",Flights(step.powerPlan),report).SequenceEqual(new[]{target})&&
                 step.after.goals.Single(g=>g.family=="floor").count==0,
                 "A soil-clearing impact aims at the soil and reduces the goal",report);
        }

        static void TestAlreadyQueuedPower(Report report) {
            var source=new Vector2Int(0,4);
            var seeker=new Vector2Int(2,4);
            var bomb=new Vector2Int(8,4);
            var target=new Vector2Int(2,6);
            var board=new BoardModel(Fixture(Array.Empty<ObstacleCell>()));
            AddPower(board,source,Rocket,report);
            AddPower(board,seeker,Rain,report);
            AddPower(board,bomb,Bomb,report);
            AddPower(board,target,Rocket,report);
            int sourceId=board.At(source.x,source.y).id;
            int bombId=board.At(bomb.x,bomb.y).id;
            var turn=board.Tap(source.x,source.y);
            FirstPower(board,turn,Rocket,"Already queued power",report);
            var rain=turn.steps.Single(s=>s.powerPlan?.kind==Rain);
            Need(rain.before.pieces.Any(p=>p.id==bombId)&&
                 Record("Already queued power",Flights(rain.powerPlan),report).SequenceEqual(new[]{target}),
                 "Rain chooses the available Rocket while the queued Bomb still occupies its cell",report);
            var firedBomb=turn.steps.Single(s=>s.removed.Any(r=>r.cause=="source"&&r.piece.id==bombId));
            Need(firedBomb.triggerOriginId==sourceId,"The queued Bomb activates once from the original Rocket",report);
        }

        static void TestUnsupportedCombo(Report report) {
            var board=new BoardModel(Fixture(Array.Empty<ObstacleCell>()));
            AddPower(board,Origin,Gold,report);
            AddPower(board,Partner,Gold,report);
            string before=JsonUtility.ToJson(board.Checkpoint());
            Need(!board.Swap(Origin.x,Origin.y,Partner.x,Partner.y).accepted&&before==JsonUtility.ToJson(board.Checkpoint()),
                "Gold plus Gold remains unsupported and spends no move",report);
        }

        static ObstacleCell Crate(Vector2Int point)=>new ObstacleCell{x=point.x,y=point.y,family="crate",hp=2};

        static LevelData Fixture(ObstacleCell[] obstacles,Vector2Int[] active=null,Vector2Int[] occupied=null) {
            active=active??(from y in Enumerable.Range(0,Width) from x in Enumerable.Range(0,Width) select new Vector2Int(x,y)).ToArray();
            var cells=active.Select(p=>new Cell(p.x,p.y)).ToArray();
            var tiles=(occupied??active).Where(p=>!obstacles.Any(o=>o.family=="safe"?
                p.x>=o.x&&p.x<o.x+5&&p.y>=o.y&&p.y<o.y+5:p.x==o.x&&p.y==o.y));
            return new LevelData {
                id="VERIFY_SEEKER_TARGET_PRIORITY",globalLevel=1,columns=Width,rows=Width,movesProposal=Moves,tileSeed=353,
                activeCells=cells,spawnPoints=cells.GroupBy(p=>p.x).Select(column=>column.OrderByDescending(p=>p.y).First()).ToArray(),
                deliveryExits=Array.Empty<Cell>(),initialPowerUps=Array.Empty<OpeningPowerCell>(),
                obstacles=obstacles,activeColors=Colors,
                goals=obstacles.GroupBy(o=>o.family=="safe"?"coin":o.family)
                    .Select(group=>new Goal{family=group.Key,count=group.Key=="coin"?25:group.Count()}).ToArray(),
                initialTiles=tiles.Select(p=>new GemCell{x=p.x,y=p.y,color=Colors[(p.x+2*p.y)%Colors.Length]}).ToArray()
            };
        }

        static void AddPower(BoardModel board,Vector2Int point,int kind,Report report) {
            Need(board.InjectReviewPower(point.x,point.y,kind),"Install power "+kind+" at "+point,report);
        }

        static BoardStep FirstPower(BoardModel board,TurnResult turn,int kind,string label,Report report) {
            Need(turn.accepted&&board.Moves==Moves-1&&board.Status!="Engine fault"&&board.Status!="Resolution limit",label+" settles one legal move",report);
            board.Validate();
            var step=turn.steps.FirstOrDefault(s=>s.powerPlan!=null);
            Need(step!=null&&step.powerPlan.kind==kind,label+" activates the expected plan",report);
            return step;
        }

        static ReviewFlight[] Flights(ReviewPlan plan)=>plan.flight!=null?new[]{plan.flight}:plan.flights??Array.Empty<ReviewFlight>();
        static Vector2Int Target(ReviewFlight flight)=>new Vector2Int(flight.targetX,flight.targetY);

        static Vector2Int[] Record(string name,ReviewFlight[] flights,Report report) {
            var landings=flights.Select(Target).ToArray();
            Need(landings.Distinct().Count()==landings.Length,name+" uses distinct landing cells",report);
            report.scenarios.Add(new Scenario{name=name,landings=landings});
            return landings;
        }

        static void Need(bool okay,string message,Report report) {
            report.checks++;
            if(!okay)throw new InvalidOperationException(message);
        }
    }
}
#endif
