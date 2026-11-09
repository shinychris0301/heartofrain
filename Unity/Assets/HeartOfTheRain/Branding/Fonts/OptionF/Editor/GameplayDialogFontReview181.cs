#if UNITY_EDITOR
using System;
using System.Linq;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Branding.Fonts.Editor {
    public static class GameplayDialogFontReview181 {
        public static void Run() {
            var assets=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
            Check(assets && assets.fontRoles,"Active M48 dialogs have Option F roles");
            int original=GameLocale.Current,checks=0;
            var goals=new[]{new Goal{family="crate",count=21},new Goal{family="moss",count=12}};
            Action<GameplayHUD>[] dialogs={
                h=>h.ShowToolOffer(0,700,300,_=>{}),
                h=>h.ShowToolOffer(0,0,300,_=>{}),
                h=>h.ShowIntro(2,goals),
                h=>h.ShowObstacleIntroduction(ObstacleIntroductionRules.All[0],()=>{}),
                h=>h.ShowLoss("No moves left",()=>{}),
                h=>h.ShowExitConfirmation(()=>{},()=>{}),
                h=>h.ShowTutorial(),
                h=>h.ShowPause()
            };
            try {
                for(int locale=0;locale<GameLocale.Codes.Length;locale++) {
                    GameLocale.Select(locale);
                    for(int sample=0;sample<dialogs.Length;sample++) {
                        var owner=new GameObject("Review181 actual gameplay dialog");
                        try {
                            var feedback=owner.AddComponent<GameplayFeedback>();feedback.soundEnabled=false;
                            var hud=owner.AddComponent<GameplayHUD>();hud.enabled=false;hud.assets=assets;hud.feedback=feedback;hud.Build();
                            dialogs[sample](hud);
                            var labels=owner.GetComponentsInChildren<Text>(false).Where(t=>t.name.StartsWith("Dialog ",StringComparison.Ordinal)).ToArray();
                            Check(labels.Count(t=>t.name=="Dialog title")==1 && labels.Count(t=>t.name=="Dialog body")==1,
                                  "One title/body pair in "+GameLocale.Codes[locale]+" dialog "+sample);
                            foreach(var t in labels) {
                                string role=t.name.Substring(7);Font candidate=assets.fontRoles.GameplayDialog(role);
                                bool supported=candidate && t.text.All(c=>char.IsControl(c)||candidate.HasCharacter(c));
                                Font fallback=role=="body"||role=="status"?assets.regular:assets.bold;
                                Check(t.font==(supported?candidate:fallback),"Font or glyph fallback: "+role+" locale "+locale+" dialog "+sample);
                                var rect=t.rectTransform;
                                var parent=(RectTransform)rect.parent;
                                Check(rect.rect.width>0 && rect.rect.height>0 &&
                                      rect.anchoredPosition.x>=0 && -rect.anchoredPosition.y>=0 &&
                                      rect.anchoredPosition.x+rect.rect.width<=parent.rect.width+.1f &&
                                      -rect.anchoredPosition.y+rect.rect.height<=parent.rect.height+.1f &&
                                      t.alignment==TextAnchor.MiddleCenter && t.resizeTextForBestFit,
                                      "Dialog text box remains centered and inside its parent: "+role+" locale "+locale+" dialog "+sample);
                                checks+=2;
                            }
                        } finally {UnityEngine.Object.DestroyImmediate(owner);}
                    }
                }
            } finally {GameLocale.Select(original);}
            OptionFFontVerification.Run();
            Debug.Log("GAMEPLAY_DIALOG_FONT_REVIEW181_PASS: "+checks+" active dialog font/box checks across five locales and eight states.");
        }
        static void Check(bool condition,string message) {
            if(!condition)throw new InvalidOperationException("GAMEPLAY_DIALOG_FONT_REVIEW181_FAIL: "+message);
        }
    }
}
#endif
