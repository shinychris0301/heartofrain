#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    // Review 291: the format and size each texture actually imports with for the active build target,
    // so APK size work rests on imported bytes, not on .meta intentions.
    public static class TextureFormatProbe291 {
        [Serializable] sealed class Row { public string path, format, androidFormat, androidCompression; public int width, height, mipmaps, sourceWidth, sourceHeight, androidMax; public bool androidOverridden, npot, readable, sprite; public long bytes; }
        [Serializable] sealed class Report { public string target; public int count; public long totalBytes; public List<Row> rows = new List<Row>(); }
        public static void Run() {
            string output = Environment.GetEnvironmentVariable("HOTR_REVIEW291_OUT"); if (string.IsNullOrEmpty(output)) output = Path.GetFullPath("../Verification/Evidence/Review291");
            var report = new Report { target = EditorUserBuildSettings.activeBuildTarget.ToString() };
            // Optional: force a reimport of listed assets first (one path per line), so edited .meta files take effect before reading.
            string reimport = Environment.GetEnvironmentVariable("HOTR_REVIEW291_REIMPORT");
            if (!string.IsNullOrEmpty(reimport) && File.Exists(reimport)) { foreach (string line in File.ReadAllLines(reimport)) if (line.Trim().Length > 0) AssetImporter.GetAtPath(line.Trim())?.SaveAndReimport(); AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport); }
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/HeartOfTheRain" })) {
                string path = AssetDatabase.GUIDToAssetPath(guid); var importer = AssetImporter.GetAtPath(path) as TextureImporter; if (importer == null) continue;
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path); if (!texture) continue;
                var android = importer.GetPlatformTextureSettings("Android"); int sw, sh; importer.GetSourceTextureWidthAndHeight(out sw, out sh);
                var row = new Row { path = path, format = texture.format.ToString(), width = texture.width, height = texture.height, mipmaps = texture.mipmapCount, sourceWidth = sw, sourceHeight = sh,
                    androidOverridden = android.overridden, androidFormat = android.format.ToString(), androidMax = android.maxTextureSize, androidCompression = android.textureCompression.ToString(),
                    npot = (sw & (sw - 1)) != 0 || (sh & (sh - 1)) != 0, readable = importer.isReadable, sprite = importer.textureType == TextureImporterType.Sprite };
                try { row.bytes = (long)UnityEngine.Experimental.Rendering.GraphicsFormatUtility.ComputeMipmapSize(texture.width, texture.height, texture.graphicsFormat); long total = 0; int w = texture.width, h = texture.height; for (int m = 0; m < texture.mipmapCount; m++) { total += (long)UnityEngine.Experimental.Rendering.GraphicsFormatUtility.ComputeMipmapSize(Math.Max(1, w), Math.Max(1, h), texture.graphicsFormat); w /= 2; h /= 2; } row.bytes = total; } catch (Exception) { row.bytes = -1; }
                report.rows.Add(row);
            }
            report.rows = report.rows.OrderByDescending(r => r.bytes).ToList(); report.count = report.rows.Count; report.totalBytes = report.rows.Sum(r => Math.Max(0, r.bytes));
            Directory.CreateDirectory(output); File.WriteAllText(Path.Combine(output, "TextureFormats291.json"), JsonUtility.ToJson(report, true));
            Debug.Log("HOTR291 target=" + report.target + " textures=" + report.count + " bytes=" + report.totalBytes);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
    }
}
#endif
