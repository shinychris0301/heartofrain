using System;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.M47;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.App.Settings
{
    public sealed class GameplaySettingsModal : MonoBehaviour
    {
        public GameplaySettingsAssets assets;
        public Button gear;
        public Action<string> Requested;

        Canvas canvas;
        Button music, sound, exit, resume;
        Image musicIcon, soundIcon, exitIcon, musicSlash, soundSlash;
        Rect lastGear, lastSafe;

        public bool IsVisible => canvas && canvas.gameObject.activeSelf;

        public void Show(GameSettingsState state)
        {
            if (!canvas) Build();
            canvas.gameObject.SetActive(true);
            RefreshToggle(music, musicSlash, "Music", state.Music);
            RefreshToggle(sound, soundSlash, "Sound", state.Sound);
            Reflow(true);
        }

        public void Hide()
        {
            if (canvas) canvas.gameObject.SetActive(false);
        }

        void Build()
        {
            var root = Node("Gameplay Settings Canvas", transform);
            canvas = root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 220;
#if UNITY_2022_3_OR_NEWER
            canvas.vertexColorAlwaysGammaSpace = true;
#endif
            root.gameObject.AddComponent<GraphicRaycaster>();
            var dim = Node("Settings shade", root);
            dim.anchorMin = Vector2.zero;
            dim.anchorMax = Vector2.one;
            dim.offsetMin = dim.offsetMax = Vector2.zero;
            var shade = dim.gameObject.AddComponent<Image>();
            shade.color = new Color(0f, 0f, 0f, .62f);
            shade.raycastTarget = true;

            var originalFace = gear.image;
            music = Control(root, "music", "toggle:music", originalFace.sprite);
            sound = Control(root, "sound", "toggle:sound", originalFace.sprite);
            exit = Control(root, "exit", "exit", originalFace.sprite, assets.quickControlExit);
            exit.GetComponent<HomeControlLabel>().label = GameLocale.T("Exit");
            var ivory = new Color32(255, 249, 230, 255);
            musicIcon = SpriteIcon(music.transform, "Music icon", assets.Find("MusicGlyph"), GameplayHUD.SettingsIconRatio);
            soundIcon = SpriteIcon(sound.transform, "Sound icon", assets.Find("SoundGlyph"), GameplayHUD.SettingsIconRatio);
            StyleGlyph(musicIcon, ivory);
            StyleGlyph(soundIcon, ivory);
            var slash = assets.Find("OffSlash");
            musicSlash = SpriteIcon(music.transform, "Music off", slash, .60f);
            soundSlash = SpriteIcon(sound.transform, "Sound off", slash, .60f);
            exitIcon = Node("Exit icon", exit.transform).gameObject.AddComponent<GameplayExitGlyph>();
            StyleGlyph(exitIcon, ivory);
            exitIcon.raycastTarget = false;
            CenterIcon(exitIcon.rectTransform, GameplayHUD.SettingsIconRatio);

            // Put a matching gear above the shade so this same location can close the flyout.
            resume = Control(root, "resume", "resume", originalFace.sprite, originalFace.material);
            resume.image.color = originalFace.color;
            resume.GetComponent<HomeControlLabel>().label = GameLocale.T("Settings") + " (" + GameLocale.T("Close") + ")";
        }

        Button Control(Transform parent, string name, string action, Sprite sprite, Material material = null)
        {
            var node = Node(name, parent);
            var image = node.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.material = material;
            image.preserveAspect = true;
            var button = node.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.colors = gear.colors;
            button.onClick.AddListener(() => Requested?.Invoke(action));
            var label = node.gameObject.AddComponent<HomeControlLabel>();
            label.action = action;
            return button;
        }

        void RefreshToggle(Button button, Image slash, string label, bool enabled)
        {
            button.image.material = enabled ? assets.quickControlActive : assets.quickControlMuted;
            slash.gameObject.SetActive(!enabled);
            button.GetComponent<HomeControlLabel>().label =
                GameLocale.T(label) + " (" + GameLocale.T(enabled ? "On" : "Off") + ")";
        }

        static void StyleGlyph(Image icon, Color ivory)
        {
            icon.color = ivory;
            var bevel = icon.gameObject.AddComponent<Outline>();
            bevel.effectColor = new Color32(218, 159, 62, 255);
            bevel.effectDistance = new Vector2(.65f, -.65f);
            var shadow = icon.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.22f, .10f, .02f, .78f);
            shadow.effectDistance = new Vector2(1f, -1.5f);
        }

        void LateUpdate()
        {
            if (!IsVisible) return;
            Reflow(false);
            ApplyButtonTint(music, musicIcon, musicSlash);
            ApplyButtonTint(sound, soundIcon, soundSlash);
            ApplyButtonTint(exit, exitIcon);
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            bool back = UnityEngine.InputSystem.Keyboard.current != null &&
                UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            bool back = Input.GetKeyDown(KeyCode.Escape);
#endif
            if (back) Requested?.Invoke("resume");
        }

        static void ApplyButtonTint(Button button, Image icon, Image slash = null)
        {
            // Use the Button's current transition color for the whole control, including its emblem.
            var tint = button.image.canvasRenderer.GetColor();
            icon.canvasRenderer.SetColor(tint);
            if (slash) slash.canvasRenderer.SetColor(tint);
        }

        void Reflow(bool force)
        {
            var anchor = (RectTransform)gear.transform;
            var min = RectTransformUtility.WorldToScreenPoint(null, anchor.TransformPoint(anchor.rect.min));
            var max = RectTransformUtility.WorldToScreenPoint(null, anchor.TransformPoint(anchor.rect.max));
            var gearRect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            var safe = Screen.safeArea;
            if (safe.width <= 0 || safe.height <= 0) safe = new Rect(0, 0, Screen.width, Screen.height);
            if (!force && gearRect == lastGear && safe == lastSafe) return;
            lastGear = gearRect;
            lastSafe = safe;
            Place(resume, gearRect);
            Place(music, GameplaySettingsLayout.AboveGear(gearRect, safe, 0));
            Place(sound, GameplaySettingsLayout.AboveGear(gearRect, safe, 1));
            Place(exit, GameplaySettingsLayout.AboveGear(gearRect, safe, 2));
        }

        static void Place(Button button, Rect area)
        {
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = area.position;
            rect.sizeDelta = area.size;
        }

        static Image SpriteIcon(Transform parent, string name, Sprite sprite, float size)
        {
            var node = Node(name, parent);
            var image = node.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            CenterIcon(node, size);
            return image;
        }

        static void CenterIcon(RectTransform node, float size)
        {
            node.anchorMin = Vector2.one * ((1f - size) * .5f);
            node.anchorMax = Vector2.one * ((1f + size) * .5f);
            node.offsetMin = node.offsetMax = Vector2.zero;
        }

        static RectTransform Node(string name, Transform parent)
        {
            var node = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            node.SetParent(parent, false);
            return node;
        }
    }
}
