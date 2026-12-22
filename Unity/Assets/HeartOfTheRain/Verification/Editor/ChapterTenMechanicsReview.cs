#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEngine;
using HeartOfTheRain.M48;

namespace HeartOfTheRain.Verification
{
    public static class ChapterTenMechanicsReview
    {
        static void Require(bool ok,string detail)
        {
            if (!ok) throw new InvalidOperationException(detail);
        }

        static LevelData Read(int level) => JsonUtility.FromJson<LevelData>(File.ReadAllText(
            Path.Combine(Application.dataPath,"HeartOfTheRain","M47","Data","Levels",$"C{(level-1)/50+1:00}_L{level}.json")));

        static BoardModel Restore(BoardModel board)
        {
            string original = JsonUtility.ToJson(board.Checkpoint());
            var state = JsonUtility.FromJson<BoardCheckpoint>(original);
            var restored = BoardModel.FromCheckpoint(board.Level,state);
            Require(state.version==18 && original==JsonUtility.ToJson(restored.Checkpoint()),
                $"L{board.Level.globalLevel} changed on restore.");
            return restored;
        }

        static void Reject(Action operation,string error)
        {
            try { operation(); }
            catch (ArgumentException) { return; }
            catch (InvalidOperationException) { return; }
            throw new InvalidOperationException(error);
        }

        static Piece[] Coops(BoardModel board) => board.Pieces.Values.Where(p=>p.family=="coop").ToArray();

        static void CheckToolsAndRestore()
        {
            var level=Read(451);
            var board=new BoardModel(level);
            var inventory=new BoosterInventory();
            var idle=Coops(board).First(p=>!p.occupied);
            var hen=Coops(board).First(p=>p.occupied);
            string start=JsonUtility.ToJson(board.Checkpoint());
            var miss=board.UseBooster(BoosterKind.Hammer,idle.x,idle.y,inventory);
            Require(!miss.accepted && inventory.Count(BoosterKind.Hammer)==3 &&
                start==JsonUtility.ToJson(board.Checkpoint()),"Empty coop spent a Hammer or mutated the board.");
            var hit=board.UseBooster(BoosterKind.Hammer,hen.x,hen.y,inventory);
            Require(hit.accepted && inventory.Count(BoosterKind.Hammer)==2 && board.Moves==30 &&
                board.Goals["goldenegg"]==49 && board.CoopPhase==0 && board.Turn==0,
                "Hammer should release one egg without advancing the flock.");
            board=Restore(board);
            var tampered=board.Checkpoint();
            tampered.board.pieces.First(p=>p.family=="coop" && p.occupied).occupied=false;
            Reject(()=>BoardModel.FromCheckpoint(level,tampered),"Missing hen survived checkpoint validation.");
            var wrongBank=board.Checkpoint();
            wrongBank.board.pieces.First(p=>p.family=="coop").color=3;
            Reject(()=>BoardModel.FromCheckpoint(level,wrongBank),"Altered coop cycle survived restore.");
            var dirty=Read(451);
            dirty.obstacles.First(p=>p.family=="coop").color=-1;
            Reject(()=>new BoardModel(dirty),"Missing coop phase was accepted.");
        }

        static void CheckBank(int level,params int[] expected)
        {
            var board=new BoardModel(Read(level));
            for (int i=0; i<expected.Length; i++)
            {
                var hens=Coops(board).Where(p=>p.occupied).ToArray();
                Require(hens.Length==expected[i],$"Wrong starting bank on {level} turn {i}.");
                if (level==472)
                {
                    var corner=new[] {(0,9),(8,9),(8,0),(0,0)}[i%4];
                    Require((hens[0].x,hens[0].y)==corner,"A hen skipped its clockwise corner.");
                }
                if (i==expected.Length-1) break;
                // Use the first legal swap so the goal remains for the next bank.
                var pair=board.LegalSwaps().First();
                var turn=board.Swap(pair[0].x,pair[0].y,pair[1].x,pair[1].y);
                Require(turn.accepted && board.Goals["goldenegg"]>0,$"Could not inspect cycle on {level}.");
                board=Restore(board);
            }
        }

        static void CheckRefills()
        {
            var level=Read(498);
            var board=new BoardModel(level);
            // Empty one cell in each of the five starting lanes below the sculptures.
            var stock=new BoosterInventory();
            var result=board.UseBooster(BoosterKind.Ram,6,4,stock);
            Require(result.accepted && board.Moves==level.movesProposal,"Refill exercise failed.");
            for (int x=4; x<=8; x++)
                for (int y=0; y<5; y++)
                    Require(board.At(x,y)!=null,$"L498 drained below a sculpture at {x},{y}.");
            Restore(board);
        }

        static void CheckReplays()
        {
            int levels=0, contacts=0, rotations=0, houses=0, dryTurns=0, revealed=0;
            string folder=Environment.GetEnvironmentVariable("HOTR_CHAPTER10_ROUTES");
            for (int n=451; n<=499; n++)
            {
                var level=Read(n);
                if (!level.goals.Any(g=>g.family=="goldenegg")) continue;
                levels++;
                var replay=JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(Path.Combine(folder,$"Level{n}.json")));
                var board=new BoardModel(level,(uint)replay.seed);
                foreach (var move in replay.actions)
                {
                    int old=board.Goals["goldenegg"];
                    Require(CampaignReplayRules.Apply(board,move,out var turn,out string issue),$"{n} {issue}");
                    int eggs=0;
                    foreach (var step in turn.steps)
                    {
                        var flights=step.collections.Where(c=>c.family=="goldenegg").ToArray();
                        var removed=step.removed.Where(r=>r.piece.family=="coop").ToArray();
                        foreach (var egg in flights)
                            Require(egg.amount==1 && egg.arrival>egg.launch && step.before.pieces.Concat(step.created)
                                .Any(p=>p.family=="coop" && p.occupied && p.x==egg.x && p.y==egg.y),
                                $"Missing source hen on {n}.");
                        if (removed.Length>0)
                            Require(flights.Length>0 && removed.Min(p=>p.time)>=flights.Max(f=>f.launch) &&
                                !step.after.pieces.Any(p=>p.family=="coop") &&
                                step.after.goals.Single(g=>g.family=="goldenegg").count==0,
                                $"Coops disappeared before the final egg at {n}.");
                        eggs+=flights.Length;
                        houses+=removed.Length;
                        revealed+=step.created.Count(c=>c.family=="coop");
                    }
                    var live=Coops(board);
                    int shifts=turn.steps.Count(s=>s.kind=="coopShift");
                    Require(shifts==(live.Length>0 ? 1 : 0) && old-board.Goals["goldenegg"]==eggs,
                        $"Incorrect Golden Egg quota or phase at {n} turn {board.Turn}.");
                    foreach (var coop in live)
                        Require(coop.occupied==(coop.color==board.Turn%(n==472 ? 4 : 2)), "Unexpected bank.");
                    contacts+=eggs;
                    rotations+=shifts;
                    if (eggs==0) dryTurns+=shifts;
                }
                Require(board.Status=="Won" && Coops(board).Length==0,$"Incomplete coop route {n}.");
            }
            Require(levels==24 && houses==369 && revealed==6 && contacts>0 && dryTurns>0,
                "Missing occupied, vacant, bank shift or vault examples.");
            Debug.Log($"CHAPTER10_MECHANICS_OK levels={levels} eggs={contacts} shifts={rotations} noEggShifts={dryTurns} removals={houses} vault={revealed}");
        }

        public static void Run()
        {
            CheckToolsAndRestore();
            CheckBank(451,10,10,10);
            CheckBank(462,6,4,6);
            CheckBank(469,1,13,1);
            CheckBank(472,1,1,1,1,1);
            CheckBank(475,5,5,5);
            CheckBank(484,23,0,23);
            CheckRefills();
            CheckReplays();
        }
    }
}
#endif
