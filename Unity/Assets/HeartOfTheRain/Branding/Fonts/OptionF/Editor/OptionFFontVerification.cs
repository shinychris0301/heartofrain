#if UNITY_EDITOR
using System;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.OnlineSocial;
using HeartOfTheRain.M47;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace HeartOfTheRain.Branding.Fonts.Editor {
    public static class OptionFFontVerification {
        const string Root="Assets/HeartOfTheRain/Branding/Fonts/OptionF";

        public static void Run() {
            var roles=AssetDatabase.LoadAssetAtPath<OptionFFontRoles>(Root+"/OptionFFontRoles.asset");
            var home=AssetDatabase.LoadAssetAtPath<HomePageAssets>("Assets/HeartOfTheRain/App/Home/HomePageAssets.asset");
            Check(roles && home && home.fontRoles==roles,"Home has the assigned Option F role asset");
            Check(roles.majorHeading && roles.primaryAction && roles.supportingLabel && roles.body,
                "All four source font weights are assigned");
            Check(roles.Home("chapter-title")==roles.majorHeading &&
                  roles.Home("coin-count")==roles.primaryAction &&
                  roles.Shop("special-heading","text")==roles.supportingLabel &&
                  roles.Shop("offer-subtext","subtext")==roles.body,
                "Home and Shop role mapping matches the approved handoff");
            Font(roles.majorHeadingTmp,roles.majorHeading,"Rubik 800");
            Font(roles.primaryActionTmp,roles.primaryAction,"Rubik 700");
            Font(roles.supportingLabelTmp,roles.supportingLabel,"Onest 700");
            Font(roles.bodyTmp,roles.body,"Onest 500");
            Leaderboard(roles,home);
            Check(roles.Teams("online-access-find-label","text")==roles.primaryAction &&
                  roles.Teams("online-directory-team-name","lefttext")==roles.supportingLabel &&
                  roles.Teams("online-about","paragraph")==roles.body,
                  "Teams access typography follows the approved role map");
            Check(roles.DailyGift("claim-label")==roles.primaryAction &&
                  roles.DailyGift("calendar-heading")==roles.supportingLabel &&
                  roles.DailyGift("intro")==roles.body,
                  "Daily Gift typography follows the approved role map");
            Check(roles.Wellworks("claim-0-label")==roles.primaryAction &&
                  roles.Wellworks("heading")==roles.supportingLabel &&
                  roles.Wellworks("progress-status")==roles.body,
                  "Wellworks typography follows the approved role map");
            Check(roles.RainCup("title")==roles.majorHeading &&
                  roles.RainCup("primary-label")==roles.primaryAction &&
                  roles.RainCup("rank-0")==roles.primaryAction &&
                  roles.RainCup("name-0")==roles.supportingLabel &&
                  roles.RainCup("list-heading")==roles.body,
                  "Rain Cup typography follows the approved role map");
            Check(roles.Profile("Title")==roles.majorHeading &&
                  roles.Profile("Rename title")==roles.majorHeading &&
                  roles.Profile("Label")==roles.primaryAction &&
                  roles.Profile("Player name")==roles.supportingLabel &&
                  roles.Profile("Editable name")==roles.body,
                  "Profile typography follows the approved role map");
            Check(roles.Settings("page-title")==roles.majorHeading &&
                  roles.Settings("save-progress-label")==roles.primaryAction &&
                  roles.Settings("language-0-label")==roles.primaryAction &&
                  roles.Settings("inventory-0-0-count")==roles.primaryAction &&
                  roles.Settings("inventory-title")==roles.supportingLabel &&
                  roles.Settings("help-0-answer")==roles.body &&
                  roles.Settings("save-progress-status")==roles.body,
                  "Settings typography follows the approved role map");
            Check(roles.Account("Account title")==roles.majorHeading &&
                  roles.Account("Account return label")==roles.primaryAction &&
                  roles.Account("Account display name")==roles.supportingLabel &&
                  roles.Account("Server account explanation")==roles.body &&
                  roles.Account("Recovery code text")==roles.body,
                  "Account modal typography follows the approved role map");
            Check(roles.Journey("title","text")==roles.majorHeading &&
                  roles.Journey("reader-heading","story-title")==roles.majorHeading &&
                  roles.Journey("chapter-1-view-text","text")==roles.primaryAction &&
                  roles.Journey("chapter-1-progress","text")==roles.supportingLabel &&
                  roles.Journey("reader-copy","paragraph")==roles.body,
                  "Journey typography follows the approved role map");
            Check(roles.FirstStart("heading","heading")==roles.majorHeading &&
                  roles.FirstStart("language-title","text")==roles.majorHeading &&
                  roles.FirstStart("next-label","text")==roles.primaryAction &&
                  roles.FirstStart("locale-name-4","text")==roles.primaryAction &&
                  roles.FirstStart("eyebrow","text")==roles.supportingLabel &&
                  roles.FirstStart("copy","paragraph")==roles.body,
                  "First Start typography follows the approved role map");
            var gameplay=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
            Check(gameplay && gameplay.fontRoles==roles &&
                  roles.GameplayHud("section")==roles.supportingLabel &&
                  roles.GameplayHud("moves")==roles.primaryAction &&
                  roles.GameplayHud("goal-count")==roles.primaryAction &&
                  roles.GameplayHud("booster-count")==roles.primaryAction &&
                  roles.GameplayHud("helper")==roles.body,
                  "Active gameplay HUD typography follows the approved role map");
            Check(roles.GameplayDialog("title")==roles.majorHeading &&
                  roles.GameplayDialog("action")==roles.primaryAction &&
                  roles.GameplayDialog("counter")==roles.primaryAction &&
                  roles.GameplayDialog("toggle")==roles.primaryAction &&
                  roles.GameplayDialog("body")==roles.body &&
                  roles.GameplayDialog("status")==roles.body,
                  "Gameplay dialog typography follows the approved role map");
            Debug.Log("OPTION_F_FONT_VERIFICATION_PASS: role bindings, TMP atlases and sample Cyrillic/Latin/RUB glyphs.");
        }

        static void Leaderboard(OptionFFontRoles roles,HomePageAssets home) {
            Check(roles.Leaderboard("online-primary-players-label","text")==roles.primaryAction &&
                  roles.Leaderboard("online-rank-name","ranknameleft115")==roles.supportingLabel &&
                  roles.Leaderboard("online-player-score-note","text")==roles.body,
                  "Leaderboard typography follows the approved role map");
            var root=new GameObject("Option F leaderboard verification");
            try {
                var surface=new OnlineSocialSurface82(root.transform,_=>null,home.regularFont,home.boldFont,
                    _=>{},_=>"",(_,__)=>{},roles);
                var chrome=new HomeFrame{width=360,height=640};
                chrome.elements.Add(new HomeElement{id="online-players-title",kind="text",text="Рейтинг игроков",x=20,y=20,width=320,height=45,fontSize=25});
                chrome.elements.Add(new HomeElement{id="online-primary-players-label",kind="text",text="Игроки",x=20,y=75,width=105,height=42,fontSize=15});
                var body=new HomeFrame{width=360,height=400};
                body.elements.Add(new HomeElement{id="online-rank-name",kind="ranknameleft115",text="Длинное имя игрока для проверки границ",x=20,y=15,width=125,height=28,fontSize=15});
                body.elements.Add(new HomeElement{id="online-player-score-note",kind="text",text="Лучшие игроки",x=20,y=55,width=180,height=25,fontSize=11});
                var dialog=new HomeFrame{width=360,height=640};
                surface.Apply(360,640,1,new Rect(0,0,360,640),640,130,400,chrome,body,dialog,
                    false,true,false,1,1,false,true);
                var heading=surface.nodes["online-players-title"].GetComponent<TextMeshProUGUI>();
                var tab=surface.nodes["online-primary-players-label"].GetComponent<Text>();
                var name=surface.nodes["online-rank-name"].GetComponent<Text>();
                var note=surface.nodes["online-player-score-note"].GetComponent<Text>();
                Check(heading && heading.font==roles.majorHeadingTmp && !heading.richText &&
                      !heading.raycastTarget && heading.enableAutoSizing,
                      "Leaderboard title uses bounded TMP without rich text or input capture");
                Check(tab && tab.font==roles.primaryAction && name && name.font==roles.supportingLabel &&
                      note && note.font==roles.body && !name.supportRichText &&
                      name.preferredWidth<=125.5f,
                      "Leaderboard tabs, names and notes use assigned fonts and fit their cells");
                surface.Apply(360,640,1,new Rect(0,0,360,640),640,130,400,chrome,body,dialog,
                    false,true,false,1,1,false,false);
                Check(surface.nodes["online-players-title"].GetComponent<Text>()!=null,
                      "Direct-chat and legacy callers retain their original renderer");
            } finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static void Font(TMP_FontAsset asset,Font source,string name) {
            Check(asset &&
                  (asset.atlasPopulationMode==AtlasPopulationMode.Static ||
                   (asset.atlasPopulationMode==AtlasPopulationMode.Dynamic && asset.sourceFontFile==source)),
                name+" has a baked atlas or retains its dynamic source font");
            Check(asset.material && asset.material.shader && asset.atlasTexture,
                name+" has a usable material and atlas");
            Check(asset.atlasRenderMode==GlyphRenderMode.SMOOTH_HINTED,
                name+" uses the hinted bitmap atlas without the SDF baseline fringe");
            foreach(char glyph in "АЯёжÉé0123456789₽…")
                Check(asset.HasCharacter(glyph),name+" contains "+glyph);
        }

        static void Check(bool value,string message) {
            if(!value) throw new InvalidOperationException("OPTION_F_FONT_VERIFICATION_FAIL: "+message);
        }
    }
}
#endif
