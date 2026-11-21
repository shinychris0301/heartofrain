#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using HeartOfTheRain.App.Profile;

namespace HeartOfTheRain.Verification {
    // Review 291: the source sprite rectangles and the presentation rectangles ProfileAssets derives from them,
    // for the active build target, so a size change on the Profile page can be traced to numbers.
    public static class ProfileRectProbe291 {
        [Serializable] sealed class Row { public string id, texture, format; public int texWidth, texHeight; public Rect rect, textureRect, presentationRect; public Vector2 textureRectOffset, pivot; public Bounds bounds; public bool packed; }
        [Serializable] sealed class Report { public string target, asset; public List<Row> rows = new List<Row>(); }
        public static void Run() {
            string output = Environment.GetEnvironmentVariable("HOTR_REVIEW291_OUT"); if (string.IsNullOrEmpty(output)) output = Path.GetFullPath("../Verification/Evidence/Review291");
            string reimport = Environment.GetEnvironmentVariable("HOTR_REVIEW291_REIMPORT");
            if (!string.IsNullOrEmpty(reimport) && File.Exists(reimport)) { foreach (string line in File.ReadAllLines(reimport)) if (line.Trim().Length > 0) AssetImporter.GetAtPath(line.Trim())?.SaveAndReimport(); AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport); }
            var report = new Report { target = EditorUserBuildSettings.activeBuildTarget.ToString() };
            foreach (string guid in AssetDatabase.FindAssets("t:ProfileAssets")) {
                string path = AssetDatabase.GUIDToAssetPath(guid); var assets = AssetDatabase.LoadAssetAtPath<ProfileAssets>(path); if (!assets || assets.sprites == null) continue;
                report.asset = path;
                foreach (var entry in assets.sprites) {
                    if (entry == null || !entry.sprite) continue; var s = entry.sprite;
                    var row = new Row { id = entry.id, texture = AssetDatabase.GetAssetPath(s.texture), format = s.texture.format.ToString(), texWidth = s.texture.width, texHeight = s.texture.height, rect = s.rect, pivot = s.pivot, bounds = s.bounds, packed = s.packed };
                    try { row.textureRect = s.textureRect; row.textureRectOffset = s.textureRectOffset; } catch (Exception e) { Debug.Log("HOTR291 textureRect " + entry.id + ": " + e.Message); }
                    try { var p = assets.Find(entry.id); row.presentationRect = p ? p.rect : new Rect(); } catch (Exception e) { Debug.Log("HOTR291 Find " + entry.id + ": " + e.Message); }
                    report.rows.Add(row);
                }
            }
            Directory.CreateDirectory(output); File.WriteAllText(Path.Combine(output, "ProfileRects291.json"), JsonUtility.ToJson(report, true));
            Debug.Log("HOTR291 profile rects target=" + report.target + " rows=" + report.rows.Count);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
    }
}
#endif
