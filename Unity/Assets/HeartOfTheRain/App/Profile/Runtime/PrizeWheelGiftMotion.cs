using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.App.Profile
{
    public sealed partial class PrizeWheelPage
    {
        const float GiftDuration = 2.40f;
        const float StaticGiftDuration = 1.45f;
        readonly Image[] giftStars = new Image[24];
        RectTransform giftReveal;
        DailyGiftGlow giftLight, giftFlash;
        PrizeWheelGiftRays giftRays;
        Image giftChest, giftPrize;
        Text giftQuantity;
        float giftDiameter;

        void BuildGiftReveal()
        {
            giftReveal = RectNode("Prize Wheel gift reveal", wheel);
            Stretch(giftReveal);
            giftLight = GiftGlow("Warm light");
            giftRays = RectNode("Golden burst", giftReveal).gameObject.AddComponent<PrizeWheelGiftRays>();
            Stretch(giftRays.rectTransform);
            giftRays.raycastTarget = false;
            giftFlash = GiftGlow("Chest flash");
            var sparks = RectNode("Gift sparks", giftReveal);
            Stretch(sparks);
            for (int i = 0; i < giftStars.Length; i++)
                giftStars[i] = ImageNode("Gold glint", sparks, shared.star);
            giftChest = ImageNode("Gift chest", giftReveal, shared.chest);
            giftPrize = ImageNode("Gift prize", giftReveal, null);
            giftQuantity = TextNode("Gift quantity", giftReveal, 38, new Color32(17, 49, 79, 255));
            giftQuantity.verticalOverflow = VerticalWrapMode.Overflow;
            var outline = giftQuantity.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(1.4f, -1.4f);
            outline.effectColor = new Color32(255, 247, 213, 255);
            giftReveal.gameObject.SetActive(false);
        }

        DailyGiftGlow GiftGlow(string name)
        {
            var glow = RectNode(name, giftReveal).gameObject.AddComponent<DailyGiftGlow>();
            Stretch(glow.rectTransform);
            glow.raycastTarget = false;
            return glow;
        }

        void LayoutGiftReveal(float diameter)
        {
            giftDiameter = diameter;
            CenterGiftElement(giftChest.rectTransform, Vector2.one * diameter * .64f);
            CenterGiftElement(giftPrize.rectTransform, Vector2.one * diameter * .48f);
            CenterGiftElement(giftQuantity.rectTransform, new Vector2(diameter * .52f, 51));
            foreach (var star in giftStars)
                CenterGiftElement(star.rectTransform, Vector2.one * diameter * .077f);
        }

        static void CenterGiftElement(RectTransform rect, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.sizeDelta = size;
        }

        IEnumerator RevealGift()
        {
            ShowGiftStage();
            Present();
            bool staticReward = home.State.reduceMotion;
            float duration = staticReward ? StaticGiftDuration : GiftDuration;
            for (float elapsed = 0; elapsed < duration; elapsed += MotionDelta)
            {
                DrawGiftReveal(staticReward || home.State.reduceMotion ? GiftDuration : elapsed);
                yield return null;
            }
        }

        void DrawGiftReveal(float elapsed)
        {
            float appear = Mathf.Clamp01(elapsed / .20f);
            float lift = Mathf.SmoothStep(0, 1, (elapsed - .34f) / .65f);
            float blink = Mathf.Sin(Mathf.PI * Mathf.Clamp01((elapsed - .34f) / .32f));
            float burst = Mathf.Clamp01((elapsed - .36f) / 1.92f);
            giftLight.color = new Color(1f, .64f, .13f, appear * (.58f + .36f * blink));
            giftRays.color = new Color(1f, .60f, .12f, appear * (.30f + .66f * (1f - burst) * lift));
            giftRays.rectTransform.localRotation = Quaternion.Euler(0, 0, 13f * burst);
            giftFlash.color = new Color(1f, .96f, .71f, .94f * blink);
            giftFlash.rectTransform.localScale = Vector3.one * (.48f + .40f * lift);

            float chestExit = Mathf.SmoothStep(0, 1, (elapsed - .47f) / .31f);
            float chestAlpha = appear * (1f - chestExit);
            giftChest.color = new Color(1, 1, 1, chestAlpha);
            giftChest.gameObject.SetActive(chestAlpha > 0);
            giftChest.rectTransform.anchoredPosition = Vector2.up * ((-.17f + .15f * appear - .10f * chestExit) * giftDiameter);
            giftChest.rectTransform.localScale = Vector3.one * (.50f + .50f * appear
                + .30f * Mathf.Sin(appear * Mathf.PI) - .28f * chestExit);
            giftChest.rectTransform.localRotation = Quaternion.Euler(0, 0, -9f * (1f - appear));

            float prizeAlpha = Mathf.Clamp01((elapsed - .38f) / .16f);
            Vector2 prizePosition = Vector2.up * ((-.10f + .18f * lift + .07f * Mathf.Sin(lift * Mathf.PI)) * giftDiameter);
            float prizeScale = .38f + .62f * lift + .40f * Mathf.Sin(lift * Mathf.PI);
            giftPrize.gameObject.SetActive(prizeAlpha > 0);
            giftPrize.color = new Color(1, 1, 1, prizeAlpha);
            giftPrize.rectTransform.anchoredPosition = prizePosition;
            giftPrize.rectTransform.localScale = Vector3.one * prizeScale;

            float quantityAlpha = Mathf.SmoothStep(0, 1, (elapsed - .57f) / .36f);
            giftQuantity.gameObject.SetActive(quantityAlpha > 0);
            giftQuantity.color = new Color(.067f, .192f, .31f, quantityAlpha);
            giftQuantity.rectTransform.anchoredPosition = Vector2.down * ((.32f - .04f * quantityAlpha) * giftDiameter);
            giftQuantity.rectTransform.localScale = Vector3.one * (.80f + .20f * quantityAlpha
                + .20f * Mathf.Sin(Mathf.PI * quantityAlpha));

            for (int i = 0; i < giftStars.Length; i++)
            {
                float direction = i * Mathf.PI * 2f / giftStars.Length + .13f;
                float flight = Mathf.Clamp01((burst - .04f * (i % 4)) / .88f);
                float travel = 1f - (1f - flight) * (1f - flight);
                float radius = giftDiameter * (.11f + (.25f + i % 3 * .033f) * travel);
                var star = giftStars[i];
                float linger = i % 4 == 0 ? .65f * lift : 0f;
                star.color = new Color(1f, .88f, .56f, Mathf.Max(linger, Mathf.Min(1f, flight * 9f) * (1f - flight)));
                star.rectTransform.anchoredPosition = radius * new Vector2(Mathf.Cos(direction), Mathf.Sin(direction));
                star.rectTransform.localScale = Vector3.one * (1.04f - .47f * travel);
                star.rectTransform.localRotation = Quaternion.Euler(0, 0, 15f * i + 64f * travel);
            }
        }

        void ShowGiftStage()
        {
            rotor.gameObject.SetActive(false);
            pointer.gameObject.SetActive(false);
            giftPrize.sprite = Icon(result.Kind, result.Amount);
            giftQuantity.text = result.Amount.ToString(CultureInfo.InvariantCulture);
            giftReveal.gameObject.SetActive(true);
        }

        void ShowWheel()
        {
            giftReveal.gameObject.SetActive(false);
            pointer.localScale = Vector3.one;
            pointer.gameObject.SetActive(true);
            rotor.gameObject.SetActive(true);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    sealed class PrizeWheelGiftRays : MaskableGraphic
    {
        const int RayCount = 16;

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            Rect bounds = rectTransform.rect;
            float radius = Mathf.Min(bounds.width, bounds.height) * .49f;
            Color fading = new Color(color.r, color.g, color.b, 0);
            for (int i = 0; i < RayCount; i++)
            {
                float axis = (i + .17f) * Mathf.PI * 2f / RayCount;
                float spread = (.56f + .12f * (i % 3)) * Mathf.PI / RayCount;
                Vector2 left = new Vector2(Mathf.Cos(axis - spread), Mathf.Sin(axis - spread));
                Vector2 right = new Vector2(Mathf.Cos(axis + spread), Mathf.Sin(axis + spread));
                float reach = radius * (i % 2 == 0 ? 1f : .79f);
                int first = vertices.currentVertCount;
                vertices.AddVert(bounds.center, fading, Vector2.zero);
                vertices.AddVert(bounds.center + left * reach * .55f, color, Vector2.zero);
                vertices.AddVert(bounds.center + right * reach * .55f, color, Vector2.zero);
                vertices.AddVert(bounds.center + left * reach, fading, Vector2.zero);
                vertices.AddVert(bounds.center + right * reach, fading, Vector2.zero);
                vertices.AddTriangle(first, first + 1, first + 2);
                vertices.AddTriangle(first + 1, first + 3, first + 4);
                vertices.AddTriangle(first + 1, first + 4, first + 2);
            }
        }
    }
}
