#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    // Fixed list of large, decorative images. It excludes tiles, controls, text,
    // atlas sheets and gameplay effects so their established clarity is retained.
    public static class ReleaseTexturePolicy284
    {
        [Serializable] sealed class Entry { public string path, guid, before, after; public int width, height; public bool alpha; }
        [Serializable] sealed class Report { public string status = "FAIL", error = ""; public Entry[] entries; }
        static readonly string[] Targets = {
            "App/Profile/Art/DesignKitR1/Banner_Twilight_R3.png|36fb16a8a82b401ea7601a8f47df358c",
            "App/Profile/Art/DesignKitR1/Banner_Village_R3.png|55b8f35884e7476a84ea71db982c8552",
            "App/Profile/Art/DesignKitR1/Banner_Lantern_R3.png|e17278db213440a481872290d18147e6",
            "App/Celebrations/Art/Chapter01_RestoredWell.png|c5014d90c8fd5efd94e149569816b70a",
            "App/Celebrations/Art/Chapter01_Messenger.png|21b3afdafefd536d9ae08ad641a47795",
            "App/Journey/Art/Chapter02_Chamber.png|be8130f504425ad5bfe6c733f95afd37",
            "App/Shop/Art/SP_Treasury.png|ed68ccac3639506e970fc326c59d593d",
            "App/Shop/Art/SP_CoinPouch.png|b466971019c350be9169b51d97ab8553",
            "App/Leaderboard/Art/LB_CrestWell_R2.png|92dd1dcdcd135f3b9a31dfafd16d3f78",
            "App/Leaderboard/Art/LB_CrestCrystal_R2.png|c0ef08f4e1875de4a6c32ece159e9f08",
            "App/Leaderboard/Art/LB_CrestLantern_R2.png|a2fa5c35216b55778c1c37014d99606e",
            "App/Teams/Art/TM_WellRally.png|2942989e23b753738db9843c2436a5c9",
            "M47/Art/Gameplay_Backdrop.png|b6ccdf929e865e099d8f5f24467bdcce"
        };

        public static void Run()
        {
            var report = new Report();
            var rows = new List<Entry>();
            bool apply = Environment.GetEnvironmentVariable("HOTR_REVIEW284_APPLY") == "1";
            try
            {
                foreach (var specification in Targets)
                {
                    var parts = specification.Split('|');
                    var path = "Assets/HeartOfTheRain/" + parts[0];
                    if (AssetDatabase.AssetPathToGUID(path) != parts[1])
                        throw new InvalidOperationException("Decorative art GUID mismatch: " + path);
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (!importer || importer.textureType != TextureImporterType.Sprite ||
                        importer.spriteImportMode != SpriteImportMode.Single)
                        throw new InvalidOperationException("Unexpected decorative art importer: " + path);
                    importer.GetSourceTextureWidthAndHeight(out var width, out var height);
                    if (width < 512 || height < 512)
                        throw new InvalidOperationException("Decorative source is too small: " + path);
                    bool alpha = importer.DoesSourceTextureHaveAlpha();
                    var previous = importer.GetPlatformTextureSettings("Android");
                    var entry = new Entry { path = path, guid = parts[1], width = width, height = height,
                        alpha = alpha, before = previous.format.ToString() };
                    if (apply)
                    {
                        previous.name = "Android";
                        previous.overridden = true;
                        previous.maxTextureSize = Math.Max(previous.maxTextureSize, Mathf.NextPowerOfTwo(Math.Max(width, height)));
                        previous.format = alpha ? TextureImporterFormat.ETC2_RGBA8 : TextureImporterFormat.ETC2_RGB4;
                        previous.textureCompression = TextureImporterCompression.Compressed;
                        previous.compressionQuality = 100;
                        previous.crunchedCompression = false;
                        importer.SetPlatformTextureSettings(previous);
                        importer.SaveAndReimport();
                    }
                    var current = importer.GetPlatformTextureSettings("Android");
                    entry.after = current.format.ToString();
                    if (apply && (!current.overridden || current.format != (alpha ? TextureImporterFormat.ETC2_RGBA8 : TextureImporterFormat.ETC2_RGB4)))
                        throw new InvalidOperationException("Decorative import did not persist: " + path);
                    rows.Add(entry);
                }
                report.status = apply ? "PASS_ANDROID_DECORATIVE_ETC2" : "PASS_ANDROID_DECORATIVE_AUDIT";
            }
            catch (Exception error) { report.error = error.ToString(); }
            report.entries = rows.ToArray();
            var output = Environment.GetEnvironmentVariable("HOTR_REVIEW284_COMPRESSION_OUTPUT");
            if (string.IsNullOrEmpty(output) || !Path.GetFullPath(output).StartsWith("E:\\", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("E: report path required");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.WriteAllText(output, JsonUtility.ToJson(report, true));
            EditorApplication.Exit(report.error.Length == 0 ? 0 : 1);
        }
    }
}
#endif
