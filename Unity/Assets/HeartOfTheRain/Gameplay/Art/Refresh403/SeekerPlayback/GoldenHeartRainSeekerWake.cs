using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace GoldenHeart.Match3
{
    internal sealed class GoldenHeartRainSeekerWake : IDisposable
    {
        private const int Samples = 25;
        private static readonly int Phase = Shader.PropertyToID("_Phase");

        private readonly MeshRenderer renderer;
        private readonly Material material;
        private readonly Mesh mesh;
        private readonly MaterialPropertyBlock properties;
        private readonly Vector3[] vertices;
        private readonly Vector2[] coordinates;
        private readonly Vector2[] flow;

        public GoldenHeartRainSeekerWake(Transform parent)
        {
            Shader shader = Resources.Load<Shader>("GoldenHeart/PowerUps/RainSeekerWake");
            if (!shader || !shader.isSupported)
                return;

            var layer = new GameObject("Rain Seeker wake", typeof(MeshFilter), typeof(MeshRenderer));
            layer.layer = parent.gameObject.layer;
            layer.transform.SetParent(parent, false);
            material = new Material(shader) { name = "Rain Seeker wake" };
            renderer = layer.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.enabled = false;

            vertices = new Vector3[Samples * 2];
            coordinates = new Vector2[vertices.Length];
            flow = new Vector2[vertices.Length];
            var indices = new int[(Samples - 1) * 6];
            for (int row = 0; row < Samples - 1; row++)
            {
                int index = row * 6;
                int corner = row * 2;
                indices[index] = corner;
                indices[index + 1] = corner + 1;
                indices[index + 2] = corner + 2;
                indices[index + 3] = corner + 2;
                indices[index + 4] = corner + 1;
                indices[index + 5] = corner + 3;
            }

            mesh = new Mesh { name = "Rain Seeker wake strip" };
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            mesh.triangles = indices;
            layer.GetComponent<MeshFilter>().sharedMesh = mesh;
            properties = new MaterialPropertyBlock();
        }

        public bool Draw(GoldenHeartRainSeekerFlight path, SpriteRenderer source, Vector3 origin, float phase)
        {
            if (!renderer)
                return false;

            renderer.enabled = path.TryWakeRange(phase, out float start, out float end);
            if (!renderer.enabled)
                return true;

            for (int i = 0; i < Samples; i++)
            {
                float along = i / (float)(Samples - 1);
                RainSeekerWakeSection sample = path.WakeSection(phase, start, end, along);
                Vector3 point = origin + new Vector3(sample.X, sample.Y, 0f);
                Vector3 edge = new Vector3(sample.EdgeX, sample.EdgeY, 0f);
                vertices[2 * i] = point - edge;
                vertices[2 * i + 1] = point + edge;
                coordinates[2 * i] = new Vector2(sample.Age, -1f);
                coordinates[2 * i + 1] = new Vector2(sample.Age, 1f);
                flow[2 * i] = flow[2 * i + 1] = new Vector2(sample.Heat, along);
            }

            mesh.vertices = vertices;
            mesh.uv = coordinates;
            mesh.uv2 = flow;
            mesh.RecalculateBounds();
            renderer.sortingLayerID = source.sortingLayerID;
            renderer.sortingOrder = Mathf.Clamp(source.sortingOrder + 19, short.MinValue, short.MaxValue);
            properties.SetFloat(Phase, phase);
            renderer.SetPropertyBlock(properties);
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
