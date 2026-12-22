using System.Collections.Generic;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    public sealed partial class BoardPresentation
    {
        const float WinterTail = .94f;
        const float RollInSeconds = BoardPlayback.BlueprintWindingSeconds;
        static readonly Color SnowShade = new Color(.035f,.15f,.32f);
        static readonly Color ColdEdge = new Color(.25f,.79f,1);
        static readonly Color BrassLight = new Color(1,.82f,.34f);

        static void WinterShadow(List<DrawSprite> list, Vector2 center, float width, float height, float alpha, int order)
        {
            var shadow = WinterParticle(list,WinterArt.Shadow,0,center,order,width);
            shadow.sy = height;
            ColorEffect(shadow,SnowShade,alpha);
        }

        // Assemble the base, then lift the face above it. Both slices converge
        // to the original sprite coordinates before the settled pose takes over.
        void DrawSnowBirth(List<DrawSprite> list,Vector2 at,float age)
        {
            if (ChapterFourReducedMotion || age >= .295f)
            {
                var body = Draw(list,"body","snow_figure",age,at.x,at.y,8,.97f);
                body.masked = true;
                body.alpha = Ease(age/.2f);
                return;
            }
            float baseRise = Ease((age-.038f)/.136f);
            float headRise = Ease((age-.123f)/.128f);
            float settle = Mathf.Sin(Mathf.PI * Mathf.Clamp01((age-.186f)/.109f));
            float width = .97f * (.47f+.53f*baseRise-.045f*settle);
            float height = .97f * 73/128 * baseRise;
            float foot = at.y-.485f;
            if (baseRise > 0)
                Crop(list,"snow_figure",new Rect(at.x-width*.5f,foot,width,height),8,0,0,128,73).alpha = baseRise;
            if (headRise <= 0) return;
            float top = foot + .97f*65/128;
            float headHeight = .97f*63/128 * headRise + .064f*settle;
            float headWidth = .97f*66/128 * (.68f+.32f*headRise);
            Crop(list,"snow_figure",new Rect(at.x-headWidth*.5f+.0075f,top,headWidth,headHeight),9,
                32,65,98,128).alpha = headRise;
        }

        static void SnowFormation(List<DrawSprite> list,Vector2 at,float age,int seed,bool dense,bool reduced)
        {
            if (age >= .55f) return;
            float lift = Ease(age/.2f);
            float clear = 1 - Ease((age-.12f)/.225f);
            if (clear > 0)
            {
                WinterShadow(list,at+Vector2.down*.34f,.92f,.27f,.5f*clear,9);
                for (int i=-1;i<=1;i++)
                {
                    float d = i*(.16f+.285f*lift);
                    var center = at + new Vector2(d, -.33f + lift*(.33f-.08f*Mathf.Abs(i)));
                    float size = (i==0 ? .8f : .52f) * (.44f+.65f*Mathf.Sin(Mathf.Min(1,age/.32f)*Mathf.PI));
                    var puff = WinterParticle(list,WinterArt.Puff,age,center,44,size);
                    puff.sy *= .65f;
                    puff.angle = -i*39*lift;
                    puff.alpha = clear * (reduced ? .36f : .92f);
                }
            }
            if (reduced) return;
            int count = dense ? 3 : 7;
            for (int i=0;i<count;i++)
            {
                float u = (age-.022f*(i%4))/.43f;
                if (u<=0 || u>=1) continue;
                float angle = 6.283185f*i/count + u*4.5f + seed;
                float radius = .61f - .24f*Ease(u);
                var center = at + new Vector2(radius*Mathf.Cos(angle),-.35f+u*.97f+.11f*Mathf.Sin(angle));
                float glow = Mathf.Sin(Mathf.PI*u);
                var mote = WinterParticle(list,i%2==0?WinterArt.Spark:WinterArt.Flake,age,center,
                    Mathf.Sin(angle)<0?7:45,(.14f+FrostNoise(seed+i)*.15f)*glow);
                mote.angle = u*180;
            }
        }

        // Preserve the silhouette of the wool cap, mitten and carrot. The
        // heaviest pieces spin more slowly and separate above the powder.
        static void SnowmanParts(List<DrawSprite> list,Vector2 center,float age,int seed,bool dense,bool reduced)
        {
            int count = reduced || dense ? 2 : 4;
            int sign = (seed&1)==0 ? 1 : -1;
            for (int i=0;i<count;i++)
            {
                float t = age-.03f-.016f*i;
                float life = reduced ? .265f : i==0 ? .76f : .64f;
                if (t<0 || t>=life) continue;
                float u = t/life;
                int side = i%2==0 ? sign : -sign;
                float height = i==0 ? .28f : i==1 ? -.018f : i==2 ? .11f : -.12f;
                float rise = i==0 ? 5.2f : i==1 ? 3.6f : i==2 ? 2.45f : 1.65f;
                float drift = side*(i==0 ? 1.77f : 2.55f+FrostNoise(seed+i)*1.6f);
                float size = i==0 ? .54f : i==1 ? .285f : i==2 ? .205f : .255f;
                float lift = t*(rise-10.1f*t);
                Vector2 delta = new Vector2(drift*t/(1+.53f*t),lift);
                var p = center + new Vector2(i==1 ? side*.29f : 0,height) + delta*(reduced ? .24f : 1);
                float fade = 1-Ease((u-.64f)/.36f);
                if (!reduced && i==0)
                    WinterShadow(list,p+Vector2.down*(.16f+.26f*Mathf.Max(lift,0)),size*1.25f,size*.6f,.68f*fade,47);
                var part = Draw(list,"chapterCut",SnowmanChips[i],age,p.x,p.y,51,size);
                part.angle = -side*(reduced ? 24 : i==0 ? 250 : 445)*u;
                part.sx *= .84f+.16f*Mathf.Cos(8*u);
                part.alpha = fade;
            }
        }

        static void ScatterWinterPieces(List<DrawSprite> list,Vector2 at,float age,int seed,bool paper,bool dense,
            bool reduced,int count)
        {
            float phase = FrostNoise(seed)*Mathf.PI*2;
            for (int i=0;i<count;i++)
            {
                float t = age-.018f*(i%4);
                float v = FrostNoise(seed+17*i);
                float life = reduced ? .23f : .56f+.21f*v;
                if (t<0 || t>=life) continue;
                float u = t/life;
                float angle = phase+2.39996f*i;
                var dir = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                float lateral = dir.x*(2.9f+v*1.8f);
                float upward = dir.y*2.85f+2.46f;
                // Keep low-edge impacts on screen through the first arc.
                if (at.y<1) upward = Mathf.Max(1.45f,upward);
                var p = at + dir*.13f + new Vector2(lateral*t/(1+.48f*t),t*(upward-8.6f*t))*(reduced ? .31f : 1);
                int type = paper ? (i%2==0 ? WinterArt.Paper : WinterArt.Gilt) :
                    (i%3==0 ? WinterArt.Puff : i%3==1 ? WinterArt.Ice : WinterArt.Flake);
                float size = (paper ? .265f : .34f) * (.6f+.58f*v) * (i<3 ? 1.15f : .74f);
                float alpha = 1-Ease((u-.53f)/.47f);
                if (i<2 && !dense && !reduced)
                    WinterShadow(list,p+Vector2.down*(.08f+.16f*Mathf.Sin(Mathf.PI*u)),size*1.45f,size*.7f,.73f*alpha,46);
                var chip = WinterParticle(list,type,age,p,49,size);
                chip.angle = (i%2==0?1:-1)*u*(reduced?30:300) + angle*57.296f;
                chip.sx *= .65f+.35f*Mathf.Abs(Mathf.Cos(i+u*7.7f));
                chip.alpha = alpha;
            }
        }

        static void EjectPin(List<DrawSprite> list,Vector2 at,Vector2 normal,float age,int seed,bool reduced)
        {
            float life = reduced ? .27f : .77f;
            if (age >= life) return;
            float u = age/life;
            int side = (seed&1)==0 ? 1 : -1;
            float vx = normal.x*2.15f+side*(1.55f+1.4f*FrostNoise(seed));
            float rise = 4.65f+normal.y*1.05f+1.4f*FrostNoise(seed+11);
            float elevation = Mathf.Sin(Mathf.PI*u);
            float reach = reduced ? .25f : 1;
            var center = at+new Vector2(vx*age,age*(rise-age*11.7f))*reach;
            float fade = 1-Ease((u-.71f)/.29f);
            float width = .43f + (reduced ? .04f : .325f)*elevation;
            var shadow = center+new Vector2(.1f,-.1f-.62f*elevation)*reach;
            WinterShadow(list,shadow,width*1.67f,width*.83f,.77f*fade,46);
            var pin = Draw(list,"body","blueprint_pin",age,center.x-.035f,center.y-.035f,52,width);
            pin.sx *= .54f+.46f*Mathf.Abs(Mathf.Cos(u*8.6f));
            pin.angle = side*u*(reduced ? 30 : 467);
            pin.alpha = fade;
            if (!reduced && age<.35f)
            {
                var spark = WinterParticle(list,WinterArt.Spark,age,center+new Vector2(-.12f,.1f),53,.41f);
                spark.alpha = Mathf.Sin(Mathf.PI*age/.35f);
            }
        }

        static void ReleaseBlueprint(List<DrawSprite> list,BlueprintDefinition sheet,float age,bool reduced)
        {
            if (age < 0 || reduced || age >= .8f) return;
            Vector2 origin = new Vector2(sheet.x+(sheet.width-1)*.5f,sheet.y+(sheet.height-1)*.5f);
            float wound = Ease(age/RollInSeconds);
            float t = Mathf.Max(0,age-RollInSeconds);
            float arc = Mathf.Clamp01(t/.59f);
            // The paper closes from both horizontal edges. After they meet,
            // the bound pair lifts, tips and drops independently of the board.
            float tilt = (sheet.x == 0 ? 1 : -1)*Mathf.Min(36,65f/sheet.width)*Ease(t/.49f);
            float rad = tilt*Mathf.Deg2Rad;
            var axis = new Vector2(Mathf.Cos(rad),Mathf.Sin(rad));
            var normal = new Vector2(-axis.y,axis.x);
            var center = origin + new Vector2(t*tilt*.023f, t*(16.9f-54*t));
            float fade = 1-Ease((arc-.61f)/.39f);
            float zoom = 1 + .18f*Mathf.Sin(arc*Mathf.PI);
            float diameter = (.29f+.31f*wound)*Ease(age/.046f)*zoom;
            float offset = .5f*(sheet.height*(1-wound)+diameter*.96f*wound);
            if (diameter < .002f) return;
            for (int i=-1;i<=1;i+=2)
            {
                float length = sheet.width*zoom;
                var point = center+normal*(offset*i);
                if (sheet.cells?.Length > 0 && wound < 1)
                {
                    // Follow the changing paper edge up to the join, then
                    // let the wound pair lift away at full width.
                    int row = Mathf.Clamp(Mathf.FloorToInt(point.y+.5f),sheet.y,sheet.y+sheet.height-1);
                    int left = sheet.x, right = sheet.x+sheet.width-1;
                    while (left<=right && !sheet.Contains(left,row)) left++;
                    while (right>=left && !sheet.Contains(right,row)) right--;
                    if (left>right) continue;
                    length = right-left+1;
                    point.x = (left+right)*.5f;
                }
                float lift = .09f+.83f*Mathf.Sin(arc*Mathf.PI);
                var shadow = WinterParticle(list,WinterArt.Shadow,age,point+Vector2.down*lift,38,length*1.52f);
                shadow.sy = diameter*1.85f;
                shadow.angle = tilt;
                ColorEffect(shadow,SnowShade,.86f*fade);
                var roll = Draw(list,"primitive",ChapterNineArtwork.Roller,age,point.x,point.y,40);
                roll.sx = length;
                roll.sy = 8*diameter;
                roll.angle = tilt;
                roll.alpha = fade;
                var glint = point+axis*(i*(wound-.5f)*length*.94f);
                var star = WinterParticle(list,WinterArt.Spark,age,glint,41,.63f);
                star.alpha = fade*(1-Ease(t/.18f));
            }
        }

        void DrawWinterImpacts(List<DrawSprite> list, BoardStep step, float time, float leadIn)
        {
            if (step.winterChanges == null) return;
            bool reduced = ChapterFourReducedMotion;
            int beats = step.winterChanges.Count;
            bool dense = beats > 7;
            foreach (var e in step.winterChanges)
            {
                float age = time - Mathf.Max(e.time,leadIn);
                if (age<0 || age>=WinterTail) continue;
                if (e.kind == "unroll")
                {
                    if (sheets != null) ReleaseBlueprint(list,sheets[e.sheet].definition,age,reduced);
                    continue;
                }
                var at = new Vector2(e.x,e.y);
                int seed = e.y*193+e.x*41+e.index*17;
                if (e.kind == "grow")
                {
                    SnowFormation(list,at,age,seed,dense,reduced);
                    continue;
                }
                bool pin = e.kind=="pin";
                if (pin)
                {
                    if (sheets==null) continue;
                    at = sheets[e.sheet].centers[e.index];
                    EjectPin(list,at,sheets[e.sheet].outward[e.index],age,seed,reduced);
                }
                else if (e.kind=="snowman")
                    SnowmanParts(list,at,age,seed,dense,reduced);

                // Keep the first accented chunks legible, with a bounded
                // amount of finer material when a whole row is hit.
                int count = reduced ? 2 : Mathf.Clamp(112/beats,2,pin ? 7 : 11);
                ScatterWinterPieces(list,at,age,seed,pin,dense,reduced,count);
                if (age < .24f)
                {
                    float expand = Ease(age/.24f);
                    var rim = WinterParticle(list,WinterArt.Ring,age,at,43,.38f+expand*(reduced ? .46f : 1.16f));
                    ColorEffect(rim,pin ? BrassLight : ColdEdge,(1-expand)*(reduced ? .48f : .91f));
                    var star = WinterParticle(list,WinterArt.Spark,age,at,44,.53f+.56f*expand);
                    star.angle = seed%71;
                    star.alpha = (1-expand)*(reduced ? .5f : 1);
                }
            }
        }
    }
}
