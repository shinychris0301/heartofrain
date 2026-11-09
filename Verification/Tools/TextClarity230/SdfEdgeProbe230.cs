#if UNITY_EDITOR
using System;
using System.IO;
using HeartOfTheRain.Branding.Fonts;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification.Tools230 {
    // Isolated diagnostic for the unexplained line below TMP SDF glyphs.
    public static class SdfEdgeProbe230 {
        public static void Run() {
            var roles=AssetDatabase.LoadAssetAtPath<OptionFFontRoles>(
                "Assets/HeartOfTheRain/Branding/Fonts/OptionF/OptionFFontRoles.asset");
            if(!roles)throw new InvalidOperationException("Font roles missing");
            string output=Environment.GetEnvironmentVariable("HOTR_TEXT_CLARITY_OUT");
            if(string.IsNullOrEmpty(output))throw new InvalidOperationException("Output missing");
            Directory.CreateDirectory(output);
            var cameraObject=new GameObject("SDF probe camera");
            var canvasObject=new GameObject("SDF probe canvas",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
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
                foreach(float crop in new[]{0f,.5f,1f,1.5f,2f,2.5f,3f}) {
                    Render(roles.supportingLabelTmp,null,"Спецпредложения",23,crop,
                        canvasObject.transform,camera,target,capture,output,"Onest");
                    Render(roles.majorHeadingTmp,roles.pageHeaderTextMaterial,"Магазин",31,crop,
                        canvasObject.transform,camera,target,capture,output,"Rubik");
                }
                Debug.Log("SDF_EDGE_PROBE230_PASS");
            } finally {
                RenderTexture.active=null;
                if(capture)UnityEngine.Object.DestroyImmediate(capture);
                if(target){target.Release();UnityEngine.Object.DestroyImmediate(target);}
                UnityEngine.Object.DestroyImmediate(canvasObject);
                UnityEngine.Object.DestroyImmediate(cameraObject);
            }
        }

        static void Render(TMP_FontAsset font,Material preset,string value,int size,float crop,
            Transform parent,Camera camera,RenderTexture target,Texture2D capture,string output,string role) {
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
                if(preset){label.fontSharedMaterial=preset;label.extraPadding=true;}
                if(crop>0)label.OnPreRenderText += info => ClipBottom(info,font.atlasTexture.height,crop);
                label.ForceMeshUpdate(true,true);Canvas.ForceUpdateCanvases();
                camera.Render();RenderTexture.active=target;
                capture.ReadPixels(new Rect(0,0,556,110),0,0);capture.Apply();
                File.WriteAllBytes(Path.Combine(output,role+"_crop"+Mathf.RoundToInt(crop*10)+".png"),capture.EncodeToPNG());
            } finally {UnityEngine.Object.DestroyImmediate(item);}
        }

        static void ClipBottom(TMP_TextInfo info,int atlasHeight,float pixels) {
            for(int n=0;n<info.characterCount;n++) {
                var character=info.characterInfo[n];
                if(!character.isVisible)continue;
                var mesh=info.meshInfo[character.materialReferenceIndex];
                int i=character.vertexIndex;
                float bottom=mesh.uvs0[i].y;
                float top=mesh.uvs0[i+1].y;
                if(top<=bottom)continue;
                float delta=Mathf.Min(pixels/atlasHeight,(top-bottom)*.2f);
                float fraction=delta/(top-bottom);
                mesh.uvs0[i].y=bottom+delta;
                mesh.uvs0[i+3].y=bottom+delta;
                float y=Mathf.Lerp(mesh.vertices[i].y,mesh.vertices[i+1].y,fraction);
                mesh.vertices[i].y=y;
                mesh.vertices[i+3].y=y;
            }
        }
    }
}
#endif
