using System.Collections.Generic;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    public static class CoopArt
    {
        internal static readonly string[] Bodies = { "coop", "hen", "goldenegg", "feather" };
        internal static readonly string[] Cuts = { "coopRoof", "coopBeam", "coopLip", "coopStraw" };
        static readonly Dictionary<string,Sprite> sprites = new Dictionary<string,Sprite>();

        public static bool Has(string key) => key=="coop" || key=="hen" || key=="goldenegg" || key=="feather";
        public static Sprite Get(string key)
        {
            if (!Has(key)) return null;
            if (!sprites.TryGetValue(key,out var sprite) || !sprite)
                sprites[key] = sprite = Resources.Load<Sprite>("HOTR_ChapterTen/" + key);
            return sprite;
        }
    }

    public sealed partial class BoardPresentation
    {
        const float HenSize = .805f;
        const float SillY = -.412109375f; // Centre of the 45 px foreground strip on the 256 px house.
        static readonly Color NestWarmth = new Color(1,.70f,.14f);
        static readonly Color NestShade = new Color(.26f,.08f,.025f);

        // Power, match and tool timelines all report the same source cell.
        // Look up that cell in the timed tracks so back-to-back hits can
        // bounce the same hen again while its first egg is still airborne.
        float HenContactAge(Piece piece,float time)
        {
            float since = .31f;
            foreach (var track in history)
            {
                if (time<track.start || track.step.collections.Count==0) continue;
                float age = track.LocalAge(time);
                foreach (var c in track.step.collections)
                {
                    if (c.family!="goldenegg" || c.x!=piece.x || c.y!=piece.y) continue;
                    float t = age-c.launch;
                    if (t>=0 && t<since) since=t;
                }
            }
            return since;
        }

        void DrawCoop(List<DrawSprite> list,Piece piece,BoardStep step,float age,float time)
        {
            if (removals.TryGetValue(piece.id,out var gone) && age>=gone.time) return;
            if (creations.ContainsKey(piece.id))
            {
                // In 460 the chickens live inside a vault. Its panel must
                // finish taking the final hit before the nests are exposed.
                foreach (var r in step.removed)
                {
                    if (r.cause!="safe_open" || r.piece.family!="referencevault") continue;
                    var vault=ReferenceVaultAt?.Invoke(r.piece.x,r.piece.y);
                    if (age<r.time && piece.x>=r.piece.x && piece.x<r.piece.x+(vault?.width??ReferenceVaultWidth)
                        && piece.y>=r.piece.y && piece.y<r.piece.y+(vault?.height??ReferenceVaultHeight)) return;
                }
            }

            bool reduced = ChapterFourReducedMotion;
            float since = piece.occupied ? HenContactAge(piece,time) : .31f;
            float impulse = Mathf.Sin(Mathf.PI * Mathf.Clamp01(since/.16f));
            var house = Draw(list,"body","coop",time,piece.x,piece.y,10);
            house.pieceId=piece.id;
            house.masked=true;
            house.glow=.22f*impulse;
            float presence = piece.occupied ? 1 : 0;
            float lift=0, tilt=0;
            if (step?.kind=="coopShift")
            {
                // Do not pair source and destination indices. A single
                // occupied house can give way to thirteen, or vice versa.
                bool next = false;
                foreach (var after in step.after.pieces)
                    if (after.id==piece.id) { next=after.occupied; break; }
                if (next!=piece.occupied)
                {
                    float phase=Mathf.Clamp01(age / Mathf.Max(.001f,step.duration));
                    float delay=.06f*((piece.x+2*piece.y)%3);
                    float u=next ? (phase-.24f-delay)/.63f : (phase-delay)/.61f;
                    presence=next ? Ease(u) : 1-Ease(u);
                    float pop=Mathf.Sin(Mathf.PI*Mathf.Clamp01(u));
                    if (!reduced)
                    {
                        lift=pop*(next ? .13f : .07f);
                        tilt=pop*(next ? 9 : -8);
                    }
                    if (next && pop>.001f)
                    {
                        var light=WinterParticle(list,WinterArt.Shadow,age,new Vector2(piece.x,piece.y),11,.84f);
                        ColorEffect(light,NestWarmth,.71f*pop);
                        house.glow=.18f*pop;
                    }
                }
            }
            if (presence<=0) return;
            float rise=0, squash=0;
            if (!reduced && since<.31f)
            {
                float t=Mathf.Clamp01((since-.048f)/.256f);
                rise=4*t*(1-t);
                squash=Mathf.Sin(Mathf.Clamp01(since/.078f)*Mathf.PI);
                tilt+=-12*rise+7*squash;
            }
            float side=piece.x*2<columns-1 ? -1 : 1;
            float depth=reduced ? 1 : presence;
            float y=piece.y-.024f+.26f*rise-.068f*squash+lift-.23f*(1-depth);
            var hen=Draw(list,"body","hen",time,piece.x+.046f*rise*side,y,12);
            hen.sx=HenSize*side*(.66f+.34f*depth)* (1+.11f*squash-.035f*rise);
            hen.sy=HenSize*(.24f+.76f*depth)*(1-.16f*squash+.10f*rise);
            hen.angle=tilt*side;
            hen.alpha=reduced ? presence : Ease(presence*1.6f);
            hen.masked=true;
            hen.glow=.18f*impulse;
            // Keep the front rail in front of the hen as she ducks inside.
            Draw(list,"chapterCut","coopLip",time,piece.x,piece.y+SillY,13).masked=true;
        }

        static Vector2 EggPosition(Vector2 nest,Vector2 target,float u,float bend,bool reduced)
        {
            if (reduced) return Vector2.Lerp(nest,target,Ease(u));
            // First clear the sill. Ease into the long arc separately so
            // an egg from the bottom row remains readable at its source.
            float rise=Ease(u/.27f);
            float fly=Ease((u-.15f)/.85f);
            var start=nest+new Vector2(.18f*bend,.82f)*rise;
            var curve=new Vector2(bend,1.08f)*Mathf.Sin(fly*Mathf.PI);
            return Vector2.Lerp(start,target,fly)+curve;
        }

        void GoldenEggFlight(List<DrawSprite> list,GoalCollection c,Vector2 target,float age,float duration,bool dense)
        {
            if (age>=duration)
            {
                float end=(age-duration)/.23f;
                if (end>=1) return;
                var glint=WinterParticle(list,WinterArt.Spark,age,target,72,.72f+.42f*Ease(end));
                glint.uiOverlay=true;
                glint.alpha=1-Ease(end);
                return;
            }
            bool reduced=ChapterFourReducedMotion;
            int seed=c.x*41+c.y*13;
            var at=new Vector2(c.x+c.offsetX,c.y+c.offsetY);
            if (age<.55f)
            {
                NestBurst(list,at,age,seed,dense,reduced,false);
                if (age<.21f)
                {
                    float push=Ease(age/.21f);
                    var rim=WinterParticle(list,WinterArt.Ring,age,at,43,.54f+(reduced?.35f:.89f)*push);
                    ColorEffect(rim,BrassLight,.91f*(1-push));
                }
            }
            float u=Mathf.Clamp01(age/duration);
            float bend=(seed%2==0?1:-1)*(.51f+.12f*(seed%5));
            var pos=EggPosition(at,target,u,bend,reduced);
            float scale=(reduced ? .64f : .31f+.46f*Ease(u/.18f))*(1-.46f*Ease((u-.66f)/.34f));
            var egg=Draw(list,"body","goldenegg",age,pos.x,pos.y,70,scale);
            egg.uiOverlay=true;
            if (reduced) return;
            egg.angle=bend*18*Mathf.Sin(2*Mathf.PI*u);
            for (int i=1;i<=(dense?1:3);i++)
            {
                float previous=u-i*.068f;
                if (previous<=.12f) continue;
                var spark=WinterParticle(list,WinterArt.Spark,age,EggPosition(at,target,previous,bend,false),69,.41f-i*.073f);
                ColorEffect(spark,BrassLight,.96f-i*.18f);
                spark.uiOverlay=true;
            }
        }

        // Separate the house on the frame it leaves the model. The same
        // history track keeps the timber, straw and feathers in motion while
        // movable pieces fall into the newly opened bridge underneath.
        void BreakCoop(List<DrawSprite> list,Piece piece,float age,bool dense)
        {
            bool reduced=ChapterFourReducedMotion;
            float life=reduced ? .37f : .78f;
            if (age<0 || age>=life) return;
            var at=new Vector2(piece.x,piece.y);
            int seed=piece.id;
            float u=age/life, arc=u*(1-u), fade=1-Ease((u-.46f)/.54f);
            float travel=reduced ? .2f : dense ? .84f : 1;
            float side=(seed%2==0 ? 1 : -1);
            if (piece.occupied && age<.27f)
            {
                float hop=Ease(age/.27f);
                var hen=Draw(list,"body","hen",age,piece.x,piece.y-.024f+.59f*travel*hop,42,HenSize);
                if (piece.x*2<columns-1) hen.sx*=-1;
                hen.alpha=1-hop;
            }
            float drift=side*(.59f+.11f*(seed%6))*travel;
            var roofAt=at+new Vector2(drift*u,.3475f+travel*(5.8f*arc-2.2f*u*u));
            var roof=Draw(list,"chapterCut","coopRoof",age,roofAt.x,roofAt.y,50,.914f*(1-.47f*Ease(u)));
            roof.angle=drift*166*u;
            roof.alpha=fade;
            for (int i=-1;i<=1;i+=2)
            {
                float dx=.355f+travel*(1.12f+.09f*((seed+i)%4))*u*(2-u);
                float dy=-.065f+travel*((2.3f+side*i)*arc-2.5f*u*u);
                var beam=Draw(list,"chapterCut","coopBeam",age,at.x+i*dx,at.y+dy,48,.141f);
                beam.angle=-i*232*travel*u;
                beam.alpha=fade;
            }
            var sill=Draw(list,"chapterCut","coopLip",age,at.x-.55f*drift*u,at.y+SillY-2.48f*u*u*travel,47,1-.66f*Ease(u));
            sill.angle=-drift*145*u;
            sill.alpha=fade;
            NestBurst(list,at,age,seed,dense,reduced,true);
        }

        static void NestBurst(List<DrawSprite> list,Vector2 at,float age,int seed,bool dense,bool reduced,bool release)
        {
            int count=reduced ? 2 : release ? (dense ? 4 : 8) : dense ? 3 : 5;
            float travel=reduced ? .28f : dense ? .82f : 1;
            for (int i=0;i<count;i++)
            {
                bool feather=i%3==0;
                int phase=(seed*17+23*i)&31;
                float life=(release?.68f:.47f)+.002f*phase;
                float u=age/life;
                if (u>=1) continue;
                float sign=((seed+i)&1)==0 ? 1 : -1;
                float dx=sign*(.42f+.04f*phase)*u*(2-u);
                float dy=u*((feather ? 4.9f : 2.8f)+.033f*phase-(feather ? 5.2f : 4.2f)*u);
                float spin=sign*u*(155+phase*6);
                if (feather)
                {
                    float flutter=Mathf.Sin(12*u+phase);
                    dx+=.19f*u*flutter;
                    spin+=31*flutter;
                }
                var pos=at+new Vector2(sign*.14f,-.13f)+travel*new Vector2(dx,dy);
                float size=feather ? .33f+.004f*phase : .16f+.004f*phase;
                float alpha=1-Ease((u-.56f)/.44f);
                if (feather && !dense && !reduced)
                {
                    var shade=WinterParticle(list,WinterArt.Shadow,age,pos+Vector2.down*(.08f+.16f*Mathf.Sin(Mathf.PI*u)),46,size*1.5f);
                    shade.sy=.64f*size;
                    ColorEffect(shade,NestShade,.70f*alpha);
                }
                var chip=feather ? Draw(list,"body","feather",age,pos.x,pos.y,50,size)
                    : i%3==1 ? Draw(list,"chapterCut","coopStraw",age,pos.x,pos.y,49,size*1.27f)
                    : WinterParticle(list,WinterArt.Gilt,age,pos,49,size);
                chip.angle=travel*spin;
                chip.alpha=alpha;
            }
        }
    }
}
