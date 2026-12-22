using System;
using System.Collections.Generic;
using System.Linq;

namespace HeartOfTheRain.M46
{
    public sealed partial class BoardModel
    {
        // A bank is a set of cells, not a population of hens to redistribute.
        // On 469 one hen alternates with thirteen. On 484 the second bank is empty.
        Dictionary<int,int> coopCells;
        int coopPeriod, eggQuota;
        public int CoopPhase { get; private set; }

        void InitializeCoops()
        {
            if (!Goals.TryGetValue("goldenegg",out eggQuota)) return;
            if (!Level.IsChapterTen || eggQuota <= 0) throw new ArgumentException("Invalid Golden Egg goal.");
            coopCells = new Dictionary<int,int>();
            foreach (var cell in Level.obstacles.Concat(Level.AllReferenceVaults()
                .SelectMany(v => v.payload ?? Array.Empty<ObstacleCell>())).Where(p=>p.family=="coop"))
            {
                if (cell.color < 0 || cell.color > 3 || cell.hp != 1 || !Inside(cell.x,cell.y) ||
                    cell.horizontal || cell.reverse || !coopCells.TryAdd(Key(cell.x,cell.y),cell.color))
                    throw new ArgumentException("Invalid coop cell or phase.");
            }
            if (coopCells.Count == 0) throw new ArgumentException("Golden Eggs require coops.");
            coopPeriod = Math.Max(2,1 + coopCells.Values.Max());
            if (coopPeriod != 2 && (coopPeriod != 4 || coopCells.Values.Distinct().Count()!=4))
                throw new ArgumentException("Incomplete coop rotation.");
        }

        void AddCoop(ObstacleCell cell)
        {
            if (coopCells == null || !coopCells.TryGetValue(Key(cell.x,cell.y),out int bank) || bank != cell.color)
                throw new ArgumentException("Missing coop bank.");
            Add(new Piece { family="coop", x=cell.x, y=cell.y, color=bank, hp=1, occupied=bank==CoopPhase });
        }

        // Hit has already de-duplicated contacts from the same activation.
        // Later cascades can collect another egg from the same occupied coop.
        void HitCoop(Piece coop,BoardStep step,float time)
        {
            if (!coop.occupied || !GoalPending("goldenegg")) return;
            GoalDelta("goldenegg",-1);
            step.collections.Add(new GoalCollection { family="goldenegg", x=coop.x, y=coop.y,
                launch=time, arrival=time+.60f });
            step.duration=Math.Max(step.duration,time+.60f);
            if (GoalPending("goldenegg")) return;

            // Both the empty and occupied houses make way for gravity immediately.
            float last = step.collections.Where(c=>c.family=="goldenegg").Max(c=>c.launch);
            foreach (int key in coopCells.Keys)
            {
                var body=Pieces[key];
                Pieces.Remove(key);
                step.removed.Add(new Removed { piece=body.Copy(), time=last+.075f, cause="obstacle" });
            }
        }

        void RotateCoops(TurnResult result)
        {
            if (!GoalPending("goldenegg")) return;
            // Keep the original bank through every secondary contact in a move.
            // A covered vault still follows the turn clock. Tools don't advance it.
            var step = Pieces.Values.Any(p=>p.family=="coop") ? Start("coopShift",.32f,"Hens change coops") : null;
            CoopPhase=Turn%coopPeriod;
            if (step==null) return;
            foreach (int key in coopCells.Keys)
            {
                var coop=Pieces[key];
                coop.occupied=coop.color==CoopPhase;
            }
            Finish(step,result);
        }

        void RestoreCoopPhase()
        {
            if (coopPeriod > 0 && GoalPending("goldenegg")) CoopPhase=Turn%coopPeriod;
        }

        void ValidateCoops(int remaining)
        {
            if (coopCells==null || remaining<0 || remaining>eggQuota)
                throw new InvalidOperationException("Invalid Golden Egg quota.");
            int actual=0;
            foreach (var p in Pieces.Values)
            {
                if (p.family!="coop") continue;
                if (p.hp!=1 || p.ownerId!=0 || p.power!=-1 || !coopCells.TryGetValue(Key(p.x,p.y),out int bank) ||
                    bank!=p.color || p.occupied!=(bank==CoopPhase))
                    throw new InvalidOperationException("Invalid hen position.");
                actual++;
            }
            if (actual==0 && remaining==eggQuota)
                foreach (var v in Level.AllReferenceVaults())
                    if (At(v.x,v.y)?.family=="referencevault") actual+=v.payload.Count(p=>p.family=="coop");
            if (actual!=(remaining>0 ? coopCells.Count : 0)) throw new InvalidOperationException("Coop count differs from quota.");
        }

        int VaultGhostBoxes(bool closedOnly) => Level.AllReferenceVaults()
            .Where(v=>!closedOnly || At(v.x,v.y)?.family=="referencevault")
            .Sum(v=>v.payload?.Count(p=>p.family=="ghostbox") ?? 0);
    }
}
