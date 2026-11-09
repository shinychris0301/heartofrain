#if UNITY_EDITOR
using System;
using System.IO;
using HeartOfTheRain.App.Home;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace HeartOfTheRain.Branding.Fonts.Editor {
    public static class OptionFFontSetup {
        const string Root="Assets/HeartOfTheRain/Branding/Fonts/OptionF";
        const string Home="Assets/HeartOfTheRain/App/Home/HomePageAssets.asset";

        [MenuItem("Heart of the Rain/Branding/Build Option F Font Assets")]
        public static void Build() {
            if (!Shader.Find("TextMeshPro/Mobile/Distance Field")) {
                AssetDatabase.ImportPackage("Packages/com.unity.textmeshpro/Package Resources/TMP Essential Resources.unitypackage",false);
                AssetDatabase.Refresh();
            }
            if (!Shader.Find("TextMeshPro/Mobile/Distance Field"))
                throw new InvalidOperationException("TMP Essential Resources shader is unavailable");
            var roles=AssetDatabase.LoadAssetAtPath<OptionFFontRoles>(Root+"/OptionFFontRoles.asset");
            if (!roles) {
                roles=ScriptableObject.CreateInstance<OptionFFontRoles>();
                AssetDatabase.CreateAsset(roles,Root+"/OptionFFontRoles.asset");
            }
            roles.majorHeading=Source("Rubik","800");
            roles.primaryAction=Source("Rubik","700");
            roles.supportingLabel=Source("Onest","700");
            roles.body=Source("Onest","500");
            string characters=File.ReadAllText(Path.GetFullPath(Root+"/GlyphCorpus.txt"));
            // The SDF atlas leaves a one-pixel baseline fringe on Android at
            // these small UI sizes. Hinted bitmap atlases retain sharp glyphs.
            roles.majorHeadingTmp=CreateBitmap("Rubik_800",roles.majorHeading,characters);
            roles.primaryActionTmp=CreateBitmap("Rubik_700",roles.primaryAction,characters);
            roles.supportingLabelTmp=CreateBitmap("Onest_700",roles.supportingLabel,characters);
            roles.bodyTmp=CreateBitmap("Onest_500",roles.body,characters);
            EditorUtility.SetDirty(roles);
            var home=AssetDatabase.LoadAssetAtPath<HomePageAssets>(Home);
            if (!home) throw new InvalidOperationException("Home font binding target missing");
            home.fontRoles=roles;
            EditorUtility.SetDirty(home);
            AssetDatabase.SaveAssets();
            StartLevelMaterialSetup.Build();
            PageHeaderMaterialSetup.Build();
            Debug.Log("Option F font roles and four hinted bitmap TMP assets are ready.");
        }

#if UNITY_6000_0_OR_NEWER
        // The isolated Unity 6 release clone uses its own TMP serialization.
        // Keep the Unity 2022 source assets intact while testing that renderer.
        public static void BuildUnity6Variant() {
            var roles=AssetDatabase.LoadAssetAtPath<OptionFFontRoles>(Root+"/OptionFFontRoles.asset");
            if (!roles) throw new InvalidOperationException("Option F role asset missing");
            string characters=File.ReadAllText(Path.GetFullPath(Root+"/GlyphCorpus.txt"));
            roles.majorHeadingTmp=CreateBitmap("Rubik_800_U6",Source("Rubik","800"),characters);
            roles.primaryActionTmp=CreateBitmap("Rubik_700_U6",Source("Rubik","700"),characters);
            roles.supportingLabelTmp=CreateBitmap("Onest_700_U6",Source("Onest","700"),characters);
            roles.bodyTmp=CreateBitmap("Onest_500_U6",Source("Onest","500"),characters);
            EditorUtility.SetDirty(roles);AssetDatabase.SaveAssets();
            StartLevelMaterialSetup.Build();
            PageHeaderMaterialSetup.Build();
            Debug.Log("Option F Unity 6 hinted bitmap TMP variant ready.");
        }

        static TMP_FontAsset CreateStaticUnity6(string name,Font source,string characters) {
            var asset=Create(name,source,characters);
            // Unity 6 clears dynamic atlas data on Editor quit. Preserve the launch
            // glyph set in static mode; the source TTF remains available for later work.
            asset.atlasPopulationMode=AtlasPopulationMode.Static;
            EditorUtility.SetDirty(asset);
            return asset;
        }
#endif

        static TMP_FontAsset CreateBitmap(string name,Font source,string characters) {
            string path=Root+"/"+name+"_Bitmap.asset";
            var existing=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if(existing)return existing;
            var asset=TMP_FontAsset.CreateFontAsset(source,90,9,GlyphRenderMode.SMOOTH_HINTED,
                2048,2048,AtlasPopulationMode.Dynamic,true);
            if(!asset)throw new InvalidOperationException("Bitmap TMP creation failed: "+name);
            asset.name=name+" Bitmap Hinted";
            if(!asset.TryAddCharacters(characters,out string missing))
                Debug.LogWarning(name+" has "+missing.Length+" unsupported seed characters.");
            // A static seeded atlas survives Unity 6 Editor shutdown and does
            // not depend on runtime font generation during a page transition.
            asset.atlasPopulationMode=AtlasPopulationMode.Static;
            AssetDatabase.CreateAsset(asset,path);
            if(asset.atlasTextures!=null)foreach(var texture in asset.atlasTextures)
                if(texture)AssetDatabase.AddObjectToAsset(texture,asset);
            if(asset.material)AssetDatabase.AddObjectToAsset(asset.material,asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        static Font Source(string family,string weight) {
            var path=Root+"/"+family+"/"+family+"_"+weight+".ttf";
            var font=AssetDatabase.LoadAssetAtPath<Font>(path);
            if (!font) throw new InvalidOperationException("Font source missing: "+path);
            return font;
        }

        static TMP_FontAsset Create(string name,Font source,string characters) {
            string path=Root+"/"+name+"_SDF.asset";
            var existing=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing) {
                if (!existing.TryAddCharacters(characters,out string missingExisting))
                    Debug.LogWarning(name+" has "+missingExisting.Length+" unsupported seed characters; dynamic source remains available.");
                EditorUtility.SetDirty(existing);
                return existing;
            }
            var asset=TMP_FontAsset.CreateFontAsset(source,90,9,GlyphRenderMode.SDFAA,
                2048,2048,AtlasPopulationMode.Dynamic,true);
            if (!asset) throw new InvalidOperationException("TMP creation failed: "+name);
            asset.name=name+" SDF";
            if (!asset.TryAddCharacters(characters,out string missing))
                Debug.LogWarning(name+" has "+missing.Length+" unsupported seed characters; dynamic source remains available.");
            AssetDatabase.CreateAsset(asset,path);
            if (asset.atlasTextures!=null) foreach (var texture in asset.atlasTextures)
                if (texture) AssetDatabase.AddObjectToAsset(texture,asset);
            if (asset.material) AssetDatabase.AddObjectToAsset(asset.material,asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
#endif
