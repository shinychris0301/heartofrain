using System.Globalization;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Profile;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.App.Shop
{
    // Presents an already-credited coin reward using the Shop animation.
    sealed class ShopCoinRewardReveal
    {
        public const float Duration = 1.65f;
        public const float StaticDuration = 1.25f;
        const float LaunchAt = .30f;
        const float LaunchSpacing = .064f;
        const float FlightDuration = .52f;
        const float BadgeFadeEnd = 1.50f;
        const int CoinCount = 7;
        const float FirstArrival = LaunchAt + FlightDuration;
        const float LastArrival = FirstArrival + (CoinCount - 1) * LaunchSpacing;
        static readonly Color Gold = new Color32(255, 184, 55, 255);
        static readonly Color Ivory = new Color32(255, 246, 199, 255);
        static readonly Color Ink = new Color32(22, 53, 76, 255);

        readonly RectTransform safe, root, badge;
        readonly CanvasGroup badgeOpacity;
        readonly DailyGiftGlow spotlight, arrival, glint;
        readonly Image hero, badgeCoin;
        readonly Image[] coins = new Image[CoinCount];
        readonly Image[] sparks = new Image[10];
        int lastAmount;

        readonly Text amount;

        public ShopCoinRewardReveal(RectTransform safe, RectTransform overlay, Font font,
            Sprite coinSprite, Sprite plaque, Sprite star)
        {
            this.safe = safe;
            root = Rect(overlay ? "Shop coin reward reveal" : "Claim coin reward reveal", safe, Vector2.zero);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0, 1);
            if (overlay) root.SetSiblingIndex(overlay.GetSiblingIndex());
            var layer = root.gameObject.AddComponent<Canvas>();
            layer.vertexColorAlwaysGammaSpace = true;
            var input = root.gameObject.AddComponent<CanvasGroup>();
            input.blocksRaycasts = input.interactable = false;

            spotlight = Glow("Reward spotlight", 152);
            glint = Glow("Reward glint", 102);
            arrival = Glow("Wallet arrival glow", 92);
            for (int i = 0; i < sparks.Length; i++)
                sparks[i] = Art("Reward sparkle " + (i + 1), root, star, Vector2.one * 14);
            hero = Art("Reward hero coin", root, coinSprite, Vector2.one * 76);
            for (int i = 0; i < coins.Length; i++)
                coins[i] = Art("Reward transfer coin " + (i + 1), root, coinSprite, Vector2.one * (23 + i % 3 * 3));

            badge = Rect("Reward amount badge", root, new Vector2(100, 38));
            badgeOpacity = badge.gameObject.AddComponent<CanvasGroup>();
            var plaqueImage = Art("Reward amount plaque", badge, plaque, badge.sizeDelta);
            plaqueImage.type = Image.Type.Sliced;
            plaqueImage.pixelsPerUnitMultiplier = 3;
            badgeCoin = Art("Reward amount coin", badge, coinSprite, Vector2.one * 25);
            amount = Rect(overlay ? "Video coin reward" : "Claim coin reward", badge, new Vector2(64, 32)).gameObject.AddComponent<Text>();
            amount.font = font;
            amount.alignment = TextAnchor.MiddleCenter;
            amount.horizontalOverflow = HorizontalWrapMode.Overflow;
            amount.color = Ink;
            amount.raycastTarget = false;
            Hide();
        }

        public static float CollectionProgress(float elapsed) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(FirstArrival - .03f, LastArrival + .11f, elapsed));

        public static float CardOpacity(float elapsed) =>
            1 - Mathf.SmoothStep(0, 1, elapsed / .13f) + Mathf.SmoothStep(0, 1, (elapsed - BadgeFadeEnd) / (Duration - BadgeFadeEnd));

        public static float WalletImpact(float elapsed)
        {
            float first = Pulse(elapsed, FirstArrival - .035f, .21f);
            float last = Pulse(elapsed, LastArrival - .04f, .32f);
            return Mathf.Max(first * .65f, last);
        }

        public void Hide() => root.gameObject.SetActive(false);

        public void Draw(RectTransform source, RectTransform viewport, RectTransform wallet,
            int coinsAwarded, float elapsed, bool reduced)
        {
            DrawFrom(VisibleSource(safe, source, viewport), wallet, coinsAwarded, elapsed, reduced);
        }

        public static Vector2? VisibleSource(RectTransform safe, RectTransform source, RectTransform viewport)
        {
            if (!safe || !source || !viewport || !source.gameObject.activeInHierarchy) return null;
            Vector3 center = source.TransformPoint(source.rect.center);
            return viewport.rect.Contains(viewport.InverseTransformPoint(center))
                ? (Vector2?)safe.InverseTransformPoint(center) : null;
        }

        public void DrawFrom(Vector2? source, RectTransform wallet, int coinsAwarded, float elapsed, bool reduced)
        {
            root.gameObject.SetActive(true);
            Vector2 end = Center(wallet);
            if (lastAmount != coinsAwarded)
            {
                amount.text = "+" + coinsAwarded.ToString(CultureInfo.InvariantCulture);
                amount.fontSize = 25;
                LabelFit.Apply(amount, 64, 32, 12);
                lastAmount = coinsAwarded;
            }

            badgeCoin.gameObject.SetActive(reduced);
            amount.rectTransform.anchoredPosition = Vector2.right * (reduced ? 12 : 0);
            badgeCoin.rectTransform.anchoredPosition = Vector2.left * 31;
            if (reduced)
            {
                badge.anchoredPosition = Clamp(end + new Vector2(28, -49), 51, 20);
                badge.localScale = Vector3.one;
                badgeOpacity.alpha = 1;
                spotlight.gameObject.SetActive(false);
                glint.gameObject.SetActive(false);
                arrival.gameObject.SetActive(false);
                hero.gameObject.SetActive(false);
                foreach (var coin in coins) coin.gameObject.SetActive(false);
                foreach (var spark in sparks) spark.gameObject.SetActive(false);
                return;
            }

            // Stay near the wallet if the reward icon was scrolled away.
            Vector2 start = source ?? end + new Vector2(72, -94);
            start = Clamp(start + Vector2.down * 5, 64, 67);
            float lift = Mathf.SmoothStep(0, 1, elapsed / .25f);
            float reveal = Mathf.SmoothStep(0, 1, elapsed / .13f);
            float departure = Mathf.SmoothStep(0, 1, (elapsed - .40f) / .33f);
            Vector2 launch = start + Vector2.up * (14 * lift);

            Show(spotlight, launch, .66f * reveal * (1 - departure), .64f + .56f * lift, Gold);
            Show(glint, launch, .96f * Pulse(elapsed, .01f, .34f), .62f + .53f * lift, Ivory);
            Show(hero, launch, reveal * (1 - departure), .56f + .45f * lift + .16f * Pulse(elapsed, .05f, .33f) - .26f * departure,
                Color.white, -18 * (1 - lift));
            Show(arrival, end, .83f * WalletImpact(elapsed), .77f + .36f * WalletImpact(elapsed), Gold);

            float badgeIn = Mathf.SmoothStep(0, 1, (elapsed - .06f) / .15f);
            badge.anchoredPosition = Clamp(start + new Vector2(67, 8 + 9 * badgeIn), 51, 20);
            badge.localScale = Vector3.one * (.76f + .24f * badgeIn + .07f * Pulse(elapsed, .12f, .23f));
            badgeOpacity.alpha = badgeIn * (1 - Mathf.InverseLerp(1.17f, BadgeFadeEnd, elapsed));

            for (int i = 0; i < sparks.Length; i++)
            {
                float angle = (i + .32f) * Mathf.PI * 2 / sparks.Length;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float burst = Mathf.Clamp01((elapsed - .09f - .02f * (i % 3)) / .58f);
                float radius = 24 + (34 + i % 4 * 8) * Mathf.Sin(burst * Mathf.PI * .5f);
                Show(sparks[i], launch + direction * radius, Mathf.Min(1, burst * 10) * (1 - burst),
                    (i % 2 == 0 ? 1.15f : .73f) * (1 - .38f * burst), Ivory, 17 * i + 55 * burst);
            }

            Vector2 flightDirection = end - launch;
            var perpendicular = new Vector2(-flightDirection.y, flightDirection.x).normalized;
            for (int i = 0; i < coins.Length; i++)
            {
                float flight = Mathf.Clamp01((elapsed - LaunchAt - i * LaunchSpacing) / FlightDuration);
                float progress = flight * flight * (3 - 2 * flight);
                Vector2 arc = perpendicular * ((i - 3) * 18 + 14) + Vector2.up * 26;
                Vector2 point = Vector2.Lerp(launch, end, progress) + arc * (4 * flight * (1 - flight));
                float opacity = Mathf.Min(1, Mathf.Min(flight * 12, (1 - flight) * 10));
                Show(coins[i], Clamp(point, 16, 17), opacity, 1 - .37f * progress, Color.white,
                    (i % 2 == 0 ? 1 : -1) * (13 + 71 * flight));
            }
        }

        Vector2 Center(RectTransform rect) => safe.InverseTransformPoint(rect.TransformPoint(rect.rect.center));

        Vector2 Clamp(Vector2 point, float horizontalInset, float verticalInset)
        {
            Rect bounds = safe.rect;
            return new Vector2(Mathf.Clamp(point.x, bounds.xMin + horizontalInset, bounds.xMax - horizontalInset),
                Mathf.Clamp(point.y, bounds.yMin + verticalInset, bounds.yMax - verticalInset));
        }

        static float Pulse(float elapsed, float start, float duration) =>
            Mathf.Sin(Mathf.PI * Mathf.Clamp01((elapsed - start) / duration));

        static void Show(Graphic graphic, Vector2 point, float alpha, float scale, Color tint, float angle = 0)
        {
            graphic.gameObject.SetActive(alpha > .001f);
            if (alpha <= .001f) return;
            var rect = graphic.rectTransform;
            rect.anchoredPosition = point;
            rect.localScale = Vector3.one * scale;
            if (angle != 0) rect.localRotation = Quaternion.Euler(0, 0, angle);
            else rect.localRotation = Quaternion.identity;
            tint.a = alpha;
            graphic.color = tint;
        }

        DailyGiftGlow Glow(string name, float size)
        {
            var glow = Rect(name, root, Vector2.one * size).gameObject.AddComponent<DailyGiftGlow>();
            glow.raycastTarget = false;
            return glow;
        }

        static Image Art(string name, RectTransform parent, Sprite sprite, Vector2 size)
        {
            var image = Rect(name, parent, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        static RectTransform Rect(string name, RectTransform parent, Vector2 size)
        {
            var node = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            node.SetParent(parent, false);
            node.anchorMin = node.anchorMax = node.pivot = Vector2.one * .5f;
            node.sizeDelta = size;
            node.anchoredPosition = Vector2.zero;
            return node;
        }
    }
}
