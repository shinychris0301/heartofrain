using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.App.Profile
{
    public sealed partial class PrizeWheelPage
    {
        const float StaticGiftDuration = 1.45f;
        RewardChestReveal giftReveal;

        void BuildGiftReveal()
        {
            giftReveal = new RewardChestReveal(wheel, shared, assets.home.boldFont, "Prize Wheel gift reveal");
        }

        void LayoutGiftReveal(float diameter) => giftReveal.Layout(diameter);

        IEnumerator RevealGift()
        {
            rotor.gameObject.SetActive(false);
            pointer.gameObject.SetActive(false);
            giftReveal.SetReward(Icon(result.Kind, result.Amount), result.Amount);
            giftReveal.Show();
            Present();
            bool staticReward = home.State.reduceMotion;
            float duration = staticReward ? StaticGiftDuration : RewardChestReveal.Duration;
            for (float elapsed = 0; elapsed < duration; elapsed += MotionDelta)
            {
                giftReveal.Sample(staticReward || home.State.reduceMotion ? RewardChestReveal.Duration : elapsed);
                yield return null;
            }
        }

        void ShowWheel()
        {
            giftReveal.Hide();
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
