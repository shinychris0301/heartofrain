using System.Collections.Generic;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    public sealed partial class BoardPresentation
    {
        static readonly string[] stoneChips = { "sandstoneEdge", "sandstoneFace", "sandstoneGrain" };
        static readonly string[] metalChips = { "podBrass", "podEnamel", "podLip" };
        static readonly string[] knightChips = { "knightCrown", "knightTrim", "knightPlate" };
        static readonly string[] voltChips = { "voltFacet", "voltEdge" };
        static readonly string[] jewelChips = { "jewelFacet", "jewelEdge" };
        static readonly string[] lockerChips = { "lockerBrass", "lockerEnamel", "lockerWood" };
        static readonly string[] spiritChestChips = { "spiritChestRim", "spiritChestPanel", "spiritChestCorner" };
        static readonly string[] cameraChips = { "cameraLens", "cameraFrame", "cameraCorner" };
        static readonly int[] socketColors = { 2, 4, 1, 5 };
        static readonly Color sandstone = new Color(1f,.83f,.56f);
        static readonly Color brass = new Color(1f,.82f,.37f);
        static readonly Color rose = new Color(1f,.40f,.73f);
        static readonly Color aqua = new Color(.40f,.98f,.90f);
        public bool StrongObstacleFeedback { get; set; }
        internal bool ChapterEightGeneratorEffects;
        bool chapterNineGenerators;
        static readonly Color[] podColors = { new Color(1,.32f,.51f), brass, new Color(.62f,.96f,.37f), new Color(.32f,.83f,1) };

        static Vector2 PodSocket(int index) => new Vector2(index%2==0 ? -.40f : .40f,index<2 ? .62f : .06f);

        static void ColorEffect(DrawSprite sprite, Color color, float alpha)
        {
            sprite.red=color.r; sprite.green=color.g; sprite.blue=color.b; sprite.alpha=alpha;
        }

        static void ImpactRing(List<DrawSprite> list, Vector2 center, float age, float duration, float reach, Color color)
        {
            if (age < 0 || age >= duration) return;
            float u=age/duration;
            var ring=Draw(list,"primitive",CameraBindingHaloKey,age,center.x,center.y,44,.27f+reach*(1-(1-u)*(1-u)));
            ColorEffect(ring,color,.86f*(1-u)*(1-u));
            if (u < .5f)
            {
                var light=Draw(list,"body","collectionGlint",age,center.x,center.y,45,.49f+.35f*u);
                ColorEffect(light,color,.88f*(1-2*u));
            }
        }

        // Use the painted stone, enamel or crystal itself for the chips.
        // Each gets a different silhouette, speed, rotation and landing arc.
        static void Scatter(List<DrawSprite> list, Vector2 center, float age, int seed, string[] art,
            int count, float reach, float size, float duration, string bank="chapterCut")
        {
            if (age < 0 || age >= duration) return;
            for (int i=0;i<count;i++)
            {
                float u=(age-.013f*(i%3))/duration;
                if (u<0 || u>=1) continue;
                float a=i*2.39996f+(seed%17)*.43f;
                float radial=.08f+reach*(.66f+.11f*((i+seed)%5))*u*(2-u);
                float x=center.x+Mathf.Cos(a)*radial;
                float y=center.y+Mathf.Sin(a)*radial*.60f+(.96f+.13f*(i%3))*u-1.75f*u*u;
                float s=size*(.64f+.18f*((i+seed)%4))*(1-.30f*u);
                var chip=Draw(list,bank,art[(i+seed)%art.Length],age,x,y,46+i%2,s);
                chip.sx*=.76f+.24f*Mathf.Abs(Mathf.Cos(5*u+i));
                chip.angle=a*Mathf.Rad2Deg+(i%2==0?1:-1)*(180+37*(i%6))*u;
                chip.alpha=1-Ease((u-.58f)/.42f);
            }
        }

        void ChapterImpact(List<DrawSprite> list, Damage hit, float age, bool dense)
        {
            if (age < 0 || age >= (StrongObstacleFeedback?1.02f:.92f)) return;
            int seed=hit.id+3*hit.beforeHP;
            var p=new Vector2(hit.x,hit.y);
            bool last=hit.afterHP==0;
            switch(hit.family)
            {
                case "ghostbox":
                    ImpactRing(list,p+new Vector2(0,.29f),age,.31f,1.05f,aqua);
                    break;
                case "camera":
                    p+=new Vector2(.5f,.5f);
                    MaterialBurst(list,p,age,seed,cameraChips,last,aqua,dense);
                    break;
                case "ironseal":
                    ImpactRing(list,p,age,.22f,.75f,brass);
                    Scatter(list,p,age,seed,knightChips,5,.95f,.25f,.59f);
                    break;
                case "sculpture":
                    if (StrongObstacleFeedback)
                    {
                        MaterialBurst(list,p,age,seed,stoneChips,last,sandstone,dense, heavy: true);
                        break;
                    }
                    ImpactRing(list,p,age,.24f,last?1.45f:.95f,sandstone);
                    Scatter(list,p,age,seed,stoneChips,last?13:7,last?1.75f:1.10f,last?.35f:.26f,last?.89f:.67f);
                    break;
                case "launcher":
                    p+=new Vector2(.5f,.5f);
                    if(last)
                    {
                        ImpactRing(list,p,age,.35f,1.9f,brass);
                        if(StrongObstacleFeedback)
                            MaterialBurst(list,p,age-.25f,seed,metalChips,true,brass,dense);
                        else Scatter(list,p,age-.28f,seed,metalChips,10,1.72f,.35f,.64f);
                    }
                    else
                    {
                        p+=PodSocket(4-hit.afterHP);
                        ImpactRing(list,p,age,.31f,.94f,podColors[4-hit.afterHP]);
                        Scatter(list,p,age,seed,metalChips,dense?4:6,.90f,.24f,.52f);
                    }
                    break;
                case "coil":
                    p.y += .41f;
                    ImpactRing(list, p, age, .32f, hit.beforeHP == 1 ? 1.45f : .81f, aqua);
                    CoilWaterDrops(list, p, age, hit.beforeHP == 1, StrongObstacleFeedback);
                    break;
                case "locker":
                    if(last && StrongObstacleFeedback)
                    {
                        MaterialBurst(list,p,age,seed,lockerChips,true,brass,dense);
                        Scatter(list,p,age+.025f,seed,jewelChips,dense?3:6,1.36f,.25f,.53f);
                        break;
                    }
                    ImpactRing(list,p,age,.28f,last?1.12f:.89f,aqua);
                    Scatter(list,p,age,seed,jewelChips,dense?4:7,last?1.25f:.99f,.27f,.58f);
                    if (last) Scatter(list,p,age,seed+7,lockerChips,dense?3:5,1.08f,.24f,.65f);
                    break;
            }
        }

        static void MaterialBurst(List<DrawSprite> list, Vector2 point, float age, int seed, string[] art,
            bool broken, Color color, bool dense, bool heavy = false, Vector2 direction = default)
        {
            float lifetime = broken ? .78f : .56f;
            if (age < 0 || age >= lifetime) return;
            ImpactRing(list, point, age, .32f, broken ? 1.24f : .82f, color);
            int count = dense ? (broken ? 8 : 4) : (broken ? 13 : 7);
            float reach = broken ? 1.58f : .85f;
            for (int i = 0; i < count; i++)
            {
                float u = (age - .012f * (i % 4)) / lifetime;
                if (u < 0 || u >= 1) continue;
                float angle = i * 2.39996f + (seed % 19) * .46f;
                float spread = reach * u * (1.8f - .8f * u) * (.66f + .13f * (i % 4));
                var radial = new Vector2(Mathf.Cos(angle), .54f * Mathf.Sin(angle));
                var position = point + radial * (.09f + spread) + direction * (.54f * spread);
                position.y += u * ((heavy ? .93f : 1.77f) + .11f * (i % 4) - (heavy ? 2.25f : 2.57f) * u);
                bool face = i % 4 == 0;
                float size = (broken ? .34f : .24f) * (face ? 1.48f : .81f + .15f * (i % 3));
                var chip = Draw(list, "chapterCut", art[(seed + i) % art.Length], age, position.x, position.y,
                    46 + (face ? 1 : 0), size * (1 - .25f * u));
                chip.angle = angle * Mathf.Rad2Deg + (i % 2 == 0 ? 1 : -1) * (110 + 35 * (i % 4)) * u;
                chip.sx *= .61f + .39f * Mathf.Abs(Mathf.Cos(8 * u + i));
                chip.sy *= face ? .76f : 1.12f;
                chip.alpha = 1 - Ease((u - .53f) / .47f);
            }
            if (heavy) ObstacleMist(list, point + Vector2.down * .18f, age - .045f, 1.25f, color, .58f);
            if (!dense)
                Scatter(list, point, age - .055f, seed + 7, art, broken ? 7 : 4, reach + .25f, .15f, .63f);
        }

        static void SpiritChestRetirement(List<DrawSprite> list, Removed removal, float age, bool dense)
        {
            var center = new Vector2(removal.piece.x, removal.piece.y);
            MaterialBurst(list, center, age, removal.piece.id, spiritChestChips, true, aqua, dense);
            if (age < 0 || age >= .59f) return;
            float u = age / .59f;
            float opening = u * (2 - u);
            for (int side = -1; side <= 1; side += 2)
            {
                var half = Draw(list, "chapterCut", side < 0 ? "spiritChestRim" : "spiritChestPanel", age,
                    center.x + side * (.18f + .72f * opening),
                    center.y + (side < 0 ? .29f : -.15f) + .66f * opening - .86f * u * u,
                    47, .54f - .17f * u);
                half.sy *= side < 0 ? .68f : 1.14f;
                half.angle = side * (28 + 105 * u);
                half.alpha = 1 - Ease((u - .38f) / .62f);
            }
        }

        static void CoilWaterDrops(List<DrawSprite> list, Vector2 cap, float age, bool release, bool strong)
        {
            const float duration = .52f;
            if (age >= duration) return;
            int drops = release ? (strong?9:7) : 5;
            float travel = age / duration;
            for (int i = 0; i < drops; i++)
            {
                float direction = i - (drops - 1) * .5f;
                var drop = Draw(list, "body", TileKeys[5], age,
                    cap.x + direction * travel * .32f,
                    cap.y + (.9f + .07f * i) * travel - 1.4f * travel * travel,
                    46, ((strong?.23f:.17f) + .027f * (i % 3)) * (1 - travel * .30f));
                drop.angle = (i % 2 == 0 ? 1 : -1) * travel * 73;
                drop.alpha = 1 - Ease((travel - .55f) / .45f);
            }
        }

        // Keep both ends tied to the model. Bend the middle of the arc towards
        // the board on edge launches, including the samples used by each trail.
        Vector2 GeneratorArc(Vector2 from, Vector2 to, Vector2 bend, float u)
        {
            var middle = (from + to) * .5f;
            bend.x = Mathf.Clamp(bend.x, -.5f * middle.x, .5f * (columns - 1 - middle.x));
            bend.y = Mathf.Clamp(bend.y, -.5f * middle.y, .5f * (rows - 1 - middle.y));
            return Vector2.Lerp(from, to, u) + bend * (4 * u * (1 - u));
        }

        static void GeneratorShadow(List<DrawSprite> list, Vector2 point, float age, float width, float arch)
        {
            var shade = WinterParticle(list, WinterArt.Shadow, age,
                point - Vector2.up * (.11f + .18f * arch), 46, width * 1.52f);
            shade.sy *= .73f;
            ColorEffect(shade, reelShadow, .64f * arch);
        }

        // A contracting rim marks the receiving cell just before the reserved
        // arrival. Sparks travel past the rim, leaving the new tile legible.
        void GeneratorPulse(List<DrawSprite> list, Vector2 center, float age, float size, Color tint)
        {
            if (age < -.12f || age >= .28f) return;
            float arrive = Ease(1 + age / .12f), release = Ease(age / .28f);
            float travel = ChapterFourReducedMotion ? .22f : 1;
            float width = size * (1.24f + travel * (.37f * (1 - arrive) + .75f * release));
            var rim = WinterParticle(list, WinterArt.Ring, age, center, 45, width);
            ColorEffect(rim, tint, .89f * arrive * (1 - release));
            if (age < 0 || ChapterFourReducedMotion) return;
            for (int i = 0; i < 4; i++)
            {
                float angle = .62f + i * Mathf.PI * .5f + .23f * release;
                var axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var p = center + axis * size * (.48f + (.44f + .14f * (i % 2)) * release);
                var spark = WinterParticle(list, WinterArt.Spark, age, p, 48, .54f - .21f * release);
                spark.angle = i * 14 + release * 52;
                spark.alpha = 1 - release;
            }
        }

        Vector2 PayloadPoint(ChapterEmission e,float u)
        {
            var start=new Vector2(e.sourceX,e.sourceY+(e.payload==ChapterPayload.Volt?.41f:.20f));
            if(e.payload==ChapterPayload.Pod)start=new Vector2(e.sourceX+.5f,e.sourceY+.5f)+PodSocket(e.socket);
            var end=new Vector2(e.x,e.y);
            var delta=end-start;
            float lift=.65f+Mathf.Min(1.5f,delta.magnitude*.19f);
            if (chapterNineGenerators && e.payload == ChapterPayload.Volt)
            {
                // Give all three sockets distinct paths instead of sending
                // the first and third Volts down the same side of the coil.
                var fan = new Vector2((e.socket - 1) * 1.04f, lift + (e.socket == 1 ? .33f : 0));
                return GeneratorArc(start, end, fan * (ChapterFourReducedMotion ? .18f : 1), u);
            }
            float side=(e.socket%2==0 ? -1 : 1)*Mathf.Min(.75f,.28f+.11f*Mathf.Abs(delta.y));
            return Vector2.Lerp(start,end,u)+new Vector2(side,lift)*(4*u*(1-u));
        }

        static void PodHead(List<DrawSprite> list, Vector2 pos, int socket, float scale, int order, float pitch = 0,
            bool madeForFlight = false, int sourceId = 0, float opacity = 1)
        {
            var rim=Draw(list,"chapterCut","podCollar",0,pos.x,pos.y,order,scale);
            rim.sy*=.92f;
            var seed=Draw(list,"body",TileKeys[socketColors[socket]],0,pos.x,pos.y+.015f,order+1,scale*.75f);
            seed.angle=socket%2==0?-12:10;
            rim.pieceId = seed.pieceId = sourceId;
            rim.alpha = seed.alpha = opacity;
            if (!madeForFlight) return;
            rim.angle = pitch;
            rim.sx *= .77f;
            seed.sx *= .58f;
            seed.sy *= 1.10f;
            seed.angle = pitch;
            var flash = Draw(list, "body", "collectionGlint", 0, pos.x - .10f, pos.y + .15f, order + 2, scale * .36f);
            ColorEffect(flash, new Color(1f, .91f, .71f), .69f);
        }

        void ChapterFlights(List<DrawSprite> list, BoardStep step,float time)
        {
            if(step.emissions==null)return;
            foreach(var e in step.emissions)
            {
                if(e.payload==ChapterPayload.StormBellStrike){StormBellStrike(list,e,time);continue;}
                if(ReservoirFlight(e.payload) || e.payload==ChapterPayload.BloomPower)continue;
                float elapsed=time-e.launch, duration=e.arrival-e.launch;
                bool voltRelease = ChapterEightGeneratorEffects && e.payload == ChapterPayload.Volt;
                bool coil = chapterNineGenerators && voltRelease;
                if (coil)
                {
                    if (elapsed < .14f && elapsed >= -.12f)
                        GeneratorPulse(list, PayloadPoint(e, 0), elapsed * (elapsed > 0 ? 2 : 1), .78f, aqua);
                    GeneratorPulse(list, new Vector2(e.x, e.y), time - e.arrival, 1, rose);
                }
                if (voltRelease && elapsed < 0 && elapsed >= -.14f && time >= e.contact)
                {
                    // The charged cap extrudes each actual payload before its staggered launch.
                    var nozzle = PayloadPoint(e, 0);
                    float charge = Ease((elapsed + .14f) / .14f);
                    float size = Mathf.Lerp(.25f, .72f, charge);
                    var primed = Draw(list, "body", "volt", time, nozzle.x, nozzle.y - .16f * (1 - charge), 49, size);
                    primed.pieceId = e.targetId;
                    primed.alpha = charge;
                }
                if(elapsed<0 || elapsed>duration+(StrongObstacleFeedback?.70f:.54f))continue;
                bool pod=e.payload==ChapterPayload.Pod, seeker=e.payload==ChapterPayload.Seeker;
                Color color=pod?podColors[e.socket]:seeker?brass:rose;
                if(time>=e.arrival)
                {
                    float age=time-e.arrival;
                    var landing=new Vector2(e.x,e.y);
                    if (coil)
                    {
                        // The arriving Volt stays whole. Kick a few facets out
                        // at the rim, clear of the settling body.
                        if (!ChapterFourReducedMotion)
                            Scatter(list, landing, age, e.targetId, voltChips, 6, 1.12f, .37f, .41f);
                        continue;
                    }
                    if(StrongObstacleFeedback)
                    {
                        Vector2 approach = (landing - PayloadPoint(e, .88f)).normalized;
                        if (voltRelease && ChapterFourReducedMotion)
                        {
                            ImpactRing(list, landing, age, .26f, .74f, rose);
                            continue;
                        }
                        MaterialBurst(list, landing, age, e.sourceId+31+e.socket,
                            pod ? metalChips : seeker ? jewelChips : voltChips, true, color,
                            step.emissions.Count > 8, direction: approach);
                        continue;
                    }
                    ImpactRing(list,landing,age,pod?.44f:.28f,pod?2.65f:1.12f,color);
                    Scatter(list,landing,age,e.sourceId+e.socket,pod?metalChips:seeker?jewelChips:voltChips,
                        pod?8:5,pod?1.52f:1.04f,pod?.28f:.23f,.54f);
                    continue;
                }
                float u=elapsed/duration;
                Vector2 head=PayloadPoint(e,u), prev=head;
                if(!coil && elapsed<.16f)ImpactRing(list,PayloadPoint(e,0),elapsed,.16f,.66f,color);
                if(StrongObstacleFeedback && elapsed<.22f && !(coil && ChapterFourReducedMotion))
                    Scatter(list,PayloadPoint(e,0),elapsed,e.sourceId+e.socket,
                        pod?metalChips:seeker?jewelChips:voltChips,4,.64f,.21f,.30f);
                // Taper along the same curve as the visible payload, including
                // flights crossing the gap between two board islands.
                int trailCount = voltRelease && ChapterFourReducedMotion ? 2 : 5;
                for(int i=1;i<=trailCount;i++)
                {
                    float past=Mathf.Max(0,u-i*.031f/duration);
                    Vector2 tail=PayloadPoint(e,past), span=prev-tail, mid=(prev+tail)*.5f;
                    if(span.sqrMagnitude>.0001f)
                    {
                        var ribbon=Draw(list,"primitive",SyrupStreamKey,elapsed,mid.x,mid.y,47);
                        ribbon.sx=span.magnitude+.026f; ribbon.sy=(StrongObstacleFeedback?.25f:.12f)*(1-i/6f);
                        ribbon.angle=Mathf.Atan2(span.y,span.x)*Mathf.Rad2Deg;
                        ColorEffect(ribbon,color,.86f*(1-i/6f));
                        if(StrongObstacleFeedback)
                        {
                            var core=Draw(list,"primitive",SyrupStreamKey,elapsed,mid.x,mid.y,48);
                            core.sx=ribbon.sx;core.sy=.37f*ribbon.sy;core.angle=ribbon.angle;
                            ColorEffect(core,Color.white,.72f*(1-i/6f));
                        }
                    }
                    prev=tail;
                    if(past<=0)break;
                }
                float arch=Mathf.Sin(Mathf.PI*u);
                if(pod)
                {
                    Vector2 heading = PayloadPoint(e, Mathf.Min(1, u + .04f)) - head;
                    float pitch = Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg - 90;
                    float size = StrongObstacleFeedback ? .48f + .30f * Ease(elapsed / .14f) : .55f;
                    PodHead(list, head, e.socket, size + .13f * arch, 49, pitch,
                        madeForFlight: StrongObstacleFeedback, sourceId: e.sourceId);
                }
                else if(seeker)
                    Draw(list,"body",GameplayRefreshArt.IdleBody(40),elapsed,head.x,head.y,49,PowerDisplayScale(40)*(.53f+.16f*arch),40);
                else
                {
                    float size = StrongObstacleFeedback ? .72f+.19f*Ease(u)+.37f*arch : .44f+.49f*Ease(u)+.27f*arch;
                    if (voltRelease) size = Mathf.Lerp(.72f, 1, Ease(u)) + (ChapterFourReducedMotion ? .10f : .52f) * arch;
                    if (coil) GeneratorShadow(list, head, elapsed, size, arch);
                    var bolt=Draw(list,"body","volt",elapsed,head.x,head.y,49,size);
                    if (voltRelease) bolt.pieceId = e.targetId;
                    if (!voltRelease || !ChapterFourReducedMotion) bolt.angle=26*arch*(e.socket%2==0?-1:1);
                }
            }
        }

        static void ArrivingVoltPose(float age, out float scale, out float squash)
        {
            float contact = Ease(Mathf.InverseLerp(0,.075f,age));
            float release = Ease(Mathf.InverseLerp(.075f,.27f,age));
            float spring = Mathf.Sin(Mathf.PI * release) * .10f;
            scale = Mathf.Lerp(.78f,1,contact) + spring;
            squash = .21f * Mathf.Sin(Mathf.PI * contact) * (1-release);
        }

        void GeneratedVoltPose(float age, out float scale, out float stretch)
        {
            float settle = Mathf.Clamp01(age / .27f);
            float rebound = Mathf.Sin(2 * Mathf.PI * settle) * (1 - settle);
            scale = 1 + (ChapterFourReducedMotion ? .04f : .16f) * rebound;
            stretch = ChapterFourReducedMotion ? 0 : -.28f * rebound;
        }

        static void VoltRefillFeedback(List<DrawSprite> list,int id,Vector2 point,Vector2 destination,
            float sinceLanding,bool inFlight)
        {
            if (inFlight)
            {
                for(int i=1;i<=3;i++)
                {
                    var glint=Draw(list,"body","collectionGlint",0,point.x,point.y+.20f*i,48,.46f-.08f*i);
                    glint.masked=true;
                    ColorEffect(glint,rose,.94f-.19f*i);
                }
            }
            else if (sinceLanding>=0 && sinceLanding<.54f)
            {
                ImpactRing(list,destination,sinceLanding,.34f,.93f,rose);
                Scatter(list,destination,sinceLanding,id,voltChips,7,.95f,.25f,.54f);
            }
        }

        static void LockerDoor(List<DrawSprite> list,float x,float y,float age)
        {
            if(age<0 || age>=.49f)return;
            float open=Ease(age/.09f)*(1-Ease((age-.26f)/.23f));
            var inside=Draw(list,"primitive","soilCrumb443",age,x,y,12);
            inside.sx=.64f; inside.sy=.79f; ColorEffect(inside,new Color(.11f,.25f,.24f),open);
            var door=Draw(list,"chapterCut","lockerDoor",age,x-.27f*open,y+.015f*open,13);
            door.sx=.63f*(1-.86f*open);door.sy=.74f;door.alpha=open;
        }
    }
}
