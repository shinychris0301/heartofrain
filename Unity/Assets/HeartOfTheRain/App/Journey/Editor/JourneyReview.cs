#if UNITY_EDITOR
using System;using System.IO;using System.Collections.Generic;using System.Reflection;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;using UnityEngine.UI;using TMPro;
using HeartOfTheRain.App.Home;using HeartOfTheRain.App.Localization;using HeartOfTheRain.Branding.Fonts;
namespace HeartOfTheRain.App.Journey.Editor
{
 public static class JourneyReview
 {
  [Serializable] sealed class FontReport {public string status,unity;public int cases,checks;public List<string> failures=new List<string>();}
  static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  static void Check(FontReport report,bool value,string message){report.checks++;if(!value)report.failures.Add(message);}
  public static void RunFontStage()
  {
   string output=Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_JOURNEY_FONT_OUT")??"../Verification/Evidence/FontOptionF/JourneyEditor178_Report.json");
   Directory.CreateDirectory(Path.GetDirectoryName(output));var report=new FontReport{unity=Application.unityVersion};int original=GameLocale.Current;
   var assets=AssetDatabase.LoadAssetAtPath<JourneyAssets>("Assets/HeartOfTheRain/App/Journey/JourneyAssets.asset");
   try
   {
    Check(report,assets&&assets.home&&assets.home.fontRoles,"Journey has assigned Option F roles");
    if(!assets||!assets.home||!assets.home.fontRoles)throw new InvalidOperationException("Journey font assets missing");
    var roles=assets.home.fontRoles;var catalog=JsonUtility.FromJson<JourneyCatalog>(assets.catalog.text);
    foreach(int locale in new[]{0,1,2,3,4})foreach(var size in new[]{new Vector2(320,480),new Vector2(360,640),new Vector2(393,852),new Vector2(720,1024)})foreach(int beat in new[]{-1,0,1})
    {
     GameLocale.Select(locale);var session=new JourneySession(catalog);session.SetProgress(0);
     if(beat>=0)Check(report,session.Open(1),"Chapter 1 opens before level completion");
     if(beat==1)Check(report,session.Next()&&session.State.beat==1,"The active chapter can reach page two");
     var frame=JourneyLayout.Build(size.x,size.y,session);var owner=new GameObject("Journey font fixture");
     try
     {
      var home=owner.AddComponent<HomePage>();var page=owner.AddComponent<JourneyPage>();page.home=home;page.assets=assets;
      typeof(JourneyPage).GetMethod("Build",Private).Invoke(page,null);
      foreach(var part in new[]{"chrome","content"})
      {
       var model=part=="chrome"?frame.chrome:frame.content;
       var root=(RectTransform)typeof(JourneyPage).GetField(part,Private).GetValue(page);
       typeof(JourneyPage).GetMethod("Render",Private).Invoke(page,new object[]{model,root});
       foreach(var e in model.elements)
       {
        if(e.kind!="text"&&e.kind!="paragraph"&&e.kind!="story-title")continue;
        var node=root.Find(e.id);if(!node){foreach(Transform child in root){var found=child.Find(e.id);if(found){node=found;break;}}}
        // Nested card and reader labels can be located by their rendered name.
        if(!node)foreach(var rect in root.GetComponentsInChildren<RectTransform>(true))if(rect.name==e.id){node=rect;break;}
        Check(report,node!=null,"missing "+e.id+" locale "+locale+" "+size);
        if(!node)continue;
        if(e.id=="title")
        {
         var heading=node.GetComponent<TextMeshProUGUI>();
         Check(report,heading&&heading.font==roles.majorHeadingTmp,"Journey header TMP font locale "+locale+" "+size);
         if(heading){Check(report,!heading.richText&&!heading.raycastTarget&&heading.enableAutoSizing,"Journey header text properties locale "+locale+" "+size);var material=heading.fontSharedMaterial;Check(report,material&&material!=roles.pageHeaderTextMaterial&&Mathf.Abs(material.GetFloat("_Padding")-7f)<.001f&&Mathf.Abs(material.GetFloat("_OutlinePixels")-6.5f)<.001f&&!heading.extraPadding,"Journey header carries the stronger main-page TMP stroke locale "+locale+" "+size);}
         continue;
        }
        var labels=node.GetComponentsInChildren<Text>(true);
        Check(report,labels.Length>0,"no text for "+e.id);
        foreach(var label in labels)
        {
         Font expected=roles.Journey(e.id,e.kind);bool supported=expected!=null;
         if(supported)foreach(char c in label.text)if(!char.IsControl(c)&&!expected.HasCharacter(c)){supported=false;break;}
         var fallback=e.kind=="paragraph"?assets.home.regularFont:assets.home.boldFont;
         Check(report,label.font==(supported?expected:fallback),"font "+e.id+" locale "+locale);
         Check(report,!label.supportRichText&&!label.raycastTarget,"plain non-interactive "+e.id);
         Check(report,label.preferredWidth<=label.rectTransform.rect.width+1.5f,"width "+e.id+" locale "+locale+" "+size);
         Check(report,label.preferredHeight<=label.rectTransform.rect.height+1.5f,"height "+e.id+" locale "+locale+" "+size);
        }
       }
      }
      report.cases++;
     }
     finally{UnityEngine.Object.DestroyImmediate(owner);}
    }
   }
   catch(Exception error){report.failures.Add(error.ToString());}
   finally{GameLocale.Select(original);report.status=report.failures.Count==0?"PASS_JOURNEY_FONT_STAGE":"FAIL_JOURNEY_FONT_STAGE";File.WriteAllText(output,JsonUtility.ToJson(report,true));Debug.Log(report.status+" checks="+report.checks+" cases="+report.cases+" failures="+report.failures.Count);EditorApplication.Exit(report.failures.Count==0?0:1);}
  }
  [MenuItem("Heart of the Rain/App/M60/Open Journey Review")]
  public static void Open(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene("Assets/HeartOfTheRain/App/Journey/Scenes/M60_Journey_Review.unity");}
  [MenuItem("Heart of the Rain/App/M60/Preview Completed Chapter 1")]
  public static void Completed(){var p=UnityEngine.Object.FindFirstObjectByType<JourneyPage>();if(Application.isPlaying&&p){p.ApplyCampaignProgress(50);p.Show();}else Debug.LogWarning("Enter Play Mode in the M60 scene first. This affects Journey preview only.");}
  [MenuItem("Heart of the Rain/App/M60/Use Current Home Progress")]
  public static void Live(){var p=UnityEngine.Object.FindFirstObjectByType<JourneyPage>();if(Application.isPlaying&&p){p.UseHomeProgress();p.Show();}}
  [MenuItem("Heart of the Rain/App/M60/Capture Actual Journey Game View")]
  public static void Capture(){var p=UnityEngine.Object.FindFirstObjectByType<JourneyPage>();if(!Application.isPlaying||!p||!p.IsVisible){Debug.LogWarning("Open Journey in Play Mode first.");return;}string d=Path.GetFullPath("../ReviewCaptures");Directory.CreateDirectory(d);ScreenCapture.CaptureScreenshot(Path.Combine(d,"M60_Journey_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss")+".png"));}
  [MenuItem("Heart of the Rain/App/M60/Validate Journey Assets")]
  public static void Validate()
  {
   var a=AssetDatabase.LoadAssetAtPath<JourneyAssets>("Assets/HeartOfTheRain/App/Journey/JourneyAssets.asset");
   if(!a||!a.home||!a.preLevel||!a.catalog)throw new System.Exception("Missing Journey binding");
   var c=JsonUtility.FromJson<JourneyCatalog>(a.catalog.text);
   if(c.chapters.Length!=100)throw new System.Exception("Expected 100 story chapters");
   foreach(var sprite in a.sprites)if(!sprite.sprite)throw new System.Exception("Missing sprite "+sprite.id);
   var shared=Resources.Load<HeartOfTheRain.App.TeamsAccess.TeamsAccessAssets109>("HOTR_TeamsAccess109/Assets");
   if(!shared||a.Find("TA_Background")!=shared.Find("TA_Background"))throw new System.Exception("Journey must bind the shared Rankings/Teams background");
   foreach(var size in new[]{new Vector2(360,640),new Vector2(900,1600),new Vector2(960,540)})
   {
    var session=new JourneySession(c);
    foreach(bool reading in new[]{false,true})
    {
     if(reading&&!session.Open(1))throw new System.Exception("Chapter 1 reader unavailable");
     var frame=JourneyLayout.Build(size.x,size.y,session);
     var backdrop=frame.chrome.elements.Find(e=>e.id=="backdrop");
     if(backdrop==null||backdrop.kind!="cover"||backdrop.asset!="TA_Background")throw new System.Exception("Journey background must be the shared cover in archive and story");
     if(frame.chrome.elements.Exists(e=>e.id=="top-bar"))throw new System.Exception("Journey must not cover the shared backdrop with a separate header bar");
     if(!reading)
     {
      var title=frame.chrome.elements.Find(e=>e.id=="title");
      if(title==null||title.y!=22||title.height!=43||title.fontSize!=32||Math.Abs(title.x+title.width/2-size.x/2)>.1f||frame.viewportY-title.y-title.height<18)throw new System.Exception("Journey list must clear the fixed page title while scrolling");
      var openShade=frame.content.elements.Find(e=>e.id=="chapter-1-shade");
      var lockedVeil=frame.content.elements.Find(e=>e.id=="chapter-2-locked-overlay");
      var lockedArt=frame.content.elements.Find(e=>e.id=="chapter-2-cover");
      var lockIcon=frame.content.elements.Find(e=>e.id=="chapter-2-lock");
      if(openShade==null||openShade.height!=130||openShade.color!="#FFFFFF88"||frame.content.elements.Exists(e=>e.id=="chapter-1-locked-overlay"))throw new System.Exception("Unlocked chapter must have a subtle lower fade and no black veil");
      if(lockedVeil==null||lockedVeil.kind!="solid"||lockedVeil.color!="#0000009C"||lockedArt==null||lockedVeil.parent!=lockedArt.parent||lockIcon==null||lockIcon.width<80||frame.content.elements.FindIndex(e=>e.id==lockedVeil.id)>frame.content.elements.FindIndex(e=>e.id==lockIcon.id))throw new System.Exception("Locked chapter must darken art beneath a legible centered lock");
      continue;
     }
     var dock=frame.chrome.elements.Find(e=>e.id=="nav-journey-plate");
     var reader=frame.content.elements.Find(e=>e.id=="reader");
     var panel=frame.content.elements.Find(e=>e.id=="reader-panel");
     var art=frame.content.elements.Find(e=>e.id=="reader-art-mask");
     var next=frame.content.elements.Find(e=>e.id=="reader-next");
     if(dock!=null||reader==null||panel==null||art==null||next==null)throw new System.Exception("Story reader must fill the screen without the tab bar");
     if(frame.viewportY!=0||Math.Abs(frame.viewportHeight-size.y)>.1f||Math.Abs(reader.height-size.y)>.1f)throw new System.Exception("Story viewport must fill the safe screen");
     if(Math.Abs(panel.y+panel.height-size.y)>.1f||panel.x!=0||panel.width!=size.x||panel.y<100||art.height<panel.y)throw new System.Exception("Story image and text must fill the screen edge to edge");
     var text=frame.content.elements.Find(e=>e.id=="reader-text");
     if(text==null||next.parent!="reader-text"||text.y!=panel.y)throw new System.Exception("Story text and buttons must be anchored in the bottom panel");
    }
   }
   // Both supplied chapter stories must keep the controls inside the bottom
   // panel, including their longer endings and the narrow portrait viewport.
   int originalLocale=GameLocale.Current;
   try
   {
    foreach(int locale in new[]{0,1,2,3,4})foreach(var size in new[]{new Vector2(360,640),new Vector2(390,844)})foreach(int chapter in new[]{1,2})
    {
     GameLocale.Select(locale);
     var session=new JourneySession(c);session.SetProgress(JourneySession.FirstLevel(chapter)-1);
     if(!session.Open(chapter))throw new System.Exception("Chapter story is locked in test fixture");
     for(int beat=0;beat<2;beat++)
     {
      if(beat==1&&!session.Next())throw new System.Exception("Active chapter ending is unavailable");
      var frame=JourneyLayout.Build(size.x,size.y,session,animationAvailable:true);
      var panel=frame.content.elements.Find(e=>e.id=="reader-panel");
      var copyView=frame.content.elements.Find(e=>e.id=="reader-copy-viewport");
      var copy=frame.content.elements.Find(e=>e.id=="reader-copy");
      var next=frame.content.elements.Find(e=>e.id=="reader-next");
      if(panel==null||copyView==null||copy==null||next==null||
         next.y+next.height>panel.height-8||copyView.y+copyView.height>next.y||
         panel.y<100||panel.y+panel.height>size.y)
       throw new System.Exception("Chapter story bottom panel overflows: "+locale+" / "+chapter+" / "+beat+" / "+size);
      if(next.action!=(beat==0?"next":"reader-close")||frame.content.elements.Exists(e=>e.id=="reader-watch"))
       throw new System.Exception("Active chapter reader or completion controls are incorrect");
     }
    }
   }
   finally{GameLocale.Select(originalLocale);}
   Debug.Log("Journey list clearance and full-screen story layout valid. Android rendering still requires inspection.");
  }
 }
}
#endif
