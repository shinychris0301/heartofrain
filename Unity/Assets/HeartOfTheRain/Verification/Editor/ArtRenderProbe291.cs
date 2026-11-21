#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    // Review 291: draw listed textures at on-screen sizes through the GPU (mip selection and filtering as in play),
    // so an import change can be judged on the pixels players see rather than on the imported texture.
    // HOTR_REVIEW291_LIST: file with one asset path per line. HOTR_REVIEW291_OUT: output folder.
    // Optional HOTR_REVIEW291_REIMPORT: file of asset paths reimported first.
    // Optional HOTR_REVIEW291_SIZES: "WxH,WxH" render sizes instead of the default squares (step 5, non-square art).
    public static class ArtRenderProbe291 {
        static readonly int[] Sizes = { 48, 96, 160, 256 };
        public static void Run() {
            string output = Environment.GetEnvironmentVariable("HOTR_REVIEW291_OUT"); if (string.IsNullOrEmpty(output)) output = Path.GetFullPath("../.verification-cache/Review291/ArtRender");
            string list = Environment.GetEnvironmentVariable("HOTR_REVIEW291_LIST");
            string reimport = Environment.GetEnvironmentVariable("HOTR_REVIEW291_REIMPORT");
            if (!string.IsNullOrEmpty(reimport) && File.Exists(reimport)) { foreach (string line in File.ReadAllLines(reimport)) if (line.Trim().Length > 0) AssetImporter.GetAtPath(line.Trim())?.SaveAndReimport(); AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport); }
            Directory.CreateDirectory(output); int written = 0; var log = new System.Text.StringBuilder();
            foreach (string raw in File.ReadAllLines(list)) {
                string path = raw.Trim(); if (path.Length == 0) continue;
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path); if (!texture) { log.AppendLine("MISSING " + path); continue; }
                log.AppendLine(path + " " + texture.width + "x" + texture.height + " " + texture.format + " mips " + texture.mipmapCount + " filter " + texture.filterMode);
                foreach (var dims in Dimensions()) { int size = dims.x, height = dims.y;
                    var rt = RenderTexture.GetTemporary(size, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    var previous = RenderTexture.active; RenderTexture.active = rt; GL.Clear(true, true, new Color(0, 0, 0, 0));
                    Graphics.Blit(texture, rt);
                    var read = new Texture2D(size, height, TextureFormat.RGBA32, false, false); read.ReadPixels(new Rect(0, 0, size, height), 0, 0); read.Apply();
                    RenderTexture.active = previous; RenderTexture.ReleaseTemporary(rt);
                    File.WriteAllBytes(Path.Combine(output, Path.GetFileNameWithoutExtension(path) + "_" + size + ".png"), read.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(read); written++;
                }
            }
            File.WriteAllText(Path.Combine(output, "ArtRender291.txt"), log.ToString());
            Debug.Log("HOTR291 art render images=" + written);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
        static Vector2Int[] Dimensions() {
            string sizes = Environment.GetEnvironmentVariable("HOTR_REVIEW291_SIZES");
            if (string.IsNullOrEmpty(sizes)) return Array.ConvertAll(Sizes, s => new Vector2Int(s, s));
            return Array.ConvertAll(sizes.Split(','), s => { var p = s.Split('x'); return new Vector2Int(int.Parse(p[0]), int.Parse(p[1])); });
        }
    }
}
#endif
