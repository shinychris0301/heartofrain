#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Celebrations;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Localization;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Branding.Fonts.Editor {
    public static class ChapterCelebrationFontReview183 {
        static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static readonly string[] Names={"Chapter title","Chapter name","Chapter range","Speaker","Story text","Continue text"};
        public static void Run() {
            var assets=AssetDatabase.LoadAssetAtPath<CelebrationAssets>("Assets/HeartOfTheRain/App/Celebrations/Resources/M67_CelebrationAssets.asset");
            Check(assets && assets.ui && assets.ui.preLevel && assets.ui.preLevel.home && assets.ui.preLevel.home.fontRoles,
                  "Active Chapter 1 celebration has Option F roles");
            Check(ChapterCelebrationPlayer.Available(1),"Chapter 1 finale assets are available");
            int original=GameLocale.Current,checks=0;
            var roles=assets.ui.preLevel.home.fontRoles;
            try {
                for(int locale=0;locale<GameLocale.Codes.Length;locale++) {
                    GameLocale.Select(locale);
                    var owner=new GameObject("Review183 active chapter finale");
                    try {
                        var home=owner.AddComponent<HomePage>();
                        Check(ChapterCelebrationPlayer.TryPlay(home,1,()=>{}),"Chapter 1 finale opens in "+GameLocale.Codes[locale]);
                        var player=owner.GetComponent<ChapterCelebrationPlayer>();
                        var playback=typeof(ChapterCelebrationPlayer).GetField("playback",Private).GetValue(player) as CelebrationPlaybackSession;
                        var plaque=player.GetComponentsInChildren<RectTransform>(true).Single(r=>r.name=="Chapter plaque");
                        var plaqueLabels=player.GetComponentsInChildren<Text>(true);
                        var title=plaqueLabels.Single(t=>t.name=="Chapter title").rectTransform;
                        var chapterNameRect=plaqueLabels.Single(t=>t.name=="Chapter name").rectTransform;
                        var range=plaqueLabels.Single(t=>t.name=="Chapter range").rectTransform;
                        float top=-plaque.anchoredPosition.y;
                        Check(-title.anchoredPosition.y-top>=18f,"Chapter title clears the raised plaque border in "+GameLocale.Codes[locale]);checks++;
                        Check(-title.anchoredPosition.y < -chapterNameRect.anchoredPosition.y && -chapterNameRect.anchoredPosition.y < -range.anchoredPosition.y,
                              "Chapter lines retain their order in "+GameLocale.Codes[locale]);checks++;
                        Check(-range.anchoredPosition.y+range.rect.height<=top+plaque.rect.height-8f,
                              "Chapter range remains inside the plaque in "+GameLocale.Codes[locale]);checks++;
                        for(int beat=0;beat<3;beat++) {
                            if(beat>0){playback.Advance(3f,true);typeof(ChapterCelebrationPlayer).GetMethod("Sample",Private).Invoke(player,null);}
                            var labels=player.GetComponentsInChildren<Text>(true);
                            foreach(string name in Names) {
                                var label=labels.Single(t=>t.name==name);
                                Font candidate=roles.ChapterCelebration(name);
                                bool supported=candidate && label.text.All(c=>char.IsControl(c)||candidate.HasCharacter(c));
                                Font fallback=name=="Story text"?assets.ui.preLevel.home.regularFont:assets.ui.preLevel.home.boldFont;
                                Check(label.font==(supported?candidate:fallback),"Chapter font "+name+" locale "+locale+" beat "+beat);checks++;
                                Check(label.rectTransform.rect.width>0 && label.rectTransform.rect.height>0 &&
                                      label.alignment==TextAnchor.MiddleCenter && !label.supportRichText,
                                      "Chapter bounded plain label "+name+" locale "+locale+" beat "+beat);checks++;
                            }
                        }
                        player.Cancel();
                    } finally {UnityEngine.Object.DestroyImmediate(owner);}
                }
            } finally {GameLocale.Select(original);}
            OptionFFontVerification.Run();
            Debug.Log("CHAPTER_CELEBRATION_FONT_REVIEW183_PASS: "+checks+" text checks across five locales and three story beats.");
        }
        static void Check(bool condition,string message){if(!condition)throw new InvalidOperationException("CHAPTER_CELEBRATION_FONT_REVIEW183_FAIL: "+message);}
    }
}
#endif
