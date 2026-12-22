using System.Collections.Generic;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    // One small resident page. All airborne pieces use the effect mesh batcher,
    // including the dark contact shadows that separate pale snow from its bed.
    internal static class WinterArt
    {
        internal const string Bank = "winterParticles";
        internal const int Ice = 0, Puff = 1, Shadow = 2, Ring = 3, Gilt = 4, Spark = 5, Flake = 6, Paper = 7;
        internal const int Size = 56;
        internal static readonly string[] Names = { "winterIce", "winterPuff", "winterShadow", "winterRing",
            "winterGilt", "winterSpark", "winterFlake", "winterPaper" };

        static float Coverage(float inside) => Mathf.Clamp01(.5f + 15 * inside);
        static Color Opacity(Color paint, float alpha)
        {
            paint.a = Mathf.Clamp01(alpha);
            return paint;
        }

        static Color Crystal(float x, float y, bool brass)
        {
            // Different planes carry the glint, the lit face and a deep bevel.
            float limit = Mathf.Max(Mathf.Abs(.86f*x+.25f*y)-.71f, Mathf.Abs(y-.24f*x)-.65f);
            limit = Mathf.Max(limit, Mathf.Max(-x-.94f*y-.89f, x+.85f*y-.95f));
            var bottom = brass ? new Color(.58f,.21f,.025f) : new Color(.09f,.38f,.76f);
            var side = brass ? new Color(1,.57f,.06f) : new Color(.26f,.74f,.99f);
            var face = brass ? new Color(1,.92f,.42f) : new Color(.85f,.98f,1);
            Color color = x + .24f*y > .37f ? side : y < .42f*x-.13f ? Color.Lerp(bottom,side,.48f) :
                y + .48f*x > .1f ? Color.white : face;
            if (limit > -.1f) color = y - x > .06f ? Color.white : bottom;
            return Opacity(color, Coverage(-limit));
        }

        static Color Shade(int shape, float x, float y)
        {
            if (shape == Ice || shape == Gilt) return Crystal(x, y, shape == Gilt);
            float r = Mathf.Sqrt(x*x + y*y);
            if (shape == Shadow)
                return Opacity(Color.white, Mathf.Pow(Mathf.Max(0,1-r*r),2));
            if (shape == Ring)
                return Opacity(Color.white, Mathf.Clamp01(1-Mathf.Abs(r-.84f)*12) +
                    .37f*Mathf.Clamp01(1-Mathf.Abs(r-.78f)*4.8f));
            if (shape == Paper)
            {
                float v = y + .24f*Mathf.Sin(3.9f*x);
                float border = Mathf.Min(.87f-Mathf.Abs(x), .28f-Mathf.Abs(v));
                var fiber = v>.09f ? new Color(1,.83f,.34f) :
                    Color.Lerp(new Color(.02f,.24f,.37f),new Color(.38f,.92f,1),.5f+.5f*Mathf.Sin(6*x));
                return Opacity(fiber,Coverage(border));
            }
            if (shape == Spark)
            {
                if (r >= 1) return Color.clear;
                float edge = .073f - Mathf.Abs(x*y) - .085f*r*r;
                return Opacity(Color.white, .7f*(1-r)*(1-r) + Coverage(edge)*Mathf.Clamp01(3*(.98f-r)));
            }
            float angle = Mathf.Atan2(y,x);
            if (shape == Flake)
            {
                float spoke = Mathf.Cos(6*angle);
                float d = (.21f + .70f * Mathf.Pow(Mathf.Max(spoke,0),3)) - r;
                float alpha = Coverage(d);
                return Opacity(d > .12f ? Color.white : new Color(.34f,.83f,1), alpha);
            }
            // Rounded, scalloped snow clumps with an ice-blue underside.
            float radius = .8f + .07f*Mathf.Sin(angle*5) + .065f*Mathf.Sin(angle*3+.4f);
            float fill = radius-r;
            float light = Mathf.Clamp01(.58f - .37f*x + .63f*y + .52f*fill);
            Color c = Color.Lerp(new Color(.13f,.54f,.91f), new Color(.92f,.99f,1),light);
            if (fill < .09f && y < .26f) c = Color.Lerp(c, new Color(.03f,.32f,.65f),.52f);
            return Opacity(c,Coverage(fill));
        }

        internal static Texture2D Create()
        {
            int width = Size*Names.Length;
            var page = new Texture2D(width,Size,TextureFormat.RGBA32,false)
                { name=Bank, wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear };
            var pixels = new Color32[width*Size];
            for (int shape=0;shape<Names.Length;shape++)
            for (int y=0;y<Size;y++)
            for (int x=0;x<Size;x++)
                pixels[y*width+shape*Size+x] = Shade(shape,(x+.5f)*2/Size-1,(y+.5f)*2/Size-1);
            page.SetPixels32(pixels);
            page.Apply(false,true);
            return page;
        }
    }

    public sealed partial class BoardPresentation
    {
        static DrawSprite WinterParticle(List<DrawSprite> list,int shape,float age,Vector2 point,int order,float width)
        {
            return Draw(list,WinterArt.Bank,WinterArt.Names[shape],age,point.x,point.y,order,width,shape);
        }
    }
}
