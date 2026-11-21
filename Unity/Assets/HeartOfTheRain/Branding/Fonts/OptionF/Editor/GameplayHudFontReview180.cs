#if UNITY_EDITOR
using System;
using System.Linq;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Branding.Fonts.Editor {
    public static class GameplayHudFontReview180 {
        public static void Run() {
            var assets=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
            Check(assets && assets.fontRoles,"Active M48 HUD has Option F roles");
            int original=GameLocale.Current,checks=0;
            try {
                for(int locale=0;locale<GameLocale.Codes.Length;locale++) {
                    GameLocale.Select(locale);
                    var owner=new GameObject("Review180 actual HUD");
                    try {
                        var feedback=owner.AddComponent<GameplayFeedback>();feedback.soundEnabled=false;
                        var hud=owner.AddComponent<GameplayHUD>();hud.enabled=false;hud.assets=assets;hud.feedback=feedback;hud.Build();
                        var goals=new[]{new Goal{family="crate",count=21},new Goal{family="moss",count=10},new Goal{family="stone",count=14},new Goal{family="pail",count=2}};
                        hud.UpdateState(12,25,goals,new BoosterInventory{hammer=0,axe=3,ram=3,atlas=3},-1,false,"Swap two neighboring tiles to line up three of the same kind.");
                        var labels=owner.GetComponentsInChildren<Text>(true);
                        Check(labels.Count(t=>t.name=="HUD section")==2,"Both section tabs use staged HUD typography");
                        Check(labels.Count(t=>t.name=="HUD goal-count")==4,"All objective counters use staged HUD typography");
                        Check(labels.Count(t=>t.name=="HUD booster-count")==4,"All booster badges use staged HUD typography");
                        foreach(var t in labels.Where(t=>t.name.StartsWith("HUD ",StringComparison.Ordinal))) {
                            string role=t.name.Substring(4);Font candidate=assets.fontRoles.GameplayHud(role);
                            Font expected=candidate && t.text.All(c=>char.IsControl(c)||candidate.HasCharacter(c))?candidate:
                                role=="helper"?assets.regular:assets.bold;
                            Check(t.font==expected,"Font or missing-glyph fallback for "+role+" in "+GameLocale.Codes[locale]);
                            Check(t.font==candidate,"Option F source font renders "+role+" in "+GameLocale.Codes[locale]);
                            var alignment=role=="goal-count"?TextAnchor.MiddleRight:TextAnchor.MiddleCenter;
                            Check(t.alignment==alignment && t.resizeTextForBestFit &&
                                  t.rectTransform.rect.width>0 && t.rectTransform.rect.height>0,
                                  "HUD text keeps its alignment and bounded box: "+role);
                            checks+=3;
                        }
                        goals[0].count=0;hud.UpdateState(12,5,goals,new BoosterInventory{hammer=0,axe=3,ram=3,atlas=3},-1,false,"");
                        var checkmark=labels.First(t=>t.name=="HUD goal-count" && t.text=="✓");
                        Font countFont=assets.fontRoles.GameplayHud("goal-count");
                        Check(checkmark.font==(countFont.HasCharacter('✓')?countFont:assets.bold),"Completion checkmark has a valid glyph fallback");
                        checks++;
                    } finally {UnityEngine.Object.DestroyImmediate(owner);}
                }
            } finally {GameLocale.Select(original);}
            OptionFFontVerification.Run();
            Debug.Log("GAMEPLAY_HUD_FONT_REVIEW180_PASS: "+checks+" font/box checks across five locales; active M48 HUD and shared Option F roles.");
        }
        static void Check(bool condition,string message) {
            if(!condition)throw new InvalidOperationException("GAMEPLAY_HUD_FONT_REVIEW180_FAIL: "+message);
        }
    }
}
#endif
