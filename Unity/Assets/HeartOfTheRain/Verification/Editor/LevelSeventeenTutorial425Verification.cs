#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;

namespace HeartOfTheRain.Verification {
 public static class LevelSeventeenTutorial425Verification {
  [Serializable] public sealed class Row {public int moves,crates,ghosts,boxes;}
  [Serializable] sealed class ModelReport {public string status,error;public int checks,gpuSamples,routeActions,routeMovesLeft;public Row referenceFirst;public List<Row> actions;}
  [Serializable] sealed class Report {public string status="INITIALIZING",error="";public int checks,engineErrors,gpuSamples,uiGpuSamples,modelChecks,routeActions,routeMovesLeft;public Row referenceFirst;public List<Row> actions;}
  static Report r;static string Output=>Environment.GetEnvironmentVariable("HOTR_REVIEW425_NATIVE_OUTPUT");
  static void Need(bool value,string why){r.checks++;if(!value)throw new InvalidOperationException(why);}
  static void Log(string m,string s,LogType t){if(t==LogType.Error||t==LogType.Exception||t==LogType.Assert)r.engineErrors++;}
  static void Partition(){
   var full=new Rect(-180,-360,360,720);var a=new Rect(-50,-300,100,90);var b=new Rect(-150,40,300,180);
   foreach(bool second in new[]{false,true}){var pieces=RamSpotlight425.PaintedRects(full,a,b,second);for(int x=-175;x<180;x+=19)for(int y=-355;y<360;y+=23){var p=new Vector2(x,y);int covered=pieces.Count(z=>z.Contains(p));Need(covered==((a.Contains(p)||second&&b.Contains(p))?0:1),"Every screen point is clear in a spotlight or dimmed exactly once");}}
   var overlap=new Rect(-20,-280,100,120);var rects=RamSpotlight425.PaintedRects(full,a,overlap,true);Need(!rects.Any(z=>a.Contains(z.center)||overlap.Contains(z.center)),"Overlapping holes stay clear");
  }
  static void GPU(){
   var cameraObject=new GameObject("Tutorial GPU camera");var camera=cameraObject.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=360;camera.transform.position=new Vector3(0,0,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.white;var target=new RenderTexture(360,720,0,RenderTextureFormat.ARGB32);camera.targetTexture=target;
   var root=new GameObject("Tutorial GPU canvas",typeof(RectTransform),typeof(Canvas));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=camera;root.GetComponent<RectTransform>().sizeDelta=new Vector2(360,720);var node=new GameObject("Spotlight GPU",typeof(RectTransform));node.transform.SetParent(root.transform,false);var bounds=node.GetComponent<RectTransform>();bounds.sizeDelta=new Vector2(360,720);var shade=node.AddComponent<RamSpotlight425>();shade.color=new Color(0,0,0,.76f);var tool=new Rect(-50,-300,100,90);var board=new Rect(-150,40,300,180);shade.Set(tool,board,true,new Rect(130,-300,30,30));
   Mesh mesh=null;Material material=null;
   try{Canvas.ForceUpdateCanvases();using(var vertices=new VertexHelper()){typeof(RamSpotlight425).GetMethod("OnPopulateMesh",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.DeclaredOnly).Invoke(shade,new object[]{vertices});mesh=new Mesh();vertices.FillMesh(mesh);}Need(mesh.vertexCount>0,"Actual spotlight graphic generates native mesh geometry");node.AddComponent<MeshFilter>().sharedMesh=mesh;material=new Material(Shader.Find("Sprites/Default"));node.AddComponent<MeshRenderer>().sharedMaterial=material;camera.Render();var prior=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(360,720,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,360,720),0,0);image.Apply();RenderTexture.active=prior;File.WriteAllBytes(Path.Combine(Output,"NativeSpotlight.png"),image.EncodeToPNG());
    foreach(var p in new[]{new Vector2(0,-260),new Vector2(0,100),new Vector2(160,300)}){var at=camera.WorldToScreenPoint(p);float red=image.GetPixel(Mathf.RoundToInt(at.x),Mathf.RoundToInt(at.y)).r;Need(p.x==160?red<.75f:red>.95f,"GPU keeps tool/board bright and dims the rest");r.uiGpuSamples++;}
    Need(!shade.IsRaycastLocationValid(camera.WorldToScreenPoint(new Vector2(0,-260)),camera),"Tool hole passes real UI raycasts");Need(shade.IsRaycastLocationValid(camera.WorldToScreenPoint(new Vector2(160,300)),camera),"Dark area blocks real UI raycasts");Need(!shade.IsRaycastLocationValid(camera.WorldToScreenPoint(new Vector2(140,-290)),camera),"Settings remains accessible");UnityEngine.Object.DestroyImmediate(image);
   }finally{UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(cameraObject);if(mesh)UnityEngine.Object.DestroyImmediate(mesh);if(material)UnityEngine.Object.DestroyImmediate(material);target.Release();UnityEngine.Object.DestroyImmediate(target);}
  }
  static void UI(){
   var assets=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");var root=new GameObject("Actual tutorial UI fixture");var hud=root.AddComponent<GameplayHUD>();hud.assets=assets;hud.feedback=root.AddComponent<GameplayFeedback>();hud.feedback.assets=assets;
   try{hud.Build();var goal=new[]{new Goal{family="crate",count=29},new Goal{family="ghost",count=36}};hud.UpdateState(17,30,goal,new BoosterInventory(),-1,false,"");var field=BindingFlags.NonPublic|BindingFlags.Instance;var counts=(Text[])typeof(GameplayHUD).GetField("counts",field).GetValue(hud);var buttons=(Button[])typeof(GameplayHUD).GetField("boosterButtons",field).GetValue(hud);Vector2 row=new Vector2(Screen.width*.5f,Screen.height*.58f);var board=new Rect(20,300,Screen.width-40,Screen.height-550);
    hud.SetOpeningRamGuide425(true,false,row,60,9,board,true);Canvas.ForceUpdateCanvases();Need(hud.OpeningRamTutorialPhase425==RamTutorialPhase425.Discover&&!hud.OpeningRamTargetReady425,"Opening has an explicit discover phase");Need(!counts[2].gameObject.activeSelf&&buttons[2].interactable&&!buttons[0].interactable&&!buttons[1].interactable&&!buttons[3].interactable,"Free badge replaces stock quantity and unrelated tools are disabled");
    hud.ExplainOpeningRam425();hud.SetOpeningRamGuide425(true,false,row,60,9,board,true);Need(hud.OpeningRamTutorialPhase425==RamTutorialPhase425.Explain&&!hud.AllowsOpeningRamTarget425(row),"First selection explains without arming a board action");var icon=root.GetComponentsInChildren<Image>(true).Single(x=>x.name=="Large approved Ram icon");Need(icon.sprite==assets.Get("boosterRam")&&icon.gameObject.activeInHierarchy,"Explanation uses the approved large Ram icon");
    hud.SetOpeningRamGuide425(true,true,row,60,9,board,true);Need(hud.OpeningRamTutorialPhase425==RamTutorialPhase425.Aim&&hud.AllowsOpeningRamTarget425(row)&&!hud.AllowsOpeningRamTarget425(row+Vector2.up*100),"Armed stage accepts only the highlighted row");
    var hand=root.GetComponentsInChildren<RectTransform>(true).Single(x=>x.name=="Animated tap hand");var pose=hand.localPosition;hud.SetOpeningRamGuide425(true,true,row,60,9,board,true);Need(hand.localPosition==pose,"Reduced-motion pointer has a stable pose");
    hud.SetOpeningRamGuide425(false,false,row,60,9,board,true);Need(hud.OpeningRamTutorialPhase425==RamTutorialPhase425.Hidden&&counts[2].gameObject.activeSelf,"Hiding the tutorial restores the actual stock badge");hud.SetOpeningRamGuide425(true,false,row,60,9,board,true);Need(hud.OpeningRamTutorialPhase425==RamTutorialPhase425.Explain,"Temporary modal/pause does not consume or reset explanation state");hud.ResetOpeningRamTutorial425();hud.SetOpeningRamGuide425(true,false,row,60,9,board,true);Need(hud.OpeningRamTutorialPhase425==RamTutorialPhase425.Discover,"Retry explicitly restarts the full tutorial");
   }finally{UnityEngine.Object.DestroyImmediate(root);}
  }
  public static void Run(){Directory.CreateDirectory(Output);r=new Report();Application.logMessageReceived+=Log;int exit=1;
   try{var model=JsonUtility.FromJson<ModelReport>(File.ReadAllText(Path.Combine(Output,"Model","NativeChecks.json")));Need(model.status=="PASS_LEVEL17_NATIVE424","Unchanged Level17 model regression must pass first");r.modelChecks=model.checks;r.routeActions=model.routeActions;r.routeMovesLeft=model.routeMovesLeft;r.referenceFirst=model.referenceFirst;r.actions=model.actions;Partition();GPU();UI();Need(r.engineErrors==0,"No native engine/UI errors");r.gpuSamples=model.gpuSamples+r.uiGpuSamples;File.Copy(Path.Combine(Output,"Model","CheckedRoute.json"),Path.Combine(Output,"CheckedRoute.json"),true);r.status="PASS_LEVEL17_NATIVE425";exit=0;}catch(Exception e){r.status="FAIL_LEVEL17_NATIVE425";r.error=e.ToString();}File.WriteAllText(Path.Combine(Output,"NativeChecks.json"),JsonUtility.ToJson(r,true));Debug.Log(r.status+" "+r.error);EditorApplication.Exit(exit);
  }
 }
}
#endif
