using System;using UnityEngine;using HeartOfTheRain.App.Home;using HeartOfTheRain.App.PreLevel;
namespace HeartOfTheRain.App.Journey
{
 [CreateAssetMenu(menuName="Heart of the Rain/App/Journey Assets")]
 public sealed class JourneyAssets:ScriptableObject
 {
  public HomePageAssets home;public PreLevelAssets preLevel;public TextAsset catalog;public HomeSprite[] sprites;
  public Sprite Find(string id)
  {
   // Home and the chapter finales retain these sprites. Journey renders them
   // directly so its pageable texture cache cannot unload a shared background.
   if(id=="Chapter003")return home.chapterThreeBackground;
   if(id=="Chapter004")return home.chapterFourBackground;
   foreach(var item in sprites)if(item.id==id)return item.sprite;
   return preLevel.Find(id);
  }
  internal static string ChapterArtPath(string id)
  {
   if(id==null||id.Length!=10||!id.StartsWith("Chapter",StringComparison.Ordinal))return null;
   int chapter=0;
   for(int i=7;i<10;i++){
    int digit=id[i]-'0';if(digit<0||digit>9)return null;
    chapter=chapter*10+digit;
   }
   if(chapter<5||chapter>100)return null;
   return "GoldenHeart/ChapterIllustrations/"+id;
  }
 }
}
