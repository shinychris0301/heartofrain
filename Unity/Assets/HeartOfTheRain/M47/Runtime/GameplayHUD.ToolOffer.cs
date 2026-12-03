using System;
using System.Globalization;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.Profile;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeartOfTheRain.M47
{
    public sealed partial class GameplayHUD
    {
        static readonly string[] ToolEffects = {
            "Hits one cell.", "Hits a column.", "Hits a row.", "Shuffles movable tiles."
        };
        static readonly Color ToolOfferInk = new Color32(25, 61, 56, 255);
        static readonly Color ToolOfferMuted = new Color32(65, 86, 78, 255);
        static readonly Color ToolOfferWarning = new Color32(137, 54, 31, 255);
        const int ToolOfferWidth = 536;
        const int ToolOfferHeight = 676;
        const int ToolOfferShoulder = 104;
        const int ToolOfferDisplayHeight = 324;
        static Sprite toolOfferCard, toolOfferPill, toolOfferReady, toolOfferDisabled, toolOfferGlow;

        public void ShowToolOffer(int kind, int balance, int price, Action<Action<bool, string>> purchase)
        {
            if (kind < 0 || kind >= boosterIds.Length || price <= 0 || purchase == null) return;
            PauseChanged?.Invoke(true);
            OpenModal(new Color32(15, 32, 30, 158));
            var owner = modal;
            var panel = Place(GO("Dialog", owner), 0, 0, ToolOfferWidth, ToolOfferHeight);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, .5f);
            panel.anchoredPosition = Vector2.zero;

            EnsureToolOfferArt();
            var shadow = Picture(panel, null, -35, ToolOfferHeight - 47, ToolOfferWidth + 70, 94);
            shadow.preserveAspect = false;
            shadow.sprite = toolOfferGlow;
            shadow.color = new Color32(8, 27, 22, 178);

            var card = Picture(panel, null, 0, 0, ToolOfferWidth, ToolOfferHeight);
            card.name = "Booster purchase surface";
            card.sprite = toolOfferCard;

            var display = Place(GO("Booster display", panel), 0, 0, ToolOfferWidth, ToolOfferDisplayHeight);
            var contact = Picture(display, null, 144, 279, 248, 46);
            contact.preserveAspect = false;
            contact.sprite = toolOfferGlow;
            contact.color = new Color32(44, 84, 67, 96);
            RewardIconLayout.ToolBounds(kind, 125, 38, 286, out float artX, out float artY, out float artSize);
            var artwork = Picture(display, boosterIds[kind], artX, artY, artSize, artSize);
            artwork.name = "Booster artwork";
            var quantityBadge = Picture(display, null, 376, 256, 62, 42, true);
            quantityBadge.sprite = toolOfferPill;
            var quantity = DialogLabel(quantityBadge.transform, "counter", "×1", 0, 0, 62, 42, 26, ToolOfferInk);
            quantity.name = "Booster quantity";

            var title = DialogLabel(panel, "title", boosterNames[kind], 38, 336, 460, 61, 51, ToolOfferInk);
            var titleOutline = title.GetComponent<Outline>();
            if (titleOutline) titleOutline.enabled = false;
            DialogLabel(panel, "body", ToolEffects[kind], 38, 398, 460, 53, 28, ToolOfferMuted, false);

            var rewardArt = DailyGiftDesignAssets.Load();
            var coinSprite = rewardArt && rewardArt.coin ? rewardArt.coin : assets.Get("coin_1");
            var walletCoin = Picture(panel, null, 0, 461, 34, 34);
            walletCoin.name = "Booster wallet coin";
            walletCoin.sprite = coinSprite;
            var wallet = DialogLabel(panel, "status", "", 0, 454, 394, 49, 27, ToolOfferMuted, false);
            wallet.name = "Booster wallet balance";
            wallet.alignment = TextAnchor.MiddleLeft;
            SetDialogText(wallet, "status", GameLocale.Format("Balance: {0} coins", balance), false);
            float walletWidth = Mathf.Min(398, wallet.preferredWidth + 8);
            float walletLeft = (ToolOfferWidth - walletWidth - 45) * .5f;
            Place(walletCoin.gameObject, walletLeft, 461, 34, 34);
            Place(wallet.gameObject, walletLeft + 45, 454, walletWidth, 49);
            var status = DialogLabel(panel, "status", "", 47, 505, 442, 32, 24, ToolOfferWarning, false);
            status.name = "Booster purchase status";

            const float buyWidth = 462f;
            var buy = Click(panel, null, null, 37, 550, buyWidth, 100, null);
            buy.name = "Buy booster";
            var buyArt = buy.image;
            ColorBlock buyColors = buy.colors;
            buyColors.disabledColor = Color.white;
            buy.colors = buyColors;
            var action = DialogLabel(buy.transform, "action", "Buy", 0, 5, 198, 89, 37, Color.white);
            var actionCoin = Picture(buy.transform, null, 0, 28, 42, 42);
            actionCoin.sprite = coinSprite;
            var priceLabel = DialogLabel(buy.transform, "action", price.ToString(CultureInfo.InvariantCulture),
                0, 5, 135, 89, 38, Color.white);
            priceLabel.name = "Booster purchase price";
            priceLabel.alignment = TextAnchor.MiddleLeft;

            var cancel = Click(panel, null, null, 418, 78, 100, 100, null);
            cancel.name = "Cancel booster purchase";
            cancel.image.color = Color.clear;
            var closeDisc = Picture(cancel.transform, null, 25, 25, 50, 50, true);
            closeDisc.sprite = toolOfferPill;
            var close = Picture(cancel.transform, "Icon_Close", 34, 34, 32, 32);
            close.color = ToolOfferInk;
            cancel.targetGraphic = closeDisc;
            var cancelAccessibility = cancel.gameObject.AddComponent<HomeControlLabel>();
            cancelAccessibility.action = "cancel-booster";
            cancelAccessibility.label = GameLocale.T("Cancel");
            cancel.onClick.AddListener(() => { if (cancel.interactable && modal == owner) Close(true); });

            var accessibility = buy.gameObject.AddComponent<HomeControlLabel>();
            accessibility.action = "buy-booster";
            accessibility.label = GameLocale.Format("Buy 1 {0} for {1} coins", GameLocale.T(boosterNames[kind]), price);

            void CenterPriceAction()
            {
                float actionWidth = Mathf.Min(200, action.preferredWidth + 10);
                float priceWidth = Mathf.Min(135, priceLabel.preferredWidth + 8);
                float left = (buyWidth - actionWidth - priceWidth - 70) * .5f;
                Place(action.gameObject, left, 5, actionWidth, 89);
                Place(actionCoin.gameObject, left + actionWidth + 16, 28, 42, 42);
                Place(priceLabel.gameObject, left + actionWidth + 70, 5, priceWidth, 89);
            }

            void SetStatus(string key, bool warning)
            {
                SetDialogText(status, "status", GameLocale.T(key), false);
                status.color = warning ? ToolOfferWarning : ToolOfferMuted;
            }

            void SetCanBuy(bool canBuy)
            {
                buyArt.sprite = canBuy ? toolOfferReady : toolOfferDisabled;
                buy.interactable = canBuy;
            }

            CenterPriceAction();
            SetCanBuy(balance >= price);
            if (!buy.interactable) SetStatus("Not enough coins", true);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            buy.onClick.AddListener(() =>
            {
                if (!buy.interactable || modal != owner) return;
                SetCanBuy(false);
                cancel.interactable = false;
                SetStatus("Checking purchase…", false);
                bool completed = false;
                purchase((ok, error) =>
                {
                    if (!this || !owner || modal != owner || completed) return;
                    completed = true;
                    if (ok) { Close(true); return; }

                    bool pending = error == "PurchasePending";
                    bool lowCoins = error == "Not enough coins" || error == "insufficient_coins";
                    SetStatus(pending ? "Confirm purchase status" : lowCoins ? "Not enough coins" :
                        "Purchase unavailable. Try again.", !pending);
                    string actionKey = pending ? "Retry" : "Buy";
                    SetDialogText(action, "action", GameLocale.T(actionKey));
                    CenterPriceAction();
                    accessibility.label = pending ? GameLocale.T("Confirm purchase status") :
                        GameLocale.Format("Buy 1 {0} for {1} coins", GameLocale.T(boosterNames[kind]), price);
                    SetCanBuy(!lowCoins);
                    cancel.interactable = !pending;
                });
            });
        }

        static void EnsureToolOfferArt()
        {
            if (toolOfferCard) return;
            toolOfferCard = MakeToolOfferCard();
            toolOfferPill = MakeToolOfferSprite("Booster ivory pill", new Color32(255, 253, 242, 255),
                new Color32(246, 237, 217, 255), new Color32(218, 198, 157, 255), 30f);
            toolOfferReady = MakeToolOfferSprite("Booster jade action", new Color32(43, 133, 106, 255),
                new Color32(20, 90, 71, 255), new Color32(198, 168, 114, 255), 21f);
            toolOfferDisabled = MakeToolOfferSprite("Booster slate action", new Color32(112, 126, 123, 255),
                new Color32(80, 94, 92, 255), new Color32(152, 151, 133, 255), 21f);
            toolOfferGlow = MakeToolOfferSprite("Booster soft light", Color.white, Color.white, Color.white, 0f);
        }

        static Sprite MakeToolOfferCard()
        {
            // This silhouette is authored for the fixed portrait aspect of the modal.
            const int pixelWidth = ToolOfferWidth / 2;
            const int pixelHeight = ToolOfferHeight / 2;
            const float halfWidth = ToolOfferWidth / 2f - 2f;
            const float archHeight = ToolOfferShoulder - 2f;
            const float bottomRadius = 32f;
            Color cool = new Color32(181, 212, 192, 255), light = new Color32(234, 246, 225, 255);
            Color paper = new Color32(255, 251, 235, 255), warm = new Color32(245, 232, 207, 255);
            Color brass = new Color32(165, 137, 89, 255), shine = new Color32(243, 220, 171, 255);
            var pixels = new Color32[pixelWidth * pixelHeight];
            for (int row = 0; row < pixelHeight; row++)
            for (int column = 0; column < pixelWidth; column++)
            {
                float y = ToolOfferHeight - row * 2f - 1f;
                float x = column * 2f + 1f - ToolOfferWidth / 2f;
                float across = x / halfWidth;
                float arch = (y - ToolOfferShoulder) / archHeight;
                var lower = new Vector2(Mathf.Abs(x) - halfWidth + bottomRadius,
                    y - ToolOfferHeight + 2f + bottomRadius);
                float distance = y < ToolOfferShoulder
                    ? (Mathf.Sqrt(across * across + arch * arch) - 1f) * archHeight
                    : Vector2.Max(lower, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(lower.x, lower.y), 0f) - bottomRadius;
                Color enamel = Color.Lerp(cool, light, Mathf.Clamp01(.95f - .45f * across * across - .56f * y / ToolOfferDisplayHeight));
                Color ivory = Color.Lerp(paper, warm, Mathf.InverseLerp(ToolOfferDisplayHeight, ToolOfferHeight, y));
                float transition = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(ToolOfferDisplayHeight - 10, ToolOfferDisplayHeight + 7, y));
                Color face = Color.Lerp(enamel, ivory, transition);
                Color edge = Color.Lerp(brass, shine, .82f - .62f * y / ToolOfferHeight);
                Color pixel = Color.Lerp(face, edge, Mathf.Clamp01((distance + 3.5f) * .5f));
                pixel.a = Mathf.Clamp01(.5f - distance * .5f);
                pixels[row * pixelWidth + column] = pixel;
            }
            return CreateToolOfferSprite("Booster celadon arch", pixels, pixelWidth, pixelHeight, Vector4.zero);
        }

        // Nine-sliced surfaces hold their radius and trim at any portrait scale. A zero radius creates the soft light.
        static Sprite MakeToolOfferSprite(string name, Color top, Color bottom, Color trim, float radius)
        {
            const int size = 80;
            const float halfExtent = size / 2f - 1f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var offset = new Vector2(x + .5f - size / 2f, y + .5f - size / 2f);
                Color pixel;
                if (radius == 0f)
                {
                    float alpha = Mathf.Clamp01(1f - offset.sqrMagnitude / (halfExtent * halfExtent));
                    pixel = new Color(1f, 1f, 1f, alpha * alpha);
                }
                else
                {
                    var corner = new Vector2(Mathf.Abs(offset.x), Mathf.Abs(offset.y)) - Vector2.one * (halfExtent - radius);
                    float distance = Vector2.Max(corner, Vector2.zero).magnitude +
                        Mathf.Min(Mathf.Max(corner.x, corner.y), 0f) - radius;
                    pixel = Color.Lerp(Color.Lerp(bottom, top, y / (size - 1f)), trim,
                        Mathf.Clamp01(distance + 1.8f));
                    pixel.a = Mathf.Clamp01(.5f - distance);
                }
                pixels[y * size + x] = pixel;
            }
            Vector4 border = radius == 0f ? Vector4.zero : Vector4.one * (radius + 2f);
            return CreateToolOfferSprite(name, pixels, size, size, border);
        }

        static Sprite CreateToolOfferSprite(string name, Color32[] pixels, int width, int height, Vector4 border)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f, .5f),
                100, 0, SpriteMeshType.FullRect, border);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
