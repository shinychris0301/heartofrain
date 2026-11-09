#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Localization;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace HeartOfTheRain.Branding.Fonts.Editor {
    public static class StartLevelMaterialReview186 {
        const string HomePath="Assets/HeartOfTheRain/App/Home/HomePageAssets.asset";
        static readonly Vector2Int[] Sizes={new Vector2Int(360,640),new Vector2Int(390,844),new Vector2Int(900,1600),new Vector2Int(768,1024),new Vector2Int(844,390)};
        public static void Run() {
            var assets=AssetDatabase.LoadAssetAtPath<HomePageAssets>(HomePath);
            var preset=AssetDatabase.LoadAssetAtPath<Material>(StartLevelMaterialSetup.Path);
            Need(assets && assets.fontRoles && assets.fontRoles.majorHeadingTmp && preset && assets.startLevelTextMaterial==preset,"Rubik 800 material bound only to Home Start label");
            var font=assets.fontRoles.majorHeadingTmp;
            Need(preset!=font.material && preset.mainTexture==font.atlasTexture,"Independent preset uses the selected font atlas");
            Need(font.atlasRenderMode==GlyphRenderMode.SMOOTH_HINTED && preset.shader.name=="TextMeshPro/HOTR Bitmap Outline","Hinted bitmap atlas and crisp text shader selected");
            Need(Mathf.Abs(preset.GetFloat("_OutlinePixels")-4.5f)<.001f && Mathf.Abs(preset.GetFloat("_ShadowY")-4f)<.001f,"Stroke and lower shadow use bounded atlas-pixel offsets");
            Need(Close(preset.GetColor("_FaceColor"),new Color32(255,255,255,255)) && Close(preset.GetColor("_OutlineColor"),new Color32(0,38,40,255)) && Close(preset.GetColor("_ShadowColor"),new Color32(0,35,39,180)),"White face and restrained dark teal edge");
            int original=GameLocale.Current,checks=0;
            try {
                for(int locale=0;locale<GameLocale.Codes.Length;locale++) {
                    GameLocale.Select(locale);
                    foreach(var size in Sizes) {
                        var state=new HomeState{currentLevel=12,lives=5};
                        var frame=HomeLayoutEngine.Build(size.x,size.y,state);
                        var button=frame.elements.Single(e=>e.id=="start");
                        var label=frame.elements.Single(e=>e.id=="start-label");
                        Need(label.parent=="start" && label.text.Contains("12") && label.width>=button.width*.87f && label.fontSize==Mathf.RoundToInt(button.width*.153f),"Live text stays within Start label bounds "+locale+" "+size);checks++;
                        Need(frame.elements.Single(e=>e.id=="start-art").asset=="R4_Start","Start artwork binding unchanged "+locale+" "+size);checks++;
                    }
                    var owner=new GameObject("Review186 Start Level label");
                    try {
                        var home=owner.AddComponent<HomePage>();
                        typeof(HomePage).GetField("assets",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(home,assets);
                        home.Build();
                        home.ApplyState(new HomeState{currentLevel=12,lives=5});
                        var label=home.GetComponentsInChildren<TextMeshProUGUI>(true).Single(t=>t.name=="start-label"&&t.gameObject.activeInHierarchy);
                        var image=home.GetComponentsInChildren<Image>(true).Single(i=>i.name=="start-art"&&i.gameObject.activeInHierarchy);
                        Need(label.font==font && label.fontStyle==FontStyles.Normal && Mathf.Abs(label.characterSpacing+label.fontSize*.32f)<.01f && Mathf.Abs(label.wordSpacing-label.fontSize*.62f)<.01f && Mathf.Abs(label.rectTransform.localScale.y-1.11f)<.001f && label.fontSharedMaterial==preset && label.extraPadding && label.enableVertexGradient && Close(label.colorGradient.bottomLeft,new Color32(252,254,253,255)) && !label.richText && !label.raycastTarget,"Only live Start TMP label receives readable spacing, native Rubik 800 weight and near-white shading "+locale);checks++;
                        Need(image.sprite==assets.Find("R4_Start"),"Start image unchanged in presenter "+locale);checks++;
                        Need(label.text.Contains("12"),"Current level rendered "+locale);checks++;
                        home.ApplyState(new HomeState{currentLevel=50,lives=5});
                        label=home.GetComponentsInChildren<TextMeshProUGUI>(true).Single(t=>t.name=="start-label"&&t.gameObject.activeInHierarchy);
                        Need(label.text.Contains("50") && label.fontSharedMaterial==preset,"Level label stays live after state update "+locale);checks++;
                        home.ApplyState(new HomeState{currentLevel=150,lives=5});
                        label=home.GetComponentsInChildren<TextMeshProUGUI>(true).Single(t=>t.name=="start-label"&&t.gameObject.activeInHierarchy);
                        label.ForceMeshUpdate();
                        Need(label.text.Contains("150")&&!label.isTextOverflowing,"Three-digit localized level label stays inside the Start button "+locale);checks++;
                        home.ApplyState(new HomeState{currentLevel=812,lives=5});
                        label=home.GetComponentsInChildren<TextMeshProUGUI>(true).Single(t=>t.name=="start-label"&&t.gameObject.activeInHierarchy);
                        label.ForceMeshUpdate();
                        Need(label.text.Contains("812")&&!label.isTextOverflowing,"Reference three-digit level label stays inside the live Start button "+locale);checks++;
                        if(locale==0)Debug.Log("START_LEVEL_REFERENCE812: fontSize="+label.fontSize.ToString("0.0")+" preferredWidth="+label.preferredWidth.ToString("0.0")+" rectWidth="+label.rectTransform.rect.width.ToString("0.0"));
                    } finally {UnityEngine.Object.DestroyImmediate(owner);}
                }
            } finally {GameLocale.Select(original);}
            Debug.Log("START_LEVEL_MATERIAL_REVIEW186_PASS: "+checks+" layout and live-label checks across five locales/five sizes.");
        }
        static bool Close(Color a,Color b)=>Mathf.Abs(a.r-b.r)<.005f && Mathf.Abs(a.g-b.g)<.005f && Mathf.Abs(a.b-b.b)<.005f && Mathf.Abs(a.a-b.a)<.005f;
        static void Need(bool valid,string message){if(!valid)throw new InvalidOperationException("START_LEVEL_MATERIAL_REVIEW186_FAIL: "+message);}
    }
}
#endif
