using System;
using System.Collections.Generic;
using GoldenHeart.Match3;
using HeartOfTheRain.M46;
using UnityEngine;
using UnityEngine.Rendering;

namespace HeartOfTheRain.M47
{
    // Binds the supplied procedural shaders to visual samples from the live board.
    sealed class GameplayApprovedPowerRenderer : IDisposable
    {
        static readonly int RocketTime = Shader.PropertyToID("_RocketTime");
        static readonly int Throttle = Shader.PropertyToID("_Throttle");
        static readonly int Wake = Shader.PropertyToID("_Wake");
        static readonly int NozzleDepth = Shader.PropertyToID("_NozzleDepth");
        static readonly int TrailLength = Shader.PropertyToID("_TrailLength");
        static readonly int Seed = Shader.PropertyToID("_Seed");
        static readonly int BlastAge = Shader.PropertyToID("_BlastAge");
        static readonly int BlastWidth = Shader.PropertyToID("_BlastWidth");
        static readonly int WidthScale = Shader.PropertyToID("_WidthScale");
        static readonly int Phase = Shader.PropertyToID("_Phase");
        readonly Transform root;
        readonly Material rocket, blast, rainbow;
        readonly Mesh strip, square;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly List<MeshRenderer> rocketPool = new List<MeshRenderer>();
        readonly List<MeshRenderer> blastPool = new List<MeshRenderer>();
        readonly BeamBatch wide, narrow;
        int rocketCount, blastCount;

        public GameplayApprovedPowerRenderer(Transform root)
        {
            this.root = root;
            rocket = Load("SunRocketExhaust");
            blast = Load("StarDynamiteBlast");
            rainbow = Load("RainbowSwirlBeam");
            if (rocket) strip = Quad("Sun Rocket strip", 0);
            if (blast) square = Quad("Star Dynamite quad", -.5f);
            if (rainbow)
            {
                wide = new BeamBatch(root, rainbow, 1);
                narrow = new BeamBatch(root, rainbow, .59f);
            }
        }

        public ApprovedPowerShader Supported =>
            (rocket ? ApprovedPowerShader.Rocket : 0) |
            (blast ? ApprovedPowerShader.Dynamite : 0) |
            (rainbow ? ApprovedPowerShader.Rainbow : 0);

        static Material Load(string resource)
        {
            var shader = Resources.Load<Shader>("GoldenHeart/PowerUps/" + resource);
            return shader && shader.isSupported ? new Material(shader) : null;
        }

        static Mesh Quad(string name, float x)
        {
            var mesh = new Mesh { name = name };
            mesh.vertices = new[] { new Vector3(x, -.5f), new Vector3(x, .5f),
                new Vector3(x + 1, .5f), new Vector3(x + 1, -.5f) };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            return mesh;
        }

        static MeshRenderer Create(Transform root, Material material, Mesh mesh, string name)
        {
            var node = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            node.layer = root.gameObject.layer;
            node.transform.SetParent(root, false);
            node.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.enabled = false;
            return renderer;
        }

        public void Begin()
        {
            rocketCount = blastCount = 0;
            wide?.Begin();
            narrow?.Begin();
        }

        public void Draw(DrawSprite draw, Vector3 position)
        {
            switch (draw.key)
            {
                case "rocketFlare":
                case "rocketWake":
                    if (rocketCount == rocketPool.Count)
                        rocketPool.Add(Create(root, rocket, strip, "Sun Rocket exhaust"));
                    bool wake = draw.key == "rocketWake";
                    block.Clear();
                    block.SetFloat(RocketTime, draw.age);
                    block.SetFloat(Throttle, draw.alpha);
                    block.SetFloat(Wake, wake ? 1f : 0f);
                    block.SetFloat(TrailLength, draw.sx);
                    block.SetFloat(NozzleDepth, .232f);
                    block.SetFloat(Seed, draw.atlas);
                    Show(rocketPool[rocketCount++], draw, position, block);
                    break;
                case "dynamite":
                    if (blastCount == blastPool.Count)
                        blastPool.Add(Create(root, blast, square, "Star Dynamite blast"));
                    block.Clear();
                    block.SetFloat(BlastAge, draw.age);
                    block.SetFloat(BlastWidth, GoldenHeartDynamiteAnimation.BlastWidth);
                    block.SetFloat(Seed, 10 + .71f * draw.x + 1.32f * draw.y);
                    Show(blastPool[blastCount++], draw, position, block);
                    break;
                case "rainbow":
                    (draw.atlas == 0 ? wide : narrow).Add(draw, position);
                    break;
            }
        }

        static void Show(MeshRenderer renderer, DrawSprite draw, Vector3 position, MaterialPropertyBlock properties)
        {
            var node = renderer.transform;
            node.SetLocalPositionAndRotation(position, Quaternion.Euler(0, 0, draw.angle));
            node.localScale = new Vector3(draw.sx, draw.sy, 1);
            renderer.sortingOrder = draw.order;
            renderer.SetPropertyBlock(properties);
            renderer.enabled = true;
        }

        public void End()
        {
            for (int i = rocketCount; i < rocketPool.Count; i++) rocketPool[i].enabled = false;
            for (int i = blastCount; i < blastPool.Count; i++) blastPool[i].enabled = false;
            wide?.End();
            narrow?.End();
        }

        public void Dispose()
        {
            foreach (var renderer in rocketPool) if (renderer) UnityEngine.Object.Destroy(renderer.gameObject);
            foreach (var renderer in blastPool) if (renderer) UnityEngine.Object.Destroy(renderer.gameObject);
            wide?.Dispose();
            narrow?.Dispose();
            if (rocket) UnityEngine.Object.Destroy(rocket);
            if (blast) UnityEngine.Object.Destroy(blast);
            if (rainbow) UnityEngine.Object.Destroy(rainbow);
            if (strip) UnityEngine.Object.Destroy(strip);
            if (square) UnityEngine.Object.Destroy(square);
        }

        sealed class BeamBatch : IDisposable
        {
            readonly float halfWidth;
            readonly Mesh mesh;
            readonly MeshRenderer renderer;
            readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector2> coordinates = new List<Vector2>();
            readonly List<Vector4> timing = new List<Vector4>();
            readonly List<Color> colors = new List<Color>();
            readonly List<int> indices = new List<int>();
            float phase;

            public BeamBatch(Transform root, Material material, float width)
            {
                halfWidth = .330f * width;
                mesh = new Mesh { name = "Rainbow Swirl ribbons" };
                mesh.MarkDynamic();
                renderer = Create(root, material, mesh, "Rainbow Swirl beams");
                renderer.sortingOrder = 16;
                properties.SetFloat(WidthScale, width);
            }

            public void Begin()
            {
                vertices.Clear();
                coordinates.Clear();
                timing.Clear();
                colors.Clear();
                indices.Clear();
            }

            public void Add(DrawSprite draw, Vector3 origin)
            {
                if (vertices.Count == 0) phase = draw.shaderPhase;
                float radians = draw.angle * Mathf.Deg2Rad;
                var direction = new Vector3(Mathf.Cos(radians), Mathf.Sin(radians), 0);
                var side = new Vector3(-direction.y, direction.x, 0) * halfWidth;
                float start = Mathf.Min(.24f, draw.sx * .32f);
                float end = draw.sx + .27f;
                int index = vertices.Count;
                vertices.Add(origin + direction * start - side);
                vertices.Add(origin + direction * start + side);
                vertices.Add(origin + direction * end - side);
                vertices.Add(origin + direction * end + side);
                coordinates.Add(new Vector2(start, -halfWidth));
                coordinates.Add(new Vector2(start, halfWidth));
                coordinates.Add(new Vector2(end, -halfWidth));
                coordinates.Add(new Vector2(end, halfWidth));
                // Rebase the same launch and arrival ages around the board
                // sample so the shader's grain and lateral drift can advance.
                var schedule = new Vector4(draw.sx, phase - draw.age, phase + (draw.sy - draw.age),
                    draw.x * 2.4f + draw.y * 1.7f + draw.angle);
                var tint = new Color(draw.red, draw.green, draw.blue);
                for (int i = 0; i < 4; i++)
                {
                    timing.Add(schedule);
                    colors.Add(tint);
                }
                indices.Add(index);
                indices.Add(index + 1);
                indices.Add(index + 2);
                indices.Add(index + 2);
                indices.Add(index + 1);
                indices.Add(index + 3);
            }

            public void End()
            {
                renderer.enabled = vertices.Count > 0;
                if (!renderer.enabled) return;
                properties.SetFloat(Phase, phase);
                renderer.SetPropertyBlock(properties);
                mesh.Clear();
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, coordinates);
                mesh.SetUVs(1, timing);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices, 0);
            }

            public void Dispose()
            {
                if (renderer) UnityEngine.Object.Destroy(renderer.gameObject);
                if (mesh) UnityEngine.Object.Destroy(mesh);
            }
        }
    }
}
