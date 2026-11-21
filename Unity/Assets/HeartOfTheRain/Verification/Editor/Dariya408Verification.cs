#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Celebrations;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification {
    public static class Dariya408Verification {
        [Serializable] sealed class Pose {public string file;public float time,blink;public int visiblePixels;}
        [Serializable] sealed class Report {public string status="RUNNING",error="",scope="Native Unity GPU rendering of updated supplied mesh and portrait through the existing M68 renderer. No comparison to old-character baked atlases; device playback is separate.";public int checks,frames,vertices,triangles;public float maximumBlink,maximumMotion;public List<Pose> poses=new List<Pose>();}
        static Report report;static void Need(bool ok,string why){report.checks++;if(!ok)throw new InvalidOperationException(why);}
        static RectTransform Rect(string name,Transform parent){var node=new GameObject(name,typeof(RectTransform));node.layer=31;node.transform.SetParent(parent,false);var r=(RectTransform)node.transform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r;}
        public static void Run(){
            report=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW408_OUTPUT");if(string.IsNullOrEmpty(output)||!Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Explicit E: output required");Directory.CreateDirectory(output);
            int exit=1;GameObject canvasObject=null,cameraObject=null;RenderTexture target=null;Texture2D pixels=null;var prior=RenderTexture.active;
            try{
                Need(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null,"Actual GPU required");EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var data=M68CelebrationAssets.Load();Need(data&&data.blendShader&&data.blendShader.isSupported,"Live M68 renderer or assets missing");data.Prepare();report.frames=data.Clip.frame_count;report.vertices=data.Clip.vertex_count;report.triangles=data.Clip.triangle_count;
                Need(report.frames==210&&data.Clip.samples.Length==210&&data.Clip.fps==60,"Animation sample contract changed");Need(report.vertices==5070&&report.triangles==6698,"Updated topology was not loaded");Need(data.master.width==1145&&data.master.height==1374&&data.blink.width==1145&&data.blink.height==1374,"Paired face/blink dimensions differ");Need(data.reduced.width==768&&data.reduced.height==768,"Reduced-motion portrait dimensions differ");
                foreach(var texture in new[]{data.master,data.blink,data.reduced}){var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture));Need(!importer.mipmapEnabled&&importer.alphaIsTransparency&&texture.wrapMode==TextureWrapMode.Clamp&&texture.filterMode==FilterMode.Bilinear,"Portrait import loses alpha or sharpness: "+texture.name);}
                foreach(int i in data.Indices)Need(i>=0&&i<5070,"Triangle index outside the new mesh");
                foreach(float p in data.Positions)Need(!float.IsNaN(p)&&!float.IsInfinity(p)&&Mathf.Abs(p)<3,"Invalid motion coordinate");
                for(int f=0;f<210;f++){var sample=data.Clip.samples[f];Need(sample.opacity>=0&&sample.opacity<=1&&sample.blink>=0&&sample.blink<=1,"Invalid face/blink sample");report.maximumBlink=Mathf.Max(report.maximumBlink,sample.blink);Need(data.Effects.samples[f].particles.All(p=>p.id>=0&&p.id<data.Design.seeds.Length),"Effect particle ID outside the existing pool");}
                for(int i=0;i<5070*2;i++)report.maximumMotion=Mathf.Max(report.maximumMotion,Mathf.Abs(data.Positions[90*5070*2+i]-data.Positions[15*5070*2+i]));Need(report.maximumMotion>.01f&&report.maximumBlink>.9f,"New portrait has no wave or blink");
                cameraObject=new GameObject("Dariya native408 camera");var camera=cameraObject.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=384;camera.transform.position=new Vector3(0,0,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.cullingMask=1<<31;
                target=new RenderTexture(768,768,24,RenderTextureFormat.ARGB32);camera.targetTexture=target;pixels=new Texture2D(768,768,TextureFormat.RGBA32,false);
                canvasObject=new GameObject("Current M68 character",typeof(RectTransform),typeof(Canvas));canvasObject.layer=31;var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.vertexColorAlwaysGammaSpace=true;((RectTransform)canvas.transform).sizeDelta=new Vector2(768,768);
                var actor=Rect("Dariya authored mesh",canvas.transform).gameObject.AddComponent<M68MeshGraphic>();actor.Configure(data);
                var still=Rect("Supplied reduced-motion portrait",canvas.transform).gameObject.AddComponent<RawImage>();still.texture=data.reduced;still.raycastTarget=false;still.enabled=false;
                var times=new List<float>{.20f,.65f,1.15f,1.55f,1.88f,2.75f};times.Add(Array.FindIndex(data.Clip.samples,s=>s.blink==report.maximumBlink)/60f);
                for(int n=0;n<=times.Count;n++){
                    bool reduced=n==times.Count;float t=reduced?0:times[n];int frame=M68CelebrationAssets.Frame(t);actor.enabled=!reduced;still.enabled=reduced;if(!reduced)actor.Sample(frame,data.Clip.samples[frame].opacity);
                    Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,768,768),0,0);pixels.Apply();int visible=pixels.GetPixels32().Count(c=>c.a>32);Need(visible>50000,"Native character render is missing at "+t);var file=reduced?"Reduced.png":n==times.Count-1?"BlinkPeak.png":"Pose_"+t.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+".png";File.WriteAllBytes(Path.Combine(output,file),pixels.EncodeToPNG());report.poses.Add(new Pose{file=file,time=t,blink=reduced?0:data.Clip.samples[frame].blink,visiblePixels=visible});
                }
                report.status="PASS_DARIYA408_NATIVE_GPU";exit=0;
            }catch(Exception e){report.status="FAIL_DARIYA408_NATIVE_GPU";report.error=e.ToString();}
            finally{RenderTexture.active=prior;if(canvasObject)UnityEngine.Object.DestroyImmediate(canvasObject);if(cameraObject)UnityEngine.Object.DestroyImmediate(cameraObject);if(target){target.Release();UnityEngine.Object.DestroyImmediate(target);}if(pixels)UnityEngine.Object.DestroyImmediate(pixels);}
            File.WriteAllText(Path.Combine(output,"NativeRenderChecks.json"),JsonUtility.ToJson(report,true));Debug.Log(report.status+" "+report.error);EditorApplication.Exit(exit);
        }
    }
}
#endif
