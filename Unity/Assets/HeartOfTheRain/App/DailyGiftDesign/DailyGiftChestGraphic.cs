using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace HeartOfTheRain.App.Profile
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DailyGiftChestGraphic : RawImage
    {
        const int Columns = 6, Rows = 5, Frames = Columns * Rows;
        int frame = -1;
        bool hasAnimation;

        internal void Bind(Sprite fallback)
        {
            raycastTarget = false;
            var atlas = Resources.Load<Texture2D>("HOTR_DailyGift/LaunchChest");
            hasAnimation = atlas;
            if (hasAnimation)
            {
                texture = atlas;
                Sample(0);
            }
            else
            {
                texture = fallback.texture;
                var uv = DataUtility.GetOuterUV(fallback);
                uvRect = Rect.MinMaxRect(uv.x, uv.y, uv.z, uv.w);
                Debug.LogError("Daily Gift chest atlas is missing.", this);
            }
        }

        internal void Sample(float opening)
        {
            if (!hasAnimation) return;
            int next = Mathf.RoundToInt(Mathf.Clamp01(opening) * (Frames - 1));
            if (frame == next) return;
            frame = next;
            int column = frame % Columns, row = Rows - 1 - frame / Columns;
            float insetX = .5f / texture.width, insetY = .5f / texture.height;
            uvRect = new Rect(column / (float)Columns + insetX, row / (float)Rows + insetY,
                1f / Columns - 2 * insetX, 1f / Rows - 2 * insetY);
        }
    }
}
