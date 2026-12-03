using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class LayerDeviceCases
    {
        [Serializable] sealed class Request
        {
            public int level;
            public long seed;
            public string family;
        }
        [Serializable] sealed class State
        {
            public string occupant;
            public int owner, hp, mud, knights;
            public bool exposed, toolClearedThisMud;
            public int[] colors;
            public Goal[] goals;
        }
        [Serializable] sealed class Plan
        {
            public int level, columns, rows, budget, x, y;
            public long seed;
            public string error;
            public bool ignoresHammer;
            public State opening;
            public List<State> hits = new List<State>();
        }
        
        static string source, queue;

        static State Frame(BoardModel b,int key,BoardStep stroke=null)
        {
            b.Pieces.TryGetValue(key,out var body);
            var colors=Enumerable.Repeat(-1,b.Level.columns*b.Level.rows).ToArray();
            foreach (var p in b.Pieces.Values)
                if (p.family == "gem") colors[b.Key(p.x, p.y)] = p.color;
            return new State
            {
                occupant = body?.family ?? "empty",
                owner = body?.FootprintOwnerId ?? 0,
                hp = body?.hp ?? 0,
                exposed = body == null || body.IsMatchPiece || body.family == "power" && !body.CameraBound,
                mud = b.CoveredFloor.Contains(key) ? 0 : 1,
                knights = b.Goals.TryGetValue("ironseal", out var k) ? k : 0,
                colors = colors,
                goals = b.Goals.OrderBy(a => a.Key).Select(a => new Goal { family = a.Key, count = a.Value }).ToArray(),
                toolClearedThisMud = stroke != null && stroke.floorChanges.Any(c => b.Key(c.x, c.y) == key)
            };
        }

        static Plan Compute(Request r)
        {
            var path=Path.Combine(source,$"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C{(r.level-1)/50+1:00}_L{r.level:000}.json");
            var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(path));
            var init=new BoardModel(level,(uint)r.seed);
            var cp=init.Checkpoint();
            var keys = init.Pieces.Where(e => !init.CoveredFloor.Contains(e.Key) && !e.Value.IsMatchPiece && e.Value.family != "power")
                .OrderBy(e => e.Value.family == "ironseal" || e.Value.family == "crate" ? 0 : 1)
                .ThenBy(e => e.Key).Select(e => e.Key).ToArray();
            if(r.level==143) keys=new[]{init.Key(0,5)}.Concat(keys.Where(k=>k!=init.Key(0,5))).ToArray();
            if(r.level==34) keys=new[]{init.Key(3,0)};
            if (!string.IsNullOrEmpty(r.family))
                keys = keys.Where(key => init.Pieces[key].family == r.family).ToArray();
            Plan best = null;
            Plan protectedCamera = null;
            int quality = -1;
            foreach(int key in keys){
                var board=BoardModel.FromCheckpoint(level,cp);
                var p = new Plan
                {
                    level = r.level, seed = r.seed, columns = level.columns, rows = level.rows,
                    budget = board.Moves, x = key % level.columns, y = key / level.columns,
                    opening = Frame(board, key)
                };
                var inventory=new BoosterInventory{hammer=30};
                int cap=p.opening.occupant=="ghostbox"?2:12;
                for(int i=0;i<cap;i++){
                    var previous=i==0?p.opening:p.hits.Last();
                    if(previous.mud==0)break;
                    var input=board.UseBooster(BoosterKind.Hammer,p.x,p.y,inventory);
                    if (!input.accepted)
                    {
                        // Bound Cameras only respond to board powers. Confirm that directly
                        // targeting this cover with a Hammer preserves the tool and the mud.
                        if (i == 0 && p.opening.occupant == "camera" && protectedCamera == null)
                        {
                            p.ignoresHammer = true;
                            p.hits.Add(Frame(board, key));
                            protectedCamera = p;
                        }
                        break;
                    }
                    var stroke = input.steps.First(s => s.kind == "booster");
                    var curr = Frame(board, key, stroke);
                    p.hits.Add(curr);
                    if(board.Status!="Playing")break;
                }
                if (p.ignoresHammer) continue;
                int score = p.hits.Count == 0 ? -1 :
                    p.hits.Count >= 2 && p.hits.Last().toolClearedThisMud && p.hits[p.hits.Count-2].exposed &&
                    !p.hits[0].toolClearedThisMud ? 100 - p.hits.Count :
                    p.hits.Any(h => h.exposed && h.mud == 1) ? 30 : p.hits.Count > 0 ? 10 : 0;
                if (score > quality)
                {
                    quality = score;
                    best = p;
                }
                if(score>=98 || (best!=null&&p.opening.occupant=="ghostbox"))break;
            }
            return best ?? protectedCamera ?? throw new Exception("No layered Hammer target");
        }
        static double next;

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + .2;
            if (File.Exists(Path.Combine(queue, "stop")))
            {
                EditorApplication.update -= Poll;
                EditorApplication.Exit(0);
                return;
            }
            foreach(string input in Directory.GetFiles(queue,"*.request")){
                string dest = Path.ChangeExtension(input, ".plan");
                if (File.Exists(dest)) continue;
                Plan p;
                try
                {
                    p = Compute(JsonUtility.FromJson<Request>(File.ReadAllText(input)));
                }
                catch (Exception e)
                {
                    p = new Plan { error = e.ToString() };
                }
                File.WriteAllText(dest + ".part", JsonUtility.ToJson(p));
                File.Move(dest + ".part", dest);
            }
        }
        public static void Run()
        {
            source = Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_SOURCE");
            queue = Path.Combine(Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_OUTPUT"), "Device");
            Directory.CreateDirectory(queue);
            EditorApplication.update += Poll;
        }
    }
}
