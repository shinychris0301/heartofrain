#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Journey;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        [Serializable] sealed class ChapterEightFrontierReport
        {
            public string status, unity;
            public int width, height;
            public List<ChapterEightFrontierCase> cases = new List<ChapterEightFrontierCase>();
        }

        [Serializable] sealed class ChapterEightFrontierCase
        {
            public int completed, storedLevel, presentedChapter, coinsBefore, coinsAfter, displayedLevel, openedLevel;
            public bool frontier, paidOnce;
            public List<string> frames = new List<string>();
        }

        public static void CaptureChapterEightFrontier()
        {
            Environment.SetEnvironmentVariable("HOTR_SHARED_CHEST_CASES", "ChapterEightFrontier");
            CaptureSharedRewardChest();
        }

        public static void CaptureChapterNineFrontier()
        {
            Environment.SetEnvironmentVariable("HOTR_SHARED_CHEST_CASES", "ChapterNineFrontier");
            CaptureSharedRewardChest();
        }

        static IEnumerator CheckChapterEightFrontier(int last = 8)
        {
            var report = new ChapterEightFrontierReport { unity=Application.unityVersion, width=Screen.width, height=Screen.height };
            foreach (int chapter in new[] {last-1,last})
            {
                var row = new ChapterEightFrontierCase();
                var check = CheckChapterHandoff(chapter, last, row);
                while (check.MoveNext()) yield return check.Current;
                report.cases.Add(row);
            }
            report.status = "PASS";
            File.WriteAllText(Path.Combine(ScreenshotFolder,last == 10 ? "ChapterTenFrontier.json" : last == 9 ? "ChapterNineFrontier.json" : "ChapterEightFrontier.json"),JsonUtility.ToJson(report,true));
            Debug.Log($"CHAPTER{last}_FRONTIER_OK old cap, next playable level, artwork, chests and bounds");
        }

        static IEnumerator CheckChapterHandoff(int chapter, int last, ChapterEightFrontierCase row)
        {
            int completed = chapter * 50, openingChapter = chapter + 1, nextLevel = completed + 1;
            bool oldCap = chapter < last;
            string path = Path.Combine(ScreenshotFolder,"FixtureProfiles",Guid.NewGuid().ToString("N"));
            var initial = PlayerProfile.New(ChapterThreeAssets().initialStock);
            initial.completed = oldCap ? completed : completed - 1;
            initial.currentLevel = completed;
            // A save interrupted immediately after the previous frontier win.
            initial.pendingChapterOpening = oldCap ? openingChapter : 0;
            var service = new ProfileService(new FileProfileRepository(path,()=>initial));
            for (int prior = 1; prior < chapter; prior++)
            {
                service.OpenChapterChest(prior);
                service.AcknowledgeChapterChest(prior);
            }
            if (!oldCap)
            {
                string final = Guid.NewGuid().ToString("N");
                service.Reserve(final,completed,"native-chapter-frontier",new int[4],0,1);
                service.CommitStart(final);
                Require((last==10 ? service.WinFromBoard(final,PlayRewardBoard()) : service.Win(final)).firstClear,"The last chapter finale must settle as a new win.");
            }
            var before = ExistingRecoverySave(path).Read();
            string rewardKey = "chapter-completion/" + chapter;
            Require(before.completed==completed && before.currentLevel==completed &&
                before.pendingChapterOpening==openingChapter && before.rewards.All(r=>r.key!=rewardKey),
                "The fixture requires an unfinished handoff at Level " + completed);
            row.completed = before.completed;
            row.storedLevel = before.currentLevel;
            row.coinsBefore = before.coins;

            var home = StartRecoveryHome(path);
            var journey = home.GetComponent<JourneyPage>();
            var flow = home.GetComponent<HomeLevelFlow>();
            var art = Resources.Load<Sprite>($"GoldenHeart/ChapterIllustrations/Chapter{openingChapter:000}");
            Require(art && journey.assets.Find($"Chapter{openingChapter:000}")==art,"The authored chapter artwork must resolve.");
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(art));
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            Require(art.texture.width == width && art.texture.height == height,
                $"Chapter {openingChapter} must keep its full {width}x{height} resolution.");
            var wait = AwaitChestTest(()=>{
                FocusRecoveryHome(home);
                Require(!home.GetComponent<ChapterChestView>(),"The chest must follow the saved story opening.");
                return journey.IsVisible && journey.Reading && RewardButton(journey.transform,"reader-next")?.IsInteractable()==true &&
                    journey.GetComponentsInChildren<RawImage>().Any(image=>image.name=="Story artwork" && image.texture==art.texture);
            },"Chapter " + openingChapter + " opening and art");
            while (wait.MoveNext()) yield return null;
            flow.OpenCurrent();
            var reading = ExistingRecoverySave(path).Read();
            Require(journey.ReviewState.readingChapter==openingChapter && journey.ReviewState.beat==0 &&
                !home.PresentationInteractable && !home.GetComponent<PreLevelModal>().IsVisible &&
                !home.GetComponent<CampaignFrontierNotice>().IsVisible && reading.coins==before.coins &&
                reading.pendingChapterOpening==openingChapter,"The saved story must open before the reward and next level.");
            row.presentedChapter = openingChapter;
            var snapshot = RecoveryFrame(row.frames,$"Chapter{openingChapter}-Opening.png");
            while (snapshot.MoveNext()) yield return null;

            FocusRecoveryHome(home);
            var close = RewardButton(journey.transform,"reader-close");
            Require(close && close.IsInteractable(),"The reader must offer dismissal.");
            close.onClick.Invoke();
            Button confirm = null;
            wait = AwaitChestTest(()=>{
                FocusRecoveryHome(home);
                return home.GetComponent<ChapterChestView>() && (confirm=RewardButton(home.transform,"Continue")) && confirm.IsInteractable();
            },"Chapter " + chapter + " reward after closing the story");
            while (wait.MoveNext()) yield return null;
            var paid = ExistingRecoverySave(path).Read();
            Require(paid.pendingChapterOpening==0 && paid.coins==before.coins+1000 &&
                paid.starting.SequenceEqual(before.starting.Select(v=>v+3)) && paid.tools.SequenceEqual(before.tools.Select(v=>v+3)) &&
                !paid.rewards.Single(r=>r.key==rewardKey).chapterChestConfirmed,"Closing the story must grant one unconfirmed chapter chest.");
            row.coinsAfter = paid.coins;
            snapshot = RecoveryFrame(row.frames,$"Chapter{chapter}-Reward.png");
            while (snapshot.MoveNext()) yield return null;
            FocusRecoveryHome(home);
            confirm.onClick.Invoke();
            confirm.onClick.Invoke();
            wait = AwaitChestTest(()=>home.PresentationInteractable,"Home after chapter reward");
            while (wait.MoveNext()) yield return null;
            var acknowledged = ExistingRecoverySave(path).Read();
            Require(acknowledged.coins==paid.coins && ProfileService.NextChapterChest(acknowledged)==0 &&
                acknowledged.rewards.Single(r=>r.key==rewardKey).chapterChestConfirmed,"Repeated confirmation changed the chapter grant.");
            row.paidOnce = true;

            var frontier = home.GetComponent<CampaignFrontierNotice>();
            var preview = home.GetComponent<PreLevelModal>();
            Require(home.State.currentLevel==nextLevel && home.ProfileBackground==art,"Home must show the next chapter and frontier level.");
            row.displayedLevel = home.State.currentLevel;
            if (!oldCap)
            {
                wait = AwaitChestTest(() => frontier.IsVisible, "Campaign completion notice after the reward");
                while (wait.MoveNext()) yield return null;
                var dismiss = RewardButton(frontier.transform, "Close button");
                Require(dismiss && dismiss.IsInteractable(), "The completion notice must allow returning to Home.");
                dismiss.onClick.Invoke();
                Require(!frontier.IsVisible, "The completion notice must close before capturing Home.");
            }
            var backdrop = home.GetComponentsInChildren<RawImage>().Single(image => image.name == "Chapter artwork");
            Require(backdrop.texture == art.texture, "Home must render the original chapter texture.");
            if (openingChapter == 11 && Screen.height * width > Screen.width * height)
            {
                var footer = backdrop.GetComponentsInChildren<RawImage>().Single(image => image != backdrop);
                Require(footer.texture == art.texture && !footer.raycastTarget &&
                    Mathf.Approximately(backdrop.uvRect.width, 1f) &&
                    Mathf.Approximately(footer.uvRect.yMax, backdrop.uvRect.yMin),
                    "Tall phones must show both sides of Chapter 11 and a continuous well below.");
            }
            snapshot = RecoveryFrame(row.frames, $"Chapter{openingChapter}-Home.png");
            while (snapshot.MoveNext()) yield return null;
            flow.OpenCurrent();
            if (oldCap)
            {
                Require(preview.IsVisible && flow.Preview.level==nextLevel && !frontier.IsVisible,"The old cap save must open the next preview.");
                snapshot = RecoveryFrame(row.frames, $"Level{nextLevel}-Preview.png");
                while (snapshot.MoveNext()) yield return null;
                var play = RewardButton(preview.transform,"play");
                Require(play && play.IsInteractable(),"The next level preview must allow Play.");
                play.onClick.Invoke();
                GameplayScreen gameplay = null;
                wait = AwaitChestTest(()=>{
                    if (!(gameplay=UnityEngine.Object.FindFirstObjectByType<GameplayScreen>())) return false;
                    var hud = gameplay.GetComponent<GameplayHUD>();
                    if (hud && hud.ObstacleIntroductionVisible)
                    {
                        hud.SendMessage("OnApplicationFocus",true,SendMessageOptions.DontRequireReceiver);
                        hud.SendMessage("OnApplicationPause",false,SendMessageOptions.DontRequireReceiver);
                        return false;
                    }
                    return gameplay.InitializationComplete && !gameplay.Busy && !flow.Loading.IsVisible &&
                        ExistingRecoverySave(path).Read().attempts.Any(a=>a.level==nextLevel && a.state=="Started");
                },"Next GameplayScreen and file-backed attempt");
                while (wait.MoveNext()) yield return null;
                Require(gameplay.CurrentLevel==nextLevel && gameplay.Model.Goals.ContainsKey(last == 10 ? "goldenegg" : last == 9 ? "snow" : "stormbell"),"Missing the next chapter’s tutorial goal.");
                row.openedLevel = gameplay.CurrentLevel;
                snapshot = RecoveryFrame(row.frames, $"Level{nextLevel}-Gameplay.png");
            }
            else
            {
                Require(frontier.IsVisible && !preview.IsVisible && !flow.Playing &&
                    !acknowledged.attempts.Any(a=>a.level==nextLevel),"The frontier must show the bounds notice without an attempt.");
                row.frontier = true;
                snapshot = RecoveryFrame(row.frames,$"Level{nextLevel}-Frontier.png");
            }
            while (snapshot.MoveNext()) yield return null;
            UnityEngine.Object.Destroy(home.gameObject);
            yield return null;
            yield return null;
        }
    }
}
#endif
