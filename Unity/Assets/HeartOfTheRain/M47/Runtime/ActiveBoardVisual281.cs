using System;
using System.Collections.Generic;
using HeartOfTheRain.M46;
using UnityEngine;

namespace HeartOfTheRain.M47 {
    // The tray and full-cell mask share the resolved level's playable cells.
    public sealed class ActiveBoardVisual281 : IDisposable {
        const int Cell = 64, Border = 15, RimWidth = 10;
        [Flags]
        enum SharedEdge { None = 0, Left = 1, Right = 2, Bottom = 4, Top = 8 }

        static BoardPaint paint;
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
            var skin = paint ?? (paint = new BoardPaint());
            var used = new HashSet<int>();
            foreach(var c in level.activeCells) {
                if(c == null || c.x < 0 || c.x >= level.columns || c.y < 0 || c.y >= level.rows ||
                    !used.Add(c.y * level.columns + c.x))
                    throw new ArgumentException("Invalid playable board cell",nameof(level));
            }

            foreach (var c in level.activeCells) {
                int left=Border+c.x*Cell,bottom=Border+c.y*Cell;
                AddRimDistance(distance,width,left,bottom);
                int index = c.y * level.columns + c.x;
                var shared = SharedEdge.None;
                if (c.x > 0 && used.Contains(index - 1)) shared |= SharedEdge.Left;
                if (c.x + 1 < level.columns && used.Contains(index + 1)) shared |= SharedEdge.Right;
                if (c.y > 0 && used.Contains(index - level.columns)) shared |= SharedEdge.Bottom;
                if (c.y + 1 < level.rows && used.Contains(index + level.columns)) shared |= SharedEdge.Top;
                var face = skin.Face(shared, (c.x + c.y) % 2 != 0);
                for(int y=0;y<Cell;y++) {
                    int offset=(bottom+y)*width+left;
                    Array.Copy(face,y*Cell,surface,offset,Cell);
                    Array.Fill(mask,new Color32(255,255,255,255),offset,Cell);
                }
            }
            for(int y=0;y<height;y++)for(int x=0;x<width;x++) {
                int index=y*width+x;
                if(distance[index]>0&&distance[index]<=RimWidth*RimWidth)
                    surface[index]=skin.Rim(Mathf.Sqrt(distance[index]),y/(float)(height-1));
            }
            Surface=Build(surface,width,height,"Active board tray");
            Mask=Build(mask,width,height,"Playable cell mask");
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

        sealed class BoardPaint {
            // The 512px source bevel spans four texels at the tray's 64px cell resolution.
            const float PaintedBevelWidth = 4f, SharedBevelScale = .30f, BlendSpan = 8f;
            const float CompressedBevelWidth = PaintedBevelWidth * SharedBevelScale;
            const int EdgeSamples = 4;
            // Bronze sampled from the painted Frost Trellis rails.
            static readonly Color RimShadow = new Color32(86, 54, 36, 255);
            static readonly Color RimBronze = new Color32(154, 96, 62, 255);
            static readonly Color RimHighlight = new Color32(210, 160, 112, 255);
            readonly Color32[][] cellFaces = new Color32[32][];
            readonly Color32[] trim = new Color32[(RimWidth*2+1)*128];
            readonly Texture2D cell = Load("Board_Cell");
            readonly Texture2D backplate = Load("Board_Backplate");

            public BoardPaint() {
                var frame = Load("Board_GoldFrame");
                // Follow the irregular mask with a strip of the painted frame.
                // The rectangular sample prefab never defines a playable cell.
                for(int y=0;y<128;y++)for(int x=0;x<=RimWidth*2;x++) {
                    float height = Mathf.Lerp(.12f,.88f,y/127f);
                    float distance = x/(RimWidth*2f);
                    var gold = frame.GetPixelBilinear(Mathf.Lerp(.078f,.012f,distance),height);
                    var under = backplate.GetPixelBilinear(.07f,height);
                    // Keep the painted bevel shading and define the outer edge over bright scenery.
                    float tone = Mathf.InverseLerp(.15f,.92f,Color.Lerp(under,gold,gold.a).grayscale);
                    var color = Color.Lerp(RimShadow,RimBronze,Mathf.InverseLerp(0,.60f,tone));
                    color = Color.Lerp(color,RimHighlight,Mathf.InverseLerp(.60f,1,tone));
                    float outerBevel = Mathf.InverseLerp(.70f,.94f,distance);
                    color = Color.Lerp(color,RimShadow,Mathf.SmoothStep(0,.82f,outerBevel));
                    color.a = .92f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.82f,1,distance)));
                    trim[y*(RimWidth*2+1)+x] = color;
                }
            }

            public Color32[] Face(SharedEdge shared, bool shaded) {
                int variant = (int)shared * 2 + (shaded ? 1 : 0);
                if (cellFaces[variant] != null) return cellFaces[variant];

                var pixels = new Color32[Cell * Cell];
                bool left = (shared & SharedEdge.Left) != 0;
                bool right = (shared & SharedEdge.Right) != 0;
                bool bottom = (shared & SharedEdge.Bottom) != 0;
                bool top = (shared & SharedEdge.Top) != 0;
                for (int y = 0; y < Cell; y++) {
                    var underside = backplate.GetPixelBilinear(.5f, Mathf.Lerp(.25f, .75f, (y + .5f) / Cell));
                    underside.a = 1;
                    int rows = SamplesForPixel(y, bottom, top);
                    for (int x = 0; x < Cell; x++) {
                        int columns = SamplesForPixel(x, left, right);
                        var color = Color.clear;
                        for (int row = 0; row < rows; row++) {
                            float v = FaceCoordinate(y + (row + .5f) / rows, bottom, top);
                            for (int column = 0; column < columns; column++) {
                                float u = FaceCoordinate(x + (column + .5f) / columns, left, right);
                                var face = cell.GetPixelBilinear(u, v);
                                color += Color.Lerp(underside, face, face.a);
                            }
                        }
                        color /= rows * columns;
                        color.a = 1;
                        if (shaded) color = Color.Lerp(color, underside, .12f);
                        pixels[y * Cell + x] = color;
                    }
                }
                return cellFaces[variant] = pixels;
            }

            // Average the compressed painted edge over the output texel to retain subpixel detail.
            static int SamplesForPixel(int pixel, bool sharedLow, bool sharedHigh) {
                bool nearLow = sharedLow && pixel < CompressedBevelWidth;
                bool nearHigh = sharedHigh && Cell - 1 - pixel < CompressedBevelWidth;
                return nearLow || nearHigh ? EdgeSamples : 1;
            }

            static float FaceCoordinate(float position, bool sharedLow, bool sharedHigh) {
                if (sharedLow && position < BlendSpan)
                    position = SourceEdgeDistance(position);
                else if (sharedHigh && Cell - position < BlendSpan)
                    position = Cell - SourceEdgeDistance(Cell - position);
                return position / Cell;
            }

            static float SourceEdgeDistance(float distance) {
                if (distance <= CompressedBevelWidth) return distance / SharedBevelScale;
                float blend = Mathf.InverseLerp(CompressedBevelWidth, BlendSpan, distance);
                return Mathf.Lerp(PaintedBevelWidth, BlendSpan, blend);
            }

            static Texture2D Load(string name) {
                var texture = Resources.Load<Texture2D>(GameplayRefreshArt.Root+"Board/"+name);
                if(!texture||!texture.isReadable)throw new InvalidOperationException("Missing readable board artwork: "+name);
                return texture;
            }

            public Color32 Rim(float distance,float height) =>
                trim[Mathf.RoundToInt(height*127)*(RimWidth*2+1)+Mathf.Clamp(Mathf.RoundToInt(distance*2),0,RimWidth*2)];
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
