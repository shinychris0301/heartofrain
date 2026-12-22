using System;
using System.Collections.Generic;
using System.Linq;

namespace HeartOfTheRain.M46
{
    public sealed partial class BoardModel
    {
        const int CabinetSlotMask = 15;
        static readonly int[] defaultCabinetColors = { 1, 5, 2, 4 };
        Dictionary<int, int> cabinetLayouts;

        public static int CabinetBit431(int color) => color == 1 ? 1 : color == 5 ? 2 : color == 2 ? 4 : color == 4 ? 8 : 0;
        public static int CabinetColor431(int slot) => defaultCabinetColors[slot];
        public static int CabinetLights431(int mask)
        {
            int n = 0;
            for (int bit = 1; bit <= 8; bit <<= 1)
                if ((mask & bit) != 0) n++;
            return n;
        }

        // The original low four bits are live slots. An authored color layout
        // travels above those bits with each footprint cell, damage event and save.
        int OpeningCabinetLights(ObstacleCell cell)
        {
            if (cell.lampColors == null || cell.lampColors.Length == 0) return CabinetSlotMask;
            int layout = 0;
            for (int slot = 0; slot < 4; slot++) layout |= cell.lampColors[slot] << (4 + 3 * slot);
            (cabinetLayouts ?? (cabinetLayouts = new Dictionary<int, int>()))[Key(cell.x, cell.y)] = layout;
            return layout | CabinetSlotMask;
        }

        public static int CabinetSlotColor(int state, int slot) =>
            state <= CabinetSlotMask ? CabinetColor431(slot) : (state >> (4 + 3 * slot)) & 7;

        static int AvailableCabinetSlots(int state, int color)
        {
            if (state <= CabinetSlotMask) return state & CabinetBit431(color);
            int eligible = 0;
            for (int slot = 0; slot < 4; slot++)
                if (CabinetSlotColor(state, slot) == color) eligible |= 1 << slot;
            return state & eligible;
        }

        bool ValidCabinetLights(Piece cabinet)
        {
            int layout = 0;
            cabinetLayouts?.TryGetValue(Key(cabinet.x, cabinet.y), out layout);
            int mask = cabinet.color & CabinetSlotMask;
            return (cabinet.color & ~CabinetSlotMask) == layout && mask != 0 &&
                (cabinet.hp == 5 ? mask == CabinetSlotMask : cabinet.hp == CabinetLights431(mask));
        }

        bool HitColoredCabinet431(Piece p, BoardStep step, float time, string activation, bool direct, int color)
        {
            int before = p.hp, state = p.color, slot = 0, after = state;
            if (before < 5)
            {
                int eligible = direct && CabinetBit431(color) == 0 ? state & CabinetSlotMask : AvailableCabinetSlots(state, color);
                if (eligible == 0) return true;
                while ((eligible & (1 << slot)) == 0) slot++;
                after &= ~(1 << slot);
            }
            var prior = step.damage.LastOrDefault(d => d.id == p.id);
            if (prior != null) time = Math.Max(time, prior.time + .9f);
            var members = Pieces.Values.Where(q => q.ownerId == p.id).ToArray();
            int hp = before - 1;
            foreach (var member in members) { member.hp = hp; member.color = after; }
            step.damage.Add(new Damage { id=p.id, x=p.x, y=p.y, family="cabinet", beforeHP=before, afterHP=hp,
                beforeColor=state, afterColor=after, time=time, activation=activation });
            if (before < 5)
            {
                GoalDelta("rainlight", -1);
                step.collections.Add(new GoalCollection { family="rainlight", color=CabinetSlotColor(state, slot), x=p.x, y=p.y,
                    offsetX=.5f+(slot%2==0?-.25f:.25f), offsetY=.5f+(slot<2?.16f:-.38f), launch=time+.1f, arrival=time+.82f });
            }
            if (hp == 0)
            {
                foreach (var member in members) Pieces.Remove(Key(member.x, member.y));
                var removed = p.Copy();
                removed.hp = before;
                removed.color = state;
                step.removed.Add(new Removed { piece=removed, time=time, cause="obstacle" });
            }
            step.duration = Math.Max(step.duration, time + 1.1f);
            return true;
        }
    }
}
