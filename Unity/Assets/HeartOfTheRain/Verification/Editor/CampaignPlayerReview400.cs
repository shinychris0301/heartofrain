#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    // Forward-only diagnostic players. The visible policy reads the current
    // pieces only; it never previews refills, rolls back a move or uses tools.
    public static class CampaignPlayerReview400 {
        [Serializable] sealed class Action {
            public string kind,before,after; public int ax,ay,bx,by;
        }
        [Serializable] sealed class RecordedRoute {
            public uint seed;
            public Action[] path,actions;
        }
        [Serializable] sealed class Trial {
            public uint seed; public string policy,status,error="",source="";
            public int actions,freeActions,remainingGoals,remainingMoves,turnsWithoutProgress,maxVacancies,checkpointChecks;
            public List<Action> path=new List<Action>();
        }
        [Serializable] sealed class LevelReview {
            public int level,columns,rows,cells,moves,openingPowers,openingLegal,openingVacancies,openingSprites;
            public string sha256,error=""; public string[] mask,goals,obstacles,introductions;
            public bool freeRam,freeAxe,freeHammer,freeAtlas,guidedSwaps;
            public Trial clear,previousRoute;
            public List<Trial> trials=new List<Trial>();
        }
        [Serializable] sealed class Report {
            public string status="RUNNING",utc;
            public string scope="Production Unity board model and opening sprite bindings for all 50 levels. Random and visible-board forward-only policies sample difficulty; previous checked routes separately prove solvability at their stated seeds. Neither measures human win rates or tests the actual device.";
            public int levelsComplete,trials,wins,losses,faults,openingChecks,verifiedClears,originalSeedClears,levelsWithSampledWin;
            public bool mainAssetsLinked,releaseDimensionsPassed;
            public List<LevelReview> levels=new List<LevelReview>();
        }
        static string IntegratedOutput=>Environment.GetEnvironmentVariable("HOTR_INTEGRATED_CAMPAIGN_OUTPUT");
        static string Output=>IntegratedOutput??Environment.GetEnvironmentVariable("HOTR_REVIEW400_OUTPUT")??"../Verification/Evidence/GoldenHeart/Review400";
        static readonly int[] Reviews = {
            403,404,405,407,410,411,413,414,415,416,417,418,419,421,422,423,425,427,429,430,431,432,433,434,435,
            437,439,440,441,442,443,444,445,446,447,448,449,450,451,452,453,454,455,456,458,459,484,463,466,469
        };
        static string Sha(string value){using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(value))).Replace("-","").ToLowerInvariant();}
        static Action Swap(Cell[] cells)=>new Action{kind="swap",ax=cells[0].x,ay=cells[0].y,bx=cells[1].x,by=cells[1].y};
        static TurnResult Apply(BoardModel board,Action action) {
            switch(action.kind) {
                case "tap": return board.Tap(action.ax,action.ay);
                case "swap": return board.Swap(action.ax,action.ay,action.bx,action.by);
                case "atlas": return board.UseFreeOpeningAtlas();
                case "ram": return board.UseFreeOpeningRam();
                case "axe": return board.UseFreeOpeningAxe();
                default: throw new InvalidOperationException("Unknown action " + action.kind);
            }
        }
        static bool FreePending(BoardModel b) => b.OpeningHammerPending || b.OpeningRamPending || b.OpeningAxePending || b.OpeningAtlasPending;
        static Action FreeAction(BoardModel b) {
            if(b.OpeningHammerPending) return new Action {kind="tap",ax=b.Level.freeOpeningHammerX,ay=b.Level.freeOpeningHammerY};
            if(b.GuidedOpeningRamPending) return new Action {kind="tap",ax=b.Level.columns/2,ay=b.Level.freeOpeningRamRow};
            if(b.GuidedOpeningAxePending) return new Action {kind="tap",ax=b.Level.freeOpeningAxeColumn,ay=b.Level.rows/2};
            if(b.OpeningRamPending) return new Action {kind="ram"};
            if(b.OpeningAxePending) return new Action {kind="axe"};
            return new Action {kind="atlas"};
        }
        static List<Action> Choices(BoardModel board){
            var choices=board.LegalSwaps().Select(Swap).ToList();
            if(board.LaserOpeningPending442)
                return choices.Where(a=>board.IsLaserOpeningSwap442(a.ax,a.ay,a.bx,a.by)).ToList();
            foreach(var power in board.Pieces.Values.Where(board.CanActivatePower).OrderBy(p=>p.id))choices.Add(new Action{kind="tap",ax=power.x,ay=power.y});
            return choices;
        }
        static int ColorAt(BoardModel b,Action a,int x,int y){
            Piece p;
            if(x==a.ax&&y==a.ay)p=b.At(a.bx,a.by);
            else if(x==a.bx&&y==a.by)p=b.At(a.ax,a.ay);
            else p=b.At(x,y);
            return p!=null&&p.family=="gem"?p.color:-1;
        }
        static HashSet<int> Matched(BoardModel b,Action a){
            var found=new HashSet<int>();
            foreach(var cell in new[]{new Cell(a.ax,a.ay),new Cell(a.bx,a.by)}){
                int color=ColorAt(b,a,cell.x,cell.y);if(color<0)continue;
                foreach(var d in new[]{new Cell(1,0),new Cell(0,1)}){
                    var line=new List<int>{cell.y*b.Level.columns+cell.x};
                    foreach(int sign in new[]{-1,1})for(int n=1;n<Math.Max(b.Level.columns,b.Level.rows);n++){
                        int x=cell.x+d.x*n*sign,y=cell.y+d.y*n*sign;
                        if(!b.Inside(x,y)||ColorAt(b,a,x,y)!=color)break;
                        line.Add(y*b.Level.columns+x);
                    }
                    if(line.Count>=3)found.UnionWith(line);
                }
                for(int dy=-1;dy<=0;dy++)for(int dx=-1;dx<=0;dx++){
                    int x=cell.x+dx,y=cell.y+dy;
                    if(b.Inside(x,y)&&b.Inside(x+1,y)&&b.Inside(x,y+1)&&b.Inside(x+1,y+1)&&
                        ColorAt(b,a,x,y)==color&&ColorAt(b,a,x+1,y)==color&&ColorAt(b,a,x,y+1)==color&&ColorAt(b,a,x+1,y+1)==color)
                        found.UnionWith(new[]{y*b.Level.columns+x,y*b.Level.columns+x+1,(y+1)*b.Level.columns+x,(y+1)*b.Level.columns+x+1});
                }
            }
            return found;
        }
        static double VisibleScore(BoardModel b,Action a){
            var origin=b.At(a.ax,a.ay);var partner=a.kind=="swap"?b.At(a.bx,a.by):null;
            if(origin?.family=="power"&&partner?.family=="power")return 45;
            if(a.kind=="tap"){
                // Estimate usefulness from visible targets, without running the
                // power planner or sampling the future model state.
                int near=b.Pieces.Values.Count(p=>p.family!="gem"&&p.family!="power"&&
                    (p.x==origin.x||p.y==origin.y||Math.Abs(p.x-origin.x)+Math.Abs(p.y-origin.y)<=2));
                return 8+Math.Min(near,12)*2+(origin.power==7?20:0);
            }
            var matched=Matched(b,a);double score=matched.Count;
            if(matched.Count>=4)score+=8;
            var owners=new HashSet<int>();
            foreach(int key in matched){int x=key%b.Level.columns,y=key/b.Level.columns;
                foreach(var d in new[]{new Cell(-1,0),new Cell(1,0),new Cell(0,-1),new Cell(0,1)}){
                    var p=b.At(x+d.x,y+d.y);if(p==null||p.family=="gem"||p.family=="power"||p.family=="safe"||p.family=="laser"||p.family=="case"||p.family=="ironseal")continue;
                    owners.Add(p.ownerId==0?p.id:p.ownerId);
                }
            }
            score+=owners.Count*5;
            if(b.CoveredFloor.Count>0&&matched.Any(b.CoveredFloor.Contains))score+=matched.Count(k=>!b.CoveredFloor.Contains(k))*4;
            var safe=b.Pieces.Values.FirstOrDefault(p=>p.IsAnchor&&p.family=="safe");
            if(safe!=null)score+=matched.Count(k=>ColorAt(b,a,k%b.Level.columns,k/b.Level.columns)==safe.color)*3;
            if(origin?.family=="power"||partner?.family=="power")score+=5;
            return score;
        }
        internal static ReplayMove ChooseVisibleGesture(BoardModel board,System.Random tieBreaks){
            var choices=Choices(board);
            var selected=choices.Select(a=>new {action=a,score=VisibleScore(board,a)+tieBreaks.NextDouble()*2})
                .OrderByDescending(entry=>entry.score).FirstOrDefault()?.action;
            return selected==null?null:new ReplayMove{kind=selected.kind,ax=selected.ax,ay=selected.ay,
                bx=selected.kind=="tap"?selected.ax:selected.bx,by=selected.kind=="tap"?selected.ay:selected.by};
        }
        static void Need(bool valid,string reason){if(!valid)throw new InvalidOperationException(reason);}
        static void CheckBoard(BoardModel board){
            board.Validate();
            Need(board.Pieces.Keys.All(board.Active.Contains)&&board.CoveredFloor.IsSubsetOf(board.Active),
                "Piece or floor coverage outside the active mask");
            Need(board.Pieces.Values.Where(p=>p.family=="gem").All(p=>RegularTiles402.Contains(p.color)),
                "Retired regular tile found");
            Need(board.Status=="Playing"||board.Status=="Won"||board.Status=="Out of moves",
                "Unexpected model terminal state: "+board.Status);
            Need(board.Status!="Won"||board.Goals.Values.All(n=>n==0),"Win leaves an uncleared objective");
        }
        static void Attempt(BoardModel board,Action action,Trial trial){
            int before=board.Goals.Values.Sum(),moves=board.Moves,turn=board.Turn;
            bool free=FreePending(board),checkReplay=trial.actions%5==0;
            var checkpoint=checkReplay?board.Checkpoint():null;
            if(!string.IsNullOrEmpty(action.before))Need(action.before==CampaignReplayRules.Fingerprint(board),"Recorded opening fingerprint differs");
            var result=Apply(board,action);
            Need(result!=null&&result.accepted,"Legal action rejected: " + result?.reason);
            int cost=free?0:1;
            Need(board.Moves==moves-cost&&board.Turn==turn+cost,"Incorrect move charge for "+action.kind);
            if(!string.IsNullOrEmpty(action.after))Need(action.after==CampaignReplayRules.Fingerprint(board),"Recorded result fingerprint differs");
            if(free)trial.freeActions++;else trial.actions++;
            trial.path.Add(action);
            if(before<=board.Goals.Values.Sum())trial.turnsWithoutProgress++;
            trial.maxVacancies=Math.Max(trial.maxVacancies,board.Active.Count-board.Pieces.Count);
            CheckBoard(board);
            if(checkpoint!=null){
                var restored=BoardModel.FromCheckpoint(board.Level,checkpoint);
                var replay=Apply(restored,action);
                Need(replay!=null&&replay.accepted&&JsonUtility.ToJson(restored.Checkpoint())==JsonUtility.ToJson(board.Checkpoint()),
                    "Checkpoint replay changes pieces, moves, goals, special state or RNG");
                trial.checkpointChecks++;
            }
        }
        static void Complete(Trial trial,BoardModel board){
            trial.status=board.Status;
            trial.remainingGoals=board.Goals.Values.Sum();
            trial.remainingMoves=board.Moves;
            Need(trial.status!="Playing","Route stopped with legal play remaining");
        }
        static Trial Play(LevelData level,uint seed,string policy){
            var trial=new Trial{seed=seed,policy=policy};
            try{
                var board=new BoardModel(level,seed);
                if(FreePending(board))Attempt(board,FreeAction(board),trial);
                Need(!FreePending(board),"The free opening tool remains pending");
                var random=new System.Random(unchecked((int)seed)^(policy=="visible"?400:117));
                while(board.Status=="Playing"&&trial.actions<level.movesProposal){
                    var choices=Choices(board);if(choices.Count==0)throw new InvalidOperationException("Playing board has no legal action");
                    Action chosen;
                    if(policy=="visible")chosen=choices.OrderByDescending(a=>VisibleScore(board,a)+random.NextDouble()*2).First();
                    else{var taps=choices.Where(a=>a.kind=="tap").ToArray();chosen=taps.Length>0&&random.Next(3)!=0?taps[random.Next(taps.Length)]:choices[random.Next(choices.Count)];}
                    Attempt(board,chosen,trial);
                }
                Complete(trial,board);
            }catch(Exception e){trial.status="FAULT";trial.error=e.ToString();}
            return trial;
        }

        internal static CampaignReplay RecordDraftReplay(LevelData level, int seed = 0, bool allowLoss = false)
        {
            if (seed == 0) seed = level.tileSeed;
            var trial = Play(level, (uint)seed, "visible");
            Need((trial.status == "Won" || allowLoss && trial.status == "Out of moves") && trial.freeActions == 0,
                $"Level {level.globalLevel} seed {seed} needs a verified unaided route. {trial.status}: {trial.error}");

            var board = new BoardModel(level, (uint)seed);
            var moves = new List<ReplayMove>();
            foreach (var action in trial.path)
            {
                var move = new ReplayMove
                {
                    kind = action.kind, ax = action.ax, ay = action.ay, bx = action.bx, by = action.by,
                    before = CampaignReplayRules.Fingerprint(board)
                };
                Need(Apply(board, action).accepted, $"Level {level.globalLevel} could not reproduce an accepted action.");
                move.after = CampaignReplayRules.Fingerprint(board);
                moves.Add(move);
            }
            return new CampaignReplay
            {
                level = level.globalLevel, seed = seed, budget = level.movesProposal,
                expectedStatus = trial.status, actions = moves.ToArray()
            };
        }

        internal static int SampleDraftClear(LevelData level, uint seed, string policy = "visible")
        {
            var trial = Play(level, seed, policy);
            Need(trial.status != "FAULT", $"Level {level.globalLevel} model fault for {policy} at seed {seed}: {trial.error}");
            return trial.status == "Won" ? trial.actions : 0;
        }

        static Trial ReplayReviewed(LevelData level,string root){
            int number=level.globalLevel;
            string filename=number<47?"CheckedRoute.json":number<49?"NativeChecks.json":"CheckedReplay.json";
            string folder="Review"+Reviews[number-1];
            string path=Path.Combine(root,folder,filename);
            var trial=new Trial{seed=(uint)level.tileSeed,policy="verified replay",source=folder+"/"+filename};
            try{
                Action[] actions;
                if(number==1){
                    trial.source="LevelOneObstacle403Verification";
                    actions=new[]{new Action{kind="swap",ax=5,ay=5,bx=5,by=6},new Action{kind="swap",ax=4,ay=6,bx=5,by=6},
                        new Action{kind="swap",ax=3,ay=3,bx=4,by=3},new Action{kind="tap",ax=8,ay=4},new Action{kind="swap",ax=1,ay=2,bx=2,by=2}};
                }else{
                    if(!File.Exists(path)){trial.status="SOURCE_MISSING";return trial;}
                    var recording=JsonUtility.FromJson<RecordedRoute>(File.ReadAllText(path));
                    actions=recording.path??recording.actions;
                    if(recording.seed!=0)trial.seed=recording.seed;
                }
                Need(actions!=null&&actions.Length>0,"The reviewed route contains no actions");
                var board=new BoardModel(level,trial.seed);
                if(FreePending(board)){
                    var free=FreeAction(board);
                    bool alreadyRecorded=actions[0].kind==free.kind&&(free.kind!="tap" ||
                        board.OpeningHammerPending&&actions[0].ax==free.ax&&actions[0].ay==free.ay);
                    if(!alreadyRecorded)Attempt(board,free,trial);
                }
                foreach(var action in actions)Attempt(board,action,trial);
                Complete(trial,board);
                Need(board.Status=="Won","The reviewed route did not clear the active definition");
            }catch(Exception e){trial.status="FAULT";trial.error=e.ToString();}
            return trial;
        }

        static void VerifyOpening(LevelData level,LevelReview row,M46AtlasBank atlas){
            var opening=new BoardModel(level);
            opening.ValidateCampaignOpening();
            CheckBoard(opening);
            Need(level.rows>=9&&level.rows<=11&&(level.columns==9||level.globalLevel==45&&
                level.columns==8&&level.rows==11&&level.activeCells.Length==83),"Unsupported campaign board dimensions");
            Need(level.activeCells.All(c=>c.x>=0&&c.x<level.columns&&c.y>=0&&c.y<level.rows)&&
                opening.Active.Count==level.activeCells.Length,"The authored mask has duplicate or out-of-range cells");
            Need(level.activeColors.OrderBy(c=>c).SequenceEqual(new[]{1,2,4,5}),"Opening palette differs from four approved regular tiles");
            row.mask=Enumerable.Range(0,level.rows).Reverse().Select(y=>new string(Enumerable.Range(0,level.columns)
                .Select(x=>opening.Inside(x,y)?'#':'.').ToArray())).ToArray();
            row.openingVacancies=opening.Active.Count-opening.Pieces.Count;
            row.openingLegal=FreePending(opening)?1:Choices(opening).Count;
            Need(row.openingLegal>0,"Keyboard-independent model has no opening action");
            var state=opening.Checkpoint();
            Need(JsonUtility.ToJson(state)==JsonUtility.ToJson(BoardModel.FromCheckpoint(level,state).Checkpoint()),
                "Opening checkpoint does not recover the same mask, goals, pieces and RNG");

            foreach(var piece in opening.Pieces.Values.Where(p=>p.IsAnchor&&p.family!="power")
                .GroupBy(BoardPresentation.BodyKey).Select(g=>g.First())){
                string key=BoardPresentation.BodyKey(piece);
                var sprite=atlas.Get(new DrawSprite{bank="body",key=key});
                Need(sprite!=null&&sprite.texture!=null&&sprite.rect.width>0&&sprite.rect.height>0,
                    "Missing opening tile or obstacle sprite: "+key);
                row.openingSprites++;
            }
            if(opening.Goals.ContainsKey("floor")||level.obstacles.Any(o=>o.family=="safe")){
                using(var surface=new CoveredFloorVisual255(level))
                    Need(surface.Surface!=null&&surface.Mask!=null&&surface.Tile!=null,"Missing generated floor surface, mask or tile");
            }else{
                Need(atlas.BoardSurface(level.globalLevel-1)!=null&&atlas.BoardMask(level.globalLevel-1)!=null,
                    "Missing bound campaign board surface or mask");
            }
        }
        public static void Run(){
            var report=new Report{utc=DateTime.UtcNow.ToString("o")};
            Directory.CreateDirectory(Output);
            try{
                var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
                var pre=AssetDatabase.LoadAssetAtPath<PreLevelAssets>("Assets/HeartOfTheRain/App/PreLevel/PreLevelAssets.asset");
                var boards=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");
                Need(pre&&ui&&boards&&pre.gameplay==ui&&ui.boards==boards&&ui.boards.levels.Length==HeartOfTheRain.App.Profile.CampaignProgression.MaxSupportedLevel,
                    "Main PreLevel and M48 assets do not share the complete campaign");
                report.mainAssetsLinked=true;
                var dimensionBlockers=HeartOfTheRain.App.RuStore.Editor.RuStoreReleasePreflight.CampaignDimensionBlockers();
                if(dimensionBlockers.Count!=0)throw new InvalidOperationException(string.Join(", ",dimensionBlockers));
                report.releaseDimensionsPassed=true;
                string routeRoot=Environment.GetEnvironmentVariable("HOTR_REVIEWED_ROUTE_ROOT")??"../Verification/Evidence/GoldenHeart";
                using(var atlas=new M46AtlasBank(boards))
                foreach(var asset in ui.boards.levels.Take(HeartOfTheRain.App.Profile.CampaignProgression.LevelsPerChapter)){
                    var level=JsonUtility.FromJson<LevelData>(asset.text);
                    Need(level.globalLevel==report.levels.Count+1&&AssetDatabase.GetAssetPath(asset)==
                        $"Assets/HeartOfTheRain/M47/Data/Levels/C01_L{level.globalLevel:D3}.json","Unexpected campaign index or authored asset path");
                    var row=new LevelReview{level=level.globalLevel,columns=level.columns,rows=level.rows,cells=level.activeCells.Length,moves=level.movesProposal,
                        sha256=Sha(asset.text),openingPowers=level.initialPowerUps?.Length??0,freeRam=level.freeOpeningRam,freeAxe=level.freeOpeningAxe,
                        freeHammer=level.freeOpeningHammer,freeAtlas=level.freeOpeningAtlas,guidedSwaps=level.guidedLaserOpening442,
                        goals=level.goals.Select(g=>g.family+":"+g.count).ToArray(),obstacles=level.obstacles.Select(o=>o.family).Distinct().OrderBy(s=>s).ToArray(),
                        introductions=ObstacleIntroductionRules.Plan(level,level.globalLevel-1,false,false).Select(c=>c.Family).ToArray()};
                    report.levels.Add(row);
                    try{
                        VerifyOpening(level,row,atlas);
                        report.openingChecks++;
                        foreach(string policy in new[]{"random","visible"})foreach(int offset in new[]{0,7919,15838}){
                            var trial=Play(level,(uint)(level.tileSeed+offset),policy);row.trials.Add(trial);report.trials++;
                            if(trial.status=="Won")report.wins++;else if(trial.status=="Out of moves")report.losses++;else report.faults++;
                        }
                        row.previousRoute=ReplayReviewed(level,routeRoot);
                        if(row.trials.Any(t=>t.status=="Won"))report.levelsWithSampledWin++;
                        row.clear=row.previousRoute.status=="Won"?row.previousRoute:row.trials.FirstOrDefault(t=>t.status=="Won");
                        if(row.clear!=null){
                            report.verifiedClears++;
                            if(row.clear.seed==(uint)level.tileSeed)report.originalSeedClears++;
                        }
                    }catch(Exception e){row.error=e.ToString();report.faults++;}
                    report.levelsComplete++;
                    File.WriteAllText(Path.Combine(Output,"NativePlayerDiagnostics.json"),JsonUtility.ToJson(report,true));
                    Debug.Log("Review400 L"+row.level+": "+row.trials.Count(t=>t.status=="Won")+"/"+row.trials.Count+" diagnostic clears, faults="+row.trials.Count(t=>t.status=="FAULT"));
                }
                report.status=report.faults!=0?"MODEL_FAULTS_FOUND":IntegratedOutput==null?"PASS_MODEL_INVARIANTS_WITH_DIFFICULTY_SAMPLING":
                    report.verifiedClears==50?"PASS_INTEGRATED_CAMPAIGN":"COMPLETED_WITH_UNVERIFIED_CLEARS";
            }catch(Exception e){report.faults++;report.status="FAILED_TO_COMPLETE";Debug.LogError(e);}
            File.WriteAllText(Path.Combine(Output,"NativePlayerDiagnostics.json"),JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.faults==0&&(IntegratedOutput==null||report.verifiedClears==50)?0:1);
        }
    }
}
#endif
