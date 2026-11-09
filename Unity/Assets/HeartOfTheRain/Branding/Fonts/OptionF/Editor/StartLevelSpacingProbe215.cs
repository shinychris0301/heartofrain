#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Branding.Fonts.Editor {
    // Offscreen, editor-only reference fixture. It never changes a player's level or wallet.
    public static class StartLevelSpacingProbe215 {
        const string RolesPath="Assets/HeartOfTheRain/Branding/Fonts/OptionF/OptionFFontRoles.asset";
        const int Width=870,Height=230;

        public static void Run() {
            var roles=AssetDatabase.LoadAssetAtPath<OptionFFontRoles>(RolesPath);
            if(!roles || !roles.majorHeadingTmp)
                throw new InvalidOperationException("Spacing fixture needs the Rubik TMP font assets.");
            var preset=AssetDatabase.LoadAssetAtPath<Material>(StartLevelMaterialSetup.Path);
            if(!preset)throw new InvalidOperationException("Start Level text material is missing.");
            string output=Path.GetFullPath("../Verification/Evidence/Review217");
            string candidates=Path.GetFullPath("../.verification-cache/Review217Candidates");
            Directory.CreateDirectory(output);
            Directory.CreateDirectory(candidates);
            var cameraObject=new GameObject("Start spacing capture camera");
            var canvasObject=new GameObject("Start spacing capture canvas",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
            RenderTexture target=null;Texture2D png=null;Material nunitoPreset=null,onestPreset=null;
            var previous=RenderTexture.active;
            try {
                var camera=cameraObject.AddComponent<Camera>();
                camera.orthographic=true;camera.orthographicSize=Height/2f;
                camera.aspect=(float)Width/Height;camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=new Color32(0,250,0,255);
                camera.transform.position=new Vector3(0,0,-10);
                var canvas=canvasObject.GetComponent<Canvas>();
                canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=camera;
                var canvasRect=(RectTransform)canvasObject.transform;
                canvasRect.sizeDelta=new Vector2(Width,Height);canvasRect.position=Vector3.zero;
                var textObject=new GameObject("Level 812",typeof(RectTransform),typeof(TextMeshProUGUI));
                textObject.transform.SetParent(canvasRect,false);
                var rect=(RectTransform)textObject.transform;
                rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
                rect.offsetMin=Vector2.zero;rect.offsetMax=Vector2.zero;
                var label=textObject.GetComponent<TextMeshProUGUI>();
                label.text="Level 812";label.font=roles.majorHeadingTmp;
                label.fontSharedMaterial=preset;label.fontStyle=FontStyles.Bold;
                label.fontSize=160;label.enableAutoSizing=false;label.alignment=TextAlignmentOptions.Center;
                label.richText=false;
#if UNITY_6000_0_OR_NEWER
                label.textWrappingMode=TextWrappingModes.NoWrap;
#else
                label.enableWordWrapping=false;
#endif
                label.extraPadding=true;
                label.enableVertexGradient=true;
                label.colorGradient=new VertexGradient(Color.white,Color.white,
                    new Color32(252,254,253,255),new Color32(252,254,253,255));
                target=new RenderTexture(Width,Height,24,RenderTextureFormat.ARGB32);
                target.Create();camera.targetTexture=target;
                png=new Texture2D(Width,Height,TextureFormat.RGB24,false);
                foreach(int size in new[]{140,160,180})
                    foreach(int spacing in new[]{-10,-7,-4,0}) {
                        label.fontSize=size;label.characterSpacing=spacing;label.wordSpacing=0;
                        Canvas.ForceUpdateCanvases();label.ForceMeshUpdate();
                        camera.Render();RenderTexture.active=target;
                        png.ReadPixels(new Rect(0,0,Width,Height),0,0);png.Apply();
                        string name="Rubik800_"+size+"_spacing"+spacing+".png";
                        File.WriteAllBytes(Path.Combine(candidates,name),png.EncodeToPNG());
                        Debug.Log("START_SPACING215 "+name+" preferredWidth="+label.preferredWidth.ToString("0.0"));
                    }
                label.fontSize=180;label.characterSpacing=-13;label.wordSpacing=22;
                Canvas.ForceUpdateCanvases();label.ForceMeshUpdate();
                camera.Render();RenderTexture.active=target;
                png.ReadPixels(new Rect(0,0,Width,Height),0,0);png.Apply();
                File.WriteAllBytes(Path.Combine(output,"Rubik800_180_spacing-13_word22.png"),png.EncodeToPNG());
                // White-face glyph starts measured from the supplied 870x230 reference.
                // The approved Rubik glyph shapes differ, but their positions should not drift.
                int[] referenceStarts={33,128,224,325,428,538,653,737};
                var pixels=png.GetPixels32();var starts=new List<int>();bool inside=false;
                for(int x=0;x<Width;x++) {
                    int bright=0;
                    for(int y=0;y<Height;y++) {
                        var color=pixels[y*Width+x];
                        if(color.r>235&&color.g>235&&color.b>230)bright++;
                    }
                    bool occupied=bright>=4;
                    if(occupied&&!inside)starts.Add(x);
                    inside=occupied;
                }
                if(starts.Count!=referenceStarts.Length)
                    throw new InvalidOperationException("Reference spacing fixture lost a glyph run: "+starts.Count);
                for(int i=0;i<starts.Count;i++)
                    if(Mathf.Abs(starts[i]-referenceStarts[i])>8)
                        throw new InvalidOperationException("Reference spacing drift at glyph "+i+": "+starts[i]);
                Debug.Log("START_SPACING215 Rubik800_180_spacing-13_word22.png preferredWidth="+label.preferredWidth.ToString("0.0"));
                foreach(var variant in new[]{
                    new Vector3Int(190,-16,24),new Vector3Int(196,-17,25),
                    new Vector3Int(198,-18,28),new Vector3Int(200,-18,26),
                    new Vector3Int(200,-20,30),new Vector3Int(205,-22,30),
                    new Vector3Int(200,-8,18),new Vector3Int(200,-10,18),
                    new Vector3Int(200,-12,18),new Vector3Int(180,-9,15),
                    new Vector3Int(180,-11,17),new Vector3Int(180,-12,18)}) {
                    label.fontSize=variant.x;label.characterSpacing=variant.y;label.wordSpacing=variant.z;
                    Canvas.ForceUpdateCanvases();label.ForceMeshUpdate();
                    camera.Render();RenderTexture.active=target;
                    png.ReadPixels(new Rect(0,0,Width,Height),0,0);png.Apply();
                    string name="Rubik800_"+variant.x+"_spacing"+variant.y+"_word"+variant.z+".png";
                    File.WriteAllBytes(Path.Combine(candidates,name),png.EncodeToPNG());
                    Debug.Log("START_SPACING215 "+name+" preferredWidth="+label.preferredWidth.ToString("0.0"));
                }
                var nunito=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                    "Assets/HeartOfTheRain/Branding/Fonts/OptionF/Nunito_900_SDF.asset");
                if(nunito&&nunito.atlasTexture) {
                    nunitoPreset=new Material(preset);
                    nunitoPreset.SetTexture("_MainTex",nunito.atlasTexture);
                    label.font=nunito;label.fontSharedMaterial=nunitoPreset;
                    foreach(int size in new[]{180,190,200})
                        foreach(int spacing in new[]{-13,-10,-7}) {
                            label.fontSize=size;label.characterSpacing=spacing;
                            label.wordSpacing=22;
                            Canvas.ForceUpdateCanvases();label.ForceMeshUpdate();
                            camera.Render();RenderTexture.active=target;
                            png.ReadPixels(new Rect(0,0,Width,Height),0,0);png.Apply();
                            string name="Nunito900_"+size+"_spacing"+spacing+"_word22.png";
                            File.WriteAllBytes(Path.Combine(size==180&&spacing==-13?output:candidates,name),png.EncodeToPNG());
                            Debug.Log("START_SPACING215 "+name+" preferredWidth="+label.preferredWidth.ToString("0.0"));
                        }
                }
                var onest=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                    "Assets/HeartOfTheRain/Branding/Fonts/OptionF/Onest_700_SDF.asset");
                if(onest&&onest.atlasTexture) {
                    onestPreset=new Material(preset);
                    onestPreset.SetTexture("_MainTex",onest.atlasTexture);
                    label.font=onest;label.fontSharedMaterial=onestPreset;
                    label.fontSize=180;label.characterSpacing=-13;label.wordSpacing=22;
                    Canvas.ForceUpdateCanvases();label.ForceMeshUpdate();
                    camera.Render();RenderTexture.active=target;
                    png.ReadPixels(new Rect(0,0,Width,Height),0,0);png.Apply();
                    File.WriteAllBytes(Path.Combine(output,"Onest700_180_spacing-13_word22.png"),png.EncodeToPNG());
                    Debug.Log("START_SPACING215 Onest700_180_spacing-13_word22.png preferredWidth="+label.preferredWidth.ToString("0.0"));
                }
                Debug.Log("START_SPACING215_PASS: eight face starts within 8 px of supplied same-text reference at 870x230; editor fixture, not device evidence.");
            } finally {
                RenderTexture.active=previous;
                if(png)UnityEngine.Object.DestroyImmediate(png);
                if(target){target.Release();UnityEngine.Object.DestroyImmediate(target);}
                if(nunitoPreset)UnityEngine.Object.DestroyImmediate(nunitoPreset);
                if(onestPreset)UnityEngine.Object.DestroyImmediate(onestPreset);
                UnityEngine.Object.DestroyImmediate(canvasObject);
                UnityEngine.Object.DestroyImmediate(cameraObject);
            }
        }
    }
}
#endif
