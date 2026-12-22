using System;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

namespace GoldenHeart.Match3.Editor
{
    internal sealed class GoldenHeartTileTexturePostprocessor : AssetPostprocessor
    {
        private const string Root = "Assets/HeartOfTheRain/Gameplay/Art/Refresh403/";
        private const string ResourcesFolder = Root + "Resources/HOTR_GameplayRefresh403/";
        private const string SpriteFolder = ResourcesFolder + "Tiles/";
        private const string EffectsFolder = ResourcesFolder + "Effects/";
        private const string MipFolder = Root + "Editor/TileMipmaps/";
        private const string GradePath = MipFolder + "TileColorGrades.bytes";
        private const int BaseSize = 512;
        private const int LevelCount = 10;
        private const int DigestSize = 32;
        private const int BytesPerPixel = 4;
        private const int PayloadSize = DigestSize + BytesPerPixel * (BaseSize * BaseSize - 1) / 3;
        private const float MipBias = -.5f;
        private const int GradeHeaderSize = 4;
        private const int GradeSize = 33;
        private const int GradeStride = GradeSize * GradeSize * GradeSize * 3;

        public override uint GetVersion() => 3;

        private int GradeIndex()
        {
            switch (assetPath)
            {
                case SpriteFolder + "Tile_RedHeart.png": return 0;
                case SpriteFolder + "Tile_BlueDrop.png":
                case EffectsFolder + "FX_TileShard_Drop_1.png":
                case EffectsFolder + "FX_TileShard_Drop_2.png":
                case EffectsFolder + "FX_TileShard_Drop_3.png":
                    return 1;
                case SpriteFolder + "Tile_GreenLeaf.png": return 2;
                case SpriteFolder + "Tile_GoldenSun.png": return 3;
                default: return -1;
            }
        }

        private bool UsesAuthoredMips() => assetPath.StartsWith(SpriteFolder, StringComparison.Ordinal);

        private string ReducedLevelsPath() => MipFolder + Path.GetFileNameWithoutExtension(assetPath) + ".bytes";

        private void OnPreprocessTexture()
        {
            if (GradeIndex() < 0)
                return;

            if (UsesAuthoredMips())
                context?.DependsOnSourceAsset(ReducedLevelsPath());
            context?.DependsOnSourceAsset(GradePath);
        }

        private void OnPostprocessTexture(Texture2D texture)
        {
            int paletteIndex = GradeIndex();
            if (paletteIndex < 0)
                return;

            byte[] grade = ReadGrade();
            byte[] levels = UsesAuthoredMips() ? ReadReducedLevels(texture) : null;
            int offset = DigestSize;
            int gradeOffset = GradeHeaderSize + paletteIndex * GradeStride;
            for (int level = 0; level < texture.mipmapCount; level++)
            {
                bool authored = level > 0 && levels != null;
                if (!authored && grade == null)
                    continue;

                Color32[] colors = authored ? ReadMip(levels, level, ref offset) : texture.GetPixels32(level);
                if (grade != null)
                    ApplyGrade(colors, grade, gradeOffset);
                texture.SetPixels32(colors, level);
            }

            if (levels != null)
                texture.mipMapBias = MipBias;
        }

        private byte[] ReadReducedLevels(Texture2D texture)
        {
            string path = ReducedLevelsPath();
            if (!File.Exists(path))
                return null;

            if (texture.width != BaseSize || texture.height != BaseSize || texture.mipmapCount != LevelCount)
            {
                Debug.LogWarning($"Golden Heart expects a {BaseSize}×{BaseSize} texture with mipmaps for {assetPath}.");
                return null;
            }

            byte[] data = File.ReadAllBytes(path);
            if (data.Length != PayloadSize || !MatchesSprite(data))
            {
                Debug.LogWarning($"Golden Heart is using generated mips for {assetPath}. Rebuild the authored levels to match the sprite PNG.");
                return null;
            }
            return data;
        }

        private static Color32[] ReadMip(byte[] data, int level, ref int offset)
        {
            int size = BaseSize >> level;
            var colors = new Color32[size * size];
            for (int i = 0; i < colors.Length; i++, offset += BytesPerPixel)
                colors[i] = new Color32(data[offset], data[offset + 1], data[offset + 2], data[offset + 3]);
            return colors;
        }

        private byte[] ReadGrade()
        {
            byte[] data = File.Exists(GradePath) ? File.ReadAllBytes(GradePath) : null;
            if (data != null && data.Length == GradeHeaderSize + 4 * GradeStride &&
                data[0] == 'G' && data[1] == 'H' && data[2] == 'T' && data[3] == '1')
                return data;
            Debug.LogWarning($"Golden Heart could not load the tile color grade for {assetPath}.");
            return null;
        }

        private static void ApplyGrade(Color32[] pixels, byte[] table, int offset)
        {
            const float scale = (GradeSize - 1) / 255f;
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 color = pixels[i];
                float r = color.r * scale;
                float g = color.g * scale;
                float b = color.b * scale;
                int ri = Mathf.Min((int)r, GradeSize - 2);
                int gi = Mathf.Min((int)g, GradeSize - 2);
                int bi = Mathf.Min((int)b, GradeSize - 2);
                int corner = offset + ((ri * GradeSize + gi) * GradeSize + bi) * 3;

                pixels[i] = new Color32(
                    Sample(table, corner, r - ri, g - gi, b - bi),
                    Sample(table, corner + 1, r - ri, g - gi, b - bi),
                    Sample(table, corner + 2, r - ri, g - gi, b - bi),
                    color.a);
            }
        }

        private static byte Sample(byte[] table, int i, float r, float g, float b)
        {
            const int blue = 3;
            const int green = GradeSize * 3;
            const int red = GradeSize * GradeSize * 3;
            float low = Mathf.Lerp(Mathf.Lerp(table[i], table[i + blue], b),
                Mathf.Lerp(table[i + green], table[i + green + blue], b), g);
            float high = Mathf.Lerp(Mathf.Lerp(table[i + red], table[i + red + blue], b),
                Mathf.Lerp(table[i + red + green], table[i + red + green + blue], b), g);
            return (byte)Mathf.RoundToInt(Mathf.Lerp(low, high, r));
        }

        private bool MatchesSprite(byte[] data)
        {
            using (var source = File.OpenRead(assetPath))
            using (var hash = SHA256.Create())
            {
                byte[] digest = hash.ComputeHash(source);
                for (int i = 0; i < DigestSize; i++)
                {
                    if (digest[i] != data[i])
                        return false;
                }
            }
            return true;
        }
    }
}
