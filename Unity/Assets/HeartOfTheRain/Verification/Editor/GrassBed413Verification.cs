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
    public static class GrassBed413Verification {
        [Serializable] sealed class Report {public string status="RUNNING",error="",gpu;public int assertions,joinPixels,shapes;public float leafFall;public string scope="Production shader GPU readback, connected topology, grass color, icon, timed retirement and falling debris. Model route tested separately.";}
        static Report r;static Camera camera;static RenderTexture target;static string output;
        const string Art="Assets/HeartOfTheRain/Gameplay/Art/Review413/Resources/HOTR_Grass413/";
        static void Need(bool yes,string why){r.assertions++;if(!yes)throw new InvalidOperationException(why);}
        static void Import(string name,int size,bool readable,TextureWrapMode wrap){var path=Art+name+".png";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var i=(TextureImporter)AssetImporter.GetAtPath(path);i.textureType=TextureImporterType.Default;i.maxTextureSize=size;i.isReadable=readable;i.mipmapEnabled=false;i.alphaIsTransparency=name!="Bed";i.wrapMode=wrap;i.filterMode=FilterMode.Bilinear;i.textureCompression=TextureImporterCompression.Uncompressed;i.SaveAndReimport();}
        static void PrepareArt(){
            Import("Bed",512,true,TextureWrapMode.Mirror);Import("Leaf",128,false,TextureWrapMode.Clamp);
            var source=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"Bed.png");const int size=128;var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){var p=new Vector2((x+.5f)/size,(y+.5f)/size);var h=ConnectedFloorSurface407.Contour(p,Vector4.one,Vector4.zero);var c=source.GetPixelBilinear(p.x*.5f,p.y*.5f);float bevel=1-Mathf.SmoothStep(.012f,.048f,h.x),light=Vector2.Dot(new Vector2(h.y,h.z),new Vector2(-.447f,-.894f));c*=1+bevel*(light*.20f-.06f);c.a=Mathf.Clamp01(h.x*size+.5f);pixels[y*size+x]=c;}
            var icon=new Texture2D(size,size,TextureFormat.RGBA32,false);icon.SetPixels(pixels);icon.Apply();File.WriteAllBytes(Art+"Icon.png",icon.EncodeToPNG());UnityEngine.Object.DestroyImmediate(icon);Import("Icon",128,false,TextureWrapMode.Clamp);Import("Bed",512,false,TextureWrapMode.Mirror);
        }
        static Color Pixel(Texture2D t,float x,float y)=>t.GetPixel(Mathf.FloorToInt(320+(x-4)*64),Mathf.FloorToInt(352+(y-4.5f)*64));
        static Texture2D Read(string name){camera.Render();var old=RenderTexture.active;RenderTexture.active=target;var t=new Texture2D(640,704,TextureFormat.RGBA32,false);t.ReadPixels(new Rect(0,0,640,704),0,0);t.Apply();RenderTexture.active=old;if(name!=null)File.WriteAllBytes(Path.Combine(output,name+".png"),t.EncodeToPNG());return t;}
        static DrawSprite Pose(int key)=>new DrawSprite{bank="body",key="violet_1",order=10,x=key%9,y=key/9,masked=true};
        static LevelData LoadLevel(int number){
            var asset=AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/HeartOfTheRain/M47/Data/Levels/C01_L{number:D3}.json");
            Need(asset!=null,"Grass mesh fixture is missing for level "+number);
            return JsonUtility.FromJson<LevelData>(asset.text);
        }
        static void VerifyMeshReuse(Transform parent){
            using(var mesh=new ConnectedGrassBed413(LoadLevel(7),parent)){
                var left=Pose(39);var right=Pose(40);
                mesh.SetPoses(new[]{left,right});
                int uploads=mesh.VerificationMeshUploads;
                Need(uploads==1&&mesh.Mesh.vertexCount==8&&mesh.VisibleCells==2,"Two joined cells upload once");
                var stableVertices=mesh.Mesh.vertices;
                mesh.SetPoses(new[]{right.Copy(),left.Copy()});
                Need(mesh.VerificationMeshUploads==uploads&&mesh.Mesh.vertices.SequenceEqual(stableVertices),
                    "Identical visible poses reuse the mesh, even across reordered temporary draw values");

                // The same DrawSprite reference is deliberately mutated as it
                // would be by the live draw pool during a contact tint pulse.
                left.red=.55f;left.green=.75f;left.blue=.85f;left.alpha=.8f;
                mesh.SetPoses(new[]{left,right});
                var pulse=new Color(.55f,.75f,.85f,.8f);
                Need(mesh.VerificationMeshUploads==++uploads&&mesh.Mesh.vertices.SequenceEqual(stableVertices)&&
                    mesh.Mesh.colors.Count(c=>c.Equals(pulse))==4&&mesh.Mesh.colors.Count(c=>c.Equals(Color.white))==4,
                    "A reused draw's tint and alpha reach all four vertices of the affected cell");
                mesh.SetPoses(new[]{left,right});
                Need(mesh.VerificationMeshUploads==uploads,"A held tint pulse reuses its uploaded color data");

                right.alpha=0;
                mesh.SetPoses(new[]{left,right});
                Need(mesh.VerificationMeshUploads==++uploads&&mesh.VisibleCells==1&&mesh.Mesh.vertexCount==4&&
                    mesh.Mesh.GetIndexCount(0)==6,"A removed neighbor rebuilds the remaining cell topology");
                mesh.SetPoses(Array.Empty<DrawSprite>());
                Need(mesh.VerificationMeshUploads==++uploads&&mesh.VisibleCells==0&&mesh.Mesh.vertexCount==0,
                    "Clearing the last visible bed uploads an empty mesh");
                mesh.SetPoses(Array.Empty<DrawSprite>());
                Need(mesh.VerificationMeshUploads==uploads,"An already empty board avoids another upload");
            }

            var level=LoadLevel(35);
            using(var mesh=new ConnectedGrassBed413(level,parent)){
                var first=level.obstacles.First(o=>o.family=="violet"&&o.hp==2);
                var pose=Pose(first.y*level.columns+first.x);
                pose.key="flowerBed447";
                mesh.SetPoses(new[]{pose});
                Need(mesh.VerificationMeshUploads==1&&mesh.FlowerCells447==1&&mesh.Mesh.GetIndexCount(1)==6,
                    "A two-stage bed starts with the flower submesh");
                pose.key="violet_1";
                mesh.SetPoses(new[]{pose});
                Need(mesh.VerificationMeshUploads==2&&mesh.VisibleCells==1&&mesh.FlowerCells447==0&&
                    mesh.Mesh.GetIndexCount(0)==6&&mesh.Mesh.GetIndexCount(1)==0,
                    "The same pose switches to the grass submesh on its first hit");
            }
        }
        public static void RunMeshReuse(){
            output=Environment.GetEnvironmentVariable("HOTR_REVIEW413_OUTPUT");
            if(string.IsNullOrWhiteSpace(output))throw new InvalidOperationException("E: output required");
            Directory.CreateDirectory(output);
            r=new Report{gpu=SystemInfo.graphicsDeviceName,scope="Native Unity mesh upload and vertex data checks, no art import changes or frame timing claim."};
            var owner=new GameObject("Grass pose mesh verification");
            int exit=1;
            try{
                VerifyMeshReuse(owner.transform);
                r.status="PASS_GRASS413_MESH_REUSE";exit=0;
            }catch(Exception e){r.status="FAIL_GRASS413_MESH_REUSE";r.error=e.ToString();}
            finally{UnityEngine.Object.DestroyImmediate(owner);}
            File.WriteAllText(Path.Combine(output,"GrassMeshReuseChecks.json"),JsonUtility.ToJson(r,true));
            Debug.Log(r.status+" "+r.error);
            EditorApplication.Exit(exit);
        }
        static void Joins(Texture2D t,HashSet<int> cells){foreach(int k in cells){int x=k%9,y=k/9;foreach(bool vertical in new[]{false,true}){int next=vertical?k+9:k+1;if(!cells.Contains(next)||!vertical&&x==8)continue;for(int d=-20;d<=20;d++)for(int side=-2;side<=1;side++){float a=(side+.5f)/64,b=(d+.5f)/64;var c=Pixel(t,x+(vertical?b:.5f+a),y+(vertical?.5f+a:b));Need(c.a>.995f,"Gap on a shared grass-bed edge");Need(c.g>c.b*1.15f,"Shared edge is not grass green");r.joinPixels++;}}if(x<8&&cells.Contains(k+1)&&cells.Contains(k+9)&&cells.Contains(k+10))for(int a=-2;a<=1;a++)for(int b=-2;b<=1;b++){Need(Pixel(t,x+.5f+(a+.5f)/64,y+.5f+(b+.5f)/64).a>.995f,"Four-cell junction hole");r.joinPixels++;}}}
        public static void Run(){
            output=Environment.GetEnvironmentVariable("HOTR_REVIEW413_OUTPUT");if(string.IsNullOrEmpty(output)||!Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("E: output required");Directory.CreateDirectory(output);r=new Report{gpu=SystemInfo.graphicsDeviceName};int exit=1;ConnectedGrassBed413 bed=null;GameObject root=null;
            try{
                Need(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null,"Native graphics device required");PrepareArt();EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var level=JsonUtility.FromJson<LevelData>(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L007.json").text);string before=JsonUtility.ToJson(level);Need(ConnectedGrassBed413.EnabledFor(level),"Level 7 binding");var other=JsonUtility.FromJson<LevelData>(before);other.globalLevel=10;Need(!ConnectedGrassBed413.EnabledFor(other),"Other levels preserve their artwork");
                root=new GameObject("Native grass bed test");bed=new ConnectedGrassBed413(level,root.transform);var cam=new GameObject("Grass test camera");camera=cam.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=5.5f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;cam.transform.position=new Vector3(0,0,-10);target=new RenderTexture(640,704,24,RenderTextureFormat.ARGB32);camera.targetTexture=target;
                var shapes=new[]{new[]{40},new[]{39,40},new[]{31,40},new[]{30,31,39,40},new[]{30,31,39},new[]{30,31,32,39,41,48,49,50},Enumerable.Range(27,63).ToArray(),Enumerable.Range(27,63).Except(new[]{30,31,32}).ToArray()};
                var names=new[]{"Single","HorizontalJoin","VerticalJoin","FourCellJoin","Concave","Hole","Opening63","FirstClear60"};
                for(int i=0;i<shapes.Length;i++){var cells=new HashSet<int>(shapes[i]);bed.SetPoses(cells.Select(Pose));Need(bed.VisibleCells==cells.Count&&bed.Mesh.vertexCount==cells.Count*4,"Bed mesh count");var t=Read(names[i]);try{Joins(t,cells);for(int k=0;k<90;k++){var c=Pixel(t,k%9,k/9);Need(cells.Contains(k)?c.a>.995f:c.a<.005f,"Bed outside timed coverage");if(cells.Contains(k))Need(c.g>c.b*1.15f,"Bed center is not grass green");}if(i==0)Need(Pixel(t,3.51f,3.51f).a<.05f,"External corner should be rounded");}finally{UnityEngine.Object.DestroyImmediate(t);}r.shapes++;}
                Need(bed.Icon.texture.name=="Icon"&&bed.Icon.texture.width==128,"Matching objective icon missing");
                var model=new BoardModel(level,802403);var turn=model.Swap(5,2,5,1);var hit=turn.steps.First(s=>s.damage.Any(d=>d.family=="violet"));var view=new BoardPresentation{columns=9,rows=10,GrassViolets413=true};view.Add(hit,0);float contact=hit.damage.First(d=>d.family=="violet").time;
                var early=view.Sample(null,hit.after,contact+.20f,0).Where(d=>d.key=="grassLeaf413").ToArray();var late=view.Sample(null,hit.after,contact+.70f,0).Where(d=>d.key=="grassLeaf413").ToArray();Need(early.Length==9&&late.Length==9,"Three individual green leaves per removed bed");r.leafFall=early.Average(d=>d.y)-late.Average(d=>d.y);Need(r.leafFall>.7f,"Leaves should fall visibly before fading");Need(late.All(d=>d.masked&&d.alpha>0&&d.alpha<1),"Fragments must stay clipped and fade");Need(!view.Sample(null,hit.after,contact+.84f,0).Any(d=>d.key=="grassLeaf413"||d.key=="violetPetals324"),"Leaf lifetime/old purple effect retirement");
                foreach(var s in turn.steps){view=new BoardPresentation{columns=9,rows=10,GrassViolets413=true};view.Add(s,0);foreach(var removed in s.removed.Where(v=>v.piece.family=="violet")){var draws=view.Sample(s,s.before,removed.time+.28f,0);bed.SetPoses(draws);Need(!draws.Any(d=>d.key=="violet_1"&&d.pieceId==removed.piece.id),"Destroyed body persisted");}}
                var deferred=new BoardStep();deferred.damage.Add(new Damage{family="violet",time=2,beforeHP=1,afterHP=0});Need(view.HistoryLifetime(deferred)>=2.9f,"Late-contact leaves pruned early");Need(JsonUtility.ToJson(level)==before,"Visuals changed level data");r.status="PASS_GRASS413_GPU";exit=0;
            }catch(Exception e){r.status="FAIL_GRASS413_GPU";r.error=e.ToString();}
            finally{bed?.Dispose();if(target){target.Release();UnityEngine.Object.DestroyImmediate(target);}if(camera)UnityEngine.Object.DestroyImmediate(camera.gameObject);if(root)UnityEngine.Object.DestroyImmediate(root);}
            File.WriteAllText(Path.Combine(output,"NativeGPUChecks.json"),JsonUtility.ToJson(r,true));Debug.Log(r.status+" "+r.error);EditorApplication.Exit(exit);
        }
    }
}
#endif
