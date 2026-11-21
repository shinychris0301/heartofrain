using System;
using TMPro;
using UnityEngine;

namespace HeartOfTheRain.Branding.Fonts {
    // Most screens still use uGUI Text. Keep their source-font bindings
    // alongside the hinted bitmap TMP atlases used by migrated headings.
    [CreateAssetMenu(menuName="Heart of the Rain/Branding/Option F Font Roles")]
    public sealed class OptionFFontRoles : ScriptableObject {
        public Font majorHeading;
        public Font primaryAction;
        public Font supportingLabel;
        public Font body;
        public TMP_FontAsset majorHeadingTmp;
        public TMP_FontAsset primaryActionTmp;
        public TMP_FontAsset supportingLabelTmp;
        public TMP_FontAsset bodyTmp;
        public Material pageHeaderTextMaterial;
        static Material mainPageHeaderMaterial;
        static Material mainPageHeaderSource;
        static Texture mainPageHeaderAtlas;

        public static void ApplyPageHeader(TMP_Text label,OptionFFontRoles roles) {
            if(!label||!roles||!roles.pageHeaderTextMaterial||!label.font||
               roles.pageHeaderTextMaterial.mainTexture!=label.font.atlasTexture)return;
            label.fontSharedMaterial=roles.pageHeaderTextMaterial;
            // One nominal size for the shared page header; existing auto-size
            // still handles long translations inside each page's title slot.
            label.fontSize=31f;
            label.fontSizeMax=31f;
            label.extraPadding=true;
            label.enableVertexGradient=true;
            label.colorGradient=new VertexGradient(Color.white,Color.white,
                new Color32(232,216,179,255),new Color32(232,216,179,255));
            label.color=Color.white;
        }

        // Keep the existing preset for event/dialog headings. The four main
        // page titles get more room for their blue outline and lower navy shadow.
        public static void ApplyMainPageHeader(TMP_Text label,OptionFFontRoles roles) {
            ApplyPageHeader(label,roles);
            if(!label||!roles||!roles.pageHeaderTextMaterial||!label.font||
               roles.pageHeaderTextMaterial.mainTexture!=label.font.atlasTexture)return;
            if(!mainPageHeaderMaterial||mainPageHeaderSource!=roles.pageHeaderTextMaterial||
               mainPageHeaderAtlas!=label.font.atlasTexture) {
                mainPageHeaderSource=roles.pageHeaderTextMaterial;
                mainPageHeaderAtlas=label.font.atlasTexture;
                mainPageHeaderMaterial=new Material(mainPageHeaderSource) {
                    name="Main Page Header Rubik 800",
                    hideFlags=HideFlags.HideAndDontSave
                };
                // With TMP's built-in 1 px margin, the 8 px quad padding plus
                // the 6.5 px sample radius stays inside the 18 px glyph gap.
                mainPageHeaderMaterial.SetFloat("_Padding",7f);
                mainPageHeaderMaterial.SetFloat("_OutlinePixels",6.5f);
                mainPageHeaderMaterial.SetColor("_OutlineColor",new Color32(3,64,139,255));
                mainPageHeaderMaterial.SetFloat("_ShadowX",1.5f);
                mainPageHeaderMaterial.SetFloat("_ShadowY",4.5f);
                mainPageHeaderMaterial.SetColor("_ShadowColor",new Color32(2,18,30,255));
            }
            label.extraPadding=false;
            label.fontSharedMaterial=mainPageHeaderMaterial;
        }

        public static void SetNoWrap(TMP_Text label) {
#if UNITY_6000_0_OR_NEWER
            label.textWrappingMode=TextWrappingModes.NoWrap;
#else
            label.enableWordWrapping=false;
#endif
        }

        public Font Home(string id) {
            if (id=="chapter-title" || id=="start-label") return majorHeading;
            if (id=="coin-count" || id=="life-count" || id=="home-label" ||
                (id!=null && id.EndsWith("-title",StringComparison.Ordinal))) return primaryAction;
            return supportingLabel;
        }

        public Font Shop(string id,string kind) {
            if (id=="shop-title" || id=="title") return majorHeading;
            if (kind=="adparagraph" || (kind!=null && kind.Contains("subtext"))) return body;
            if (id!=null && (id.Contains("heading") || id.Contains("section"))) return supportingLabel;
            return primaryAction;
        }

        public Font Dialog(string id) {
            if (id=="level" || id=="lives-title") return majorHeading;
            if (id=="play-text" || id=="refill-text" ||
                (id!=null && id.StartsWith("target-count-",StringComparison.Ordinal))) return primaryAction;
            if (id=="feedback" || id=="life-timer" || id=="refill-unaffordable") return body;
            return supportingLabel;
        }

        public Font Leaderboard(string id,string kind) {
            if(kind=="paragraph" || (id!=null &&
                (id.Contains("-note") || id.Contains("-place") || id.Contains("-status") ||
                 id.Contains("-score-label")))) return body;
            if(kind=="rankname115" || kind=="ranknameleft115" ||
               (id!=null && id.Contains("-name"))) return supportingLabel;
            if(id!=null && (id.EndsWith("-label",StringComparison.Ordinal) ||
                            id.Contains("-score") || id.Contains("-rank"))) return primaryAction;
            return supportingLabel;
        }

        public Font Teams(string id,string kind) {
            if(kind=="paragraph" || (id!=null &&
                (id.Contains("-about") || id.Contains("-description") ||
                 id.Contains("-notice") || id.Contains("-hint")))) return body;
            if(id!=null && id.EndsWith("-label",StringComparison.Ordinal)) return primaryAction;
            return supportingLabel;
        }

        public Font DailyGift(string id) {
            if(id=="title") return majorHeading;
            if(id=="claim-label" || id=="hero-quantity" || id=="hero-plus" ||
               id=="bonus-plus" || (id!=null && id.Contains("-quantity"))) return primaryAction;
            if(id=="intro" || id=="status" || id=="preview" || id=="bonus-note" ||
               id=="hero-name" || id=="calendar-progress") return body;
            return supportingLabel;
        }

        public Font Wellworks(string id) {
            if(id=="title") return majorHeading;
            if(id=="progress-count" || id=="retry-label" ||
               (id!=null && (id.StartsWith("quantity-",StringComparison.Ordinal) ||
                             id.StartsWith("stage-title-",StringComparison.Ordinal) ||
                             id.StartsWith("claim-",StringComparison.Ordinal) && id.EndsWith("-label",StringComparison.Ordinal)))) return primaryAction;
            if(id=="intro" || id=="status" || id=="preview" || id=="progress-status" ||
               id=="collected-count" || (id!=null && (id.Contains("-levels") || id.StartsWith("state-label-",StringComparison.Ordinal)))) return body;
            return supportingLabel;
        }

        public Font RainCup(string id) {
            if(id=="title") return majorHeading;
            if(id=="intro" || id=="status" || id=="hero-note" || id=="list-heading" ||
               id=="empty-label" || id=="timer" || id=="rank-summary" ||
               (id!=null && (id.StartsWith("points-label-",StringComparison.Ordinal) ||
               id.StartsWith("you-",StringComparison.Ordinal)))) return body;
            if(id=="primary-label" || id=="standings-label" || id=="rewards-label" ||
               id=="score-count" || (id!=null && (id.StartsWith("rank-",StringComparison.Ordinal) ||
               id.StartsWith("points-",StringComparison.Ordinal) ||
               id.StartsWith("quantity-",StringComparison.Ordinal)))) return primaryAction;
            return supportingLabel;
        }

        public Font Profile(string id) {
            if(id=="Title" || id=="Rename title" || id=="Section title") return majorHeading;
            if(id=="Label" || id=="Level value" ||
               (id!=null && id.StartsWith("Stat value ",StringComparison.Ordinal))) return primaryAction;
            if(id=="Rename hint" || id=="Name error" || id=="Editable name") return body;
            return supportingLabel;
        }

        public Font Settings(string id) {
            if(id=="page-title") return majorHeading;
            if(id=="save-progress-label" || id=="return-label" ||
               id=="inventory-shop-label" || id=="terms-label" || id=="privacy-label" ||
               (id!=null && (id.StartsWith("language-",StringComparison.Ordinal) &&
                              id.EndsWith("-label",StringComparison.Ordinal) ||
                              id.StartsWith("inventory-",StringComparison.Ordinal) &&
                              id.EndsWith("-count",StringComparison.Ordinal) ||
                              id.StartsWith("preference-",StringComparison.Ordinal) &&
                              id.EndsWith("-state",StringComparison.Ordinal)))) return primaryAction;
            if(id=="save-progress-status" || id=="notice-message" ||
               (id!=null && (id.EndsWith("-subtitle",StringComparison.Ordinal) ||
                              id.EndsWith("-note",StringComparison.Ordinal) ||
                              id.EndsWith("-answer",StringComparison.Ordinal)))) return body;
            return supportingLabel;
        }

        public Font Account(string id) {
            if(id=="Account title") return majorHeading;
            if(id!=null && id.EndsWith(" label",StringComparison.Ordinal)) return primaryAction;
            if(id=="Account display name" || id=="Journey level" || id=="Sync status" ||
               id=="Server account notice") return supportingLabel;
            return body;
        }

        public Font Journey(string id,string kind) {
            if(id=="title" || kind=="story-title") return majorHeading;
            if(id!=null && (id.EndsWith("-text",StringComparison.Ordinal) ||
                            id.EndsWith("-locked",StringComparison.Ordinal))) return primaryAction;
            if(kind=="paragraph" || id=="reader-next-lock" || id=="reader-page") return body;
            return supportingLabel;
        }

        public Font FirstStart(string id,string kind) {
            if(kind=="heading" || id=="language-title") return majorHeading;
            if(id=="next-label" || id=="next-label-retry" || id=="skip-label" ||
               id=="language-label" || (id!=null && id.StartsWith("locale-name-",StringComparison.Ordinal))) return primaryAction;
            if(kind=="paragraph" || id=="scroll-cue") return body;
            return supportingLabel;
        }

        public Font GameplayHud(string id) {
            if(id=="moves" || id=="goal-count" || id=="booster-count") return primaryAction;
            if(id=="helper") return body;
            return supportingLabel;
        }

        public Font GameplayDialog(string id) {
            if(id=="title") return majorHeading;
            if(id=="action" || id=="counter" || id=="toggle") return primaryAction;
            return body;
        }

        public Font NoMoves(string id) {
            if(id=="notice-title" || id=="continue-title" || id=="end-title" || id=="shop-title") return majorHeading;
            if(id=="copy" || id=="status" || id=="warning" || id=="pack-amount") return body;
            if(id=="pack-name") return supportingLabel;
            return primaryAction;
        }

        public Font ChapterCelebration(string id) {
            if(id=="Chapter title") return majorHeading;
            if(id=="Continue text") return primaryAction;
            if(id=="Story text") return body;
            return supportingLabel;
        }

        public Font GameplayLoading(string id) {
            if(id=="Power-up tip") return majorHeading;
            if(id=="Label") return primaryAction;
            if(id=="Recovery detail") return body;
            return supportingLabel;
        }
    }
}
