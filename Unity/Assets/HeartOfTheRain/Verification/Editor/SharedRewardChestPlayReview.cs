#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Journey;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string RewardComparisonFlag="HOTR_SHARED_CHEST_REVIEW";
        const BindingFlags RewardFields=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        [Serializable] sealed class ChestCase
        {
            public string source,chestTexture,closingState;
            public int coinsBefore,coinsAfter,paidReceipts;
            public string[] rewardSprites,quantities;
            public List<string> frames=new List<string>();
        }
        [Serializable] sealed class ChestComparison
        {
            public string unity;public int width,height;
            public List<ChestCase> cases=new List<ChestCase>();
        }
        [InitializeOnLoadMethod] static void RestoreRewardComparison()
        {
            if(SessionState.GetBool(CaptureKey,false)&&Environment.GetEnvironmentVariable(RewardComparisonFlag)=="1")
                capture=CompareRewards();
        }
        public static void CaptureSharedRewardChest()
        {
            Environment.SetEnvironmentVariable(RewardComparisonFlag,"1");
            capture=CompareRewards();CaptureOpenings();
        }
        public static void CaptureChapterOpeningRecovery()
        {
            Environment.SetEnvironmentVariable("HOTR_SHARED_CHEST_CASES","ChapterRecovery");
            CaptureSharedRewardChest();
        }
        static Button RewardButton(Transform parent,string name)=>parent.GetComponentsInChildren<Button>().SingleOrDefault(b=>b.name==name);
        static void SetRewardField(object owner,string name,object value)=>owner.GetType().GetField(name,RewardFields).SetValue(owner,value);
        static IEnumerator AwaitChestTest(Func<bool> ready,string description)
        {
            double deadline=EditorApplication.timeSinceStartup+22;
            while(!ready()){Require(EditorApplication.timeSinceStartup<deadline,"Timed out waiting for "+description);yield return null;}
        }
        static void CaptureChestFrame(ChestCase row,string stage)
        {
            Canvas.ForceUpdateCanvases();
            string file=row.source+"-"+stage+".png";
            ScreenCapture.CaptureScreenshot(Path.Combine(ScreenshotFolder,file));row.frames.Add(file);
        }
        static IEnumerator ObserveRewardPose(Transform holder,ChestCase row,int[] counts,Sprite[] expected,bool reduced)
        {
            var reveal=holder.GetComponentsInChildren<Transform>().Single(x=>x.name=="Reward chest reveal"||x.name=="Prize Wheel gift reveal");
            var chest=reveal.Find("Gift chest").GetComponent<Image>();
            var ray=reveal.Find("Golden burst").GetComponent<Graphic>();
            var sparks=reveal.Find("Gift sparks").GetComponentsInChildren<Image>(true);
            Require(chest.sprite==DailyGiftDesignAssets.Load().chest && sparks.Length==24 &&
                reveal.GetComponentsInChildren<Graphic>(true).All(x=>!x.raycastTarget),"Missing wheel artwork, sparks, or passive input layer on "+row.source);
            row.chestTexture=chest.sprite.texture.name;
            var icons=reveal.GetComponentsInChildren<Image>(true).Where(i=>i.name=="Gift prize").ToArray();
            var labels=reveal.GetComponentsInChildren<Text>(true).Where(i=>i.name=="Gift quantity").ToArray();
            Require(icons.Length>=expected.Length && labels.Length>=expected.Length,"Missing prize slots on "+row.source);
            double until=EditorApplication.timeSinceStartup+12;
            bool opening=reduced,lifting=reduced;
            while(true)
            {
                Require(EditorApplication.timeSinceStartup<until,"Missing "+(opening?(lifting?"settled":"rising"):"chest")+" pose on "+row.source);
                bool chestVisible=chest.isActiveAndEnabled;
                bool allIcons=icons.Take(counts.Length).All(i=>i.isActiveAndEnabled);
                bool allLabels=labels.Take(counts.Length).All(i=>i.isActiveAndEnabled && i.color.a>=.98f);
                if(!opening && chestVisible && chest.color.a>=.78f && !allIcons)
                {CaptureChestFrame(row,"Chest");opening=true;}
                if(!lifting && opening && chestVisible && chest.color.a>.30f && allIcons && icons[0].color.a>=.65f)
                {CaptureChestFrame(row,"Emergence");lifting=true;}
                if(opening && lifting && !chestVisible && allIcons && allLabels && ray.color.a>.10f)
                {
                    var active=icons.Where(i=>i.isActiveAndEnabled).ToArray();
                    var amounts=labels.Where(i=>i.isActiveAndEnabled).ToArray();
                    Require(active.Select(i=>i.sprite).SequenceEqual(expected) &&
                        amounts.Select(i=>int.Parse(i.text)).SequenceEqual(counts),
                        "Visible reward art or quantities differ from the saved wallet in "+row.source);
                    Require(active.All(i=>i.sprite&&i.sprite.texture&&i.material&&i.material.shader.isSupported) &&
                        sparks.Any(s=>s.color.a>.15f),"Missing material or glints in "+row.source);
                    var rects=new List<Rect>();
                    foreach(var icon in active)
                    {
                        var corners=new Vector3[4];icon.rectTransform.GetWorldCorners(corners);
                        var rect=Rect.MinMaxRect(corners[0].x,corners[0].y,corners[2].x,corners[2].y);
                        Require(Screen.safeArea.Contains(rect.min)&&Screen.safeArea.Contains(rect.max)&&rect.width>16 &&
                            !rects.Any(other=>other.Overlaps(rect)),"Overlapping or clipped reward icons on "+row.source);
                        rects.Add(rect);
                    }
                    row.rewardSprites=active.Select(i=>i.sprite.name).ToArray();
                    row.quantities=amounts.Select(i=>i.text).ToArray();
                    CaptureChestFrame(row,"Rewards");
                    var written=AwaitChestTest(()=>File.Exists(Path.Combine(ScreenshotFolder,row.source+"-Rewards.png")),"settled reward screenshot");
                    while(written.MoveNext())yield return null;
                    yield break;
                }
                yield return null;
            }
        }
        static IEnumerator CompareRewards()
        {
            while(Screen.width!=CaptureWidth||Screen.height!=CaptureHeight)yield return null;
            Application.runInBackground=true;Application.targetFrameRate=60;GameLocale.Select(0);
            var report=new ChestComparison{unity=Application.unityVersion,width=Screen.width,height=Screen.height};
            var selection=Environment.GetEnvironmentVariable("HOTR_SHARED_CHEST_CASES");
            if(selection=="ChapterRecovery")
            {
                var recovery=CheckChapterOpeningRecovery();
                while(recovery.MoveNext())yield return recovery.Current;
                yield break;
            }
            if(selection=="ChapterEightFrontier" || selection=="ChapterNineFrontier" || selection=="ChapterTenFrontier")
            {
                var frontier=CheckChapterEightFrontier(selection=="ChapterTenFrontier"?10:selection=="ChapterNineFrontier"?9:8);
                while(frontier.MoveNext())yield return frontier.Current;
                yield break;
            }
            foreach(var kind in (string.IsNullOrEmpty(selection)?new[]{"Wheel","DailyStartup","DailyCalendar","Chapter","ChapterReduced"}:selection.Split(',')))
            {
                captureDeadline=EditorApplication.timeSinceStartup+95;
                var test=RunRewardCase(kind,report);
                while(test.MoveNext())yield return test.Current;
            }
            foreach(var frame in report.cases.SelectMany(c=>c.frames))
            {
                var file=new FileInfo(Path.Combine(ScreenshotFolder,frame));
                var written=AwaitChestTest(()=>{file.Refresh();return file.Exists && file.Length>1000;},"native framebuffer "+frame);
                while(written.MoveNext())yield return null;
            }
            File.WriteAllText(Path.Combine(ScreenshotFolder,"RewardChecks.json"),JsonUtility.ToJson(report,true));
            Debug.Log("SHARED_CHEST_COMPARISON_OK "+report.cases.Count+" cases");
        }
        [Serializable] sealed class RecoveryEnvelope { public int format=1;public string payload,sha256; }
        [Serializable] sealed class RecoveryReport
        {
            public string unity;public int width,height,completed,chapterReopened,coinsBeforeChest,coinsAfterChest;
            public bool interruptedReaderReopened,acknowledgementPersisted,level301Opened,legacyPaidChestResumed;
            public List<string> frames=new List<string>();
        }
        static FileProfileRepository ExistingRecoverySave(string path)=>
            new FileProfileRepository(path,()=>throw new InvalidOperationException("The saved test profile was lost"));
        static HomePage StartRecoveryHome(string path)
        {
            var assets=ChapterThreeAssets();
            var owner=new GameObject("File-backed chapter recovery");owner.SetActive(false);
            var home=owner.AddComponent<HomePage>();SetRewardField(home,"assets",assets.home);SetRewardField(home,"usePreviewState",false);
            var host=owner.AddComponent<PlayerProfileHost>();host.VerificationRepository=ExistingRecoverySave(path);
            host.VerificationLivesClock=()=>60;
            var journey=owner.AddComponent<JourneyPage>();journey.home=home;
            journey.assets=AssetDatabase.LoadAssetAtPath<JourneyAssets>("Assets/HeartOfTheRain/App/Journey/JourneyAssets.asset");
            var flow=owner.AddComponent<HomeLevelFlow>();flow.home=home;flow.assets=assets;
            owner.SetActive(true);
            home.SendMessage("OnApplicationFocus",true,SendMessageOptions.DontRequireReceiver);
            home.SendMessage("OnApplicationPause",false,SendMessageOptions.DontRequireReceiver);
            return home;
        }
        static void FocusRecoveryHome(HomePage home)
        {
            if(home.RewardPresentationForeground)return;
            home.SendMessage("OnApplicationPause",false,SendMessageOptions.DontRequireReceiver);
            home.SendMessage("OnApplicationFocus",true,SendMessageOptions.DontRequireReceiver);
        }
        static IEnumerator RecoveryFrame(RecoveryReport report,string filename)
            => RecoveryFrame(report.frames,filename);
        static IEnumerator RecoveryFrame(List<string> frames,string filename)
        {
            Canvas.ForceUpdateCanvases();yield return null;
            string path=Path.Combine(ScreenshotFolder,filename);
            if(File.Exists(path))File.Delete(path);
            ScreenCapture.CaptureScreenshot(path);
            var wait=AwaitChestTest(()=>File.Exists(path)&&new FileInfo(path).Length>1000,filename);
            while(wait.MoveNext())yield return null;
            frames.Add(filename);
        }
        static IEnumerator CheckChapterOpeningRecovery()
        {
            const string chestKey="chapter-completion/6";
            var report=new RecoveryReport{unity=Application.unityVersion,width=Screen.width,height=Screen.height};
            string path=Path.Combine(ScreenshotFolder,"FixtureProfiles",Guid.NewGuid().ToString("N"));
            var initial=PlayerProfile.New(ChapterThreeAssets().initialStock);initial.completed=299;initial.currentLevel=300;
            var service=new ProfileService(new FileProfileRepository(path,()=>initial));
            for(int chapter=1;chapter<6;chapter++){service.OpenChapterChest(chapter);service.AcknowledgeChapterChest(chapter);}
            string id=Guid.NewGuid().ToString("N");
            service.Reserve(id,300,"native-chapter-recovery",new int[4],0,1);service.CommitStart(id);
            Require(service.Win(id).firstClear,"Level 300 was not a new win");
            var earned=ExistingRecoverySave(path).Read();
            service.Win(id);service.AcknowledgeChapterOpening(6);
            var untouched=ExistingRecoverySave(path).Read();
            Require(earned.completed==300&&earned.pendingChapterOpening==7&&!earned.rewards.Any(r=>r.key==chestKey)&&
                untouched.pendingChapterOpening==7&&untouched.coins==earned.coins,"A duplicate win or unrelated acknowledgement altered the pending Chapter 7 opening");
            report.completed=earned.completed;report.coinsBeforeChest=earned.coins;
            HomePage home=null;
            for(int launch=1;launch<=2;launch++)
            {
                home=StartRecoveryHome(path);
                var reader=home.GetComponent<JourneyPage>();
                var wait=AwaitChestTest(()=>{
                    FocusRecoveryHome(home);
                    Require(!home.GetComponent<ChapterChestView>(),"The chapter chest preceded the recovered story");
                    if(!reader.IsVisible||!reader.Reading)return false;
                    var next=RewardButton(reader.transform,"reader-next");
                    var art=reader.GetComponentsInChildren<RawImage>().FirstOrDefault(i=>i.name=="Story artwork");
                    return next&&next.IsInteractable()&&art&&art.texture==reader.assets.Find("Chapter007").texture;
                },"Chapter 7 reader on launch "+launch);
                while(wait.MoveNext())yield return null;
                var flow=home.GetComponent<HomeLevelFlow>();flow.OpenCurrent();
                var disk=ExistingRecoverySave(path).Read();
                Require(reader.ReviewState.readingChapter==7&&reader.ReviewState.beat==0&&!home.PresentationInteractable&&
                    !home.GetComponent<PreLevelModal>().IsVisible&&!home.GetComponent<CampaignFrontierNotice>().IsVisible&&
                    disk.pendingChapterOpening==7&&disk.coins==earned.coins&&!disk.rewards.Any(r=>r.key==chestKey),
                    "The Chapter 7 opening must precede Home, frontier and chest payment");
                if(launch==1)
                {
                    FocusRecoveryHome(home);RewardButton(reader.transform,"reader-next").onClick.Invoke();
                    Require(reader.ReviewState.beat==1,"The interrupted reader did not advance to its ending");
                    UnityEngine.Object.Destroy(home.gameObject);yield return null;yield return null;
                    continue;
                }
                report.chapterReopened=reader.ReviewState.readingChapter;report.interruptedReaderReopened=true;
                var snap=RecoveryFrame(report,"Chapter7-RecoveredOpening.png");while(snap.MoveNext())yield return null;
                FocusRecoveryHome(home);
                var close=RewardButton(reader.transform,"reader-close");
                Require(close&&close.IsInteractable(),"The recovered story has no active close button");
                close.onClick.Invoke();
            }
            var arrived=AwaitChestTest(()=>home.GetComponent<ChapterChestView>(),"Chapter 6 chest after reader dismissal");
            while(arrived.MoveNext())yield return null;
            var paid=ExistingRecoverySave(path).Read();report.coinsAfterChest=paid.coins;
            Require(paid.pendingChapterOpening==0&&paid.coins==earned.coins+1000&&
                paid.starting.SequenceEqual(earned.starting.Select(v=>v+3))&&paid.tools.SequenceEqual(earned.tools.Select(v=>v+3))&&
                !paid.rewards.Single(r=>r.key==chestKey).chapterChestConfirmed&&!home.GetComponent<CampaignFrontierNotice>().IsVisible,
                "The story did not discharge its marker and grant exactly one unconfirmed chest");
            Button confirm=null;
            arrived=AwaitChestTest(()=>{FocusRecoveryHome(home);return (confirm=RewardButton(home.transform,"Continue"))&&confirm.IsInteractable();},"Chapter 6 Continue");
            while(arrived.MoveNext())yield return null;
            var frame=RecoveryFrame(report,"Chapter6-RewardAfterStory.png");while(frame.MoveNext())yield return null;
            FocusRecoveryHome(home);
            confirm.onClick.Invoke();confirm.onClick.Invoke();
            arrived=AwaitChestTest(()=>home.PresentationInteractable,"Home after chapter reward");
            while(arrived.MoveNext())yield return null;
            home.GetComponent<HomeLevelFlow>().OpenCurrent();
            arrived=AwaitChestTest(()=>home.GetComponent<PreLevelModal>().IsVisible,"level 301 after chapter reward");
            while(arrived.MoveNext())yield return null;
            Require(!home.GetComponent<CampaignFrontierNotice>().IsVisible && home.State.currentLevel==301,"Level 301 preview unavailable");
            var preview=RecoveryFrame(report,"Level301-Preview.png");while(preview.MoveNext())yield return null;
            report.level301Opened=true;
            var complete=ExistingRecoverySave(path).Read();
            service.AcknowledgeChapterOpening(7);
            var replay=ExistingRecoverySave(path).Read();
            Require(replay.revision==complete.revision&&replay.pendingChapterOpening==0&&ProfileService.NextChapterChest(replay)==0&&
                replay.coins==paid.coins&&replay.rewards.Single(r=>r.key==chestKey).chapterChestConfirmed,
                "Story acknowledgement or repeated chest confirmation changed the saved reward");
            report.acknowledgementPersisted=true;
            UnityEngine.Object.Destroy(home.gameObject);yield return null;yield return null;

            // Write a real earlier-schema envelope: the paid chest is unconfirmed and the story field is absent.
            string oldPath=Path.Combine(path,"Legacy");Directory.CreateDirectory(oldPath);
            string payload=JsonUtility.ToJson(paid).Replace("\"pendingChapterOpening\":0,","");
            Require(!payload.Contains("pendingChapterOpening"),"Legacy fixture still contains the story field");
            File.WriteAllText(Path.Combine(oldPath,"profile.json"),JsonUtility.ToJson(new RecoveryEnvelope{payload=payload,sha256=ProfileJson.Hash(payload)}));
            home=StartRecoveryHome(oldPath);
            arrived=AwaitChestTest(()=>{
                FocusRecoveryHome(home);
                Require(!home.GetComponent<JourneyPage>().IsVisible,"Legacy chest-only save opened a story");
                return home.GetComponent<ChapterChestView>();
            },"legacy unconfirmed chest");
            while(arrived.MoveNext())yield return null;
            var legacy=ExistingRecoverySave(oldPath).Read();
            Require(legacy.pendingChapterOpening==0&&legacy.coins==paid.coins&&legacy.starting.SequenceEqual(paid.starting)&&
                legacy.tools.SequenceEqual(paid.tools)&&legacy.rewards.Count(r=>r.key==chestKey)==1&&ProfileService.NextChapterChest(legacy)==6,
                "Reopening an older paid chest changed its grant");
            report.legacyPaidChestResumed=true;
            UnityEngine.Object.Destroy(home.gameObject);yield return null;
            File.WriteAllText(Path.Combine(ScreenshotFolder,"ChapterOpeningRecovery.json"),JsonUtility.ToJson(report,true));
            Debug.Log("CHAPTER_OPENING_RECOVERY_OK Level 300, interrupted Chapter 7 reader, Chapter 6 chest, level 301 and legacy save");
        }
        static IEnumerator RunRewardCase(string kind,ChestComparison report)
        {
            bool wheel=kind=="Wheel",chapter=kind.StartsWith("Chapter"),startup=kind=="DailyStartup",reduced=kind=="ChapterReduced";
            var assets=ChapterThreeAssets();var owner=new GameObject("Reward test "+kind);owner.SetActive(false);
            var home=owner.AddComponent<HomePage>();SetRewardField(home,"assets",assets.home);SetRewardField(home,"usePreviewState",false);
            var host=owner.AddComponent<PlayerProfileHost>();
            var initial=PlayerProfile.New(assets.initialStock);long activeDay=DateTimeOffset.UtcNow.ToUnixTimeSeconds()/86400+30,day=0;
            initial.giftClaims=6;initial.lastGiftDay=activeDay-1;initial.coins=837;
            var repo=new FileProfileRepository(Path.Combine(ScreenshotFolder,"FixtureProfiles",kind,Guid.NewGuid().ToString("N")),()=>initial);
            var server=new MemoryProfileRepository(new PlayerProfile{playerId=initial.playerId,coins=0,giftClaims=6,lastGiftDay=activeDay-1,starting=new int[4],tools=new int[4]});
            host.VerificationRepository=repo;host.VerificationLivesClock=()=>day*86400+60;
            host.VerificationAuthorityFactory=_=>new DevelopmentGiftAuthority(server,()=>day,host.Schedule);
            var flow=owner.AddComponent<HomeLevelFlow>();flow.home=home;flow.assets=assets;
            owner.SetActive(true);
            var wait=AwaitChestTest(()=>host.Ready && flow.CanOpenAppSettings && home.PresentationInteractable,kind+" Home");
            while(wait.MoveNext())yield return null;
            home.SendMessage("OnApplicationFocus",true,SendMessageOptions.DontRequireReceiver);
            home.SendMessage("OnApplicationPause",false,SendMessageOptions.DontRequireReceiver);
            home.State.reduceMotion=reduced;
            var daily=owner.GetComponent<DailyGiftPage>();SetRewardField(daily,"autoEnabled",false);
            day=activeDay;
            var art=DailyGiftDesignAssets.Load();
            var before=new ProfileService(repo).Read();var row=new ChestCase{source=kind,coinsBefore=before.coins};
            Sprite[] expected;int[] counts;
            var wheelPage=owner.GetComponent<PrizeWheelPage>();
            if(wheel)
            {
                // Fixed segment makes the art comparison reproducible; the actual spin still settles the wallet.
                typeof(PlayerProfileHost).GetProperty(nameof(PlayerProfileHost.PrizeWheel),RewardFields)
                    .SetValue(host,new PrizeWheelService(host.Service,host.Now,_=>0));
                wheelPage.Show();yield return null;
                var spin=RewardButton(owner.transform,"Spin");
                Require(spin&&spin.IsInteractable()&&host.PrizeWheel.View().IsFree,"Missing free Wheel spin");
                spin.onClick.Invoke();spin.onClick.Invoke();
                var receipt=host.Service.Read().prizeWheelSpins.Single();
                expected=new[]{owner.GetComponentsInChildren<Image>(true).Single(i=>i.name=="Icon" && i.transform.parent.name=="Prize "+(receipt.PrizeIndex+1)).sprite};
                counts=new[]{receipt.Amount};
            }
            else if(chapter)
            {
                host.Service.Change(profile=>{profile.completed=50;profile.currentLevel=51;return true;});
                if(reduced)new ProfileService(repo).OpenChapterChest(1);
                host.Refresh();
                expected=new[]{art.coin,assets.Find("Rocket"),assets.Find("Bomb"),assets.Find("RainbowOrb"),assets.Find("GoldenSeeker"),
                    assets.gameplay.Get("boosterHammer"),assets.gameplay.Get("boosterAxe"),assets.gameplay.Get("boosterRam"),assets.gameplay.Get("boosterAtlas")};
                counts=new[]{1000,3,3,3,3,3,3,3,3};
            }
            else
            {
                if(startup)
                {
                    SetRewardField(daily,"firstGiftDay",0L);SetRewardField(daily,"autoEnabled",true);SetRewardField(daily,"nextAutoCheck",0f);
                    var startupOffer=(IEnumerator)typeof(DailyGiftPage).GetMethod("PrepareStartupOffer",RewardFields).Invoke(daily,null);
                    bool done=false;IEnumerator Prepare(){yield return startupOffer;done=true;}
                    daily.StartCoroutine(Prepare());
                    wait=AwaitChestTest(()=>done&&daily.IsVisible,"automatic Daily Gift offer");while(wait.MoveNext())yield return null;
                }
                else {daily.Show();wait=AwaitChestTest(()=>daily.IsVisible,"Daily Gift calendar");while(wait.MoveNext())yield return null;}
                var button=RewardButton(owner.transform,startup?"Tap Daily Gift":"claim");
                wait=AwaitChestTest(()=>button&&button.IsInteractable(),kind+" claim button");while(wait.MoveNext())yield return null;
                if(startup)
                {
                    var waiting=owner.GetComponentsInChildren<Transform>().Single(t=>t.name=="Reward chest reveal");
                    var chest=waiting.Find("Gift chest").GetComponent<Image>();
                    Require(chest.isActiveAndEnabled&&chest.sprite==art.chest&&Mathf.Approximately(chest.color.a,1f)&&
                        !waiting.GetComponentsInChildren<Image>().Any(i=>i.name=="Gift prize")&&
                        !waiting.GetComponentsInChildren<Text>().Any(t=>t.name=="Gift quantity"),"Startup must wait on the wheel chest with the grant hidden");
                    CaptureChestFrame(row,"Waiting");yield return null;
                }
                button.onClick.Invoke();
                var started=owner.GetComponentsInChildren<Transform>().Single(t=>t.name=="Reward chest reveal");
                var initialAlpha=started.Find("Gift chest").GetComponent<Image>().color.a;
                Require(Mathf.Approximately(initialAlpha,startup?1f:0f),
                    startup?"Claim must continue from the visible waiting chest":"Calendar must begin with the full chest entrance");
                expected=new[]{art.coin,assets.Find("RainbowOrb")};counts=new[]{150,1};
            }
            string rootName=wheel?"Prize Wheel gift reveal":"Reward chest reveal";
            wait=AwaitChestTest(()=>owner.GetComponentsInChildren<Transform>().Any(t=>t.name==rootName),kind+" reward reveal");
            while(wait.MoveNext())yield return null;
            Require(!home.PresentationInteractable,"Gameplay controls exposed during "+kind);
            if(chapter)
            {
                Require(!owner.GetComponentsInChildren<Transform>(true).Any(t=>t.name=="Reward card"||t.name=="Opening chest lid"),"Legacy chapter card/lid still present");
                var barOverlay=home.ChapterProgressBar.GetComponent<Canvas>();
                Require(!barOverlay||!barOverlay.overrideSorting,"Chapter progress bar is promoted over the reward");
                if(!reduced){var proceed=owner.GetComponentsInChildren<Button>(true).Single(b=>b.name=="Continue"&&b.GetComponentInParent<Canvas>().name=="Chapter reward");
                    Require(!proceed.isActiveAndEnabled||!proceed.IsInteractable(),"Early chapter dismissal");proceed.onClick.Invoke();}
            }
            var poses=ObserveRewardPose(owner.transform,row,counts,expected,reduced);
            while(poses.MoveNext())yield return null;
            var paid=new ProfileService(repo).Read();
            Require(paid.coins==before.coins+counts[0],"Displayed coins not recorded in the wallet on "+kind);
            if(chapter)
            {
                Require(paid.starting.SequenceEqual(before.starting.Select(v=>v+3)) && paid.tools.SequenceEqual(before.tools.Select(v=>v+3)) &&
                    paid.rewards.Count(r=>r.source=="chapter-completion")==1 && !paid.rewards.Single(r=>r.source=="chapter-completion").chapterChestConfirmed,
                    "Chapter credited incorrectly or confirmed during animation");
                Button button=null;
                wait=AwaitChestTest(()=>(button=RewardButton(owner.transform,"Continue"))&&button.IsInteractable(),kind+" player confirmation");while(wait.MoveNext())yield return null;
                if(!reduced){CaptureChestFrame(row,"Continue");yield return null;}
                home.SendMessage("OnApplicationFocus",false,SendMessageOptions.DontRequireReceiver);
                button.onClick.Invoke();yield return null;
                Require(!host.Service.Read().rewards.Single(r=>r.source=="chapter-completion").chapterChestConfirmed,"Background confirmation accepted");
                home.SendMessage("OnApplicationFocus",true,SendMessageOptions.DontRequireReceiver);
                yield return null;yield return null;button.onClick.Invoke();button.onClick.Invoke();
            }
            else if(wheel)
            {
                Require(paid.prizeWheelSpins.Count==1 && paid.prizeWheelSpins[0].Cost==0,"Spin was charged twice");
                wait=AwaitChestTest(()=>!wheelPage.IsSpinning,"wheel returning after reveal");while(wait.MoveNext())yield return null;
                wheelPage.Request("close");
            }
            else
            {
                Require(paid.giftClaims==7 && paid.starting[2]==before.starting[2]+1 && paid.pendingGift==null,"Day 7 grant or checkpoint incorrect");
                var dismiss=RewardButton(owner.transform,"Tap Daily Gift");
                wait=AwaitChestTest(()=>dismiss&&dismiss.IsInteractable(),kind+" acknowledgement");while(wait.MoveNext())yield return null;
                CaptureChestFrame(row,"Continue");yield return null;
                dismiss.onClick.Invoke();
                if(!startup)
                {
                    var claim=RewardButton(owner.transform,"claim");
                    Require(daily.IsVisible&&claim&&claim.IsInteractable(),"Manual claim did not return to claimed calendar");
                    claim.onClick.Invoke();
                }
            }
            wait=AwaitChestTest(()=>home.PresentationInteractable,kind+" return to Home");while(wait.MoveNext())yield return null;
            var after=new ProfileService(repo).Read();
            row.coinsAfter=after.coins;row.paidReceipts=wheel?after.prizeWheelSpins.Count:after.rewards.Count;
            Require(after.coins==paid.coins&&after.starting.SequenceEqual(paid.starting)&&after.tools.SequenceEqual(paid.tools),"Acknowledgement duplicated a grant on "+kind);
            if(chapter)Require(ProfileService.NextChapterChest(after)==0,"Chapter reward still pending after Continue");
            if(!wheel&&!chapter)
            {
                daily.Show();wait=AwaitChestTest(()=>daily.IsVisible,"reopening claimed calendar");while(wait.MoveNext())yield return null;
                Require(!owner.GetComponentsInChildren<Transform>().Any(t=>t.name==rootName)&&host.Service.Read().giftClaims==7,
                    "Opening the claimed day replayed or paid a Daily Gift");
                daily.Hide();
            }
            row.closingState="Acknowledged; Home enabled; wallet reread from disk";
            report.cases.Add(row);Debug.Log("SHARED_CHEST_CASE_OK "+kind);
            owner.SetActive(false);UnityEngine.Object.Destroy(owner);yield return null;yield return null;
        }
    }
}
#endif
