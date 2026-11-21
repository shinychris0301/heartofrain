#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.App.UIClarity
{
    // Owner-approved Android GPU compression (review 291 step 4) for listed art in folders whose import policies
    // otherwise force uncompressed textures: Home and PreLevel. Both policies call Apply after
    // resetting platform overrides. A listed texture gets exactly its registered Android format at the policy's own
    // maximum size, so nothing is downscaled; every other texture and every other platform keeps the policy import.
    public static class AndroidArtCompression
    {
        [Serializable] sealed class Entry { public string path, androidFormat; }
        [Serializable] sealed class Registry { public string revision; public Entry[] entries; }
        public const string RegistryPath = "Assets/HeartOfTheRain/App/UIClarity/Editor/AndroidArtCompression.json";
        static readonly string[] Folders = { "Assets/HeartOfTheRain/App/Home/Art/", "Assets/HeartOfTheRain/App/PreLevel/Art/" };
        static Dictionary<string, TextureImporterFormat> cache; static DateTime stamp;

        static Dictionary<string, TextureImporterFormat> Load()
        {
            DateTime time = File.Exists(RegistryPath) ? File.GetLastWriteTimeUtc(RegistryPath) : DateTime.MinValue;
            if (cache != null && time == stamp) return cache;
            var map = new Dictionary<string, TextureImporterFormat>(StringComparer.Ordinal);
            if (time != DateTime.MinValue)
            {
                var registry = JsonUtility.FromJson<Registry>(File.ReadAllText(RegistryPath));
                foreach (var entry in registry?.entries ?? new Entry[0])
                {
                    if (entry.androidFormat == null || !entry.androidFormat.StartsWith("ASTC_", StringComparison.Ordinal)) throw new InvalidOperationException("Android art compression accepts ASTC formats only: " + entry.path);
                    if (Array.FindIndex(Folders, f => entry.path.StartsWith(f, StringComparison.Ordinal)) < 0) throw new InvalidOperationException("Android art compression is limited to the Home and PreLevel art folders: " + entry.path);
                    map[entry.path] = (TextureImporterFormat)Enum.Parse(typeof(TextureImporterFormat), entry.androidFormat);
                }
            }
            cache = map; stamp = time; return map;
        }

        public static bool Apply(TextureImporter importer, string assetPath)
        {
            if (!Load().TryGetValue(assetPath, out var format)) return false;
            var android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true; android.maxTextureSize = importer.maxTextureSize; android.format = format;
            android.textureCompression = TextureImporterCompression.Compressed; android.compressionQuality = 50;
            android.crunchedCompression = false; android.allowsAlphaSplitting = false;
            importer.SetPlatformTextureSettings(android);
            return true;
        }

        // Every listed texture must exist, keep mipmaps off, carry exactly its registered Android format without
        // a downscale, and (with Android active) actually import in that format.
        public static List<string> Validate(StringBuilder log)
        {
            var problems = new List<string>();
            foreach (var pair in Load())
            {
                var importer = AssetImporter.GetAtPath(pair.Key) as TextureImporter;
                if (importer == null) { problems.Add("Missing texture " + pair.Key); continue; }
                var android = importer.GetPlatformTextureSettings("Android");
                importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                if (!android.overridden || android.format != pair.Value || android.textureCompression != TextureImporterCompression.Compressed || android.crunchedCompression || android.allowsAlphaSplitting)
                    problems.Add(pair.Key + " Android import does not match the registered " + pair.Value);
                if (android.maxTextureSize < Math.Max(width, height)) problems.Add(pair.Key + " Android maximum size " + android.maxTextureSize + " would downscale " + width + "x" + height);
                if (importer.mipmapEnabled) problems.Add(pair.Key + " has mipmaps; the folder policy keeps them off");
                if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
                {
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(pair.Key);
                    if (texture == null || texture.format.ToString().Replace("RGB_", "") != pair.Value.ToString().Replace("RGB_", ""))
                        problems.Add(pair.Key + " imported as " + (texture ? texture.format.ToString() : "nothing") + ", expected " + pair.Value);
                }
                log?.AppendLine(pair.Key + " " + pair.Value + " " + width + "x" + height + " max " + android.maxTextureSize);
            }
            return problems;
        }
    }
}
#endif
