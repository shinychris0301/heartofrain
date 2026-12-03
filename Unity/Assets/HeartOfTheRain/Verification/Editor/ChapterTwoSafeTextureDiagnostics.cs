#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        [Serializable] sealed class SafeTextureMeshDiagnostic
        {
            public string name, texture;
            public bool enabled, active, visible, textureAlive;
            public int vertices, sortingOrder;
            public float alphaMin, alphaMax;
        }
        [Serializable] sealed class SafeTextureResourceDiagnostic
        {
            public string path, texture;
            public bool alive;
            public long bytes;
            public float lastUsed, elapsed;
        }
        [Serializable] sealed class SafeTextureSnapshot
        {
            public string stage, status, previewTexture, materialTexture;
            public int frame, turn, textureCount, spriteCount;
            public float clock, age, unscaledTime;
            public long textureBytes, textureBudget;
            public bool visible, opening, previewAlive, materialTextureAlive, busy, paused, textureExternallyRetained;
            public List<string> externalTextures = new List<string>();
            public List<SafeTextureResourceDiagnostic> resources = new List<SafeTextureResourceDiagnostic>();
            public List<SafeTextureMeshDiagnostic> meshes = new List<SafeTextureMeshDiagnostic>();
        }
        [Serializable] sealed class SafeTextureReport
        {
            public string scope = "Read-only actual Unity GameplayScreen Safe renderer/cache state. No texture reloads or cache pressure injected.";
            public int level;
            public List<SafeTextureSnapshot> samples = new List<SafeTextureSnapshot>();
        }
        static SafeTextureReport safeTextureReport;
        static object SafeDiagnosticField(object owner, string name) => owner.GetType().GetField(name,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(owner);

        static void RecordSafeTextureDiagnostic(GameplayScreen game, string stage)
        {
            string folder = Environment.GetEnvironmentVariable("HOTR_SAFE_TEXTURE_DIAGNOSTIC_OUTPUT");
            if (string.IsNullOrEmpty(folder)) return;
            var safe = ArtField<SafeVisual416>(game, "safeVisual");
            var bank = ArtField<M46AtlasBank>(game, "bank");
            if (safe == null) return;
            if (safeTextureReport == null || safeTextureReport.level != game.CurrentLevel)
                safeTextureReport = new SafeTextureReport { level = game.CurrentLevel };
            var material = (Material)SafeDiagnosticField(safe, "material");
            var preview = safe.Preview;
            var texture = preview ? preview.texture : null;
            var sample = new SafeTextureSnapshot
            {
                stage = stage, status = game.Model.Status, frame = Time.frameCount, turn = game.Model.Turn,
                clock = ArtField<float>(game, "clock"), age = float.IsInfinity(safe.OpeningAge) ? -1 : safe.OpeningAge,
                unscaledTime = Time.unscaledTime, textureCount = bank.TextureCount, spriteCount = bank.SpriteCount,
                textureBytes = bank.TextureBytes, textureBudget = bank.TextureBudget,
                visible = safe.Visible, opening = safe.Opening, busy = game.Busy, paused = ArtField<bool>(game, "pause"),
                previewAlive = texture, previewTexture = texture ? texture.name : "<null/destroyed>",
                materialTextureAlive = material && material.mainTexture,
                materialTexture = material && material.mainTexture ? material.mainTexture.name : "<null/destroyed>"
            };
            foreach (Texture2D external in (IEnumerable)SafeDiagnosticField(bank, "externalTextures"))
            {
                sample.externalTextures.Add(external ? external.name : "<null/destroyed>");
                if (external == texture) sample.textureExternallyRetained = true;
            }
            foreach (DictionaryEntry pair in (IDictionary)SafeDiagnosticField(bank, "textures"))
            {
                var resource = (Texture2D)SafeDiagnosticField(pair.Value, "texture");
                float used = (float)SafeDiagnosticField(pair.Value, "used");
                sample.resources.Add(new SafeTextureResourceDiagnostic
                {
                    path = (string)pair.Key, alive = resource, texture = resource ? resource.name : "<null/destroyed>",
                    bytes = (long)SafeDiagnosticField(pair.Value, "bytes"), lastUsed = used, elapsed = Time.unscaledTime - used
                });
            }
            var root = (GameObject)SafeDiagnosticField(safe, "root");
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                var colors = mesh.colors;
                sample.meshes.Add(new SafeTextureMeshDiagnostic
                {
                    name = renderer.name, enabled = renderer.enabled, active = renderer.gameObject.activeInHierarchy,
                    visible = renderer.isVisible, textureAlive = renderer.sharedMaterial && renderer.sharedMaterial.mainTexture,
                    texture = renderer.sharedMaterial && renderer.sharedMaterial.mainTexture ? renderer.sharedMaterial.mainTexture.name : "<null/destroyed>",
                    vertices = mesh.vertexCount, sortingOrder = renderer.sortingOrder,
                    alphaMin = colors.Length == 0 ? -1 : colors.Min(color => color.a),
                    alphaMax = colors.Length == 0 ? -1 : colors.Max(color => color.a)
                });
            }
            safeTextureReport.samples.Add(sample);
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, $"Level{game.CurrentLevel}SafeTexture.json"), JsonUtility.ToJson(safeTextureReport, true) + "\n");
            Debug.Log($"SAFE_TEXTURE_DIAGNOSTIC {stage} turn={sample.turn} clock={sample.clock:F3} age={sample.age:F3} visible={sample.visible} texture={sample.materialTextureAlive} bytes={sample.textureBytes}");
            if (stage == "after_screenshot_readback" && Environment.GetEnvironmentVariable("HOTR_SAFE_TEXTURE_EXPECT_RETAINED") == "1")
            {
                Require(sample.visible && sample.opening && sample.materialTextureAlive && sample.previewAlive &&
                    sample.textureExternallyRetained && sample.resources.Any(resource => resource.path == "HOTR_Safe416/Safe" && resource.alive) &&
                    sample.meshes.Count == 3 && sample.meshes.All(mesh => mesh.active && mesh.visible && mesh.textureAlive && mesh.alphaMin > .99f),
                    "The actual Safe opening must retain its shared texture through cache pressure and paused screenshot readback.");
                Debug.Log("PASS_REFERENCE_SAFE_TEXTURE_RETENTION_AND_OPENING_READBACK");
            }
        }
    }
}
#endif
