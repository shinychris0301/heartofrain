using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace GoldenHeart.Match3
{
    internal sealed class GoldenHeartRainSeekerImpact : IDisposable
    {
        private static readonly int Age = Shader.PropertyToID("_Age");
        private static readonly int HitTint = Shader.PropertyToID("_HitTint");
        private static readonly int Arrival = Shader.PropertyToID("_Arrival");

        private readonly MeshRenderer renderer;
        private readonly Material material;
        private readonly Mesh mesh;
        private readonly MaterialPropertyBlock properties;

        public GoldenHeartRainSeekerImpact(Transform parent)
        {
            Shader shader = Resources.Load<Shader>("GoldenHeart/PowerUps/RainSeekerImpact");
            if (!shader || !shader.isSupported)
                return;

            mesh = new Mesh { name = "Rain Seeker contact quad" };
            mesh.vertices = new[]
            {
                new Vector3(-.5f, -.5f), new Vector3(-.5f, .5f),
                new Vector3(.5f, .5f), new Vector3(.5f, -.5f)
            };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };

            var layer = new GameObject("Rain Seeker contact", typeof(MeshFilter), typeof(MeshRenderer));
            layer.layer = parent.gameObject.layer;
            layer.transform.SetParent(parent, false);
            layer.transform.localScale = Vector3.one * 2.66f;
            layer.GetComponent<MeshFilter>().sharedMesh = mesh;

            material = new Material(shader) { name = "Rain Seeker contact" };
            renderer = layer.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.enabled = false;
            properties = new MaterialPropertyBlock();
        }

        public bool Draw(SpriteRenderer source, Vector3 center, float age, Color tint, Vector2 incoming)
        {
            if (!renderer)
                return false;

            renderer.enabled = age >= 0f && age < 1f;
            if (renderer.enabled)
            {
                renderer.transform.localPosition = center;
                renderer.sortingLayerID = source.sortingLayerID;
                renderer.sortingOrder = Mathf.Clamp(source.sortingOrder + 24, short.MinValue, short.MaxValue);
                properties.SetFloat(Age, age);
                properties.SetColor(HitTint, tint);
                properties.SetVector(Arrival, new Vector4(incoming.x, incoming.y, 0f, 0f));
                renderer.SetPropertyBlock(properties);
            }
            return true;
        }

        public void Hide()
        {
            if (renderer)
                renderer.enabled = false;
        }

        public void Dispose()
        {
            if (renderer)
                UnityEngine.Object.Destroy(renderer.gameObject);
            if (mesh)
                UnityEngine.Object.Destroy(mesh);
            if (material)
                UnityEngine.Object.Destroy(material);
        }
    }
}
