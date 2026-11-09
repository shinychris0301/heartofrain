#if UNITY_EDITOR
using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification.Tools230 {
    public static class BitmapOutlineProbe230 {
        public static void Run() {
            string output=Environment.GetEnvironmentVariable("HOTR_TEXT_CLARITY_OUT");
            if(string.IsNullOrEmpty(output))throw new InvalidOperationException("Output missing");
            Directory.CreateDirectory(output);
            var source=AssetDatabase.LoadAssetAtPath<Font>(
                "Assets/HeartOfTheRain/Branding/Fonts/OptionF/Rubik/Rubik_800.ttf");
            var shader=Shader.Find("TextMeshPro/HOTR Bitmap Outline");
            if(!source||!shader)throw new InvalidOperationException("Font or shader missing");
            var font=TMP_FontAsset.CreateFontAsset(source,90,9,GlyphRenderMode.SMOOTH_HINTED,
                2048,2048,AtlasPopulationMode.Dynamic,true);
            if(!font.TryAddCharacters("МагазинУровень 12",out string missing)||!string.IsNullOrEmpty(missing))
                throw new InvalidOperationException("Glyph missing "+missing);
            var material=new Material(shader);
            material.SetTexture("_MainTex",font.atlasTexture);
            var cameraObject=new GameObject("Bitmap probe camera");
            var canvasObject=new GameObject("Bitmap probe canvas",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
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
                foreach(float width in new[]{1.5f,3f,4.5f}) {
                    foreach(float offset in new[]{2f,4f}) {
                        material.SetColor("_FaceColor",new Color32(255,253,245,255));
                        material.SetColor("_OutlineColor",new Color32(177,115,42,255));
                        material.SetColor("_ShadowColor",new Color32(3,22,39,175));
                        material.SetFloat("_OutlinePixels",width);
                        material.SetFloat("_ShadowY",offset);
                        Render(font,material,"Магазин",31,canvasObject.transform,camera,target,capture,
                            Path.Combine(output,"Header_w"+width+"_s"+offset+".png"));
                    }
                }
                material.SetColor("_FaceColor",Color.white);
                material.SetColor("_OutlineColor",new Color32(0,38,40,255));
                material.SetColor("_ShadowColor",new Color32(0,35,39,180));
                material.SetFloat("_OutlinePixels",4.5f);
                material.SetFloat("_ShadowY",4f);
                Render(font,material,"Уровень 12",36,canvasObject.transform,camera,target,capture,
                    Path.Combine(output,"Start.png"));
                Debug.Log("BITMAP_OUTLINE_PROBE230_PASS");
            } finally {
                RenderTexture.active=null;
                if(capture)UnityEngine.Object.DestroyImmediate(capture);
                if(target){target.Release();UnityEngine.Object.DestroyImmediate(target);}
                UnityEngine.Object.DestroyImmediate(canvasObject);
                UnityEngine.Object.DestroyImmediate(cameraObject);
                UnityEngine.Object.DestroyImmediate(material);
                UnityEngine.Object.DestroyImmediate(font);
            }
        }
        static void Render(TMP_FontAsset font,Material material,string value,int size,Transform parent,
            Camera camera,RenderTexture target,Texture2D capture,string path) {
            var item=new GameObject("Rendered",typeof(RectTransform),typeof(TextMeshProUGUI));
            try {
                item.transform.SetParent(parent,false);
                var rect=(RectTransform)item.transform;
                rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
                rect.sizeDelta=new Vector2(540,70);rect.anchoredPosition=Vector2.zero;
                var label=item.GetComponent<TextMeshProUGUI>();
                label.font=font;label.fontSharedMaterial=material;
                label.text=value;label.fontSize=size;label.alignment=TextAlignmentOptions.Center;
                label.fontStyle=FontStyles.Normal;label.enableAutoSizing=false;label.richText=false;
                label.ForceMeshUpdate(true,true);Canvas.ForceUpdateCanvases();
                camera.Render();RenderTexture.active=target;
                capture.ReadPixels(new Rect(0,0,556,110),0,0);capture.Apply();
                File.WriteAllBytes(path,capture.EncodeToPNG());
            } finally {UnityEngine.Object.DestroyImmediate(item);}
        }
    }
}
#endif
