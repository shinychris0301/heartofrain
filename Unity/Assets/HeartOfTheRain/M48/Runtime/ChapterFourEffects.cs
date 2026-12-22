using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    public sealed partial class BoardPresentation
    {
        static readonly string[] reelLaunchChips = { "brassChip", "woodSplinter", "woodSplinter", "blossomPetal" };
        static readonly Color reelShadow = new Color(.13f, .069f, .06f);
        static readonly string[] loosePetals = { "blossomPetal", "blossomLeaf" };
        static readonly string[] lanternChips = { "brassChip", "lanternGlass", "lanternBronze" };
        static readonly Color lanternAmber = new Color(1f, .69f, .34f);
        static readonly Color lanternJade = new Color(.53f, .95f, .83f);
        static readonly Color blossomPink = new Color(1f, .65f, .69f);
        static readonly Color frostLight = new Color(.78f, .98f, 1f);
        static readonly Color frostDust = new Color(.53f, .84f, .88f);
        static readonly Vector2[] frostRailSides = { Vector2.left, Vector2.right, Vector2.down, Vector2.up };
        static readonly string[] frostPanePieceKeys = { "frostPanePiece_0", "frostPanePiece_1" };
        readonly List<(int id, Vector2 center)> litLanterns = new List<(int, Vector2)>();
        readonly List<DrawSprite> visibleLanternPowers = new List<DrawSprite>();
        readonly HashSet<int> holdingLanterns = new HashSet<int>();
        readonly Dictionary<(int lantern, int power), float> lanternCatchTimes = new Dictionary<(int, int), float>();
        readonly HashSet<(int lantern, int power)> visibleLanternCatches = new HashSet<(int, int)>();
        readonly List<(int lantern, int power)> releasedLanternCatches = new List<(int, int)>();
        internal bool WatchLanternReferenceCatch;
        internal bool ChapterFourReducedMotion;
        readonly Dictionary<int, float> displayedPetals = new Dictionary<int, float>();
        readonly HashSet<int> visibleFrost = new HashSet<int>();
        readonly Dictionary<int, Removed> removedFrostByCell = new Dictionary<int, Removed>();
        readonly Dictionary<int, FrostReveal> frostPayloadReveals = new Dictionary<int, FrostReveal>();
        static readonly string[] frostPanelKeys = MakeFrostPanelKeys();
        static readonly string[] frostCrackKeys = { null, "frostCrack_1", "frostCrack_2", "frostCrack_3", null };
        static readonly string[] frostShardKeys = { "frostShard_0", "frostShard_1", "frostShard_2", "frostShard_3", "frostShard_4", "frostShard_5" };
        const float FrostPayloadDelay = .104f;
        int[] frostGroups;
        bool hasWatchLantern;

        struct FrostReveal
        {
            public float time, drop;
        }

        public void ConfigureFrostWalls(LevelData level)
        {
            frostGroups = null;
            if (level.frostWalls == null || level.frostWalls.Length == 0) return;
            frostGroups = new int[level.rows * level.columns];
            for (int i = 0; i < level.frostWalls.Length; i++)
                foreach (var cell in level.frostWalls[i].cells) frostGroups[cell.y * level.columns + cell.x] = i + 1;
        }

        void CacheFrostPayloadReveals(BoardStep step)
        {
            frostPayloadReveals.Clear();
            if (frostGroups == null || step == null) return;
            removedFrostByCell.Clear();
            foreach (var removed in step.removed)
                if (removed.piece.family == "frosttrellis" && removed.cause == "obstacle")
                    removedFrostByCell[removed.piece.y * columns + removed.piece.x] = removed;
            if (removedFrostByCell.Count == 0) return;
            if (step.playbackTracks != null)
            {
                foreach (var track in step.playbackTracks)
                    CacheFrostPayloads(track.Shown, embedded: false);
            }
            else CacheFrostPayloads(step, embedded: step.kind == "frostRelease");
        }

        void CacheFrostPayloads(BoardStep step, bool embedded)
        {
            foreach (var piece in step.created)
            {
                if (!removedFrostByCell.TryGetValue(piece.y * columns + piece.x, out var cover))
                {
                    if (!embedded) continue;
                    // A payload in an inset Bomb opening follows its nearest pane.
                    int best = int.MaxValue;
                    foreach (var candidate in removedFrostByCell.Values)
                    {
                        int distance = Math.Abs(candidate.piece.x - piece.x) + Math.Abs(candidate.piece.y - piece.y);
                        if (distance > best || distance == best && candidate.time >= cover.time) continue;
                        cover = candidate;
                        best = distance;
                    }
                }
                if (cover == null || !step.removed.Exists(removed => removed.piece.id == cover.piece.id)) continue;
                frostPayloadReveals[piece.id] = new FrostReveal { time = cover.time + FrostPayloadDelay,
                    drop = embedded ? .70f : .28f };
                if (bodyIds.Add(piece.id)) bodyCache.Add(piece);
            }
        }

        static void FrostPayloadPose(float age, float drop, ref float y, ref float scale, ref float alpha)
        {
            float fall = Mathf.Clamp01(age / .27f);
            float landing = Mathf.Sin(Mathf.PI * Mathf.Clamp01((age - .27f) / .12f));
            y += drop * (1 - fall * fall) - .055f * landing;
            scale *= .86f + .14f * Ease(age / .17f) + .035f * landing;
            alpha *= Ease(age / .12f);
        }

        static string[] MakeFrostPanelKeys()
        {
            var keys = new string[256];
            for (int neighbors = 0; neighbors < keys.Length; neighbors++) keys[neighbors] = "frostPanel_" + neighbors;
            return keys;
        }

        void SampleFrostOccupancy(float age)
        {
            visibleFrost.Clear();
            if (frostGroups == null) return;
            foreach (var piece in bodyCache)
            {
                if (piece.family == "frosttrellis" &&
                    (!removals.TryGetValue(piece.id, out var removal) || age < removal.time))
                    visibleFrost.Add(piece.y * columns + piece.x);
            }
        }

        bool DrawConnectedFrost(List<DrawSprite> list, Piece piece, float time, float age, float impactScale)
        {
            if (frostGroups == null || piece.family != "frosttrellis") return false;
            int key = piece.y * columns + piece.x, group = frostGroups[key];
            if (group == 0) return false;
            bool Touches(int neighbor) => visibleFrost.Contains(neighbor) && frostGroups[neighbor] == group;
            bool west = piece.x > 0 && Touches(key - 1);
            bool east = piece.x + 1 < columns && Touches(key + 1);
            bool south = piece.y > 0 && Touches(key - columns);
            bool north = piece.y + 1 < rows && Touches(key + columns);
            int neighbors = (west ? 1 : 0) | (east ? 2 : 0) | (south ? 4 : 0) | (north ? 8 : 0);
            if (west && south && !Touches(key - columns - 1)) neighbors |= ChapterFourArtwork.FrostSouthWest;
            if (east && south && !Touches(key - columns + 1)) neighbors |= ChapterFourArtwork.FrostSouthEast;
            if (west && north && !Touches(key + columns - 1)) neighbors |= ChapterFourArtwork.FrostNorthWest;
            if (east && north && !Touches(key + columns + 1)) neighbors |= ChapterFourArtwork.FrostNorthEast;
            var pane = Draw(list, "body", frostPanelKeys[neighbors], time, piece.x, piece.y, 10);
            pane.masked = true;
            pane.pieceId = piece.id;
            if (removals.TryGetValue(piece.id, out var removal) && removal.time - age < .11f)
            {
                float stress = Ease(1 - (removal.time - age) / .11f);
                pane.glow = .20f * stress;
                DrawFrostFlash(list, new Vector2(piece.x, piece.y), age, .94f, .66f * stress, 12);
            }
            string crack = frostCrackKeys[piece.hp];
            if (crack != null)
            {
                var mark = Draw(list, "body", crack, time, piece.x, piece.y, 12, impactScale);
                mark.masked = true;
                mark.pieceId = piece.id;
                // Neighboring cracks have distinct branching directions.
                mark.angle = ((piece.x + 3*piece.y) % 4) * 90;
            }
            return true;
        }

        static bool ChapterFourObstacle(string family) =>
            family == "frosttrellis" || family == "blossomreel" || family == "watchlantern";

        bool BlossomReelBody(List<DrawSprite> list, Piece piece, BoardStep step, float age, float time)
        {
            if (piece.family != "blossomreel") return false;
            var hit = ActiveDamage(step, piece.id, age);
            int length = hit == null ? piece.hp : hit.afterHP;
            float sinceHit = hit == null ? -1 : age - hit.time;
            if (hit != null && length == 0 && hit.beforeHP == 2 && sinceHit >= 0 && sinceHit < ReelHeadRelease)
            {
                float close = Ease(sinceHit / ReelHeadRelease);
                float fade = 1 - Ease((sinceHit - .085f) / .045f);
                float tilt = ReelCaseTilt(piece, close);
                DrawReelPart(list, piece, "blossomreel", time, 0, 1, fade, tilt: tilt);
                DrawReelWinder(list, piece, time, close, fade, tilt);
                float scale = Mathf.Lerp(1, ReelDockScale, close);
                float start = 1 + RemainingReelWind(step, piece.id, hit.time);
                float head = Mathf.Lerp(start, ReelDockOffset, close);
                DrawReelSpring(list, piece, time, head, fade);
                DrawReelPart(list, piece, "blossomreelTip", time, head, scale, 1, scale);
                return true;
            }
            if (length <= 0) return true;
            float remaining = hit == null ? 0 : RemainingReelWind(step, piece.id, age);
            float progress = hit == null ? 1 : Ease(sinceHit / .16f);
            float bend = ReelCaseTilt(piece, progress);
            DrawReelPart(list, piece, "blossomreel", time, 0, 1, 1, tilt: bend);
            float position = length - 1 + remaining;
            if (position > .001f)
            {
                DrawReelSpring(list, piece, time, position, 1);
                DrawReelPart(list, piece, "blossomreelTip", time, position, 1, 1);
            }
            if (remaining > .001f) DrawReelWinder(list, piece, time, progress, 1, bend);
            return true;
        }

        static float RemainingReelWind(BoardStep step, int id, float age)
        {
            float remaining = 0;
            // The board may apply several contacts to a reel on the same tick.
            foreach (var hit in step.damage)
            {
                if (hit.id != id || hit.afterHP <= 0 || hit.beforeHP <= hit.afterHP) continue;
                float sinceHit = age - hit.time;
                if (sinceHit < 0 || sinceHit >= .16f) continue;
                remaining += (hit.beforeHP - hit.afterHP) * (1 - Ease(sinceHit / .16f));
            }
            return remaining;
        }

        static void DrawReelSpring(List<DrawSprite> list, Piece piece, float time, float head, float opacity)
        {
            for (int i = 1; i < head - .001f; i++)
            {
                float width = Mathf.Min(1, head - i);
                float position = i - .5f * (1 - width);
                // The spring's leading edge follows the unscaled flower connector.
                DrawReelPart(list, piece, "blossomreelMiddle", time, position, width, opacity,
                    1 + .075f * Mathf.Sin(Mathf.PI * width));
            }
        }

        static Vector2 ReelDirection(Piece piece)
        {
            return (piece.horizontal ? Vector2.right : Vector2.up) * (piece.reverse ? -1 : 1);
        }

        static float ReelAngle(Piece piece) => piece.horizontal ? 0 : 90;

        float ReelCaseTilt(Piece piece, float pressure) => ChapterFourReducedMotion ? 0 :
            (piece.reverse ? 1 : -1) * 5.5f * Mathf.Sin(Mathf.PI * pressure);

        static void DrawReelPart(List<DrawSprite> list, Piece piece, string key, float time, float position,
            float width, float opacity, float height = 1, float tilt = 0)
        {
            var center = new Vector2(piece.x, piece.y) + ReelDirection(piece) * position;
            if (key != "blossomreelMiddle")
            {
                var shadow = Draw(list, "body", "obstacleMist", time, center.x + .025f, center.y - .29f, 8);
                shadow.masked = true;
                shadow.sx = .75f * width;
                shadow.sy = .26f;
                ColorEffect(shadow, reelShadow, .60f * opacity);
            }
            var part = Draw(list, "body", key, time, center.x, center.y, 10);
            part.masked = true;
            part.pieceId = piece.id;
            part.angle = ReelAngle(piece) + tilt;
            part.sx = piece.reverse ? -width : width;
            part.sy = height;
            part.alpha = opacity;
        }

        static void DrawReelWinder(List<DrawSprite> list, Piece piece, float time, float progress, float opacity, float tilt)
        {
            var forward = ReelDirection(piece);
            float facing = piece.reverse ? -1 : 1;
            var up = new Vector2(-forward.y, forward.x) * facing;
            float arc = Mathf.Lerp(.35f, 4.65f, progress);
            var offset = forward * (.051f + .12f * Mathf.Cos(arc)) + up * (-.031f + .12f * Mathf.Sin(arc));
            float radians = tilt * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians), sin = Mathf.Sin(radians);
            var center = new Vector2(piece.x + offset.x * cos - offset.y * sin, piece.y + offset.x * sin + offset.y * cos);
            var glint = Draw(list, "body", "collectionGlint", time, center.x, center.y, 11, .26f);
            glint.masked = true;
            glint.pieceId = piece.id;
            ColorEffect(glint, lanternAmber, .82f * opacity * Mathf.Sin(progress * Mathf.PI));
        }

        void DrawPetalBeds(List<DrawSprite> list, BoardSnapshot snapshot, BoardStep step, float age)
        {
            if ((snapshot.petalCells == null || snapshot.petalCells.Length == 0) && step?.petalChanges == null) return;
            displayedPetals.Clear();
            if (snapshot.petalCells != null)
                foreach (var cell in snapshot.petalCells) displayedPetals[cell.y * columns + cell.x] = float.PositiveInfinity;
            if (step?.petalChanges != null)
                foreach (var change in step.petalChanges)
                {
                    if (age < change.time) continue;
                    int cell = change.y * columns + change.x;
                    if (change.placed) displayedPetals[cell] = age - change.time;
                    else if (!change.swept) displayedPetals.Remove(cell);
                }
            foreach (var cell in displayedPetals)
            {
                int x = cell.Key % columns, y = cell.Key / columns;
                float reveal = Ease(cell.Value / .16f);
                float size = Mathf.Lerp(.89f, 1, reveal);
                // The live board mask starts above sorting order 5. Keep the floor
                // inside its visible range and below the pieces at order 10.
                var bed = Draw(list, "body", "petalBed", age, x, y, 6, size);
                // Vary the painterly silhouette in broad carpets of adjacent beds.
                if ((x + y * 2) % 3 == 0) bed.sx = -bed.sx;
                bed.sy *= .95f + .05f * reveal;
                bed.masked = true;
                bed.alpha = .74f + .26f * reveal;
                if (cell.Value < .18f)
                {
                    var glint = Draw(list, "body", "petalBedGlint", age, bed.x, bed.y, 7, bed.sx);
                    glint.sy = bed.sy;
                    glint.masked = true;
                    glint.alpha = (ChapterFourReducedMotion ? .39f : .68f) * (1 - Ease(cell.Value / .18f));
                }
            }
        }

        void ChapterFourBoardMarker(Piece piece, DrawSprite body)
        {
            if (!hasWatchLantern) return;
            if (piece.family == "watchlantern" && piece.hp == 2)
                litLanterns.Add((piece.id, new Vector2(body.x, body.y)));
            if (piece.family == "power") visibleLanternPowers.Add(body);
        }

        void DrawLanternCaptures(List<DrawSprite> list, float time)
        {
            holdingLanterns.Clear();
            visibleLanternCatches.Clear();
            foreach (var power in visibleLanternPowers)
            {
                var center = new Vector2(power.x, power.y);
                float earliestCatch = float.PositiveInfinity;
                foreach (var lamp in litLanterns)
                {
                    Vector2 delta = center - lamp.center;
                    int dx = Mathf.RoundToInt(delta.x), dy = Mathf.RoundToInt(delta.y);
                    if (Mathf.Abs(delta.x - dx) > .12f || Mathf.Abs(delta.y - dy) > .12f ||
                        !BoardModel.CanCatchFromLanternOffset(dx, dy, WatchLanternReferenceCatch)) continue;
                    var pair = (lamp.id, power.pieceId);
                    visibleLanternCatches.Add(pair);
                    if (!lanternCatchTimes.TryGetValue(pair, out float firstSeen))
                        lanternCatchTimes[pair] = firstSeen = cachedStep == null ? time - .30f : time;
                    earliestCatch = Mathf.Min(earliestCatch, firstSeen);
                    float reach = ChapterFourReducedMotion ? 1 : .62f + .38f * Ease((time - firstSeen) / .12f);
                    DrawLanternBeam(list, lamp.center, center + Vector2.up * .105f, time, reach, .86f);
                    if (holdingLanterns.Add(lamp.id))
                    {
                        var held = Draw(list, "body", "watchlanternHolding", time, lamp.center.x, lamp.center.y, 13, 1);
                        held.masked = true;
                    }
                }
                if (float.IsPositiveInfinity(earliestCatch)) continue;
                float age = Mathf.Max(0, time - earliestCatch);
                float lift = ChapterFourReducedMotion ? 1 : .22f + .78f * Ease(age / .17f);
                PoseLanternPower(power, lift);
                DrawLanternPool(list, center, time, .52f + .44f * lift);
                if (!ChapterFourReducedMotion && age < .18f)
                {
                    var flash = Draw(list, "body", "collectionGlint", age, power.x, power.y, 15, .55f);
                    flash.masked = true;
                    ColorEffect(flash, lanternAmber, .58f * (1 - Ease(age / .18f)));
                }
            }
            releasedLanternCatches.Clear();
            foreach (var previous in lanternCatchTimes.Keys)
                if (!visibleLanternCatches.Contains(previous)) releasedLanternCatches.Add(previous);
            foreach (var released in releasedLanternCatches) lanternCatchTimes.Remove(released);
            foreach (var lamp in litLanterns)
            {
                if (!holdingLanterns.Contains(lamp.id))
                {
                    float pulse = ChapterFourReducedMotion ? .5f : .5f + .5f * Mathf.Sin(time * 2.4f + lamp.id * .61f);
                    var glint = Draw(list, "body", "collectionGlint", time, lamp.center.x + .074f, lamp.center.y - .086f, 11, .30f + .075f * pulse);
                    glint.masked = true;
                    ColorEffect(glint, lanternJade, .39f + .15f * pulse);
                }
                if (!WatchLanternReferenceCatch) continue;
                int x = Mathf.RoundToInt(lamp.center.x), y = Mathf.RoundToInt(lamp.center.y);
                if (Mathf.Abs(lamp.center.x - x) > .055f || Mathf.Abs(lamp.center.y - y) > .055f) continue;
                DrawLanternThreshold(list, x - 1, y, 180, time);
                DrawLanternThreshold(list, x + 1, y, 0, time);
            }
        }

        void DrawLanternThreshold(List<DrawSprite> list, int x, int y, float angle, float time)
        {
            // A small mark on the edge nearest the Lantern leaves the gem readable.
            for (int i = 0; i < list.Count; i++)
            {
                var tile = list[i];
                if (tile.pieceId == 0 || !tile.key.StartsWith("tile", StringComparison.Ordinal) ||
                    Mathf.Abs(tile.x - x) > .055f || Mathf.Abs(tile.y - y) > .055f) continue;
                var mark = Draw(list, "body", "lanternThreshold", time, x, y, 11);
                mark.angle = angle;
                mark.masked = true;
                mark.alpha = .71f;
                return;
            }
        }

        void PoseLanternPower(DrawSprite power, float lift)
        {
            power.y += .105f * lift;
            power.sx *= 1 - .10f * lift;
            power.sy *= 1 - .10f * lift;
            if (!ChapterFourReducedMotion) power.angle -= 7 * lift;
            power.green *= 1 - .035f * lift;
            power.blue *= 1 - .20f * lift;
            power.glow = Mathf.Max(power.glow, .13f * lift);
            if (power.key == Idle(power.atlas)) power.age = 0;
        }

        static void DrawLanternPool(List<DrawSprite> list, Vector2 center, float time, float alpha)
        {
            var pool = Draw(list, "body", "lanternHeldLight", time, center.x, center.y - .28f, 8);
            pool.sx = .96f;
            pool.sy = .39f;
            pool.alpha = alpha;
            pool.masked = true;
            var shadow = Draw(list, "body", "obstacleMist", time, center.x, center.y - .33f, 8);
            shadow.sx = .48f;
            shadow.sy = .18f;
            shadow.masked = true;
            ColorEffect(shadow, new Color(.26f, .20f, .14f), .38f * alpha);
        }

        static void DrawLanternBeam(List<DrawSprite> list, Vector2 lamp, Vector2 power, float time, float reach, float opacity)
        {
            var direction = (power - lamp).normalized;
            var source = lamp + direction * .21f + Vector2.down * .069f;
            var end = Vector2.Lerp(source, power + direction * .34f, reach);
            var span = end - source;
            var center = (source + end) * .5f;
            var beam = Draw(list, "body", "lanternCaptureBeam", time, center.x, center.y, 8);
            beam.sx = span.magnitude;
            beam.sy = .84f;
            beam.angle = Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg;
            beam.alpha = opacity;
            beam.masked = true;
        }

        static void ObstacleMist(List<DrawSprite> list, Vector2 center, float age, float reach, Color color, float opacity)
        {
            if (age < 0 || age >= .59f) return;
            float linger = age / .59f;
            float expansion = Ease(linger);
            var mist = Draw(list, "body", "obstacleMist", age, center.x, center.y + .16f * expansion, 43,
                reach * (.51f + .78f * expansion));
            mist.sy *= .68f;
            ColorEffect(mist, color, opacity * Ease(age / .06f) * (1 - expansion));
        }

        void FrostShatter(List<DrawSprite> list, BoardStep step, Removed removal, float age, int paneCount)
        {
            if (age < 0 || age >= .65f) return;
            var pane = removal.piece;
            var center = new Vector2(pane.x, pane.y);
            bool dense = paneCount > 20;
            var outward = FrostShatterDirection(step, pane);
            bool origin = outward == Vector2.zero;
            float flash = 1 - Ease(age / .13f);
            if (flash > 0)
                DrawFrostFlash(list, center, age, .98f, flash * (dense ? .63f : .88f), 44);
            bool largerPieces = origin || (pane.x + 3 * pane.y) % 4 == 0;
            if (!dense || largerPieces)
            {
                int firstHalf = dense ? (pane.x + pane.y) % 2 : 0;
                DrawFrostPanePiece(list, center, outward, pane.id, firstHalf, age, dense);
                if (!dense) DrawFrostPanePiece(list, center, outward, pane.id, 1, age, false);
                ScatterFrostRail(list, pane, center, outward, age, dense);
                FrostVapor(list, center, outward, age, dense ? .23f : .38f, dense ? 1.7f : 1.40f);
            }
            int chips = dense || ChapterFourReducedMotion ? 3 : 6;
            ScatterFrostChips(list, center, outward, pane.id, age, chips, 1);
        }

        static void DrawFrostFlash(List<DrawSprite> list, Vector2 center, float age, float size, float opacity, int order)
        {
            var flash = Draw(list, "body", "frostFractureFlash", age, center.x, center.y, order, size);
            flash.masked = true;
            ColorEffect(flash, frostLight, opacity);
        }

        void DrawFrostPanePiece(List<DrawSprite> list, Vector2 center, Vector2 outward, int seed, int half,
            float age, bool dense)
        {
            float noise = FrostNoise(seed * 19 + half * 43);
            float lifetime = .53f + .11f * noise;
            if (age >= lifetime) return;
            float size = dense ? .70f : .96f;
            float side = half == 0 ? 1 : -1;
            var start = center + (ChapterFourArtwork.FrostPanePiecePivot(half) - Vector2.one * .5f) * size;
            var velocity = new Vector2(side * (.55f + .37f * noise), side * .91f + .23f) + outward * .79f;
            var point = FrostFragmentPoint(start, velocity, age, 2.6f);
            var piece = Draw(list, "body", frostPanePieceKeys[half], age, point.x, point.y, 8, size);
            piece.angle = -side * (27 + 22 * noise) * Ease(age / lifetime);
            piece.alpha = FrostDebrisOpacity(age, lifetime);
            piece.masked = true;
        }

        Vector2 FrostShatterDirection(BoardStep step, Piece pane)
        {
            if (frostGroups == null) return Vector2.zero;
            int group = frostGroups[pane.y * columns + pane.x];
            foreach (var collection in step.collections)
                if (collection.family == "frosttrellis" && frostGroups[collection.y * columns + collection.x] == group)
                    return new Vector2(pane.x - collection.x, pane.y - collection.y).normalized;
            return Vector2.zero;
        }

        int FrostOpenEdges(Piece pane)
        {
            if (frostGroups == null) return 15;
            int key = pane.x + pane.y * columns, group = frostGroups[key];
            return (pane.x == 0 || frostGroups[key - 1] != group ? 1 : 0) |
                (pane.x + 1 == columns || frostGroups[key + 1] != group ? 2 : 0) |
                (pane.y == 0 || frostGroups[key - columns] != group ? 4 : 0) |
                (pane.y + 1 == rows || frostGroups[key + columns] != group ? 8 : 0);
        }

        void ScatterFrostRail(List<DrawSprite> list, Piece pane, Vector2 center, Vector2 outward, float age, bool dense)
        {
            int edges = FrostOpenEdges(pane);
            int best = -1;
            float priority = float.NegativeInfinity;
            for (int i = 0; i < frostRailSides.Length; i++)
            {
                if ((edges & (1 << i)) == 0) continue;
                float score = Vector2.Dot(outward, frostRailSides[i]) + .58f * FrostNoise(pane.id * 17 + i * 59);
                if (score <= priority) continue;
                priority = score;
                best = i;
            }
            if (best < 0) return;
            var side = frostRailSides[best];
            float noise = FrostNoise(pane.id * 13);
            float lifetime = .44f + .12f * noise;
            float seconds = age - .028f;
            if (seconds < 0 || seconds >= lifetime) return;
            var tangent = new Vector2(-side.y, side.x);
            var start = center + side * .43f + tangent * (.26f * (noise - .5f));
            var point = FrostFragmentPoint(start, side * 1.15f + outward * .52f, seconds, 2.9f);
            var rail = Draw(list, "body", "frostRailShard", seconds, point.x, point.y, 8,
                (dense ? .47f : .71f) * (.72f + .28f * noise));
            rail.angle = (best < 2 ? 90 : 0) + (best % 2 == 0 ? 1 : -1) * (34 + 51 * noise) * Ease(seconds / lifetime);
            rail.alpha = FrostDebrisOpacity(seconds, lifetime);
            rail.masked = true;
        }

        static void FrostVapor(List<DrawSprite> list, Vector2 center, Vector2 outward, float age, float opacity, float reach)
        {
            if (age < 0 || age >= .45f) return;
            float spread = Ease(age / .45f);
            var point = center + outward * (.28f * spread) + Vector2.up * (.04f + .18f * spread);
            var mist = Draw(list, "body", "frostPowder", age, point.x, point.y, 8,
                reach * (.55f + .50f * spread));
            mist.sy *= .64f + .14f * spread;
            mist.angle = outward.x * 17;
            ColorEffect(mist, frostDust, opacity * Ease(age / .044f) * (1 - spread));
        }

        static float FrostNoise(int seed)
        {
            uint hash = unchecked((uint)seed * 2654435761u);
            return ((hash ^ (hash >> 15)) & 65535) / 65535f;
        }

        Vector2 FrostFragmentPoint(Vector2 start, Vector2 velocity, float seconds, float gravity)
        {
            float dragTime = (1 - Mathf.Exp(-4.2f * seconds)) / 4.2f;
            float distance = ChapterFourReducedMotion ? .6f : 1;
            return start + distance * (velocity * dragTime + Vector2.down * (gravity * seconds * seconds));
        }

        static float FrostDebrisOpacity(float seconds, float lifetime) => 1 - Ease((seconds / lifetime - .48f) / .52f);

        void ScatterFrostChips(List<DrawSprite> list, Vector2 center, Vector2 outward, int seed,
            float age, int chips, float scale)
        {
            for (int i = 0; i < chips; i++)
            {
                float random = FrostNoise(seed * 19 + i * 31);
                float seconds = age - .012f * (i % 3);
                float lifetime = .34f + .15f * random;
                if (seconds < 0 || seconds >= lifetime) continue;
                float angle = 2.39996f * i + FrostNoise(seed) * 2 * Mathf.PI;
                var heading = new Vector2(Mathf.Cos(angle), .70f * Mathf.Sin(angle));
                var start = center + heading * (.11f + .16f * random);
                var velocity = heading * (2.12f + 1.43f * random) + outward * .44f + Vector2.up * .32f;
                var point = FrostFragmentPoint(start, velocity, seconds, 2.15f);
                float size = (.075f + .16f * random * random) * scale;
                string art = frostShardKeys[(seed + i * 5) % frostShardKeys.Length];
                var shard = Draw(list, "body", art, seconds, point.x, point.y, 8, size);
                shard.angle = angle * Mathf.Rad2Deg + (i % 2 == 0 ? 1 : -1) * (38 + 46 * random) * (seconds / lifetime);
                shard.alpha = FrostDebrisOpacity(seconds, lifetime);
            }
        }

        void ChapterFourImpact(List<DrawSprite> list, Damage hit, float age, BoardStep step)
        {
            if (age < 0 || age >= .92f) return;
            int seed = hit.id + 3 * hit.beforeHP;
            var center = new Vector2(hit.x, hit.y);
            bool last = hit.afterHP == 0;
            switch (hit.family)
            {
                case "frosttrellis":
                    if (hit.afterHP > hit.beforeHP)
                    {
                        if (age < .31f)
                        {
                            float rise = Ease(age / .31f);
                            var glint = Draw(list, "body", "collectionGlint", age, center.x + .28f * rise,
                                center.y + .03f + .34f * rise, 47, .28f + .21f * rise);
                            ColorEffect(glint, aqua, .96f * (1 - rise));
                            ImpactRing(list, center, age, .32f, .54f, aqua);
                        }
                    }
                    else if (!last)
                    {
                        float depth = Mathf.Clamp01((4 - hit.afterHP) / 3f);
                        if (age < .16f)
                            DrawFrostFlash(list, center, age, .47f + .40f * depth,
                                (.47f + .28f * depth) * (1 - Ease(age / .16f)), 44);
                        FrostVapor(list, center, Vector2.zero, age, .22f + .14f * depth, .94f);
                        ScatterFrostChips(list, center, Vector2.zero, seed, age,
                            ChapterFourReducedMotion ? 5 : 6 + Mathf.RoundToInt(3 * depth), .82f);
                    }
                    break;
                case "blossomreel":
                    BlossomReelImpact(list, hit, step, center, age, seed, last);
                    break;
                case "watchlantern":
                    WatchLanternImpact(list, hit, step, center, age, seed);
                    break;
            }
        }

        void WatchLanternImpact(List<DrawSprite> list, Damage hit, BoardStep step, Vector2 center, float age, int seed)
        {
            if (hit.afterHP > hit.beforeHP)
            {
                if (age < .24f)
                {
                    var wick = Draw(list, "body", "collectionGlint", age, center.x, center.y - .08f, 15, .52f);
                    wick.masked = true;
                    ColorEffect(wick, lanternJade, .69f * (1 - Ease(age / .24f)));
                }
                return;
            }

            if (hit.beforeHP != 2 || age >= .27f) return;
            var shutter = Draw(list, "body", "collectionGlint", age, center.x, center.y - .07f, 15, .62f);
            shutter.masked = true;
            ColorEffect(shutter, lanternAmber, .80f * (1 - Ease(age / .20f)));
            int embers = ChapterFourReducedMotion ? 2 : 5;
            float progress = Ease(age / .27f);
            for (int i = 0; i < embers; i++)
            {
                float slide = ((seed + i * 7) % 13 - 6) * .067f;
                var point = center + new Vector2(slide * (.55f + progress), .40f * progress - .07f);
                var ember = Draw(list, "body", "reelPollen", age, point.x, point.y, 13, .095f + .021f * (i % 3));
                ember.masked = true;
                ember.alpha = .86f * (1 - progress);
            }
            if (ChapterFourReducedMotion) return;
            foreach (var piece in step.before.pieces)
            {
                if (piece.family != "power" || !BoardModel.CanCatchFromLanternOffset(piece.x - hit.x, piece.y - hit.y,
                    WatchLanternReferenceCatch)) continue;
                var released = new Vector2(piece.x, piece.y);
                if (age < .13f)
                {
                    float snap = Ease(age / .13f);
                    DrawLanternBeam(list, center, released + Vector2.up * .105f, age, 1 - .86f * snap, .86f * (1 - snap));
                }
                if (age >= .17f || OtherLanternHoldsPower(piece, hit, step)) continue;
                float fade = 1 - Ease(age / .17f);
                DrawLanternPool(list, released, age, .96f * fade);
                foreach (var power in visibleLanternPowers)
                {
                    // A refill may already have carried the freed power out of the lit cell.
                    if (power.pieceId != piece.id || Mathf.Abs(power.x - released.x) > .05f ||
                        Mathf.Abs(power.y - released.y) > .05f) continue;
                    PoseLanternPower(power, fade);
                    break;
                }
            }
        }

        bool OtherLanternHoldsPower(Piece power, Damage hit, BoardStep step)
        {
            foreach (var lantern in step.before.pieces)
            {
                if (lantern.id == hit.id || lantern.family != "watchlantern" ||
                    !BoardModel.CanCatchFromLanternOffset(power.x - lantern.x, power.y - lantern.y, WatchLanternReferenceCatch)) continue;
                var latest = LastDamage(step, lantern.id, hit.time);
                if ((latest?.afterHP ?? lantern.hp) == 2) return true;
                if (latest != null && latest.beforeHP == 2 && latest.time == hit.time && lantern.id < hit.id) return true;
            }
            return false;
        }

        static Color WatchLanternMotionColor(int hitPoints) =>
            hitPoints == 2 ? lanternJade : new Color(.62f,.72f,.81f);

        static void WatchLanternFallWake(List<DrawSprite> list, int hitPoints, Vector2 center, float age, bool gapTransit)
        {
            var shade = WatchLanternMotionColor(hitPoints);
            var trail = Draw(list, "body", "lanternTether", age, center.x, center.y + .43f, 11);
            trail.angle = 90;
            trail.sx = 1.07f;
            trail.sy = .88f;
            trail.masked = true;
            trail.gapTransit = gapTransit;
            ColorEffect(trail, shade, .97f);
            var glint = Draw(list, "body", "collectionGlint", age, center.x, center.y + .66f, 12, .47f);
            glint.masked = true;
            glint.gapTransit = gapTransit;
            ColorEffect(glint, shade, .72f);
        }

        static void WatchLanternLandingFeedback(List<DrawSprite> list, int hitPoints, Vector2 center, float age)
        {
            if (age < 0 || age >= TileFall.LandingSeconds) return;
            var shade = WatchLanternMotionColor(hitPoints);
            var floor = center - new Vector2(0, .23f);
            ImpactRing(list, floor, age, TileFall.LandingSeconds, .92f, shade);
            ObstacleMist(list, floor, age * 3, .96f, shade, .38f);
        }

        void BlossomReelImpact(List<DrawSprite> list, Damage hit, BoardStep step, Vector2 center,
            float age, int seed, bool last)
        {
            var forward = ReelDirection(step, hit.id);
            if (!last)
            {
                if (age < .16f)
                {
                    float close = Ease(age / .16f);
                    var coil = center + forward * Mathf.Max(0, hit.beforeHP - 1.36f - close);
                    var light = Draw(list, "body", "reelPollen", age, coil.x, coil.y, 11, .26f + .09f * close);
                    light.masked = true;
                    ColorEffect(light, lanternAmber, .72f * (1 - close));
                }
                return;
            }

            float ignition = (age - .078f) / .106f;
            if (ignition > 0 && ignition < 1)
            {
                var nozzle = center + forward * ReelDockOffset;
                var glow = Draw(list, "body", "reelBloom", age, nozzle.x, nozzle.y, 12, .41f + .26f * ignition);
                glow.masked = true;
                ColorEffect(glow, brass, .52f * Mathf.Sin(Mathf.PI * ignition));
            }
            if (chapterNineGenerators)
                GeneratorPulse(list, center + forward * ReelDockOffset, age - ReelHeadRelease, .88f, brass);
            DrawReelCaseFragments(list, center, forward, seed, age - .095f);
            DrawReleasedReelHead(list, hit, step, center, forward, age);
        }

        const float ReelHeadRelease = .13f;
        const float ReelDockOffset = .33f, ReelDockScale = .85f;
        const float ReelDepositDelay = .07f;
        const float ReelHeadTail = .11f;

        void DrawReelCaseFragments(List<DrawSprite> list, Vector2 center, Vector2 forward, int seed, float age)
        {
            if (age < 0 || age >= .45f) return;
            var side = new Vector2(-forward.y, forward.x);
            int count = ChapterFourReducedMotion ? 3 : chapterNineGenerators ? 9 : 6;
            for (int i = 0; i < count; i++)
            {
                float seconds = age - .015f * (i % 3);
                float lifetime = (ChapterEightGeneratorEffects ? .35f : .32f) + .032f * (i % 4);
                if (seconds < 0 || seconds >= lifetime) continue;
                float turn = seconds / lifetime;
                float fan = ((seed + i * 7) % 13 - 6) / 6f;
                var point = center - forward * (.10f + .44f * turn) +
                    side * (fan * (.16f + .52f * turn)) + Vector2.down * (.58f * turn * turn);
                float size = .19f + .035f * (i % 3);
                if (ChapterEightGeneratorEffects)
                {
                    // Launch toward the lane so an edge-mounted case breaks into view.
                    float reach = ChapterFourReducedMotion ? .42f : 1;
                    point = center + forward * (.09f + reach * turn * (.60f + .12f * (i % 3))) +
                        side * (fan * (.12f + reach * 1.24f * turn)) +
                        Vector2.up * (reach * (.98f - 1.48f * turn) * turn);
                    size = (.32f + .065f * (i % 3)) * (1 - .20f * turn);
                    if (chapterNineGenerators && !ChapterFourReducedMotion)
                    {
                        // Open the two halves of the case across the lane, out
                        // from under the flower as it shoots forward.
                        point += side * (fan * (.21f + .56f * turn));
                        size *= 1.28f;
                    }
                }
                string key = reelLaunchChips[(i + seed) % reelLaunchChips.Length];
                var chip = Draw(list, "body", key, age, point.x, point.y, ChapterEightGeneratorEffects ? 46 : 8, size);
                chip.angle = fan * (30 + 89 * turn);
                chip.alpha = 1 - Ease((turn - .42f) / .58f);
            }
        }

        void DrawReleasedReelHead(List<DrawSprite> list, Damage hit, BoardStep step, Vector2 center,
            Vector2 forward, float age)
        {
            if (age < ReelHeadRelease || step.petalChanges == null) return;
            PetalChange last = null;
            foreach (var change in step.petalChanges)
            {
                if (!change.swept || change.sourceId != hit.id) continue;
                if (last == null || change.time > last.time) last = change;
            }
            if (last == null) return;

            float end = Mathf.Max(ReelHeadRelease + .045f, last.time - hit.time - ReelDepositDelay);
            var destination = new Vector2(last.x, last.y);
            if (chapterNineGenerators)
                GeneratorPulse(list, destination, age - end, 1, blossomPink);
            if (age >= end + ReelHeadTail) return;
            float distance = Vector2.Dot(destination - center, forward);
            float progress = Mathf.Clamp01((age - ReelHeadRelease) / (end - ReelHeadRelease));
            float fade = 1 - Ease((age - end) / ReelHeadTail);
            float travel = distance * progress;
            // Blend out the nozzle offset in the first cell, then align the flower with lane contacts.
            float position = distance > 0 ? travel + ReelDockOffset * (1 - Ease(travel)) : ReelDockOffset + .19f * progress;
            var point = center + forward * (position + .13f * (1 - fade));
            var normal = new Vector2(-forward.y, forward.x);
            float angle = forward.x == 0 ? 90 : 0;
            float facing = forward.x + forward.y;
            bool plume = chapterNineGenerators && !ChapterFourReducedMotion;
            float length = plume ? Mathf.Min(position + .34f, 1.79f) : .97f;
            var wakeCenter = point - (plume ? length * .41f : .31f) * forward;
            var wake = Draw(list, "body", "obstacleMist", age, wakeCenter.x, wakeCenter.y,
                chapterNineGenerators ? 46 : 11, length);
            wake.angle = angle;
            wake.sy = plume ? .65f : .27f;
            ColorEffect(wake, blossomPink, (plume ? .76f : .30f) * fade);
            if (plume)
            {
                // Stretch the soft radial falloff along the lane. The shorter
                // ivory core stays near the flower and tapers into the pollen.
                var filament = WinterParticle(list, WinterArt.Shadow, age, wakeCenter, 47, length * 1.43f);
                filament.sy = .39f;
                filament.angle = angle;
                ColorEffect(filament, brass, .96f * fade);
                var core = WinterParticle(list, WinterArt.Shadow, age,
                    wakeCenter + forward * (.13f * length), 47, length * 1.13f);
                core.sy = .14f;
                core.angle = angle;
                ColorEffect(core, new Color(1, .97f, .8f), .95f * fade);
            }
            int trailCount = ChapterFourReducedMotion ? 2 : plume ? 7 : 4;
            float flightTime = age - ReelHeadRelease;
            for (int i = 0; i < trailCount; i++)
            {
                float back = .27f + .18f * i;
                if (back > position) continue;
                float sway = (plume ? .31f : .12f) * Mathf.Sin(flightTime * 12 + hit.id * .23f + 2.4f * i);
                var flakePoint = point - back * forward + sway * normal;
                bool pollen = i % 2 == 1;
                var flake = Draw(list, "body", pollen ? "reelPollen" : "blossomPetal", age,
                    flakePoint.x, flakePoint.y, chapterNineGenerators ? 48 : 12, pollen ? .17f : .28f);
                if (plume) { flake.sx *= 1.45f; flake.sy *= 1.45f; }
                flake.angle = angle + flightTime * (120 + 17 * i) + i * 55;
                flake.alpha = (.87f - .10f * i) * fade;
            }
            float scale = Mathf.Lerp(ReelDockScale, 1, Ease(flightTime / .086f));
            var head = Draw(list, "body", "blossomreelTip", age, point.x, point.y, 49, scale);
            head.pieceId = hit.id;
            head.angle = angle;
            head.sx *= facing;
            head.alpha = fade;
        }

        static Vector2 ReelDirection(BoardStep step, int sourceId)
        {
            foreach (var piece in step.before.pieces)
                if (piece.id == sourceId) return ReelDirection(piece);
            return Vector2.right;
        }

        void ChapterFourMotionEffects(List<DrawSprite> list, BoardStep step, float time)
        {
            if (step.petalChanges != null)
                foreach (var change in step.petalChanges)
                {
                    float age = time - change.time;
                    var target = new Vector2(change.x, change.y);
                    if (!change.placed && !change.swept)
                    {
                        Scatter(list, target, age, change.x + change.y * 19, loosePetals, 7, 1.19f, .36f, .67f, "body");
                        continue;
                    }
                    var from = new Vector2(change.sourceX, change.sourceY);
                    if (change.swept)
                    {
                        DrawReelSweep(list, change, target, age);
                        continue;
                    }
                    float launch = change.time - .2f;
                    foreach (var hit in step.damage)
                        if (hit.id == change.sourceId && hit.afterHP == 0) { launch = hit.time + .055f; break; }
                    float flight = Mathf.Max(.065f, change.time - launch);
                    if (age < -flight || age >= .69f) continue;
                    if (age < 0)
                    {
                        float u = 1 + age / flight;
                        for (int i = 0; i < 3; i++)
                        {
                            float travel = u - i * .17f;
                            if (travel < 0) continue;
                            var point = Vector2.Lerp(from, target, Ease(travel));
                            point.y += Mathf.Sin(travel * Mathf.PI) * (i == 1 ? .78f : 1.12f);
                            var petal = Draw(list, "body", loosePetals[i % 2], age, point.x, point.y, 48,
                                (.60f - .22f * travel) * (1 - .22f * i));
                            petal.angle = 235 * travel + change.x * 17 + 65 * i;
                            petal.alpha = .96f - .17f * i;
                        }
                    }
                    else
                    {
                        ImpactRing(list, target, age, .34f, .90f, blossomPink);
                        ObstacleMist(list, target, age, 1.22f, blossomPink, .48f);
                        Scatter(list, target, age, change.sourceId + change.x + change.y * 19,
                            loosePetals, 6, 1.22f, .43f, .68f, "body");
                    }
                }
            int paneCount = 0;
            foreach (var removal in step.removed)
                if (removal.piece.family == "frosttrellis" && removal.cause == "obstacle") paneCount++;
            foreach (var removal in step.removed)
            {
                if (removal.piece.family == "frosttrellis" && removal.cause == "obstacle")
                    FrostShatter(list, step, removal, time - removal.time, paneCount);
                if (removal.cause != "delivery" || removal.piece.family != "watchlantern") continue;
                float age = time - removal.time;
                var center = new Vector2(removal.piece.x, removal.piece.y);
                ImpactRing(list, center, age, .36f, 1.08f, lanternAmber);
                ObstacleMist(list, center, age, 1.03f, lanternJade, .26f);
                Scatter(list, center, age, removal.piece.id, lanternChips, ChapterFourReducedMotion ? 7 : 12,
                    1.24f, .31f, .63f, "body");
            }
        }

        void DrawReelSweep(List<DrawSprite> list, PetalChange change, Vector2 target, float age)
        {
            if (!change.placed)
            {
                if (age < 0 || age >= .14f) return;
                var pollen = Draw(list, "body", "reelPollen", age, target.x, target.y, 11, .17f);
                pollen.alpha = .65f * (1 - Ease(age / .14f));
                return;
            }

            float flight = age + ReelDepositDelay;
            if (ChapterEightGeneratorEffects)
            {
                if (flight < 0 || flight >= .39f) return;
                var forward = target - new Vector2(change.sourceX, change.sourceY);
                forward.Normalize();
                if (forward == Vector2.zero) forward = Vector2.up;
                var across = new Vector2(-forward.y, forward.x);
                int count = ChapterFourReducedMotion ? 1 : 3;
                for (int i = 0; i < count; i++)
                {
                    float t = (flight - .018f * i) / (.30f + .025f * i);
                    if (t < 0 || t >= 1) continue;
                    float fan = i == 0 ? 1 : i == 1 ? -1 : .22f;
                    if ((change.x + change.y) % 2 == 0) fan = -fan;
                    float opening = Ease(t / .52f);
                    float arc = Mathf.Sin(t * Mathf.PI);
                    // Fan out from the passing flower, then land at the visible rim of the bed.
                    var inFlight = target + forward * Mathf.Lerp(-.26f, .18f - .16f * i, opening)
                        + across * (fan * (.09f + .33f * opening))
                        + Vector2.up * ((ChapterFourReducedMotion ? .10f : .45f) * arc);
                    var flake = Draw(list, "body", i == 2 ? "blossomLeaf" : "blossomPetal", age,
                        inFlight.x, inFlight.y, chapterNineGenerators ? 46 : 13,
                        (.32f + .19f * arc) * (1 - .11f * i));
                    flake.pieceId = change.sourceId;
                    flake.angle = fan * (ChapterFourReducedMotion ? 25 : 24 + 116 * t);
                    flake.sy *= Mathf.Lerp(1, .62f, t);
                    flake.masked = !chapterNineGenerators;
                    flake.alpha = 1 - Ease((t - .63f) / .37f);
                }
                return;
            }
            if (flight < 0 || flight >= .20f) return;
            float settle = Ease(flight / .134f);
            float offset = (change.sourceId + change.x + change.y) % 2 == 0 ? .19f : -.19f;
            var point = target + new Vector2(offset, .32f) * (1 - settle);
            // The petal falls onto the floor layer, then blends into the persistent bed.
            var petal = Draw(list, "body", "blossomPetal", age, point.x, point.y, age < .035f ? 11 : 7, .31f);
            petal.masked = true;
            petal.angle = 37 * (1 - settle) * Mathf.Sign(offset);
            petal.sy *= Mathf.Lerp(1, .73f, settle);
            petal.alpha = .94f * (1 - Ease((flight - .115f) / .085f));
        }
    }
}
