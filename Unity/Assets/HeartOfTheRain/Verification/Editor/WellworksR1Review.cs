#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.App.FirstStart;
using HeartOfTheRain.App.AppSettings;
using HeartOfTheRain.App.Settings;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.UIClarity;
using HeartOfTheRain.Branding.Fonts;
namespace HeartOfTheRain.Verification {
    [InitializeOnLoad] public static class WellworksR1Review {
        const string Key="HOTR.WellworksR1";const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static string Output=>Path.GetFullPath(System.Environment.GetEnvironmentVariable("HOTR_REVIEW93_OUT")??"../Verification/Evidence/WellworksR1");
        [Serializable] class Report {public string utc,status,error,scope="Native Editor UGUI and isolated local profile/service. Design states are explicit visual fixtures; confirmed collection effects use actual local grants. No Android, remote service, physical input or device performance certification.";public int checks,layouts;public List<string> frames=new List<string>();}
        sealed class Store:ISettingsStore {public int Read(string k,int f)=>f;public void Write(string k,int v){}public void Flush(){}}
        static Report report;static double began,next,coinDeadline;static int index,phase,first,previous,locale,coinsBeforeClaim,seekersBeforeFinal;static bool rulesReady,sawTransfer,sawCount,sawWalletArrival;static HomePage home;static WellworksPage page;static PlayerProfileHost host;
        static readonly Vector2Int[] Sizes={new Vector2Int(393,852),new Vector2Int(320,568),new Vector2Int(430,932),new Vector2Int(768,1024),new Vector2Int(844,390)};
        static EditorWindow View()=>EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));
        static object Group(){var a=typeof(Editor).Assembly;var t=a.GetType("UnityEditor.GameViewSizes");var instance=typeof(ScriptableSingleton<>).MakeGenericType(t).GetProperty("instance",BindingFlags.Public|BindingFlags.Static).GetValue(null);return t.GetMethod("GetGroup").Invoke(instance,new[]{Enum.Parse(a.GetType("UnityEditor.GameViewSizeGroupType"),EditorUserBuildSettings.activeBuildTarget==BuildTarget.Android?"Android":"Standalone")});}
        static WellworksR1Review(){if(SessionState.GetBool(Key,false)){report=new Report{utc=DateTime.UtcNow.ToString("o")};began=EditorApplication.timeSinceStartup;locale=GameLocale.Current;first=SessionState.GetInt(Key+".first",0);previous=SessionState.GetInt(Key+".previous",0);EditorApplication.update+=Tick;Application.logMessageReceived+=Log;SceneManager.sceneLoaded+=Isolate;}}
        static void Isolate(Scene s,LoadSceneMode m){foreach(var p in UnityEngine.Object.FindObjectsByType<AppSettingsPage>(UnityEngine.FindObjectsSortMode.InstanceID))p.VerificationStore=new Store();}
        public static void Prepare(){AssetDatabase.Refresh();string path="Assets/HeartOfTheRain/Resources/HOTR_Wellworks/Design.asset";Directory.CreateDirectory(Path.GetDirectoryName(path));AssetDatabase.Refresh();var a=AssetDatabase.LoadAssetAtPath<WellworksDesignAssets>(path);if(!a){a=ScriptableObject.CreateInstance<WellworksDesignAssets>();AssetDatabase.CreateAsset(a,path);}Sprite S(string n)=>AssetDatabase.LoadAssetAtPath<Sprite>("Assets/HeartOfTheRain/App/WellworksDesign/Art/"+n+".png");a.shared=DailyGiftDesignAssets.Load();a.well=S("WW_Village_Well");a.badge=S("WW_Milestone_Badge");a.locked=S("WW_Lock");a.track=S("WW_Progress_Track");a.fill=S("WW_Progress_Fill");a.golden=S("Reward_Golden_Seeker");if(!a.shared||!a.well||!a.badge||!a.locked||!a.track||!a.fill||!a.golden)throw new Exception("Missing Wellworks binding");EditorUtility.SetDirty(a);AssetDatabase.SaveAssets();if(UIClarityGuard.Validate(out var log).Count!=0)throw new Exception(log.ToString());Directory.CreateDirectory(Output);File.WriteAllText(Path.Combine(Output,"Import.json"),"{\"status\":\"PASS_NATIVE_WELLWORKS_BINDINGS\"}");File.WriteAllText(Path.Combine(Output,"Import_Audit.txt"),log.ToString());}
        public static void Run(){rulesReady=false;SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/HeartOfTheRain/App/FirstStart/Scenes/M65_First_Start.unity");UnityEngine.Object.FindFirstObjectByType<FirstStartPage>().reviewAlways=true;var group=Group();first=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);previous=(int)View().GetType().GetProperty("selectedSizeIndex",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).GetValue(View());SessionState.SetInt(Key+".first",first);SessionState.SetInt(Key+".previous",previous);var a=typeof(Editor).Assembly;foreach(var s in Sizes){var v=Activator.CreateInstance(a.GetType("UnityEditor.GameViewSize"),BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new object[]{Enum.Parse(a.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),s.x,s.y,"HOTR Wellworks R1"},null);group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{v});}EditorApplication.isPlaying=true;}
        static void Check(bool ok,string m){report.checks++;if(!ok)throw new Exception(m);}
        static void Log(string m,string s,LogType t){if(t==LogType.Error||t==LogType.Exception||t==LogType.Assert)report.error=m+"\n"+s;}
        static T Field<T>(object o,string key)=>(T)o.GetType().GetField(key,Private).GetValue(o);
        static Dictionary<string,RectTransform> Nodes=>Field<Dictionary<string,RectTransform>>(page,"nodes");
        static void Render(WellworksView v){typeof(WellworksPage).GetField("view",Private).SetValue(page,v);typeof(WellworksPage).GetMethod("Render",Private).Invoke(page,null);}
        static WellworksView Fixture(int state){var p=PlayerProfile.New(new[]{5,5,3,2});p.completed=state==0?0:state==1?24:82;p.currentLevel=CampaignProgression.NextPlayable(p.completed);if(state==1)ProfileService.ApplyGrant(p,WellworksService.Key(10),"wellworks",host.Wellworks.Schedule.milestones[0].grant);return new WellworksView{schedule=host.Wellworks.Schedule,player=p,enabled=true,preview=true};}
        static void Size(int n){View().GetType().GetProperty("selectedSizeIndex",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).SetValue(View(),first+n);View().Repaint();next=EditorApplication.timeSinceStartup+.35;}
        static void Capture(string file){Directory.CreateDirectory(Output);typeof(HomeLevelButtonReview).GetMethod("Capture",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{home,Path.Combine(Output,file)});report.frames.Add(file);}
        static T CoinNode<T>(string name) where T:Component=>Field<Canvas>(page,"canvas").GetComponentsInChildren<T>(true).FirstOrDefault(node=>node.name==name);
        static Transform CoinReveal=>CoinNode<RectTransform>("Claim coin reward reveal");
        static bool CoinVisible=>CoinReveal&&CoinReveal.gameObject.activeInHierarchy;
        static bool WalletVisible{get{var wallet=CoinNode<RectTransform>("Reward coin wallet");return wallet&&wallet.gameObject.activeInHierarchy;}}
        static bool EffectVisible(string name){var graphic=CoinNode<Graphic>(name);return graphic&&graphic.isActiveAndEnabled&&graphic.color.a>.01f;}
        static bool TransferVisible()=>Enumerable.Range(1,7).Any(i=>EffectVisible("Reward transfer coin "+i));
        static void Foreground(){
            typeof(HomePage).GetMethod("OnApplicationPause",Private).Invoke(home,new object[]{false});
            typeof(HomePage).GetMethod("OnApplicationFocus",Private).Invoke(home,new object[]{true});
        }
        static void CheckCoinPresentation(int amount){
            Check(CoinVisible&&WalletVisible,"Coin reward and visual wallet appear above Wellworks");
            var label=CoinNode<Text>("Claim coin reward");
            Check(label&&label.text=="+"+amount,"Coin animation displays the exact saved grant");
            Check(CoinReveal.GetComponentsInChildren<Graphic>(true).All(g=>!g.raycastTarget)&&
                CoinNode<RectTransform>("Reward coin wallet").GetComponentsInChildren<Graphic>(true).All(g=>!g.raycastTarget),
                "Coin animation and wallet preserve touch input");
            Check(Nodes["close"].GetComponent<Button>().interactable,"Player can close Wellworks during a coin reward");
        }
        static void Rules(){
            Check(host.IsTransient,"Campaign isolated");page.Show();
            Check(Nodes["progress-clip"].gameObject.activeSelf==false,"Zero progress has no residual fill");
            page.Request("claim-10");Check(host.Service.Read().rewards.Count==0,"Unreached direct claim cannot grant");page.Hide();
            host.Service.Change(p=>{p.completed=82;p.currentLevel=83;return true;});
            host.Service.OpenChapterChest(1);host.Service.AcknowledgeChapterChest(1);host.Refresh();page.Show();
            var before=host.Service.Read();page.Request("claim-20");page.Request("claim-20");var after=host.Service.Read();
            Check(after.starting[0]==before.starting[0]+1&&after.starting[1]==before.starting[1]+1&&after.rewards.Count==before.rewards.Count+1,"Separate Rocket/Bomb credited once on duplicate claim");
            Check(after.coins==before.coins&&!CoinVisible&&!WalletVisible,"The non-coin milestone does not show coin feedback or change the balance");
            Check(after.completed==82&&Nodes["progress-count"].GetComponent<Text>().text=="50 / 50","Chapter 1 stays full while the player retains all 82 first clears");
            Check(Nodes.ContainsKey("claim-0")&&Nodes.ContainsKey("claim-4"),"Earlier and later eligible rewards stay claimable");
            Check(!Field<RectTransform>(page,"panel").GetComponent<RectMask2D>(),"Ornament is unmasked");
            Check(!Field<RectTransform>(page,"panel").Find("Milestone effects"),"Reduced motion settles immediately");page.Hide();
        }
        static void LayoutChecks(){
            var heading=Nodes["title"].GetComponent<TextMeshProUGUI>();var roles=AssetDatabase.LoadAssetAtPath<OptionFFontRoles>("Assets/HeartOfTheRain/Branding/Fonts/OptionF/OptionFFontRoles.asset");
            Check(heading&&roles&&heading.font==roles.majorHeadingTmp&&heading.enableAutoSizing&&!heading.isTextOverflowing&&!heading.richText&&!heading.raycastTarget,"Wellworks heading uses bounded Rubik TMP without clipping or input capture");
            foreach(var t in Field<Canvas>(page,"canvas").GetComponentsInChildren<Text>()){
                Check(t.preferredHeight<=t.rectTransform.rect.height+1,"Text height "+t.name+" f="+t.fontSize+" preferred="+t.preferredHeight+" box="+t.rectTransform.rect.height);Check(t.text.All(c=>char.IsWhiteSpace(c)||t.font.HasCharacter(c)),"Glyph coverage "+t.name);
                if(t.name.StartsWith("claim-")&&t.name.EndsWith("-label")){Check(t.fontSize>=12&&t.preferredWidth<=t.rectTransform.rect.width+.1f,"Claim refits to available width "+t.name+" "+t.preferredWidth+"/"+t.rectTransform.rect.width);Check(t.rectTransform.rect.height>=44,"Claim touch height retained");}
            }
            var sc=Field<ScrollRect>(page,"scroll");var footer=Nodes["footer"].position;sc.verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();Check(Nodes["footer"].position==footer,"Footer fixed while body scrolls");sc.verticalNormalizedPosition=1;
            var corners=new Vector3[4];Nodes["close"].GetWorldCorners(corners);Check(corners.All(v=>Screen.safeArea.Contains(new Vector2(v.x,v.y))),"Close inside safe area");Check(Nodes["track"].GetComponent<Image>().pixelsPerUnitMultiplier==6&&Nodes["fill"].GetComponent<Image>().pixelsPerUnitMultiplier==8,"Corrected progress slice multipliers");Check(Nodes["well"].GetComponent<Image>().sprite.texture.mipmapCount>1,"Well art remains mipmapped");report.layouts++;
        }
        static void Tick(){try{if(EditorApplication.timeSinceStartup-began>280)throw new TimeoutException("Wellworks review timeout");if(!string.IsNullOrEmpty(report.error))throw new Exception(report.error);if(!EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<next)return;
            if(!home){home=UnityEngine.Object.FindFirstObjectByType<HomePage>();if(!home||!home.GetComponent<PlayerProfileHost>()||!home.GetComponent<PlayerProfileHost>().Ready){home=null;return;}var firstPage=home.GetComponent<FirstStartPage>();if(!firstPage.Initialized){home=null;return;}if(firstPage.IsVisible){firstPage.Request("skip");firstPage.Request("skip");}home.State.reduceMotion=true;host=home.GetComponent<PlayerProfileHost>();page=host.AttachLegacyWellworksForVerification();page.Show();return;}
            if(!rulesReady){if(!page.IsVisible)return;Rules();rulesReady=true;Size(0);return;}
            if(index<75){int dim=index/15,lang=index%15/3,state=index%3;if(Screen.width!=Sizes[dim].x||Screen.height!=Sizes[dim].y)return;GameLocale.Select(lang);if(phase==0){page.Show();Render(Fixture(state));phase=1;next=EditorApplication.timeSinceStartup+.16;return;}LayoutChecks();Capture($"View_{GameLocale.Codes[lang]}_{state}_{Screen.width}x{Screen.height}.png");if(dim==1&&state==1){Field<ScrollRect>(page,"scroll").verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();Capture($"Scrolled_{GameLocale.Codes[lang]}_320x568.png");}page.Hide();phase=0;index++;if(index==75){Size(0);return;}if(index%15==0)Size(index/15);return;}
            if(Screen.width!=393||Screen.height!=852)return;GameLocale.Select(0);
            if(index==75){page.Show();var v=Fixture(1);v.claimError=true;Render(v);index++;next=EditorApplication.timeSinceStartup+.16;return;}
            if(index==76){Check(Nodes.ContainsKey("claim-1"),"Recoverable claim error retains eligible row");Capture("Claim_Error_Fixture.png");Render(new WellworksView{error=true});index++;next=EditorApplication.timeSinceStartup+.16;return;}
            if(index==77){
                Capture("Read_Error_Fixture.png");page.Hide();home.State.reduceMotion=false;Foreground();page.Show();
                coinsBeforeClaim=host.Service.Read().coins;page.Request("claim-10");var saved=host.Service.Read();
                Check(WellworksService.Claimed(saved,10)&&saved.coins==coinsBeforeClaim+100,"The actual 100-coin milestone is committed before motion");
                index++;next=EditorApplication.timeSinceStartup+.15;coinDeadline=next+5;return;
            }
            if(index==78){
                var fx=Field<RectTransform>(page,"panel").Find("Milestone effects");
                Check(fx&&fx.GetComponentsInChildren<Image>().Length==10,"Confirmed ordinary claim spawns ten glints");
                CheckCoinPresentation(100);
                Check(EffectVisible("Reward hero coin")&&EffectVisible("Reward spotlight"),"The shared Shop coin and spotlight appear for the Wellworks reward");
                Check(CoinNode<Text>("Reward wallet balance").text==HomeLayoutEngine.CompactNumber(coinsBeforeClaim),"The animated wallet starts at the balance before the claim");
                Capture("Confirmed_Collection.png");index++;return;
            }
            if(index==79){
                if(EditorApplication.timeSinceStartup>=coinDeadline)throw new TimeoutException("The Wellworks coin transfer did not finish");
                if(CoinVisible){
                    if(!sawTransfer&&TransferVisible()){sawTransfer=true;Capture("Confirmed_Coin_Transfer.png");}
                    sawWalletArrival|=EffectVisible("Wallet arrival glow");
                    var balance=CoinNode<Text>("Reward wallet balance").text;
                    sawCount|=balance!=HomeLayoutEngine.CompactNumber(coinsBeforeClaim)&&balance!=HomeLayoutEngine.CompactNumber(coinsBeforeClaim+100);
                    return;
                }
                Check(sawTransfer&&sawCount&&sawWalletArrival&&!WalletVisible,"Coins reach the wallet through an intermediate count, then clear their effects");
                Check(host.Service.Read().coins==coinsBeforeClaim+100,"Animation completion does not apply another wallet credit");
                page.Hide();home.State.reduceMotion=true;page.Show();page.Request("claim-30");page.Request("claim-40");page.Hide();
                home.State.reduceMotion=false;page.Show();coinsBeforeClaim=host.Service.Read().coins;seekersBeforeFinal=host.Service.Read().starting[3];
                var scroll=Field<ScrollRect>(page,"scroll");if(scroll.vertical)scroll.verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();
                page.Request("claim-50");
                scroll=Field<ScrollRect>(page,"scroll");
                Check(!scroll.vertical||scroll.verticalNormalizedPosition<.01f,"The final reward remains scrolled into view while it animates");
                index++;next=EditorApplication.timeSinceStartup+.15;return;
            }
            if(index==80){
                var fx=Field<RectTransform>(page,"panel").Find("Milestone effects");
                Check(fx&&fx.GetComponentsInChildren<Image>().Length==14,"Final all-collected claim spawns fourteen glints");
                var saved=host.Service.Read();
                Check(saved.starting[3]==seekersBeforeFinal+1&&saved.rewards.Count(r=>r.source=="wellworks")==5&&saved.coins==coinsBeforeClaim+250,"Final grants 250 coins, one Golden Seeker and the fifth Wellworks receipt");
                CheckCoinPresentation(250);Capture("Confirmed_Final_Collection.png");
                Nodes["close"].GetComponent<Button>().onClick.Invoke();
                Check(!page.IsVisible&&!fx.gameObject.activeSelf&&!CoinVisible&&!WalletVisible,"Closing during the coin animation immediately clears both effects");
                Check(host.Service.Read().coins==saved.coins,"Closing early preserves the committed mixed reward");
                page.Show();index++;next=EditorApplication.timeSinceStartup+.4;return;
            }
            Check(!Field<RectTransform>(page,"panel").Find("Milestone effects")&&!CoinVisible&&!WalletVisible,"Reopen has no stale reward effects");Capture("Complete.png");page.Hide();Finish(0);
        }catch(Exception e){report.error=e.ToString();try{if(home&&page&&page.IsVisible)Capture("Failure.png");}catch(Exception){}Finish(1);}}
        static void Finish(int code){report.status=code==0?"PASS_NATIVE_WELLWORKS_R1":"FAIL_NATIVE_WELLWORKS_R1";Directory.CreateDirectory(Output);File.WriteAllText(Path.Combine(Output,"Native_Review.json"),JsonUtility.ToJson(report,true));EditorApplication.update-=Tick;Application.logMessageReceived-=Log;SceneManager.sceneLoaded-=Isolate;GameLocale.Select(locale);SessionState.EraseBool(Key);View().GetType().GetProperty("selectedSizeIndex",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).SetValue(View(),previous);var group=Group();for(int i=Sizes.Length-1;i>=0;i--)group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{first+i});EditorApplication.Exit(code);}
    }
}
#endif
