#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class ConnectedFloor407Verification {
        [Serializable] sealed class Report {
            public string status="RUNNING",error="",gpu,scope="Native Unity GPU readback of production connected-floor shader, topology, mask and full-opacity growth. Gameplay route checked separately.";
            public int assertions,joinPixels,maskPixels,shapes;
            public string[] captures;
        }
        static Report r;static Camera camera;static RenderTexture target;static string output;static GameObject root;
        static void Need(bool value,string message){r.assertions++;if(!value)throw new InvalidOperationException(message);}
        static LevelData Level()=>JsonUtility.FromJson<LevelData>(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L004.json").text);
        static int Key(int x,int y)=>y*9+x;
        static Color Pixel(Texture2D t,float x,float y)=>t.GetPixel(Mathf.FloorToInt(320+(x-4)*64),Mathf.FloorToInt(320+(y-4)*64));
        static Texture2D Read(ConnectedFloorSurface407 floor,string name){
            camera.Render();var old=RenderTexture.active;RenderTexture.active=target;
            var result=new Texture2D(640,640,TextureFormat.RGBA32,false);result.ReadPixels(new Rect(0,0,640,640),0,0);result.Apply();RenderTexture.active=old;
            if(name!=null)File.WriteAllBytes(Path.Combine(output,name+".png"),result.EncodeToPNG());return result;
        }
        static void Joins(Texture2D t,HashSet<int> cells){
            foreach(int k in cells){int x=k%9,y=k/9;
                if(cells.Contains(k+1)&&x<8)for(int d=-20;d<=20;d++)for(int side=-2;side<=1;side++){
                    var c=Pixel(t,x+.5f+(side+.5f)/64f,y+(d+.5f)/64f);Need(c.a>.995f,"Horizontal shared edge is transparent at "+x+","+y);r.joinPixels++;
                }
                if(cells.Contains(k+9)&&y<8)for(int d=-20;d<=20;d++)for(int side=-2;side<=1;side++){
                    var c=Pixel(t,x+(d+.5f)/64f,y+.5f+(side+.5f)/64f);Need(c.a>.995f,"Vertical shared edge is transparent at "+x+","+y);r.joinPixels++;
                }
                if(x<8&&y<8&&cells.Contains(k+1)&&cells.Contains(k+9)&&cells.Contains(k+10)){
                    var center=Pixel(t,x+.25f,y+.25f);
                    for(int a=-2;a<=1;a++)for(int b=-2;b<=1;b++){
                        var c=Pixel(t,x+.5f+(a+.5f)/64f,y+.5f+(b+.5f)/64f);Need(c.a>.995f,"Four-cell junction has a hole");Need(Mathf.Abs(c.r-center.r)<.02f&&Mathf.Abs(c.g-center.g)<.02f&&Mathf.Abs(c.b-center.b)<.02f,"Interior junction contains a repeated border");r.joinPixels++;
                    }
                }
            }
        }
        public static void Run(){
            r=new Report{gpu=SystemInfo.graphicsDeviceName};output=Environment.GetEnvironmentVariable("HOTR_REVIEW407_OUTPUT");
            if(string.IsNullOrEmpty(output)||!Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("E: GPU output required");Directory.CreateDirectory(output);
            int exit=1;ConnectedFloorSurface407 floor=null;
            try{
                Need(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null,"Real graphics device required");EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var l=Level();Need(ConnectedFloorSurface407.EnabledFor(l),"Live Level 4 must use joined floor");var before=JsonUtility.ToJson(l);root=new GameObject("Floor407 native render");floor=new ConnectedFloorSurface407(l,root.transform);
                var cam=new GameObject("Floor407 render camera");camera=cam.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=5;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;cam.transform.position=new Vector3(0,0,-10);target=new RenderTexture(640,640,24,RenderTextureFormat.ARGB32);camera.targetTexture=target;
                var shapes=new[]{new[]{Key(4,4)},new[]{Key(3,4),Key(4,4)},new[]{Key(4,3),Key(4,4)},new[]{Key(3,3),Key(3,4),Key(4,3),Key(4,4)},new[]{Key(3,3),Key(3,4),Key(4,3)},Enumerable.Range(0,9).Select(n=>Key(3+n%3,3+n/3)).Where(k=>k!=Key(4,4)).ToArray(),l.activeCells.Select(c=>Key(c.x,c.y)).ToArray()};
                var names=new[]{"Single","Horizontal","Vertical","FourCellJunction","Concave","Hole","Full77"};
                for(int i=0;i<shapes.Length;i++){
                    var cells=new HashSet<int>(shapes[i]);floor.SetCoverage(cells,i);floor.Tick(i+1);Need(floor.ActiveCellCount==cells.Count&&floor.Mesh.vertexCount==cells.Count*4,"Mesh cell count differs from coverage");
                    var pixels=Read(floor,names[i]);try{Joins(pixels,cells);foreach(var c in l.activeCells){float alpha=Pixel(pixels,c.x,c.y).a;Need(cells.Contains(Key(c.x,c.y))?alpha>.995f:alpha<.005f,"Active mask center differs from coverage");r.maskPixels++;}
                        if(i==0){Need(Pixel(pixels,3.51f,3.51f).a<.05f,"Single external corner was not rounded");var c=Pixel(pixels,4,4);Need(c.r<.20f&&c.g>.50f&&c.b>.88f,"Floor does not use the shared blue swatch palette");}
                        if(i==6)foreach(var c in new[]{new Cell(0,0),new Cell(8,0),new Cell(0,8),new Cell(8,8)})Need(Pixel(pixels,c.x,c.y).a<.005f,"Floor leaks outside the board mask");
                    }finally{UnityEngine.Object.DestroyImmediate(pixels);}r.shapes++;
                }
                floor.SetCoverage(new[]{Key(4,4)},10);floor.Tick(11);floor.SetCoverage(new[]{Key(4,4),Key(5,4)},12);Need(floor.RevealingCellCount==1,"Newly painted cell has no growth sheen");
                var growth=Read(floor,"Growth");try{Joins(growth,new HashSet<int>{Key(4,4),Key(5,4)});Need(Pixel(growth,5,4).a>.995f,"Growth temporarily exposes a gap");}finally{UnityEngine.Object.DestroyImmediate(growth);}floor.Tick(12+ConnectedFloorSurface407.RevealSeconds+.001f);Need(floor.RevealingCellCount==0,"Growth sheen did not retire");
                bool rejected=false;try{floor.SetCoverage(new[]{Key(0,0)},13);}catch(ArgumentException){rejected=true;}Need(rejected,"Inactive corner coverage was accepted");Need(JsonUtility.ToJson(l)==before,"Presentation mutated level data");
                var soil=JsonUtility.FromJson<LevelData>(before);soil.soilMode=true;Need(!ConnectedFloorSurface407.EnabledFor(soil),"Soil incorrectly uses the new floor design");using(var old=new CoveredFloorVisual255(soil))Need(old.Tile.texture.width==64,"Soil artwork changed");
                r.captures=names.Concat(new[]{"Growth"}).Select(n=>n+".png").ToArray();r.status="PASS_CONNECTED_FLOOR407_GPU";exit=0;
            }catch(Exception e){r.status="FAIL_CONNECTED_FLOOR407_GPU";r.error=e.ToString();}
            finally{floor?.Dispose();if(target){target.Release();UnityEngine.Object.DestroyImmediate(target);}if(camera)UnityEngine.Object.DestroyImmediate(camera.gameObject);if(root)UnityEngine.Object.DestroyImmediate(root);}
            File.WriteAllText(Path.Combine(output,"NativeGPUChecks.json"),JsonUtility.ToJson(r,true));Debug.Log(r.status+" "+r.error);EditorApplication.Exit(exit);
        }
    }
}
#endif
