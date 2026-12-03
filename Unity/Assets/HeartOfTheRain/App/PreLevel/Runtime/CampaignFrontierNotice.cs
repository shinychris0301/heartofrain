using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Localization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeartOfTheRain.App.PreLevel
{
    // The next level is a display milestone until a playable definition ships.
    // This gate must run before HomeLevelFlow indexes its level array.
    public static class CampaignFrontier
    {
        public static int DisplayLevel(int completed, int currentLevel, int available)
        {
            if(available > 0 && completed >= available)return available + 1;
            // A released Chapter 1 save kept currentLevel at its old cap of 50.
            // Once the next chapter exists, its next unplayed board is 51.
            return completed>0&&completed%50==0&&currentLevel==completed&&available>completed?completed+1:currentLevel;
        }

        public static bool IsBeyondAvailable(int requested, int completed, int available)
        {
            return available > 0 && requested > available && completed >= available;
        }
    }

    [DisallowMultipleComponent]
    public sealed class CampaignFrontierNotice : MonoBehaviour
    {
        public HomePage home;
        public PreLevelAssets assets;
        Canvas canvas;
        CanvasScaler scaler;
        RectTransform safe, panel;
        Text title, message, buttonText;
        Vector2Int lastSize;
        Rect lastSafe;
        float lastScale;

        public bool IsVisible => canvas && canvas.gameObject.activeSelf;

        public void Show()
        {
            if (!home || !assets || !assets.home) return;
            if (!canvas) Build();
            canvas.gameObject.SetActive(true);
            Reflow();
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        public void Hide()
        {
            if (canvas) canvas.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!IsVisible) return;
            if (lastSize.x != Screen.width || lastSize.y != Screen.height || lastSafe != Screen.safeArea ||
                Mathf.Abs(lastScale - home.CurrentUIScale) > .01f) Reflow();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            bool back = UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            bool back = Input.GetKeyDown(KeyCode.Escape);
#endif
            if (back) Hide();
        }

        void Build()
        {
            var root = Rect("Campaign frontier canvas", transform);
            canvas = root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 260;
#if UNITY_2022_3_OR_NEWER
            canvas.vertexColorAlwaysGammaSpace = true;
#endif
            scaler = root.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            root.gameObject.AddComponent<GraphicRaycaster>();
            var shade = Rect("Shade", root);
            shade.anchorMin = Vector2.zero; shade.anchorMax = Vector2.one;
            shade.sizeDelta = Vector2.zero;
            var dim = shade.gameObject.AddComponent<Image>();
            dim.color = new Color(.02f, .04f, .08f, .78f);
            dim.raycastTarget = true;
            safe = Rect("Safe area", root);
            panel = Rect("Panel", safe);
            var shell = panel.gameObject.AddComponent<Image>();
            shell.sprite = assets.Find("ModalShell_R2");
            shell.type = Image.Type.Sliced;
            shell.pixelsPerUnitMultiplier = 4;
            shell.raycastTarget = false;
            title = Label("Title", panel, 22, Color.white);
            message = Label("Message", panel, 21, new Color32(25, 55, 76, 255));
            var button = Rect("Close button", panel);
            var buttonImage = button.gameObject.AddComponent<Image>();
            buttonImage.sprite = assets.home.Find("R4_Start");
            buttonImage.type = Image.Type.Simple;
            buttonImage.preserveAspect = true;
            var hit = button.gameObject.AddComponent<Button>();
            hit.targetGraphic = buttonImage;
            hit.onClick.AddListener(Hide);
            buttonText = Label("Close label", button, 24, Color.white);
        }

        void Reflow()
        {
            float scale = home.CurrentUIScale;
            scaler.scaleFactor = scale;
            canvas.scaleFactor = scale;
            var area = Screen.safeArea;
            if (area.width <= 0 || area.height <= 0) area = new Rect(0, 0, Screen.width, Screen.height);
            float width = area.width / scale, height = area.height / scale;
            Place(safe, area.x / scale, (Screen.height - area.yMax) / scale, width, height);
            float pw = Mathf.Min(344, width - 20), ph = Mathf.Min(352, height - 20);
            Place(panel, (width - pw) / 2, (height - ph) / 2, pw, ph);
            Place(title.rectTransform, 24, 16, pw - 48, 44);
            Place(message.rectTransform, 38, 108, pw - 76, 90);
            var button = buttonText.transform.parent as RectTransform;
            Place(button, (pw - 220) / 2, ph - 87, 220, 66);
            Place(buttonText.rectTransform, 12, 8, 196, 47);
            title.text = GameLocale.T("Chapter Complete");
            message.text = GameLocale.T("A new version will be released soon");
            buttonText.text = GameLocale.T("Close");
            LabelFit.Apply(title, pw - 48, 44, 18);
            LabelFit.Apply(message, pw - 76, 90, 15);
            LabelFit.Apply(buttonText, 196, 47, 18);
            lastSize = new Vector2Int(Screen.width, Screen.height);
            lastSafe = Screen.safeArea;
            lastScale = scale;
        }

        Text Label(string name, Transform parent, int size, Color color)
        {
            var t = Rect(name, parent).gameObject.AddComponent<Text>();
            t.font = assets.home.fontRoles && assets.home.fontRoles.primaryAction
                ? assets.home.fontRoles.primaryAction : assets.home.boldFont;
            t.fontSize = size;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = color;
            t.supportRichText = false;
            t.raycastTarget = false;
            return t;
        }

        static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
