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
    foreach(int locale in new[]{0,1,2,3,4})foreach(var size in new[]{new Vector2(320,480),new Vector2(360,640),new Vector2(393,852),new Vector2(720,1024)})foreach(bool reading in new[]{false,true})
    {
     GameLocale.Select(locale);var session=new JourneySession(catalog);session.SetProgress(0);if(reading)session.Open(1);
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
         if(heading){Check(report,!heading.richText&&!heading.raycastTarget&&heading.enableAutoSizing,"Journey header text properties locale "+locale+" "+size);Check(report,heading.fontSharedMaterial==roles.pageHeaderTextMaterial&&heading.extraPadding,"Journey header carries the shared TMP stroke locale "+locale+" "+size);}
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
     var title=frame.chrome.elements.Find(e=>e.id=="title");
     if(title==null||title.y!=22||title.height!=43||title.fontSize!=32||Math.Abs(title.x+title.width/2-size.x/2)>.1f||frame.viewportY-title.y-title.height<18)throw new System.Exception("Journey content must clear the fixed page title while scrolling");
     if(!reading)continue;
     var dock=frame.chrome.elements.Find(e=>e.id=="nav-journey-plate");
     var reader=frame.content.elements.Find(e=>e.id=="reader");
     var next=frame.content.elements.Find(e=>e.id=="reader-next");
     if(dock==null||reader==null||next==null)throw new System.Exception("Story reader must retain its dock and controls");
     float plateTop=MainNavigationLayout.SelectedPlateTop(size.x,size.y);
     if(Math.Abs(dock.y-plateTop)>.1f)throw new System.Exception("Dock top and viewport boundary disagree");
     float barTop=MainNavigationLayout.BarTop(size.x,size.y);
     if(frame.viewportY+frame.viewportHeight>barTop-1)throw new System.Exception("Reader viewport extends under the bar image");
     float buttonBottom=reader.y+next.y+next.height;
     float scrollRange=Math.Max(0,frame.content.height-frame.viewportHeight);
     if(frame.viewportY+buttonBottom-scrollRange>plateTop-8)throw new System.Exception("Reader Next button cannot scroll clear of selected tab");
    }
   }
   Debug.Log("Journey shared backdrop, visible dock, bar boundary and action scroll reach valid. Android rendering still requires inspection.");
  }
 }
}
#endif
