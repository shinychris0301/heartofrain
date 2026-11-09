#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using HeartOfTheRain.Branding.Fonts;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification.Tools230 {
    // Isolated Editor diagnostic. It restores the imported font asset after each capture.
    public static class AtlasPaddingProbe230 {
        static readonly FieldInfo PaddingField=typeof(TMP_FontAsset).GetField("m_AtlasPadding",BindingFlags.Instance|BindingFlags.NonPublic);
        public static void Run() {
            var roles=AssetDatabase.LoadAssetAtPath<OptionFFontRoles>(
                "Assets/HeartOfTheRain/Branding/Fonts/OptionF/OptionFFontRoles.asset");
            if(!roles||!roles.supportingLabelTmp||!roles.majorHeadingTmp)
                throw new InvalidOperationException("TextClarityFontsMissing");
            Debug.Log("TEXT_CLARITY_RENDER_MODES230 "+string.Join(",",Enum.GetNames(typeof(GlyphRenderMode))));
            string output=Environment.GetEnvironmentVariable("HOTR_TEXT_CLARITY_OUT");
            if(string.IsNullOrEmpty(output))throw new InvalidOperationException("TextClarityOutputMissing");
            Directory.CreateDirectory(output);
            var cameraObject=new GameObject("Text clarity camera");
            var canvasObject=new GameObject("Text clarity canvas",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
            RenderTexture target=null;Texture2D capture=null;
            try {
                var camera=cameraObject.AddComponent<Camera>();
                camera.orthographic=true;camera.orthographicSize=55;
                camera.aspect=556f/110f;camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=new Color32(13,73,111,255);
                camera.transform.position=new Vector3(0,0,-10);
                var canvas=canvasObject.GetComponent<Canvas>();
                canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=camera;
                var rect=(RectTransform)canvasObject.transform;
                rect.sizeDelta=new Vector2(556,110);rect.position=Vector3.zero;
                target=new RenderTexture(556,110,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;
                capture=new Texture2D(556,110,TextureFormat.RGB24,false);
                Render(roles.supportingLabelTmp,null,"Спецпредложения",23,canvasObject.transform,camera,target,capture,output,"Onest");
                Render(roles.majorHeadingTmp,roles.pageHeaderTextMaterial,"Магазин",31,canvasObject.transform,camera,target,capture,output,"Rubik");
                var source=AssetDatabase.LoadAssetAtPath<Font>(
                    "Assets/HeartOfTheRain/Branding/Fonts/OptionF/Rubik/Rubik_800.ttf");
                foreach(int padding in new[]{9,16,24}) {
                    var fresh=TMP_FontAsset.CreateFontAsset(source,90,padding,GlyphRenderMode.SDFAA,
                        2048,2048,AtlasPopulationMode.Dynamic,true);
                    try {
                        if(!fresh.TryAddCharacters("Магазин",out string missing)||!string.IsNullOrEmpty(missing))
                            throw new InvalidOperationException("FreshRubikGlyphMissing");
                        Render(fresh,null,"Магазин",31,canvasObject.transform,camera,target,capture,output,"FreshRubik"+padding);
                    } finally {UnityEngine.Object.DestroyImmediate(fresh);}
                }
                foreach(int pointSize in new[]{120,180}) {
                    var fresh=TMP_FontAsset.CreateFontAsset(source,pointSize,9,GlyphRenderMode.SDFAA,
                        2048,2048,AtlasPopulationMode.Dynamic,true);
                    try {
                        if(!fresh.TryAddCharacters("Магазин",out string missing)||!string.IsNullOrEmpty(missing))
                            throw new InvalidOperationException("LargeRubikGlyphMissing");
                        Render(fresh,null,"Магазин",31,canvasObject.transform,camera,target,capture,output,"FreshRubikP"+pointSize);
                    } finally {UnityEngine.Object.DestroyImmediate(fresh);}
                }
                foreach(var mode in new[]{GlyphRenderMode.SDF,GlyphRenderMode.SDF8,
                    GlyphRenderMode.SDF16,GlyphRenderMode.SDF32,GlyphRenderMode.SDFAA_HINTED,
                    GlyphRenderMode.SMOOTH,GlyphRenderMode.SMOOTH_HINTED,GlyphRenderMode.RASTER_HINTED}) {
                    var fresh=TMP_FontAsset.CreateFontAsset(source,90,9,mode,
                        2048,2048,AtlasPopulationMode.Dynamic,true);
                    try {
                        if(!fresh.TryAddCharacters("Магазин",out string missing)||!string.IsNullOrEmpty(missing))
                            throw new InvalidOperationException("ModeRubikGlyphMissing: "+mode);
                        Render(fresh,null,"Магазин",31,canvasObject.transform,camera,target,capture,output,"ModeRubik"+mode);
                    } finally {UnityEngine.Object.DestroyImmediate(fresh);}
                }
                Debug.Log("ATLAS_PADDING_PROBE230_PASS: native-size source atlas captures saved");
            } finally {
                RenderTexture.active=null;
                if(capture)UnityEngine.Object.DestroyImmediate(capture);
                if(target){target.Release();UnityEngine.Object.DestroyImmediate(target);}
                UnityEngine.Object.DestroyImmediate(canvasObject);
                UnityEngine.Object.DestroyImmediate(cameraObject);
            }
        }
        static void Render(TMP_FontAsset font,Material preset,string value,int size,
            Transform parent,Camera camera,RenderTexture target,Texture2D capture,string output,string role) {
            if(PaddingField==null)throw new InvalidOperationException("AtlasPaddingFieldMissing");
            int original=font.atlasPadding;
            var item=new GameObject(role,typeof(RectTransform),typeof(TextMeshProUGUI));
            try {
                item.transform.SetParent(parent,false);
                var rect=(RectTransform)item.transform;
                rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
                rect.sizeDelta=new Vector2(540,55);rect.anchoredPosition=Vector2.zero;
                var label=item.GetComponent<TextMeshProUGUI>();
                label.font=font;label.text=value;label.fontSize=size;
                label.alignment=TextAlignmentOptions.Center;label.fontStyle=FontStyles.Normal;
                label.enableAutoSizing=false;label.richText=false;
                label.color=role=="Onest"?new Color32(255,226,160,255):Color.white;
                if(preset)label.fontSharedMaterial=preset;
                if(role=="ModeRubikSMOOTH_HINTED") {
                    var outline=item.AddComponent<Outline>();
                    outline.effectColor=new Color32(177,115,42,255);
                    outline.effectDistance=new Vector2(1,-1);
                    var shadow=item.AddComponent<Shadow>();
                    shadow.effectColor=new Color32(3,22,39,160);
                    shadow.effectDistance=new Vector2(0,-1);
                }
                foreach(int padding in new[]{9,5,2}) {
                    PaddingField.SetValue(font,padding);
                    label.havePropertiesChanged=true;label.SetAllDirty();
                    label.ForceMeshUpdate(true,true);Canvas.ForceUpdateCanvases();
                    Debug.Log("ATLAS_PADDING_MESH230 "+role+" padding="+padding+
                        " chars="+label.textInfo.characterCount+
                        " vertices="+label.textInfo.meshInfo[0].vertexCount+
                        " firstStyle="+label.textInfo.characterInfo[0].style);
                    if(padding==9) {
                        var first=label.textInfo.characterInfo[0];
                        int index=first.vertexIndex;
                        var mesh=label.textInfo.meshInfo[first.materialReferenceIndex];
                        var glyph=first.textElement.glyph.glyphRect;
                        Debug.Log("ATLAS_PADDING_UV230 "+role+" glyph="+first.character+
                            " rect="+glyph.x+","+glyph.y+","+glyph.width+","+glyph.height+
                            " uvBL="+mesh.uvs0[index].x.ToString("F6")+","+mesh.uvs0[index].y.ToString("F6")+
                            " uvTR="+mesh.uvs0[index+2].x.ToString("F6")+","+mesh.uvs0[index+2].y.ToString("F6")+
                            " posBL="+mesh.vertices[index]+" posTR="+mesh.vertices[index+2]);
                    }
                    camera.Render();RenderTexture.active=target;
                    capture.ReadPixels(new Rect(0,0,556,110),0,0);capture.Apply();
                    File.WriteAllBytes(Path.Combine(output,role+padding+".png"),capture.EncodeToPNG());
                    Debug.Log("ATLAS_PADDING_PROBE230 "+role+" padding="+padding+
                        " style="+label.fontStyle+" material="+label.fontSharedMaterial.name);
                }
                PaddingField.SetValue(font,original);
                var baseMaterial=label.fontSharedMaterial;
                var fullShader=Shader.Find("TextMeshPro/Distance Field");
                if(fullShader)foreach(float sharpness in new[]{0f,.75f}) {
                    var variant=new Material(baseMaterial);
                    try {
                        variant.shader=fullShader;
                        variant.SetTexture("_MainTex",font.atlasTexture);
                        variant.SetFloat("_Sharpness",sharpness);
                        label.fontSharedMaterial=variant;
                        label.ForceMeshUpdate();Canvas.ForceUpdateCanvases();
                        camera.Render();RenderTexture.active=target;
                        capture.ReadPixels(new Rect(0,0,556,110),0,0);capture.Apply();
                        File.WriteAllBytes(Path.Combine(output,role+"_full_"+Mathf.RoundToInt(sharpness*100)+".png"),capture.EncodeToPNG());
                    } finally {
                        label.fontSharedMaterial=baseMaterial;
                        UnityEngine.Object.DestroyImmediate(variant);
                    }
                }
                foreach(float dilate in new[]{0f,-.05f,-.1f,-.15f,-.25f,-.35f})
                    foreach(float sharpness in new[]{.25f,.75f}) {
                        var variant=new Material(baseMaterial);
                        try {
                            variant.SetFloat("_FaceDilate",dilate);
                            variant.SetFloat("_Sharpness",sharpness);
                            label.fontSharedMaterial=variant;
                            label.ForceMeshUpdate();Canvas.ForceUpdateCanvases();
                            camera.Render();RenderTexture.active=target;
                            capture.ReadPixels(new Rect(0,0,556,110),0,0);capture.Apply();
                            string name=role+"_d"+Mathf.RoundToInt(-dilate*100)+"_s"+Mathf.RoundToInt(sharpness*100)+".png";
                            File.WriteAllBytes(Path.Combine(output,name),capture.EncodeToPNG());
                        } finally {
                            label.fontSharedMaterial=baseMaterial;
                            UnityEngine.Object.DestroyImmediate(variant);
                        }
                    }
                if(preset)foreach(string edge in new[]{"none","aligned","small","plain"}) {
                    var variant=new Material(baseMaterial);
                    try {
                        variant.SetFloat("_Sharpness",.75f);
                        if(edge=="none")variant.DisableKeyword("UNDERLAY_ON");
                        else if(edge=="plain") {
                            variant.DisableKeyword("UNDERLAY_ON");
                            variant.DisableKeyword("OUTLINE_ON");
                            variant.SetFloat("_OutlineWidth",0f);
                        }
                        else {
                            variant.SetFloat("_UnderlayOffsetY",edge=="aligned"?0f:-.08f);
                            variant.SetColor("_UnderlayColor",new Color32(3,22,39,(byte)(edge=="aligned"?110:80)));
                        }
                        label.fontSharedMaterial=variant;
                        label.ForceMeshUpdate();Canvas.ForceUpdateCanvases();
                        camera.Render();RenderTexture.active=target;
                        capture.ReadPixels(new Rect(0,0,556,110),0,0);capture.Apply();
                        File.WriteAllBytes(Path.Combine(output,role+"_edge_"+edge+".png"),capture.EncodeToPNG());
                    } finally {
                        label.fontSharedMaterial=baseMaterial;
                        UnityEngine.Object.DestroyImmediate(variant);
                    }
                }
            } finally {
                PaddingField.SetValue(font,original);
                UnityEngine.Object.DestroyImmediate(item);
            }
        }
    }
}
#endif
