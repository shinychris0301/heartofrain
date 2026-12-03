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
        static readonly int[] socketColors = { 2, 4, 1, 5 };
        static readonly Color sandstone = new Color(1f,.83f,.56f);
        static readonly Color brass = new Color(1f,.82f,.37f);
        static readonly Color rose = new Color(1f,.40f,.73f);
        static readonly Color aqua = new Color(.40f,.98f,.90f);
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
            int count, float reach, float size, float duration)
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
                var chip=Draw(list,"chapterCut",art[(i+seed)%art.Length],age,x,y,46+i%2,s);
                chip.sx*=.76f+.24f*Mathf.Abs(Mathf.Cos(5*u+i));
                chip.angle=a*Mathf.Rad2Deg+(i%2==0?1:-1)*(180+37*(i%6))*u;
                chip.alpha=1-Ease((u-.58f)/.42f);
            }
        }

        static void ChapterImpact(List<DrawSprite> list, Damage hit, float age)
        {
            if (age < 0 || age >= .92f) return;
            int seed=hit.id+3*hit.beforeHP;
            var p=new Vector2(hit.x,hit.y);
            bool last=hit.afterHP==0;
            switch(hit.family)
            {
                case "ironseal":
                    ImpactRing(list,p,age,.22f,.75f,brass);
                    Scatter(list,p,age,seed,knightChips,5,.95f,.25f,.59f);
                    break;
                case "sculpture":
                    ImpactRing(list,p,age,.24f,last?1.45f:.95f,sandstone);
                    Scatter(list,p,age,seed,stoneChips,last?13:7,last?1.75f:1.10f,last?.35f:.26f,last?.89f:.67f);
                    break;
                case "launcher":
                    p+=new Vector2(.5f,.5f);
                    if(last)
                    {
                        ImpactRing(list,p,age,.35f,1.9f,brass);
                        Scatter(list,p,age-.28f,seed,metalChips,10,1.72f,.35f,.64f);
                    }
                    else
                    {
                        p+=PodSocket(4-hit.afterHP);
                        ImpactRing(list,p,age,.31f,.94f,podColors[4-hit.afterHP]);
                        Scatter(list,p,age,seed,metalChips,3,.64f,.15f,.41f);
                    }
                    break;
                case "coil":
                    p.y += .41f;
                    ImpactRing(list, p, age, .32f, hit.beforeHP == 1 ? 1.45f : .81f, aqua);
                    CoilWaterDrops(list, p, age, hit.beforeHP == 1);
                    break;
                case "locker":
                    ImpactRing(list,p,age,.28f,.89f,aqua);
                    Scatter(list,p,age,seed,jewelChips,4,.72f,.17f,.48f);
                    break;
            }
        }

        static void CoilWaterDrops(List<DrawSprite> list, Vector2 cap, float age, bool release)
        {
            const float duration = .44f;
            if (age >= duration) return;
            int drops = release ? 5 : 3;
            float travel = age / duration;
            for (int i = 0; i < drops; i++)
            {
                float direction = i - (drops - 1) * .5f;
                var drop = Draw(list, "body", TileKeys[5], age,
                    cap.x + direction * travel * .37f,
                    cap.y + (.9f + .07f * i) * travel - 1.4f * travel * travel,
                    46, (.12f + .025f * (i % 3)) * (1 - travel * .30f));
                drop.angle = (i % 2 == 0 ? 1 : -1) * travel * 73;
                drop.alpha = 1 - Ease((travel - .55f) / .45f);
            }
        }

        static Vector2 PayloadPoint(ChapterEmission e,float u)
        {
            var start=new Vector2(e.sourceX,e.sourceY+(e.payload==ChapterPayload.Volt?.41f:.20f));
            if(e.payload==ChapterPayload.Pod)start=new Vector2(e.sourceX+.5f,e.sourceY+.5f)+PodSocket(e.socket);
            var end=new Vector2(e.x,e.y);
            var delta=end-start;
            float lift=.65f+Mathf.Min(1.5f,delta.magnitude*.19f);
            float side=(e.socket%2==0 ? -1 : 1)*Mathf.Min(.75f,.28f+.11f*Mathf.Abs(delta.y));
            return Vector2.Lerp(start,end,u)+new Vector2(side,lift)*(4*u*(1-u));
        }

        static void PodHead(List<DrawSprite> list, Vector2 pos, int socket, float scale, int order)
        {
            var rim=Draw(list,"chapterCut","podCollar",0,pos.x,pos.y,order,scale);
            rim.sy*=.92f;
            var seed=Draw(list,"body",TileKeys[socketColors[socket]],0,pos.x,pos.y+.015f,order+1,scale*.75f);
            seed.angle=socket%2==0?-12:10;
        }

        static void ChapterFlights(List<DrawSprite> list, BoardStep step,float time)
        {
            if(step.emissions==null)return;
            foreach(var e in step.emissions)
            {
                float elapsed=time-e.launch, duration=e.arrival-e.launch;
                if(elapsed<0 || elapsed>duration+.54f)continue;
                bool pod=e.payload==ChapterPayload.Pod, seeker=e.payload==ChapterPayload.Seeker;
                Color color=pod?podColors[e.socket]:seeker?brass:rose;
                if(elapsed>=duration)
                {
                    float age=elapsed-duration;
                    var landing=new Vector2(e.x,e.y);
                    ImpactRing(list,landing,age,pod?.44f:.28f,pod?2.65f:1.12f,color);
                    if(pod)Scatter(list,landing,age,e.sourceId+e.socket,metalChips,7,1.50f,.25f,.54f);
                    continue;
                }
                float u=elapsed/duration;
                Vector2 head=PayloadPoint(e,u), prev=head;
                // Taper along the same curve as the visible payload, including
                // flights crossing the gap between two board islands.
                for(int i=1;i<=5;i++)
                {
                    float past=Mathf.Max(0,u-i*.031f/duration);
                    Vector2 tail=PayloadPoint(e,past), span=prev-tail, mid=(prev+tail)*.5f;
                    if(span.sqrMagnitude>.0001f)
                    {
                        var ribbon=Draw(list,"primitive",SyrupStreamKey,elapsed,mid.x,mid.y,47);
                        ribbon.sx=span.magnitude+.026f; ribbon.sy=.12f*(1-i/6f);
                        ribbon.angle=Mathf.Atan2(span.y,span.x)*Mathf.Rad2Deg;
                        ColorEffect(ribbon,color,.86f*(1-i/6f));
                    }
                    prev=tail;
                    if(past<=0)break;
                }
                float arch=Mathf.Sin(Mathf.PI*u);
                if(pod)PodHead(list,head,e.socket,.55f+.13f*arch,49);
                else if(seeker)
                    Draw(list,"originalPower",Idle(40),elapsed,head.x,head.y,49,PowerDisplayScale(40)*(.53f+.16f*arch),40);
                else
                {
                    var bolt=Draw(list,"body","volt",elapsed,head.x,head.y,49,.44f+.49f*Ease(u)+.27f*arch);
                    bolt.angle=26*arch*(e.socket%2==0?-1:1);
                }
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
