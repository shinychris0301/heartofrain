#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.App.Shop;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification {
    [InitializeOnLoad]
    public static class PrizeWheelPlayVerification {
        const string Key = "HOTR.PrizeWheel.PlayVerification";
        const string Scene = "Assets/HeartOfTheRain/App/PreLevel/Scenes/M56_Home_PreLevel.unity";
        const string InsufficientCoinsNotice = "You do not have enough coins. Buy more in the Shop to keep spinning the wheel.";
        const string NoticeNode = "Insufficient coins notice";
        static readonly Vector2Int Portrait = new Vector2Int(393, 852);
        static readonly Vector2Int Narrow = new Vector2Int(320, 568);
        static readonly (double start, double end)[] SpeedWindows = {
            (.12, .36), (.43, .64), (.85, 1.18), (1.52, 1.82), (2.64, 3.21), (4.28, 4.85)
        };
        static readonly double[] WindowTravel = new double[SpeedWindows.Length];
        static readonly double[] WindowTime = new double[SpeedWindows.Length];
        static readonly BindingFlags AllInstance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        static readonly FieldInfo SpinPhase = typeof(PrizeWheelPage).GetField("phase", AllInstance);
        static readonly MethodInfo ApplicationPause = typeof(PrizeWheelPage).GetMethod("OnApplicationPause", AllInstance);
        static readonly string Output = Path.GetFullPath(
            Environment.GetEnvironmentVariable("HOTR_PRIZE_WHEEL_PLAY_OUT")
            ?? "../Verification/Evidence/GoldenHeart/PrizeWheel/UnityWheelCatalog300");
        static PlayerProfileHost host;
        static HomePage home;
        static double deadline, next;
        static int stage, checks, readyFrame;
        static double spinStartedAt, previousFrameTime, stoppedAt, revealStartedAt, resumedAt, totalTravel;
        static double reducedRevealStartedAt;
        static float previousAngle, pausedAngle;
        static Vector2 earlySparkPosition;
        static bool extendedPrizeCaptured, reducedPrizeCaptured, normalBombCaptured;
        static PrizeWheelReceipt originalAward, interruptedAward;
        static IEnumerator catalogReview;

        [Serializable] sealed class PrizeArtCheck {
            public string kind, segmentAsset, awardAsset, screenshot;
            public int slot, cost, amount;
            public bool fullLives;
        }

        [Serializable] sealed class PrizeArtReport {
            public List<PrizeArtCheck> spins = new List<PrizeArtCheck>();
        }

        static PrizeWheelPlayVerification() {
            if (!SessionState.GetBool(Key, false)) return;
            deadline = EditorApplication.timeSinceStartup + 145;
            SceneManager.sceneLoaded += Isolate;
            EditorApplication.update += Tick;
        }

        public static void Run() {
            EditorSceneManager.OpenScene(Scene);
            SessionState.SetBool(Key, true);
            var editor = typeof(Editor).Assembly;
            var sizeType = editor.GetType("UnityEditor.GameViewSize");
            var kind = Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
            var group = ResolutionGroup();
            int start = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
            SessionState.SetInt(Key + ".start", start);
            SessionState.SetInt(Key + ".previous", (int)SelectedSize().GetValue(View()));
            foreach (var size in new[] { Portrait, Narrow }) {
                var value = Activator.CreateInstance(sizeType, AllInstance, null,
                    new object[] { kind, size.x, size.y, "HOTR Prize Wheel" }, null);
                group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { value });
            }
            Size(0);
            EditorApplication.isPlaying = true;
        }

        static object ResolutionGroup() {
            var editor = typeof(Editor).Assembly;
            var groupType = editor.GetType("UnityEditor.GameViewSizeGroupType");
            var sizesType = editor.GetType("UnityEditor.GameViewSizes");
            var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var sizes = singleton.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            string mode = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android ? "Android" : "Standalone";
            return sizesType.GetMethod("GetGroup").Invoke(sizes, new[] { Enum.Parse(groupType, mode) });
        }

        static EditorWindow View() => EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));
        static PropertyInfo SelectedSize() => View().GetType().GetProperty("selectedSizeIndex", AllInstance);
        static void Size(int index) {
            var view = View();
            SelectedSize().SetValue(view, SessionState.GetInt(Key + ".start", 0) + index);
            view.Repaint();
        }

        static void Isolate(Scene scene, LoadSceneMode mode) {
            if (scene.path != Scene) return;
            Application.runInBackground = true;
            home = UnityEngine.Object.FindFirstObjectByType<HomePage>();
            host = home.GetComponent<PlayerProfileHost>();
            if (!host) host = home.gameObject.AddComponent<PlayerProfileHost>();
            var fixture = PlayerProfile.New(new[] { 5, 5, 3, 2 });
            fixture.coins = 800;
            fixture.lives = 1;
            fixture.livesRefillDueUnix = 1800001800;
            host.VerificationRepository = new MemoryProfileRepository(fixture);
            host.VerificationLivesClock = () => 1800000000;
        }

        static bool At(Vector2Int size) => Screen.width == size.x && Screen.height == size.y;
        static void Check(bool ok, string message) {
            checks++;
            if (!ok) throw new InvalidOperationException(message);
        }

        static Button ButtonNamed(string name) {
            var parent = name == "Close" || name == "Spin" ? WheelCanvas : home.transform;
            var button = parent.GetComponentsInChildren<Button>()
                .SingleOrDefault(b => b.name == name && b.isActiveAndEnabled);
            Check(button, "Active button missing: " + name);
            return button;
        }

        static void Capture(string file) {
            Directory.CreateDirectory(Output);
            ScreenCapture.CaptureScreenshot(Path.Combine(Output, file));
        }

        static void OpenFromHome() {
            var entry = home.GetComponentsInChildren<Button>()
                .SingleOrDefault(button => button.name == "prize-wheel");
            if (!entry) {
                ButtonNamed("events").onClick.Invoke();
                entry = ButtonNamed("drawer-prize-wheel");
            }
            entry.onClick.Invoke();
        }

        static Transform WheelCanvas => home.transform.Find("Prize Wheel Canvas");
        static Transform Wheel => WheelCanvas.Find("Safe area/Prize Wheel panel/Wheel");
        static Transform GiftReveal => Wheel.Find("Prize Wheel gift reveal");
        static bool GiftVisible => GiftReveal && GiftReveal.gameObject.activeInHierarchy;
        static Transform Rotor => Wheel.Find("Wheel rotor");

        static T Visible<T>(string name, float minimumAlpha = .30f) where T : Graphic {
            var graphic = WheelCanvas.GetComponentsInChildren<T>().SingleOrDefault(item => item.name == name);
            if (!graphic || !graphic.isActiveAndEnabled) return null;
            float alpha = graphic.GetComponentsInParent<CanvasGroup>()
                .Aggregate(graphic.color.a, (value, group) => value * group.alpha);
            return alpha >= minimumAlpha ? graphic : null;
        }

        static void CheckWheelVisibility(bool visible) {
            var rotor = Rotor;
            var pointer = Wheel.Find("Fixed pointer");
            Check(rotor && pointer && rotor.gameObject.activeInHierarchy == visible
                && pointer.gameObject.activeInHierarchy == visible,
                visible ? "The wheel and pointer are visible for the next spin" : "The wheel and pointer disappear before the gift reveal");
        }

        static void CheckLanding(PrizeWheelReceipt receipt) {
            var rotor = Rotor;
            var winningPrize = (RectTransform)rotor.Find("Prize " + (receipt.PrizeIndex + 1));
            var wheel = (RectTransform)rotor.parent;
            Vector3 center = wheel.InverseTransformPoint(winningPrize.TransformPoint(winningPrize.rect.center));
            Check(Mathf.Abs(Mathf.DeltaAngle(rotor.localEulerAngles.z, receipt.PrizeIndex * 45f)) < .1f
                && Mathf.Abs(center.x - wheel.rect.center.x) < 3f && center.y > wheel.rect.center.y,
                "Pointer must land on the segment saved in the receipt");
            Check(Quaternion.Angle(winningPrize.rotation, wheel.rotation) < .1f, "The winning segment text stays upright");
        }

        static void CheckAward(PrizeWheelReceipt receipt, Image icon, Text quantity) {
            var selection = Rotor.Find("Prize " + (receipt.PrizeIndex + 1) + "/Icon").GetComponent<Image>();
            Check(icon && selection.sprite && icon.sprite == selection.sprite, "Displayed gift icon matches the winning segment");
            Check(icon.sprite == ExpectedPrizeArt(receipt.Kind, receipt.Amount), "Saved award uses the gameplay or wallet artwork for " + receipt.Kind);
            Check(quantity && int.TryParse(quantity.text, out int amount) && amount == receipt.Amount,
                "Displayed gift quantity matches the saved award");
        }

        static void CheckPrizePresentation(PrizeWheelReceipt receipt) {
            CheckWheelVisibility(false);
            Check(!Visible<Image>("Gift chest"), "Only the awarded item remains after the celebration");
            var icon = Visible<Image>("Gift prize", .95f);
            var quantity = Visible<Text>("Gift quantity", .95f);
            CheckAward(receipt, icon, quantity);
            Check(icon.rectTransform.rect.width * icon.rectTransform.localScale.x >= ((RectTransform)Wheel).rect.width * .33f,
                "The awarded item takes up a prominent part of the former wheel area");
        }

        static void TrackSpin(PrizeWheelPage page) {
            double time = Time.unscaledTimeAsDouble;
            if (time <= previousFrameTime) return;
            float angle = Rotor.localEulerAngles.z;
            float travel = Mathf.DeltaAngle(previousAngle, angle);
            totalTravel += travel;
            double interval = time - previousFrameTime;
            double midpoint = previousFrameTime - spinStartedAt + interval / 2;
            for (int window = 0; window < SpeedWindows.Length; window++) {
                var range = SpeedWindows[window];
                if (midpoint >= range.start && midpoint < range.end && interval <= .10) {
                    WindowTravel[window] += travel;
                    WindowTime[window] += interval;
                }
            }
            previousFrameTime = time;
            previousAngle = angle;

            if (stoppedAt > 0) {
                if (Mathf.Abs(travel) >= .005f)
                    throw new InvalidOperationException("The landed wheel moved during the suspense pause");
                return;
            }

            if (SpinPhase.GetValue(page).ToString() != "Landed") return;
            stoppedAt = time;
            CheckWheelVisibility(true);
            CheckLanding(originalAward);
            var action = ButtonNamed("Spin");
            Check(!action.interactable && SpinArtColor(action) != Color.white,
                "The settled pause keeps the spin action blocked and visually dimmed");
            action.onClick.Invoke();
            Check(host.Service.Read().prizeWheelSpins.Count == 1, "The stopped pause cannot start a second spin");
            Capture("WheelStopped.png");
        }

        static void CheckSpinTiming() {
            Check(WindowTime.All(seconds => seconds >= .08), "The live wheel was sampled over each timing phase");
            var speed = WindowTravel.Select((degrees, i) => degrees / WindowTime[i]).ToArray();
            Check(speed[0] > 0 && speed[0] < .75 * speed[1] && speed[1] <= 1.04 * speed[2],
                "The wheel starts slowly and accelerates toward cruising speed");
            Check(speed[2] > 1210 && Math.Abs(speed[2] - speed[3]) < speed[2] * .03,
                "The wheel reaches a faster cruising speed and sustains it throughout the longer cruise");
            Check(totalTravel >= 3959.9 && totalTravel < 4320.1, "The rendered wheel completes eleven full turns before landing");
            Check(speed[3] > 1.15 * speed[4] && speed[4] > 1.5 * speed[5] && speed[5] > 0,
                "The wheel keeps slowing down across the long braking phase");
            double parked = revealStartedAt - stoppedAt;
            Check(stoppedAt > 0 && stoppedAt - spinStartedAt > 4.95 && stoppedAt - spinStartedAt < 5.54 &&
                parked > .29 && parked < .71, "The wheel fully stops and holds on its winning segment before opening the gift");
            File.WriteAllText(Path.Combine(Output, "SpinTiming.txt"), FormattableString.Invariant(
                $"Launch {speed[0]:0} to {speed[1]:0} deg/s\nEarly and late cruise {speed[2]:0} and {speed[3]:0} deg/s\nBraking {speed[4]:0} to {speed[5]:0} deg/s\nRotation {totalTravel:0} degrees\nWheel stopped at {stoppedAt - spinStartedAt:0.00}s\nStill before reveal {parked:0.00}s\n"));
        }

        static void Tick() {
            try {
                double time = EditorApplication.timeSinceStartup;
                if (time > deadline)
                    throw new TimeoutException($"Prize Wheel phase {stage} timed out at {Screen.width}x{Screen.height}");
                if (!EditorApplication.isPlaying || !host || !host.Ready || time < next) return;
                var page = home.GetComponent<PrizeWheelPage>();
                if (stage == 0) {
                    if (!At(Portrait)) return;
                    Check(page && host.PrizeWheel != null && home.State.prizeWheelVisible, "Live local wallet action missing");
                    // Batch mode can enter the scene paused before the test simulates its own background event.
                    ApplicationPause.Invoke(page, new object[] { false });
                    var draws = new Queue<int>(new[] { 2, 1, 6, 6 });
                    typeof(PlayerProfileHost).GetProperty(nameof(PlayerProfileHost.PrizeWheel), AllInstance)
                        .SetValue(host, new PrizeWheelService(host.Service, host.Now, _ => draws.Dequeue()));
                    GameLocale.Select(4);
                    home.State.reduceMotion = false;
                    OpenFromHome();
                } else if (stage == 1) {
                    Check(page.IsVisible && !home.PresentationInteractable, "Modal must block taps to Home");
                    CheckWheelVisibility(true);
                    CheckQuantities();
                    Check(host.PrizeWheel.View().IsFree, "First daily spin not free");
                    Capture("FreeSpin.png");
                } else if (stage == 2) {
                    var action = ButtonNamed("Spin");
                    previousAngle = Rotor.localEulerAngles.z;
                    spinStartedAt = previousFrameTime = Time.unscaledTimeAsDouble;
                    action.onClick.Invoke();
                    action.onClick.Invoke();
                    var receipts = host.Service.Read().prizeWheelSpins;
                    Check(receipts.Count == 1 && receipts[0].Cost == 0, "Rapid free taps settled more than once");
                    originalAward = receipts[0];
                    Check(page.IsSpinning && !action.interactable, "Button stays disabled during animation");
                    stage++;
                    return;
                } else if (stage == 3) {
                    if (!GiftVisible) {
                        TrackSpin(page);
                        return;
                    }
                    revealStartedAt = Time.unscaledTimeAsDouble;
                    CheckSpinTiming();
                    stage++;
                    return;
                } else if (stage == 4) {
                    var chest = Visible<Image>("Gift chest", .80f);
                    if (!chest) return;
                    Check(page.IsSpinning && chest.sprite == DailyGiftDesignAssets.Load().chest && GiftVisible, "Reveal shows a chest at landing");
                    CheckWheelVisibility(false);
                    CheckLanding(originalAward);
                    var action = ButtonNamed("Spin");
                    Check(!action.interactable, "Another spin is blocked during the gift reveal");
                    action.onClick.Invoke();
                    Check(host.Service.Read().prizeWheelSpins.Count == 1, "A tap during reveal cannot settle another spin");
                    Capture("GiftChest.png");
                    stage++;
                    return;
                } else if (stage == 5) {
                    var icon = Visible<Image>("Gift prize", .70f);
                    var quantity = Visible<Text>("Gift quantity", .70f);
                    if (!icon || !quantity) return;
                    var sparks = GiftReveal.Find("Gift sparks");
                    Check(page.IsSpinning && Visible<Graphic>("Golden burst", .50f) && sparks
                        && sparks.GetComponentsInChildren<Image>().Any(star => star.color.a > .45f),
                        "A visible ray burst and stars celebrate the awarded prize");
                    CheckWheelVisibility(false);
                    CheckAward(originalAward, icon, quantity);
                    earlySparkPosition = GiftSparkPosition();
                    Capture("GiftAward.png");
                    stage++;
                    return;
                } else if (stage == 6) {
                    double revealTime = Time.unscaledTimeAsDouble - revealStartedAt;
                    if (!extendedPrizeCaptured && revealTime >= 1.85) {
                        Check(page.IsSpinning && !ButtonNamed("Spin").interactable,
                            "The extended award stays on screen before the next spin is enabled");
                        CheckPrizePresentation(originalAward);
                        Check(Vector2.Distance(earlySparkPosition, GiftSparkPosition()) > 3f,
                            "Prize glints keep moving through the extended reveal");
                        Capture("GiftAwardExtended.png");
                        extendedPrizeCaptured = true;
                    }
                    if (page.IsSpinning) return;
                    Check(page.IsVisible && !host.PrizeWheel.View().IsFree, "The free spin exposes its paid offer afterward");
                    CheckWheelVisibility(true);
                    CheckLanding(originalAward);
                    Check(!GiftVisible, "The gift disappears when the wheel returns");
                    Check(extendedPrizeCaptured && revealTime > 2.25 && revealTime < 2.65,
                        "The wheel returns directly after the extended reward animation");
                    File.AppendAllText(Path.Combine(Output, "SpinTiming.txt"), FormattableString.Invariant(
                        $"Reward reveal to next-spin availability {revealTime:0.00}s\n"));
                    var action = ButtonNamed("Spin");
                    Check(action.interactable && SpinArtColor(action) == Color.white && SpinLabel(action) == PricedSpinLabel(),
                        "The ready paid spin is bright and shows its localized price");
                    Capture("NextSpinReady.png");
                    // Capture the ready frame, then use the first available subsequent frame for the paid tap.
                    readyFrame = Time.frameCount;
                    stage++;
                    return;
                } else if (stage == 7) {
                    if (Time.frameCount == readyFrame) return;
                    var action = ButtonNamed("Spin");
                    Tap(action);
                    Check(page.IsSpinning, "The first paid tap after the reward ends starts the next spin immediately");
                    CheckWheelVisibility(true);
                    Check(!GiftVisible, "The next spin clears the previous award presentation");
                    CheckQuantities();
                    var receipts = host.Service.Read().prizeWheelSpins;
                    Check(receipts.Count == 2 && receipts[1].Cost == PrizeWheelService.PaidSpinCoins, "Paid spin did not settle once at the shown price");
                    interruptedAward = receipts[1];
                    next = time + .32;
                    stage++;
                    return;
                } else if (stage == 8) {
                    if (resumedAt == 0) {
                        pausedAngle = Rotor.localEulerAngles.z;
                        ApplicationPause.Invoke(page, new object[] { true });
                        resumedAt = time + .38;
                        next = resumedAt;
                        return;
                    }
                    if (resumedAt > 0) {
                        Check(page.IsSpinning && Mathf.Abs(Mathf.DeltaAngle(pausedAngle, Rotor.localEulerAngles.z)) < .005f
                            && !GiftVisible, "Backgrounding freezes the current spin stage and its angle");
                        ApplicationPause.Invoke(page, new object[] { false });
                        resumedAt = -1;
                    }
                    if (!Visible<Image>("Gift chest")) return;
                    ButtonNamed("Close").onClick.Invoke();
                    Check(!page.IsVisible && !page.IsSpinning && home.PresentationInteractable
                        && !GiftVisible, "Closing during the reveal hides it and restores Home");
                    Size(1);
                } else if (stage == 9) {
                    if (!At(Narrow)) return;
                    home.State.reduceMotion = true;
                    OpenFromHome();
                } else if (stage == 10) {
                    Check(page.IsVisible, "Narrow Home route must open the modal");
                    var receipts = host.Service.Read().prizeWheelSpins;
                    Check(receipts.Count == 2 && receipts[1].CommandId == interruptedAward.CommandId,
                        "Closing during the reveal preserves the paid award without repeating it");
                    Check(!page.IsSpinning && !GiftVisible, "Opening again starts a fresh presentation");
                    CheckWheelVisibility(true);
                    CheckQuantities();
                    Capture("Narrow.png");
                    GameLocale.Select(0);
                    host.Service.Change(player => { player.coins = PrizeWheelService.PaidSpinCoins; return true; });
                    host.Refresh();
                } else if (stage == 11) {
                    var action = ButtonNamed("Spin");
                    Check(action.interactable && !Visible<Text>(NoticeNode), "The exact spin price starts without a low-balance notice");
                    int startingCoins = host.Service.Read().coins;
                    reducedRevealStartedAt = Time.unscaledTimeAsDouble;
                    Tap(action);
                    var saved = host.Service.Read();
                    var receipts = saved.prizeWheelSpins;
                    Check(receipts.Count == 3 && receipts[2].Cost == PrizeWheelService.PaidSpinCoins
                        && page.IsSpinning && !action.interactable, "Reduced motion immediately settles and locks the action during the static prize");
                    var award = receipts[2];
                    int coinsWon = award.Kind == PrizeWheelKind.Coins ? award.Amount : 0;
                    Check(saved.coins == startingCoins - award.Cost + coinsWon,
                        "The paid spin deducts the displayed price and includes any coin prize exactly once");
                    if (saved.coins >= PrizeWheelService.PaidSpinCoins) {
                        // Arrange the low-wallet case while the last prize is still displayed.
                        host.Service.Change(player => { player.coins = PrizeWheelService.PaidSpinCoins - 1; return true; });
                        host.Refresh();
                    }
                    stage++;
                    return;
                } else if (stage == 12) {
                    if (!reducedPrizeCaptured) {
                        if (!GiftVisible) return;
                        var award = host.Service.Read().prizeWheelSpins[2];
                        CheckLanding(award);
                        CheckPrizePresentation(award);
                        Capture("ReducedMotionPrize.png");
                        reducedPrizeCaptured = true;
                    }
                    if (page.IsSpinning) return;
                    double staticTime = Time.unscaledTimeAsDouble - reducedRevealStartedAt;
                    Check(staticTime > 1.30 && staticTime < 1.70, "Reduced motion keeps its shorter static award display");
                    File.AppendAllText(Path.Combine(Output, "SpinTiming.txt"), FormattableString.Invariant(
                        $"Reduced-motion reward display {staticTime:0.00}s\n"));
                    CheckWheelVisibility(true);
                    Check(!GiftVisible, "The dial returns after the static reduced-motion award");
                    CheckInsufficientCoinsNotice(InsufficientCoinsNotice, "Prize Wheel");
                    Capture("InsufficientCoins.png");
                } else if (stage == 13) {
                    CheckInsufficientPaidTap(InsufficientCoinsNotice, "Prize Wheel", page);
                    Capture("InsufficientCoinsAfterTap.png");
                } else if (stage == 14) {
                    CheckNoticeDismissal(InsufficientCoinsNotice, "Prize Wheel", page);
                    Capture("InsufficientCoinsDismissed.png");
                    Tap(ButtonNamed("Spin"));
                } else if (stage == 15) {
                    if (GiftVisible) return;
                    CheckWheelVisibility(true);
                    CheckInsufficientCoinsNotice(InsufficientCoinsNotice, "Prize Wheel", acknowledging: true);
                    Check(host.Service.Read().prizeWheelSpins.Count == 3,
                        "Reduced motion restores the wheel and retains the notice without settling another spin");
                    Tap(ButtonNamed("Close"));
                    Check(!page.IsVisible && home.PresentationInteractable, "The wheel can be closed normally after acknowledging the notice");
                    OpenFromHome();
                } else if (stage == 16) {
                    CheckWheelVisibility(true);
                    CheckInsufficientPaidTap(InsufficientCoinsNotice, "Prize Wheel", page);
                    CheckWheelVisibility(true);
                    GameLocale.Select(4);
                } else if (stage == 17) {
                    string translatedNotice = GameLocale.T(InsufficientCoinsNotice);
                    Check(translatedNotice != InsufficientCoinsNotice, "The default Russian locale has a translated notice");
                    CheckInsufficientCoinsNotice(translatedNotice, "Prize Wheel", acknowledging: true);
                    Capture("InsufficientCoinsRussian.png");
                } else if (stage == 18) {
                    string translatedNotice = GameLocale.T(InsufficientCoinsNotice);
                    CheckNoticeDismissal(translatedNotice, "Prize Wheel", page);
                    CheckInsufficientPaidTap(translatedNotice, "Prize Wheel", page);
                    host.Service.Change(player => { player.coins = PrizeWheelService.PaidSpinCoins; return true; });
                    host.Refresh();
                } else if (stage == 19) {
                    Check(ButtonNamed("Spin").interactable && !Visible<Text>(NoticeNode),
                        "Restoring the exact price clears the notice");
                    Check(SpinLabel(ButtonNamed("Spin")) == PricedSpinLabel(), "The paid action returns once the balance covers its price");
                    home.State.reduceMotion = false;
                    Time.timeScale = 0;
                    Tap(ButtonNamed("Spin"));
                    Check(page.IsSpinning && host.Service.Read().prizeWheelSpins.Count == 4,
                        "The restored wheel accepts another paid spin");
                } else if (stage == 20) {
                    if (!Visible<Image>("Gift chest")) return;
                    CheckWheelVisibility(false);
                    CheckLanding(host.Service.Read().prizeWheelSpins[3]);
                } else if (stage == 21) {
                    if (!normalBombCaptured && !Visible<Image>("Gift chest") && Visible<Image>("Gift prize", .98f)
                        && Visible<Text>("Gift quantity", .98f)) {
                        CheckPrizePresentation(host.Service.Read().prizeWheelSpins[3]);
                        Capture("NormalBombAward.png");
                        normalBombCaptured = true;
                    }
                    if (page.IsSpinning) return;
                    Time.timeScale = 1;
                    CheckWheelVisibility(true);
                    Check(Visible<TMPro.TMP_Text>("Prize Wheel title").text == GameLocale.T("Prize Wheel"),
                        "The wheel title returns when the reward animation ends");
                    Check(host.Service.Read().prizeWheelSpins.Count == 4,
                        "The animated reward returns to the dial using unscaled time without awarding again");
                    Capture("WheelRestored.png");
                } else if (stage == 22) {
                    Check(new[] { "FreeSpin.png", "WheelStopped.png", "GiftChest.png", "GiftAward.png", "GiftAwardExtended.png", "NextSpinReady.png", "Narrow.png",
                        "ReducedMotionPrize.png",
                        "InsufficientCoins.png", "InsufficientCoinsAfterTap.png", "InsufficientCoinsDismissed.png",
                        "InsufficientCoinsRussian.png", "WheelRestored.png", "NormalBombAward.png" }
                        .All(name => File.Exists(Path.Combine(Output, name))), "Unity screenshot missing");
                    Size(0);
                    catalogReview = ReviewCatalog(page);
                } else if (stage == 23) {
                    if (catalogReview.MoveNext()) return;
                    Finish(null);
                    return;
                }
                stage++;
                next = time + .55;
            } catch (Exception error) {
                Finish(error);
            }
        }

        static Vector2 GiftSparkPosition() => ((RectTransform)GiftReveal.Find("Gift sparks").GetChild(0)).anchoredPosition;

        static bool Above(RectTransform upper, RectTransform lower) {
            var upperCorners = new Vector3[4];
            var lowerCorners = new Vector3[4];
            upper.GetWorldCorners(upperCorners);
            lower.GetWorldCorners(lowerCorners);
            return upperCorners[0].y >= lowerCorners[1].y - .1f;
        }

        static string SpinLabel(Button action) => action.transform.Find("Spin label").GetComponent<Text>().text;
        static Color SpinArtColor(Button action) => action.transform.Find("Action art").GetComponent<Image>().color;
        static string PricedSpinLabel() => GameLocale.Format("Spin for {0} coins", PrizeWheelService.PaidSpinCoins);

        static Text CheckInsufficientCoinsNotice(string expected, string titleKey, bool acknowledging = false) {
            Canvas.ForceUpdateCanvases();
            var notice = Visible<Text>(NoticeNode);
            Check(notice && notice.text == expected, "Player sees the exact insufficient-coins notice");
            Check(notice.cachedTextGenerator.lineCount > 1
                && notice.cachedTextGenerator.characterCountVisible >= notice.text.Count(character => !char.IsWhiteSpace(character))
                && notice.preferredHeight <= notice.rectTransform.rect.height + .1f,
                "The complete notice wraps and remains visible in the narrow layout");
            var action = ButtonNamed("Spin");
            Check(Above(notice.rectTransform, (RectTransform)action.transform), "The notice does not overlap the spin button");
            Check(action.interactable && SpinLabel(action) == (acknowledging ? GameLocale.T("Got it") : PricedSpinLabel()),
                acknowledging ? "The notice can be acknowledged in place" : "The priced spin remains tappable at a low balance");
            var title = Visible<TMPro.TMP_Text>("Prize Wheel title");
            Check(title && title.text == GameLocale.T(titleKey), "The low-coins notice preserves the wheel stage title");
            return notice;
        }

        static void Tap(Button action) => ExecuteEvents.Execute(action.gameObject,
            new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left },
            ExecuteEvents.pointerClickHandler);

        static void CheckInsufficientPaidTap(string expected, string titleKey, PrizeWheelPage page) {
            CheckInsufficientCoinsNotice(expected, titleKey);
            CheckNoticeTapKeepsWheel(page);
            CheckInsufficientCoinsNotice(expected, titleKey, acknowledging: true);
        }

        static void CheckNoticeDismissal(string expected, string titleKey, PrizeWheelPage page) {
            CheckInsufficientCoinsNotice(expected, titleKey, acknowledging: true);
            CheckNoticeTapKeepsWheel(page);
            CheckInsufficientCoinsNotice(expected, titleKey);
        }

        static void CheckNoticeTapKeepsWheel(PrizeWheelPage page) {
            string before = JsonUtility.ToJson(host.Service.Read());
            Tap(ButtonNamed("Spin"));
            var shop = home.GetComponent<ShopPage>();
            Check(page.IsVisible && !page.IsSpinning && shop && !shop.IsVisible && !home.PresentationInteractable,
                "The low-coins interaction stays in the wheel without opening the Shop");
            Check(before == JsonUtility.ToJson(host.Service.Read()),
                "The low-coins interaction cannot change balances, inventory, or receipts");
        }

        static void CheckQuantities() {
            Canvas.ForceUpdateCanvases();
            var rotor = Rotor;
            var prizes = host.PrizeWheel.View().Prizes;
            for (int i = 0; i < prizes.Count; i++) {
                var wedge = rotor.Find("Prize " + (i + 1));
                Check(wedge && wedge.childCount == 2 && wedge.Find("Icon").GetComponent<Image>().sprite
                    && int.TryParse(wedge.Find("Amount").GetComponent<Text>().text, out int quantity)
                    && quantity == prizes[i].Amount, "Each wedge must show one icon and its quantity");
                var icon = wedge.Find("Icon").GetComponent<Image>();
                Check(icon.preserveAspect && icon.sprite == ExpectedPrizeArt(prizes[i].Kind, prizes[i].Amount),
                    $"Wheel slot {i + 1} uses the correct artwork for {prizes[i].Kind} ×{prizes[i].Amount}");
                var label = wedge.Find("Amount").GetComponent<Text>();
                Check(Above(icon.rectTransform, label.rectTransform), "Segment icon must fit above its amount");
                Check(label.cachedTextGenerator.vertexCount >= label.text.Length * 4 &&
                    label.cachedTextGenerator.characterCountVisible >= label.text.Length, "Quantity glyphs missing from the laid-out canvas");
            }
        }

        static Sprite ExpectedPrizeArt(PrizeWheelKind kind, int amount) {
            var assets = home.GetComponent<HomeLevelFlow>().assets;
            switch (kind) {
                case PrizeWheelKind.Hammer: return assets.gameplay.Get("boosterHammer");
                case PrizeWheelKind.Ram: return assets.gameplay.Get("boosterRam");
                case PrizeWheelKind.Axe: return assets.gameplay.Get("boosterAxe");
                case PrizeWheelKind.Coins: return amount >= 500 ? assets.home.Find("PrizeWheelCoinPouch") : DailyGiftDesignAssets.Load().coin;
                case PrizeWheelKind.Life: return assets.home.Find("PrizeWheelLife");
                case PrizeWheelKind.Rocket:
                case PrizeWheelKind.Bomb:
                case PrizeWheelKind.RainbowOrb:
                case PrizeWheelKind.GoldenSeeker:
                    return AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/HeartOfTheRain/App/PreLevel/Art/GameplayIdle_{kind}.png");
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        static IEnumerator ReviewCatalog(PrizeWheelPage page) {
            while (!At(Portrait)) yield return null;
            Tap(ButtonNamed("Close"));
            home.State.reduceMotion = true;
            GameLocale.Select(0);
            host.Service.Change(profile => { profile.coins = 5000; return true; });
            int chosen = 0;
            long now = host.Now();
            // Only the clock and random draw are fixed; the live button and service still perform each spin.
            typeof(PlayerProfileHost).GetProperty(nameof(PlayerProfileHost.PrizeWheel), AllInstance)
                .SetValue(host, new PrizeWheelService(host.Service, () => now, _ => chosen));
            var report = new PrizeArtReport();
            int slots = host.PrizeWheel.View().Prizes.Count;
            for (int test = 0; test <= slots; test++) {
                bool fullLives = test == slots;
                chosen = fullLives ? 3 : test;
                now += 86400;
                for (int price = 0; price < 2; price++) {
                    host.Service.Change(profile => {
                        profile.lives = fullLives ? profile.maxLives : profile.maxLives - 1;
                        profile.livesRefillDueUnix = fullLives ? 0 : now + LifeRules.RegenerationSeconds;
                        return true;
                    });
                    host.Refresh();
                    OpenFromHome();
                    yield return null;
                    var offer = host.PrizeWheel.View();
                    Check(offer.IsFree == (price == 0) && offer.CanSpin, "Expected free/paid offer for scripted draw");
                    CheckQuantities();
                    var prize = offer.Prizes[chosen];
                    var selection = Rotor.Find("Prize " + (chosen + 1) + "/Icon").GetComponent<Image>();
                    string tier = offer.IsFree ? "Free" : "Paid";
                    if (test == 0 || fullLives) {
                        Capture(tier + (fullLives ? "FullLives" : "Standard") + "Dial.png");
                        yield return null;
                    }
                    var before = host.Service.Read();
                    Tap(ButtonNamed("Spin"));
                    while (!Visible<Image>("Gift prize", .95f) || !Visible<Text>("Gift quantity", .95f)) yield return null;
                    var after = host.Service.Read();
                    var receipt = after.prizeWheelSpins.Last();
                    Check(after.prizeWheelSpins.Count == before.prizeWheelSpins.Count + 1 && receipt.PrizeIndex == chosen
                        && receipt.Cost == offer.Cost && receipt.Kind == prize.Kind && receipt.Amount == prize.Amount,
                        "A single spin must award the item and quantity on its selected wedge");
                    Check(after.coins == before.coins - offer.Cost + (prize.Kind == PrizeWheelKind.Coins ? prize.Amount : 0),
                        "Actual wallet debit and credit match the displayed spin");
                    int starter = Array.IndexOf(new[] { PrizeWheelKind.Rocket, PrizeWheelKind.Bomb, PrizeWheelKind.RainbowOrb,
                        PrizeWheelKind.GoldenSeeker }, prize.Kind);
                    int tool = Array.IndexOf(new[] { PrizeWheelKind.Hammer, PrizeWheelKind.Axe, PrizeWheelKind.Ram }, prize.Kind);
                    for (int i = 0; i < before.starting.Length; i++)
                        Check(after.starting[i] == before.starting[i] + (i == starter ? prize.Amount : 0),
                            "Starter inventory matches the award");
                    for (int i = 0; i < before.tools.Length; i++)
                        Check(after.tools[i] == before.tools[i] + (i == tool ? prize.Amount : 0), "Tool inventory matches the award");
                    Check(after.lives == before.lives + (prize.Kind == PrizeWheelKind.Life ? prize.Amount : 0), "Life award matches the wheel");
                    CheckLanding(receipt);
                    CheckPrizePresentation(receipt);
                    var icon = Visible<Image>("Gift prize", .95f);
                    string screenshot = $"Award-{tier}-{chosen + 1}-{prize.Kind}" + (fullLives ? "-FullLives" : "") + ".png";
                    Capture(screenshot);
                    report.spins.Add(new PrizeArtCheck {
                        kind = prize.Kind.ToString(), slot = chosen + 1, cost = receipt.Cost, amount = receipt.Amount,
                        fullLives = fullLives, segmentAsset = AssetDatabase.GetAssetPath(selection.sprite),
                        awardAsset = AssetDatabase.GetAssetPath(icon.sprite), screenshot = screenshot
                    });
                    while (page.IsSpinning) yield return null;
                    Tap(ButtonNamed("Close"));
                    yield return null;
                }
            }
            foreach (var spin in report.spins) {
                while (!File.Exists(Path.Combine(Output, spin.screenshot))) yield return null;
            }
            File.WriteAllText(Path.Combine(Output, "PrizeArtwork.json"), JsonUtility.ToJson(report, true));
        }

        static void Finish(Exception error) {
            Time.timeScale = 1;
            Directory.CreateDirectory(Output);
            File.WriteAllText(Path.Combine(Output, "PlayMode.txt"), error == null ? $"PASS: {checks} live Unity checks" : error.ToString());
            if (error != null) Debug.LogException(error);
            EditorApplication.update -= Tick;
            SceneManager.sceneLoaded -= Isolate;
            SessionState.EraseBool(Key);
            SelectedSize().SetValue(View(), SessionState.GetInt(Key + ".previous", 0));
            var group = ResolutionGroup();
            int first = SessionState.GetInt(Key + ".start", 0);
            for (int i = 1; i >= 0; i--) group.GetType().GetMethod("RemoveCustomSize").Invoke(group, new object[] { first + i });
            EditorApplication.Exit(error == null ? 0 : 1);
        }
    }
}
#endif
