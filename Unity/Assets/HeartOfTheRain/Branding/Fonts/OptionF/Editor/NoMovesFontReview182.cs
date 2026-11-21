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
        public static void RunRewardedOffer() {
            var art=AssetDatabase.LoadAssetAtPath<NoMovesAssets>("Assets/HeartOfTheRain/Resources/HOTR_NoMoves/Design.asset");
            Check(art && art.fontRoles && art.primary && art.continuePrefab,"Rewarded continue uses the existing purchase art and fonts");
            var root=PrefabUtility.LoadPrefabContents("Assets/HeartOfTheRain/App/NoMovesDesign/Generated/ContinueOverlay_R3.prefab");
            int original=GameLocale.Current,cases=0;
            try {
                var view=root.GetComponent<NoMovesOverlayView>();
                var canvas=root.GetComponent<Canvas>();
                canvas.renderMode=RenderMode.WorldSpace;
                root.GetComponent<CanvasScaler>().enabled=false;
                view.FontRoles=art.fontRoles;view.FallbackTitle=art.titleFont;view.FallbackBody=art.bodyFont;
                var offer=ContinueOfferViewModel.Ready(new Quote{CoinCost=900,ExtraMoves=5});
                foreach(var size in new[]{new Vector2(320,568),new Vector2(393,852),new Vector2(768,1024)}) {
                    ((RectTransform)root.transform).sizeDelta=size;
                    for(int locale=0;locale<GameLocale.Codes.Length;locale++) {
                        GameLocale.Select(locale);
                        var labels=HeartOfTheRain.NoMovesEditor.NoMovesPrefabBuilder.PreviewLabels();
                        labels.WatchAd=NoMovesText.T("watchAd");
                        foreach(string status in new[]{"","adLoading","adUnavailable","adIncomplete","adApplying"}) {
                            bool busy=status=="adLoading"||status=="adApplying";
                            labels.AdStatus=status==""?null:NoMovesText.T(status);
                            view.Render(offer,0,labels,GameLocale.Codes[locale],busy);
                            Canvas.ForceUpdateCanvases();view.Relayout();
                            var watch=(RectTransform)view.RewardedButton.transform;
                            var play=(RectTransform)view.PlayButton.transform;
                            var label=watch.Find("Watch ad label").GetComponent<Text>();
                            var icon=watch.Find("Video icon").GetComponent<Image>();
                            var image=view.RewardedButton.image;
                            string scope=GameLocale.Codes[locale]+"/"+size+"/"+status;
                            Check(view.RewardedButton.gameObject.activeSelf&&image.sprite==view.PackButtonImage.sprite&&
                                  image.type==Image.Type.Sliced&&Mathf.Approximately(image.pixelsPerUnitMultiplier,view.Primary.pixelsPerUnitMultiplier)&&
                                  image.material.GetFloat("_GreenFaceToBlue")==1&&label.color==view.PackPrice.color&&
                                  view.RewardedButton.interactable==!busy&&view.PlayButton.interactable==!busy&&
                                  view.CloseButton.interactable==!busy&&view.Price.text=="900",
                                  "Rewarded/coin actions, currency and lock state "+scope);
                            Check(Mathf.Abs(watch.anchoredPosition.x*2+watch.rect.width-view.Band.rect.width)<.1f&&
                                  watch.rect.size==play.rect.size&&Mathf.Approximately(watch.anchoredPosition.x,play.anchoredPosition.x)&&
                                  -watch.anchoredPosition.y>-play.anchoredPosition.y+play.rect.height&&
                                  watch.rect.height>=44&&-watch.anchoredPosition.y+watch.rect.height<=view.Band.rect.height,
                                  "Equal-sized continue buttons line up and stay inside the panel "+scope);
                            Check(label.text==labels.WatchAd&&!label.text.Contains("+5")&&view.Amount.text=="+5",
                                  "Short localized action and separate five-move reward badge "+scope);
                            var settings=label.GetGenerationSettings(label.rectTransform.rect.size);
                            settings.resizeTextForBestFit=false;
                            settings.fontSize=label.resizeTextMaxSize;
                            Check(label.horizontalOverflow==HorizontalWrapMode.Overflow&&
                                  new TextGenerator().GetPreferredWidth(label.text,settings)/label.pixelsPerUnit<=label.rectTransform.rect.width,
                                  "The localized ad label stays on one line "+scope);
                            var video=icon.rectTransform;
                            var text=label.rectTransform;
                            Check(!icon.raycastTarget&&video.anchoredPosition.x+video.rect.width<text.anchoredPosition.x&&
                                  Mathf.Abs(video.anchoredPosition.x+text.anchoredPosition.x+text.rect.width-watch.rect.width)<.1f,
                                  "Video icon and label are centered together without overlap "+scope);
                            CheckRewardedTextFits(label,scope);
                            var feedback=view.Band.Find("Ad continue status").GetComponent<Text>();
                            Check(feedback.gameObject.activeSelf==(status!=""),"Ad feedback shown only for a status "+scope);
                            if(status!="") {
                                Check(feedback.text==labels.AdStatus&&-feedback.rectTransform.anchoredPosition.y+
                                      feedback.rectTransform.rect.height<=view.Band.rect.height,"Ad feedback fits below watch button "+scope);
                                CheckRewardedTextFits(feedback,scope);
                            }
                            cases++;
                        }
                        labels.WatchAd=labels.AdStatus=null;
                        view.Render(offer,0,labels,GameLocale.Codes[locale]);
                        Check(!view.RewardedButton.gameObject.activeSelf&&view.PlayButton.interactable,"Optional action is hidden when unavailable for this attempt");
                    }
                }
            } finally {
                GameLocale.Select(original);
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("NO_MOVES_REWARDED_LAYOUT_PASS: "+cases+" localized native R3 layouts.");
        }
        static void CheckRewardedTextFits(Text text,string scope) {
            var size=text.rectTransform.rect.size;
            var settings=text.GetGenerationSettings(size);
            settings.verticalOverflow=VerticalWrapMode.Overflow;
            settings.resizeTextForBestFit=false;
            settings.fontSize=text.resizeTextMinSize;
            float height=new TextGenerator().GetPreferredHeight(text.text,settings)/text.pixelsPerUnit;
            Check(text.font&&text.text.All(c=>char.IsControl(c)||text.font.HasCharacter(c))&&height<=size.y,
                  "Ad label fits and has all localized glyphs "+scope+" "+text.name);
        }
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
