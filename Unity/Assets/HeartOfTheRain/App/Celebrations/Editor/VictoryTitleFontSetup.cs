#if UNITY_EDITOR
using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace HeartOfTheRain.App.Celebrations.Editor
{
    public static class VictoryTitleFontSetup
    {
        const string Fonts = "Assets/HeartOfTheRain/App/Celebrations/Fonts";
        const string RuntimeAssets = "Assets/HeartOfTheRain/App/Celebrations/Resources/M68_RuntimeAssets.asset";
        public const string FontAssetPath = Fonts + "/Lobster_Victory_Title_Bitmap.asset";

        [MenuItem("Heart of the Rain/Branding/Build Victory Title Font")]
        public static void Build()
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>(Fonts + "/Lobster-Regular.ttf");
            var runtime = AssetDatabase.LoadAssetAtPath<M68CelebrationAssets>(RuntimeAssets);
            var shader = Shader.Find("TextMeshPro/HOTR Bitmap Outline");
            if (!source || !runtime || !shader)
                throw new InvalidOperationException("The victory font needs Lobster, the M68 catalog and the bitmap outline shader.");

            // TMP looks up its underline glyph when the font is assigned.
            string characters = new string(CelebrationText.Entries.Single(entry => entry.Key == "Congratulations")
                .Value.SelectMany(title => title).Append('_').Distinct().OrderBy(character => character).ToArray());
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            bool create = !font;
            if (create)
                font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SMOOTH_HINTED,
                    1024, 1024, AtlasPopulationMode.Dynamic, false);
            if (!font)
                throw new InvalidOperationException("Could not bake the victory title font.");

            font.name = "Lobster Victory Title";
            font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            try
            {
                if (!font.TryAddCharacters(characters, out string missing, true))
                    throw new InvalidOperationException("Missing victory title glyphs: " + missing);
            }
            finally { font.atlasPopulationMode = AtlasPopulationMode.Static; }
            if (font.atlasTextureCount != 1 || !font.atlasTexture || !font.material)
                throw new InvalidOperationException("The victory title must fit one bitmap page.");

            var material = font.material;
            material.name = "Lobster Victory Title Ivory and Gold";
            material.shader = shader;
            material.mainTexture = font.atlasTexture;
            material.SetFloat("_Padding", 4f);
            material.SetFloat("_OutlinePixels", 2.5f);
            material.SetFloat("_ShadowX", 1f);
            material.SetFloat("_ShadowY", 3f);
            material.SetColor("_FaceColor", new Color32(255, 253, 245, 255));
            material.SetColor("_OutlineColor", new Color32(219, 151, 52, 255));
            material.SetColor("_ShadowColor", new Color32(2, 18, 30, 205));

            if (create)
            {
                AssetDatabase.CreateAsset(font, FontAssetPath);
                AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
                AssetDatabase.AddObjectToAsset(material, font);
            }
            EditorUtility.SetDirty(font.atlasTexture);
            EditorUtility.SetDirty(material);
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssetIfDirty(font);
            if (runtime.victoryTitleFont != font)
            {
                runtime.victoryTitleFont = font;
                EditorUtility.SetDirty(runtime);
                AssetDatabase.SaveAssetIfDirty(runtime);
            }
            Debug.Log($"VICTORY_TITLE_FONT_READY: {characters.Length} glyphs in {FontAssetPath}");
        }
    }
}
#endif
