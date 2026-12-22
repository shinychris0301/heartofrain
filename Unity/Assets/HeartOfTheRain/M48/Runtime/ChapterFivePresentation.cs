using System.Collections.Generic;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    internal static partial class ChapterFiveArtwork
    {
        internal const string Reservoir = "springreservoir";
        internal const string Capsule = "fishcapsule";
        internal const string SealedCapsule = "fishcapsule_sealed";
        internal const string Fish = "riverfish";
        internal const string SwollenFish = "riverfish_swollen";
        internal const string FreeFish = "riverfish_free";
        internal static readonly string[] LidFragments = { "capsule_lid_left", "capsule_lid_center", "capsule_lid_right" };
        internal const string Ceramic = "reservoir_ceramic";
        internal const string Glass = "reservoir_glass";
        internal const string Brass = "reservoir_brass";

        internal const string Bloom = "bloom";
        internal const string ClosedBloom = "bloom_held";
        internal const string BareBloom = "bloom_bare";
        internal const string BareClosedBloom = "bloom_bare_held";
        internal const string Bed = "bloomsoil";
        internal const string BedTile = "bloomBed_";
        internal const string Plate = "spiketrap";
        internal const string Spikes = "spiketrap_raised";

        static readonly string[] keys = { Reservoir, Capsule, SealedCapsule, Fish, SwollenFish, FreeFish, Ceramic, Glass, Brass, Bloom, ClosedBloom, BareBloom, BareClosedBloom, Bed, Plate, Spikes };
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        internal static bool Has(string key) => key == Reservoir || key == Capsule || key == Fish ||
            key == Bloom || key == ClosedBloom || key == BareBloom || key == BareClosedBloom || key == Bed || key == Plate || key == Spikes ||
            key == SealedCapsule || key == SwollenFish || key == FreeFish || key == Ceramic || key == Glass || key == Brass ||
            key == LidFragments[0] || key == LidFragments[1] || key == LidFragments[2] ||
            key != null && (key.StartsWith(BedTile,System.StringComparison.Ordinal) || IsBloomLayer(key));

        internal static Sprite Get(string key)
        {
            if (sprites.TryGetValue(key, out var sprite) && sprite) return sprite;
            if (key.StartsWith(BedTile,System.StringComparison.Ordinal))
            {
                var painted = Get(Bed);
                if (!painted || !int.TryParse(key.Substring(BedTile.Length),out int joins)) return null;
                Rect source = painted.rect;
                float insetX = Mathf.Round(source.width * .12f), insetY = Mathf.Round(source.height * .12f);
                if ((joins & 1)!=0) source.xMin += insetX;
                if ((joins & 2)!=0) source.xMax -= insetX;
                if ((joins & 4)!=0) source.yMin += insetY;
                if ((joins & 8)!=0) source.yMax -= insetY;
                sprite = Sprite.Create(painted.texture,source,new Vector2(.5f,.5f),source.width,0,SpriteMeshType.FullRect);
                sprite.name=key;
            }
            else if (IsBloomLayer(key)) sprite = CutBloomLayer(key);
            else sprite = Resources.Load<Sprite>("HOTR_ChapterFive/" + key);
            if (!sprite)
            {
                switch (key)
                {
                    case Ceramic: sprite = ChapterFourArtwork.Get("woodSplinter"); break;
                    case Glass: sprite = ChapterFourArtwork.Get("lanternGlass"); break;
                    case Brass: sprite = ChapterFourArtwork.Get("brassChip"); break;
                }
            }
            if (sprite) sprites[key] = sprite;
            return sprite;
        }

        internal static void Warm()
        {
            foreach (string key in keys) Get(key);
            foreach (string key in LidFragments) Get(key);
        }
    }

    public sealed partial class BoardPresentation
    {
        internal const string ReservoirPressureKey = "springReservoirPressure";
        internal const string CapsulePressureKey = "fishCapsulePressure";
        internal bool ChapterEightReservoirEffects;
        const float ReservoirDebrisDuration = .84f;
        static readonly Color riverWater = new Color(.49f, .93f, 1f);
        static readonly string[] reservoirFragments = { ChapterFiveArtwork.Ceramic, ChapterFiveArtwork.Glass, ChapterFiveArtwork.Brass };
        static readonly string[] capsuleFragments = { ChapterFiveArtwork.Glass, ChapterFiveArtwork.Brass };
        static readonly string[] bubbleFragments = { ChapterFiveArtwork.Glass };

        internal static bool ChapterFiveObstacle(string family) => family == ChapterFiveArtwork.Reservoir ||
            family == ChapterFiveArtwork.Capsule || family == ChapterFiveArtwork.Fish ||
            family == ChapterFiveArtwork.Bloom || family == ChapterFiveArtwork.Plate;

        static string ReservoirBodyKey(Piece piece) =>
            piece.family == ChapterFiveArtwork.Bloom && piece.hp == 1 ? (piece.power >= 0 ? ChapterFiveArtwork.BareClosedBloom : ChapterFiveArtwork.BareBloom) :
            piece.family == ChapterFiveArtwork.Bloom && piece.power >= 0 ? ChapterFiveArtwork.ClosedBloom :
            piece.family == ChapterFiveArtwork.Plate ? ChapterFiveArtwork.Spikes :
            piece.family == ChapterFiveArtwork.Capsule && piece.hp == 2 ? ChapterFiveArtwork.SealedCapsule :
            piece.family == ChapterFiveArtwork.Fish && piece.hp == 1 ? ChapterFiveArtwork.SwollenFish : piece.family;

        static bool ReservoirFlight(ChapterPayload payload) => payload == ChapterPayload.ReservoirCapsule ||
            payload == ChapterPayload.ReservoirFish;

        struct BloomBedTile
        {
            public Cell cell;
            public int group;
            public string key;
            public float aspect;
        }

        BloomBedTile[] bedTiles;
        int[] bedGroupAt;
        float[] bedVisibleUntil;

        internal void ConfigureBloomBeds(LevelData level)
        {
            var beds=level.bloomBeds;
            if (beds == null || beds.Length==0) return;
            bedGroupAt=new int[columns*rows];
            bedVisibleUntil=new float[beds.Length];
            var tiles=new List<BloomBedTile>();
            for(int i=0;i<beds.Length;i++)
                foreach(var c in beds[i].cells) bedGroupAt[c.x+columns*c.y]=i+1;
            for(int i=0;i<beds.Length;i++)
            {
                bool Same(int x,int y) => x>=0 && x<columns && y>=0 && y<rows && bedGroupAt[x+columns*y]==i+1;
                foreach(var cell in beds[i].cells)
                {
                    int x=cell.x,y=cell.y;
                    int joins=(Same(x-1,y)?1:0)|(Same(x+1,y)?2:0)|(Same(x,y-1)?4:0)|(Same(x,y+1)?8:0);
                    string key=ChapterFiveArtwork.BedTile+joins;
                    var art=ChapterFiveArtwork.Get(key);
                    if (art) tiles.Add(new BloomBedTile {cell=cell,group=i,key=key,aspect=art.rect.width/art.rect.height});
                }
            }
            bedTiles=tiles.ToArray();
        }

        void DrawBloomBeds(List<DrawSprite> list,BoardSnapshot snapshot,float age)
        {
            if (bedTiles==null) return;
            for(int i=0;i<bedVisibleUntil.Length;i++)bedVisibleUntil[i]=float.NegativeInfinity;
            foreach(var flower in snapshot.pieces)
            {
                if(flower.family!=ChapterFiveArtwork.Bloom)continue;
                int group=bedGroupAt[flower.x+columns*flower.y]-1;
                if(group<0)continue;
                float last=removals.TryGetValue(flower.id,out var removed)?removed.time:float.PositiveInfinity;
                bedVisibleUntil[group]=Mathf.Max(last,bedVisibleUntil[group]);
            }
            foreach(var tile in bedTiles)
            {
                if(age>=bedVisibleUntil[tile.group])continue;
                var bed=Draw(list,"body",tile.key,age,tile.cell.x,tile.cell.y,7,1f);
                bed.sy=tile.aspect;
                bed.masked=true;
            }
        }

        void DrawSpikePlates(List<DrawSprite> list, BoardSnapshot snapshot, BoardStep step, float age)
        {
            if (snapshot.spikeTrapCells == null) return;
            coveredSpikeCells.Clear();
            foreach (var piece in snapshot.pieces)
            {
                if (piece.family == "referencevault" &&
                    (!removals.TryGetValue(piece.ownerId, out var release) || age < release.time))
                    coveredSpikeCells.Add(piece.y * columns + piece.x);
            }
            foreach (var cell in snapshot.spikeTrapCells)
            {
                if (coveredSpikeCells.Contains(cell.y * columns + cell.x)) continue;
                if (step != null && step.damage.Exists(hit => hit.family == ChapterFiveArtwork.Plate &&
                    hit.x == cell.x && hit.y == cell.y && hit.beforeHP == 2 && hit.time <= age)) continue;
                // Source art is 384 ? 337 at 480 PPU. Fit almost one cell so all four
                // bronze edges remain visible beneath a full-size regular tile.
                var plate = Draw(list,"body",ChapterFiveArtwork.Plate,age,cell.x,cell.y,6,1.235f);
                plate.sy=1.41f;
                plate.masked = true;
            }
        }

        readonly HashSet<int> coveredSpikeCells = new HashSet<int>();
        readonly Dictionary<int,float> plateRaiseTimes = new Dictionary<int,float>();
        internal static readonly string[] BriarLidChips = { "briarLidBronze", "briarLidEnamel", "briarLidTrim" };

        void GardenBody(Piece piece, DrawSprite body, Damage hit, float age)
        {
            if (piece.family == ChapterFiveArtwork.Bloom)
            {
                if (hit?.activation == "bloom_capture")
                    body.key = piece.hp == 1 ? ChapterFiveArtwork.BareClosedBloom : ChapterFiveArtwork.ClosedBloom;
                return;
            }
            if (hit == null || hit.afterHP != 1 || age < 0 || age > .26f) return;
            float lift = Ease((age-.035f)/.15f);
            body.sy *= .38f + .62f*lift;
            body.y -= (1-lift)*.24f;
        }

        void GardenImpact(List<DrawSprite> list, Damage hit, float age)
        {
            if (age < 0 || age >= .68f) return;
            bool bloom = hit.family == ChapterFiveArtwork.Bloom;
            var center = new Vector2(hit.x,hit.y);
            bool lidBreak = !bloom && hit.beforeHP == 2 && hit.afterHP == 1;
            float ringAge = lidBreak ? age-.035f : age;
            if (ringAge>=0) ImpactRing(list,center,ringAge,.25f,hit.afterHP == 0 ? 1.08f : .65f,bloom ? rose : brass);
            if (hit.activation == "bloom_capture") return;
            if (chapterNineGenerators && bloom && hit.afterHP == 0)
            {
                DrawChapterSevenDebris(list, center, Vector2.up * .32f, age, hit.id, loosePetals,
                    ChapterFourReducedMotion ? 3 : 9, .51f, .66f, ChapterFourReducedMotion);
                return;
            }
            if (bloom)
                Scatter(list,center,age,hit.id,hit.afterHP>0 ? bloomFoliage : loosePetals,ChapterFourReducedMotion ? 3 : 6,
                    .75f,.29f,.55f,"body");
            else if (lidBreak)
                Scatter(list,center,age,hit.id,BriarLidChips,ChapterFourReducedMotion ? 2 : 5,
                    ChapterFourReducedMotion ? .57f : 1.34f,.45f,.66f);
            else if (hit.afterHP == 0)
                Scatter(list,center,age,hit.id,metalChips,ChapterFourReducedMotion ? 3 : 7,
                    1.05f,.32f,.65f);
        }

        void ReservoirBody(List<DrawSprite> list, Piece piece, DrawSprite body, float time, Damage hit, float sinceHit)
        {
            bool reservoir = piece.family == ChapterFiveArtwork.Reservoir;
            if (reservoir || piece.family == ChapterFiveArtwork.Capsule)
            {
                bool vertical = !reservoir && !piece.horizontal;
                if (!vertical) body.x += .5f;
                if (reservoir || vertical) body.y += .5f;
                if (vertical) body.angle += 90;
                body.sx *= 2;
                body.sy *= 2;
                string key = reservoir ? ReservoirPressureKey : CapsulePressureKey;
                float height = reservoir ? -.73f : -.32f;
                var gauge = Draw(list, "primitive", key, time, body.x, body.y + height, body.order + 2,
                    1, Mathf.Clamp(piece.hp, 1, reservoir ? 4 : 2));
                if (vertical) { gauge.angle = 90; gauge.x += .30f; gauge.y = body.y; }
                gauge.pieceId = piece.id;
                gauge.masked = true;
                gauge.alpha = body.alpha;
                return;
            }

            float size = piece.hp == 1 ? .97f : .89f;
            if (hit != null && hit.beforeHP == 2 && hit.afterHP == 1 && sinceHit >= 0 && sinceHit < .20f &&
                !ChapterFourReducedMotion)
            {
                float swell = Ease(sinceHit / .20f);
                size = Mathf.Lerp(.89f,.97f,swell);
                // Both painted vessels have the same silhouette. The old fish
                // dissolves over the swollen one while their shared rim grows.
                var previous = Draw(list,"body",ChapterFiveArtwork.Fish,time,body.x,body.y,body.order+1);
                previous.sx = body.sx * size;
                previous.sy = body.sy * size;
                previous.alpha = body.alpha * (1-swell);
                previous.masked = body.masked;
                previous.gapTransit = body.gapTransit;
                previous.pieceId = piece.id;
            }
            body.sx *= size;
            body.sy *= size;
        }

        void ReservoirImpact(List<DrawSprite> list, Damage hit, float age, BoardStep step)
        {
            if (age >= ReservoirDebrisDuration) return;
            bool reservoir = hit.family == ChapterFiveArtwork.Reservoir;
            bool capsule = hit.family == ChapterFiveArtwork.Capsule;
            bool broken = hit.afterHP == 0;
            var original = capsule ? System.Array.Find(step.before.pieces, piece=>piece.id==hit.id) : null;
            bool vertical = capsule && (original != null ? !original.horizontal :
                step.emissions?.Exists(flight=>flight.targetId==hit.id && flight.verticalTarget)==true);
            var center = new Vector2(hit.x + (reservoir || capsule && !vertical ? .5f : 0), hit.y + (reservoir || vertical ? .5f : 0));
            float breadth = reservoir ? 1f : .65f;
            ImpactRing(list, center, age, broken ? .33f : .24f, (broken ? 2.25f : 1.16f) * breadth, riverWater);

            if (!broken)
            {
                if (capsule) CapsuleLidBurst(list, center, vertical, age);
                if (chapterNineGenerators && capsule && !ChapterFourReducedMotion)
                {
                    var axis = vertical ? Vector2.up : Vector2.right;
                    for (int end = -1; end <= 1; end += 2)
                        DrawChapterSevenDebris(list, center + axis * (.51f * end), axis * end, age,
                            hit.id + end, capsuleFragments, 3, .45f, .56f, false);
                }
                ReservoirDroplets(list, center, age, hit.id + hit.afterHP, reservoir ? 5 : 3, breadth * .68f, .39f);
                return;
            }

            // Heavy fragments fall away while the emitted bodies get their own timed routes.
            var art = reservoir ? reservoirFragments : capsule ? capsuleFragments : bubbleFragments;
            if (ChapterEightReservoirEffects)
            {
                // Break the shell at its edges, where the chips stay visible beside the two departing pieces.
                int edges = reservoir ? 4 : 2;
                var axis = vertical ? Vector2.up : Vector2.right;
                for (int i = 0; i < edges; i++)
                {
                    float side = i % 2 == 0 ? -1 : 1;
                    var direction = reservoir ? new Vector2(side, i < 2 ? -1 : 1) : axis * side;
                    float radius = reservoir ? .66f : capsule ? .70f : .28f;
                    DrawChapterSevenDebris(list, center + radius * direction, direction.normalized, age, hit.id + 19 * i,
                        art, ChapterFourReducedMotion ? 2 : 4, reservoir ? .62f : capsule ? .51f : .37f,
                        ReservoirDebrisDuration, ChapterFourReducedMotion);
                }
                ReservoirDroplets(list, center, age, hit.id, reservoir ? 6 : 4, 1.4f * breadth, .48f);
                return;
            }
            int count = reservoir ? 14 : capsule ? 9 : 5;
            if (ChapterFourReducedMotion) count = (count + 1) / 2;
            Scatter(list, center, age, hit.id, art, count, 1.6f * breadth, .40f * breadth,
                ReservoirDebrisDuration, "body");
            ReservoirDroplets(list, center, age, hit.id, reservoir ? 10 : 6, 1.65f * breadth, .57f);
        }

        void CapsuleLidBurst(List<DrawSprite> list, Vector2 center, bool vertical, float age)
        {
            const float duration = .47f;
            if (age < 0 || age >= duration) return;
            float t = age / duration;
            Vector2 axis = vertical ? Vector2.up : Vector2.right;
            float reach = ChapterFourReducedMotion ? .24f : .89f;
            for (int i = 0; i < ChapterFiveArtwork.LidFragments.Length; i++)
            {
                float side = i - 1;
                var location = center + axis * side * (.43f + t * reach);
                location.y += (1.25f + .38f * (1 - Mathf.Abs(side))) * t - 2.09f * t * t;
                if (chapterNineGenerators && vertical)
                    location.x += (i == 1 ? -1 : 1) * reach * Mathf.Sin(Mathf.PI * t);
                var fragment = Draw(list, "body", ChapterFiveArtwork.LidFragments[i], age,
                    location.x, location.y, 47, 2 * (1 - .39f * t));
                fragment.angle = (vertical ? 90 : 0) + (ChapterFourReducedMotion ? 0 : (side * 153 - 27) * t);
                fragment.alpha = 1 - Ease((t - .48f) / .52f);
            }
        }

        void ReservoirDroplets(List<DrawSprite> list, Vector2 center, float age, int seed, int count,
            float reach, float duration)
        {
            if (age < 0 || age >= duration) return;
            if (ChapterFourReducedMotion) count = (count + 1) / 2;
            if (chapterNineGenerators && ChapterFourReducedMotion) reach *= .48f;
            for (int i = 0; i < count; i++)
            {
                float t = (age - (i % 3) * .014f) / duration;
                if (t < 0 || t >= 1) continue;
                float rotation = i * 2.39996f + (seed % 11) * .22f;
                float distance = reach * t * (1.45f - .50f * t);
                float x = center.x + Mathf.Cos(rotation) * distance;
                float y = center.y + Mathf.Sin(rotation) * distance * .56f + .72f * t - 1.24f * t * t;
                if (chapterNineGenerators)
                {
                    // Launch painted water beads between the heavier ceramic
                    // pieces. Alternate bead and glint so the spray reads at phone size.
                    bool bead = i % 2 == 0;
                    float height = ChapterFourReducedMotion ? .10f : (.26f + .35f * reach);
                    y += height * (4 * t * (1 - t));
                    float width = (bead ? .32f : .45f) * (1 + reach * .18f) * (1 - .52f * t);
                    var spray = bead ? Draw(list, "body", TileKeys[5], age, x, y, 48, width) :
                        WinterParticle(list, WinterArt.Spark, age, new Vector2(x, y), 48, width);
                    spray.angle = ChapterFourReducedMotion ? 0 : -Mathf.Cos(rotation) * (34 + 103 * t);
                    spray.alpha = 1 - Ease((t - .54f) / .46f);
                    continue;
                }
                var drop = Draw(list, "body", "collectionGlint", age, x, y, 44, (.17f + .035f * (i % 3)) * (1 - .41f * t));
                drop.angle = rotation * Mathf.Rad2Deg + 65 * t;
                ColorEffect(drop, riverWater, .86f * (1 - Ease((t - .38f) / .62f)));
            }
        }

        void ReservoirFishFall(List<DrawSprite> list, int id, Vector2 center, float sinceLanding, bool moving)
        {
            if (moving)
            {
                if (ChapterFourReducedMotion) return;
                var wake = Draw(list, "body", "collectionGlint", 0, center.x + .08f, center.y + .32f, 9, .23f);
                wake.masked = true;
                ColorEffect(wake, riverWater, .72f);
                return;
            }
            ReservoirDroplets(list, center, sinceLanding, id, 4, .45f, .29f);
        }

        Vector2 ReservoirFlightPoint(ChapterEmission emission, bool capsule, float u, bool reduced)
        {
            float side = emission.socket % 2 == 0 ? -1 : 1;
            var from = new Vector2(emission.sourceX + (emission.verticalSource ? 0 : .5f), emission.sourceY + (capsule || emission.verticalSource ? .5f : 0));
            Vector2 axis = ChapterEightReservoirEffects && emission.verticalSource ? Vector2.up : Vector2.right;
            if (chapterNineGenerators && capsule)
                axis = emission.verticalTarget ? Vector2.right : Vector2.up;
            from += axis * (side * (ChapterEightReservoirEffects ? .47f : .11f));
            var to = new Vector2(emission.x + (capsule && !emission.verticalTarget ? .5f : 0), emission.y + (emission.verticalTarget ? .5f : 0));
            if (chapterNineGenerators)
            {
                var bend = new Vector2(side * (capsule ? .86f : .58f), capsule ? 1.16f : .83f);
                return GeneratorArc(from, to, bend * (reduced ? .20f : 1), u);
            }
            float height = reduced ? .26f : capsule ? .95f : .64f;
            float arc = 4 * u * (1 - u);
            return Vector2.Lerp(from, to, Ease(u)) + (Vector2.up * height + axis * (side * .18f)) * arc;
        }

        void ReservoirLandingRipple(List<DrawSprite> list, ChapterEmission emission, bool capsule, float time)
        {
            const float anticipation = .14f, release = .24f;
            float age = time - emission.arrival;
            if (age < -anticipation || age >= release) return;
            var target = ReservoirFlightPoint(emission, capsule, 1, ChapterFourReducedMotion);
            float progress = age < 0 ? Ease(1 + age / anticipation) : 1 - Ease(age / release);
            float size = age < 0 ? .87f + .13f * progress : 1 + .20f * (1 - progress);
            // The halo's bright ring spans 69% of its canvas. Place it just outside the arriving shell.
            var ripple = Draw(list, "primitive", CameraBindingHaloKey, time, target.x, target.y, 43, 1.53f * size);
            ripple.sx *= capsule ? 2 : 1;
            if (emission.verticalTarget) ripple.angle = 90;
            ColorEffect(ripple, riverWater, progress * (ChapterFourReducedMotion ? .58f : .88f));
        }

        void ReservoirFlights(List<DrawSprite> list, BoardStep step, float time)
        {
            if (step.emissions == null) return;
            foreach (var emission in step.emissions)
            {
                if (emission.payload==ChapterPayload.BloomPower)
                {
                    if (chapterNineGenerators)
                        GeneratorPulse(list, new Vector2(emission.x,emission.y), time - emission.arrival, 1, brass);
                    if (time>=emission.launch && time<emission.arrival)
                    {
                        float unfurl=(time-emission.launch)/(emission.arrival-emission.launch);
                        var from=new Vector2(emission.sourceX,emission.sourceY);
                        var to=new Vector2(emission.x,emission.y);
                        var point=Vector2.Lerp(from,to,unfurl);
                        float lift=ChapterFourReducedMotion ? .18f : Mathf.Min(2.4f,.9f+.7f*Vector2.Distance(from,to));
                        lift=Mathf.Min(lift,Mathf.Max(.35f,rows-.35f-Mathf.Max(from.y,to.y)));
                        point.y+=lift*4*unfurl*(1-unfurl);
                        int atlas=PowerAtlas(emission.socket);
                        float bloomScale = Mathf.Lerp(.48f,1,Ease(unfurl));
                        if (chapterNineGenerators && !ChapterFourReducedMotion)
                        {
                            float arch = Mathf.Sin(Mathf.PI * unfurl);
                            bloomScale += .48f * arch;
                            GeneratorShadow(list, point, time, bloomScale, arch);
                            // Shed the petals of the opened flower along the same arc as its power-up.
                            for (int i = 1; i <= 5; i++)
                            {
                                float past = unfurl - i * .08f;
                                if (past < 0) break;
                                var trail = Vector2.Lerp(from, to, past);
                                trail.y += lift * 4 * past * (1 - past);
                                trail.x += .19f * Mathf.Sin(i * 2.4f + unfurl * 6);
                                var flake = Draw(list, "body", i % 2 == 0 ? "reelPollen" : "blossomPetal",
                                    time, trail.x, trail.y, 47, .44f - .04f * i);
                                flake.angle = 83 * i + unfurl * 140;
                                flake.alpha = arch * (1 - i * .10f);
                            }
                        }
                        var power=Draw(list,"originalPower",Idle(atlas),time,point.x,point.y,49,
                            PowerDisplayScale(atlas)*bloomScale,atlas);
                        power.pieceId=emission.targetId;
                    }
                    continue;
                }
                if (!ReservoirFlight(emission.payload) || time >= emission.arrival + .31f) continue;
                bool capsule = emission.payload == ChapterPayload.ReservoirCapsule;
                // Start capsule motion in the spray, keeping the reserved landing time.
                float flightStart = capsule ? Mathf.Min(emission.launch,emission.contact+.035f+emission.socket*.018f) : emission.launch;
                if (chapterNineGenerators && !capsule && time >= emission.contact && time < flightStart)
                {
                    // The opened capsule has disappeared, but the two fish are
                    // still waiting for their individual launch ticks.
                    var source = ReservoirFlightPoint(emission, false, 0, ChapterFourReducedMotion);
                    float swell = Ease((time - emission.contact) / (flightStart - emission.contact));
                    var fish = Draw(list, "body", ChapterFiveArtwork.Fish, time, source.x, source.y,
                        49, .89f * Mathf.Lerp(.22f, .57f, swell));
                    fish.alpha = swell;
                    fish.pieceId = emission.targetId;
                }
                if (time < flightStart) continue;
                if (ChapterEightReservoirEffects) ReservoirLandingRipple(list, emission, capsule, time);
                float elapsed = time - flightStart;
                float duration = emission.arrival - flightStart;
                if (elapsed >= duration)
                {
                    float landing = time - emission.arrival;
                    var target = ReservoirFlightPoint(emission, capsule, 1, ChapterFourReducedMotion);
                    if (!ChapterEightReservoirEffects)
                        ImpactRing(list, target, landing, .23f, capsule ? .88f : .59f, riverWater);
                    ReservoirDroplets(list, target, landing, emission.targetId, capsule ? 5 : 3, .56f, .31f);
                    continue;
                }

                float u = elapsed / duration;
                var head = ReservoirFlightPoint(emission, capsule, u, ChapterFourReducedMotion);
                for (int i = 1; i <= (ChapterFourReducedMotion ? 2 : 4); i++)
                {
                    float tailTime = elapsed - i * .041f;
                    if (tailTime < 0) break;
                    var tail = ReservoirFlightPoint(emission, capsule, tailTime / duration, ChapterFourReducedMotion);
                    if (chapterNineGenerators)
                    {
                        var bead = Draw(list, "body", i % 2 == 1 ? TileKeys[5] : "collectionGlint",
                            elapsed, tail.x, tail.y, 47, .49f - i * .054f);
                        bead.alpha = (.99f - i * .11f) * (1 - Ease((u - .73f) / .27f));
                        continue;
                    }
                    var mote = Draw(list, "body", "collectionGlint", elapsed, tail.x, tail.y, 47, .28f - i * .04f);
                    ColorEffect(mote, riverWater, .78f - i * .12f);
                }
                string key = capsule ? ChapterFiveArtwork.SealedCapsule : ChapterFiveArtwork.Fish;
                float growth = Mathf.Lerp(.57f, 1f, Ease(u));
                if ((capsule || chapterNineGenerators) && !ChapterFourReducedMotion)
                    growth = u < .38f ? Mathf.Lerp(.57f,1.33f,Ease(u/.38f)) :
                        Mathf.Lerp(1.33f,1f,Ease((u-.38f)/.62f));
                float scale = (capsule ? 2f : .89f) * growth;
                if (chapterNineGenerators)
                    GeneratorShadow(list, head, elapsed, scale, Mathf.Sin(Mathf.PI * u));
                var body = Draw(list, "body", key, elapsed, head.x, head.y, 49, scale);
                body.pieceId = emission.targetId;
                if (!ChapterFourReducedMotion)
                    body.angle = (emission.socket % 2 == 0 ? -1 : 1) * 27 * Mathf.Sin(Mathf.PI * u);
                if (emission.verticalTarget) body.angle += 90;
            }
        }
    }
}
