#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Advertising;
using HeartOfTheRain.App.Celebrations;
using HeartOfTheRain.App.FirstStart;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Journey;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        [Serializable] sealed class ChestResults
        {
            public string unity=Application.unityVersion;
            public List<string> passed=new List<string>();
        }
        static ChestResults chestResults;
        sealed class ChestInterstitial : IInterstitialProvider129
        {
            public bool Filled=true;
            public Action Close;
            public bool Installed=>true;
            public void Load(Action<bool> done)=>done(Filled);
            public void Show(Action shown,Action done){Close=done;shown();}
            public void Dispose(){}
        }
        static Button HomeStart(HomePage home)=>Member<Dictionary<string,Button>>(home,"actions")["start"];
        static void TapAt(Button target)
        {
            Canvas.ForceUpdateCanvases();
            var t=(RectTransform)target.transform;
            var pointer=new PointerEventData(EventSystem.current){position=t.TransformPoint(t.rect.center)};
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
            if(hits.Count==0)return;
            var hit=hits[0].gameObject;
            ExecuteEvents.ExecuteHierarchy(hit,pointer,ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(hit,pointer,ExecuteEvents.pointerUpHandler);
            ExecuteEvents.ExecuteHierarchy(hit,pointer,ExecuteEvents.pointerClickHandler);
        }
        static void ChestCheck(bool condition,string message)
        {
            Require(condition,message);
            chestResults.passed.Add(message);
            File.WriteAllText(Path.Combine(ScreenshotFolder,"Unity.json"),JsonUtility.ToJson(chestResults,true));
        }
        static bool Paid(PlayerProfile before,PlayerProfile after,int count)
        {
            return after.coins==before.coins+1000*count&&after.stars==before.stars&&after.lives==before.lives&&
                after.starting.SequenceEqual(before.starting.Select(v=>v+3*count))&&
                after.tools.SequenceEqual(before.tools.Select(v=>v+3*count));
        }
        static void TestChestStorage()
        {
            string path=Path.Combine(ScreenshotFolder,"Transactions-"+Guid.NewGuid().ToString("N"));
            var file=new FileProfileRepository(path,()=>PlayerProfile.New(new[]{0,2,4,8}));
            var service=new ProfileService(file);
            service.Change(p=>{p.completed=49;p.currentLevel=50;return true;});
            bool rejected=false;try{service.OpenChapterChest(1);}catch(InvalidOperationException){rejected=true;}
            ChestCheck(rejected&&service.Read().rewards.Count==0,"Level 49 cannot claim a chapter");
            var id=Guid.NewGuid().ToString("N");service.Reserve(id,50,"level50",new int[4],50,1);service.CommitStart(id);service.Lose(id);
            ChestCheck(ProfileService.NextChapterChest(service.Read())==0,"Losing level 50 leaves the chest locked");
            id=Guid.NewGuid().ToString("N");service.Reserve(id,50,"level50",new int[4],50,1);service.CommitStart(id);service.Win(id);
            var before=service.Read();
            ChestCheck(before.rewards.Count==0&&ProfileService.NextChapterChest(before)==1,"Win settlement alone grants only the level reward");
            file.Checkpoint=stage=>{if(stage=="TempFlushed")throw new IOException("Simulated disk failure");};
            try{service.OpenChapterChest(1);}catch(IOException){}
            ChestCheck(Paid(before,service.Read(),0)&&service.Read().rewards.Count==0,"A failed pre-commit write grants nothing");
            file.Checkpoint=stage=>{if(stage=="Committed")throw new IOException("Simulated lost reply");};
            try{service.OpenChapterChest(1);}catch(IOException){}
            var restarted=new ProfileService(new FileProfileRepository(path,()=>throw new IOException("Missing save")));
            var grant=restarted.OpenChapterChest(1);
            ChestCheck(grant.coins==1000&&Paid(before,restarted.Read(),1)&&restarted.Read().rewards.Count==1,"Restart after a lost commit reply reopens the same paid chest");
            restarted.AcknowledgeChapterChest(1);restarted.AcknowledgeChapterChest(1);
            id=Guid.NewGuid().ToString("N");restarted.Reserve(id,50,"level50",new int[4],50,1);restarted.CommitStart(id);restarted.Win(id);
            ChestCheck(restarted.OpenChapterChest(1)==null&&ProfileService.NextChapterChest(restarted.Read())==0&&Paid(before,restarted.Read(),1),"Acknowledgement retries and a replay cannot pay again");
            restarted.Change(p=>{p.rewards.Single().chapterChestConfirmed=false;return true;});
            var timed=restarted.Read();
            ChestCheck(ProfileService.NextChapterChest(timed)==1&&restarted.OpenChapterChest(1).coins==1000&&
                restarted.Read().revision==timed.revision&&Paid(timed,restarted.Read(),0),
                "A level 50 receipt marked seen by the old timer reopens without writing to the wallet");
            restarted.AcknowledgeChapterChest(1);
            restarted.Change(p=>{p.completed=100;p.currentLevel=100;p.rewards.Clear();return true;});
            var legacy=restarted.Read();
            ChestCheck(ProfileService.NextChapterChest(legacy)==1,"A completed legacy campaign starts with the first unpaid chapter");
            restarted.OpenChapterChest(1);restarted.AcknowledgeChapterChest(1);
            ChestCheck(ProfileService.NextChapterChest(restarted.Read())==2,"The second legacy chest follows the first");
            restarted.OpenChapterChest(2);restarted.AcknowledgeChapterChest(2);
            ChestCheck(Paid(legacy,restarted.Read(),2)&&restarted.Read().rewards.Count==2&&ProfileService.NextChapterChest(restarted.Read())==0,"Both historical chapters pay exactly once");
            restarted.Change(p=>{foreach(var r in p.rewards)r.chapterChestConfirmed=false;return true;});
            var reported=restarted.Read();
            ChestCheck(ProfileService.NextChapterChest(reported)==2&&restarted.OpenChapterChest(1)==null&&restarted.OpenChapterChest(2).coins==1000,
                "A level 100 player with two old seen receipts reopens only the latest reward");
            var recovered=new ProfileService(new FileProfileRepository(path,()=>throw new IOException("Missing save")));
            ChestCheck(ProfileService.NextChapterChest(recovered.Read())==2&&recovered.OpenChapterChest(2)!=null&&
                recovered.Read().revision==reported.revision,"Closing the app before confirmation preserves the paid presentation");
            recovered.AcknowledgeChapterChest(2);
            var confirmed=recovered.Read();
            ChestCheck(Paid(reported,confirmed,0)&&reported.rewards.Count==confirmed.rewards.Count&&confirmed.rewards.Last().chapterChestConfirmed&&
                ProfileService.NextChapterChest(confirmed)==0&&recovered.OpenChapterChest(2)==null,"Explicit confirmation retires the migrated presentation without paying either chapter again");
        }
        [InitializeOnLoadMethod] static void ResumeChapterRewards(){
            if(SessionState.GetBool(CaptureKey,false)&&Environment.GetEnvironmentVariable("HOTR_CHAPTER_REWARD_CHECKS")=="1")
                capture=FlattenReview(PlayChapterRewards());
        }
        public static void RunChapterRewardChecks(){capture=FlattenReview(PlayChapterRewards());CaptureOpenings();}
        static IEnumerator UntilChest(Func<bool> condition,string phase){
            double deadline=EditorApplication.timeSinceStartup+60;
            while(!condition()){
                Require(EditorApplication.timeSinceStartup<deadline,"Timed out during "+phase);
                yield return null;
            }
        }
        static IEnumerator CheckCanalFinale(ChapterCelebrationPlayer cinematic,HomePage home,Sprite courtyard,Sprite canal)
        {
            var art=CelebrationAssets.Load().Chapter(2);
            var speaker=Member<Text>(cinematic,"speaker");
            var copy=Member<Text>(cinematic,"copy");
            var closingImage=Member<RawImage>(cinematic,"well");
            var nextImage=Member<RawImage>(cinematic,"hook");
            ChestCheck(closingImage.texture==courtyard.texture&&nextImage.texture==canal.texture&&
                Member<Text>(cinematic,"title").text==CelebrationText.Format("Chapter {0} complete",2)&&
                Member<Text>(cinematic,"range").text==CelebrationText.Format("Levels {0}–{1}",51,100),
                "The Chapter 2 finale binds the royal courtyard, canal painting, title and levels 51–100");
            string[] titles={"Keeper Orel","Daria","Chapter 3 · A Channel Toward Home"};
            for(int beat=0;beat<titles.Length;beat++){
                int current=beat;
                yield return UntilChest(()=>{
                    cinematic.SendMessage("OnApplicationFocus",true);
                    return speaker.text==CelebrationText.T(titles[current])&&copy.text==CelebrationText.T(art.captions[current]);
                },"chapter story beat "+beat);
                ChestCheck(!home.PresentationVisible&&(beat<2||nextImage.color.a>.99f),
                    "Chapter 2 story beat "+(beat+1)+" renders before the Home reward");
                yield return CapturePlate("L100-Story"+(beat+1)+".png");
                if(beat==0){
                    var plate=new Texture2D(2,2);
                    plate.LoadImage(File.ReadAllBytes(Path.Combine(ScreenshotFolder,"L100-Story1.png")));
                    var corners=new Vector3[4];
                    Member<Text>(cinematic,"title").rectTransform.GetWorldCorners(corners);
                    var center=(corners[0]+corners[2])*.5f;
                    int width=Mathf.RoundToInt((corners[2].x-corners[0].x)*.65f);
                    int height=Mathf.RoundToInt((corners[2].y-corners[0].y)*.7f);
                    var ink=plate.GetPixels(Mathf.RoundToInt(center.x-width*.5f),Mathf.RoundToInt(center.y-height*.5f),width,height);
                    ChestCheck(ink.Count(c=>c.r>.76f&&c.g>.76f&&c.b>.76f)>width,
                        "The Chapter 2 complete heading paints visible lettering in the blue plaque");
                    UnityEngine.Object.Destroy(plate);
                }
            }
        }
        static IEnumerator CheckJourneyAfterFinale(HomePage home,PlayerProfileHost profile,HomeLevelFlow flow,
            CampaignFrontierNotice frontier,Sprite canal)
        {
            var before=profile.Service.Read();
            var journey=home.GetComponent<JourneyPage>();
            frontier.Hide();yield return null;
            ChestCheck(home.State.chapterNumber==3&&home.State.completedLevelsInChapter==0&&home.ProfileBackground==canal&&
                Member<RawImage>(home,"background").texture==canal.texture,"Home displays the canal at Chapter 3, 0/50");
            yield return CapturePlate("L100-Chapter3Home.png");
            home.Request("journey");journey.Request("view:3");
            ChestCheck(journey.Reading&&journey.ReviewState.readingChapter==3&&
                Member<RawImage>(journey,"storyImage").texture==canal.texture,"The newly unlocked Chapter 3 reader uses the Home painting");
            yield return CapturePlate("L100-Chapter3Reader.png");
            journey.Request("reader-close");journey.Request("view:2");journey.Request("next");journey.Request("celebration");
            ChestCheck(ChapterCelebrationPlayer.IsPlaying(home),"Journey can replay the completed Chapter 2 finale");
            home.GetComponent<ChapterCelebrationPlayer>().Finish();journey.Request("home");yield return null;
            flow.OpenCurrent();
            var after=profile.Service.Read();
            ChestCheck(frontier.IsVisible&&!flow.Playing&&home.ProfileBackground.texture==canal.texture&&
                Paid(before,after,0)&&before.attempts.Count==after.attempts.Count&&after.rewards.Count==before.rewards.Count,
                "Replaying the story preserves the chest, inventory, canal painting and level 101 gate");
        }
        static IEnumerator PlayChapterRewards()
        {
            Application.runInBackground=true;chestResults=new ChestResults();TestChestStorage();
            void Transient(Scene scene,LoadSceneMode mode){UnityEngine.Object.FindFirstObjectByType<FirstStartPage>().reviewAlways=true;}
            SceneManager.sceneLoaded+=Transient;
            EditorSceneManager.LoadSceneInPlayMode("Assets/HeartOfTheRain/App/FirstStart/Scenes/M65_First_Start.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;SceneManager.sceneLoaded-=Transient;
            var intro=UnityEngine.Object.FindFirstObjectByType<FirstStartPage>();while(!intro.Initialized)yield return null;
            intro.Request("skip");intro.Request("skip");
            var home=intro.GetComponent<HomePage>();var profile=home.GetComponent<PlayerProfileHost>();
            var flow=home.GetComponent<HomeLevelFlow>();var modal=home.GetComponent<PreLevelModal>();
            var frontier=home.GetComponent<CampaignFrontierNotice>();
            var homeArt=Member<HomePageAssets>(home,"assets");
            var canal=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/HeartOfTheRain/Resources/GoldenHeart/ChapterIllustrations/Chapter003.jpg");
            var journeyCatalog=JsonUtility.FromJson<JourneyCatalog>(home.GetComponent<JourneyPage>().assets.catalog.text);
            var thirdChapter=journeyCatalog.chapters[2];
            var story=CelebrationAssets.Load().Chapter(2);
            ChestCheck(canal&&homeArt.chapterThreeBackground==canal&&ChapterCelebrationPlayer.Available(2),
                "Home and the authored Chapter 2 finale bind the supplied Chapter 3 illustration");
            for(int locale=0;locale<5;locale++){
                GameLocale.Select(locale);
                ChestCheck(CelebrationText.T(story.speakers[2]).Contains(StoryLocale.Title(thirdChapter))&&
                    (locale==0||story.captions.All(line=>CelebrationText.T(line)!=line)&&
                    StoryLocale.Opening(thirdChapter)!=thirdChapter.opening&&StoryLocale.Ending(thirdChapter)!=thirdChapter.ending),
                    "The Chapter 3 handoff and both reader pages are localized in "+GameLocale.Codes[locale]);
            }
            Require(profile.IsTransient,"The test requires an isolated profile");
            var ad=new ChestInterstitial();int lastShown=0;
            InterstitialAds129.VerificationFactory=_=>ad;
            var ads=InterstitialAds129.Ensure();
            ads.Configure(new InterstitialPolicy129((key,fallback)=>lastShown,(key,level)=>lastShown=level),post=>ad,()=>true);
            home.SendMessage("OnApplicationFocus",true);
            foreach(int level in new[]{50,100}){
                int chapter=level/50;
                ad.Filled=level==50;
                GameLocale.Select(level==50?0:4);
                profile.Service.Change(p=>{p.completed=level-1;p.currentLevel=level;return true;});
                Require(profile.Refresh(),"Profile setup");home.State.reduceMotion=level==100;
                ChestCheck(home.ProfileBackground==(level==50?homeArt.chapterBackground:homeArt.chapterTwoBackground),
                    "Level "+level+" retains the current chapter painting before the first clear");
                flow.Open(level);Require(modal.IsVisible,"Missing preview");modal.Requested("play");
                yield return AwaitLaunch(new List<string>());
                var model=screen.Model;var before=profile.Service.Read();
                screen.playbackSpeed=25;
                var planning=BoardModel.FromCheckpoint(model.Level,model.Checkpoint());
                var route=ChapterTwoReferenceSolver.FindDeviceClear(planning,16000,1,8)??
                    ChapterTwoReferenceSolver.FindDeviceClear(planning,60000,4,16)??
                    ChapterTwoReferenceSolver.FindDeviceClear(planning,180000,12,32);
                Require(route!=null,"No level clear found");
                foreach(var move in route){
                    if(move.kind=="tap")Gesture(screen,"PlayerTap",move.ax,move.ay);
                    else Gesture(screen,"PlayerSwap",move.ax,move.ay,move.bx,move.by);
                    yield return UntilChest(()=>!screen||!screen.gameObject.activeInHierarchy||!screen.Busy,"level "+level+" move");
                }
                yield return UntilChest(()=>ChapterCelebrationPlayer.IsPlaying(home)||VictoryCelebrationPlayer.IsPlaying(home),"celebration "+level);
                var settled=profile.Service.Read();
                ChestCheck(model.Status=="Won"&&settled.completed==level&&settled.coins==before.coins+50&&
                    settled.rewards.Count==chapter-1&&settled.tools.SequenceEqual(before.tools)&&settled.starting.SequenceEqual(before.starting),
                    "Level "+level+" live board cleared, chapter reward held throughout settlement and celebration");
                ChestCheck(!home.PresentationVisible,"Home stays covered during the level "+level+" finale");
                yield return CapturePlate("L"+level+"-Celebration.png");
                var cinematic=home.GetComponent<ChapterCelebrationPlayer>();var victory=home.GetComponent<VictoryCelebrationPlayer>();
                ChestCheck(cinematic&&cinematic.IsVisible&&(!victory||!victory.IsVisible),
                    "Level "+level+" plays the chapter finale on its first clear");
                if(level==100)yield return CheckCanalFinale(cinematic,home,homeArt.chapterTwoBackground,canal);
                double timeout=EditorApplication.timeSinceStartup+48;
                bool heldAd=false;
                while(!home.PresentationVisible){
                    // A batch Game view shares the desktop with the Android
                    // emulator. Deliver the same foreground callbacks as resume.
                    if(!home.RewardPresentationForeground){
                        home.SendMessage("OnApplicationPause",false);
                        home.SendMessage("OnApplicationFocus",true);
                    }
                    if(cinematic&&cinematic.IsVisible)cinematic.Finish();
                    if(victory&&victory.IsVisible)victory.SendMessage("OnApplicationFocus",true);
                    if(ad.Close!=null){
                        Require(ads.Showing&&!home.PresentationVisible,"Prepared ad must precede Home");
                        var close=ad.Close;ad.Close=null;heldAd=true;
                        home.SendMessage("OnApplicationFocus",false);close();
                        flow.OpenCurrent();flow.Open(level+1);modal.Requested("play");
                        yield return null;yield return null;
                        ChestCheck(!home.PresentationVisible&&!modal.IsVisible&&!flow.Loading.IsVisible&&
                            profile.Service.Read().attempts.Count==settled.attempts.Count&&profile.Service.Read().rewards.Count==chapter-1,
                            "Dismissal of the level 50 ad while backgrounded cannot launch level 51 or start the chest clock");
                        home.SendMessage("OnApplicationFocus",true);
                    }
                    Require(EditorApplication.timeSinceStartup<timeout,"No chest after celebration "+level);yield return null;
                }
                ChestCheck(heldAd==(level==50)&&home.GetComponent<ChapterChestView>()&&!HomeStart(home).interactable&&
                    !HomeStart(home).IsInteractable()&&!home.PresentationInteractable,
                    "First foreground Home frame for level "+level+" already has the chest and disabled Start");
                ChestCheck(Member<RawImage>(home,"background").texture==(level==50?homeArt.chapterTwoBackground:canal).texture,
                    "The first reward frame after level "+level+" already paints the next chapter on Home");
                int startEvents=0;
                UnityEngine.Events.UnityAction<int> onStart=n=>startEvents++;
                home.PreLevelRequested.AddListener(onStart);
                var root=home.transform.Find("Chapter reward/Reward card");var button=root.Find("Continue").GetComponent<Button>();
                TapAt(HomeStart(home));home.Request("prelevel");flow.OpenCurrent();flow.Open(level+1);modal.Requested("play");
                if(level==50){
                    button.onClick.Invoke();
                    yield return CapturePlate("L50-ChestOpening.png");
                }
                ChestCheck(!modal.IsVisible&&!flow.Loading.IsVisible&&startEvents==0&&profile.Service.Read().attempts.Count==settled.attempts.Count,
                    "Early taps, direct level requests and Play start no attempt and queue no action at level "+level);
                yield return UntilChest(()=>button.interactable,"opening lid");
                var after=profile.Service.Read();var bar=home.ChapterProgressBar;
                ChestCheck(Paid(settled,after,1)&&!home.PresentationInteractable&&!frontier.IsVisible&&
                    !ChapterCelebrationPlayer.IsPlaying(home)&&!VictoryCelebrationPlayer.IsPlaying(home)&&
                    bar.Find("progress-count").GetComponent<Text>().text=="50 / 50","Level "+level+" Home credits and opens the filled progress-bar chest before navigation");
                Canvas.ForceUpdateCanvases();
                var mesh=bar.GetComponentInChildren<ChapterChestLid>();var rendered=mesh.canvasRenderer.GetMesh();
                ChestCheck(rendered.vertexCount>150&&root.GetComponentsInChildren<Image>().All(i=>i.sprite)&&
                    root.GetComponentsInChildren<Text>().Count(t=>t.text=="×3")==8,"Level "+level+" open lid mesh, all reward icons and all eight quantities render");
                yield return CapturePlate("L"+level+"-HomeChest.png");
                var plate=new Texture2D(2,2);plate.LoadImage(File.ReadAllBytes(Path.Combine(ScreenshotFolder,"L"+level+"-HomeChest.png")));
                var points=new Vector3[4];bar.GetWorldCorners(points);
                Color SamplePaint(float x,float y)=>plate.GetPixel(
                    Mathf.RoundToInt(Mathf.Lerp(points[0].x,points[2].x,(1250+x)/1644f)),
                    Mathf.RoundToInt(Mathf.Lerp(points[2].y,points[0].y,y/310f)));
                var inside=SamplePaint(149,94);var gold=SamplePaint(170,134);
                ChestCheck(inside.r>inside.b*1.5f&&gold.r>gold.b*1.5f&&gold.g>inside.g,
                    "Chapter "+chapter+" framebuffer shows the lined lid and gold in the opened chest");
                UnityEngine.Object.Destroy(plate);
                home.SetUIScale(home.CurrentUIScale*1.04f);yield return null;yield return null;
                ChestCheck(!HomeStart(home).interactable&&home.ChapterProgressBar.GetComponentInChildren<ChapterChestLid>()&&
                    Paid(settled,profile.Service.Read(),1),"Home reflow during chapter "+chapter+" preserves the disabled Start, open chest and balance");
                if(level==50){
                    home.SendMessage("OnApplicationPause",true);
                    float deadline=Time.realtimeSinceStartup+4.3f;
                    while(Time.realtimeSinceStartup<deadline)yield return null;
                    ChestCheck(home.GetComponent<ChapterChestView>()&&!HomeStart(home).interactable&&!profile.Service.Read().rewards.Last().chapterChestSeen,
                        "Background time cannot finish the reward or release Start");
                    home.SendMessage("OnApplicationPause",false);home.SendMessage("OnApplicationFocus",true);
                }
                float readDeadline=Time.realtimeSinceStartup+6;
                while(Time.realtimeSinceStartup<readDeadline)yield return null;
                var pending=profile.Service.Read();
                ChestCheck(home.RewardPresentationForeground&&root&&button.IsInteractable()&&!HomeStart(home).IsInteractable()&&!frontier.IsVisible&&
                    !pending.rewards.Last().chapterChestConfirmed&&!pending.rewards.Last().chapterChestSeen&&Paid(settled,pending,1),
                    "Chapter "+chapter+" remains visible and unconfirmed beyond the previous automatic timeout");
                TapAt(button);
                yield return UntilChest(()=>!home.GetComponent<ChapterChestView>(),"reward exit");
                yield return null;
                ChestCheck(home.PresentationInteractable&&!home.GetComponent<ChapterChestView>()&&profile.PendingChapterChest==0&&
                    Paid(settled,profile.Service.Read(),1)&&profile.Service.Read().rewards.Last().chapterChestSeen&&profile.Service.Read().rewards.Last().chapterChestConfirmed&&
                    HomeStart(home).interactable&&!modal.IsVisible&&profile.Service.Read().attempts.Count==settled.attempts.Count,
                    "Chapter "+chapter+" completes once and unlocks Home without replaying early taps");
                ChestCheck(frontier.IsVisible==(level==100),"The campaign frontier has the correct visibility after level "+level);
                if(level==50){
                    ClickVisible(HomeStart(home));
                    ChestCheck(modal.IsVisible&&flow.Preview.level==51&&startEvents==1,"A fresh Start tap after confirming the chest opens level 51");
                    modal.Requested("play");yield return AwaitLaunch(new List<string>());
                    ChestCheck(screen.Ready&&screen.CurrentLevel==51&&profile.Service.Read().attempts.Last().state=="Started",
                        "Level 51 actually starts after the chapter reward");
                    flow.ReturnHomeForReview();yield return null;
                }else yield return CheckJourneyAfterFinale(home,profile,flow,frontier,canal);
                home.PreLevelRequested.RemoveListener(onStart);
            }
            InterstitialAds129.VerificationFactory=null;
        }
    }
}
#endif
