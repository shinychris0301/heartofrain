using System.Collections.Generic;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Shop;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.App.Profile
{
    // Both claim modals cover the Home wallet. Show the confirmed balance on
    // the modal's safe area while the same Shop animation plays above it.
    sealed class ClaimCoinRewardPresentation
    {
        struct Claim
        {
            public int coins, balance;
            public Vector2? source;
        }

        readonly HomePage home;
        readonly RectTransform wallet, walletIcon;
        readonly Text balance;
        readonly ShopCoinRewardReveal reveal;
        readonly Queue<Claim> pending = new Queue<Claim>();
        Claim current;
        float elapsed;

        public ClaimCoinRewardPresentation(HomePage home, RectTransform safe, Font font, DailyGiftDesignAssets fallback)
        {
            this.home = home;
            var page = home.GetComponent<ShopPage>();
            var shop = page ? page.assets : null;
            var coin = shop ? shop.Find("RewardCoin") : fallback.coin;
            var plaque = shop ? shop.Find("LB2_RowTop") : fallback.chrome;
            var star = shop ? shop.Find("RewardStar_R2") : fallback.star;

            var layer = Rect("Claim reward overlay", safe, 0, 0, 0, 0);
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            layer.offsetMin = layer.offsetMax = Vector2.zero;
            layer.gameObject.AddComponent<RectMask2D>();
            wallet = Rect("Reward coin wallet", layer, 12, 4, 112, 34);
            var plate = wallet.gameObject.AddComponent<Image>();
            plate.sprite = plaque;
            plate.type = Image.Type.Sliced;
            plate.pixelsPerUnitMultiplier = 3;
            plate.raycastTarget = false;
            walletIcon = Rect("Reward wallet coin", wallet, 4, 2, 30, 30);
            var icon = walletIcon.gameObject.AddComponent<Image>();
            icon.sprite = coin;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            balance = Rect("Reward wallet balance", wallet, 36, 2, 70, 30).gameObject.AddComponent<Text>();
            balance.font = font;
            balance.color = new Color32(22, 53, 76, 255);
            balance.alignment = TextAnchor.MiddleCenter;
            balance.raycastTarget = false;
            wallet.gameObject.SetActive(false);
            reveal = new ShopCoinRewardReveal(layer, null, font, coin, plaque, star);
        }

        public void Play(int coins, int total, Vector2? source)
        {
            if (coins <= 0) return;
            pending.Enqueue(new Claim { coins = coins, balance = total, source = source });
            if (current.coins == 0) Tick(0);
        }

        public void Tick(float delta)
        {
            if (current.coins == 0 && pending.Count == 0) return;
            if (!home.RewardPresentationForeground)
            {
                HideVisuals();
                return;
            }

            bool reduced = home.State.reduceMotion;
            float duration = reduced ? ShopCoinRewardReveal.StaticDuration : ShopCoinRewardReveal.Duration;
            if (current.coins == 0 || elapsed >= duration)
            {
                if (pending.Count == 0) { Cancel(); return; }
                current = pending.Dequeue();
                elapsed = 0;
            }

            wallet.gameObject.SetActive(true);
            reveal.DrawFrom(current.source, walletIcon, current.coins, elapsed, reduced);
            float fraction = reduced ? 1 : ShopCoinRewardReveal.CollectionProgress(elapsed);
            int start = Mathf.Max(0, current.balance - current.coins);
            int shown = start + Mathf.RoundToInt((current.balance - start) * fraction);
            string text = HomeLayoutEngine.CompactNumber(shown);
            if (balance.text != text)
            {
                balance.text = text;
                balance.fontSize = 16;
                LabelFit.Apply(balance, 70, 30, 9);
            }
            balance.rectTransform.localScale = Vector3.one * (reduced ? 1 : 1 + .11f * ShopCoinRewardReveal.WalletImpact(elapsed));
            elapsed += Mathf.Min(delta, .1f);
        }

        public void Cancel()
        {
            pending.Clear();
            current = default;
            elapsed = 0;
            HideVisuals();
        }

        void HideVisuals()
        {
            wallet.gameObject.SetActive(false);
            reveal.Hide();
        }

        static RectTransform Rect(string name, RectTransform parent, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }
    }
}
