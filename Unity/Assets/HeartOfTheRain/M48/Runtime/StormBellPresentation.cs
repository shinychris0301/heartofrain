using System.Collections.Generic;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    internal static class StormBellArtwork
    {
        internal const string Family = "stormbell", Closed = "stormBellClosed", Niche = "stormBellNiche", Bell = "stormBell";
        internal const string LeftDoor = "stormBellLeftDoor", RightDoor = "stormBellRightDoor";
        const string Folder = "HOTR_ChapterEight/";
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static Material chargeMaterial;
        internal static Material Charge => chargeMaterial ? chargeMaterial : (chargeMaterial = Resources.Load<Material>(Folder + "StormBellCharge"));
        internal static bool Has(string key) => key == Closed || key == Niche || key == Bell;
        internal static Sprite Get(string key)
        {
            if (!sprites.TryGetValue(key, out var sprite) || !sprite)
                sprites[key] = sprite = Resources.Load<Sprite>(Folder + key);
            return sprite;
        }
    }

    public sealed partial class BoardPresentation
    {
        internal static readonly string[] StormBellChips = { "bellEnamel", "bellRivet", "bellBrace" };
        internal static readonly string[] StormBellCorners = { "bellLowerLeft", "bellLowerRight", "bellUpperLeft", "bellUpperRight" };
        internal static readonly string[] StormFrameChips = { "bellRail", "bellLining" };
        static readonly Color stormLight = new Color(.37f, .90f, 1f);
        const float StormRaySecondsPerCell = .032f;
        const float StormStrikeLifetime = .56f;

        void DrawStormBell(List<DrawSprite> list, Piece root, BoardStep step, float age, float time)
        {
            var hit = ActiveDamage(step, root.id, age);
            int hp = hit == null ? root.hp : hit.afterHP;
            if (hp <= 0 || removals.TryGetValue(root.id, out var removal) && removal.time <= age) return;
            var center = new Vector2(root.x + .5f, root.y + .5f);
            var frame = Draw(list, "body", hp >= 5 ? StormBellArtwork.Closed : StormBellArtwork.Niche,
                time, center.x, center.y, 10, 2f);
            frame.masked = true;
            frame.pieceId = root.id;
            if (hp >= 5) return;
            float sinceHit = hit != null ? age - hit.time : 1f;
            float swing = ChapterFourReducedMotion || sinceHit >= .38f ? 0f :
                Mathf.Sin(sinceHit * 23f) * (1f - sinceHit / .38f) * 11f;
            var bell = Draw(list, "body", StormBellArtwork.Bell, time,
                center.x + .60f * Mathf.Sin(swing * Mathf.Deg2Rad), center.y - .06f, 11, 1.33f);
            bell.angle = swing;
            bell.pieceId = root.id;
            bell.masked = true;
            // The charge shader illuminates the clapper, lip, then upper casting.
            bell.glow = hp == 1 ? .91f : hp == 2 ? .54f : hp == 3 ? .23f : 0f;
        }

        void StormBellImpact(List<DrawSprite> list, Damage hit, float age, bool dense)
        {
            bool opening = hit.beforeHP == 5, broken = hit.afterHP == 0;
            bool reduced = ChapterFourReducedMotion;
            float lifetime = broken ? (reduced ? .52f : .90f) : opening ? .62f : .40f;
            if (age < 0 || age >= lifetime) return;
            var center = new Vector2(hit.x + .5f, hit.y + .5f);
            int seed = hit.id + 19 * hit.beforeHP;
            ImpactRing(list, center, age, .26f, reduced ? .55f : broken ? 1.45f : .94f,
                broken ? stormLight : keyLight);
            if (broken)
            {
                for (int corner = 0; corner < 4; corner++)
                {
                    var direction = new Vector2((corner & 1) == 0 ? -1f : 1f, corner < 2 ? -1f : 1f);
                    DrawStormFrameSection(list, center, direction, corner, age, lifetime, reduced);
                    var mount = center + direction * .78f;
                    DrawChapterSevenDebris(list, mount, direction.normalized, age, seed + corner * 19,
                        StormFrameChips, reduced ? 1 : dense ? 2 : 4, dense ? .33f : .39f,
                        lifetime, reduced, bank: "chapterCut");
                }
                return;
            }
            if (opening)
            {
                DrawStormShutter(list, center, age, -1, StormBellArtwork.LeftDoor, reduced);
                DrawStormShutter(list, center, age, 1, StormBellArtwork.RightDoor, reduced);
                for (int side = -1; side <= 1; side += 2)
                    DrawChapterSevenDebris(list, center + new Vector2(side * .64f, .15f),
                        Vector2.right * side, age, seed + side * 7, StormBellChips, reduced ? 2 : dense ? 3 : 5,
                        .34f, lifetime, reduced, bank: "chapterCut");
                return;
            }
            for (int side = -1; side <= 1; side += 2)
                DrawChapterSevenDebris(list, center + new Vector2(side * .57f, .24f),
                    Vector2.right * side, age, seed + side * 11, StormFrameChips,
                    reduced ? 1 : 2, .28f, lifetime, reduced, bank: "chapterCut");
        }

        void DrawStormFrameSection(List<DrawSprite> list, Vector2 center, Vector2 direction, int corner,
            float age, float lifetime, bool reduced)
        {
            // The four quarter-sprites start at the same size and position as the intact niche.
            var mount = center + direction * .5f;
            float seconds = Mathf.Max(0, age - .012f * corner);
            float u = seconds / lifetime;
            float sideRoom = direction.x < 0 ? mount.x : columns - 1f - mount.x;
            float across = Mathf.Lerp(.55f, corner < 2 ? 3.8f : 2.95f, Mathf.Clamp01(sideRoom / 1.4f));
            float lift = corner < 2 ? .80f : 3.5f;
            // At the bottom the feet kick upward. At the top the shoulders pitch into the board.
            lift += 2.9f * Mathf.Clamp01(1f - mount.y);
            lift -= 3.4f * Mathf.Clamp01(mount.y - (rows - 2f));
            float travel = reduced ? .32f : 1f;
            var pos = mount + travel * new Vector2(direction.x * across * seconds * (1f - .4f * seconds),
                (lift - 4.7f * seconds) * seconds);
            var plate = Draw(list, "chapterCut", StormBellCorners[corner], age, pos.x, pos.y, 47);
            float bank = reduced ? 0f : Mathf.Sin(Mathf.PI * Mathf.Clamp01(u));
            plate.sx = 1f - .19f * bank;
            plate.sy = 1f + .11f * bank;
            plate.angle = direction.x * direction.y * (reduced ? 24f : corner < 2 ? 198f : 278f) * seconds;
            plate.alpha = 1f - Ease((u - .61f) / .39f);
        }

        static void DrawStormShutter(List<DrawSprite> list, Vector2 center, float age, int side, string key, bool reduced)
        {
            float duration = reduced ? .34f : .60f;
            if (age >= duration) return;
            float u = age / duration;
            float travel = reduced ? .35f : 1.46f;
            var panel = Draw(list, "chapterCut", key, age,
                center.x + side * (.39f + travel * u * (2f - u)),
                center.y + (reduced ? .18f : .96f) * u * (1f - 1.65f * u), 47, .78f);
            panel.sx *= Mathf.Lerp(1f, reduced ? .94f : .70f, u);
            panel.angle = -side * (reduced ? 12f : 105f) * u;
            panel.alpha = 1f - Ease((u - .55f) / .45f);
        }

        void StormBellStrike(List<DrawSprite> list, ChapterEmission strike, float time)
        {
            if (time < strike.launch) return;
            var start = new Vector2(strike.sourceX + .5f, strike.sourceY + .5f);
            var target = new Vector2(strike.x, strike.y);
            bool reduced = ChapterFourReducedMotion;
            if (time < strike.arrival)
            {
                float u = Mathf.InverseLerp(strike.launch, strike.arrival, time);
                float arch = Mathf.Sin(Mathf.PI * u);
                var pos = Vector2.Lerp(start, target, Ease(u));
                pos.y += (reduced ? .12f : Mathf.Min(1.25f, rows - Mathf.Max(start.y, target.y) - .55f)) * arch;
                var bell = Draw(list, "body", StormBellArtwork.Bell, time, pos.x, pos.y, 49,
                    Mathf.Lerp(1.33f, .84f, u));
                bell.angle = reduced ? 0f : Mathf.Sign(target.x - start.x) * -38f * arch;
                bell.glow = .96f;
                return;
            }
            float age = time - strike.arrival;
            if (age >= StormStrikeLifetime) return;
            ImpactRing(list, target, age, .30f, reduced ? .68f : 1.24f, stormLight);
            if (age < .26f)
            {
                var bell = Draw(list, "body", StormBellArtwork.Bell, age, target.x, target.y, 49, .84f);
                bell.glow = .96f * (1f - age / .26f);
            }
            float left = target.x + .45f, right = columns - target.x - .55f;
            float down = target.y + .45f, up = rows - target.y - .55f;
            float farthest = Mathf.Max(Mathf.Max(left, right), Mathf.Max(down, up));
            float fadeStart = farthest * StormRaySecondsPerCell + (reduced ? .045f : .095f);
            float fadeEnd = Mathf.Min(StormStrikeLifetime, fadeStart + (reduced ? .11f : .17f));
            // The traveling tips mark the timed contacts. Keep the four rays
            // connected through the farthest contact before fading the cross.
            float opacity = 1f - Ease(Mathf.InverseLerp(fadeStart, fadeEnd, age));
            if (opacity <= 0f) return;
            DrawStormRay(list, target, Vector2.left, left, age, opacity, reduced);
            DrawStormRay(list, target, Vector2.right, right, age, opacity, reduced);
            DrawStormRay(list, target, Vector2.down, down, age, opacity, reduced);
            DrawStormRay(list, target, Vector2.up, up, age, opacity, reduced);
        }

        static void DrawStormRay(List<DrawSprite> list, Vector2 origin, Vector2 direction, float distance, float age,
            float opacity, bool reduced)
        {
            float reached = Mathf.Min(distance, age / StormRaySecondsPerCell);
            var normal = new Vector2(-direction.y, direction.x);
            float phase = origin.x + 3f * origin.y + direction.x - 2f * direction.y;
            Vector2 start = origin;
            for (int i = 0; i < reached; i++)
            {
                float end = Mathf.Min(i + 1, reached);
                float tip = 1f - Mathf.Clamp01((age - end * StormRaySecondsPerCell) / .16f);
                float bend = reduced || end == distance ? 0f : .075f * Mathf.Sin(phase + end * 2.5f);
                var next = origin + direction * end + normal * bend;
                var span = next - start;
                var mid = (start + next) * .5f;
                float angle = Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg;
                var bolt = Draw(list, "primitive", SyrupStreamKey, age, mid.x, mid.y, 48);
                bolt.sx = span.magnitude + .025f;
                bolt.sy = reduced ? .08f : .19f;
                bolt.angle = angle;
                ColorEffect(bolt, stormLight, opacity * (.59f + .30f * tip));
                if (!reduced)
                {
                    var core = Draw(list, "primitive", SyrupStreamKey, age, mid.x, mid.y, 49);
                    core.sx = bolt.sx; core.sy = .061f; core.angle = angle;
                    ColorEffect(core, Color.white, opacity * (.74f + .26f * tip));
                }
                start = next;
            }
        }
    }
}
