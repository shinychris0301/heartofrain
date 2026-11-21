#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Advertising;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.App.Shop;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification {
    [InitializeOnLoad] public static class RewardedAdsUi85Verification {
        const string Key="HOTR.AdUi85";const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static string Output=>Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_REWARDED_ADS85_OUTPUT")??"../Verification/Evidence/ShopAds85");
        [Serializable] sealed class Report {public string status="RUNNING",utc,unity,scope="Actual Unity Shop renderer across five locales and three sizes. Playback, native receipt recovery and coin reveal use a controlled provider and an isolated wallet.";public int checks,cases;public List<string> errors=new List<string>(),captures=new List<string>();}
        static Report report;static HomePage home;static ShopPage shop;static int index,phase;static double began,next,revealDeadline;static string before;
        static RewardedAdsUi85Verification(){if(SessionState.GetBool(Key,false))Attach();}
        public static void Run(){SessionState.SetBool(Key,true);SessionState.SetInt(Key+".locale",GameLocale.Current);EditorSceneManager.OpenScene("Assets/HeartOfTheRain/App/Shop/Scenes/M63_Shop_Review.unity");var fixtureHome=UnityEngine.Object.FindFirstObjectByType<HomePage>();var review=fixtureHome.gameObject.AddComponent<HeartOfTheRain.App.FirstStart.FirstStartPage>();review.reviewAlways=true;review.enabled=false;typeof(ProfileM71Verification).GetMethod("SetupSizes",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);EditorApplication.isPlaying=true;}
        static void Attach(){report=new Report{utc=DateTime.UtcNow.ToString("o"),unity=Application.unityVersion};began=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}
        static void Log(string text,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)report.errors.Add(text+"\n"+stack);}
        static void Check(bool condition,string code){report.checks++;if(!condition)throw new InvalidOperationException(code);}
        static T Field<T>(object value,string key)=>(T)value.GetType().GetField(key,Private).GetValue(value);
        static void SetField(object value,string key,object field)=>value.GetType().GetField(key,Private).SetValue(value,field);
        static EditorWindow View()=>EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));
        static void Size(int size){View().GetType().GetProperty("selectedSizeIndex",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).SetValue(View(),SessionState.GetInt("HOTR.M71.Verification.first",0)+size);}
        static void RenderView(AdShopView85 view){
            typeof(ShopPage).GetMethod("ReflowView",Private).Invoke(shop,new object[]{1f,view});
            Canvas.ForceUpdateCanvases();
        }
        static void Case(){
            GameLocale.Select(index%5);shop.Show();home.State.reduceMotion=true;typeof(ShopPage).GetMethod("Reflow",Private).Invoke(shop,new object[]{1f});Canvas.ForceUpdateCanvases();
            var nodes=Field<Dictionary<string,RectTransform>>(shop,"nodes");var button=nodes["ad-action"].GetComponent<Button>();
            var title=nodes["title"].GetComponent<TMPro.TextMeshProUGUI>();
            var titleMaterial=title?title.fontSharedMaterial:null;
            Check(titleMaterial&&titleMaterial.mainTexture==title.font.atlasTexture&&
                Mathf.Approximately(titleMaterial.GetFloat("_Padding"),7f)&&
                Mathf.Approximately(titleMaterial.GetFloat("_OutlinePixels"),6.5f)&&!title.extraPadding,
                "Shop title uses the stronger shared page outline");
            Check(!button.interactable&&nodes["ad-action-label"].GetComponent<Text>().text==AdText85.T("unavailableAction"),"No SDK/publisher keeps the ad action disabled");
            var unavailable=nodes["ad-status"].GetComponent<Text>();
            Check(unavailable.text==AdText85.T("unavailable")&&unavailable.preferredHeight<=unavailable.rectTransform.rect.height+.5f,"Unavailable player gets a visible reason");
            Check(nodes["ad-action"].rect.height>=44,"Actual disabled button retains touch bounds");
            Check(nodes["ad-action-art"].GetComponent<Image>().sprite==ShopButtonSkin.Resolve(ShopButtonStyle.Disabled),"Unavailable ad uses the Shop disabled button skin");
            CheckBackground(nodes);
            if(index==4||index==9||index==14)Capture("Unavailable_Russian_"+Screen.width+"x"+Screen.height);
            var state=new AdCardState85{present=true,installed=true,local=true,ready=true,idle=true,
                status=new AdStatus85{available=true,rewardCoins=LocalRewardedPolicy143.RewardCoins}};
            var ready=AdShopView85.Build(state);
            RenderView(ready);
            var video=nodes["ad-video-art"].GetComponent<Image>();var coin=nodes["ad-reward-coin"].GetComponent<Image>();
            var amount=nodes["ad-reward-count"].GetComponent<Text>();
            Check(video.sprite==shop.assets.Find("Rewarded_Video_Icon")&&video.sprite&&video.type==Image.Type.Simple&&video.preserveAspect,"Video reward uses the approved medallion artwork");
            Check(coin.sprite==shop.assets.Find("RewardCoin")&&coin.sprite&&coin.type==Image.Type.Simple&&coin.preserveAspect,"Reward uses the approved coin artwork");
            Check(amount.text=="+50"&&amount.fontSize>=24,"Completed video amount reads as a large +50");
            Check(!nodes.ContainsKey("ad-policy")&&!nodes.ContainsKey("ad-title")&&!nodes.ContainsKey("ad-status"),"Only amount and action are visible when ready");
            var watch=nodes["ad-action"];var watchText=nodes["ad-action-label"].GetComponent<Text>();watchText.font.RequestCharactersInTexture(watchText.text,watchText.fontSize,watchText.fontStyle);
            var card=nodes["ad-card"];
            CheckBackground(nodes);
            Check(watch.rect.width>=136&&watch.rect.height>=44&&watch.anchoredPosition.x>video.rectTransform.anchoredPosition.x+video.rectTransform.rect.width/2&&
                watch.anchoredPosition.x+watch.rect.width<card.anchoredPosition.x+card.rect.width,"Watch video button fits alongside the illustration");
            Check(watch.GetComponent<HomeControlLabel>().label.Contains(AdText85.T("policy")),"Watch control announces the reward for a completed video");
            Check(watchText.preferredWidth<=watchText.rectTransform.rect.width+1&&watchText.preferredHeight<=watchText.rectTransform.rect.height+1,"Localized video caption fits its compact button");
            Check(nodes["ad-action-art"].GetComponent<Image>().sprite==ShopButtonSkin.Resolve(ShopButtonStyle.Action),"Ready ad uses the Shop primary button skin");
            if(index==4||index==9||index==14)Capture("Ready_Russian_"+Screen.width+"x"+Screen.height);
            state.error="FixtureVideoError";RenderView(AdShopView85.Build(state));
            var status=nodes["ad-status"].GetComponent<Text>();
            Check(status.text==AdText85.T("failed")&&status.preferredHeight<=status.rectTransform.rect.height+.5f,"Failure notice fits without replacing the reward artwork");
            state.error=null;state.busy=state.loading=true;RenderView(AdShopView85.Build(state));
            Check(nodes["ad-status"].GetComponent<Text>().text==AdText85.T("loading"),"Card displays localized video loading and playback guidance");
            Check(!nodes["ad-action"].GetComponent<Button>().interactable,"Loading disables the watch action");
            CheckNoAdModal(nodes);
            foreach(var text in shop.GetComponentsInChildren<Text>().Where(t=>t.gameObject.activeInHierarchy&&t.name.StartsWith("ad-",StringComparison.Ordinal))){
                text.font.RequestCharactersInTexture(text.text,text.fontSize,text.fontStyle);
                Check(text.text.All(c=>char.IsWhiteSpace(c)||text.font.HasCharacter(c)),"Actual ad text font glyphs "+index+"/"+text.name);
                Check(text.preferredHeight<=text.rectTransform.rect.height+.5f,"Actual ad text height "+index+"/"+text.name);
                if(text.horizontalOverflow!=HorizontalWrapMode.Wrap)Check(text.preferredWidth<=text.rectTransform.rect.width+.5f,"Actual ad text width "+index+"/"+text.name);
                Check(text.fontSize>=9,"Ad labels remain legible "+index+"/"+text.name);
            }
            if(index==4||index==9||index==14)Capture("Loading_Russian_"+Screen.width+"x"+Screen.height);
            Check(JsonUtility.ToJson(home.State)==before,"UI inspection leaves economy unchanged");report.cases++;
        }
        static void CheckNoAdModal(Dictionary<string,RectTransform> nodes){
            Check(!nodes.ContainsKey("ad-shade")&&!nodes.Keys.Any(key=>key.StartsWith("ad-consent-",StringComparison.Ordinal)),
                "The Shop shows no separate ad confirmation modal");
        }
        sealed class AdProbe:IRewardedAdsProvider85 {
            public bool Installed=>true;
            public int loads,shows;
            public bool disposed;
            public Action<bool,string> OnLoad;
            public Action<RewardedSignal85> OnSignal;
            public Action OnEarned;
            public void Load(Action<bool,string> complete){loads++;OnLoad=complete;}
            public void Show(Action<RewardedSignal85> signal){shows++;OnSignal=signal;}
            public void Dispose(){disposed=true;}
        }
        static RewardedShop85 rewarded;
        static PlayerProfileHost profile;
        static PlayerProfile originalWallet;
        static AdProbe played;
        static LocalRewardedInbox inbox;
        static Text balance;
        static bool sawRewardReveal,sawCoinTransfer,sawWalletArrival,sawIntermediateCount;
        const int CompactWallet=123451;
        static int playbackRequests;
        static Transform CoinReveal=>Field<RectTransform>(shop,"safe").Find("Shop coin reward reveal");
        static Text CoinFeedback=>shop.GetComponentsInChildren<Text>(true).FirstOrDefault(text=>text.name=="Video coin reward");
        static bool FeedbackVisible=>CoinFeedback&&CoinFeedback.gameObject.activeInHierarchy;
        static bool VisibleEffect(string name){
            var reveal=CoinReveal;
            var effect=reveal?reveal.Find(name):null;
            var graphic=effect?effect.GetComponent<Graphic>():null;
            return graphic&&graphic.isActiveAndEnabled&&graphic.color.a>.01f;
        }
        static bool TransferVisible()=>Enumerable.Range(1,7).Any(index=>VisibleEffect("Reward transfer coin "+index));
        static bool CardRewardHasOpacity(float opacity){
            var nodes=Field<Dictionary<string,RectTransform>>(shop,"nodes");
            return Mathf.Approximately(nodes["ad-reward-count"].GetComponent<Graphic>().color.a,opacity)&&
                Mathf.Approximately(nodes["ad-reward-coin"].GetComponent<Graphic>().color.a,opacity);
        }
        static Text CurrentBalance=>Field<Dictionary<string,RectTransform>>(shop,"nodes")["balance"].GetComponent<Text>();
        static void Foreground(bool focused){
            typeof(HomePage).GetMethod("OnApplicationPause",Private).Invoke(home,new object[]{false});
            typeof(HomePage).GetMethod("OnApplicationFocus",Private).Invoke(home,new object[]{focused});
        }
        static void CheckRevealDeadline(){
            if(EditorApplication.timeSinceStartup<=revealDeadline)return;
            bool committing=(bool)typeof(ShopPage).GetProperty("PaymentCommitting",Private).GetValue(shop);
            throw new TimeoutException("Coin reveal phase "+phase+" did not advance. Shop="+shop.IsVisible+
                " blocked="+committing+" focused="+Field<bool>(home,"rewardFocused")+" paused="+Field<bool>(home,"rewardPaused")+
                " read="+CurrentBalance.text+" original="+HomeLayoutEngine.CompactNumber(originalWallet.coins)+
                " feedback="+FeedbackVisible+" amount="+Field<int>(shop,"adCoinAmount")+" elapsed="+Field<float>(shop,"adCoinElapsed"));
        }
        static void BeginPlayback(){
            profile=home.GetComponent<PlayerProfileHost>();
            Check(profile&&profile.IsTransient&&profile.Ready,"One-tap test uses the isolated preview profile");
            typeof(PlayerProfileHost).GetProperty(nameof(PlayerProfileHost.LocalEconomyMode)).SetValue(profile,true);
            profile.Service.Change(p=>{p.coins=1250;return true;});
            Check(profile.Refresh(),"The first ad starts from an exact, non-compact wallet balance");
            originalWallet=profile.Service.Read();
            inbox=new LocalRewardedInbox(Path.Combine(Output,"Native","VideoCoinInbox"));
            SetField(profile,"rewardedInbox",inbox);
            rewarded=Field<RewardedShop85>(shop,"rewarded");
            SetField(rewarded,"config",new RewardedAdsConfiguration85{enabled=true});
            SetField(rewarded,"localProfile",profile);
            SetField(rewarded,"installed",null);
            rewarded.VerificationProviderFactory=(privacy,nativeCompletion)=>{
                if(!privacy.Accepted)return new AdProbe();
                Check(!privacy.Personalized&&privacy.AgeRestricted,"The Watch action requests the existing restricted, non-personalized mode");
                playbackRequests++;
                return played=new AdProbe{OnEarned=nativeCompletion};
            };
            rewarded.Show();RenderView(AdShopView85.From(rewarded));
            Check(playbackRequests==0&&!rewarded.Busy,"Opening the Shop does not request a video");
            PressWatch();
            rewarded.CancelLoad();
        }
        static void PressWatch(){
            var nodes=Field<Dictionary<string,RectTransform>>(shop,"nodes");
            var button=nodes["ad-action"].GetComponent<Button>();
            Check(button.IsInteractable(),"The actual Shop Watch video control is available");
            int previous=playbackRequests;
            button.onClick.Invoke();button.onClick.Invoke();
            Check(rewarded.Busy&&rewarded.LoadingAd&&playbackRequests==previous+1&&played.loads==1,
                "The first tap starts exactly one provider load and rapid taps cannot start another");
            RenderView(AdShopView85.From(rewarded));
            CheckNoAdModal(nodes);
            Check(!Field<ScrollRect>(shop,"scroll").enabled,"Shop interactions are blocked while the ad loads");
        }
        static void CheckBackground(Dictionary<string,RectTransform> nodes){
            var card=nodes["ad-card"];var art=nodes["ad-card-background"].GetComponent<RawImage>();
            var sprite=shop.assets.Find("SP_VideoRewardBackground");var area=art.rectTransform.rect;
            Check(sprite&&art.texture==sprite.texture&&!art.raycastTarget,"Dedicated background image renders below the live controls");
            Check(art.transform.parent==card&&area.width<card.rect.width&&area.height<card.rect.height,"Background stays inside the rounded card rim");
            var uv=art.uvRect;float sourceAspect=art.texture.width/(float)art.texture.height;
            Check(uv.width<=1&&uv.height<=1&&Mathf.Abs(sourceAspect*uv.width/uv.height-area.width/area.height)<.02f,
                "Background fills the card with proportional cropping");
        }
        static void Capture(string name){string relative="Native/RewardedAdsUi85/"+name+".png",path=Path.Combine(Output,relative);Directory.CreateDirectory(Path.GetDirectoryName(path));
            var canvases=UnityEngine.Object.FindObjectsByType<Canvas>(UnityEngine.FindObjectsSortMode.InstanceID).Where(c=>c.isActiveAndEnabled&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();var cameras=canvases.Select(c=>c.worldCamera).ToArray();var distances=canvases.Select(c=>c.planeDistance).ToArray();
            var go=new GameObject("Ad UI capture camera");go.transform.position=new Vector3(-10000,0,-10);var camera=go.AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
            var prior=RenderTexture.active;var target=RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);Texture2D pixels=null;
            try{camera.targetTexture=target;foreach(var canvas in canvases){canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;}Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;pixels=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();File.WriteAllBytes(path,pixels.EncodeToPNG());report.captures.Add(relative);}
            finally{for(int n=0;n<canvases.Length;n++){canvases[n].renderMode=RenderMode.ScreenSpaceOverlay;canvases[n].worldCamera=cameras[n];canvases[n].planeDistance=distances[n];}camera.targetTexture=null;RenderTexture.active=prior;RenderTexture.ReleaseTemporary(target);if(pixels)UnityEngine.Object.Destroy(pixels);UnityEngine.Object.Destroy(go);Canvas.ForceUpdateCanvases();}
        }
        static void Tick(){try{
            if(EditorApplication.timeSinceStartup-began>150)throw new TimeoutException("Ad UI native timeout");if(report.errors.Count>0)throw new InvalidOperationException(report.errors[0]);
            if(!EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<next)return;
            if(phase==0){home=UnityEngine.Object.FindFirstObjectByType<HomePage>();shop=UnityEngine.Object.FindFirstObjectByType<ShopPage>();if(!home||!shop||!shop.IsVisible||Screen.width!=393||Screen.height!=852)return;home.State.reduceMotion=true;before=JsonUtility.ToJson(home.State);phase=1;}
            if(phase==1){
                if(index==15){
                    if(Screen.width!=393||Screen.height!=852)return;
                    BeginPlayback();phase=2;return;
                }
                int size=index/5;int[] widths={393,320,768},heights={852,480,1024};if(Screen.width!=widths[size]||Screen.height!=heights[size])return;
                Case();index++;
                if(index==15){Check(report.cases==15&&report.captures.Count==9,"All UI cases/captures complete");Size(0);}
                else if(index%5==0)Size(index/5);
                next=EditorApplication.timeSinceStartup+.08;
            }else if(phase==2){
                if(rewarded.Busy)return;
                Check(played.disposed&&played.shows==0&&profile.Service.Read().coins==originalWallet.coins&&!FeedbackVisible,
                    "Cancelled load grants no coins or feedback and frees the Watch action");
                home.State.reduceMotion=false;
                RenderView(AdShopView85.From(rewarded));PressWatch();played.OnLoad(true,null);phase=3;
            }else if(phase==3){
                if(played.OnSignal==null)return;
                Check(played.shows==1&&profile.Service.Read().coins==originalWallet.coins,"Loaded playback begins without another tap or early credit");
                Foreground(false);
                played.OnSignal(RewardedSignal85.Shown);
                Check(played.OnEarned!=null,"Controlled provider received the native receipt writer");
                played.OnEarned();
                Check(inbox.RecoverCoins(profile.Service,originalWallet.playerId,DateTimeOffset.UtcNow)&&profile.Refresh(),
                    "Native receipt recovery can commit the same ad before the managed completion callback");
                played.OnSignal(RewardedSignal85.CompletedInfoOnly);
                played.OnSignal(RewardedSignal85.CompletedInfoOnly);
                phase=4;
            }else if(phase==4){
                Check(rewarded.Busy&&!FeedbackVisible&&CurrentBalance.text==HomeLayoutEngine.CompactNumber(originalWallet.coins),
                    "Earned reward stays queued under the video");
                played.OnSignal(RewardedSignal85.Closed);
                phase=5;
            }else if(phase==5){
                if(rewarded.Busy)return;
                var wallet=profile.Service.Read();
                Check(played.disposed&&wallet.coins==originalWallet.coins+50&&wallet.rewards.Count==originalWallet.rewards.Count+1,
                    "Recovery and duplicate managed callbacks grant one 50-coin reward");
                RenderView(AdShopView85.From(rewarded));
                balance=CurrentBalance;
                Check(!FeedbackVisible&&balance.text==HomeLayoutEngine.CompactNumber(originalWallet.coins),
                    "The pending increment survives a Shop reflow while backgrounded");
                Check(Field<ScrollRect>(shop,"scroll").enabled&&AdShopView85.From(rewarded).action=="ad:watch","Shop and the Watch button are available again after dismissal");
                Foreground(true);
                Check(home.RewardPresentationForeground,"Shop fixture returns to the game foreground after ad dismissal");
                revealDeadline=EditorApplication.timeSinceStartup+5;phase=6;
            }else if(phase==6){
                CheckRevealDeadline();
                if(!FeedbackVisible)return;
                float elapsed=Field<float>(shop,"adCoinElapsed");
                if(!sawRewardReveal&&elapsed>=.16f){
                    var reveal=CoinReveal;
                    Check(reveal&&CoinFeedback.transform.IsChildOf(reveal)&&
                        reveal.GetComponentsInChildren<Graphic>(true).All(graphic=>!graphic.raycastTarget),
                        "Animated reward feedback renders on its own non-interactive layer");
                    Check(VisibleEffect("Reward spotlight")&&VisibleEffect("Reward hero coin"),
                        "An illuminated coin appears during the opening reveal");
                    sawRewardReveal=true;Capture("Rewarded_coin_reveal");
                }
                if(!sawCoinTransfer&&elapsed>=.60f&&TransferVisible()){
                    Check(CardRewardHasOpacity(0),"Coin transfer temporarily replaces the card's amount and coin artwork");
                    sawCoinTransfer=true;Capture("Rewarded_coin_transfer");
                }
                string start=HomeLayoutEngine.CompactNumber(originalWallet.coins);
                string end=HomeLayoutEngine.CompactNumber(originalWallet.coins+50);
                if(!sawIntermediateCount&&CurrentBalance.text!=start){
                    Check(balance==CurrentBalance&&balance.text!=end,"Visible balance increases through an intermediate amount on the existing label");
                    Check(CoinFeedback.text=="+50"&&!CoinFeedback.raycastTarget&&CoinFeedback.preferredHeight<=CoinFeedback.rectTransform.rect.height+.5f,
                        "The exact reward remains legible without intercepting taps");
                    sawIntermediateCount=true;Capture("Rewarded_coin_increment");
                }
                if(sawRewardReveal&&sawCoinTransfer&&sawIntermediateCount)phase=7;
            }else if(phase==7){
                CheckRevealDeadline();
                if(!sawWalletArrival&&VisibleEffect("Wallet arrival glow")){
                    sawWalletArrival=true;Capture("Rewarded_coin_wallet_arrival");
                }
                if(FeedbackVisible)return;
                Check(sawWalletArrival&&balance==CurrentBalance&&balance.text==HomeLayoutEngine.CompactNumber(originalWallet.coins+50)&&
                    balance.rectTransform.localScale==Vector3.one&&!TransferVisible()&&!VisibleEffect("Wallet arrival glow"),
                    "Coin feedback finishes at the saved balance, resets its pulse and removes the effects");
                Check(CardRewardHasOpacity(1),"The card's original amount and coin artwork are restored after the reveal");
                rewarded.Show();RenderView(AdShopView85.From(rewarded));
                Foreground(false);Foreground(true);
                next=EditorApplication.timeSinceStartup+.1;phase=8;
            }else if(phase==8){
                Check(!FeedbackVisible,"Reopening or regaining focus does not replay an observed receipt");
                profile.Service.Change(p=>{p.coins=CompactWallet;return true;});
                Check(profile.Refresh(),"Reduced-motion scenario uses the isolated wallet");
                home.State.reduceMotion=true;RenderView(AdShopView85.From(rewarded));
                PressWatch();played.OnLoad(true,null);phase=9;
            }else if(phase==9){
                if(played.OnSignal==null)return;
                played.OnSignal(RewardedSignal85.Shown);
                played.OnEarned();played.OnSignal(RewardedSignal85.CompletedInfoOnly);played.OnSignal(RewardedSignal85.Closed);
                revealDeadline=EditorApplication.timeSinceStartup+5;phase=10;
            }else if(phase==10){
                CheckRevealDeadline();
                if(rewarded.Busy||!FeedbackVisible)return;
                string compact=HomeLayoutEngine.CompactNumber(CompactWallet+50);
                Check(HomeLayoutEngine.CompactNumber(CompactWallet)==compact&&CurrentBalance.text==compact&&
                    CurrentBalance.rectTransform.localScale==Vector3.one&&CoinFeedback.text=="+50"&&CoinFeedback.color.a==1,
                    "A second ad shows the exact increment with no movement when the compact total text is unchanged");
                Check(!TransferVisible()&&!VisibleEffect("Reward hero coin")&&!VisibleEffect("Reward spotlight")&&!VisibleEffect("Wallet arrival glow"),
                    "Reduced motion keeps the reward amount without the spotlight, traveling coins or wallet glow");
                Check(CardRewardHasOpacity(1),"Reduced motion keeps the card's original amount and coin artwork visible");
                Check(profile.Service.Read().coins==CompactWallet+50&&profile.Service.Read().rewards.Count==originalWallet.rewards.Count+2,
                    "The second ad adds exactly one more durable receipt");
                Capture("Rewarded_coin_increment_reduced_motion");phase=11;
            }else if(phase==11){
                CheckRevealDeadline();
                if(FeedbackVisible)return;
                Check(CurrentBalance.text==HomeLayoutEngine.CompactNumber(CompactWallet+50),"Reduced-motion feedback clears without changing the saved total");
                Finish(0);
            }
        }catch(Exception error){report.errors.Add(error.ToString());Finish(1);}}
        static void Finish(int code){GameLocale.Select(SessionState.GetInt(Key+".locale",4));report.status=code==0?"PASS_NATIVE_REWARDED_ADS85_UI":"FAIL_NATIVE_REWARDED_ADS85_UI";Directory.CreateDirectory(Path.Combine(Output,"Native"));File.WriteAllText(Path.Combine(Output,"Native/RewardedAdsUi85.json"),JsonUtility.ToJson(report,true));EditorApplication.update-=Tick;Application.logMessageReceived-=Log;SessionState.EraseBool(Key);
            try{View().GetType().GetProperty("selectedSizeIndex",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).SetValue(View(),SessionState.GetInt("HOTR.M71.Verification.previous",0));var group=typeof(ProfileM71Verification).GetMethod("Group",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);for(int n=4;n>=0;n--)group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{SessionState.GetInt("HOTR.M71.Verification.first",0)+n});}catch{}EditorApplication.Exit(code);}
    }
}
#endif
