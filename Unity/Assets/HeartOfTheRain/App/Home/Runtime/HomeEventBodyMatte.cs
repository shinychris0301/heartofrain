using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace HeartOfTheRain.App.Home
{
    internal static class HomeEventBodyMatte
    {
        const int Width = 448;
        const int Height = 256;
        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>(4);

        internal static Texture2D Get(string id)
        {
            if (textures.TryGetValue(id, out var existing) && existing) return existing;
            var asset = Resources.Load<TextAsset>("HomeEventMatte_" + id);
            if (!asset) return null;

            var pixels = new byte[Width * Height * 4];
            using (var stream = new MemoryStream(asset.bytes, writable: false))
            using (var inflater = new GZipStream(stream, CompressionMode.Decompress))
            {
                int offset = 0;
                while (offset < pixels.Length)
                {
                    int read = inflater.Read(pixels, offset, pixels.Length - offset);
                    if (read == 0) return null;
                    offset += read;
                }
            }

            PremultiplyForeground(pixels, QualitySettings.activeColorSpace == ColorSpace.Linear);
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                name = "Home event layers " + id,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.LoadRawTextureData(pixels);
            texture.Apply(false, true);
            textures[id] = texture;
            return texture;
        }

        static void PremultiplyForeground(byte[] pixels, bool linear)
        {
            // Associate color before bilinear filtering. The transparent texels
            // in the packed foreground still contain RGB from the original badge.
            const int rowBytes = Width * 4;
            const float toUnit = 1f / 255;
            for (int end = rowBytes; end <= pixels.Length; end += rowBytes)
                for (int offset = end - rowBytes / 2; offset < end; offset += 4)
                {
                    int alpha = pixels[offset + 3];
                    if (alpha == 255) continue;
                    if (alpha == 0)
                    {
                        pixels[offset] = pixels[offset + 1] = pixels[offset + 2] = 0;
                        continue;
                    }

                    for (int channel = offset; channel < offset + 3; channel++)
                    {
                        int value = pixels[channel];
                        // The texture is sRGB. Linear projects decode its RGB
                        // before filtering, so encode the multiplied value again.
                        pixels[channel] = linear
                            ? (byte)Mathf.RoundToInt(Mathf.LinearToGammaSpace(
                                Mathf.GammaToLinearSpace(value * toUnit) * (alpha * toUnit)) * 255)
                            : (byte)((value * alpha + 127) / 255);
                    }
                }
        }
    }
}
