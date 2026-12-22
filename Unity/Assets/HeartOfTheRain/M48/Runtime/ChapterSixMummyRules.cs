using System;
using System.Collections.Generic;
using System.Linq;

namespace HeartOfTheRain.M46
{
    public sealed partial class BoardModel
    {
        internal const int MummyStages = 3;
        int[] mummyReserve;
        HashSet<int> mummyEntrances, concealedMummies;
        internal IReadOnlyList<int> RemainingMummiesByColumn => mummyReserve;

        HashSet<int> BombMummyRefillColumns(Activation request, List<Contact> contacts)
        {
            if (mummyReserve == null || request.kind != 21) return null;
            var columns = new HashSet<int>();
            foreach (var contact in contacts)
                if (mummyReserve[contact.x] > 0 && At(contact.x, contact.y)?.family == "egg")
                    columns.Add(contact.x);
            return columns.Count == 0 ? null : columns;
        }

        Piece ReelAfterMummyRefill(Piece piece, string activation, HashSet<int> columns)
        {
            if (columns == null || piece?.family != "blossomreel" || !piece.horizontal || piece.hp != 2 ||
                !DynamicPetalGoal) return null;
            var reel = piece.IsAnchor ? piece : Pieces.Values.First(p => p.id == piece.ownerId);
            if (acceptedDamage.Contains(activation + "/" + reel.id)) return null;
            return ReelReleaseLane(reel).Any(cell => columns.Contains(cell.x)) ? reel : null;
        }

        void DischargeReelsAfterMummyRefill(List<(Piece reel,Contact contact)> releases, HashSet<int> columns,
            TurnResult result, HashSet<int> dirty)
        {
            // The Bomb opens an egg column before the travelling horizontal reels hit its new occupants.
            // Other lanes and match discovery continue at the ordinary end of the power chain.
            columns.IntersectWith(releases.SelectMany(entry => ReelReleaseLane(entry.reel)).Select(cell => cell.x));
            ReferenceVerticalGravity(result, dirty, columns);
            var step = Start("reelDischarge", .3f, "Blossom Reels sweep across the refilled cells");
            float first = releases.Min(entry => entry.contact.time);
            foreach (var entry in releases)
                if (At(entry.reel.x, entry.reel.y) == entry.reel)
                    Hit(entry.reel, step, entry.contact.time-first, entry.contact.activation, true, entry.contact.color,
                        clearPetal:false);
            Finish(step, result);
        }

        void InitializeMummies()
        {
            var supply = Level.mummyReserveByColumn;
            if (supply?.Length > 0)
            {
                if (!Level.UsesChapterSixObstacles || !Goals.TryGetValue("mummy", out int goal) ||
                    supply.Length != Level.columns || supply.Any(n => n < 0 || n > 999) || supply.Sum() > goal)
                    throw new ArgumentException("Invalid mummy refill supply.");
                mummyReserve = (int[])supply.Clone();
                mummyEntrances = new HashSet<int>();
                for (int x = 0; x < supply.Length; x++)
                {
                    if (supply[x] == 0) continue;
                    int inlet = Spawns.Where(k => k % Level.columns == x).DefaultIfEmpty(-1).Max();
                    if (inlet < 0) throw new ArgumentException("Mummy column has no refill entrance.");
                    mummyEntrances.Add(inlet);
                }
            }

            var hidden = Level.concealedMummyCells;
            if (hidden == null || hidden.Length == 0) return;
            if (!Level.UsesChapterSixObstacles || !Goals.ContainsKey("mummy"))
                throw new ArgumentException("Concealed mummies require a mummy goal.");
            concealedMummies = new HashSet<int>();
            foreach (var cell in hidden)
            {
                if (cell == null || !Inside(cell.x, cell.y) || !concealedMummies.Add(Key(cell.x, cell.y)) ||
                    !Level.obstacles.Any(o => IsMummyCover(o.family) && o.x == cell.x && o.y == cell.y) ||
                    Level.concealedPumpkinCells?.Any(p => p.x == cell.x && p.y == cell.y) == true)
                    throw new ArgumentException("A concealed mummy requires its own covered cell.");
            }
        }

        void RestoreMummyReserve(BoardCheckpoint checkpoint)
        {
            var saved = checkpoint.mummyReserveByColumn;
            if (mummyReserve == null ? saved?.Length > 0 :
                saved == null || saved.Length != mummyReserve.Length ||
                saved.Where((count, x) => count < 0 || count > Level.mummyReserveByColumn[x]).Any())
                throw new InvalidOperationException("Invalid remaining mummy supply.");
            if (mummyReserve != null) mummyReserve = (int[])saved.Clone();
        }

        void AddDeferredMummyCounts(Dictionary<string, int> counts)
        {
            if (mummyReserve == null && concealedMummies == null) return;
            counts.TryGetValue("mummy", out int visible);
            int hidden = concealedMummies?.Count(k => Pieces.TryGetValue(k, out var p) && IsMummyCover(p.family)) ?? 0;
            counts["mummy"] = visible + hidden + (mummyReserve?.Sum() ?? 0);
        }

        bool IsMummyCover(string family) => family == "violet" || Level.UsesChapterSevenObstacles && family == "ghostbox";

        void RevealConcealedMummy(Piece cover, BoardStep step, string activation)
        {
            if (!IsMummyCover(cover.family) || concealedMummies?.Contains(Key(cover.x, cover.y)) != true) return;
            var mummy = new Piece { family = "mummy", hp = MummyStages, x = cover.x, y = cover.y };
            Add(mummy);
            acceptedDamage.Add(activation + "/" + mummy.id);
            step.created.Add(mummy.Copy());
        }

        void ValidateMummy(Piece piece)
        {
            if (!Level.UsesChapterSixObstacles || !Goals.ContainsKey("mummy") || piece.hp < 1 || piece.hp > MummyStages ||
                piece.ownerId != 0 || piece.color != -1 || piece.power != -1 || piece.horizontal || piece.reverse)
                throw new InvalidOperationException("Invalid mummy stage or ownership.");
        }

        void HitMummy(Piece mummy, BoardStep step, float time, string activation)
        {
            int before = mummy.hp--;
            RecordChapterContact(mummy, step, time, activation, before, mummy.hp);
            if (mummy.hp > 0) return;
            var retired = mummy.Copy();
            retired.hp = before;
            Pieces.Remove(Key(mummy.x, mummy.y));
            step.removed.Add(new Removed { piece = retired, cause = "obstacle", time = time });
            CollectChapterGoal(mummy.family, mummy, step, time);
        }
    }
}
