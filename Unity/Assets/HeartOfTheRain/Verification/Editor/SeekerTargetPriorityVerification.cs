#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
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
            public int checks,levels,runs,inputs,seekerActivations,flights;
            public List<Scenario> scenarios=new List<Scenario>();
        }

        [Serializable] sealed class Scenario {
            public string name;
            public Vector2Int[] landings;
        }

        public static void Run() {
            string output=Environment.GetEnvironmentVariable("HOTR_SEEKER_TARGET_OUTPUT");
            if(string.IsNullOrWhiteSpace(output)||!Path.IsPathRooted(output)||
               !Path.GetFullPath(output).StartsWith("F:\\",StringComparison.OrdinalIgnoreCase)) {
                Debug.LogError("An F: JSON path in HOTR_SEEKER_TARGET_OUTPUT is required.");
                EditorApplication.Exit(1);
                return;
            }
            var report=new Report();
            try {
                foreach(int kind in new[]{Rain,Gold}) {
                    TestTap(kind,true,report);
                    TestTap(kind,false,report);
                    TestNoLanding(kind,report);
                    TestEmptySoil(kind,report);
                    TestCameraBinding(kind,report);
                }
                foreach(int kind in new[]{Rain,Gold})
                    foreach(int partner in new[]{Rocket,Bomb,Rain,Orb})
                        TestCombo(kind,partner,report);
                TestLockedSafe(report);
                TestExposedSoil(report);
                TestLastCabinetLight(report);
                TestReservoir414(report);
                TestBlueprint455(report);
                TestAlreadyQueuedPower(report);
                TestCombo(Gold,Gold,report);
                foreach(var axis in new[]{Vector2Int.right,Vector2Int.up})
                    foreach(bool reverse in new[]{false,true})TestDoubleGolden(axis,reverse,report);
                TestDoubleGoldenMasked(report);
                LegalSwapExistenceVerification.CheckDoubleGoldenOnlyMove((ok,label)=>Need(ok,label,report));
                string routes=Environment.GetEnvironmentVariable("HOTR_SEEKER_ROUTES");
                if(!string.IsNullOrEmpty(routes))VerifyRoutes(routes,report);
                report.status="PASS_NATIVE_SEEKER_TARGET_PRIORITY";
            } catch(Exception error) {
                report.error=error.ToString();
                Debug.LogError(report.error);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.WriteAllText(output,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status.StartsWith("PASS",StringComparison.Ordinal)?0:1);
        }

        static void VerifyRoutes(string routes,Report report) {
            bool retries=Environment.GetEnvironmentVariable("HOTR_SEEKER_RETRIES")=="1";
            for(int n=retries?151:1;n<=500;n++){
                string file=$"C{(n-1)/50+1:D2}_L{n:D3}.json";
                var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Application.dataPath,
                    "HeartOfTheRain/M47/Data/Levels",file)));
                if(n==50)PlayerRegressionSuite.CheckedLevel50Replay(level);
                if(retries){
                    foreach(var seed in level.retryOpeningSeeds.Take(2))
                        VerifyRoute(level,Path.Combine(routes,$"Level{n:D3}-{seed}.json"),report);
                }else VerifyRoute(level,Path.Combine(routes,$"Level{n:D3}.json"),report);
                report.levels++;
            }
            Need(report.runs==(retries?700:500),"All campaign paths verified",report);
        }

        static void VerifyRoute(LevelData level,string file,Report report) {
            var run=JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(file));
            int n=level.globalLevel;
            Need(run.level==n&&run.budget==level.movesProposal,"Route "+n,report);
            var board=new BoardModel(level,unchecked((uint)run.seed));
            board.ValidateCampaignOpening();
            foreach(var m in run.actions){
                string label=$"Level {n}, seed {run.seed}, turn {board.Turn+1} {m.kind}";
                Need(board.Status=="Playing"&&CampaignReplayRules.Fingerprint(board)==m.before,label+" before",report);
                var turn=m.kind switch {
                    "tap"=>board.Tap(m.ax,m.ay), "swap"=>board.Swap(m.ax,m.ay,m.bx,m.by),
                    "hammer"=>board.UseFreeOpeningHammer(m.ax,m.ay), "ram"=>board.UseFreeOpeningRam(),
                    "axe"=>board.UseFreeOpeningAxe(), "atlas"=>board.UseFreeOpeningAtlas(),
                    _=>throw new InvalidDataException(label)
                };
                Need(turn.accepted&&CampaignReplayRules.Fingerprint(board)==m.after,label+" after",report);
                report.inputs++;
                foreach(var step in turn.steps){
                    var plan=step.powerPlan;
                    if(plan==null||!(plan.kind>=11&&plan.kind<=20||plan.kind==BoardModel.DoubleGoldenSeekerCombo))continue;
                    var flights=Flights(plan);
                    Need(flights.Select(Target).Distinct().Count()==flights.Length,label+" distinct targets",report);
                    if(plan.kind==BoardModel.DoubleGoldenSeekerCombo)
                        Need(plan.createdSeekers==5,label+" five Golden Seekers",report);
                    report.seekerActivations++;
                    report.flights+=flights.Length;
                }
            }
            board.Validate();
            Need(board.Status=="Won",file+" clear",report);
            report.runs++;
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
            int expected=combo==BoardModel.DoubleGoldenSeekerCombo?5:
                combo==12||combo==13?1:combo==14?3:combo==15||combo==19?4:combo==20?7:2;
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

        static void TestEmptySoil(int kind,Report report) {
            var targets=Crates.Take(kind==Rain?1:2).ToArray();
            var level=Fixture(Array.Empty<ObstacleCell>());
            level.soilMode=true;
            level.coveredFloorCells=level.activeCells.Where(c=>!targets.Contains(new Vector2Int(c.x,c.y))).ToArray();
            level.initialTiles=level.initialTiles.Where(t=>!targets.Contains(new Vector2Int(t.x,t.y))).ToArray();
            level.goals=new[]{new Goal{family="floor",count=targets.Length}};
            var board=new BoardModel(level);
            AddPower(board,Origin,kind,report);
            AddPower(board,OtherPowers[0],Rocket,report);
            string label="Empty soil "+kind;
            var step=FirstPower(board,board.Tap(Origin.x,Origin.y),kind,label,report);
            var landings=Record(label,Flights(step.powerPlan),report);
            Need(targets.All(p=>!step.before.pieces.Any(t=>t.x==p.x&&t.y==p.y))&&
                 targets.All(landings.Contains)&&step.after.goals.Single(g=>g.family=="floor").count==0,
                 label+" clears vacant soil before chaining a Rocket",report);
        }

        static void TestCameraBinding(int kind,Report report) {
            var level=Fixture(new[]{new ObstacleCell{x=1,y=1,family="camera",hp=4},Crate(Crates[1])});
            level.id="C02_L071";level.globalLevel=71;
            level.chapterTwoReferenceVersion=1;level.cameraBindingVersion=1;
            level.initialTiles=level.initialTiles.Where(t=>t.x<1||t.x>2||t.y<1||t.y>2).ToArray();
            var board=new BoardModel(level);
            AddPower(board,Origin,kind,report);
            AddPower(board,new Vector2Int(8,8),Rocket,report);
            // The bound Rocket is farther from takeoff than either damageable body.
            var bound=board.At(8,8);
            bound.ownerId=board.At(1,1).id;
            board.Validate();
            string label="Camera-bound Rocket "+kind;
            var step=FirstPower(board,board.Tap(Origin.x,Origin.y),kind,label,report);
            var landings=Record(label,Flights(step.powerPlan),report);
            Need(landings.Length==(kind==Rain?1:2)&&!landings.Contains(new Vector2Int(8,8))&&
                 step.damage.Count(d=>(d.family=="camera"||d.family=="crate")&&d.afterHP<d.beforeHP)==landings.Length&&
                 step.after.pieces.Any(p=>p.id==bound.id&&p.CameraBound),
                 label+" damages obstacles before freeing a bound power",report);
        }

        static void TestLastCabinetLight(Report report) {
            var soil=new Vector2Int(5,6);
            var level=Fixture(new[]{new ObstacleCell{x=0,y=0,family="cabinet",hp=1}});
            level.initialTiles=level.initialTiles.Where(t=>t.x>1||t.y>1).ToArray();
            level.soilMode=true;
            level.coveredFloorCells=level.activeCells.Where(c=>c.x!=soil.x||c.y!=soil.y).ToArray();
            level.goals=new[]{new Goal{family="rainlight",count=1},new Goal{family="floor",count=1}};
            var board=new BoardModel(level);
            AddPower(board,Origin,Gold,report);
            const string label="Last cabinet light";
            var step=FirstPower(board,board.Tap(Origin.x,Origin.y),Gold,label,report);
            var landings=Record(label,Flights(step.powerPlan),report);
            Need(landings.Length==2&&landings.Count(p=>p.x<2&&p.y<2)==1&&landings.Contains(soil)&&
                 step.damage.Count(d=>d.family=="cabinet"&&d.afterHP==0)==1&&step.after.goals.All(g=>g.count==0),
                 "Only one Golden Seeker reserves the final hit on a four-cell cabinet",report);
        }

        static void TestReservoir414(Report report) {
            var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Application.dataPath,
                "HeartOfTheRain/M47/Data/Levels/C09_L414.json")));
            foreach(int kind in new[]{Rain,Gold}){
                var board=new BoardModel(level);
                AddPower(board,new Vector2Int(4,8),Orb,report);
                AddPower(board,new Vector2Int(3,8),Orb,report);
                Need(board.Swap(4,8,3,8).accepted,"Prepare the level 414 reservoir",report);
                AddPower(board,new Vector2Int(7,1),Bomb,report);
                AddPower(board,new Vector2Int(4,7),kind,report);
                AddPower(board,new Vector2Int(4,6),Orb,report);
                var turn=board.Swap(4,7,4,6);
                string label="Level 414 reservoir "+kind;
                Need(turn.accepted&&board.Status!="Engine fault"&&board.Status!="Resolution limit",label+" settles",report);
                board.Validate();
                var step=turn.steps.First(s=>s.powerPlan!=null);
                var targets=Record(label,Flights(step.powerPlan),report);
                Need(step.created.Any(p=>p.family=="fishcapsule"),label+" emits capsules",report);
                foreach(int x in new[]{1,3})
                    Need(targets.Contains(new Vector2Int(x,0))&&
                         step.winterChanges.Any(c=>c.kind=="snow"&&c.x==x&&c.y==0),
                         label+" protects the incoming flight and clears snow at "+x,report);
            }
        }

        static void TestBlueprint455(Report report) {
            var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Application.dataPath,
                "HeartOfTheRain/M47/Data/Levels/C10_L455.json")));
            foreach(int kind in new[]{Rain,Gold,12,17}){
                var save=ChapterTwoDraftVerification.Seeker455State(level);
                if(kind==12)save.board.pieces.Single(p=>p.x==1&&p.y==6).power=Rain;
                var board=BoardModel.FromCheckpoint(level,save);
                var turn=kind==Rain?board.Tap(2,4):kind==Gold?board.Tap(1,6):board.Swap(1,6,1,5);
                string label="Level 455 "+kind;
                Need(turn.accepted&&board.Moves==save.board.moves-1&&board.Status!="Engine fault"&&
                     board.Status!="Resolution limit",label+" settles one legal move",report);
                board.Validate();
                var step=turn.steps.First(s=>s.powerPlan!=null);
                var plan=step.powerPlan;
                var targets=Record(label,Flights(plan),report);
                var before=step.before.blueprintPins;
                Need(plan.kind==kind&&before.Length==10&&targets.Length==(kind==Rain||kind==12?1:2)&&
                     targets.All(t=>before.Any(p=>p.x==t.x&&p.y==t.y)),label+" targets only live pins",report);
                var pins=step.winterChanges.Where(e=>e.kind=="pin").ToArray();
                int expected=kind==17?10:kind==12?6:targets.Length;
                Need(pins.Length==expected&&pins.Select(e=>e.index).Distinct().Count()==expected&&
                     step.after.blueprintPins.Length==10-expected&&step.damage.Count==0,
                     label+" removes the expected layers and keeps the contents protected",report);
                if(kind==12||kind==17){
                    Need(plan.rocketVertical&&pins.Select(e=>e.y).Distinct().Count()==6&&
                         step.winterChanges.Count(e=>e.kind=="unroll")==(kind==17?1:0),
                         label+" hits each stack once per Rocket, unrolling only after the final pin",report);
                }else Need(targets.All(t=>pins.Count(p=>p.x==t.x&&p.y==t.y)==1),
                    label+" hits the actual aim point",report);
            }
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

        static void TestDoubleGolden(Vector2Int axis,bool reverse,Report report) {
            var from=reverse?Origin+axis:Origin;
            var to=reverse?Origin:Origin+axis;
            var takeoff=to+(axis==Vector2Int.right?Vector2Int.up:Vector2Int.right);
            var targets=new[]{new Vector2Int(1,1),new Vector2Int(7,1),new Vector2Int(1,7),new Vector2Int(7,7),new Vector2Int(4,0)};
            var level=Fixture(targets.Concat(new[]{takeoff}).Select(Crate).ToArray());
            var board=new BoardModel(level);
            AddPower(board,from,Gold,report);AddPower(board,to,Gold,report);
            var restored=BoardModel.FromCheckpoint(level,board.Checkpoint());
            var turn=board.Swap(from.x,from.y,to.x,to.y);
            string label="Golden pair "+from+" to "+to;
            var step=FirstPower(board,turn,BoardModel.DoubleGoldenSeekerCombo,label,report);
            var plan=step.powerPlan;
            var flights=Flights(plan);
            var landings=Record(label,flights,report);
            Need(plan.originX==to.x&&plan.originY==to.y&&plan.createdSeekers==5&&plan.unassignedSeekers==0&&
                 flights.Length==5&&flights.All(f=>f.golden)&&targets.All(landings.Contains),
                 label+" launches five Golden Seekers at five eligible remote crates",report);
            var local=step.damage.Single(d=>d.x==takeoff.x&&d.y==takeoff.y);
            Need(local.beforeHP-local.afterHP==1&&step.damage.Count==6&&
                 step.damage.Select(d=>d.activation).Distinct().Count()==6,
                 label+" has one local contact and five independent landing activations",report);
            foreach(var flight in flights) {
                var hit=step.damage.Single(d=>d.x==flight.targetX&&d.y==flight.targetY);
                Need(hit.beforeHP-hit.afterHP==1&&Math.Abs(hit.time-flight.start-flight.travel)<.0001f,
                     label+" deals exactly one layer at arrival "+Target(flight),report);
            }
            var replay=FirstPower(restored,restored.Swap(from.x,from.y,to.x,to.y),BoardModel.DoubleGoldenSeekerCombo,label+" after reload",report);
            Need(Flights(replay.powerPlan).Select(Target).SequenceEqual(landings)&&
                 JsonUtility.ToJson(restored.Checkpoint())==JsonUtility.ToJson(board.Checkpoint()),
                 label+" preserves target order and settled state after checkpoint restore",report);
        }

        static void TestDoubleGoldenMasked(Report report) {
            var cells=new[]{Origin,Partner,Crates[0],Crates[1]};
            var level=Fixture(Crates.Select(Crate).ToArray(),active:cells);
            var board=new BoardModel(level);
            AddPower(board,Origin,Gold,report);AddPower(board,Partner,Gold,report);
            var step=FirstPower(board,board.Swap(Origin.x,Origin.y,Partner.x,Partner.y),
                BoardModel.DoubleGoldenSeekerCombo,"Masked Golden pair",report);
            var plan=step.powerPlan;
            var targets=Record("Masked Golden pair",Flights(plan),report);
            Need(plan.createdSeekers==5&&plan.unassignedSeekers==3&&targets.Length==2&&Crates.All(targets.Contains)&&
                 step.damage.Count==2&&step.damage.All(d=>d.beforeHP-d.afterHP==1),
                 "Five children share two eligible targets without duplicating damage",report);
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
