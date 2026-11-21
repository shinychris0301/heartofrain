using System;
using System.Collections.Generic;
using HeartOfTheRain.M46;
using UnityEngine;

namespace HeartOfTheRain.M47 {
    // The tray and full-cell mask share the resolved level's playable cells.
    public sealed class ActiveBoardVisual281 : IDisposable {
        const int Cell = 64, Border = 15, RimWidth = 10;
        static readonly Color32[] LightCell = BuildCell(148, 184, 189);
        static readonly Color32[] ShadeCell = BuildCell(143, 179, 184);
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        public readonly Sprite Surface, Mask;

        public ActiveBoardVisual281(LevelData level) {
            if(level==null||level.rows<3||level.columns<3||level.activeCells==null||level.activeCells.Length==0)
                throw new ArgumentException("Missing playable board geometry",nameof(level));
            int width = level.columns * Cell + Border * 2;
            int height = level.rows * Cell + Border * 2;
            var surface = new Color32[width * height];
            var mask = new Color32[width * height];
            var distance = new ushort[width * height];
            Array.Fill(distance,ushort.MaxValue);
            var used = new HashSet<int>();
            foreach(var c in level.activeCells) {
                if(c == null || c.x < 0 || c.x >= level.columns || c.y < 0 || c.y >= level.rows ||
                    !used.Add(c.y * level.columns + c.x))
                    throw new ArgumentException("Invalid playable board cell",nameof(level));
                int left=Border+c.x*Cell,bottom=Border+c.y*Cell;
                AddRimDistance(distance,width,left,bottom);
                var face=(c.x+c.y)%2==0?LightCell:ShadeCell;
                for(int y=0;y<Cell;y++) {
                    int offset=(bottom+y)*width+left;
                    Array.Copy(face,y*Cell,surface,offset,Cell);
                    Array.Fill(mask,new Color32(255,255,255,255),offset,Cell);
                }
            }
            for(int y=0;y<height;y++)for(int x=0;x<width;x++) {
                int index=y*width+x;
                if(distance[index]>0&&distance[index]<=RimWidth*RimWidth)
                    surface[index]=RimColor(Mathf.Sqrt(distance[index]),y/(float)(height-1));
            }
            Surface=Build(surface,width,height,"Active board tray");
            Mask=Build(mask,width,height,"Playable cell mask");
        }

        static Color32[] BuildCell(int red,int green,int blue) {
            var result=new Color32[Cell*Cell];
            const float center=(Cell-1)*.5f,corner=3f,inside=center-.65f-corner;
            var channel=new Color32(126,159,169,255);
            for(int y=0;y<Cell;y++)for(int x=0;x<Cell;x++) {
                float dx=Mathf.Abs(x-center)-inside,dy=Mathf.Abs(y-center)-inside;
                float edge=Mathf.Min(Mathf.Max(dx,dy),0)+new Vector2(Mathf.Max(dx,0),Mathf.Max(dy,0)).magnitude-corner;
                int bevel=Mathf.RoundToInt(Mathf.Clamp01((edge+2)/2)*(y>=center?-7:4));
                var enamel=new Color32((byte)(red+bevel),(byte)(green+bevel),(byte)(blue+bevel),255);
                result[y*Cell+x]=Color32.Lerp(channel,enamel,Mathf.Clamp01(.5f-edge));
            }
            return result;
        }

        static void AddRimDistance(ushort[] distance,int width,int left,int bottom) {
            for(int y=-RimWidth;y<Cell+RimWidth;y++) {
                int dy=Math.Max(0,Math.Max(-y,y-Cell+1));
                for(int x=-RimWidth;x<Cell+RimWidth;x++) {
                    int dx=Math.Max(0,Math.Max(-x,x-Cell+1));
                    int index=(bottom+y)*width+left+x;
                    int squared=dx*dx+dy*dy;
                    if(squared<distance[index])distance[index]=(ushort)squared;
                }
            }
        }

        static Color32 RimColor(float distance,float height) {
            if(distance<=2.2f)return new Color32(35,68,79,255);
            if(distance<=5.5f)return Color32.Lerp(new Color32(156,112,60,255),new Color32(237,199,127,255),height);
            if(distance<=7.8f)return new Color32(41,77,89,255);
            return new Color32(17,42,56,(byte)Mathf.RoundToInt(175*Mathf.Clamp01((RimWidth+.5f-distance)/2.7f)));
        }
        Sprite Build(Color32[] pixels, int width, int height, string name) {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) {
                name = name + " texture", filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels); texture.Apply(false, true); owned.Add(texture);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height),
                new Vector2(.5f, .5f), Cell, 0, SpriteMeshType.FullRect);
            sprite.name = name; sprite.hideFlags = HideFlags.HideAndDontSave; owned.Add(sprite);
            return sprite;
        }
        public void Dispose() {
            foreach(var item in owned) {
                if(!item)continue;
                if(Application.isPlaying)UnityEngine.Object.Destroy(item);
                else UnityEngine.Object.DestroyImmediate(item);
            }
            owned.Clear();
        }
    }
}
