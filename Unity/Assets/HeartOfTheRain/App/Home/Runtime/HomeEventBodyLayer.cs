using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace HeartOfTheRain.App.Home
{
    // The full icon moves in front of the badge. Its pivot and resting pose
    // belong to the artwork, so the button and stationary panels never move.
    internal sealed class HomeEventBodyLayer : MonoBehaviour
    {
        static readonly int SpriteUv = Shader.PropertyToID("_SpriteUv");
        static readonly int Rotation = Shader.PropertyToID("_Rotation");
        static Shader wheelShader;
        RectTransform icon;
        Image dial;
        Material dialMaterial;
        Vector2 rest, pivotOffset;
        Quaternion restRotation;

        internal Vector2 Size => icon.rect.size;

        internal void Configure(RectTransform icon, RectTransform rotor, Vector2 pivot)
        {
            this.icon = icon;
            pivotOffset = Vector2.Scale(icon.rect.size, new Vector2(pivot.x, 1 - pivot.y) - icon.pivot);
            rest = icon.anchoredPosition;
            restRotation = icon.localRotation;
            if (!rotor) return;
            dial = rotor.GetComponent<Image>();
            if (!dial || !dial.overrideSprite) return;
            if (!wheelShader) wheelShader = Resources.Load<Shader>("HOTR_HomeEventBody");
            if (!wheelShader || !wheelShader.isSupported) return;
            dialMaterial = new Material(wheelShader) { name = "Home Wheel spin" };
            dialMaterial.SetVector(SpriteUv, DataUtility.GetOuterUV(dial.overrideSprite));
            dial.material = dialMaterial;
        }

        internal void Pose(Vector2 offset, float angle, float spin = 0)
        {
            if (!icon) return;
            var rotation = restRotation * Quaternion.Euler(0, 0, -angle);
            Vector2 correction = restRotation * pivotOffset - rotation * pivotOffset;
            icon.anchoredPosition = rest + correction + Vector2.Scale(Size, new Vector2(offset.x, -offset.y));
            icon.localRotation = rotation;
            if (!dialMaterial) return;
            float radians = Mathf.DeltaAngle(0, spin) * Mathf.Deg2Rad;
            var sample = new Vector4(Mathf.Cos(radians), Mathf.Sin(radians), 0, 0);
            dialMaterial.SetVector(Rotation, sample);
            var rendering = dial.materialForRendering;
            if (rendering != dialMaterial) rendering.SetVector(Rotation, sample);
        }

        internal Vector2 AccentPoint(RectTransform accents, Vector2 point)
        {
            Rect bounds = icon.rect;
            var local = new Vector3(Mathf.LerpUnclamped(bounds.xMin, bounds.xMax, point.x),
                Mathf.LerpUnclamped(bounds.yMax, bounds.yMin, point.y));
            return accents.InverseTransformPoint(icon.TransformPoint(local));
        }

        internal void Rest() => Pose(Vector2.zero, 0);

        void OnDisable() => Rest();

        void OnDestroy()
        {
            if (!dialMaterial) return;
            if (Application.isPlaying) Destroy(dialMaterial);
            else DestroyImmediate(dialMaterial);
        }
    }
}
