using System.Collections.Generic;
using System.Globalization;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.App.Profile
{
    // Samples the prize wheel's reveal without owning the reward or its acknowledgement.
    internal sealed class RewardChestReveal
    {
        public const float Duration = 2.40f;
        public const float ChestReadyTime = .20f;
        static readonly string[] Starting = {"Rocket", "Bomb", "RainbowOrb", "GoldenSeeker"};
        static readonly string[] Tools = {"boosterHammer", "boosterAxe", "boosterRam", "boosterAtlas"};
        static readonly Color Ink = new Color32(17, 49, 79, 255);
        readonly Image[] stars = new Image[24];
        readonly List<Prize> prizes = new List<Prize>();
        readonly DailyGiftDesignAssets art;
        readonly Font font;
        readonly RectTransform root;
        readonly DailyGiftGlow light, flash;
        readonly PrizeWheelGiftRays rays;
        readonly Image chest;
        int count;
        float diameter;
        public bool IsVisible => root.gameObject.activeSelf;

        sealed class Prize
        {
            public Image icon;
            public Text quantity;
            public Vector2 position;
        }

        public RewardChestReveal(RectTransform parent, DailyGiftDesignAssets art, Font font,
            string name = "Reward chest reveal")
        {
            this.art = art;
            this.font = font;
            root = Node(name, parent);
            Stretch(root);
            light = Glow("Warm light");
            rays = Node("Golden burst", root).gameObject.AddComponent<PrizeWheelGiftRays>();
            Stretch(rays.rectTransform);
            rays.raycastTarget = false;
            flash = Glow("Chest flash");
            var sparks = Node("Gift sparks", root);
            Stretch(sparks);
            for (int i = 0; i < stars.Length; i++)
                stars[i] = Icon("Gold glint", sparks, art.star);
            chest = Icon("Gift chest", root, art.chest);
            Hide();
        }

        public void SetReward(Sprite sprite, int amount)
        {
            count = 0;
            Add(sprite, amount, CultureInfo.InvariantCulture);
            Layout(diameter);
        }

        public void SetRewards(RewardGrant grant, PreLevelAssets assets)
        {
            count = 0;
            var culture = CultureInfo.GetCultureInfo(GameLocale.Codes[GameLocale.Current]);
            Add(art.coin, grant.coins, culture);
            Add(assets.Find("RewardStar_R2") ?? art.star, grant.stars, culture);
            for (int i = 0; i < Starting.Length; i++)
                Add(assets.Find(Starting[i]), grant.starting[i], culture);
            for (int i = 0; i < Tools.Length; i++)
                Add(assets.gameplay.Get(Tools[i]), grant.tools[i], culture);
            Layout(diameter);
        }

        void Add(Sprite sprite, int amount, CultureInfo culture)
        {
            if (amount <= 0) return;
            if (count == prizes.Count)
            {
                var icon = Icon("Gift prize", root, null);
                var quantity = Node("Gift quantity", root).gameObject.AddComponent<Text>();
                quantity.font = font;
                quantity.color = Ink;
                quantity.alignment = TextAnchor.MiddleCenter;
                quantity.horizontalOverflow = HorizontalWrapMode.Overflow;
                quantity.verticalOverflow = VerticalWrapMode.Overflow;
                quantity.supportRichText = false;
                quantity.raycastTarget = false;
                var outline = quantity.gameObject.AddComponent<Outline>();
                outline.effectDistance = new Vector2(1.4f, -1.4f);
                outline.effectColor = new Color32(255, 247, 213, 255);
                prizes.Add(new Prize { icon = icon, quantity = quantity });
            }
            var prize = prizes[count++];
            prize.icon.sprite = sprite;
            prize.quantity.text = amount.ToString(culture);
        }

        public void Layout(float size)
        {
            diameter = size;
            Center(chest.rectTransform, Vector2.one * size * .64f);
            foreach (var star in stars)
                Center(star.rectTransform, Vector2.one * size * .077f);

            int columns = Mathf.Min(count, 5);
            float spacing = columns > 1 ? Mathf.Min(.87f / columns, .29f) * size : 0;
            float iconSize = columns == 1 ? size * .48f : spacing * .78f;
            for (int i = 0; i < count; i++)
            {
                var prize = prizes[i];
                int rowSize = Mathf.Min(columns, count - i / columns * columns);
                prize.position = new Vector2((i % columns - (rowSize - 1) * .5f) * spacing,
                    count > columns ? (.16f - .31f * (i / columns)) * size : 0);
                Center(prize.icon.rectTransform, Vector2.one * iconSize);
                Center(prize.quantity.rectTransform, new Vector2(columns == 1 ? size * .52f : spacing, 51));
                prize.quantity.fontSize = columns == 1 ? 38 : Mathf.Clamp(Mathf.RoundToInt(spacing * .38f), 14, 25);
            }
        }

        public void Show(float elapsed = 0)
        {
            Sample(elapsed);
            root.gameObject.SetActive(true);
        }

        public void Hide() => root.gameObject.SetActive(false);

        public void Sample(float elapsed)
        {
            float appear = Mathf.Clamp01(elapsed / ChestReadyTime);
            float lift = Mathf.SmoothStep(0, 1, (elapsed - .34f) / .65f);
            float blink = Mathf.Sin(Mathf.PI * Mathf.Clamp01((elapsed - .34f) / .32f));
            float burst = Mathf.Clamp01((elapsed - .36f) / 1.92f);
            light.color = new Color(1f, .64f, .13f, appear * (.58f + .36f * blink));
            rays.color = new Color(1f, .60f, .12f, appear * (.30f + .66f * (1f - burst) * lift));
            rays.rectTransform.localRotation = Quaternion.Euler(0, 0, 13f * burst);
            flash.color = new Color(1f, .96f, .71f, .94f * blink);
            flash.rectTransform.localScale = Vector3.one * (.48f + .40f * lift);

            float chestExit = Mathf.SmoothStep(0, 1, (elapsed - .47f) / .31f);
            float chestAlpha = appear * (1f - chestExit);
            chest.color = new Color(1, 1, 1, chestAlpha);
            chest.gameObject.SetActive(chestAlpha > 0);
            chest.rectTransform.anchoredPosition = Vector2.up * ((-.17f + .15f * appear - .10f * chestExit) * diameter);
            chest.rectTransform.localScale = Vector3.one * (.50f + .50f * appear
                + .30f * Mathf.Sin(appear * Mathf.PI) - .28f * chestExit);
            chest.rectTransform.localRotation = Quaternion.Euler(0, 0, -9f * (1f - appear));

            float prizeAlpha = Mathf.Clamp01((elapsed - .38f) / .16f);
            Vector2 prizePosition = Vector2.up * ((-.10f + .18f * lift + .07f * Mathf.Sin(lift * Mathf.PI)) * diameter);
            float prizeScale = .38f + .62f * lift + .40f * Mathf.Sin(lift * Mathf.PI);
            float quantityAlpha = Mathf.SmoothStep(0, 1, (elapsed - .57f) / .36f);
            for (int i = 0; i < prizes.Count; i++)
            {
                var prize = prizes[i];
                prize.icon.gameObject.SetActive(i < count && prizeAlpha > 0);
                prize.quantity.gameObject.SetActive(i < count && quantityAlpha > 0);
                if (i >= count) continue;
                Vector2 liftedPosition = prizePosition + prize.position * lift;
                prize.icon.color = new Color(1, 1, 1, prizeAlpha);
                prize.icon.rectTransform.anchoredPosition = liftedPosition;
                prize.icon.rectTransform.localScale = Vector3.one * prizeScale;
                prize.quantity.color = new Color(.067f, .192f, .31f, quantityAlpha);
                prize.quantity.rectTransform.anchoredPosition = count == 1
                    ? Vector2.down * ((.32f - .04f * quantityAlpha) * diameter)
                    : liftedPosition + Vector2.down * (prize.icon.rectTransform.sizeDelta.y * .64f + 6);
                prize.quantity.rectTransform.localScale = Vector3.one * (.80f + .20f * quantityAlpha
                    + .20f * Mathf.Sin(Mathf.PI * quantityAlpha));
            }

            for (int i = 0; i < stars.Length; i++)
            {
                float direction = i * Mathf.PI * 2f / stars.Length + .13f;
                float flight = Mathf.Clamp01((burst - .04f * (i % 4)) / .88f);
                float travel = 1f - (1f - flight) * (1f - flight);
                float radius = diameter * (.11f + (.25f + i % 3 * .033f) * travel);
                var star = stars[i];
                float linger = i % 4 == 0 ? .65f * lift : 0f;
                star.color = new Color(1f, .88f, .56f, Mathf.Max(linger, Mathf.Min(1f, flight * 9f) * (1f - flight)));
                star.rectTransform.anchoredPosition = radius * new Vector2(Mathf.Cos(direction), Mathf.Sin(direction));
                star.rectTransform.localScale = Vector3.one * (1.04f - .47f * travel);
                star.rectTransform.localRotation = Quaternion.Euler(0, 0, 15f * i + 64f * travel);
            }
        }

        DailyGiftGlow Glow(string name)
        {
            var glow = Node(name, root).gameObject.AddComponent<DailyGiftGlow>();
            Stretch(glow.rectTransform);
            glow.raycastTarget = false;
            return glow;
        }

        static Image Icon(string name, Transform parent, Sprite sprite)
        {
            var icon = Node(name, parent).gameObject.AddComponent<Image>();
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            return icon;
        }

        static RectTransform Node(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        static void Center(RectTransform rect, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.sizeDelta = size;
        }
    }
}
