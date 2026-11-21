using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.App.PageHeader
{
    // The v0.34 plaque is shared by page chrome. Titles remain live, localized TMP.
    // Coordinates are in each page's safe-area UI units, not physical pixels.
    public static class SharedPageTitle336
    {
        public const float Top = 12f;
        public const float Height = 60f;
        public const float ContentGap = 14f;
        public const float ContentTop = Top + Height + ContentGap;

        static Sprite plaque;
        static Sprite trophy;

        public static Rect Slot(float pageWidth)
        {
            float width = Mathf.Min(360f, pageWidth - 26f);
            return new Rect((pageWidth - width) * .5f, Top, width, Height);
        }

        public static void Attach(RectTransform chrome, RectTransform title, float pageWidth,
            bool showTrophy = false, float rightReserve = 0f)
        {
            if (!chrome || !title) return;
            if (!plaque) plaque = Resources.Load<Sprite>("HOTR_PageHeader336/Plaque");
            if (!plaque)
            {
                Debug.LogError("Shared page title plaque is missing from Resources.");
                return;
            }

            Rect slot = Slot(pageWidth);
            var panel = new GameObject("Shared page title plaque", typeof(RectTransform), typeof(Image));
            var panelRect = (RectTransform)panel.transform;
            panelRect.SetParent(chrome, false);
            Place(panelRect, slot.x, slot.y, slot.width, slot.height);
            panelRect.SetSiblingIndex(0);
            var panelImage = panel.GetComponent<Image>();
            panelImage.sprite = plaque;
            panelImage.type = Image.Type.Sliced;
            panelImage.raycastTarget = false;

            float left = 18f;
            if (showTrophy)
            {
                if (!trophy) trophy = Resources.Load<Sprite>("HOTR_PageHeader336/Trophy");
                if (trophy)
                {
                    var icon = new GameObject("Leaderboard trophy", typeof(RectTransform), typeof(Image));
                    var iconRect = (RectTransform)icon.transform;
                    iconRect.SetParent(panelRect, false);
                    Place(iconRect, 18f, 9f, 42f, 42f);
                    var image = icon.GetComponent<Image>();
                    image.sprite = trophy;
                    image.preserveAspect = true;
                    image.raycastTarget = false;
                    left = 68f;
                }
            }

            Place(title, slot.x + left, slot.y + 6f,
                Mathf.Max(50f, slot.width - left - 18f - Mathf.Max(0f, rightReserve)), 48f);
            var text = title.GetComponent<TextMeshProUGUI>();
            if (!text) return;
            // The existing Rubik material supplies the gold edge and navy depth.
            // Its face is white, so the vertex tint gives legible dark lettering
            // on the cream plaque without changing other screens' material preset.
            text.enableVertexGradient = true;
            text.colorGradient = new VertexGradient(
                new Color32(33, 75, 101, 255), new Color32(33, 75, 101, 255),
                new Color32(19, 50, 73, 255), new Color32(19, 50, 73, 255));
            text.color = Color.white;
            text.fontSize = 30f;
            text.fontSizeMax = 30f;
            text.fontSizeMin = Mathf.Min(17f, text.fontSizeMin);
            text.enableAutoSizing = true;
            text.overflowMode = TextOverflowModes.Ellipsis;
        }

        static void Place(RectTransform value, float x, float y, float width, float height)
        {
            value.anchorMin = value.anchorMax = value.pivot = new Vector2(0f, 1f);
            value.anchoredPosition = new Vector2(x, -y);
            value.sizeDelta = new Vector2(width, height);
        }
    }
}
