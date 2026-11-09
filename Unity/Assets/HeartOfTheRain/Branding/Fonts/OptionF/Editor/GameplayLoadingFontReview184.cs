#if UNITY_EDITOR
using System;
using System.Linq;
using HeartOfTheRain.App.GameplayLoading;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Localization;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Branding.Fonts.Editor {
    public static class GameplayLoadingFontReview184 {
        public static void Run() {
            var homeAssets=AssetDatabase.LoadAssetAtPath<HomePageAssets>("Assets/HeartOfTheRain/App/Home/HomePageAssets.asset");
            Check(homeAssets && homeAssets.fontRoles && homeAssets.boldFont,"Active Home font binding");
            var art=GameplayLoadingAssets.Load();
            Check(art && art.Find("LT_Background") && art.Find("LT_RainPattern"),"Active loading artwork");
            int original=GameLocale.Current,checks=0;
            try {
                for(int locale=0;locale<GameLocale.Codes.Length;locale++) {
                    GameLocale.Select(locale);
                    for(int state=0;state<4;state++) {
                        var owner=new GameObject("Review184 loading typography");
                        try {
                            var home=owner.AddComponent<HomePage>();
                            var page=owner.AddComponent<GameplayLoadingPage>();
                            page.home=home;page.font=homeAssets.boldFont;page.fontRoles=homeAssets.fontRoles;page.art=art;
                            page.Begin(state!=3,state==0,state==1);
                            if(state==2)page.ShowFailure();
                            Check(page.IsVisible && page.IsFailure==(state==2),"Visible loading state "+locale+":"+state);checks++;
                            var labels=page.GetComponentsInChildren<Text>(true);
                            Check(labels.Length==8,"Actual loading labels "+locale+":"+state);checks++;
                            foreach(var label in labels) {
                                var candidate=homeAssets.fontRoles.GameplayLoading(label.name);
                                bool supported=candidate && label.text.All(c=>char.IsControl(c)||candidate.HasCharacter(c));
                                Check(label.font==(supported?candidate:homeAssets.boldFont),"Localized font "+label.name+" "+locale+":"+state);checks++;
                                Check(label.rectTransform.rect.width>0 && label.rectTransform.rect.height>0 &&
                                      label.alignment==TextAnchor.MiddleCenter && !label.supportRichText && !label.raycastTarget,
                                      "Bounded plain label "+label.name+" "+locale+":"+state);checks++;
                                if(label.gameObject.activeInHierarchy && label.text.Length>0 && !label.resizeTextForBestFit) {
                                    Check(label.preferredHeight<=label.rectTransform.rect.height+2f,"No vertical clipping "+label.name+" "+locale+":"+state);checks++;
                                }
                            }
                            Check(labels.Single(t=>t.name=="Power-up tip").gameObject.activeSelf==(state<2),"Eligible tip visibility "+locale+":"+state);checks++;
                            Check(labels.Single(t=>t.name=="Recovery detail").gameObject.activeSelf==(state==2),"Recovery-only detail "+locale+":"+state);checks++;
                            page.Hide();
                        } finally {UnityEngine.Object.DestroyImmediate(owner);}
                    }
                }
            } finally {GameLocale.Select(original);}
            OptionFFontVerification.Run();
            Debug.Log("GAMEPLAY_LOADING_FONT_REVIEW184_PASS: "+checks+" checks across five locales and four loading states.");
        }
        static void Check(bool condition,string message){if(!condition)throw new InvalidOperationException("GAMEPLAY_LOADING_FONT_REVIEW184_FAIL: "+message);}
    }
}
#endif
