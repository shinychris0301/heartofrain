using System;
using System.Collections;
using System.Globalization;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.Branding.Fonts;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeartOfTheRain.App.Profile
{
    [DisallowMultipleComponent]
    public sealed partial class PrizeWheelPage : MonoBehaviour
    {
        const string RouteKey = "prize-wheel";
        const string InsufficientCoinsMessage = "You do not have enough coins. Buy more in the Shop to keep spinning the wheel.";
        const float PanelHeight = 572;
        const float AccelerationDuration = .70f;
        const float CruiseDuration = 1.25f;
        const float BrakeDuration = 3.25f;
        const float SpinDuration = AccelerationDuration + CruiseDuration + BrakeDuration;
        const float LandedPause = .45f;
        const int FullTurns = 11;
        const float CoinsNoticeHeight = 55;
        static readonly Color WarmInk = new Color32(58, 37, 15, 255);
        static readonly Color TealInk = new Color32(24, 51, 51, 255);
        static readonly Color Navy = new Color32(21, 54, 94, 255);

        HomePage home;
        PreLevelAssets assets;
        PlayerProfileHost profile;
        DailyGiftDesignAssets shared;
        Sprite wheelSprite, axeSprite, ramSprite, orbSprite, paidSprite, pouchSprite, lifeSprite;
        Canvas canvas;
        CanvasScaler scaler;
        RectTransform safe, panel, wheel, rotor, pointer, closeRect, statusGroup, spinRect;
        Image spinArt, costIcon;
        RawImage backdrop;
        RenderTexture blurred;
        Sprite backdropSource;
        TextMeshProUGUI header;
        Text status, coinsNotice, spinLabel;
        Button close, spin;
        HomeControlLabel closeControlLabel, spinControlLabel;
        readonly RectTransform[] prizes = new RectTransform[8];
        readonly Image[] prizeIcons = new Image[8];
        readonly Text[] prizeAmounts = new Text[8];
        readonly HomeControlLabel[] prizeAccessibility = new HomeControlLabel[8];

        PrizeWheelOffer offer, displayedPrizes, pendingOffer;
        PrizeWheelReceipt result;
        string command, message;
        enum SpinPhase { Ready, Rotating, Landed, Reward }
        SpinPhase phase;
        bool acknowledgingCoins, applicationPaused;
        Coroutine motion;
        float angle, scale;
        int locale, seenCoins, seenLives;
        long seenDay;
        Vector2Int screenSize;
        Rect safeArea;

        public bool IsVisible => canvas && canvas.gameObject.activeInHierarchy;
        public bool IsSpinning => phase != SpinPhase.Ready;
        float MotionDelta => applicationPaused ? 0 : Mathf.Min(Time.unscaledDeltaTime, .10f);
        bool OfferInputsChanged => seenCoins != home.State.coins || seenLives != home.State.lives || seenDay != profile.Now() / 86400;

        public void Configure(HomePage page, PreLevelAssets art, PlayerProfileHost host)
        {
            home = page;
            assets = art;
            profile = host;
            home.NavigationRequested.AddListener(Route);
        }

        void Route(string route)
        {
            if (route == RouteKey) Show();
            else if (route == "journey" || route == "leaderboard" || route == "teams" ||
                     route == "team" || route == "shop" || route == "coins" ||
                     route == "settings" || route == "profile" || route == "cup" ||
                     route == "daily" || route == "wellworks" || route == "video")
                Hide(false);
        }

        public void Show()
        {
            var flow = home.GetComponent<HomeLevelFlow>();
            if (IsVisible || !home.PresentationInteractable || !home.State.prizeWheelVisible ||
                !flow || !flow.CanOpenAppSettings || profile.PrizeWheel == null) return;

            ReadOffer();
            if (offer == null)
            {
                profile.ShowHomeError(Show);
                return;
            }

            Build();
            ShowWheel();
            angle = 0;
            ShowAngle(angle);
            result = null;
            acknowledgingCoins = false;
            message = command == null ? null : "Could not save. Please try again.";
            displayedPrizes = pendingOffer ?? offer;
            SetPrizes(displayedPrizes);
            home.ShowEvents(false);
            home.SetPresentation(true, false);
            canvas.gameObject.SetActive(true);
            Layout();
            Present();
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(close.gameObject);
        }

        public void Hide(bool restore = true)
        {
            if (!IsVisible) return;
            if (motion != null) StopCoroutine(motion);
            motion = null;
            phase = SpinPhase.Ready;
            result = null;
            canvas.gameObject.SetActive(false);
            ShowWheel();
            ReleaseBackdrop();
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            if (restore) home.SetPresentation(true, true);
        }

        public void Request(string action)
        {
            if (!IsVisible) return;
            if (action == "close") { Hide(); return; }
            if (action != "spin" || !spin.interactable || IsSpinning) return;
            if (NeedsCoins)
            {
                acknowledgingCoins = !acknowledgingCoins;
                Present();
                return;
            }
            if (command == null)
            {
                command = Guid.NewGuid().ToString("N");
                pendingOffer = offer;
            }
            PrizeWheelOffer spinningOffer = pendingOffer;
            try
            {
                // The model books the debit, grant and receipt together before any motion starts.
                result = profile.PrizeWheel.Spin(command, spinningOffer);
                command = null;
                pendingOffer = null;
            }
            catch (InvalidOperationException rejection) when (
                rejection is PrizeWheelOfferChangedException || rejection is PrizeWheelInsufficientCoinsException)
            {
                command = null;
                pendingOffer = null;
                ReadOffer();
                message = offer == null && rejection is PrizeWheelInsufficientCoinsException ? InsufficientCoinsMessage : null;
                if (NeedsCoins) acknowledgingCoins = true;
                else
                {
                    result = null;
                    ShowWheel();
                }
                if (result == null && offer != null) SetPrizes(offer);
                Present();
                return;
            }
            catch (Exception)
            {
                // An uncertain commit is retried with the original command and displayed offer.
                result = null;
                ShowWheel();
                message = "Could not save. Please try again.";
                Present();
                return;
            }

            message = null;
            SetPrizes(spinningOffer);
            profile.Refresh();
            ReadOffer();
            float target = angle + FullTurns * 360f + Mathf.Repeat(result.PrizeIndex * 45f - angle, 360f);
            ShowWheel();
            phase = SpinPhase.Rotating;
            Present();
            motion = StartCoroutine(AnimateSpin(target));
        }

        IEnumerator AnimateSpin(float target)
        {
            float start = angle, elapsed = 0;
            while (elapsed < SpinDuration && !home.State.reduceMotion)
            {
                float progress = SpinProgress(elapsed, out float speed);
                float rotation = Mathf.Lerp(start, target, progress);
                ShowAngle(rotation);
                float tooth = Mathf.Repeat(rotation + 22.5f, 45f);
                pointer.localScale = Vector3.one * (1f + .1f * speed * Mathf.Clamp01(1f - tooth / 13f));
                yield return null;
                elapsed += MotionDelta;
            }

            angle = Mathf.Repeat(target, 360);
            ShowAngle(angle);
            pointer.localScale = Vector3.one;
            phase = SpinPhase.Landed;
            if (!home.State.reduceMotion)
            {
                Present();
                for (float pause = 0; pause < LandedPause && !home.State.reduceMotion; pause += MotionDelta)
                    yield return null;
            }

            phase = SpinPhase.Reward;
            yield return RevealGift();

            result = null;
            ShowWheel();
            phase = SpinPhase.Ready;
            motion = null;
            if (OfferInputsChanged) ReadOffer();
            if (offer != null) SetPrizes(offer);
            Present();
        }

        static float SpinProgress(float elapsed, out float speed)
        {
            // Integrate a smooth speed ramp so distance and speed join cleanly at each boundary.
            const float brakeStarts = AccelerationDuration + CruiseDuration;
            const float fullTravel = AccelerationDuration / 2 + CruiseDuration + BrakeDuration / 2;
            if (elapsed < AccelerationDuration)
            {
                float ramp = elapsed / AccelerationDuration;
                speed = Mathf.SmoothStep(0, 1, ramp);
                return AccelerationDuration * RampDistance(ramp) / fullTravel;
            }
            if (elapsed < brakeStarts)
            {
                speed = 1;
                return (AccelerationDuration / 2 + elapsed - AccelerationDuration) / fullTravel;
            }
            float braking = Mathf.Clamp01((elapsed - brakeStarts) / BrakeDuration);
            speed = Mathf.SmoothStep(1, 0, braking);
            float travel = AccelerationDuration / 2 + CruiseDuration + BrakeDuration * (braking - RampDistance(braking));
            return travel / fullTravel;
        }

        static float RampDistance(float t) => t * t * t * (1 - t / 2);

        void ShowAngle(float rotation)
        {
            rotor.localRotation = Quaternion.Euler(0, 0, rotation);
            Quaternion upright = Quaternion.Euler(0, 0, -rotation);
            foreach (var prize in prizes) prize.localRotation = upright;
        }

        void OnApplicationPause(bool paused) => applicationPaused = paused;

        void ReadOffer()
        {
            seenCoins = home.State.coins;
            seenLives = home.State.lives;
            seenDay = profile.Now() / 86400;
            try
            {
                offer = profile.PrizeWheel.View();
                if (message == InsufficientCoinsMessage) message = null;
            }
            catch (Exception) { offer = null; }
        }

        void Update()
        {
            if (!IsVisible) return;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            bool back = UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            bool back = Input.GetKeyDown(KeyCode.Escape);
#endif
            if (back) { Hide(); return; }
            if (screenSize.x != Screen.width || screenSize.y != Screen.height || safeArea != Screen.safeArea ||
                Mathf.Abs(scale - DesiredScale(Screen.safeArea)) > .01f)
                Layout();
            bool offerChanged = !IsSpinning && command == null && OfferInputsChanged;
            if (offerChanged)
            {
                ReadOffer();
                if (offer != null) SetPrizes(offer);
            }
            if (offerChanged || locale != GameLocale.Revision) Present();
        }

        void Build()
        {
            if (canvas) return;
            shared = DailyGiftDesignAssets.Load();
            wheelSprite = Resources.Load<Sprite>("GoldenHeart/PrizeWheel/MuromDialDaylight");
            axeSprite = Resources.Load<Sprite>("HOTR_GameplayR2/Boosters/Booster_WoodcuttersAxe");
            ramSprite = Resources.Load<Sprite>("HOTR_GameplayR2/Boosters/Booster_ChannelRam");
            orbSprite = assets.Find("RainbowOrb");
            paidSprite = assets.home.Find("PrizeWheelPaidButton");
            pouchSprite = assets.home.Find("PrizeWheelCoinPouch");
            lifeSprite = assets.home.Find("PrizeWheelLife");
            if (!shared || !wheelSprite || !axeSprite || !ramSprite || !orbSprite || !paidSprite || !pouchSprite || !lifeSprite)
                throw new InvalidOperationException("Prize Wheel art bindings are missing");

            var root = RectNode("Prize Wheel Canvas", transform);
            canvas = root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 310;
#if UNITY_2022_3_OR_NEWER
            canvas.vertexColorAlwaysGammaSpace = true;
#endif
            scaler = root.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            root.gameObject.AddComponent<GraphicRaycaster>();
            backdrop = RectNode("Chapter backdrop", root).gameObject.AddComponent<RawImage>();
            Stretch(backdrop.rectTransform);
            backdrop.raycastTarget = false;
            var shade = ImageNode("Modal shade", root, null);
            Stretch(shade.rectTransform);
            shade.color = new Color32(7, 18, 40, 112);
            shade.raycastTarget = true;

            safe = RectNode("Safe area", root);
            panel = RectNode("Prize Wheel panel", safe);
            // Shared Daily Gift, Rain Cup and Wellworks modal skin.
            var shell = ImageNode("DG_Chrome", panel, shared.chrome);
            shell.type = Image.Type.Sliced;
            shell.preserveAspect = false;
            shell.pixelsPerUnitMultiplier = 3.891f;
            Stretch(shell.rectTransform);
            header = RectNode("Prize Wheel title", panel).gameObject.AddComponent<TextMeshProUGUI>();
            header.font = assets.home.fontRoles.majorHeadingTmp;
            header.fontSize = header.fontSizeMax = 30;
            header.fontSizeMin = 15;
            header.enableAutoSizing = true;
            header.alignment = TextAlignmentOptions.Center;
            header.color = new Color32(255, 244, 215, 255);
            header.raycastTarget = false;
            header.richText = false;
            OptionFFontRoles.SetNoWrap(header);
            OptionFFontRoles.ApplyPageHeader(header, assets.home.fontRoles);

            wheel = RectNode("Wheel", panel);
            rotor = RectNode("Wheel rotor", wheel);
            Stretch(rotor);
            Stretch(ImageNode("Murom dial", rotor, wheelSprite).rectTransform);
            for (int i = 0; i < prizes.Length; i++)
            {
                prizes[i] = RectNode("Prize " + (i + 1).ToString(CultureInfo.InvariantCulture), rotor);
                prizeAccessibility[i] = prizes[i].gameObject.AddComponent<HomeControlLabel>();
                prizeIcons[i] = ImageNode("Icon", prizes[i], null);
                prizeAmounts[i] = TextNode("Amount", prizes[i], 16, i % 2 == 0 ? WarmInk : TealInk);
                prizeAmounts[i].verticalOverflow = VerticalWrapMode.Overflow;
            }
            pointer = RectNode("Fixed pointer", wheel);
            var pointerArt = pointer.gameObject.AddComponent<PrizeWheelPointer>();
            pointerArt.raycastTarget = false;
            BuildGiftReveal();

            statusGroup = RectNode("Offer status", panel);
            status = TextNode("Status", statusGroup, 13, Navy);
            coinsNotice = TextNode("Insufficient coins notice", statusGroup, 17, new Color32(114, 53, 32, 255));
            coinsNotice.horizontalOverflow = HorizontalWrapMode.Wrap;
            coinsNotice.gameObject.SetActive(false);
            spin = ButtonNode("Spin", panel, "spin", out spinControlLabel);
            spinRect = (RectTransform)spin.transform;
            spinArt = ImageNode("Action art", spinRect, shared.primary);
            spinArt.type = Image.Type.Sliced;
            spinArt.preserveAspect = false;
            Stretch(spinArt.rectTransform);
            costIcon = ImageNode("Spin price coin", spinRect, shared.coin);
            spinLabel = TextNode("Spin label", spinRect, 19, Color.white);
            var stroke = spinLabel.gameObject.AddComponent<Outline>();
            stroke.effectColor = new Color32(5, 51, 64, 220);
            stroke.effectDistance = new Vector2(1, -1);

            close = ButtonNode("Close", panel, "close", out closeControlLabel);
            closeRect = (RectTransform)close.transform;
            Stretch(ImageNode("DG_Close", closeRect, shared.close).rectTransform);
        }

        void SetPrizes(PrizeWheelOffer current)
        {
            displayedPrizes = current;
            for (int i = 0; i < prizes.Length; i++)
            {
                PrizeWheelPrize prize = current.Prizes[i];
                prizeIcons[i].sprite = Icon(prize.Kind, prize.Amount);
                prizeAmounts[i].text = prize.Amount.ToString(CultureInfo.InvariantCulture);
            }
        }

        bool NeedsCoins => command == null &&
            (offer?.CanSpin == false || offer == null && message == InsufficientCoinsMessage);

        Sprite Icon(PrizeWheelKind kind, int amount)
        {
            switch (kind)
            {
                case PrizeWheelKind.Coins: return amount >= 500 ? pouchSprite : shared.coin;
                case PrizeWheelKind.Hammer: return shared.hammer;
                case PrizeWheelKind.Rocket: return shared.rocket;
                case PrizeWheelKind.Life: return lifeSprite;
                case PrizeWheelKind.Axe: return axeSprite;
                case PrizeWheelKind.Ram: return ramSprite;
                case PrizeWheelKind.Bomb: return shared.bomb;
                case PrizeWheelKind.RainbowOrb: return orbSprite;
                case PrizeWheelKind.GoldenSeeker: return assets.Find("GoldenSeeker");
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        void Present()
        {
            locale = GameLocale.Revision;
            closeControlLabel.label = GameLocale.T("Close");
            bool retry = command != null;
            bool needsCoins = !IsSpinning && NeedsCoins;
            if (!needsCoins) acknowledgingCoins = false;
            header.text = GameLocale.T(giftReveal.gameObject.activeSelf ? "You won" : "Prize Wheel");
            bool free = !retry && offer != null && offer.IsFree;
            bool paid = !acknowledgingCoins && !free && !retry && (offer != null || needsCoins);
            spin.interactable = !IsSpinning && (retry || offer != null || needsCoins);
            spinArt.sprite = paid ? paidSprite : shared.primary;
            spinArt.pixelsPerUnitMultiplier = paid ? 9.7f : 8.57f;
            spinArt.color = spin.interactable ? Color.white : new Color32(193, 198, 203, 255);
            costIcon.gameObject.SetActive(paid);
            spinLabel.text = acknowledgingCoins ? GameLocale.T("Got it") :
                retry ? GameLocale.T("Retry spin") : free ? GameLocale.T("Spin for free") :
                paid ? GameLocale.Format("Spin for {0} coins", offer?.Cost ?? PrizeWheelService.PaidSpinCoins) : GameLocale.T("Unavailable");
            spinControlLabel.label = needsCoins
                ? spinLabel.text + ". " + GameLocale.T(InsufficientCoinsMessage) : spinLabel.text;

            for (int i = 0; i < prizes.Length; i++)
            {
                PrizeWheelPrize prize = displayedPrizes.Prizes[i];
                string key = prize.Kind == PrizeWheelKind.Coins ? "Coins" :
                    prize.Kind == PrizeWheelKind.GoldenSeeker ? "Golden Seeker" :
                    prize.Kind == PrizeWheelKind.RainbowOrb ? "Rainbow Orb" :
                    prize.Kind == PrizeWheelKind.Life ? "Extra life" : prize.Kind.ToString();
                prizeAccessibility[i].label = prizeAmounts[i].text + " " + GameLocale.T(key).Replace("\n", " ");
            }

            string statusText = IsSpinning ? (phase == SpinPhase.Reward ? "Opening gift…" : "Spinning…") : message ??
                (offer == null ? "Unavailable" : free ? "One free spin per day" : "Today's free spin was used");
            status.gameObject.SetActive(!needsCoins && phase != SpinPhase.Landed);
            status.text = GameLocale.T(statusText);
            coinsNotice.gameObject.SetActive(needsCoins);
            if (needsCoins) coinsNotice.text = GameLocale.T(InsufficientCoinsMessage);
            LayoutLabels();
        }

        float DesiredScale(Rect area)
        {
            float width = area.width > 0 ? area.width : Screen.width;
            float height = area.height > 0 ? area.height : Screen.height;
            return Mathf.Max(.25f, Mathf.Min(home.CurrentUIScale, width / 320, height / 620));
        }

        void Layout()
        {
            screenSize = new Vector2Int(Screen.width, Screen.height);
            safeArea = Screen.safeArea;
            Rect area = safeArea;
            if (area.width <= 0 || area.height <= 0) area = new Rect(0, 0, Screen.width, Screen.height);
            scale = DesiredScale(area);
            scaler.scaleFactor = canvas.scaleFactor = scale;
            Place(safe, area.x / scale, (Screen.height - area.yMax) / scale, area.width / scale, area.height / scale);
            float width = Mathf.Min(393, safe.rect.width - 24);
            float diameter = Mathf.Min(width - 40, 332);
            float height = PanelHeight - (332 - diameter);
            Place(panel, (safe.rect.width - width) / 2, (safe.rect.height - height) / 2, width, height);
            Place(header.rectTransform, 32, 2, width - 64, 56);
            Place(closeRect, width - 55, -34, 51, 51);
            Place(wheel, (width - diameter) / 2, 80, diameter, diameter);
            Place(pointer, diameter * .4525f, -diameter * .03f, diameter * .095f, diameter * .12f);
            LayoutGiftReveal(diameter);

            float iconSize = Mathf.Clamp(diameter * .145f, 33, 49);
            const float amountHeight = 22;
            float itemWidth = Mathf.Max(iconSize, 43), itemHeight = iconSize + amountHeight;
            for (int i = 0; i < prizes.Length; i++)
            {
                float radians = i * Mathf.PI / 4;
                float x = diameter * (.498f + .292f * Mathf.Sin(radians));
                float y = diameter * (.494f - .292f * Mathf.Cos(radians));
                var prize = prizes[i];
                prize.anchorMin = prize.anchorMax = new Vector2(0, 1);
                prize.pivot = new Vector2(.5f, .5f);
                prize.anchoredPosition = new Vector2(x, -y);
                prize.sizeDelta = new Vector2(itemWidth, itemHeight);
                Place(prizeIcons[i].rectTransform, (itemWidth - iconSize) / 2, 0, iconSize, iconSize);
                Place(prizeAmounts[i].rectTransform, 0, iconSize, itemWidth, amountHeight);
            }
            Place(statusGroup, 20, height - 158, width - 40, CoinsNoticeHeight);
            Place(spinRect, 25, height - 97, width - 50, 61);
            LayoutLabels();
            LayoutBackdrop();
        }

        void LayoutLabels()
        {
            float statusWidth = statusGroup.rect.width, buttonWidth = spinRect.rect.width;
            Place(status.rectTransform, 0, 21, statusWidth, 35);
            status.fontSize = 13;
            LabelFit.Apply(status, status.rectTransform.rect.width, 35, 10);
            if (coinsNotice.gameObject.activeSelf)
            {
                Place(coinsNotice.rectTransform, 0, 0, statusWidth, CoinsNoticeHeight);
                coinsNotice.fontSize = 17;
                while (coinsNotice.fontSize > 11 && coinsNotice.preferredHeight > CoinsNoticeHeight + .01f)
                    coinsNotice.fontSize--;
            }
            bool paid = costIcon.gameObject.activeSelf;
            float iconSpace = paid ? 32 : 0;
            spinLabel.fontSize = 19;
            LabelFit.Apply(spinLabel, buttonWidth - 22 - iconSpace, 61, 12);
            float labelWidth = Mathf.Min(buttonWidth - 22 - iconSpace, spinLabel.preferredWidth + 8);
            float start = (buttonWidth - iconSpace - labelWidth) / 2;
            Place(costIcon.rectTransform, start, 19, 23, 23);
            Place(spinLabel.rectTransform, start + iconSpace, 0, labelWidth, 61);
        }

        void LayoutBackdrop()
        {
            Sprite source = home.ProfileBackground;
            if (source != backdropSource)
            {
                ReleaseBackdrop();
                if (source)
                {
                    backdropSource = source;
                    blurred = ProfileBackdrop.Blur(source.texture);
                    backdrop.texture = blurred ? (Texture)blurred : source.texture;
                }
            }
            backdrop.enabled = backdrop.texture;
            if (!backdrop.texture) return;
            float screenAspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            float imageAspect = backdrop.texture.width / (float)backdrop.texture.height;
            backdrop.uvRect = screenAspect > imageAspect
                ? new Rect(0, (1 - imageAspect / screenAspect) / 2, 1, imageAspect / screenAspect)
                : new Rect((1 - screenAspect / imageAspect) / 2, 0, screenAspect / imageAspect, 1);
        }

        void ReleaseBackdrop()
        {
            ProfileBackdrop.Release(blurred);
            blurred = null;
            backdropSource = null;
            if (backdrop) backdrop.texture = null;
        }

        Button ButtonNode(string name, Transform parent, string action, out HomeControlLabel label)
        {
            var hit = ImageNode(name, parent, null);
            hit.color = Color.clear;
            hit.raycastTarget = true;
            var button = hit.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => Request(action));
            label = hit.gameObject.AddComponent<HomeControlLabel>();
            label.action = action;
            return button;
        }

        Text TextNode(string name, Transform parent, int size, Color color)
        {
            var text = RectNode(name, parent).gameObject.AddComponent<Text>();
            text.font = assets.home.boldFont;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.supportRichText = false;
            text.raycastTarget = false;
            return text;
        }

        static Image ImageNode(string name, Transform parent, Sprite sprite)
        {
            var image = RectNode(name, parent).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        static RectTransform RectNode(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        void OnDestroy()
        {
            ReleaseBackdrop();
            if (home) home.NavigationRequested.RemoveListener(Route);
        }
    }

    // Fixed garnet pointer from the wheel design. The HTML and Unity dials both rotate beneath it.
    [RequireComponent(typeof(CanvasRenderer))]
    sealed class PrizeWheelPointer : MaskableGraphic
    {
        static readonly Vector2[] OutlinePoints =
        {
            new Vector2(.5f, 1), new Vector2(.84f, .87f), new Vector2(1, .63f),
            new Vector2(.5f, 0), new Vector2(0, .63f), new Vector2(.16f, .87f)
        };
        static readonly Vector2[] GarnetPoints =
        {
            new Vector2(.5f, .88f), new Vector2(.74f, .79f), new Vector2(.84f, .63f),
            new Vector2(.5f, .20f), new Vector2(.16f, .63f), new Vector2(.26f, .79f)
        };
        static readonly Color32[] Brass =
        {
            new Color32(255, 239, 168, 255), new Color32(230, 170, 74, 255),
            new Color32(165, 101, 32, 255), new Color32(255, 206, 104, 255),
            new Color32(183, 115, 36, 255), new Color32(254, 220, 137, 255)
        };
        static readonly Color32[] Garnet =
        {
            new Color32(255, 203, 155, 255), new Color32(184, 76, 67, 255),
            new Color32(128, 43, 40, 255), new Color32(105, 35, 38, 255),
            new Color32(179, 62, 53, 255), new Color32(224, 125, 89, 255)
        };

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            AddFace(mesh, OutlinePoints, Brass, new Color32(213, 151, 62, 255));
            AddFace(mesh, GarnetPoints, Garnet, new Color32(197, 77, 65, 255));
        }

        void AddFace(VertexHelper mesh, Vector2[] points, Color32[] colors, Color32 center)
        {
            Rect bounds = rectTransform.rect;
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector2(bounds.center.x, bounds.yMin + bounds.height * .63f), center, Vector2.zero);
            for (int i = 0; i < points.Length; i++)
            {
                mesh.AddVert(bounds.min + Vector2.Scale(bounds.size, points[i]), colors[i], Vector2.zero);
                mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % points.Length);
            }
        }
    }
}
