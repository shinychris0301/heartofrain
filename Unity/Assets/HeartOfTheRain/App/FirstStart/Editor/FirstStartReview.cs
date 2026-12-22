#if UNITY_EDITOR
using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Reflection;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;using UnityEngine.UI;
using HeartOfTheRain.App.Home;using HeartOfTheRain.App.Journey;using HeartOfTheRain.App.Localization;using HeartOfTheRain.App.Settings;using HeartOfTheRain.Branding.Fonts;using HeartOfTheRain.M46;
namespace HeartOfTheRain.App.FirstStart.Editor {
 public static class FirstStartReview {
  [Serializable] sealed class FontReport {public string status,unity;public int cases,checks;public List<string> failures=new List<string>();}
  sealed class Memory:ISettingsStore {readonly Dictionary<string,int> values=new Dictionary<string,int>();public int Read(string key,int fallback)=>values.TryGetValue(key,out int value)?value:fallback;public void Write(string key,int value){values[key]=value;}public void Flush(){}}
  static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  static void Check(FontReport report,bool value,string message){report.checks++;if(!value)report.failures.Add(message);}
  public static void RunFontStage()
  {
   string output=Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_FIRST_START_FONT_OUT")??"../Verification/Evidence/FontOptionF/FirstStartEditor179_Report.json");
   Directory.CreateDirectory(Path.GetDirectoryName(output));var report=new FontReport{unity=Application.unityVersion};int original=GameLocale.Current;
   try
   {
    var assets=AssetDatabase.LoadAssetAtPath<FirstStartAssets>(Root+"FirstStartAssets.asset");
    Check(report,assets&&assets.Home&&assets.Home.fontRoles,"First Start has assigned Option F roles");
    if(!assets||!assets.Home||!assets.Home.fontRoles)throw new InvalidOperationException("First Start font assets missing");
    var roles=assets.Home.fontRoles;var lessons=assets.lessons.Select(v=>JsonUtility.FromJson<LevelData>(v.text)).ToArray();
    var firstChapter=JsonUtility.FromJson<JourneyCatalog>(assets.shared.shop.teams.leaderboard.journey.catalog.text).chapters[0];
    foreach(int locale in new[]{0,1,2,3,4})foreach(var size in new[]{new Vector2(320,480),new Vector2(360,640),new Vector2(393,852),new Vector2(720,1024)})foreach(int state in new[]{0,1,2})
    {
     GameLocale.Select(locale);var session=new FirstStartSession(new Memory(),lessons);if(state>0)session.Next();
     var frame=FirstStartLayout.Build(size.x,size.y,session,firstChapter,true,state==2);
     if(session.Stage==FirstStartStage.Chapter&&(locale==0||locale==4))
     {
      var chapterTitle=frame.content.elements.Single(e=>e.id=="heading");
      var chapterCopy=frame.content.elements.Single(e=>e.id=="copy");
      Check(report,chapterTitle.text==JourneyText.Wrap(locale==4?firstChapter.russianTitle:firstChapter.title,chapterTitle.width-4,chapterTitle.fontSize,true),
       "First Start chapter title follows Journey catalog locale "+locale+" "+size);
      Check(report,chapterCopy.text==JourneyText.Wrap(locale==4?firstChapter.russianOpening:firstChapter.opening,chapterCopy.width-4,chapterCopy.fontSize),
       "First Start opening follows Journey catalog locale "+locale+" "+size);
     }
     var owner=new GameObject("First Start font fixture");
     try
     {
      var home=owner.AddComponent<HomePage>();var page=owner.AddComponent<FirstStartPage>();page.home=home;page.assets=assets;
      typeof(FirstStartPage).GetMethod("Build",Private).Invoke(page,null);
      foreach(string part in new[]{"chrome","content","overlay"})
      {
       var model=part=="chrome"?frame.chrome:part=="content"?frame.content:frame.overlay;
       var root=(RectTransform)typeof(FirstStartPage).GetField(part,Private).GetValue(page);
       typeof(FirstStartPage).GetMethod("Render",Private).Invoke(page,new object[]{model,root});
       foreach(var e in model.elements)
       {
        if(e.kind!="text"&&e.kind!="paragraph"&&e.kind!="heading")continue;
        RectTransform node=null;foreach(var rect in root.GetComponentsInChildren<RectTransform>(true))if(rect.name==e.id){node=rect;break;}
        Check(report,node!=null,"missing "+e.id+" locale "+locale+" "+size+" state "+state);
        if(!node)continue;var labels=node.GetComponentsInChildren<Text>(true);
        Check(report,labels.Length>0,"no text for "+e.id);
        foreach(var label in labels)
        {
         Font expected=roles.FirstStart(e.id,e.kind);bool supported=expected!=null;
         if(supported)foreach(char c in label.text)if(!char.IsControl(c)&&!expected.HasCharacter(c)){supported=false;break;}
         Font fallback=e.kind=="paragraph"?assets.Home.regularFont:assets.Home.boldFont;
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
   finally{GameLocale.Select(original);report.status=report.failures.Count==0?"PASS_FIRST_START_FONT_STAGE":"FAIL_FIRST_START_FONT_STAGE";File.WriteAllText(output,JsonUtility.ToJson(report,true));Debug.Log(report.status+" checks="+report.checks+" cases="+report.cases+" failures="+report.failures.Count);EditorApplication.Exit(report.failures.Count==0?0:1);}
  }
  const string Root="Assets/HeartOfTheRain/App/FirstStart/";
  [MenuItem("Heart of the Rain/App/M65/Open First Start Review")]
  public static void Review(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(Root+"Scenes/M65_First_Start_Review.unity");}
  [MenuItem("Heart of the Rain/App/M65/Open First Run Entry")]
  public static void Entry(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(Root+"Scenes/M65_First_Start.unity");}
  [MenuItem("Heart of the Rain/App/M65/Validate First Start Assets")]
  public static void Validate(){var a=AssetDatabase.LoadAssetAtPath<FirstStartAssets>(Root+"FirstStartAssets.asset");if(!a||!a.shared||!a.Home||!a.Gameplay||a.lessons==null||a.lessons.Length!=3||a.lessons.Any(v=>!v))throw new Exception("Missing First Start binding");foreach(string k in new[]{"FS_Panel","FS_Chip","Chapter01_GoldenHeart","Chapter02_GoldenHeart","AS_Globe","MusicGlyph","OffSlash","R4_Start","SelectionTick_R2"})if(!a.Find(k))throw new Exception("Missing "+k);if(!a.Gameplay.Get("Board_SelectionArt"))throw new Exception("Missing gameplay selection sprite");if(!a.shared.gameplaySettings.reviewMusic)throw new Exception("Missing review music");ValidateBackdrop(a.Find("Chapter01_GoldenHeart"));ValidateBackdrop(a.Find("Chapter02_GoldenHeart"));Debug.Log("First Start bindings and Android backdrop imports verified. Use both scenes to check replay and saved completion separately.");}

  static void ValidateBackdrop(Sprite sprite)
  {
   string path=AssetDatabase.GetAssetPath(sprite);
   var importer=(TextureImporter)AssetImporter.GetAtPath(path);
   var platform=importer.GetPlatformTextureSettings("Android");
   if(!platform.overridden)platform=importer.GetDefaultPlatformTextureSettings();
   importer.GetSourceTextureWidthAndHeight(out var width,out var height);
   if(platform.maxTextureSize<Mathf.Max(width,height)||importer.npotScale!=TextureImporterNPOTScale.None||
      platform.textureCompression!=TextureImporterCompression.Uncompressed||
      (platform.format!=TextureImporterFormat.Automatic&&platform.format!=TextureImporterFormat.RGB24))
    throw new InvalidOperationException("First Start Android backdrop must retain source dimensions and colors: "+path);
  }
  [MenuItem("Heart of the Rain/App/M65/Capture Actual First Start Game View")]
  public static void Capture(){var p=UnityEngine.Object.FindFirstObjectByType<FirstStartPage>();if(!Application.isPlaying||!p||!p.IsVisible){Debug.LogWarning("Open First Start in Play Mode first.");return;}string d=Path.GetFullPath("../ReviewCaptures");Directory.CreateDirectory(d);ScreenCapture.CaptureScreenshot(Path.Combine(d,"M65_"+p.Stage+"_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".png"));}
 }
}
#endif
