using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.App.Celebrations
{
    public static class VictoryPortraitMotion
    {
        public const float EntranceSeconds = 2.5f;

        internal static Vector2 SettledSize(Texture texture, Vector2 safeSize, Vector2 pivot)
        {
            float aspect = texture.width / (float)texture.height;
            // Reserve the bottom band for the victory title on shorter portrait screens.
            float heightLimit = Mathf.Min(.84f, .35f / Mathf.Max(pivot.y, .01f));
            float width = .8f * Mathf.Min(safeSize.x * .86f, safeSize.y * heightLimit * aspect);
            return new Vector2(width, width / aspect);
        }

        public static void Apply(RawImage image, Vector2 safeSize, Vector2 pivot, float seconds, float opacity)
        {
            float travel = Mathf.SmoothStep(0f, 1f, seconds / EntranceSeconds);
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = pivot;
            rect.anchoredPosition = new Vector2(Mathf.Lerp(.30f, .50f, travel) * safeSize.x, -.50f * safeSize.y);
            rect.sizeDelta = SettledSize(image.texture, safeSize, pivot) * Mathf.Lerp(.52f / .86f, 1f, travel);
            image.color = new Color(1f, 1f, 1f, opacity);
        }
    }

    // A vertex gradient erases the cropped dress edge while preserving the original PNG pixels.
    public sealed class DariyaFeatheredPoseImage : RawImage
    {
        public const float FeatherFraction = .09f;
        const int FeatherSegments = 6;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!texture) return;
            var rect = GetPixelAdjustedRect();
            var uv = uvRect;
            Color32 tint = color;
            byte opacity = tint.a;
            for (int row = 0; row <= FeatherSegments + 1; row++)
            {
                float fade = Mathf.Clamp01(row / (float)FeatherSegments);
                float height = row <= FeatherSegments ? fade * FeatherFraction : 1f;
                float y = Mathf.Lerp(rect.yMin, rect.yMax, height);
                float v = Mathf.Lerp(uv.yMin, uv.yMax, height);
                tint.a = (byte)Mathf.RoundToInt(opacity * Mathf.SmoothStep(0f, 1f, fade));
                mesh.AddVert(new Vector3(rect.xMin, y), tint, new Vector2(uv.xMin, v));
                mesh.AddVert(new Vector3(rect.xMax, y), tint, new Vector2(uv.xMax, v));
                if (row == 0) continue;
                int first = (row - 1) * 2;
                mesh.AddTriangle(first, first + 2, first + 3);
                mesh.AddTriangle(first + 3, first + 1, first);
            }
        }
    }
}
