#if UNITY_EDITOR
using System;using System.IO;using System.Linq;using System.Reflection;using System.Collections.Generic;
using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;using UnityEngine.UI;
using HeartOfTheRain.App.Home;using HeartOfTheRain.App.PreLevel;using HeartOfTheRain.App.Profile;
using HeartOfTheRain.App.FirstStart;using HeartOfTheRain.App.GameplayLoading;using HeartOfTheRain.App.Localization;using HeartOfTheRain.App.UIClarity;
using HeartOfTheRain.App.Shop;
using HeartOfTheRain.M47;
namespace HeartOfTheRain.Verification {
[InitializeOnLoad] public static class GameplayLoadingR1Review {
 const string Key="HOTR.Verification.GameplayLoadingR1";const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
 static string Output=>Path.GetFullPath(System.Environment.GetEnvironmentVariable("HOTR_REVIEW93_OUT")??"../Verification/Evidence/GameplayLoadingR1");
 [Serializable] sealed class Report {public string status="RUNNING",utc,error;public int checks,layouts,readyFrames;public List<string> frames=new List<string>(),flow=new List<string>();public string scope="Native Unity Editor UGUI renders and connected launch/failure/retry on isolated memory profile; not device, physical touch or campaign certification.";}
 static Report report;static HomePage home;static HomeLevelFlow flow;static GameplayLoadingPage page;static PlayerProfileHost host;static PreLevelModal modal;
 static double began,next;static int index,phase,first,previous,locale;static PreLevelTicket oldTicket,newTicket;static int oldGeneration,newGeneration,lastReadyFrame=-1;static string chosenTip;static int[] initialStock;static int initialLives;static bool sawHeld;
 static readonly Vector2Int[] Sizes={new Vector2Int(393,852),new Vector2Int(320,568),new Vector2Int(768,1024),new Vector2Int(844,390),new Vector2Int(1179,2556)};
        static EditorWindow View()=>EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));
        static object Group(){var a=typeof(Editor).Assembly;var t=a.GetType("UnityEditor.GameViewSizes");var instance=typeof(ScriptableSingleton<>).MakeGenericType(t).GetProperty("instance",BindingFlags.Public|BindingFlags.Static).GetValue(null);return t.GetMethod("GetGroup").Invoke(instance,new[]{Enum.Parse(a.GetType("UnityEditor.GameViewSizeGroupType"),EditorUserBuildSettings.activeBuildTarget==BuildTarget.Android?"Android":"Standalone")});}
        static void Capture(string file){
            // Header effects belong to Home. The older screenshot helper calls
            // SetChapterBackground/Reflow mid-capture, which cancels those effects.
            var canvases=UnityEngine.Object.FindObjectsByType<Canvas>(UnityEngine.FindObjectsSortMode.InstanceID).Where(c=>c.isActiveAndEnabled&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();var cameras=canvases.Select(c=>c.worldCamera).ToArray();var distances=canvases.Select(c=>c.planeDistance).ToArray();var go=new GameObject("Gameplay loading native capture camera");go.transform.position=new Vector3(-10000,0,-10);var camera=go.AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;var previousTarget=RenderTexture.active;var target=RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);Texture2D pixels=null;
            try{camera.targetTexture=target;foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=1;}Canvas.ForceUpdateCanvases();camera.Render();Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;pixels=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();File.WriteAllBytes(Path.Combine(Output,file),pixels.EncodeToPNG());report.frames.Add(file);}
            finally{for(int n=0;n<canvases.Length;n++){canvases[n].renderMode=RenderMode.ScreenSpaceOverlay;canvases[n].worldCamera=cameras[n];canvases[n].planeDistance=distances[n];}RenderTexture.active=previousTarget;RenderTexture.ReleaseTemporary(target);if(pixels)UnityEngine.Object.Destroy(pixels);UnityEngine.Object.Destroy(go);Canvas.ForceUpdateCanvases();}
        }
 static GameplayLoadingR1Review(){if(SessionState.GetBool(Key,false)){report=new Report{utc=DateTime.UtcNow.ToString("o")};began=EditorApplication.timeSinceStartup;locale=GameLocale.Current;first=SessionState.GetInt(Key+".first",0);previous=SessionState.GetInt(Key+".previous",0);EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}}
 public static void Prepare(){AssetDatabase.Refresh();Directory.CreateDirectory(Output);
  string path="Assets/HeartOfTheRain/Resources/HOTR_GameplayLoading/Design.asset";Directory.CreateDirectory(Path.GetDirectoryName(path));AssetDatabase.Refresh();var a=AssetDatabase.LoadAssetAtPath<GameplayLoadingAssets>(path);if(!a){a=ScriptableObject.CreateInstance<GameplayLoadingAssets>();AssetDatabase.CreateAsset(a,path);}
  a.sprites=AssetDatabase.FindAssets("t:Sprite",new[]{"Assets/HeartOfTheRain/App/GameplayLoadingDesign/Art"}).Select(g=>AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(g))).Where(s=>s&&(s.name.StartsWith("LT_")||s.name.StartsWith("GL_"))).ToArray();
  a.rainSeeker=Resources.Load<Sprite>("HOTR_GameplayR2/PowerUps/Power_RainSeeker");
  if(a.sprites.Length!=8||!a.rainSeeker)throw new Exception("Expected eight loading decorations and the gameplay Rain Seeker");EditorUtility.SetDirty(a);AssetDatabase.SaveAssets();
  var errors=UIClarityGuard.Validate(out var log);File.WriteAllText(Path.Combine(Output,"Import_Audit.txt"),log.ToString());if(errors.Count>0)throw new Exception(log.ToString());
  File.WriteAllText(Path.Combine(Output,"Import.json"),"{\"status\":\"PASS_NATIVE_GAMEPLAY_LOADING_BINDINGS\",\"decorations\":8,\"sharedRainSeeker\":true}");
 }
 public static void Run(){Directory.CreateDirectory(Output);HeartOfTheRain.App.PreLevel.Editor.PreLevelReview.ValidateArt();HeartOfTheRain.App.Shop.Editor.ShopReview.Validate();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/HeartOfTheRain/App/FirstStart/Scenes/M65_First_Start.unity");UnityEngine.Object.FindFirstObjectByType<FirstStartPage>().reviewAlways=true;var group=Group();first=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);previous=(int)View().GetType().GetProperty("selectedSizeIndex",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).GetValue(View());SessionState.SetInt(Key+".first",first);SessionState.SetInt(Key+".previous",previous);var a=typeof(Editor).Assembly;foreach(var s in Sizes){var v=Activator.CreateInstance(a.GetType("UnityEditor.GameViewSize"),BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new object[]{Enum.Parse(a.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),s.x,s.y,"HOTR Gameplay Loading"},null);group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{v});}EditorApplication.isPlaying=true;}
 static T Field<T>(object o,string n)=>(T)o.GetType().GetField(n,Private).GetValue(o);
 static void Invoke(string n,params object[] args)=>typeof(HomeLevelFlow).GetMethod(n,Private).Invoke(flow,args);
 static void Check(bool ok,string reason){report.checks++;if(!ok)throw new Exception(reason);}
 static void Log(string m,string s,LogType t){if(t==LogType.Error||t==LogType.Exception||t==LogType.Assert)report.error=m+"\n"+s;}
 static void Size(int n){home.SetUIScale(n==4?3:0);View().GetType().GetProperty("selectedSizeIndex",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).SetValue(View(),first+n);View().Repaint();next=EditorApplication.timeSinceStartup+.3;}
 static readonly string[] StartingKeys={"Rocket","Bomb","RainbowOrb","GoldenSeeker"};
 static readonly string[] BoardToolKeys={"boosterHammer","boosterAxe","boosterRam","boosterAtlas"};
 static void RewardImage(Dictionary<string,RectTransform> nodes,string id,Sprite sprite){
  var image=nodes.TryGetValue(id,out var node)?node.GetComponent<Image>():null;
  Check(sprite&&image&&image.isActiveAndEnabled&&image.sprite==sprite&&image.preserveAspect&&!image.raycastTarget,
      "Live reward image uses the gameplay artwork: "+id);
 }
 static void PreLevelArtwork(){
  var nodes=Field<Dictionary<string,RectTransform>>(modal,"nodes");
  for(int i=0;i<StartingKeys.Length;i++)
   RewardImage(nodes,"booster-"+i+"-icon",modal.assets.Find(StartingKeys[i]));
 }
 static void ShopArtwork(ShopPage shop,string bundle){
  var nodes=Field<Dictionary<string,RectTransform>>(shop,"nodes");
  for(int i=0;i<StartingKeys.Length;i++){
   RewardImage(nodes,bundle+"-power-"+i+"-icon",modal.assets.Find(StartingKeys[i]));
   RewardImage(nodes,bundle+"-tool-"+i,modal.assets.gameplay.Get(BoardToolKeys[i]));
  }
 }
 static void LayoutChecks(int state){Canvas.ForceUpdateCanvases();var canvas=Field<Canvas>(page,"canvas");Check(canvas.sortingOrder>240&&canvas.GetComponent<CanvasGroup>().alpha==1,"Opaque overlay above prelevel");
  foreach(var t in canvas.GetComponentsInChildren<Text>().Where(t=>t.gameObject.activeInHierarchy)){
   Check(t.font&&t.text.All(c=>char.IsWhiteSpace(c)||t.font.HasCharacter(c)),"Native font coverage: "+t.text);Check(t.cachedTextGenerator.characterCountVisible>=t.text.Count(c=>!char.IsWhiteSpace(c)),"Native text drawn: "+t.text);
   var v=new Vector3[4];t.rectTransform.GetWorldCorners(v);Check(v.All(p=>p.x>=-.5f&&p.y>=-.5f&&p.x<=Screen.width+.5f&&p.y<=Screen.height+.5f),"Text inside viewport: "+t.name);Check(!t.raycastTarget,"Text does not block input");
  }
  var diagram=Field<RectTransform>(page,"diagram");
  if(diagram.gameObject.activeSelf){
   var v=new Vector3[4];diagram.GetWorldCorners(v);Check(v.All(p=>p.x>=0&&p.y>=0&&p.x<=Screen.width+.5f&&p.y<=Screen.height+.5f),"Diagram fits safe viewport");
   bool orb=page.Tip=="orb";
   var expected=orb?modal.assets.Find("RainbowOrb"):page.art.rainSeeker;
   var power=diagram.Find("Gameplay power-up").GetComponent<Image>();
   Check(expected&&power.sprite==expected&&power.type==Image.Type.Simple&&power.preserveAspect&&
       power.rectTransform.rect.size==new Vector2(146,146)&&power.rectTransform.anchoredPosition==new Vector2(8,-52),
       "Loading uses the gameplay power-up in the established aspect-fit slot");
   foreach(var image in diagram.GetComponentsInChildren<Image>()){
    Check(image.sprite&&image.color==Color.white&&!image.raycastTarget,"Separate untinted source art");
    var corners=new Vector3[4];image.rectTransform.GetWorldCorners(corners);
    float width=Vector3.Distance(corners[0],corners[3]),height=Vector3.Distance(corners[0],corners[1]);
    if(orb&&image==power){
     float fitScale=Mathf.Min(width/image.sprite.rect.width,height/image.sprite.rect.height);
     Check(fitScale<=2,"Shared Orb fits at up to twice its authored size");
    }else Check(width<=image.sprite.rect.width+1&&height<=image.sprite.rect.height+1,"Native pixel budget: "+image.name);
   }
   foreach(var tile in diagram.GetComponentsInChildren<Image>().Where(i=>i.name.StartsWith("Tile ")))
    Check(AssetDatabase.GetAssetPath(tile.sprite).Contains("/HOTR_GameplayR2/Tiles/"),"Current gameplay tile is rendered");
   if(page.Tip=="orb"){
    Check(diagram.Find("Color links").GetSiblingIndex()<diagram.Find("Tile 0").GetSiblingIndex(),"Orb paths leave the tiles readable");
    foreach(var i in new[]{0,4,8})Check(diagram.Find("Tile "+i).GetComponent<Image>().sprite.name=="Tile_Leaf","Orb highlights the displayed color");
   }
  }
  var pattern=Field<Image>(page,"pattern");Check(pattern.type==Image.Type.Tiled&&pattern.pixelsPerUnitMultiplier==1,"Raindrops tile instead of stretching");Check(pattern.sprite.pixelsPerUnit==400,"96 logical-unit repeat at reference PPU100");
  Check(!canvas.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("%")||t.text.StartsWith("Level ")),"No fake progress or level label in R2");
  foreach(var b in canvas.GetComponentsInChildren<Button>())Check(b.GetComponent<RectTransform>().rect.height>=48,"Recovery touch target48");report.layouts++;
 }
 static void Tick(){try{
  if(EditorApplication.timeSinceStartup-began>300)throw new TimeoutException("Gameplay loading review timed out: "+index+" phase "+phase);if(!string.IsNullOrEmpty(report.error))throw new Exception(report.error);if(!EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<next)return;
  if(!home){home=UnityEngine.Object.FindFirstObjectByType<HomePage>();flow=UnityEngine.Object.FindFirstObjectByType<HomeLevelFlow>();if(!home||!flow||!flow.Loading){home=null;return;}host=home.GetComponent<PlayerProfileHost>();var firstPage=home.GetComponent<FirstStartPage>();if(!firstPage||!firstPage.Initialized){home=null;return;}if(firstPage.IsVisible){firstPage.Request("skip");firstPage.Request("skip");}Check(host.IsTransient,"Review isolates real profile");page=flow.Loading;modal=home.GetComponent<PreLevelModal>();if(!page.art){page.art=GameplayLoadingAssets.Load();page.Rebuild();}Check(page.DecorativeReady,"Review art binding (the live flow loads it when a pre-level opens and releases it at handoff)");home.State.reduceMotion=true;Size(0);return;}
  if(index<150){int dim=index/30,lang=index%30/6,state=index%6;bool failure=state>=3;int tip=state%3;if(Screen.width!=Sizes[dim].x||Screen.height!=Sizes[dim].y)return;GameLocale.Select(lang);
   if(phase==0){page.Begin(tip!=2,tip==0,tip==1);if(failure)page.ShowFailure();phase=1;next=EditorApplication.timeSinceStartup+.08;return;}
   LayoutChecks(state);if(lang==0||dim==0&&state==1||dim==0&&state==3)Capture($"View_{GameLocale.Codes[lang]}_{state}_{Screen.width}x{Screen.height}.png");phase=0;index++;if(index%30==0&&index<150)Size(index/30);if(index==150){page.Hide();Size(0);}return;
  }
  if(Screen.width!=393||Screen.height!=852)return;GameLocale.Select(0);
  if(index==150){
   Check(GameplayLoadingPage.SelectTip(false,true,true,"")==""&&GameplayLoadingPage.SelectTip(true,false,false,"")=="","Hints-off and no eligible item hide tips");Check(GameplayLoadingPage.SelectTip(true,true,true,"rain")=="orb"&&GameplayLoadingPage.SelectTip(true,true,true,"orb")=="rain","Avoid repeating where eligible");
   flow.Open(7);Check(modal.IsVisible,"Connected pre-level opens");PreLevelArtwork();Capture("PreLevel_CurrentArtwork.png");modal.Requested("close");
   Invoke("OpenPreview",(int?)7,true,null);Check(flow.RetryVisible,"Connected Try Again opens");PreLevelArtwork();Capture("Retry_CurrentArtwork.png");modal.Requested("close");
   var shop=UnityEngine.Object.FindFirstObjectByType<ShopPage>();Check(shop,"Connected Shop exists");shop.Show();Check(shop.IsVisible,"Connected Shop opens");
   var session=shop.ReviewSession;
   int slides=session.Specials.Length>1?session.Specials.Length+3:session.Specials.Length;
   for(int slot=0;slot<slides;slot++){
    int item=(slot-1+session.Specials.Length)%session.Specials.Length;
    ShopArtwork(shop,"slide-"+slot+"-offer-"+session.Specials[item].id);
   }
   foreach(var offer in session.Mega)ShopArtwork(shop,"offer-"+offer.id);
   Capture("Shop_CurrentArtwork.png");
   string special=session.CurrentSpecial.id;shop.Request("offer:"+special);
   Check(session.OpenOfferId==special,"Connected special offer details open");ShopArtwork(shop,"detail-rewards");Capture("ShopOffer_CurrentArtwork.png");shop.Request("close");
   string mega=session.Mega[0].id;shop.Request("offer:"+mega);
   Check(session.OpenOfferId==mega,"Connected Mega offer details open");ShopArtwork(shop,"detail-rewards");Capture("ShopMegaOffer_CurrentArtwork.png");shop.Hide();
   report.flow.Add("Gameplay idle source art on pre-level, Try Again, Shop carousel, Mega cards and offer previews with gameplay tools");
   page.Hide();var fallbackObject=new GameObject("Missing loading art fixture");var fallback=fallbackObject.AddComponent<GameplayLoadingPage>();fallback.home=home;fallback.font=page.font;fallback.Begin(true,true,true);Check(!Field<RectTransform>(fallback,"diagram").gameObject.activeSelf&&fallback.IsVisible,"Native text fallback without decorative art");var bg=Field<Canvas>(fallback,"canvas").transform.Find("Sapphire background").GetComponent<Image>();Check(!bg.sprite&&bg.color.a==1&&bg.raycastTarget,"Missing-art fallback is opaque and input-blocking");Capture("Fallback_No_Art.png");fallback.Hide();UnityEngine.Object.Destroy(fallbackObject);
   home.State.reduceMotion=false;Time.timeScale=0;page.Begin(true,true,false);index++;next=EditorApplication.timeSinceStartup+.24;return;
  }
  if(index==151){var dots=Field<Text[]>(page,"dots");Check(dots.Select(d=>Mathf.RoundToInt(d.color.a*100)).Distinct().Count()>1,"Dots animate with gameplay timeScale zero");var pos=dots.Select(d=>d.rectTransform.anchoredPosition).ToArray();page.Begin(true,false,true,true);Check(page.Tip=="rain"&&dots.Select(d=>d.rectTransform.anchoredPosition).SequenceEqual(pos),"Retry retains tip and fixed dot positions");home.State.reduceMotion=true;index++;next=EditorApplication.timeSinceStartup+.1;return;}
  if(index==152){Check(Field<Text[]>(page,"dots").All(d=>d.color.a==1),"Reduced motion leaves dots visible");page.Hide();Time.timeScale=1;initialStock=host.Service.Read().starting;initialLives=host.Service.Read().lives;flow.Open(1);modal.Requested("toggle:0");int attempts=host.Service.Read().attempts.Count;modal.Requested("play");Check(page.IsVisible&&!modal.IsVisible&&flow.Preview.busy,"Overlay shown synchronously with accepted Play");Check(host.Service.Read().attempts.Count==attempts,"Render opportunity precedes profile/board work");oldTicket=Field<PreLevelTicket>(flow,"launchTicket");oldGeneration=Field<int>(flow,"launchGeneration");chosenTip=page.Tip;modal.Requested("play");Check(ReferenceEquals(oldTicket,Field<PreLevelTicket>(flow,"launchTicket")),"Duplicate Play ignored");oldTicket.powerKinds=new[]{999};index++;return;}
  if(index==153){if(!page.IsFailure)return;Check(!UnityEngine.Object.FindFirstObjectByType<GameplayScreen>(),"Failed partial gameplay destroyed before recovery");Check(host.Service.Read().attempts.Last().state=="Cancelled"&&host.Service.Read().lives==initialLives&&host.Service.Read().starting.SequenceEqual(initialStock),"Invalid grant cancels reservation without life/item debit");Check(flow.Preview.selected[0],"Selected booster retained");Capture("Connected_Failed_Grant.png");page.RetryRequested();Check(page.IsVisible&&!page.IsFailure&&page.Tip==chosenTip,"Retry keeps tip");newTicket=Field<PreLevelTicket>(flow,"launchTicket");newGeneration=Field<int>(flow,"launchGeneration");Check(newGeneration!=oldGeneration&&!ReferenceEquals(oldTicket,newTicket),"Retry uses new operation token");Invoke("FailLaunch",oldTicket,oldGeneration);Invoke("CompleteLaunch",oldTicket,oldGeneration);Check(ReferenceEquals(newTicket,Field<PreLevelTicket>(flow,"launchTicket")),"Late callbacks cannot cancel or complete retry");report.flow.Add("Invalid starting grant / cancellation / duplicate Play / retry / stale operation guard");index++;return;}
  if(index==154){var game=UnityEngine.Object.FindFirstObjectByType<GameplayScreen>();if(game&&page.IsVisible&&game.HasStartedWithPowers&&!sawHeld){Check(Field<bool>(game,"startingCreationPending"),"Creation animation held behind loading");sawHeld=true;}if(game&&game.InitializationComplete&&page.IsVisible&&Time.frameCount!=lastReadyFrame){lastReadyFrame=Time.frameCount;report.readyFrames++;}if(page.IsVisible)return;
   Check(game&&game.InitializationComplete&&game.HasStartedWithPowers&&!game.ReviewInputBlocked,"Immediate handoff after complete readiness");Check(sawHeld&&report.readyFrames<=1,"No dwell after readiness; creations held until visible");Check(host.Service.Read().attempts.Last().state=="Started"&&host.Service.Read().starting[0]==initialStock[0]-1&&host.Service.Read().lives==initialLives,"One starting item committed once, no life loss");Invoke("CompleteLaunch",newTicket,newGeneration);Check(game==UnityEngine.Object.FindFirstObjectByType<GameplayScreen>(),"Late duplicate completion cannot destroy launched gameplay");report.flow.Add("Ready handoff / creation hold / one-time start debit / duplicate completion");flow.ReturnHomeForReview();flow.Open(1);modal.Requested("toggle:1");modal.Requested("play");Field<PreLevelTicket>(flow,"launchTicket").powerKinds=new[]{999};index++;return;
  }
  if(index==155){if(!page.IsFailure)return;page.BackRequested();Check(!page.IsVisible&&modal.IsVisible&&!flow.Preview.busy&&flow.Preview.selected[1],"Back returns same preview and selected item after confirmed cleanup");Capture("Connected_Back_To_Level.png");modal.Requested("close");host.Service.Change(p=>{p.lives=0;p.livesRefillDueUnix=DateTimeOffset.UtcNow.ToUnixTimeSeconds()+1800;return true;});host.Refresh();flow.Open(1);modal.Requested("play");Check(!page.IsVisible&&!flow.Preview.busy,"No-lives rejection stays in prelevel");modal.Requested("close");host.Service.Change(p=>{p.lives=5;p.livesRefillDueUnix=0;return true;});host.Refresh();flow.Open(1);modal.Requested("toggle:1");modal.Requested("play");host.Service.Change(p=>{p.starting[1]=0;return true;});index++;return;}
  if(index==156){if(page.IsVisible)return;Check(modal.IsVisible&&!flow.Preview.busy&&flow.Preview.message==ProfileService.BoosterUnavailable,"Reservation rule rejection restores prelevel");report.flow.Add("Recovery Back / zero-life rejection / changed stock rejects without initialization");Finish(0);}
 }catch(Exception e){report.error=e.ToString();try{if(home)Capture("Failure.png");}catch(Exception){}Finish(1);}}
 static void Finish(int code){Time.timeScale=1;report.status=code==0?"PASS_NATIVE_GAMEPLAY_LOADING_R2":"FAIL_NATIVE_GAMEPLAY_LOADING_R2";Directory.CreateDirectory(Output);File.WriteAllText(Path.Combine(Output,"Native_Review.json"),JsonUtility.ToJson(report,true));EditorApplication.update-=Tick;Application.logMessageReceived-=Log;GameLocale.Select(locale);SessionState.EraseBool(Key);View().GetType().GetProperty("selectedSizeIndex",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).SetValue(View(),previous);var group=Group();for(int i=Sizes.Length-1;i>=0;i--)group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{first+i});EditorApplication.Exit(code);}
}
}
#endif
