#if UNITY_EDITOR
using System;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Branding.Fonts.Editor {
    public static class PageHeaderMaterialSetup {
        public const string Path="Assets/HeartOfTheRain/Branding/Fonts/OptionF/PageHeader_Rubik800.mat";
        const string RolesPath="Assets/HeartOfTheRain/Branding/Fonts/OptionF/OptionFFontRoles.asset";

        [MenuItem("Heart of the Rain/Branding/Build Page Header Text Material")]
        public static void Build() {
            var roles=AssetDatabase.LoadAssetAtPath<OptionFFontRoles>(RolesPath);
            TMP_FontAsset font=roles?roles.majorHeadingTmp:null;
            if(!font || !font.material || !font.atlasTexture)
                throw new InvalidOperationException("Page header material needs the bound Rubik 800 TMP font.");
            var shader=Shader.Find("TextMeshPro/HOTR Bitmap Outline");
            if(!shader)throw new InvalidOperationException("Hinted bitmap outline shader is unavailable.");
            var preset=AssetDatabase.LoadAssetAtPath<Material>(Path);
            if(!preset) {
                preset=new Material(shader){name="Page Header Rubik 800"};
                AssetDatabase.CreateAsset(preset,Path);
            } else {
                preset.shader=shader;
                preset.name="Page Header Rubik 800";
            }
            // Preserve this material's GUID across Unity 2022 and isolated Unity 6
            // while rebinding each engine's own baked Rubik atlas.
            preset.SetTexture("_MainTex",font.atlasTexture);
            preset.SetColor("_FaceColor",new Color32(255,253,245,255));
            preset.SetColor("_OutlineColor",new Color32(219,151,52,255));
            // TMP adds this padding to each bitmap glyph quad so the complete
            // outline and offset lower edge remain visible outside its face.
            preset.SetFloat("_Padding",3f);
            preset.SetFloat("_OutlinePixels",5f);
            preset.SetColor("_ShadowColor",new Color32(2,18,30,255));
            preset.SetFloat("_ShadowX",2f);
            preset.SetFloat("_ShadowY",8f);
            roles.pageHeaderTextMaterial=preset;
            EditorUtility.SetDirty(preset);
            EditorUtility.SetDirty(roles);
            AssetDatabase.SaveAssets();
            Debug.Log("PAGE_HEADER_TEXT_MATERIAL_READY: shared crisp Rubik 800 bitmap title preset bound.");
        }
    }
}
#endif
