#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    // Review 291 step 4: encode listed original PNGs with ASTC 4x4 and 6x6 (import quality Normal) in the Editor and
    // measure the decoded result against the original, alpha-weighted as in ArtCompression128Verification.
    // Editor encoder comparison, not an on-device capture. HOTR_REVIEW291_LIST: asset paths. HOTR_REVIEW291_OUT: folder.
    public static class PolicyArtAstc291 {
        [Serializable] sealed class Row { public string path, format; public int width, height; public float psnr, worstBlockError; }
        [Serializable] sealed class Report { public string status = "FAIL", error = ""; public List<Row> rows = new List<Row>(); }
        public static void Run() {
            string output = Environment.GetEnvironmentVariable("HOTR_REVIEW291_OUT"); if (string.IsNullOrEmpty(output)) output = Path.GetFullPath("../.verification-cache/Review291/PolicyArt");
            Directory.CreateDirectory(output); var report = new Report();
            try {
                foreach (string raw in File.ReadAllLines(Environment.GetEnvironmentVariable("HOTR_REVIEW291_LIST"))) {
                    string path = raw.Trim(); if (path.Length == 0) continue;
                    foreach (var format in new[] { TextureFormat.ASTC_4x4, TextureFormat.ASTC_6x6 }) report.rows.Add(Measure(path, format, output));
                }
                report.status = "PASS_POLICY_ART_ASTC291";
            } catch (Exception e) { report.error = e.GetType().Name + ": " + e.Message; }
            File.WriteAllText(Path.Combine(output, "PolicyArtAstc291.json"), JsonUtility.ToJson(report, true), new UTF8Encoding(false));
            Debug.Log("HOTR291 " + report.status + " rows=" + report.rows.Count);
            if (Application.isBatchMode) EditorApplication.Exit(report.status.StartsWith("PASS", StringComparison.Ordinal) ? 0 : 1);
        }
        static Row Measure(string path, TextureFormat format, string output) {
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false); Texture2D encoded = null, decoded = null; RenderTexture target = null;
            try {
                if (!source.LoadImage(File.ReadAllBytes(path))) throw new InvalidOperationException("Unreadable PNG " + path);
                int width = source.width, height = source.height;
                encoded = new Texture2D(width, height, TextureFormat.RGBA32, false); encoded.SetPixels32(source.GetPixels32()); encoded.Apply(false, false);
                EditorUtility.CompressTexture(encoded, format, TextureCompressionQuality.Normal);
                if (encoded.format != format) throw new InvalidOperationException("Encoder returned " + encoded.format + " for " + path);
                target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var previous = RenderTexture.active; Graphics.Blit(encoded, target); RenderTexture.active = target;
                decoded = new Texture2D(width, height, TextureFormat.RGBA32, false); decoded.ReadPixels(new Rect(0, 0, width, height), 0, 0); decoded.Apply(false, false); RenderTexture.active = previous;
                var a = source.GetPixels32(); var b = decoded.GetPixels32(); double sum = 0, weight = 0, worst = 0; const int block = 16;
                for (int y = 0; y < height; y += block) for (int x = 0; x < width; x += block) {
                    double local = 0, localWeight = 0;
                    for (int yy = y; yy < Math.Min(height, y + block); yy++) for (int xx = x; xx < Math.Min(width, x + block); xx++) {
                        var p = a[yy * width + xx]; var q = b[yy * width + xx]; double w = Math.Max(p.a, q.a) / 255.0 + .0001;
                        double e = ((p.r - q.r) * (p.r - q.r) + (p.g - q.g) * (p.g - q.g) + (p.b - q.b) * (p.b - q.b)) * w / 3 + (p.a - q.a) * (p.a - q.a); local += e; localWeight += w;
                    }
                    sum += local; weight += localWeight; if (localWeight > block * block * .25) worst = Math.Max(worst, local / localWeight);
                }
                double mse = weight > 0 ? sum / weight : 0; float psnr = mse <= .0001 ? 99 : (float)(10 * Math.Log10(255.0 * 255.0 / mse));
                File.WriteAllBytes(Path.Combine(output, Path.GetFileNameWithoutExtension(path) + "_" + format + ".png"), decoded.EncodeToPNG());
                return new Row { path = path, format = format.ToString(), width = width, height = height, psnr = psnr, worstBlockError = (float)worst };
            } finally { if (target) RenderTexture.ReleaseTemporary(target); UnityEngine.Object.DestroyImmediate(source); if (encoded) UnityEngine.Object.DestroyImmediate(encoded); if (decoded) UnityEngine.Object.DestroyImmediate(decoded); }
        }
    }
}
#endif
