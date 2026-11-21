#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    // Isolated floor-art check. These captures do not represent a shipped level
    // or an Android gameplay screen.
    public static class CoveredFloorVisual255Verification {
        [Serializable] sealed class Report {
            public string status="INCOMPLETE", error="";
            public string scope="Native Unity Editor floor geometry and GPU render only; no Android or full gameplay parity claim.";
            public int activeCells,maskedCenters,transparentCorners,previewCount;
            public string[] previews;
        }
        static void Check(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        static LevelData Fixture(){
            var cells=new List<Cell>();
            for(int y=0;y<9;y++)for(int x=0;x<9;x++)
                if(!((x==0||x==8)&&(y==0||y==8)))cells.Add(new Cell(x,y));
            return new LevelData{id="VERIFY_FLOOR_VISUAL_255",globalLevel=4,columns=9,rows=9,
                activeCells=cells.ToArray(),coveredFloorCells=new[]{new Cell(4,4)},
                goals=new[]{new Goal{family="floor",count=76}}};
        }
        static Texture2D Read(RenderTexture target){
            var previous=RenderTexture.active;
            try {
                RenderTexture.active=target;
                var texture=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);
                texture.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                texture.Apply();return texture;
            }finally{RenderTexture.active=previous;}
        }
        static Texture2D ReadSprite(Sprite sprite){
            var target=RenderTexture.GetTemporary(sprite.texture.width,sprite.texture.height,0,RenderTextureFormat.ARGB32);
            try{Graphics.Blit(sprite.texture,target);return Read(target);}
            finally{RenderTexture.ReleaseTemporary(target);}
        }
        static void Preview(CoveredFloorVisual255 visual,int width,int height,string path){
            var board=new GameObject("Preview floor board");var tile=new GameObject("Preview covered cell");var cameraObject=new GameObject("Preview camera");
            var target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);
            try {
                var surface=board.AddComponent<SpriteRenderer>();surface.sprite=visual.Surface;surface.sortingOrder=0;
                var covered=tile.AddComponent<SpriteRenderer>();covered.sprite=visual.Tile;covered.sortingOrder=1;
                var camera=cameraObject.AddComponent<Camera>();camera.orthographic=true;
                camera.orthographicSize=9.7f*height/(2f*width);camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=new Color(.055f,.09f,.14f,1);camera.transform.position=new Vector3(0,0,-10);
                camera.targetTexture=target;camera.Render();
                var pixels=Read(target);
                try{File.WriteAllBytes(path,pixels.EncodeToPNG());}finally{UnityEngine.Object.DestroyImmediate(pixels);}
            }finally{
                target.Release();UnityEngine.Object.DestroyImmediate(target);
                UnityEngine.Object.DestroyImmediate(cameraObject);UnityEngine.Object.DestroyImmediate(tile);UnityEngine.Object.DestroyImmediate(board);
            }
        }
        public static void Run(){
            var report=new Report();
            try {
                var level=Fixture();report.activeCells=level.activeCells.Length;
                Check(report.activeCells==77,"Fixture cell count changed");
                using(var visual=new CoveredFloorVisual255(level)){
                    Check(visual.Tile&&visual.Tile.name=="Rainwater floor","Goal icon does not use the rainwater floor style");
                    Check(visual.Surface.texture.width==606&&visual.Surface.texture.height==606,"Surface cell pitch or rim changed");
                    Check(visual.Mask.texture.width==606&&visual.Tile.texture.width==256&&visual.Tile.pixelsPerUnit==256,"Mask pitch or crisp goal-icon dimensions changed");
                    var mask=ReadSprite(visual.Mask);var tile=ReadSprite(visual.Tile);
                    try {
                        for(int y=0;y<9;y++)for(int x=0;x<9;x++){
                            bool corner=(x==0||x==8)&&(y==0||y==8);
                            int alpha=mask.GetPixel(15+x*64+32,15+y*64+32).a>0.9f?1:0;
                            if(corner){Check(alpha==0,"Missing corner became playable");report.transparentCorners++;}
                            else {Check(alpha==1,"Active cell missing from mask: "+x+","+y);report.maskedCenters++;}
                        }
                        Check(tile.GetPixel(128,128).a>.8f,"Covered floor icon is transparent");
                        Check(tile.GetPixel(0,0).a<.01f,"Covered floor tile spills past its cell");
                    }finally{UnityEngine.Object.DestroyImmediate(tile);UnityEngine.Object.DestroyImmediate(mask);}
                    var directory=Environment.GetEnvironmentVariable("HOTR_FLOOR255_OUT");
                    Check(!string.IsNullOrEmpty(directory),"Explicit E: output required");
                    Directory.CreateDirectory(directory);
                    var previews=new List<string>();
                    foreach(var size in new[]{new Vector2Int(360,640),new Vector2Int(390,844)}){
                        var filename="FloorPreview_"+size.x+"x"+size.y+".png";
                        Preview(visual,size.x,size.y,Path.Combine(directory,filename));previews.Add(filename);
                    }
                    report.previews=previews.ToArray();report.previewCount=previews.Count;
                    report.status="PASS_FLOOR_VISUAL255";
                }
            }catch(Exception error){report.error=error.ToString();report.status="FAIL_FLOOR_VISUAL255";}
            var output=Environment.GetEnvironmentVariable("HOTR_FLOOR255_OUT");
            if(string.IsNullOrEmpty(output))throw new InvalidOperationException("Explicit E: output required");
            Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"FloorVisual_Checks.json"),JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.error==""?0:1);
        }
    }
}
#endif
