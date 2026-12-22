using System.Collections.Generic;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    internal static class ChapterSevenArtwork
    {
        internal const string Guardian = "crownlion", Case = "diamondcase", Key = "diamondkey";
        internal const string Crowned = "crownlion_2", Exposed = "crownlion_1", Jewel = "roseJewel";
        internal const string Crown = "guardianCrown", Brass = "guardianBrass", Glass = "caseGlass";
        internal const string KeyBow = "rainKeyBow", KeyShaft = "rainKeyShaft", KeyTip = "rainKeyTip";
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        internal static bool Has(string key) => key == Crowned || key == Exposed || key == Jewel ||
            key == Case || key == Key || key == Crown || key == Brass || key == Glass ||
            key == KeyBow || key == KeyShaft || key == KeyTip;

        internal static Sprite Get(string key)
        {
            if (!sprites.TryGetValue(key, out var sprite) || !sprite)
                sprites[key] = sprite = Resources.Load<Sprite>("HOTR_ChapterSeven/" + key);
            return sprite;
        }

        internal static void Warm(List<string> families)
        {
            if (families.Contains(Guardian))
            {
                Get(Crowned); Get(Exposed); Get(Crown); Get(Brass);
            }
            if (families.Contains(Case))
            {
                Get(Case); Get(Jewel); Get(Key); Get(Brass); Get(Glass); Get(KeyBow); Get(KeyShaft); Get(KeyTip);
            }
        }
    }

    public sealed partial class BoardPresentation
    {
        static readonly string[] crownChips = { ChapterSevenArtwork.Brass, "brassChip" };
        static readonly string[] guardianSplinters = { "woodSplinter", "blossomPetal", "woodSplinter" };
        static readonly string[] caseChips = { ChapterSevenArtwork.Brass, ChapterSevenArtwork.Glass, ChapterSevenArtwork.Glass };
        static readonly Color keyLight = new Color(1f, .89f, .52f);
        readonly HashSet<int> visibleKeySoil = new HashSet<int>();
        readonly HashSet<int> hiddenKeyCells = new HashSet<int>();
        readonly HashSet<int> remainingKeyEnds = new HashSet<int>();
        sealed class RainKeyShape
        {
            public Cell[] cells;
            public string[] art;
            public float angle;
            public Vector2 center, dial;
        }
        readonly Dictionary<int, RainKeyShape> rainKeys = new Dictionary<int, RainKeyShape>();
        bool diamondKeysUnderSoil;

        internal void ConfigureRainKeys(LevelData level)
        {
            rainKeys.Clear();
            diamondKeysUnderSoil = level.soilMode;
            if (level.diamondKeys == null) return;
            foreach (var key in level.diamondKeys)
            {
                var cells = key.cells?.Length > 0 ? key.cells : new Cell[] {key};
                var shape = new RainKeyShape { cells=cells, art=new string[cells.Length], dial=new Vector2(key.caseX+1,key.caseY+.05f) };
                for (int i=0; i<cells.Length; i++)
                {
                    var cell = cells[i];
                    int dx = key.x-cell.x, dy = key.y-cell.y;
                    int distance = Mathf.Abs(dx) + Mathf.Abs(dy);
                    shape.center += new Vector2(cell.x, cell.y);
                    shape.art[i] = cells.Length == 1 ? ChapterSevenArtwork.Key :
                        distance == 0 ? ChapterSevenArtwork.KeyBow :
                        distance == cells.Length-1 ? ChapterSevenArtwork.KeyTip : ChapterSevenArtwork.KeyShaft;
                    if (distance > 0) shape.angle = dx < 0 ? 180 : dy > 0 ? 90 : dy < 0 ? -90 : 0;
                }
                shape.center /= cells.Length;
                rainKeys.Add(key.x + level.columns * key.y, shape);
            }
        }

        void DrawDiamondKeys(List<DrawSprite> list, BoardSnapshot snapshot, BoardStep step, float age)
        {
            if (snapshot.diamondKeyCells == null || snapshot.diamondKeyCells.Length == 0 || rainKeys.Count == 0) return;
            hiddenKeyCells.Clear();
            // Bare Snow still conceals its section of the key after a Snowman
            // falls. Reveal only the cells whose ground has already cleared.
            if (snapshot.snowCells != null)
                foreach (var cell in snapshot.snowCells) hiddenKeyCells.Add(cell.x + columns * cell.y);
            if (step?.winterChanges != null)
                foreach (var change in step.winterChanges)
                    if (change.kind=="snow" && change.time<=age) hiddenKeyCells.Remove(change.x + columns * change.y);
            if (snapshot.petalCells?.Length > 0 || step?.petalChanges != null)
                foreach (int petal in displayedPetals.Keys) hiddenKeyCells.Add(petal);
            remainingKeyEnds.Clear();
            foreach (var cell in snapshot.diamondKeyCells) remainingKeyEnds.Add(cell.x + columns * cell.y);
            if (diamondKeysUnderSoil)
            {
                visibleKeySoil.Clear();
                if (snapshot.coveredFloorCells != null)
                    foreach (var cell in snapshot.coveredFloorCells) visibleKeySoil.Add(cell.x + columns * cell.y);
                if (step?.floorChanges != null)
                    foreach (var change in step.floorChanges)
                        if (change.time <= age) visibleKeySoil.Add(change.x + columns * change.y);
            }
            foreach (var p in snapshot.pieces)
                if (!p.Swappable && !ChapterSevenCoverCleared(p, step, age))
                    hiddenKeyCells.Add(p.x + columns * p.y);
            if (step != null)
                foreach (var hit in step.damage)
                    if (hit.family == ChapterSevenArtwork.Key && hit.time <= age)
                        remainingKeyEnds.Remove(hit.x + columns * hit.y);
            foreach (int endpoint in remainingKeyEnds)
            {
                var shape = rainKeys[endpoint];
                for (int i=0; i<shape.cells.Length; i++)
                    DrawRainKeySegment(list, shape.cells[i], shape.art[i], shape.angle, age);
            }
        }

        void DrawRainKeySegment(List<DrawSprite> list, Cell cell, string sprite, float angle, float age)
        {
            int index = cell.x + columns * cell.y;
            if (hiddenKeyCells.Contains(index) || diamondKeysUnderSoil && !visibleKeySoil.Contains(index)) return;
            var segment = Draw(list, "body", sprite, age, cell.x, cell.y, 8);
            segment.angle = angle;
            segment.masked = true;
        }

        bool ChapterSevenCoverCleared(Piece cover, BoardStep step, float age)
        {
            if (step == null) return false;
            int root = cover.IsAnchor ? cover.id : cover.ownerId;
            if (removals.TryGetValue(root, out var retired) && retired.time <= age ||
                removals.TryGetValue(cover.id, out retired) && retired.time <= age) return true;
            if (motions.TryGetValue(cover.id, out var motion) &&
                (motion.toX != cover.x || motion.toY != cover.y) && age >= motion.delay + motion.seconds) return true;
            if (cover.family != "emerald") return false;
            foreach (var hit in step.damage)
                if (hit.family == "emerald" && hit.id == root && hit.time <= age &&
                    hit.afterHP < hit.beforeHP && hit.afterHP <= Mathf.Abs(cover.x-hit.x) + Mathf.Abs(cover.y-hit.y))
                    return true;
            return false;
        }

        bool ChapterSevenBirthStillCovered(Piece piece, BoardStep step, float age)
        {
            if (step == null || (piece.family != ChapterSevenArtwork.Guardian && piece.family != ChapterSevenArtwork.Case &&
                piece.family != LinenSproutArtwork.Family && piece.family != StormBellArtwork.Family) || !creations.TryGetValue(piece.id, out var birth)) return false;
            foreach (var cover in step.before.pieces)
                if (cover.x == birth.x && cover.y == birth.y &&
                    (cover.family == "referencevault" || cover.family == "blossomreel" || cover.family == "emerald" ||
                     cover.family == ChapterSevenArtwork.Case && piece.family == ChapterSevenArtwork.Guardian ||
                     cover.family == "ghostbox" && piece.family == LinenSproutArtwork.Family))
                    return !ChapterSevenCoverCleared(cover, step, age);
            return false;
        }

        void DrawDiamondCase(List<DrawSprite> list, Piece p, float age, float time)
        {
            if (removals.TryGetValue(p.id, out var removal) && removal.time <= age) return;
            var body = Draw(list, "body", ChapterSevenArtwork.Case, time, p.x + 1, p.y + 1, 10, 3f);
            body.masked = true;
            body.pieceId = p.id;
        }

        void DrawKeyFlight(List<DrawSprite> list, Damage hit, float age, BoardStep step)
        {
            float duration = BoardModel.DiamondKeyFlightSeconds;
            foreach (var contact in step.damage)
                if (contact.family == ChapterSevenArtwork.Case && contact.id == hit.id && contact.activation == hit.activation)
                {
                    duration = contact.time - hit.time;
                    break;
                }
            if (age >= duration || !rainKeys.TryGetValue(hit.x+columns*hit.y,out var shape)) return;
            float t = Mathf.Clamp01(age / duration), u = Ease(t);
            var center = Vector2.Lerp(shape.center, shape.dial, u);
            float turn = 0;
            if (!ChapterFourReducedMotion)
            {
                center.y += .48f * Mathf.Sin(Mathf.PI * t);
                turn = (shape.dial.x >= shape.center.x ? -1 : 1) * 112f * u;
            }
            float scale = Mathf.Lerp(1, .24f, u);
            float cos = Mathf.Cos(turn * Mathf.Deg2Rad), sin = Mathf.Sin(turn * Mathf.Deg2Rad);
            for (int i=0; i<shape.cells.Length; i++)
            {
                var part = shape.cells[i];
                var offset = (new Vector2(part.x,part.y) - shape.center) * scale;
                var key = Draw(list, "body", shape.art[i], age, center.x + cos*offset.x - sin*offset.y,
                    center.y + sin*offset.x + cos*offset.y, 44, scale);
                key.angle = shape.angle + turn;
            }
        }

        void ChapterSevenImpact(List<DrawSprite> list, Damage hit, float age, BoardStep step, bool crowded)
        {
            if (hit.family == ChapterSevenArtwork.Key)
            {
                DrawKeyFlight(list, hit, age, step);
                return;
            }
            if (age < 0 || age >= .82f) return;
            var center = new Vector2(hit.x, hit.y);
            int seed = hit.id + 11 * hit.x + 17 * hit.y;
            bool reduced = ChapterFourReducedMotion;
            if (hit.family == ChapterSevenArtwork.Guardian)
            {
                if (hit.beforeHP == 2)
                {
                    center.y += .32f;
                    ImpactRing(list, center, age, .24f, reduced ? .35f : .76f, keyLight);
                    DrawDislodgedCrown(list, center, age, seed, reduced);
                    DrawChapterSevenDebris(list, center, Vector2.up, age, seed, crownChips,
                        reduced ? 4 : crowded ? 6 : 10, crowded ? .34f : .43f, .66f, reduced);
                }
                else
                {
                    ImpactRing(list, center, age, .26f, reduced ? .40f : .94f, brass);
                    DrawChapterSevenDebris(list, center, Vector2.zero, age, seed, guardianSplinters,
                        reduced ? 5 : crowded ? 8 : 13, crowded ? .39f : .49f, .78f, reduced);
                }
                return;
            }

            var dial = center + new Vector2(1f, .05f);
            if (hit.afterHP > 0)
            {
                ImpactRing(list, dial, age, .24f, reduced ? .28f : .62f, keyLight);
                return;
            }
            ImpactRing(list, dial, age, .21f, reduced ? .32f : .67f, keyLight);
            DrawChapterSevenDebris(list, dial, Vector2.down, age, seed, crownChips, reduced ? 2 : 4, .37f, .57f, reduced);

            center += Vector2.one;
            float breakAge = age - .035f;
            ImpactRing(list, center, breakAge, .34f, reduced ? .67f : 1.62f, rose);
            for (int corner = 0; corner < 4; corner++)
            {
                var diagonal = new Vector2(corner % 2 == 0 ? -1 : 1, corner < 2 ? -1 : 1);
                // Frame fragments start near the corners and the glass starts inside the pane.
                DrawChapterSevenDebris(list, center + diagonal * .88f, diagonal.normalized, breakAge,
                    seed + corner * 19, caseChips, reduced ? 3 : crowded ? 5 : 7, .55f, .78f, reduced);
            }
        }

        static void DrawDislodgedCrown(List<DrawSprite> list, Vector2 origin, float age, int seed, bool reduced)
        {
            float lifetime = reduced ? .38f : .72f;
            if (age >= lifetime) return;
            float side = (seed & 1) == 0 ? 1f : -1f;
            float travel = reduced ? .32f : 1f;
            var point = origin + travel * new Vector2(side * 2.4f * age, (4.8f - 9f * age) * age);
            var crown = Draw(list, "body", ChapterSevenArtwork.Crown, age, point.x, point.y, 47, .74f);
            crown.angle = side * (reduced ? 54 : 318) * age;
            crown.alpha = 1 - Ease((age / lifetime - .62f) / .38f);
        }

        static void DrawChapterSevenDebris(List<DrawSprite> list, Vector2 origin, Vector2 outward, float age,
            int seed, string[] materials, int count, float size, float lifetime, bool reduced, string bank = "body")
        {
            if (age < 0 || age >= lifetime) return;
            float heading = FrostNoise(seed) * 2 * Mathf.PI;
            float travel = reduced ? .48f : 1f;
            for (int i = 0; i < count; i++)
            {
                float seconds = age - .016f * (i % 3);
                float variety = FrostNoise(seed * 19 + i * 31);
                float life = lifetime * (reduced ? .66f : .87f + .13f * variety);
                if (seconds < 0 || seconds >= life) continue;

                float angle = 2.39996f * i + heading;
                var direction = new Vector2(Mathf.Cos(angle), .72f * Mathf.Sin(angle));
                var velocity = direction * (2.15f + 1.75f * variety) + 2.55f * outward + Vector2.up * 1.65f;
                string material = materials[i % materials.Length];
                float spread = (1 - Mathf.Exp(-2.2f * seconds)) / 2.2f;
                var start = origin + .13f * direction;
                if (material == ChapterSevenArtwork.Glass) start -= .37f * outward;
                float gravity = material == "blossomPetal" || material == LinenSproutArtwork.Band ? 2.5f : 6.8f;
                var point = start + travel * (velocity * spread + Vector2.down * gravity * seconds * seconds);
                float scale = size * (i < 3 ? 1f : .54f + .28f * variety);
                var chip = Draw(list, bank, material, seconds, point.x, point.y, 46 + i % 2, scale);
                chip.sx *= .68f + .32f * Mathf.Abs(Mathf.Cos(i + seconds * 7f));
                chip.angle = angle * Mathf.Rad2Deg + (i % 2 == 0 ? 1 : -1) * (reduced ? 65 : 265) * seconds;
                chip.alpha = 1 - Ease((seconds / life - .57f) / .43f);
            }
        }
    }
}
