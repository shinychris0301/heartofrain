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
    public static class LevelFortySix459Verification {
        [Serializable] public sealed class Move {
            public string kind;
            public int ax, ay, bx, by;
        }
        [Serializable] sealed class Route { public Move[] path; }
        [Serializable] sealed class Report {
            public string status = "RUNNING", error = "";
            public int checks, engineErrors, gpuSamples, routeActions, routeMovesLeft;
            public int firstLights, firstPillars, lights, cabinetHits, opened, retired, pillars, sections, topSpawns;
        }

        static Report report;
        static string Output => Environment.GetEnvironmentVariable("HOTR_REVIEW459_NATIVE_OUTPUT");
        static readonly Move First = new Move { kind = "swap", ax = 8, ay = 8, bx = 7, by = 8 };

        static void Check(bool valid, string message) {
            report.checks++;
            if(!valid) throw new InvalidOperationException(message);
        }

        static TurnResult Apply(BoardModel board, Move move) => move.kind == "tap"
            ? board.Tap(move.ax, move.ay) : board.Swap(move.ax, move.ay, move.bx, move.by);

        static void Checkpoint(BoardModel board) {
            board.Validate();
            var saved = board.Checkpoint();
            Check(JsonUtility.ToJson(saved) == JsonUtility.ToJson(BoardModel.FromCheckpoint(board.Level, saved).Checkpoint()),
                "Pillar sections, cabinet colors and random state survive checkpoint recovery");
        }

        static void Rules(M46Assets assets, LevelData level) {
            var board = new BoardModel(level);
            board.ValidateCampaignOpening();
            Check(board.Active.Count == 90 && board.Pieces.Count == 90 && level.initialTiles.Length == 34 &&
                level.initialPowerUps.Length == 0 && board.Moves == 24 && board.Goals["emerald"] == 2 &&
                board.Goals["rainlight"] == 36 && !level.refillBelowFixedObstacles, "Valid clean Level 46 opening");
            Check(level.initialTiles.All(cell => RegularTiles402.Contains(cell.color) &&
                board.At(cell.x, cell.y).color == cell.color), "All authored colors are valid and appear on the board");
            Check(ObstacleIntroductionRules.Plan(level, 45, false, false).Length == 0,
                 "Familiar cabinets and pillars do not repeat tutorials");
            var hit = typeof(BoardModel).GetMethod("Hit", BindingFlags.Instance | BindingFlags.NonPublic);
            var cabinet = board.At(6,4);
            var step = new BoardStep { before = board.Snapshot() };
            hit.Invoke(board, new object[] { cabinet, step, .1f, "open", false, 2 });
            Check(cabinet.hp == 4 && cabinet.color == 15 && board.Goals["rainlight"] == 36,
                "First contact opens the cabinet and reveals all four lights");
            hit.Invoke(board, new object[] { cabinet, step, .2f, "red", false, 2 });
            hit.Invoke(board, new object[] { cabinet, step, .3f, "duplicate-red", false, 2 });
            Check(cabinet.hp == 3 && cabinet.color == 11 && board.Goals["rainlight"] == 35,
                "A color collects only its own light once");
            foreach(int color in new[] {4,5,1})
                hit.Invoke(board, new object[] { cabinet, step, .4f, "match-" + color, false, color });
            Check(board.At(6,4) == null && board.At(7,4) == null && board.At(6,5) == null &&
                board.At(7,5) == null && board.At(3,4).hp == 5 && step.collections.Count == 4 &&
                board.Goals["rainlight"] == 32, "Completing one cabinet frees its four cells independently");
            Checkpoint(board);
            board = new BoardModel(level);
            step = new BoardStep { before = board.Snapshot() };
            var pillar = board.At(2,0);
            hit.Invoke(board, new object[] { pillar, step, .1f, "pillar", true, -1 });
            hit.Invoke(board, new object[] { pillar, step, .1f, "pillar", true, -1 });
            Check(pillar.hp == 9 && board.At(2,9) == null && board.At(5,0).hp == 10 &&
                board.Goals["emerald"] == 2, "One activation removes only one section of the targeted pillar");
            Checkpoint(board);
            var archive = Resources.Load<TextAsset>("HOTR_LegacyLevels459/C01_L046");
            Check(archive, "Exact previous Level 46 resource exists");
            var hash = ProfileJson.Hash(archive.text);
            var prior = VersionedLevel117.Resolve(assets, 46, hash);
            Check(prior.initialPowerUps.Length == 5 && prior.cabinetColorVersion == 0 &&
                prior.refillBelowFixedObstacles && !EmeraldColumnVisual417.EnabledFor(prior) &&
                VersionedLevel117.ResolveGraphics(assets, 46, hash) == null, "Previous model and visual behavior restore by hash");
            Checkpoint(new BoardModel(prior));
            board = new BoardModel(level);
            Check(Apply(board, First).accepted && board.Moves == 23, "First ordinary swap accepts once");
            report.firstLights = board.Goals["rainlight"];
            report.firstPillars = board.Goals["emerald"];
        }

        static IEnumerable<Move> Choices(BoardModel board) {
            foreach(var p in board.Pieces.Values.Where(p => p.family == "power"))
                yield return new Move { kind = "tap", ax = p.x, ay = p.y };
            foreach(var pair in board.LegalSwaps())
                yield return new Move { kind = "swap", ax = pair[0].x, ay = pair[0].y, bx = pair[1].x, by = pair[1].y };
        }

        static List<Move> FindRoute(LevelData level) {
            for(int trial = 0; trial < 96; trial++) {
                var board = new BoardModel(level);
                var route = new List<Move> { First };
                Apply(board, First);
                var random = new System.Random(459046 + trial);
                while(board.Status == "Playing" && route.Count < board.Level.movesProposal) {
                    var saved = board.Checkpoint();
                    Move best = null;
                    double bestScore = double.NegativeInfinity;
                    foreach(var move in Choices(board)) {
                        var test = BoardModel.FromCheckpoint(level, saved);
                        if(!Apply(test, move).accepted || (test.Status != "Playing" && test.Status != "Won")) continue;
                        double score = (36-test.Goals["rainlight"])*125 + (2-test.Goals["emerald"])*160
                            + (20-test.Pieces.Values.Where(p=>p.IsAnchor && p.family=="emerald").Sum(p=>p.hp))*28
                            + (45-test.Pieces.Values.Where(p=>p.IsAnchor && p.family=="cabinet").Sum(p=>p.hp))*20
                            + test.Pieces.Values.Count(p=>p.family=="power")*30
                            + random.NextDouble()*(trial%2==0 ? 5 : 110) + (test.Status=="Won" ? 100000 : 0);
                        if(score > bestScore) { bestScore=score; best=move; }
                    }
                    if(best == null) break;
                    Apply(board,best);
                    route.Add(best);
                }
                if(board.Status == "Won") return route;
            }
            throw new InvalidOperationException("No clear found within the original move budget");
        }

        static BoardPresentation View() => new BoardPresentation {
            columns=9, rows=10, left=-.5f, right=8.5f, bottom=-.5f, EmeraldColumns417=true, CabinetColors431=true
        };

        static void VerifyTurn(BoardModel board, TurnResult turn) {
            Check(turn.accepted, "Route command accepts");
            Checkpoint(board);
            foreach(var step in turn.steps) {
                report.lights += step.collections.Where(c=>c.family=="rainlight").Sum(c=>c.amount);
                report.cabinetHits += step.damage.Count(d=>d.family=="cabinet");
                report.opened += step.damage.Count(d=>d.family=="cabinet" && d.beforeHP==5);
                report.retired += step.removed.Count(r=>r.piece.family=="cabinet");
                report.pillars += step.removed.Count(r=>r.piece.family=="emerald");
                report.sections += step.damage.Where(d=>d.family=="emerald").Sum(d=>d.beforeHP-d.afterHP);
                foreach(var motion in step.motion.Where(m=>m.spawned)) {
                    Check(motion.fromY>9, "New tiles enter from above the board");
                    report.topSpawns++;
                }
            }
            var view = View();
            float clock = 0;
            foreach(var step in BoardPlayback.Build(turn.steps,board.Level)) {
                view.Add(step,clock);
                for(float age=0; age<step.duration; age+=.12f) {
                    var draws = view.Sample(step,step.before,clock+age,clock);
                    Check(!draws.Any(d=>d.key=="emeraldMiddle" || d.key=="emeraldTop" ||
                        d.key=="tile0" || d.key=="tile3"), "No stretched fallback or retired tile colors");
                    Check(draws.Where(d=>EmeraldColumnVisual417.MeshKey(d.key)).All(d=>
                        d.masked && d.x-d.sx*.5f>=-.501f && d.x+d.sx*.5f<=8.501f &&
                        d.y-d.sy*.5f>=-.501f && d.y+d.sy*.5f<=9.501f),
                        "Rendered pillars remain within the board");
                }
                clock += step.duration;
            }
        }

        static void VerifyGpu(LevelData level) {
            var root = new GameObject("Level 46 pillar check");
            var cameraObject = new GameObject("Level 46 camera");
            var camera = cameraObject.AddComponent<Camera>();
            var target = new RenderTexture(630,700,24,RenderTextureFormat.ARGB32);
            camera.targetTexture=target;
            camera.orthographic=true;
            camera.orthographicSize=5.5f;
            camera.transform.position=new Vector3(0,0,-10);
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=Color.clear;
            var active = RenderTexture.active;
            try {
                using(var mask=new ActiveBoardVisual281(level))
                using(var visual=new EmeraldColumnVisual417(level,root.transform)) {
                    Check(mask.Mask.texture.width==606 && mask.Mask.texture.height==670,"Production board mask dimensions");
                    foreach(int stage in new[]{10,5,1}) {
                        var snap = new BoardModel(level).Snapshot();
                        foreach(var p in snap.pieces.Where(p=>p.family=="emerald")) p.hp=stage;
                        var draws = View().Sample(null,snap,0,0);
                        visual.SetPoses(draws);
                        Check(visual.VisibleQuads==4 && visual.VisibleBases==2,"Two rods and two fixed bases");
                        Check(draws.Where(d=>d.key=="emeraldRod417").All(d=>
                            d.sy/d.sx*EmeraldColumnVisual417.RodPixels.width<=EmeraldColumnVisual417.RodPixels.height),
                            "All stages crop the rod at constant texture density");
                        camera.Render();
                        RenderTexture.active=target;
                        var texture=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);
                        try {
                            texture.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                            texture.Apply();
                            Check(texture.GetPixels32().Any(c=>c.a>240 && c.g>c.r+20),"Pillar pixels render on the GPU");
                            File.WriteAllBytes(Path.Combine(Output,"NativePillar"+stage+".png"),texture.EncodeToPNG());
                            report.gpuSamples++;
                        } finally { UnityEngine.Object.DestroyImmediate(texture); }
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
                var level=JsonUtility.FromJson<LevelData>(assets.levels[45].text);
                Rules(assets,level);
                VerifyGpu(level);
                var route=FindRoute(level);
                var board=new BoardModel(level);
                foreach(var move in route) VerifyTurn(board, Apply(board,move));
                Check(board.Status=="Won" && board.Pieces.Count==90 && report.lights==36 && report.cabinetHits==45 &&
                    report.opened==9 && report.retired==9 && report.pillars==2 && report.sections==20 &&
                    report.engineErrors==0,"Complete clean clear and exact objective counts");
                report.routeActions=route.Count;
                report.routeMovesLeft=board.Moves;
                File.WriteAllText(Path.Combine(Output,"CheckedRoute.json"),JsonUtility.ToJson(new Route{path=route.ToArray()},true));
                report.status="PASS_LEVEL46_NATIVE459";
                exit=0;
            } catch(Exception exception) {
                report.status="FAIL_LEVEL46_NATIVE459";
                report.error=exception.ToString();
            }
            File.WriteAllText(Path.Combine(Output,"NativeChecks.json"),JsonUtility.ToJson(report,true));
            EditorApplication.Exit(exit);
        }
    }
}
#endif
