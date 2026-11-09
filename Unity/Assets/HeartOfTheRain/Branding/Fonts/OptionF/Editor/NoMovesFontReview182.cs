#if UNITY_EDITOR
using System;
using System.Linq;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.NoMoves;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.ContinueReference;
using HeartOfTheRain.NoMovesUI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Branding.Fonts.Editor {
    public static class NoMovesFontReview182 {
        public static void Run() {
            var art=AssetDatabase.LoadAssetAtPath<NoMovesAssets>("Assets/HeartOfTheRain/Resources/HOTR_NoMoves/Design.asset");
            Check(art && art.fontRoles && art.continuePrefab,"Active continuation design and font roles are bound");
            var prefab=PrefabUtility.LoadPrefabContents("Assets/HeartOfTheRain/App/NoMovesDesign/Generated/ContinueOverlay_R3.prefab");
            int original=GameLocale.Current,checks=0;
            try {
                var view=prefab.GetComponent<NoMovesOverlayView>();Check(view,"R3 view is present");
                view.FontRoles=art.fontRoles;view.FallbackTitle=art.titleFont;view.FallbackBody=art.bodyFont;
                var fields=new[]{view.Title,view.Amount,view.Copy,view.PlayLabel,view.Price,view.Balance,view.PackName,view.PackAmount,view.PackPrice};
                var roles=new[]{"continue-title","amount","copy","action","price","balance","pack-name","pack-amount","action"};
                var bold=new[]{true,true,false,true,true,true,true,false,true};
                var states=new[]{
                    ContinueOfferViewModel.Ready(new Quote{CoinCost=900,ExtraMoves=5}),
                    ContinueOfferViewModel.Error(),
                    ContinueOfferViewModel.Loading(),
                    ContinueOfferViewModel.Unavailable()
                };
                for(int locale=0;locale<GameLocale.Codes.Length;locale++) {
                    GameLocale.Select(locale);
                    var labels=new ContinueLabels{
                        Title=NoMovesText.T("continue"),AddMoves=NoMovesText.T("addMoves"),
                        PlayOn=NoMovesText.T("play"),EndLevel=NoMovesText.T("end"),
                        Loading=NoMovesText.T("loadingOffer"),Unavailable=NoMovesText.T("unavailable"),
                        Error=NoMovesText.T("offerError"),Retry=GameLocale.T("Try again"),
                        PackName=NoMovesText.T("purse"),PackAmount=NoMovesText.T("coinAmount").Replace("{n}","1,000"),
                        PackPrice=NoMovesText.T("shop")
                    };
                    for(int state=0;state<states.Length;state++) {
                        view.Render(states[state],700,labels,GameLocale.Codes[locale]);
                        Canvas.ForceUpdateCanvases();
                        for(int i=0;i<fields.Length;i++) {
                            var t=fields[i];Font candidate=art.fontRoles.NoMoves(roles[i]);
                            bool supported=candidate && t.text.All(c=>char.IsControl(c)||candidate.HasCharacter(c));
                            Font expected=supported?candidate:bold[i]?art.titleFont:art.bodyFont;
                            Check(t.font==expected,"R3 role/fallback "+roles[i]+" locale "+locale+" state "+state);checks++;
                            Check(t.alignment==TextAnchor.MiddleCenter||t==view.PackName||t==view.PackAmount,
                                  "R3 centered text "+roles[i]+" locale "+locale+" state "+state);checks++;
                        }
                        Check(view.PlayButton.interactable==(state!=2),"Loading-only Play On block");checks++;
                    }
                }
                Check(art.fontRoles.NoMoves("notice-title")==art.fontRoles.majorHeading &&
                      art.fontRoles.NoMoves("end-title")==art.fontRoles.majorHeading &&
                      art.fontRoles.NoMoves("warning")==art.fontRoles.body &&
                      art.fontRoles.NoMoves("action")==art.fontRoles.primaryAction,
                      "Native notice/confirmation roles");
                foreach(int locale in new[]{0,1,2,3,4})foreach(string screen in new[]{"notice","confirm","waiting","shop"}) {
                    GameLocale.Select(locale);
                    var owner=new GameObject("Review182 native No Moves page");
                    try {
                        var home=owner.AddComponent<HomePage>();
                        var page=owner.AddComponent<NoMovesPage>();page.home=home;page.art=art;page.VerificationCheckout86=()=>null;
                        page.Show(screen,null,700,false);
                        foreach(var node in page.Nodes) {
                            var t=node.Value.GetComponent<Text>();if(!t)continue;
                            string role=node.Key=="Notice title"?"notice-title":node.Key=="End title"?"end-title":
                                        node.Key=="Shop title"?"shop-title":node.Key=="Continue title"?"continue-title":
                                        node.Key=="Life loss warning"?"warning":
                                        node.Key=="Shop availability"||node.Key=="Waiting title"?"status":"action";
                            Font candidate=art.fontRoles.NoMoves(role);
                            bool supported=candidate && t.text.All(c=>char.IsControl(c)||candidate.HasCharacter(c));
                            Font fallback=role=="warning"||role=="status"?art.bodyFont:art.titleFont;
                            Check(t.font==(supported?candidate:fallback),"Native "+screen+" font "+node.Key+" locale "+locale);checks++;
                            Check(t.alignment==TextAnchor.MiddleCenter && t.rectTransform.rect.width>0 && t.rectTransform.rect.height>0,
                                  "Native "+screen+" bounded label "+node.Key+" locale "+locale);checks++;
                        }
                    } finally {UnityEngine.Object.DestroyImmediate(owner);}
                }
            } finally {
                GameLocale.Select(original);
                PrefabUtility.UnloadPrefabContents(prefab);
            }
            OptionFFontVerification.Run();
            Debug.Log("NO_MOVES_FONT_REVIEW182_PASS: "+checks+" R3 and native-page locale/state text checks.");
        }
        static void Check(bool condition,string message){if(!condition)throw new InvalidOperationException("NO_MOVES_FONT_REVIEW182_FAIL: "+message);}
    }
}
#endif
