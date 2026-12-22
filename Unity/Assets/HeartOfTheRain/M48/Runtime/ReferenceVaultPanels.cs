using System.Collections.Generic;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    // Five adjacent slices of the approved Safe416 texture on each axis.
    // The two inner fill strips cross only wood and uninterrupted frame rails.
    internal static class ReferenceVaultPanels
    {
        internal const string Body = "referenceVault416";
        internal const string Bank = "vaultPanel";
        const float ImportedSide = 1024f;
        static readonly int[] Horizontal = { 0, 307, 390, 634, 717, 1024 };
        // Sprite UVs start at the bottom. The thin first fill strip is between
        // the lower hinge and the handle shadow.
        static readonly int[] Vertical = { 0, 375, 385, 590, 698, 1024 };
        static readonly string[] Names =
        {
            Body+"/horizontal/0", Body+"/horizontal/1", Body+"/horizontal/2", Body+"/horizontal/3", Body+"/horizontal/4",
            Body+"/vertical/0", Body+"/vertical/1", Body+"/vertical/2", Body+"/vertical/3", Body+"/vertical/4"
        };

        internal static string Name(int index) => Names[index];
        internal static float Edge(bool vertical, int boundary) =>
            (vertical ? Vertical : Horizontal)[boundary] / ImportedSide;

        internal static Rect UV(int index)
        {
            bool vertical = index >= 5;
            int band = index % 5;
            float start = Edge(vertical, band);
            float length = Edge(vertical, band + 1) - start;
            return vertical ? new Rect(0, start, 1, length) : new Rect(start, 0, length, 1);
        }
    }

    public sealed partial class BoardPresentation
    {
        internal bool ReferenceVaultDoorMesh;
        internal bool ChapterEightVaultEffects;
        const float VaultDialSeconds = .24f;
        static readonly string[] vaultReleaseChips = { "vaultLatchChip", "vaultWoodChip", "vaultWoodChip" };
        readonly Dictionary<int, (Damage hit, float age, float contact)> vaultDialEffects =
            new Dictionary<int, (Damage hit, float age, float contact)>();

        static int VaultCuePriority(Damage hit) => hit.afterHP == 0 ? 2 : hit.beforeColor != hit.afterColor ? 1 : 0;

        void QueueVaultDialImpact(Damage hit, float age, float contact)
        {
            if (age < 0 || age >= VaultDialSeconds) return;
            // A match or power can count several gems at one instant. Keep the
            // newest cue per vault and prefer a phase change on equal contact times.
            if (vaultDialEffects.TryGetValue(hit.id, out var previous) &&
                (previous.contact > contact || previous.contact == contact && VaultCuePriority(previous.hit) >= VaultCuePriority(hit)))
                return;
            vaultDialEffects[hit.id] = (hit, age, contact);
        }

        void DrawVaultDialImpacts(List<DrawSprite> list)
        {
            foreach (var sample in vaultDialEffects.Values)
            {
                var hit = sample.hit;
                if (hit.afterHP == 0) continue;
                var vault = ReferenceVaultAt?.Invoke(hit.x, hit.y);
                if (vault == null) continue;
                float fade = 1f - sample.age / VaultDialSeconds;
                float spread = ChapterFourReducedMotion ? 0f : Ease(1f - fade) * (VaultCuePriority(hit) == 1 ? .36f : .20f);
                var halo = Draw(list, "primitive", CameraBindingHaloKey, sample.age,
                    hit.x + (vault.width - 1) * .5f, hit.y + (vault.height - 1) * .5f, 44);
                // The center is covered by the opaque HUD dial. Let the glow clear its rim.
                halo.sx = 2.45f + spread;
                halo.sy = 1.57f + spread;
                halo.masked = true;
                ColorEffect(halo, keyLight, .93f * fade);
            }
        }

        void VaultReleaseDebris(List<DrawSprite> list, Vector2 center, int width, float age, int seed)
        {
            const float lockFlashSeconds = .10f;
            bool reduced = ChapterFourReducedMotion;
            // Wide doors extend the middle panel. Their frame fittings stay near
            // the sides at the same inset as the original five-column artwork.
            float hingeOffset = width * .5f - Mathf.Min(width, 5) * .18f;
            for (int side = -1; side <= 1; side += 2)
            {
                var mount = center + new Vector2(side * hingeOffset, .08f);
                DrawChapterSevenDebris(list, mount, Vector2.right * side, age - lockFlashSeconds,
                    seed + side * 13, vaultReleaseChips, reduced ? 2 : 5, reduced ? .35f : .45f,
                    SafeUnlockDuration - lockFlashSeconds, reduced, bank: "chapterCut");
            }
        }

        void DrawReferenceVault(List<DrawSprite> list, Piece piece, float time, float bump)
        {
            var vault = ReferenceVaultAt?.Invoke(piece.x, piece.y);
            int width = vault?.width ?? ReferenceVaultWidth;
            int height = vault?.height ?? ReferenceVaultHeight;
            float x = piece.x + (width - 1) * .5f;
            float y = piece.y + (height - 1) * .5f;
            if (width == height || ReferenceVaultDoorMesh)
            {
                var whole = Draw(list, "body", ReferenceVaultPanels.Body, time, x, y);
                whole.masked = true;
                whole.pieceId = piece.id;
                whole.sx = width / 5f + bump;
                whole.sy = height / 5f + bump;
                return;
            }

            bool vertical = height > width;
            float shorter = Mathf.Min(width, height);
            float longer = Mathf.Max(width, height);
            float pulse = 1 + bump * 5 / shorter;
            float position = -longer * .5f;
            for (int band = 0; band < 5; band++)
            {
                int index = vertical ? 5 + band : band;
                Rect uv = ReferenceVaultPanels.UV(index);
                float fraction = vertical ? uv.height : uv.width;
                float original = shorter * fraction;
                bool fill = band == 1 || band == 3;
                float span = fill ? original + (longer - shorter) * .5f : original;
                // Odd mirrored runs meet the same source texel at each join,
                // including the join back onto the next unmodified ornament.
                int passes = fill ? 2 * Mathf.Clamp(Mathf.RoundToInt((span / original - 1) * .5f), 0, 2) + 1 : 1;
                float length = span / passes;
                for (int i = 0; i < passes; i++)
                {
                    float offset = (position + (i + .5f) * length) * pulse;
                    var panel = Draw(list, ReferenceVaultPanels.Bank, ReferenceVaultPanels.Body, time,
                        vertical ? x : x + offset, vertical ? y + offset : y, atlas: index);
                    panel.masked = true;
                    panel.pieceId = piece.id;
                    float along = ((i & 1) == 0 ? length : -length) / (5 * fraction);
                    panel.sx = pulse * (vertical ? shorter / 5 : along);
                    panel.sy = pulse * (vertical ? along : shorter / 5);
                }
                position += span;
            }
        }
    }
}
