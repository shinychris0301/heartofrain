#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class VisibleBoardStudy
    {
        [Serializable] sealed class Trial
        {
            public uint seed;
            public string status;
            public int movesUsed, movesLeft, turnsWithoutGoalCredit, longestWithoutCredit, naturalReshuffles, openingChoices;
            public Goal[] remainingGoals;
        }

        [Serializable] sealed class Stage
        {
            public int level, budget, wins;
            public string name, definitionSHA256;
            public List<Trial> trials = new List<Trial>();
            public List<ReplayMove> authoredActions = new List<ReplayMove>();
        }

        [Serializable] sealed class Report
        {
            public string unity, utc, modelAssemblySHA256, studySourceSHA256, status, error;
            public string method = "Unaided forward play. A chooser sees settled pieces, current goals/floor, and the complete legal-swap list. It scores immediate match shapes, visible power lanes, nearby accessible targets and combinations. It never plays hypothetical moves, reads refill RNG, or consults a winning route. Each stage uses its authored refill seed plus nine reproducible seeds from ProfileService.AttemptSeed.";
            public List<Stage> levels = new List<Stage>();
        }

        static readonly (int x, int y)[] Directions = { (-1,0), (1,0), (0,-1), (0,1) };

        // Scores are built from one settled board. No candidate invokes Swap, Tap, or Checkpoint.
        sealed class Choice
        {
            readonly BoardModel board;
            readonly Piece[] visible;
            readonly int width;
            readonly int lockColor;
            readonly bool hasFloor, soil;

            public Choice(BoardModel board)
            {
                this.board = board;
                visible = board.Pieces.Values.OrderBy(p => p.y).ThenBy(p => p.x).ToArray();
                width = board.Level.columns;
                lockColor = visible.FirstOrDefault(p => p.IsAnchor && p.family == "referencevault")?.color ?? -1;
                hasFloor = board.Goals.TryGetValue("floor", out int count) && count > 0;
                soil = board.Level.soilMode;
            }

            Piece Swapped(int x, int y, Piece a, Piece b)
            {
                if (x == a.x && y == a.y) return b;
                if (x == b.x && y == b.y) return a;
                return board.At(x,y);
            }

            int Color(int x, int y, Piece a, Piece b)
            {
                Piece p = Swapped(x,y,a,b);
                return p?.family == "gem" || p?.family == "volt" ? p.color : -1;
            }

            HashSet<int> MatchCells(Piece a, Piece b)
            {
                var found = new HashSet<int>();
                foreach (var center in new[]{a,b})
                {
                    int x = center.x, y = center.y, color = Color(x,y,a,b);
                    if (color < 0) continue;
                    foreach (var axis in new[]{(1,0),(0,1)})
                    {
                        int lo = 0, hi = 0, dx = axis.Item1, dy = axis.Item2;
                        while (Color(x+(lo-1)*dx,y+(lo-1)*dy,a,b) == color) lo--;
                        while (Color(x+(hi+1)*dx,y+(hi+1)*dy,a,b) == color) hi++;
                        if (hi-lo >= 2) for (int n=lo; n<=hi; n++) found.Add((y+n*dy)*width + x+n*dx);
                    }
                    for (int cy = y-1; cy <= y; cy++) for (int cx = x-1; cx <= x; cx++)
                    {
                        if (Color(cx,cy,a,b) != color || Color(cx+1,cy,a,b) != color ||
                            Color(cx,cy+1,a,b) != color || Color(cx+1,cy+1,a,b) != color) continue;
                        found.Add(cy*width+cx); found.Add(cy*width+cx+1);
                        found.Add((cy+1)*width+cx); found.Add((cy+1)*width+cx+1);
                    }
                }
                return found;
            }

            double Obstacle(Piece p, bool power, int matchColor)
            {
                if (p == null) return 0;
                switch (p.family)
                {
                    case "gem": return p.color == lockColor ? 2.5 : 0;
                    case "power": return p.CameraBound ? 5 : power ? 2.5 : 0;
                    case "referencevault": return 0;
                    case "coil": return p.color==0?0:4.5;
                    case "launcher": return 6;
                    case "sculpture": return power?6:0;
                    case "locker": return power && board.Goals.TryGetValue("lockergem",out int jewels) && jewels>0?(p.color==1?9:6):0;
                    case "volt": return power?5:0;
                    case "ironseal": case "camera": case "laser": return power ? 5 : 0;
                    case "coin": return power ? 4 : 2;
                    case "syrupbottle": return 5.5;
                    case "swordrack": return 4.5;
                    case "cabinet": return power || p.color == matchColor ? 4.5 : 1;
                    case "millcart": return 5;
                    default: return 3;
                }
            }

            double MatchScore(Piece a, Piece b)
            {
                var cells = MatchCells(a,b);
                var contacts = new Dictionary<int,double>();
                int newFloor = 0;
                bool fromFloor = cells.Any(board.CoveredFloor.Contains);
                double score = cells.Count + (cells.Count >= 5 ? 15 : cells.Count == 4 ? 8 : 0);
                foreach (int key in cells)
                {
                    int x = key%width, y = key/width, color = Color(x,y,a,b);
                    if(color==BoardModel.VoltColor)score+=4;
                    if (color == lockColor) score += 3.5;
                    if (hasFloor && !board.CoveredFloor.Contains(key) && (soil || fromFloor)) newFloor++;
                    foreach (var d in Directions)
                    {
                        Piece p = board.At(x+d.x,y+d.y);
                        if (p == null || p.family == "gem" || p.family == "power" && !p.CameraBound) continue;
                        int owner = p.FootprintOwnerId > 0 ? p.FootprintOwnerId : p.id;
                        double weight = Obstacle(p,false,color);
                        if (!contacts.TryGetValue(owner,out double prev) || weight > prev) contacts[owner] = weight;
                    }
                }
                return score + contacts.Values.Sum() + newFloor*3;
            }

            double PowerScore(Piece power, Piece other, int x, int y)
            {
                bool combined = other?.family == "power";
                int kind = power.power;
                if (combined && (kind == 7 || other.power == 7)) return 58;
                if (combined) return 29 + Math.Min(12,visible.Count(p => Obstacle(p,true,-1) > 0));
                double score = kind == 11 || kind == 16 ? 8 : 3;
                int targetColor = other?.family == "gem" || other?.family=="volt" ? other.color : -1;
                foreach (Piece p in visible)
                {
                    int dx = Math.Abs(p.x-x), dy = Math.Abs(p.y-y);
                    bool hit = kind == 4 ? dy == 0 : kind == 5 ? dx == 0 : kind == 21 ? Math.Max(dx,dy) <= 2 :
                        kind == 7 ? (p.family == "gem" || p.family=="volt") && (targetColor < 0 || p.color == targetColor) : dx+dy <= 1;
                    if (!hit) continue;
                    // A Rainbow Orb clears one visible color. Tapping without a selected
                    // color estimates roughly a quarter of the regular tiles on the board.
                    double fraction = kind == 7 && targetColor < 0 ? .25 : 1;
                    score += fraction * (.45 + Obstacle(p,true,-1));
                    // Exclude floor hidden by solid obstacle art, even when the model
                    // can identify its underlay. Regular tiles and powers expose the bed.
                    if (hasFloor && (p.family=="gem" || p.family=="power") && !board.CoveredFloor.Contains(p.y*width+p.x))
                        score += fraction*(soil ? 1.8 : .7);
                }
                return score;
            }

            double Score(ReplayMove move)
            {
                Piece a = board.At(move.ax,move.ay);
                if (move.kind == "tap") return PowerScore(a,null,a.x,a.y);
                Piece b = board.At(move.bx,move.by);
                if (a.family == "power") return PowerScore(a,b,b.x,b.y);
                if (b.family == "power") return PowerScore(b,a,a.x,a.y);
                return MatchScore(a,b);
            }

            public ReplayMove Pick(out int count,bool avoidObjectives=false)
            {
                var rocket=board.LockerLessonRocket();
                if(rocket!=null){count=1;return new ReplayMove{kind="tap",ax=rocket.x,ay=rocket.y};}
                var candidates = new List<ReplayMove>();
                foreach (Cell[] pair in board.LegalSwaps())
                {
                    var a = pair[0]; var b = pair[1];
                    candidates.Add(new ReplayMove{kind="swap",ax=a.x,ay=a.y,bx=b.x,by=b.y});
                }
                if (!board.MillCartOpeningPending)
                    foreach (Piece p in visible.Where(p => p.family=="power" && !p.CameraBound))
                        candidates.Add(new ReplayMove{kind="tap",ax=p.x,ay=p.y});
                count = candidates.Count;
                // Stable, refill-independent ties. Different observed boards can yield different choices.
                return candidates.OrderByDescending(m=>avoidObjectives?-Score(m):Score(m)).ThenBy(m => m.kind == "tap" ? 0 : 1)
                    .ThenBy(m => m.ay).ThenBy(m => m.ax).FirstOrDefault();
            }
        }

        public static ReplayMove PickVisible(BoardModel board,bool avoidObjectives=false) =>
            new Choice(board).Pick(out _,avoidObjectives);

        static Trial Play(LevelData level, uint seed, List<ReplayMove> trace)
        {
            var board = new BoardModel(level,seed);
            board.ValidateCampaignOpening();
            var row = new Trial { seed=seed };
            int quiet = 0;
            while (board.Status == "Playing")
            {
                var move = new Choice(board).Pick(out int choices);
                if (move == null) throw new InvalidOperationException($"Level {level.globalLevel}, seed {seed}, turn {board.Turn} has no usable input.");
                if (row.movesUsed == 0) row.openingChoices = choices;
                if (trace != null) move.before = CampaignReplayRules.Fingerprint(board);
                int before = board.Goals.Values.Sum(), moves = board.Moves;
                var turn = move.kind == "tap" ? board.Tap(move.ax,move.ay) : board.Swap(move.ax,move.ay,move.bx,move.by);
                if (!turn.accepted || board.Moves != moves-1) throw new InvalidOperationException($"Rejected/free gesture on level {level.globalLevel}: {turn.reason}");
                if (trace != null) { move.after = CampaignReplayRules.Fingerprint(board); trace.Add(move); }
                if (board.Goals.Values.Sum() >= before) { quiet++; row.turnsWithoutGoalCredit++; }
                else quiet = 0;
                row.longestWithoutCredit = Math.Max(row.longestWithoutCredit,quiet);
                row.naturalReshuffles += turn.steps.Count(s => s.kind=="shuffle");
                row.movesUsed++;
                board.Validate();
            }
            row.status = board.Status; row.movesLeft = board.Moves;
            row.remainingGoals = board.Goals.Where(kv => kv.Value>0).OrderBy(kv => kv.Key)
                .Select(kv => new Goal{family=kv.Key,count=kv.Value}).ToArray();
            if (row.status != "Won" && row.status != "Out of moves" && row.status != "No legal moves")
                throw new InvalidOperationException($"Unexpected outcome on level {level.globalLevel}: {row.status}");
            return row;
        }

        static string Digest(string file)
        {
            using (var sha = SHA256.Create()) using (var stream = File.OpenRead(file))
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
        }

        public static void Run()
        {
            string output = Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_OUTPUT");
            string root = Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_SOURCE");
            string reportPath = Path.Combine(output,"VisibleBoardStudy.json");
            var report = new Report { unity=Application.unityVersion,utc=DateTime.UtcNow.ToString("O"),status="RUNNING",
                modelAssemblySHA256=Digest(typeof(BoardModel).Assembly.Location),
                studySourceSHA256=Digest(Path.Combine(Application.dataPath,"HeartOfTheRain/Verification/Editor/VisibleBoardStudy.cs")) };
            try
            {
                for (int n=51;n<=100;n++)
                {
                    string file = Path.Combine(Application.dataPath,$"HeartOfTheRain/M47/Data/Levels/C02_L{n:D3}.json");
                    var level = JsonUtility.FromJson<LevelData>(File.ReadAllText(file));
                    var stage = new Stage {level=n,budget=level.movesProposal,name=level.name,definitionSHA256=Digest(file)};
                    if (stage.definitionSHA256 != Digest(Path.Combine(root,"Unity/Assets/HeartOfTheRain/M47/Data/Levels",Path.GetFileName(file))))
                        throw new InvalidOperationException("Isolated definition differs from live level " + n);
                    for (int attempt=0;attempt<10;attempt++)
                    {
                        uint seed = attempt == 0 ? (uint)level.tileSeed : ProfileService.AttemptSeed((n*100+attempt).ToString("x32"));
                        var row = Play(level,seed,attempt == 0 ? stage.authoredActions : null);
                        stage.trials.Add(row); if (row.status=="Won") stage.wins++;
                    }
                    report.levels.Add(stage);
                    File.WriteAllText(reportPath,JsonUtility.ToJson(report,true)+"\n");
                    Debug.Log($"PLAYER_STUDY level={n} wins={stage.wins} authored={stage.trials[0].status}");
                }
                report.status="COMPLETE";
            }
            catch (Exception error) { report.status="ERROR"; report.error=error.ToString(); Debug.LogException(error); }
            File.WriteAllText(reportPath,JsonUtility.ToJson(report,true)+"\n");
            EditorApplication.Exit(report.status=="COMPLETE" ? 0 : 1);
        }
    }
}
#endif
