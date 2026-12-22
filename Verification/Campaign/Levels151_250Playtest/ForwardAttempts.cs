#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
using Move = HeartOfTheRain.Verification.ChapterFourPlayerProbe.Action;

namespace HeartOfTheRain.Verification
{
    // Editor-only workload. Uses the settled-board scoring function shared with the Chapter 4 Android runner.
    public static class ForwardAttempts
    {
        [Serializable] sealed class Trial
        {
            public int seed, style, turns, left, minimumChoices, longestDrought;
            public string status, terminalFingerprint, error;
            public Goal[] remaining;
            public List<string> inputs = new List<string>();
            public string[] observed;
        }

        [Serializable] sealed class LevelResult
        {
            public int level, budget, playableCells;
            public string name, engine;
            public Goal[] opening;
            public List<Trial> trials = new List<Trial>();
        }

        public static void Run()
        {
            string folder = Environment.GetEnvironmentVariable("HOTR_100_ATTEMPTS");
            string requested = Environment.GetEnvironmentVariable("HOTR_100_LEVELS");
            if (string.IsNullOrEmpty(folder)) throw new InvalidOperationException("Set HOTR_100_ATTEMPTS.");
            int[] numbers = string.IsNullOrWhiteSpace(requested) ? Enumerable.Range(151,100).ToArray() :
                requested.Split(',').Select(int.Parse).ToArray();
            if (numbers.Distinct().Count()!=numbers.Length || numbers.Any(n=>n<151 || n>250))
                throw new InvalidOperationException("Choose distinct levels between 151 and 250.");
            Directory.CreateDirectory(folder);
            int faults=0;
            foreach (int n in numbers)
            {
                string path=Path.Combine(Application.dataPath,$"HeartOfTheRain/M47/Data/Levels/C{(n-1)/50+1:D2}_L{n}.json");
                var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(path));
                var report=new LevelResult { level=n, name=level.name, budget=level.movesProposal,
                    engine=Application.unityVersion, playableCells=level.activeCells.Length, opening=level.goals };
                int[] seeds=new[]{level.tileSeed}.Concat(level.retryOpeningSeeds).ToArray();
                if (seeds.Length!=3 || seeds.Distinct().Count()!=3) throw new InvalidOperationException("Missing configured seeds.");
                foreach (int seed in seeds)
                    for (int style=0;style<3;style++)
                    {
                        var trial=new Trial {seed=seed,style=style,minimumChoices=int.MaxValue};
                        report.trials.Add(trial);
                        try { Play(level,trial); }
                        catch (Exception error) { trial.status="Fault"; trial.error=error.ToString(); faults++; }
                    }
                File.WriteAllText(Path.Combine(folder,$"Level{n}.json"),JsonUtility.ToJson(report));
                Debug.Log($"FORWARD_BOARD {n} clears={report.trials.Count(t=>t.status=="Won")}/{report.trials.Count} faults={report.trials.Count(t=>t.status=="Fault")}");
            }
            Debug.Log($"FORWARD_RANGE levels={numbers.Length} trials={numbers.Length*9} faults={faults}");
            EditorApplication.Exit(faults==0?0:1);
        }

        internal static Move Guided(BoardModel board)
        {
            if (board.Turn>1) return null;
            switch(board.Level.globalLevel)
            {
                case 161: return Swap(6,7+board.Turn,5,7+board.Turn);
                case 182: return board.Turn==0 ? Swap(8,8,8,9) : null;
                case 185: return board.Turn==0 ? Swap(5,7,5,8) : Swap(2,7,2,8);
                case 231: return board.Turn==0 ? Swap(5,6,5,5) : Swap(7,5,7,4);
                case 235: return board.Turn==0 ? Swap(2,5,1,5) : null;
                case 181:
                    if (board.Turn!=0) return null;
                    var state=board.Checkpoint();
                    foreach(var pair in board.LegalSwaps().Where(pair=>pair.All(cell=>board.At(cell.x,cell.y)?.family=="gem")))
                    {
                        var copy=BoardModel.FromCheckpoint(board.Level,state);
                        var turn=copy.Swap(pair[0].x,pair[0].y,pair[1].x,pair[1].y);
                        if(turn.steps.SelectMany(s=>s.damage).Any(d=>d.family=="blossomreel" && d.afterHP<d.beforeHP))
                            return Swap(pair[0].x,pair[0].y,pair[1].x,pair[1].y);
                    }
                    throw new InvalidOperationException("No Blossom Reel tutorial gesture.");
                default: return null;
            }
        }

        static Move Swap(int ax,int ay,int bx,int by) => new Move {kind="swap",ax=ax,ay=ay,bx=bx,by=by};

        public static void GuidedWins()
        {
            string input=Environment.GetEnvironmentVariable("HOTR_100_ATTEMPTS");
            string output=Path.Combine(Path.GetDirectoryName(input),"GuidedWins");
            Directory.CreateDirectory(output);
            foreach(int number in new[] {231,235,161,181,182,185})
            {
                var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Application.dataPath,
                    $"HeartOfTheRain/M47/Data/Levels/C{(number-1)/50+1:D2}_L{number}.json")));
                var forward=JsonUtility.FromJson<LevelResult>(File.ReadAllText(Path.Combine(input,$"Level{number}.json")));
                CampaignReplay witness=null;
                foreach(var trial in forward.trials.Where(t=>t.seed==level.tileSeed && t.status=="Won").OrderBy(t=>t.turns))
                {
                    var state=new BoardModel(level,(uint)trial.seed);
                    var moves=new List<ReplayMove>();
                    foreach(var text in trial.inputs)
                    {
                        var xy=text.Substring(1).Split(',').Select(int.Parse).ToArray();
                        var action=new ReplayMove {kind=text[0]=='s'?"swap":"tap",ax=xy[0],ay=xy[1],
                            bx=xy.Length==4?xy[2]:xy[0],by=xy.Length==4?xy[3]:xy[1],before=CampaignReplayRules.Fingerprint(state)};
                        var expected=Guided(state);
                        if(expected!=null && (expected.kind!=action.kind || expected.ax!=action.ax || expected.ay!=action.ay ||
                            expected.bx!=action.bx || expected.by!=action.by))
                            throw new InvalidOperationException("The level "+number+" witness did not obey the first-visit guide.");
                        var turn=action.kind=="tap"?state.Tap(action.ax,action.ay):state.Swap(action.ax,action.ay,action.bx,action.by);
                        if(!turn.accepted)break;
                        state.Validate();
                        string before=JsonUtility.ToJson(state.Checkpoint());
                        state=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(before));
                        if(before!=JsonUtility.ToJson(state.Checkpoint()))throw new InvalidOperationException("Guided restore differs.");
                        action.after=CampaignReplayRules.Fingerprint(state);
                        moves.Add(action);
                    }
                    if(state.Status!="Won" || state.Goals.Values.Any(v=>v!=0) ||
                        CampaignReplayRules.Fingerprint(state)!=trial.terminalFingerprint)continue;
                    witness=new CampaignReplay {level=number,seed=trial.seed,budget=level.movesProposal,
                        expectedStatus="Won",actions=moves.ToArray()};
                    break;
                }
                if(witness==null)throw new InvalidOperationException("Missing first-visit win for "+number);
                File.WriteAllText(Path.Combine(output,$"Level{number}.json"),JsonUtility.ToJson(witness,true));
                Debug.Log($"GUIDED_FIRST_VISIT_WIN {number} {witness.actions.Length}/{witness.budget}");
            }
            EditorApplication.Exit(0);
        }

        public static void ReservoirObstructions()
        {
            string input=Environment.GetEnvironmentVariable("HOTR_100_ATTEMPTS");
            int levels=0,turns=0,horizontal=0,vertical=0,hits=0;
            foreach (int number in Enumerable.Range(201,50))
            {
                var forward=JsonUtility.FromJson<LevelResult>(File.ReadAllText(Path.Combine(input,$"Level{number}.json")));
                if (!forward.opening.Any(goal=>goal.family=="riverfish")) continue;
                var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Application.dataPath,
                    $"HeartOfTheRain/M47/Data/Levels/C05_L{number}.json")));
                levels++;
                foreach (var trial in forward.trials)
                {
                    var board=new BoardModel(level,(uint)trial.seed);
                    foreach(var text in trial.inputs)
                    {
                        var xy=text.Substring(1).Split(',').Select(int.Parse).ToArray();
                        var turn=text[0]=='s'?board.Swap(xy[0],xy[1],xy[2],xy[3]):board.Tap(xy[0],xy[1]);
                        if(!turn.accepted) throw new InvalidOperationException($"Replay failed on {number}/{trial.seed}: {text}");
                        turns++;
                        foreach(var step in turn.steps)
                        {
                            foreach(var hit in step.damage.Where(d=>d.family=="springreservoir" || d.family=="fishcapsule" || d.family=="riverfish"))
                            {
                                if(hit.beforeHP!=hit.afterHP+1 || hit.afterHP<0)
                                    throw new InvalidOperationException($"Invalid hit on {hit.family} at level {number}");
                                hits++;
                            }
                            if(step.kind!="gravity" || step.motion.Count==0) continue;
                            var routes=step.motion.Where(m=>step.before.pieces.Any(p=>p.id==m.id && p.family=="fishcapsule")).ToArray();
                            if(routes.Length==0) continue;
                            var occupied=new HashSet<int>(step.before.pieces.Select(p=>p.y*level.columns+p.x));
                            foreach(var m in routes)
                            {
                                var capsule=step.before.pieces.Single(p=>p.id==m.id);
                                var other=step.before.pieces.Single(p=>p.ownerId==capsule.id && p.id!=capsule.id);
                                var target=step.after.pieces.Single(p=>p.id==capsule.id);
                                var mate=step.after.pieces.Single(p=>p.id==other.id);
                                int dx=capsule.horizontal?1:0,dy=capsule.horizontal?0:1;
                                if(m.fromX!=capsule.x || m.fromY!=capsule.y || m.toX!=target.x || m.toY!=target.y ||
                                    target.x!=capsule.x || target.y>=capsule.y || other.x!=capsule.x+dx || other.y!=capsule.y+dy ||
                                    mate.x!=target.x+dx || mate.y!=target.y+dy || mate.ownerId!=target.id ||
                                    target.horizontal!=capsule.horizontal || target.hp!=capsule.hp || target.hp!=mate.hp)
                                    throw new InvalidOperationException($"Capsule {capsule.id} split or changed during a fall on {number}/{trial.seed}.");
                                occupied.Remove(capsule.y*level.columns+capsule.x);
                                occupied.Remove(other.y*level.columns+other.x);
                                bool Empty(int x,int y)=>board.Inside(x,y) && !occupied.Contains(y*level.columns+x);
                                for(int y=capsule.y-1;y>=target.y;y--)
                                    if(!Empty(capsule.x,y) || !Empty(capsule.x+dx,y+dy))
                                        throw new InvalidOperationException($"Capsule crossed a blocker or board edge on {number}/{trial.seed}.");
                                if(Empty(target.x,target.y-1) && Empty(target.x+dx,target.y-1+dy))
                                    throw new InvalidOperationException($"Capsule stopped without support on {number}/{trial.seed}.");
                                occupied.Add(target.y*level.columns+target.x);
                                occupied.Add(mate.y*level.columns+mate.x);
                                if(capsule.horizontal)horizontal++;else vertical++;
                            }
                        }
                    }
                    if(CampaignReplayRules.Fingerprint(board)!=trial.terminalFingerprint)
                        throw new InvalidOperationException($"Reservoir trial ended differently on {number}/{trial.seed}.");
                }
            }
            if(levels!=21 || horizontal==0 || vertical==0 || hits==0)throw new InvalidOperationException("Insufficient capsule coverage.");
            Debug.Log($"CAPSULE_SWEEP levels={levels} turns={turns} horizontal={horizontal} vertical={vertical} hits={hits}");
            EditorApplication.Exit(0);
        }

        static void Play(LevelData level, Trial trial)
        {
            var board=new BoardModel(level,(uint)trial.seed);
            board.ValidateCampaignOpening();
            var observed=new HashSet<string>();
            int drought=0;
            while(board.Status=="Playing" && trial.turns<level.movesProposal)
            {
                var choices=ChapterFourPlayerProbe.Choices(board);
                trial.minimumChoices=Math.Min(trial.minimumChoices,choices.Count);
                var guide=trial.seed==level.tileSeed ? Guided(board) : null;
                var action=guide ?? ChapterFourPlayerProbe.Pick(board,choices,trial.style);
                if(action==null) throw new InvalidOperationException("Playing board offered no move.");
                var before=board.Snapshot();
                trial.inputs.Add(action.kind=="tap" ? $"t{action.ax},{action.ay}" : $"s{action.ax},{action.ay},{action.bx},{action.by}");
                var turn=action.kind=="tap" ? board.Tap(action.ax,action.ay) : board.Swap(action.ax,action.ay,action.bx,action.by);
                if(!turn.accepted || before.moves!=board.Moves+1 || before.turn+1!=board.Turn)
                    throw new InvalidOperationException("Rejected or incorrectly charged move: "+turn.reason);
                board.Validate();
                string checkpoint=JsonUtility.ToJson(board.Checkpoint());
                board=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(checkpoint));
                if(checkpoint!=JsonUtility.ToJson(board.Checkpoint())) throw new InvalidOperationException("Checkpoint changed during restore.");
                trial.turns++;
                bool progress=before.goals.Any(g=>board.Goals[g.family]<g.count);
                foreach(var step in turn.steps)
                {
                    if(step.damage.Any(d=>d.afterHP<d.beforeHP) || step.petalChanges?.Any(p=>p.placed)==true) progress=true;
                    foreach(var hit in step.damage) observed.Add(hit.family);
                    if(step.emissions!=null) foreach(var emission in step.emissions) observed.Add(emission.payload.ToString());
                }
                drought=progress?0:drought+1;
                trial.longestDrought=Math.Max(trial.longestDrought,drought);
            }
            trial.left=board.Moves;
            trial.remaining=board.Snapshot().goals;
            trial.status=board.Status;
            trial.terminalFingerprint=CampaignReplayRules.Fingerprint(board);
            trial.observed=observed.OrderBy(name=>name).ToArray();
            if(board.Status=="Won")
            {
                if(board.Goals.Values.Any(count=>count!=0)) throw new InvalidOperationException("Win before all objectives cleared.");
            }
            else if(board.Status!="Out of moves" || board.Moves!=0)
                throw new InvalidOperationException("Unexpected end of attempt: "+board.Status);
        }
    }
}
#endif
