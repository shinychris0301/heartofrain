#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class LevelFortySeven460Verification {
        [Serializable] sealed class Move {
            public string kind;
            public int ax, ay, bx, by;
        }

        [Serializable] sealed class Route { public Move[] path; }

        [Serializable] sealed class Report {
            public string status = "RUNNING", error = "", archiveHash = "";
            public int checks, engineErrors, gpuSamples, routeActions, routeMovesLeft, routeTrials;
            public int openingMoves, openingCrates, openingGhosts, openingFloor, openingLegal;
            public int firstCrates, firstGhosts, firstFloor, crates, crateHits, ghosts, releasedBoxes, floorCells, topSpawns;
            public int remainingCrates, remainingGhosts, remainingFloor;
        }

        static Report report;
        static string Output => Environment.GetEnvironmentVariable("HOTR_REVIEW460_NATIVE_OUTPUT");
        static readonly Move Opening = new Move { kind="swap", ax=1, ay=9, bx=1, by=8 };

        static void Check(bool valid, string detail) {
            report.checks++;
            if(!valid) throw new InvalidOperationException(detail);
        }

        static TurnResult Apply(BoardModel board, Move move) =>
            move.kind=="tap" ? board.Tap(move.ax, move.ay) : board.Swap(move.ax, move.ay, move.bx, move.by);

        static void Checkpoint(BoardModel board) {
            board.Validate();
            var saved = board.Checkpoint();
            Check(JsonUtility.ToJson(saved) == JsonUtility.ToJson(BoardModel.FromCheckpoint(board.Level, saved).Checkpoint()),
                "Saved state must restore the exact obstacles, floor coverage and random state");
        }

        static void Rules(M46Assets assets, LevelData level) {
            var board = new BoardModel(level);
            board.ValidateCampaignOpening();
            report.openingMoves = board.Moves;
            report.openingCrates = board.Goals["crate"];
            report.openingGhosts = board.Goals["ghost"];
            report.openingFloor = board.Goals["floor"];
            report.openingLegal = board.LegalSwaps().Count;
            Check(level.globalLevel==47 && level.columns==9 && level.rows==11 && board.Active.Count==93 &&
                  board.Pieces.Count==93 && level.initialTiles.Length==17 && level.initialPowerUps.Length==0,
                  "Level 47 opens with 17 ordinary tiles on the original local 93-cell mask");
            Check(board.Moves==20 && board.Goals["crate"]==32 && board.Goals["ghost"]==30 &&
                  board.Goals["floor"]==40 && board.CoveredFloor.Count==53, "Opening budget and targets");
            Check(level.initialTiles.All(cell=>RegularTiles402.Contains(cell.color) &&
                  board.At(cell.x,cell.y).color==cell.color), "Only the four authored regular tile colors appear");
            Check(Enumerable.Range(5,6).All(y=>!board.Inside(4,y)), "Six inactive passage cells");
            Check(ObstacleIntroductionRules.Plan(level,46,false,false).Length==0, "Known obstacles need no repeated tutorial");
            Checkpoint(board);

            var hit = typeof(BoardModel).GetMethod("Hit", BindingFlags.Instance | BindingFlags.NonPublic);
            Check(hit!=null, "Board obstacle contact method exists");
            var step = new BoardStep { before=board.Snapshot() };
            var crate = board.At(0,7);
            hit.Invoke(board,new object[]{crate, step, .1f, "crate-first", true, -1});
            hit.Invoke(board,new object[]{crate, step, .15f, "crate-first", true, -1});
            Check(board.At(0,7).hp==1 && board.Goals["crate"]==32 && !crate.FallsIn(level),
                  "One contact removes a single crate layer and leaves the crate anchored");
            hit.Invoke(board,new object[]{crate, step, .2f, "crate-last", true, -1});
            Check(board.At(0,7)==null && board.Goals["crate"]==31 && step.removed.Count==1,
                  "Second distinct crate contact clears the body once");

            var boxes = board.Pieces.Values.Where(p=>p.family=="ghostbox").OrderBy(p=>p.id).ToArray();
            step=new BoardStep { before=board.Snapshot() };
            for(int i=0;i<29;i++) {
                hit.Invoke(board,new object[]{boxes[i], step, .1f, "box-"+i, true, -1});
                hit.Invoke(board,new object[]{boxes[i], step, .15f, "box-"+i, true, -1});
            }
            Check(board.Goals["ghost"]==1 && board.Pieces.Values.Count(p=>p.family=="ghostbox")==44,
                  "Distinct hits release spirits without clearing the bank before the last required release");
            hit.Invoke(board,new object[]{boxes[29], step, .2f, "last-box", true, -1});
            Check(board.Goals["ghost"]==0 && !board.Pieces.Values.Any(p=>p.family=="ghostbox") &&
                  step.removed.Count(r=>r.cause=="ghost_release")==44 &&
                  step.collections.Where(c=>c.family=="ghost").Sum(c=>c.amount)==30,
                  "Final spirit retires the complete bank and credits the exact quota");

            var archived=Resources.Load<TextAsset>("HOTR_LegacyLevels460/C01_L047");
            Check(archived, "Previous Level 47 bytes packaged as a resource");
            report.archiveHash=ProfileJson.Hash(archived.text);
            var prior=VersionedLevel117.Resolve(assets,47,report.archiveHash);
            Check(prior.initialPowerUps.Length==5 && prior.refillBelowFixedObstacles &&
                  prior.floorTransportVersion==0 && prior.ghostReleaseLimitPerTurn==0 &&
                  VersionedLevel117.ResolveGraphics(assets,47,report.archiveHash)==null,
                  "Previous saved attempts recover the previous rules and shared geometry by hash");
            Checkpoint(new BoardModel(prior));
            board=new BoardModel(level);
            var first=Apply(board,Opening);
            Check(first.accepted && board.Moves==19 &&
                  first.steps.Any(s=>s.created.Any(p=>p.family=="power")),
                  "An ordinary opening swipe creates an earned power and costs one move");
            report.firstCrates=board.Goals["crate"];
            report.firstGhosts=board.Goals["ghost"];
            report.firstFloor=board.Goals["floor"];
        }

        static IEnumerable<Move> Choices(BoardModel board) {
            foreach(var p in board.Pieces.Values.Where(p=>p.family=="power"))
                yield return new Move { kind="tap", ax=p.x, ay=p.y };
            foreach(var swap in board.LegalSwaps())
                yield return new Move { kind="swap", ax=swap[0].x, ay=swap[0].y, bx=swap[1].x, by=swap[1].y };
        }

        static List<Move> FindRoute(LevelData level) {
            int bestRemaining=int.MaxValue;
            for(int trial=0; trial<120; trial++) {
                report.routeTrials++;
                var board=new BoardModel(level);
                var route=new List<Move> { Opening };
                Apply(board,Opening);
                var random=new System.Random(460047+trial*43);
                while(board.Status=="Playing" && route.Count<level.movesProposal) {
                    Move best=null;
                    double bestScore=double.NegativeInfinity;
                    var saved=board.Checkpoint();
                    foreach(var move in Choices(board)) {
                        var candidate=BoardModel.FromCheckpoint(level,saved);
                        if(!Apply(candidate,move).accepted ||
                           (candidate.Status!="Playing" && candidate.Status!="Won")) continue;
                        double score=(64-candidate.Pieces.Values.Where(p=>p.family=="crate").Sum(p=>p.hp))*25
                            +(30-candidate.Goals["ghost"])*(trial%3==0 ? 160 : 100)
                            +(40-candidate.Goals["floor"])*(trial%3==1 ? 125 : 75)
                            +candidate.Pieces.Values.Count(p=>p.family=="power")*35
                            +random.NextDouble()*(trial==0 ? 1 : 125)
                            +(candidate.Status=="Won" ? 100000 : 0);
                        if(score>bestScore) { best=move; bestScore=score; }
                    }
                    if(best==null) break;
                    Apply(board,best);
                    route.Add(best);
                }
                int remaining=board.Goals.Values.Sum();
                if(remaining<bestRemaining) {
                    bestRemaining=remaining;
                    report.remainingCrates=board.Goals["crate"];
                    report.remainingGhosts=board.Goals["ghost"];
                    report.remainingFloor=board.Goals["floor"];
                }
                if(board.Status=="Won") return route;
            }
            throw new InvalidOperationException("No clean clear found within the original 20 moves");
        }

        static BoardPresentation View() => new BoardPresentation {
            columns=9, rows=11, left=-.5f, right=8.5f, bottom=-.5f
        };

        static void VerifyTurn(BoardModel board, TurnResult turn) {
            Check(turn.accepted,"Route command accepted");
            Checkpoint(board);
            var covered = new HashSet<int>();
            foreach(var step in turn.steps) {
                report.crateHits+=step.damage.Count(d=>d.family=="crate");
                report.crates+=step.removed.Count(r=>r.piece.family=="crate" && r.cause=="obstacle");
                report.ghosts+=step.collections.Where(c=>c.family=="ghost").Sum(c=>c.amount);
                report.releasedBoxes+=step.removed.Count(r=>r.cause=="ghost_release");
                foreach(var contact in step.floorChanges) {
                    Check(board.Inside(contact.x,contact.y) && covered.Add(board.Key(contact.x,contact.y)),
                          "One timed coverage event per active cell per turn");
                    report.floorCells++;
                }
                foreach(var motion in step.motion.Where(m=>m.spawned)) {
                    Check(motion.fromY>board.Level.spawnPoints.Single(p=>p.x==motion.fromX).y,
                          "New pieces enter only from an authored top entry");
                    report.topSpawns++;
                }
            }
            var view=View();
            float clock=0;
            foreach(var step in BoardPlayback.Build(turn.steps,board.Level)) {
                view.Add(step,clock);
                for(float age=0;age<step.duration;age+=.14f) {
                    var goals=view.DisplayGoalsLive(step,step.before,age,clock+age);
                    Check(goals.All(g=>g.count>=0),"Playback cannot overdraw a target count");
                    var draws=view.Sample(step,step.before,clock+age,clock);
                    Check(draws.All(d=>!float.IsNaN(d.x) && !float.IsNaN(d.y) && d.key!="tile0" && d.key!="tile3"),
                          "Finite playback without retired regular tile art");
                }
                clock+=step.duration;
            }
        }

        static void VerifyGpu(M46Assets assets, LevelData level, BoardModel final) {
            var root=new GameObject("Level 47 floor verification");
            var cameraObject=new GameObject("Level 47 camera");
            var camera=cameraObject.AddComponent<Camera>();
            var target=new RenderTexture(720,880,24,RenderTextureFormat.ARGB32);
            camera.targetTexture=target;
            camera.orthographic=true;
            camera.orthographicSize=6;
            camera.transform.position=new Vector3(0,0,-10);
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=Color.clear;
            var active=RenderTexture.active;
            try {
                using(var floor=new ConnectedFloorSurface407(level,root.transform))
                using(var mask=new CoveredFloorVisual255(level))
                using(var bank=new M46AtlasBank(assets)) {
                    Check(mask.Mask.texture.width==606 && mask.Mask.texture.height==734,"Production floor mask dimensions");
                    foreach(var board in new[]{new BoardModel(level),final}) {
                        floor.SetCoverage(board.CoveredFloor,0);
                        floor.Tick(.3f);
                        Check(floor.Mesh.vertexCount==board.CoveredFloor.Count*4,"Connected floor uses one quad per covered cell");
                        var nodes=new List<GameObject>();
                        foreach(var draw in View().Sample(null,board.Snapshot(),0,0).Where(d=>!d.uiOverlay && d.key!="coveredFloor")) {
                            var sprite=bank.Get(draw);
                            if(!sprite) continue;
                            var node=new GameObject(draw.key);
                            nodes.Add(node);
                            node.transform.SetParent(root.transform,false);
                            node.transform.localPosition=new Vector3(draw.x-4,draw.y-5);
                            node.transform.localScale=new Vector3(draw.sx,draw.sy,1);
                            var renderer=node.AddComponent<SpriteRenderer>();
                            renderer.sprite=sprite;
                            renderer.color=new Color(draw.red,draw.green,draw.blue,draw.alpha);
                            renderer.sortingOrder=draw.order;
                        }
                        camera.Render();
                        RenderTexture.active=target;
                        var image=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);
                        try {
                            image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                            image.Apply();
                            Check(image.GetPixels32().Any(c=>c.a>240 && c.b>c.g+25),"Connected floor draws on the GPU");
                            Check(image.GetPixel(target.width/2,target.height*3/4).a<.01f,"Passage cutout remains transparent");
                            File.WriteAllBytes(Path.Combine(Output,board==final?"NativeFinal.png":"NativeOpening.png"),image.EncodeToPNG());
                            report.gpuSamples++;
                        } finally { UnityEngine.Object.DestroyImmediate(image); }
                        foreach(var node in nodes) UnityEngine.Object.DestroyImmediate(node);
                    }
                }
            } finally {
                RenderTexture.active=active;
                camera.targetTexture=null;
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(cameraObject);
            }
        }

        public static void Run() {
            Directory.CreateDirectory(Output);
            report=new Report();
            Application.logMessageReceived+=(message,stack,type)=>{
                if(type==LogType.Error || type==LogType.Assert || type==LogType.Exception) report.engineErrors++;
            };
            int exit=1;
            try {
                var assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");
                var level=JsonUtility.FromJson<LevelData>(Resources.Load<TextAsset>("HOTR_LegacyLevels461/C01_L047").text);
                Rules(assets,level);
                var route=FindRoute(level);
                var board=new BoardModel(level);
                foreach(var move in route) VerifyTurn(board,Apply(board,move));
                Check(board.Status=="Won" && board.Pieces.Count==93 && report.crates==32 &&
                      report.crateHits==64 && report.ghosts==30 && report.releasedBoxes==44 &&
                      report.floorCells==40 && board.CoveredFloor.Count==93,
                      "Complete clean clear with exact objective and obstacle totals");
                VerifyGpu(assets,level,board);
                Check(report.engineErrors==0,"No Unity runtime errors");
                report.routeActions=route.Count;
                report.routeMovesLeft=board.Moves;
                File.WriteAllText(Path.Combine(Output,"CheckedRoute.json"),JsonUtility.ToJson(new Route{path=route.ToArray()},true));
                report.status="PASS_LEVEL47_NATIVE460";
                exit=0;
            } catch(Exception exception) {
                report.status="FAIL_LEVEL47_NATIVE460";
                report.error=exception.ToString();
            }
            File.WriteAllText(Path.Combine(Output,"NativeChecks.json"),JsonUtility.ToJson(report,true));
            EditorApplication.Exit(exit);
        }
    }
}
#endif
