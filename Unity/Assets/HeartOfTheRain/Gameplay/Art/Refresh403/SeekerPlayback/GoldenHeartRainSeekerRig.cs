using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace GoldenHeart.Match3
{
    internal sealed class GoldenHeartRainSeekerRig : IDisposable
    {
        private static readonly int MainTex = Shader.PropertyToID("_MainTex");
        private static readonly int AlphaTex = Shader.PropertyToID("_AlphaTex");
        private static readonly int SplitAlpha = Shader.PropertyToID("_SplitAlpha");
        private static readonly int Tint = Shader.PropertyToID("_Tint");

        private readonly MeshRenderer renderer;
        private readonly Material material;
        private readonly Mesh mesh;
        private readonly MaterialPropertyBlock properties;
        private readonly Sprite art;
        private readonly RainSeekerArtVertex[] artVertices;
        private readonly Vector3[] positions;
        private readonly Color32[] colors;
        private readonly Vector2 artUnits, pivot;

        public GoldenHeartRainSeekerRig(Transform parent, Sprite sprite, bool golden = false)
        {
            Shader shader = Resources.Load<Shader>("GoldenHeart/PowerUps/RainSeekerRig");
            if (!sprite || !shader || !shader.isSupported || (sprite.packed &&
                (sprite.packingMode != SpritePackingMode.Rectangle || sprite.packingRotation != SpritePackingRotation.None)))
                return;

            Rect textureRect = sprite.textureRect;
            if (textureRect.size != sprite.rect.size)
                return;

            art = sprite;
            artUnits = sprite.rect.size / (sprite.pixelsPerUnit * GoldenHeartRainSeekerArtMesh.ArtSize);
            pivot = sprite.pivot / sprite.pixelsPerUnit;
            var layer = new GameObject("Rain Seeker wings", typeof(MeshFilter), typeof(MeshRenderer));
            layer.layer = parent.gameObject.layer;
            layer.transform.SetParent(parent, false);
            material = new Material(shader) { name = "Rain Seeker flight art" };
            renderer = layer.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.enabled = false;

            artVertices = golden ? GoldenHeartRainSeekerArtMesh.GoldenVertices : GoldenHeartRainSeekerArtMesh.Vertices;
            positions = new Vector3[artVertices.Length];
            colors = new Color32[artVertices.Length];
            var uv = new Vector2[artVertices.Length];
            Texture2D texture = sprite.texture;
            for (int i = 0; i < artVertices.Length; i++)
            {
                float x = artVertices[i].X / GoldenHeartRainSeekerArtMesh.ArtSize;
                float y = 1f - artVertices[i].Y / GoldenHeartRainSeekerArtMesh.ArtSize;
                uv[i] = new Vector2((textureRect.x + x * textureRect.width) / texture.width,
                    (textureRect.y + y * textureRect.height) / texture.height);
            }

            mesh = new Mesh { name = "Rain Seeker articulated sprite" };
            mesh.MarkDynamic();
            mesh.vertices = positions;
            mesh.uv = uv;
            mesh.triangles = golden ? GoldenHeartRainSeekerArtMesh.GoldenTriangles : GoldenHeartRainSeekerArtMesh.Triangles;
            layer.GetComponent<MeshFilter>().sharedMesh = mesh;
            properties = new MaterialPropertyBlock();
            properties.SetTexture(MainTex, texture);
            Texture2D alpha = sprite.associatedAlphaSplitTexture;
            if (alpha)
                properties.SetTexture(AlphaTex, alpha);
            properties.SetFloat(SplitAlpha, alpha ? 1f : 0f);
        }

        public bool Draw(SpriteRenderer source, Vector3 center, Vector3 scale, float angle, Color tint,
            RainSeekerPose pose, float phase, float fold = 0f)
        {
            if (!renderer || source.sprite != art)
                return false;

            renderer.enabled = tint.a > .001f;
            if (!renderer.enabled)
                return true;

            RainSeekerWingStroke left = GoldenHeartRainSeekerFlight.WingAt(phase, pose.Bank, -1, fold);
            RainSeekerWingStroke right = GoldenHeartRainSeekerFlight.WingAt(phase, pose.Bank, 1, fold);
            RainSeekerWingStroke leftEcho = GoldenHeartRainSeekerFlight.WingAt(phase - .023f, pose.Bank, -1, fold);
            RainSeekerWingStroke rightEcho = GoldenHeartRainSeekerFlight.WingAt(phase - .023f, pose.Bank, 1, fold);
            for (int i = 0; i < artVertices.Length; i++)
            {
                RainSeekerArtVertex vertex = artVertices[i];
                float x = vertex.X;
                float y = vertex.Y;
                RainSeekerWingStroke wing = vertex.Side < 0 ? left : right;
                if (vertex.Side != 0)
                {
                    RainSeekerWingStroke stroke = vertex.Echo
                        ? (vertex.Side < 0 ? leftEcho : rightEcho) : wing;
                    vertex.Project(stroke, out x, out y);
                }

                float px = x * artUnits.x - pivot.x;
                float py = (GoldenHeartRainSeekerArtMesh.ArtSize - y) * artUnits.y - pivot.y;
                positions[i] = new Vector3(source.flipX ? -px : px, source.flipY ? -py : py, 0f);
                colors[i] = vertex.Echo ? new Color32(255, 0, 0, (byte)(255f * wing.Blur)) : new Color32(0, 0, 0, 255);
            }
            mesh.vertices = positions;
            mesh.colors32 = colors;
            mesh.RecalculateBounds();

            Transform layer = renderer.transform;
            layer.localPosition = center;
            layer.localRotation = Quaternion.Euler(0f, 0f, angle);
            layer.localScale = scale;
            renderer.sortingLayerID = source.sortingLayerID;
            renderer.sortingOrder = Mathf.Clamp(source.sortingOrder + 22, short.MinValue, short.MaxValue);
            properties.SetColor(Tint, tint);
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
