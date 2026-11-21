#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    // Review 291 experiment: does Unity compress a non-multiple-of-4 sprite with mipmaps on Android once it is
    // padded to a multiple of 4? Temporary assets only; everything created here is deleted at the end.
    public static class TexturePadProbe291 {
        const string Folder = "Assets/HeartOfTheRain/Verification/Temp291";
        static string Case(string name, int size, bool mips, TextureImporterFormat format, TextureImporterNPOTScale npot = TextureImporterNPOTScale.None, int maxSize = 2048) {
            var pixels = new Color32[size * size]; for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32((byte)(i % 251), (byte)(i % 241), (byte)(i % 239), (byte)(i % 7 == 0 ? 0 : 255));
            var source = new Texture2D(size, size, TextureFormat.RGBA32, false); source.SetPixels32(pixels); source.Apply();
            string path = Folder + "/" + name + ".png"; File.WriteAllBytes(path, source.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(source);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path); importer.textureType = TextureImporterType.Sprite; importer.mipmapEnabled = mips; importer.npotScale = npot;
            var android = importer.GetPlatformTextureSettings("Android"); android.overridden = true; android.format = format; android.maxTextureSize = maxSize; android.textureCompression = TextureImporterCompression.Compressed; importer.SetPlatformTextureSettings(android);
            importer.SaveAndReimport();
            var imported = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            return name + ": " + size + "x" + size + " npot=" + npot + " max=" + maxSize + " mips=" + mips + " asked=" + format + " -> imported " + imported.format + " " + imported.width + "x" + imported.height + " mipmapCount=" + imported.mipmapCount;
        }
        public static void Run() {
            string output = Environment.GetEnvironmentVariable("HOTR_REVIEW291_OUT"); if (string.IsNullOrEmpty(output)) output = Path.GetFullPath("../Verification/Evidence/Review291");
            var lines = new System.Collections.Generic.List<string> { "target=" + EditorUserBuildSettings.activeBuildTarget };
            try {
                Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
                lines.Add(Case("npot1254_mips_astc4", 1254, true, TextureImporterFormat.ASTC_4x4));
                lines.Add(Case("npot1254_nomips_astc4", 1254, false, TextureImporterFormat.ASTC_4x4));
                lines.Add(Case("pad1256_mips_astc4", 1256, true, TextureImporterFormat.ASTC_4x4));
                lines.Add(Case("pad1256_mips_astc6", 1256, true, TextureImporterFormat.ASTC_6x6));
                lines.Add(Case("npot1254_mips_etc2", 1254, true, TextureImporterFormat.ETC2_RGBA8));
                lines.Add(Case("pad1256_mips_etc2", 1256, true, TextureImporterFormat.ETC2_RGBA8));
                lines.Add(Case("npot1254_nomips_etc2", 1254, false, TextureImporterFormat.ETC2_RGBA8));
                lines.Add(Case("pot_nearest_mips_astc6", 1254, true, TextureImporterFormat.ASTC_6x6, TextureImporterNPOTScale.ToNearest));
                lines.Add(Case("pot_larger_mips_astc6", 1254, true, TextureImporterFormat.ASTC_6x6, TextureImporterNPOTScale.ToLarger));
                lines.Add(Case("pot_nearest_max1024_mips_astc4", 1254, true, TextureImporterFormat.ASTC_4x4, TextureImporterNPOTScale.ToNearest, 1024));
                lines.Add(Case("npot_max1024_mips_astc6", 1254, true, TextureImporterFormat.ASTC_6x6, TextureImporterNPOTScale.None, 1024));
                lines.Add(Case("pot2048_source_mips_astc6", 2048, true, TextureImporterFormat.ASTC_6x6));
            } catch (Exception error) { lines.Add("ERROR " + error); }
            finally { AssetDatabase.DeleteAsset(Folder); AssetDatabase.Refresh(); }
            Directory.CreateDirectory(output); File.WriteAllLines(Path.Combine(output, "TexturePadProbe291.txt"), lines);
            foreach (var l in lines) Debug.Log("HOTR291PAD " + l);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
    }
}
#endif
