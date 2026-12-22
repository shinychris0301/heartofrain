#if UNITY_EDITOR
using System.IO;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.PreLevel.Editor;
namespace HeartOfTheRain.App.Shop.Editor
{
 public static class ShopReview
 {
  static readonly string[] StartingKeys={"Rocket","Bomb","RainbowOrb","GoldenSeeker"};
  static readonly string[] ToolKeys={"ShopHammer","ShopAxe","ShopRam","ShopAtlas"};
  static readonly string[] GameplayToolKeys={"boosterHammer","boosterAxe","boosterRam","boosterAtlas"};

  [MenuItem("Heart of the Rain/App/M63/Open Shop Review")]
  public static void Open(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene("Assets/HeartOfTheRain/App/Shop/Scenes/M63_Shop_Review.unity");}
  [MenuItem("Heart of the Rain/App/M63/Reset Shop Preview")]
  public static void Reset(){var p=Object.FindFirstObjectByType<ShopPage>();if(Application.isPlaying&&p){p.ResetPreview();p.Show();}else Debug.LogWarning("Enter Play Mode in the M63 scene first.");}
  [MenuItem("Heart of the Rain/App/M63/Capture Actual Shop Game View")]
  public static void Capture(){var p=Object.FindFirstObjectByType<ShopPage>();if(!Application.isPlaying||!p||!p.IsVisible){Debug.LogWarning("Open Shop in Play Mode first.");return;}string d=Path.GetFullPath("../ReviewCaptures");Directory.CreateDirectory(d);ScreenCapture.CaptureScreenshot(Path.Combine(d,"M63_Shop_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss")+".png"));}
  [MenuItem("Heart of the Rain/App/M63/Validate Shop Assets")]
  public static void Validate()
  {
   var a=AssetDatabase.LoadAssetAtPath<ShopAssets>("Assets/HeartOfTheRain/App/Shop/ShopAssets.asset");
   if(!a||!a.teams||!a.catalog)throw new System.Exception("Missing Shop binding");
   var s=new ShopSession(JsonUtility.FromJson<ShopCatalog>(a.catalog.text));
   foreach(var v in a.sprites)if(!v.sprite)throw new System.Exception("Missing sprite "+v.id);
   foreach(var o in s.Specials)a.Find(o.art);foreach(var o in s.Mega)a.Find(o.art);foreach(var o in s.Coins)a.Find(o.art);
   var gameplay=a.teams.leaderboard.journey.preLevel.gameplay;
   PreLevelReview.ValidateStartingBoosterArt(gameplay.boards,i=>a.Find(StartingKeys[i]));
   for(int i=0;i<StartingKeys.Length;i++)
   {
    var tool=gameplay.Get(GameplayToolKeys[i]);
    if(!tool||a.Find(ToolKeys[i])!=tool)throw new System.Exception("Shop is not using the gameplay artwork for "+ToolKeys[i]);
   }
   foreach(var key in new[]{"RewardCoin","Nav_Active"})if(!a.Find(key))throw new System.Exception("Missing Shop icon "+key);
   foreach(var key in new[]{ShopButtonStyle.Preview,ShopButtonStyle.Action,ShopButtonStyle.Disabled})if(!ShopButtonSkin.Resolve(key))throw new System.Exception("Missing Shop button skin "+key);
   foreach(var key in new[]{"TA_Close_Disc","TA_Icon_Close"})if(!a.Find(key))throw new System.Exception("Missing Shop close art "+key);
   foreach(var size in new[]{new Vector2(360,640),new Vector2(900,1600),new Vector2(960,540)})
   {
    var frame=ShopLayout.Build(size.x,size.y,s,0);
    if(s.CurrentSpecial!=null)ValidateBundleArtwork(frame.specials,"slide-"+(s.Specials.Length>1?1:0)+"-offer-"+s.CurrentSpecial.id);
    foreach(var offer in s.Mega)ValidateBundleArtwork(frame.content,"offer-"+offer.id);
    foreach(var offers in new[]{s.Specials,s.Mega})foreach(var offer in offers)
    {
     if(!s.Open(offer.id))throw new System.Exception("Shop offer detail did not open for "+offer.id);
     ValidateBundleArtwork(ShopLayout.Build(size.x,size.y,s,0).overlay,"detail-rewards");
     s.Close();
    }
    foreach(var section in new[]{frame.content,frame.specials})foreach(var button in section.elements.FindAll(e=>e.id.EndsWith("-view-art",System.StringComparison.Ordinal)))
     if(button.asset!=ShopButtonStyle.Preview||!button.sliced)throw new System.Exception("Offer detail buttons must use the Shop secondary style");
    var background=frame.chrome.elements.Find(e=>e.id=="background");
    if(background==null||background.kind!="cover"||background.asset!="TA_Background"||!a.Find(background.asset))throw new System.Exception("Shop and Teams must resolve the same cover background");
    var title=frame.chrome.elements.Find(e=>e.id=="title");
    var wallet=frame.chrome.elements.Find(e=>e.id=="balance-panel");
    var walletValue=frame.chrome.elements.Find(e=>e.id=="balance");
    if(title==null||wallet==null||walletValue==null||title.x+title.width/2!=frame.width/2||wallet.x+wallet.width>title.x||walletValue.x+walletValue.width>wallet.x+wallet.width)throw new System.Exception("Centered Shop title must clear the coin wallet");
    if(size.x==360&&title.width<160)throw new System.Exception("Russian Shop title needs enough width to render at the shared page-header size");
    var journeyCatalog=new HeartOfTheRain.App.Journey.JourneyCatalog{chapters=new[]{new HeartOfTheRain.App.Journey.JourneyChapter{number=1,title="Test",art="Unrevealed"}}};
    var journey=HeartOfTheRain.App.Journey.JourneyLayout.Build(size.x,size.y,new HeartOfTheRain.App.Journey.JourneySession(journeyCatalog));
    var journeyTitle=journey.chrome.elements.Find(e=>e.id=="title");
    if(title==null||journeyTitle==null||title.y!=journeyTitle.y||title.height!=journeyTitle.height||title.fontSize!=journeyTitle.fontSize)throw new System.Exception("Shop title must align with Journey header");
    if(frame.viewportY-title.y-title.height<18)throw new System.Exception("Scrolled Shop offers must clear the fixed title");
    var dock=frame.chrome.elements.Find(e=>e.id=="nav-shop-plate");
    var note=frame.content.elements.Find(e=>e.id=="preview-note");
    if(dock==null||note==null||frame.chrome.elements.Exists(e=>e.id=="preview-note"))throw new System.Exception("Shop footer must be in scroll content, above a retained dock");
    float plateTop=HeartOfTheRain.App.Home.MainNavigationLayout.SelectedPlateTop(size.x,size.y);
    float barTop=HeartOfTheRain.App.Home.MainNavigationLayout.BarTop(size.x,size.y);
    if(System.Math.Abs(dock.y-plateTop)>.1f||frame.viewportY+frame.viewportHeight>barTop-1)throw new System.Exception("Offers viewport extends under the bar image");
    if(note.y+note.height>frame.content.height-4)throw new System.Exception("Shop footer cannot scroll fully into view");
   }
   Debug.Log("Shop gameplay icons, offer cards and details, shared background, title, bar boundary and scrolling footer valid. Purchases are unavailable in this design preview.");
  }

  static void ValidateBundleArtwork(HomeFrame frame,string id)
  {
   for(int i=0;i<StartingKeys.Length;i++)
   {
    var power=frame.elements.Find(e=>e.id==id+"-power-"+i+"-icon");
    var tool=frame.elements.Find(e=>e.id==id+"-tool-"+i);
    if(power==null||power.asset!=StartingKeys[i]||!power.preserveAspect||tool==null||tool.asset!=ToolKeys[i]||!tool.preserveAspect)
     throw new System.Exception("Shop bundle artwork is missing or out of order for "+id);
   }
  }
 }
}
#endif
