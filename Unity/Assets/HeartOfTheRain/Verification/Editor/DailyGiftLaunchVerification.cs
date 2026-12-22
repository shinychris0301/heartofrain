#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Launch;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace HeartOfTheRain.Verification
{
    [InitializeOnLoad]
    public static class DailyGiftLaunchVerification
    {
        const string Key = "HOTR.DailyGiftLaunchVerification";
        const string HomeName = "Isolated Daily Gift Home";
        const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static Vector2Int Size => Environment.GetEnvironmentVariable("HOTR_DAILY_GIFT_LAUNCH_NARROW") == "1"
            ? new Vector2Int(360, 800) : new Vector2Int(393, 852);
        static string Output => Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_DAILY_GIFT_LAUNCH_OUTPUT")
            ?? "../.runtime/DailyGiftLaunch");
        static int frame = -1, checks;
        static double deadline;
        static string step = "entering Play Mode";
        static IEnumerator verification;

        static DailyGiftLaunchVerification()
        {
            if (SessionState.GetBool(Key, false)) Attach();
        }

        public static void Run()
        {
            Directory.CreateDirectory(Output);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var homeAssets = AssetDatabase.LoadAssetAtPath<HomePageAssets>("Assets/HeartOfTheRain/App/Home/HomePageAssets.asset");
            var preLevel = AssetDatabase.LoadAssetAtPath<PreLevelAssets>("Assets/HeartOfTheRain/App/PreLevel/PreLevelAssets.asset");
            if (!homeAssets || !preLevel || !preLevel.gameplay)
                throw new InvalidOperationException("The real Home, pre-level, and campaign assets are required.");
            var owner = new GameObject(HomeName);
            owner.SetActive(false);
            var home = owner.AddComponent<HomePage>();
            var serialized = new SerializedObject(home);
            serialized.FindProperty("assets").objectReferenceValue = homeAssets;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            owner.AddComponent<ProfilePage>();
            owner.AddComponent<PlayerProfileHost>();
            var flow = owner.AddComponent<HomeLevelFlow>();
            flow.home = home;
            flow.assets = preLevel;
            PrepareGameView();
            SessionState.SetBool(Key, true);
            Attach();
            EditorApplication.isPlaying = true;
        }

        static EditorWindow GameView => EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));
        static PropertyInfo SelectedSize => GameView.GetType().GetProperty("selectedSizeIndex", Instance);
        static object ResolutionGroup()
        {
            var editor = typeof(Editor).Assembly;
            var type = editor.GetType("UnityEditor.GameViewSizes");
            var sizes = typeof(ScriptableSingleton<>).MakeGenericType(type)
                .GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            var platform = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android ? "Android" : "Standalone";
            return type.GetMethod("GetGroup").Invoke(sizes, new[] { Enum.Parse(editor.GetType("UnityEditor.GameViewSizeGroupType"), platform) });
        }

        static void PrepareGameView()
        {
            var group = ResolutionGroup();
            var editor = typeof(Editor).Assembly;
            int index = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
            int builtIn = (int)group.GetType().GetMethod("GetBuiltinCount").Invoke(group, null);
            SessionState.SetInt(Key + ".custom", index - builtIn);
            SessionState.SetInt(Key + ".previous", (int)SelectedSize.GetValue(GameView));
            var fixedSize = Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
            var size = Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"), Instance, null,
                new object[] { fixedSize, Size.x, Size.y, "Daily Gift launch" }, null);
            group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
            SelectedSize.SetValue(GameView, index);
            GameView.Repaint();
        }

        static void Attach()
        {
            deadline = EditorApplication.timeSinceStartup + 90;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException(step);
                if (!EditorApplication.isPlaying || Time.frameCount == frame) return;
                frame = Time.frameCount;
                verification ??= Verify();
                if (!verification.MoveNext()) Finish(null);
            }
            catch (Exception error) { Finish(error); }
        }

        static IEnumerator Verify()
        {
            Application.runInBackground = true;
            long firstDay = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 86400;
            long day = firstDay;
            var policy = typeof(DailyGiftService).Assembly.GetType("HeartOfTheRain.App.Profile.DailyGiftLaunchPolicy");
            var eligibleDay = policy.GetMethod("EligibleDay", BindingFlags.Static | BindingFlags.NonPublic);
            long firstEligibleDay = (long)eligibleDay.Invoke(null, new object[] { firstDay, false });
            Check(firstEligibleDay == firstDay + 1 &&
                (long)eligibleDay.Invoke(null, new object[] { firstDay, true }) == 0,
                "First installs wait for the next UTC day. Existing saves have no new-install delay.");

            step = $"waiting for a {Size.x} by {Size.y} GameView";
            while (Screen.width != Size.x || Screen.height != Size.y)
            {
                GameView.Repaint();
                yield return null;
            }
            var owner = SceneManager.GetActiveScene().GetRootGameObjects().Single(root => root.name == HomeName);
            var home = owner.GetComponent<HomePage>();
            var flow = owner.GetComponent<HomeLevelFlow>();
            var preLevel = flow.assets;
            Check(home && preLevel && preLevel.gameplay, "The real Home, pre-level, and campaign assets are available.");
            owner.GetComponent<ProfilePage>().VerificationStore = new ProfileStore(new MemoryAppearancePreferences());
            var host = owner.GetComponent<PlayerProfileHost>();
            var initial = PlayerProfile.New(preLevel.initialStock);
            string legacyRewardKey = WellworksService.Key(30);
            ProfileService.ApplyGrant(initial, legacyRewardKey, "wellworks",
                new RewardGrant { coins = 150, tools = new[] { 1, 0, 0, 0 } });
            var repository = new MemoryProfileRepository(initial);
            host.VerificationRepository = repository;
            host.VerificationLivesClock = () => day * 86400 + 60;
            var authorityProfile = new PlayerProfile { playerId = initial.playerId, coins = 0, starting = new int[4], tools = new int[4] };
            DevelopmentGiftAuthority authority = null;
            host.VerificationAuthorityFactory = _ => authority = new DevelopmentGiftAuthority(
                new MemoryProfileRepository(authorityProfile), () => day, host.Schedule);
            owner.SetActive(true);

            step = "settling the real Home";
            while (!host.Ready || !flow.CanOpenAppSettings || !home.PresentationInteractable) yield return null;
            home.State.reduceMotion = true;
            home.gameObject.SendMessage("OnApplicationFocus", true, SendMessageOptions.DontRequireReceiver);
            var page = home.GetComponent<DailyGiftPage>();
            var service = new DailyGiftService(host.Service, authority, host.Schedule, firstEligibleDay);
            typeof(PlayerProfileHost).GetProperty(nameof(PlayerProfileHost.Gifts), Instance).SetValue(host, service);
            Set(page, "firstGiftDay", firstEligibleDay);
            Set(page, "autoEnabled", true);
            yield return null;

            Check(!page.IsVisible && service.Offer() == null, "Day zero has no Daily Gift modal or eligible offer.");
            var before = host.Service.Read();
            Check(!home.GetComponent<WellworksPage>() && before.coins == initial.coins && before.tools.SequenceEqual(initial.tools) &&
                before.rewards.Count(receipt => receipt.key == legacyRewardKey) == 1,
                "Normal Home startup omits the retired Wellworks page while keeping its saved reward, coins and inventory.");
            bool rejected = false;
            try { service.Claim(); }
            catch (InvalidOperationException) { rejected = true; }
            Check(rejected && host.Service.Read().giftClaims == 0, "The underlying reward service rejects a day-zero claim.");
            Resume(home);
            yield return null;
            yield return null;
            Check(!page.IsVisible, "A genuine same-day reopen still has no first-day modal.");
            AssertNoShortcut(home);
            home.ShowEvents(true);
            yield return null;
            Check(home.EventsOpen && Labels(home).Any(label => label.action == "drawer-cup") &&
                !Labels(home).Any(label => label.action == "drawer-wellworks"),
                "The normal Home event drawer still opens with Rain Cup and omits the retired Wellworks shortcut.");
            AssertNoShortcut(home);
            home.ShowEvents(false);

            step = "eligible day while pre-level is visible";
            flow.Open(1);
            var preLevelModal = home.GetComponent<PreLevelModal>();
            Check(preLevelModal && preLevelModal.IsVisible, "The normal pre-level modal is open for the conflict check.");
            day++;
            Set(page, "nextAutoCheck", 0f);
            yield return null;
            yield return null;
            Check(!page.IsVisible && preLevelModal.IsVisible && host.Service.Read().coins == before.coins,
                "Daily Gift waits for Home without interrupting another modal or granting automatically.");
            preLevelModal.Requested("close");
            home.State.reduceMotion = false;
            home.gameObject.SendMessage("OnApplicationFocus", true, SendMessageOptions.DontRequireReceiver);

            step = "preparing the gift behind the launch shield";
            var launchOwner = new GameObject("Daily Gift test launch shield");
            launchOwner.SetActive(false);
            var launch = launchOwner.AddComponent<LaunchPage>();
            launch.HoldForReview = true;
            launch.font = preLevel.home.boldFont;
            typeof(HomeLevelFlow).GetField("launchPage", Instance).SetValue(flow, launch);
            launchOwner.SetActive(true);
            yield return null;
            Check(!page.IsVisible && launch.isActiveAndEnabled && home.PresentationInteractable,
                "The normal Home update defers while the launch shield is active.");
            step = "defer eligible gifts while restoring a saved board";
            var idle = repository.Read();
            var attemptId = Guid.NewGuid().ToString("N");
            host.Service.Reserve(attemptId, 1, "gift-restore", new int[4], 0, 0);
            host.Service.CommitStart(attemptId);
            foreach (var phase in new[] { "Awaiting", "Purchased" })
            {
                var restoring = repository.Read();
                var attempt = restoring.attempts.Single(a => a.id == attemptId);
                attempt.continuation = new ContinueJournal { phase = phase, checkpoint = "{}" };
                repository.Commit(restoring.revision, restoring);
                Set(page, "nextAutoCheck", 0f);
                var restoreOffer = (IEnumerator)typeof(DailyGiftPage).GetMethod("PrepareStartupOffer", Instance).Invoke(page, null);
                bool finished = false;
                page.StartCoroutine(Prepare(restoreOffer, () => finished = true));
                while (!finished) yield return null;
                Check(!page.IsVisible && home.PresentationInteractable && host.Service.Read().giftClaims == idle.giftClaims,
                    "Daily Gift leaves the " + phase + " checkpoint in front and remains unclaimed.");
            }
            repository.Commit(repository.Read().revision, idle);
            Set(page, "nextAutoCheck", 0f);
            step = "presenting the deferred gift on idle Home";
            var startupOffer = (IEnumerator)typeof(DailyGiftPage).GetMethod("PrepareStartupOffer", Instance).Invoke(page, null);
            bool prepared = false;
            page.StartCoroutine(Prepare(startupOffer, () => prepared = true));
            while (!prepared) yield return null;
            Check(page.IsVisible && launch.isActiveAndEnabled && !home.PresentationInteractable,
                "The actual launch preflight makes the gift visible and blocks Home input before the shield comes down.");
            launchOwner.SetActive(false);
            UnityEngine.Object.Destroy(launchOwner);
            yield return null;

            step = "automatic offer with the wheel chest";
            double offerDeadline = EditorApplication.timeSinceStartup + 8;
            while (WaitingForOffer(home, flow, page, service, offerDeadline)) yield return null;
            var tap = TapButton(home);
            while (tap && !tap.interactable && EditorApplication.timeSinceStartup < offerDeadline) yield return null;
            var canvas = tap.GetComponentInParent<Canvas>();
            var offer = View(page).offer;
            Check(tap.interactable && offer.day == day && offer.step == 0 && !offer.claimed,
                "The real Daily Gift offer opens automatically with an enabled screen tap.");
            Check(!home.PresentationInteractable && host.Service.Read().giftClaims == 0 && host.Service.Read().coins == before.coins,
                "The offer blocks Home touches and leaves the wallet untouched until the first tap.");
            var design = DailyGiftDesignAssets.Load();
            var chest = GiftNode<Image>(canvas, "Gift chest");
            var prompt = GiftNode<TMP_Text>(canvas, "Gift prompt");
            var shade = GiftNode<Image>(canvas, "Modal shade");
            Check(shade.color.r < .01f && shade.color.g < .01f && shade.color.b < .01f && shade.color.a > .5f && shade.color.a < 1f,
                "A translucent black overlay dims the Home screen.");
            Canvas.ForceUpdateCanvases();
            var center = RectTransformUtility.WorldToScreenPoint(null, chest.rectTransform.TransformPoint(chest.rectTransform.rect.center));
            Check(chest.isActiveAndEnabled && Mathf.Abs(center.x - Screen.width / 2f) < Screen.width * .05f &&
                Mathf.Abs(center.y - Screen.height / 2f) < Screen.height * .15f && !string.IsNullOrWhiteSpace(prompt.text),
                "The wheel chest is centered over Home with a readable claim prompt.");
            Check(chest.sprite == design.chest && chest.preserveAspect && Mathf.Approximately(chest.color.a, 1f) &&
                !canvas.GetComponentsInChildren<RawImage>().Any(image => image.name == "Gift chest"),
                "The visible offer uses the Prize Wheel's painted chest at full opacity.");
            Check(Mathf.Approximately(GiftNode<Graphic>(canvas, "Warm light").color.a, .58f) &&
                Mathf.Approximately(GiftNode<Graphic>(canvas, "Golden burst").color.a, .30f) &&
                Mathf.Approximately(GiftNode<Graphic>(canvas, "Chest flash").color.a, 0f),
                "The waiting chest holds the wheel's fully visible .20-second pose before its flash.");
            Check(!canvas.GetComponentsInChildren<Image>().Any(image => image.name == "Gift prize" && image.color.a > 0) &&
                !canvas.GetComponentsInChildren<Text>().Any(label => label.name == "Gift quantity" && label.color.a > 0),
                "The waiting chest keeps every prize and quantity hidden until a successful claim.");
            string waitingPrompt = prompt.text;
            var waitingCapture = Capture("DailyGift_Waiting.png");
            while (waitingCapture.MoveNext()) yield return null;

            step = "first screen tap and opening lock";
            TapScreen(tap, new Vector2(18, Screen.height - 18));
            Check(page.IsVisible && !TapButton(home).interactable && !home.PresentationInteractable,
                "The first screen tap starts the opening and blocks dismissal and Home interaction during motion.");
            var claimed = new ProfileService(repository).Read();
            Check(claimed.giftClaims == 1 && claimed.lastGiftDay == day && claimed.pendingGift == null,
                "The profile receives the gift before the opening finishes.");
            page.Request("tap");
            Check(page.IsVisible && !home.PresentationInteractable, "A rapid extra tap cannot skip the opening.");
            var openingIcon = GiftNode<Image>(canvas, "Gift prize");
            var flash = GiftNode<Graphic>(canvas, "Chest flash");
            var rays = GiftNode<Graphic>(canvas, "Golden burst");
            double flashDeadline = EditorApplication.timeSinceStartup + 4;
            while ((!openingIcon.isActiveAndEnabled || flash.color.a < .15f) &&
                EditorApplication.timeSinceStartup < flashDeadline) yield return null;
            Check(!TapButton(home).interactable && openingIcon.isActiveAndEnabled && openingIcon.color.a > 0 &&
                chest.isActiveAndEnabled && chest.color.a > 0 && flash.color.a >= .15f && rays.color.a > 0,
                "The wheel's chest, its gold rays, the flash and the rising prize overlap while taps stay locked.");
            var sparks = GiftNode<Transform>(canvas, "Gift sparks");
            Check(sparks.childCount == 24 && sparks.GetComponentsInChildren<Image>().All(glint => glint.sprite == design.star),
                "The reveal uses the wheel's twenty-four gold glints.");
            var openingCapture = Capture("DailyGift_Opening.png");
            while (openingCapture.MoveNext()) yield return null;
            double openingDeadline = EditorApplication.timeSinceStartup + 5;
            while (!TapButton(home).interactable && EditorApplication.timeSinceStartup < openingDeadline) yield return null;
            tap = TapButton(home);
            Check(tap.interactable && page.IsVisible && !home.PresentationInteractable,
                "The completed opening waits for a new tap while Home interactions stay locked.");
            canvas = tap.GetComponentInParent<Canvas>();
            CheckGrantContents(canvas, offer.grant, design, preLevel);
            Check(!chest.gameObject.activeInHierarchy && GiftNode<TMP_Text>(canvas, "Gift prompt").text != waitingPrompt,
                "The settled reveal shows the awarded amount and a different continuation prompt.");
            var revealCapture = Capture("DailyGift_Revealed.png");
            while (revealCapture.MoveNext()) yield return null;

            step = "dismissal and persistence";
            TapScreen(tap, new Vector2(Screen.width - 18, 18));
            Check(!page.IsVisible && home.PresentationInteractable, "The next screen tap dismisses the gift and restores Home interactions.");
            var saved = new ProfileService(repository).Read();
            Check(saved.giftClaims == 1 && saved.lastGiftDay == day && saved.pendingGift == null &&
                saved.coins == before.coins + offer.grant.coins && saved.rewards.Count(reward => reward.key == offer.id) == 1,
                "The two screen taps and the rapid extra tap persist exactly one receipt and one grant.");
            Resume(home);
            yield return null;
            yield return null;
            Check(!page.IsVisible && home.PresentationInteractable, "A same-day reopening leaves Home in view after a claim.");
            var homeCapture = Capture("DailyGift_Returned_Home.png");
            while (homeCapture.MoveNext()) yield return null;

            home.State.reduceMotion = true;
            var screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);
            for (int rewardStep = 1; rewardStep < 7; rewardStep++)
            {
                step = $"eligible gift day {rewardStep + 1} with reduced motion";
                day++;
                Resume(home);
                offerDeadline = EditorApplication.timeSinceStartup + 8;
                while (WaitingForOffer(home, flow, page, service, offerDeadline)) yield return null;
                var next = View(page).offer;
                tap = TapButton(home);
                Check(next.day == day && next.step == rewardStep && !next.claimed && tap.interactable &&
                    new ProfileService(repository).Read().giftClaims == rewardStep,
                    $"Day {rewardStep + 1} presents its own unclaimed reward.");
                TapScreen(tap, screenCenter);
                tap = TapButton(home);
                Check(page.IsVisible && tap.interactable && !home.PresentationInteractable,
                    "Reduced motion makes the revealed gift ready immediately and still requires a second tap.");
                canvas = tap.GetComponentInParent<Canvas>();
                CheckGrantContents(canvas, next.grant, design, preLevel);
                if (rewardStep == 6)
                {
                    Check(canvas.GetComponentsInChildren<Image>().Count(image => image.name == "Gift prize") == 2 &&
                        !GiftNode<Image>(canvas, "Gift chest").gameObject.activeInHierarchy,
                        "Day seven immediately presents both configured items in the settled wheel pose.");
                    var bonusCapture = Capture("DailyGift_Day7_ReducedMotion.png");
                    while (bonusCapture.MoveNext()) yield return null;
                }
                TapScreen(tap, screenCenter);
                Check(!page.IsVisible && home.PresentationInteractable &&
                    new ProfileService(repository).Read().giftClaims == rewardStep + 1,
                    "A second tap returns Home and the day's claim is saved once.");
            }
        }

        static IEnumerator Prepare(IEnumerator prepare, Action finished)
        {
            yield return prepare;
            finished();
        }

        static void CheckGrantContents(Canvas canvas, RewardGrant grant, DailyGiftDesignAssets design, PreLevelAssets assets)
        {
            var expected = new List<(Sprite sprite, int amount)>();
            void Expect(Sprite sprite, int amount)
            {
                if (amount > 0) expected.Add((sprite, amount));
            }
            Expect(design.coin, grant.coins);
            Expect(assets.Find("RewardStar_R2") ?? design.star, grant.stars);
            var starters = new[] {"Rocket", "Bomb", "RainbowOrb", "GoldenSeeker"};
            var tools = new[] {"boosterHammer", "boosterAxe", "boosterRam", "boosterAtlas"};
            for (int i = 0; i < starters.Length; i++) Expect(assets.Find(starters[i]), grant.starting[i]);
            for (int i = 0; i < tools.Length; i++) Expect(assets.gameplay.Get(tools[i]), grant.tools[i]);
            var icons = canvas.GetComponentsInChildren<Image>().Where(i => i.name == "Gift prize").ToArray();
            var quantities = canvas.GetComponentsInChildren<Text>().Where(t => t.name == "Gift quantity").ToArray();
            Check(icons.Length == expected.Count && quantities.Length == expected.Count &&
                expected.Select((item, i) => item.sprite && icons[i].sprite == item.sprite && icons[i].color.a > .99f &&
                    quantities[i].color.a > .99f && int.TryParse(quantities[i].text, out int shown) &&
                    shown == item.amount).All(matches => matches),
                "Every item and quantity rendered by the chest matches the settled daily grant.");
        }

        static void Resume(HomePage home)
        {
            home.gameObject.SendMessage("OnApplicationPause", true, SendMessageOptions.DontRequireReceiver);
            home.gameObject.SendMessage("OnApplicationPause", false, SendMessageOptions.DontRequireReceiver);
        }

        static bool WaitingForOffer(HomePage home, HomeLevelFlow flow, DailyGiftPage page, DailyGiftService service, double until)
        {
            if (page.IsVisible) return false;
            if (EditorApplication.timeSinceStartup < until) return true;
            var canOpen = typeof(HomeLevelFlow).GetProperty("CanOpenDailyGift", Instance).GetValue(flow);
            throw new TimeoutException($"Daily Gift did not open. Home={home.PresentationInteractable}, " +
                $"foreground={home.RewardPresentationForeground}, drawer={home.EventsOpen}, " +
                $"campaignIdle={canOpen}, applicationPaused={Read(page, "applicationPaused")}, " +
                $"pending={Read(page, "autoOpenPending")}, checkedDay={Read(page, "autoHandledDay")}, " +
                $"artLoading={Read(page, "designLoading")}, trustworthyOffer={service.Offer()?.day}.");
        }

        static HomeControlLabel[] Labels(HomePage home) => home.GetComponentsInChildren<HomeControlLabel>();
        static Button TapButton(HomePage home) => home.GetComponentsInChildren<Button>()
            .Single(button => button.name == "Tap Daily Gift" && button.GetComponentInParent<Canvas>().name == "Daily Gift Canvas");

        static T GiftNode<T>(Canvas canvas, string name) where T : Component => canvas.GetComponentsInChildren<T>(true)
            .Single(component => component.name == name);

        static void TapScreen(Button tap, Vector2 position)
        {
            Canvas.ForceUpdateCanvases();
            var eventSystem = EventSystem.current;
            var pointer = new PointerEventData(eventSystem) { position = position, button = PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>();
            eventSystem.RaycastAll(pointer, hits);
            var target = hits.Count == 0 ? null : ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
            Check(target == tap.gameObject, $"The frontmost touch at {position} routes through the Daily Gift control.");
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerClickHandler);
        }

        static IEnumerator Capture(string file)
        {
            string path = Path.Combine(Output, file);
            if (File.Exists(path)) File.Delete(path);
            GameView.Repaint();
            ScreenCapture.CaptureScreenshot(path);
            double timeout = EditorApplication.timeSinceStartup + 5;
            while (!File.Exists(path) && EditorApplication.timeSinceStartup < timeout) yield return null;
            Check(File.Exists(path), $"Captured the rendered {Size.x} by {Size.y} GameView in {file}.");
        }

        static void AssertNoShortcut(HomePage home) =>
            Check(!Labels(home).Any(label => label.action == "daily" || label.action == "drawer-daily"),
                "There is no manual Daily Gift shortcut.");

        static DailyGiftView View(DailyGiftPage page) => (DailyGiftView)typeof(DailyGiftPage).GetField("view", Instance).GetValue(page);
        static object Read(DailyGiftPage page, string field) => typeof(DailyGiftPage).GetField(field, Instance).GetValue(page);
        static void Set(DailyGiftPage page, string field, object value) => typeof(DailyGiftPage).GetField(field, Instance).SetValue(page, value);

        static void Check(bool passed, string description)
        {
            if (!passed) throw new InvalidOperationException(description);
            checks++;
            Debug.Log("Daily Gift launch verification. " + description);
        }

        static void Finish(Exception error)
        {
            EditorApplication.update -= Tick;
            SessionState.EraseBool(Key);
            File.WriteAllText(Path.Combine(Output, "DailyGift_Launch_Checks.txt"),
                error == null ? $"PASS. {checks} Unity Play Mode checks." : $"FAIL after {checks} checks at {step}.\n{error}");
            if (error == null) Debug.Log($"Daily Gift launch verification passed {checks} Unity Play Mode checks.");
            else Debug.LogException(error);
            SelectedSize.SetValue(GameView, SessionState.GetInt(Key + ".previous", 0));
            var group = ResolutionGroup();
            group.GetType().GetMethod("RemoveCustomSize").Invoke(group, new object[] { SessionState.GetInt(Key + ".custom", 0) });
            EditorApplication.isPlaying = false;
            EditorApplication.Exit(error == null ? 0 : 1);
        }
    }
}
#endif
