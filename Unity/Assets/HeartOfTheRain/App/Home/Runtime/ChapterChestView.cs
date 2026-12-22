using System;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeartOfTheRain.App.Home
{
    public sealed class ChapterChestView : MonoBehaviour
    {
        const float ButtonWidth = 154, ButtonHeight = 48, Gap = 10, Edge = 12, FadeTime = .2f;
        HomePage home;
        Canvas overlay;
        CanvasScaler scaler;
        CanvasGroup foreground;
        RectTransform center;
        Button proceed;
        Text label;
        HomeControlLabel control;
        RewardChestReveal reveal;
        Action finished;
        float elapsed, fadeElapsed;
        int shownFrame, locale = -1;
        Rect lastArea;
        float lastScale;
        bool firstForegroundFrame = true, closing;

        public void Show(HomePage page, PreLevelAssets art, int chapter, RewardGrant grant, Action onFinished)
        {
            home = page;
            finished = onFinished;
            shownFrame = Time.frameCount;
            var root = Node("Chapter reward", home.transform);
            overlay = root.gameObject.AddComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.sortingOrder = 65;
#if UNITY_2022_3_OR_NEWER
            overlay.vertexColorAlwaysGammaSpace = true;
#endif
            scaler = root.gameObject.AddComponent<CanvasScaler>();
            root.gameObject.AddComponent<GraphicRaycaster>();
            foreground = root.gameObject.AddComponent<CanvasGroup>();
            var shade = Node("Shade", root).gameObject.AddComponent<Image>();
            Stretch(shade.rectTransform);
            shade.color = new Color(0, 0, 0, .76f);
            center = Node("Centered chest", root);

            var font = art.home.fontRoles && art.home.fontRoles.primaryAction ? art.home.fontRoles.primaryAction : art.home.boldFont;
            reveal = new RewardChestReveal(center, DailyGiftDesignAssets.Load(), font);
            reveal.SetRewards(grant, art);
            var button = Node("Continue", root);
            button.sizeDelta = new Vector2(ButtonWidth, ButtonHeight);
            var skin = button.gameObject.AddComponent<Image>();
            skin.sprite = art.home.Find("R4_Start");
            proceed = button.gameObject.AddComponent<Button>();
            proceed.targetGraphic = skin;
            proceed.interactable = false;
            proceed.navigation = new Navigation { mode = Navigation.Mode.None };
            proceed.onClick.AddListener(FinishReading);
            control = button.gameObject.AddComponent<HomeControlLabel>();
            control.action = "continue";
            label = Node("Continue label", button).gameObject.AddComponent<Text>();
            Stretch(label.rectTransform);
            label.font = font;
            label.fontSize = 18;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.raycastTarget = false;
            label.supportRichText = false;

            home.SetPresentation(true, false);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            Layout();
            reveal.Show();
            Sample();
        }

        void Layout()
        {
            float scale = home.CurrentUIScale;
            var area = Screen.safeArea;
            if (area.width <= 0 || area.height <= 0) area = new Rect(0, 0, Screen.width, Screen.height);
            if (lastArea != area || !Mathf.Approximately(scale, lastScale))
            {
                lastArea = area;
                lastScale = scale;
                scaler.scaleFactor = overlay.scaleFactor = scale;
                float width = area.width / scale;
                float height = area.height / scale;
                // Keep the chest in the safe area's center, with room below its square for the action.
                float diameter = Mathf.Max(1f, Mathf.Min(398f, width - Edge * 2f, height - (ButtonHeight + Gap + Edge) * 2f));
                center.anchoredPosition = (area.center - new Vector2(Screen.width, Screen.height) * .5f) / scale;
                center.sizeDelta = Vector2.one * diameter;
                reveal.Layout(diameter);
                ((RectTransform)proceed.transform).anchoredPosition = center.anchoredPosition +
                    Vector2.down * (diameter * .38f + Gap + ButtonHeight * .5f);
            }
            if (locale == GameLocale.Revision) return;
            locale = GameLocale.Revision;
            label.text = control.label = GameLocale.T("Continue");
            LabelFit.Apply(label, ButtonWidth - 12, ButtonHeight - 4, 12);
        }

        void LateUpdate()
        {
            if (!overlay) return;
            if (!home.RewardPresentationForeground || !home.PresentationVisible)
            {
                firstForegroundFrame = true;
                return;
            }
            bool handleInput = !firstForegroundFrame && Time.frameCount != shownFrame;
            firstForegroundFrame = false;
            if (handleInput)
            {
                float delta = Mathf.Min(Time.unscaledDeltaTime, .25f);
                if (closing) fadeElapsed += delta;
                else elapsed = Mathf.Min(elapsed + delta, RewardChestReveal.Duration);
            }
            Layout();
            Sample();
            if (closing && (home.State.reduceMotion || fadeElapsed >= FadeTime))
            {
                var notify = finished;
                finished = null;
                notify?.Invoke();
            }
            else if (handleInput && proceed.interactable && BackPressed()) FinishReading();
        }

        void Sample()
        {
            if (home.State.reduceMotion) elapsed = RewardChestReveal.Duration;
            reveal.Sample(elapsed);
            foreground.alpha = 1f - Mathf.SmoothStep(0f, 1f, fadeElapsed / FadeTime);
            bool revealed = elapsed >= RewardChestReveal.Duration;
            if (proceed.gameObject.activeSelf != revealed) proceed.gameObject.SetActive(revealed);
            bool ready = revealed && !closing;
            if (proceed.interactable == ready) return;
            proceed.interactable = ready;
            if (ready && EventSystem.current) EventSystem.current.SetSelectedGameObject(proceed.gameObject);
        }

        void OnApplicationPause(bool paused) => firstForegroundFrame = true;
        void OnApplicationFocus(bool focused) => firstForegroundFrame = true;

        static bool BackPressed()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        void FinishReading()
        {
            if (closing || firstForegroundFrame || Time.frameCount == shownFrame ||
                !proceed.interactable || !home.RewardPresentationForeground || !home.PresentationVisible) return;
            closing = true;
            proceed.interactable = false;
        }

        public void Hide()
        {
            finished = null;
            if (!overlay) return;
            if (proceed && EventSystem.current && EventSystem.current.currentSelectedGameObject == proceed.gameObject)
                EventSystem.current.SetSelectedGameObject(null);
            reveal?.Hide();
            overlay.gameObject.SetActive(false);
            Destroy(overlay.gameObject);
            overlay = null;
        }

        void OnDestroy() => Hide();

        static RectTransform Node(string name, Transform parent)
        {
            var node = new GameObject(name, typeof(RectTransform));
            node.transform.SetParent(parent, false);
            return (RectTransform)node.transform;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
