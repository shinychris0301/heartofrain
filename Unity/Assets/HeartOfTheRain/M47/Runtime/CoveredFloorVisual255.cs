using System;
using System.Collections.Generic;
using HeartOfTheRain.M46;
using UnityEngine;

namespace HeartOfTheRain.M47 {
    // Optional floor-level geometry. Existing authored boards keep their PNGs.
    // Floor regions use connected presentation407; Soil keeps its authored art.
    // The board surface and mask retain the original 64-pixel cell pitch.
    public sealed class CoveredFloorVisual255 : IDisposable {
        const int CellSize=64,Border=15;
        const string FloorArt="HOTR_GameplayR2/Obstacles/Obstacle_CoveredFloor_RainSeal_R1";
        const string SoilArt="HOTR_Soil343/Soil_Cell";
        readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
        public readonly Sprite Surface,Mask,Tile;
        public CoveredFloorVisual255(LevelData level,bool includeBoardGraphics=true){
            if(level==null||level.columns<3||level.rows<3||level.activeCells==null)throw new ArgumentException("Invalid floor geometry");
            Tile=LoadTile(level,owned);
            if(!includeBoardGraphics)return;
            int width=level.columns*CellSize+Border*2,height=level.rows*CellSize+Border*2;
            var surface=new Color32[width*height];var mask=new Color32[width*height];
            var active=new HashSet<int>();foreach(var c in level.activeCells){
                if(c==null||c.x<0||c.x>=level.columns||c.y<0||c.y>=level.rows||!active.Add(c.y*level.columns+c.x))
                    throw new ArgumentException("Invalid active floor cell");
            }
            // Draw the rim as an expanded union, then cover interior seams with
            // the cell faces. Missing corners stay transparent.
            foreach(int extent in new[]{10,7,4,2}){
                Color32 color=extent==10?new Color32(17,35,48,255):extent==7?new Color32(54,81,104,255):extent==4?new Color32(169,160,139,255):new Color32(38,61,81,255);
                foreach(var c in level.activeCells)Rect(surface,width,height,Border+c.x*CellSize-extent,Border+c.y*CellSize-extent,CellSize+extent*2,CellSize+extent*2,color);
            }
            foreach(var c in level.activeCells){
                int left=Border+c.x*CellSize,bottom=Border+c.y*CellSize;
                bool even=(c.x+c.y)%2==0;
                int red=even?95:129,green=even?118:149,blue=even?142:170;
                for(int py=0;py<CellSize;py++)for(int px=0;px<CellSize;px++){
                    int tone=py>CellSize-8?5:py<5?-8:0;
                    if(px<3)tone+=3;else if(px>CellSize-6)tone-=5;
                    int index=(bottom+py)*width+left+px;
                    surface[index]=new Color32((byte)(red+tone),(byte)(green+tone),(byte)(blue+tone),255);
                    mask[index]=new Color32(255,255,255,255);
                }
            }
            Surface=SpriteFor(surface,width,height,"Covered floor board");
            Mask=SpriteFor(mask,width,height,"Covered floor mask");
        }
        internal static Sprite LoadTile(LevelData level,List<UnityEngine.Object> owned){
            if(ConnectedFloorSurface407.EnabledFor(level))return ConnectedFloorSurface407.CreateIcon(owned);
            bool revisedSoil=level.soilClearVersion443>0;
            int tilePixels=revisedSoil?256:CellSize;
            string tileArt=revisedSoil?"HOTR_Soil443/Soil_Icon_R2":level.soilMode?SoilArt:FloorArt;
            var tile=Resources.Load<Sprite>(tileArt);
            if(!tile||tile.texture.width!=tilePixels||tile.texture.height!=tilePixels||Math.Abs(tile.pixelsPerUnit-tilePixels)>.01f)
                throw new InvalidOperationException("Floor underlay art missing or not imported at the expected cell resolution: "+tileArt+
                    (tile?" ("+tile.texture.width+"x"+tile.texture.height+", PPU "+tile.pixelsPerUnit+")":" (sprite missing)"));
            return tile;
        }
        static void Rect(Color32[] pixels,int width,int height,int x,int y,int w,int h,Color32 color){
            for(int row=Math.Max(0,y);row<Math.Min(height,y+h);row++)
                for(int col=Math.Max(0,x);col<Math.Min(width,x+w);col++)pixels[row*width+col]=color;
        }
        Sprite SpriteFor(Color32[] pixels,int width,int height,string name){
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,false){name=name+" texture",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            texture.SetPixels32(pixels);texture.Apply(false,true);owned.Add(texture);
            var sprite=Sprite.Create(texture,new Rect(0,0,width,height),new Vector2(.5f,.5f),CellSize,0,SpriteMeshType.FullRect);
            sprite.name=name;sprite.hideFlags=HideFlags.HideAndDontSave;owned.Add(sprite);return sprite;
        }
        public void Dispose(){
            foreach(var asset in owned){if(!asset)continue;if(Application.isPlaying)UnityEngine.Object.Destroy(asset);else UnityEngine.Object.DestroyImmediate(asset);}
            owned.Clear();
        }
    }
}
