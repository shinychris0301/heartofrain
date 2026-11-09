#if UNITY_EDITOR
using System;
using HeartOfTheRain.App.Home;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Branding.Fonts.Editor {
    public static class StartLevelMaterialSetup {
        public const string Path="Assets/HeartOfTheRain/Branding/Fonts/OptionF/StartLevel_Rubik800.mat";
        const string RolesPath="Assets/HeartOfTheRain/Branding/Fonts/OptionF/OptionFFontRoles.asset";
        const string HomePath="Assets/HeartOfTheRain/App/Home/HomePageAssets.asset";

        [MenuItem("Heart of the Rain/Branding/Build Start Level Text Material")]
        public static void Build() {
            var roles=AssetDatabase.LoadAssetAtPath<OptionFFontRoles>(RolesPath);
            var home=AssetDatabase.LoadAssetAtPath<HomePageAssets>(HomePath);
            TMP_FontAsset font=roles?roles.majorHeadingTmp:null;
            if(!font || !font.material || !font.atlasTexture || !home)
                throw new InvalidOperationException("Start Level material needs the bound Rubik 800 TMP font and Home asset.");
            var shader=Shader.Find("TextMeshPro/HOTR Bitmap Outline");
            if(!shader)throw new InvalidOperationException("Hinted bitmap outline shader is unavailable.");
            var preset=AssetDatabase.LoadAssetAtPath<Material>(Path);
            if(!preset) {
                preset=new Material(shader){name="Start Level Rubik 800"};
                AssetDatabase.CreateAsset(preset,Path);
            } else {
                preset.shader=shader;
                preset.name="Start Level Rubik 800";
            }
            // Reuse the existing preset GUID with each engine's hinted atlas.
            preset.SetTexture("_MainTex",font.atlasTexture);
            preset.SetColor("_FaceColor",new Color32(255,255,255,255));
            preset.SetColor("_OutlineColor",new Color32(0,38,40,255));
            preset.SetFloat("_OutlinePixels",4.5f);
            preset.SetColor("_ShadowColor",new Color32(0,35,39,180));
            preset.SetFloat("_ShadowX",0f);
            preset.SetFloat("_ShadowY",4f);
            home.startLevelTextMaterial=preset;
            EditorUtility.SetDirty(preset);
            EditorUtility.SetDirty(home);
            AssetDatabase.SaveAssets();
            Debug.Log("START_LEVEL_TEXT_MATERIAL_READY: crisp Rubik 800 bitmap preset bound to Home.");
        }
    }
}
#endif
