using System;
using System.Globalization;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeartOfTheRain.App.Home
{
    public sealed class ChapterChestView : MonoBehaviour
    {
        const float Width = 308, Height = 272, OpenTime = 1.35f, FadeTime = .2f;
        static readonly string[] Starting = {"Rocket","Bomb","RainbowOrb","GoldenSeeker"};
        static readonly string[] Tools = {"boosterHammer","boosterAxe","boosterRam","boosterAtlas"};
        static readonly Color Ink = new Color32(26,54,72,255);
        readonly Vector3[] corners = new Vector3[4];
        HomePage home;
        PreLevelAssets assets;
        Canvas overlay, barLayer;
        CanvasScaler scaler;
        RectTransform panel, boundBar, fill;
        CanvasGroup card;
        ChapterChestLid lid;
        Image dim, flyingCoin, coin;
        Button proceed;
        Text count;
        Vector2 previousFill;
        string previousCount;
        Action finished;
        float elapsed, fadeElapsed;
        int shownFrame;
        bool firstForegroundFrame=true, closing;

        public void Show(HomePage page,PreLevelAssets art,int chapter,RewardGrant grant,Action onFinished)
        {
            home=page;assets=art;finished=onFinished;shownFrame=Time.frameCount;
            var root=Node("Chapter reward",home.transform);
            overlay=root.gameObject.AddComponent<Canvas>();
            overlay.renderMode=RenderMode.ScreenSpaceOverlay;overlay.sortingOrder=65;
#if UNITY_2022_3_OR_NEWER
            overlay.vertexColorAlwaysGammaSpace=true;
#endif
            scaler=root.gameObject.AddComponent<CanvasScaler>();
            root.gameObject.AddComponent<GraphicRaycaster>();
            dim=Node("Shade",root).gameObject.AddComponent<Image>();Stretch(dim.rectTransform);
            panel=Node("Reward card",root);
            var shell=panel.gameObject.AddComponent<Image>();shell.sprite=art.Find("ModalShell_R2");
            shell.type=Image.Type.Sliced;shell.pixelsPerUnitMultiplier=4.8f;shell.raycastTarget=false;
            card=panel.gameObject.AddComponent<CanvasGroup>();
            panel.anchorMin=panel.anchorMax=Vector2.zero;panel.pivot=new Vector2(.5f,0);panel.sizeDelta=new Vector2(Width,Height);
            Label("Title",panel,GameLocale.T("Chapter Completion Reward"),22,Color.white,15,13,Width-30,37);
            Label("Chapter",panel,GameLocale.Format("Chapter {0}",chapter),15,Ink,12,56,Width-24,24);
            coin=Icon("RewardCoin",panel,105,81,30);
            var culture=CultureInfo.GetCultureInfo(GameLocale.Codes[GameLocale.Current]);
            var amount=Label("Coins",panel,"+"+grant.coins.ToString("N0",culture),23,Ink,139,79,86,34);
            amount.alignment=TextAnchor.MiddleLeft;
            AddRow(Starting,grant.starting,113);
            AddRow(Tools,grant.tools,164);
            var button=Node("Continue",panel);
            Place(button,83,216,142,48);
            var skin=button.gameObject.AddComponent<Image>();skin.sprite=art.home.Find("R4_Start");
            proceed=button.gameObject.AddComponent<Button>();proceed.targetGraphic=skin;proceed.interactable=false;
            proceed.onClick.AddListener(FinishReading);
            Label("Continue label",button,GameLocale.T("Continue"),17,Color.white,8,4,126,36);
            flyingCoin=Icon("RewardCoin",root,0,0,25);
            home.SetPresentation(true,false);
            Canvas.ForceUpdateCanvases();
            Sample();
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(button.gameObject);
        }

        void AddRow(string[] keys,int[] amounts,float top)
        {
            for(int i=0;i<keys.Length;i++){
                float center=52+i*68;
                Icon(keys[i],panel,center-18,top,36);
                Label(keys[i]+" quantity",panel,"×"+amounts[i],14,Ink,center-29,top+32,58,20);
            }
        }
        void BindProgress()
        {
            var bar=home.ChapterProgressBar;
            if(!bar||boundBar==bar)return;
            boundBar=bar;
            // Raise the real Home controls above the shade. A Home reflow can
            // replace these controls on rotation or after a wallet refresh.
            barLayer=bar.gameObject.AddComponent<Canvas>();
            barLayer.overrideSorting=true;barLayer.sortingOrder=overlay.sortingOrder+1;
            var painting=bar.Find("progress-art").GetComponent<Image>();
            var mesh=Node("Opening chest lid",painting.transform);Stretch(mesh);
            lid=mesh.gameObject.AddComponent<ChapterChestLid>();lid.Bind(painting.sprite);
            count=bar.Find("progress-count").GetComponent<Text>();previousCount=count.text;
            fill=(RectTransform)bar.Find("progress-fill");previousFill=fill.sizeDelta;
            count.text=home.State.levelsPerChapter+" / "+home.State.levelsPerChapter;
            fill.sizeDelta=((RectTransform)bar.Find("progress-track")).sizeDelta;
        }
        void LateUpdate()
        {
            if(!overlay)return;
            if(!home.RewardPresentationForeground||!home.PresentationVisible){firstForegroundFrame=true;return;}
            bool acceptBack=!firstForegroundFrame&&Time.frameCount!=shownFrame;
            if(acceptBack){
                float delta=Mathf.Min(Time.unscaledDeltaTime,.25f);
                if(closing)fadeElapsed+=delta;
                else elapsed=Mathf.Min(elapsed+delta,OpenTime);
            }
            firstForegroundFrame=false;
            Sample();
            if(closing&&(home.State.reduceMotion||fadeElapsed>=FadeTime)){
                var notify=finished;finished=null;notify?.Invoke();
            }else if(acceptBack&&proceed.interactable&&BackPressed())FinishReading();
        }
        void OnApplicationPause(bool paused){firstForegroundFrame=true;}
        void OnApplicationFocus(bool focused){firstForegroundFrame=true;}
        void Sample()
        {
            BindProgress();
            if(!boundBar)return;
            float scale=home.CurrentUIScale;
            scaler.scaleFactor=overlay.scaleFactor=scale;
            bool reduced=home.State.reduceMotion;
            float opening=reduced?1:Mathf.SmoothStep(0,1,elapsed/.66f);
            lid.Sample(opening);
            float reveal=reduced?1:Mathf.SmoothStep(0,1,(elapsed-.42f)/.46f);
            float fade=reduced?1:1-Mathf.SmoothStep(0,1,fadeElapsed/FadeTime);
            dim.color=new Color(.025f,.065f,.12f,fade*(reduced?.74f:Mathf.Lerp(.25f,.74f,elapsed/.22f)));
            card.alpha=reveal*fade;
            var safe=Screen.safeArea;
            if(safe.width<=0||safe.height<=0)safe=new Rect(0,0,Screen.width,Screen.height);
            boundBar.GetWorldCorners(corners);
            float left=safe.xMin/scale,right=safe.xMax/scale,bottom=safe.yMin/scale,top=safe.yMax/scale;
            float barLeft=corners[0].x/scale,barRight=corners[2].x/scale,barTop=corners[2].y/scale;
            bool beside=barLeft-left>=Width+26 && right-left>top-bottom;
            float availableHeight=beside?top-bottom-20:top-barTop-23;
            float fit=Mathf.Min(1,(right-left-16)/Width,Mathf.Max(1,availableHeight)/Height);
            float x=beside?(left+barLeft)*.5f:(barLeft+barRight)*.5f;
            float y=beside?(bottom+top-Height*fit)*.5f:barTop+13;
            panel.anchoredPosition=new Vector2(Mathf.Clamp(x,left+Width*fit/2,right-Width*fit/2),y-(1-reveal)*9);
            panel.localScale=Vector3.one*fit;
            bool flying=!reduced&&elapsed>.57f&&elapsed<OpenTime;
            flyingCoin.gameObject.SetActive(flying);
            if(flying){
                float t=Mathf.SmoothStep(0,1,(elapsed-.57f)/(OpenTime-.57f));
                Vector3 origin=Vector3.Lerp(corners[1],corners[2],.864f);
                Vector3 target=coin.rectTransform.TransformPoint(coin.rectTransform.rect.center);
                var rt=flyingCoin.rectTransform;rt.pivot=new Vector2(.5f,.5f);
                rt.position=Vector3.Lerp(origin,target,t)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*32*scale);
                rt.localScale=Vector3.one*Mathf.Lerp(.46f,1,t);
                flyingCoin.color=new Color(1,1,1,Mathf.Min(1,(1-t)*7));
            }
            proceed.interactable=!closing&&(reduced||elapsed>=OpenTime);
        }
        static bool BackPressed()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return UnityEngine.InputSystem.Keyboard.current!=null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
        void FinishReading()
        {
            if(closing||Time.frameCount==shownFrame||!proceed.interactable||!home.RewardPresentationForeground||!home.PresentationVisible)return;
            closing=true;
            proceed.interactable=false;
        }
        public void Hide()
        {
            finished=null;
            if(count)count.text=previousCount;
            if(fill)fill.sizeDelta=previousFill;
            if(lid){lid.gameObject.SetActive(false);Destroy(lid.gameObject);}
            if(barLayer){barLayer.overrideSorting=false;Destroy(barLayer);}
            if(overlay){overlay.gameObject.SetActive(false);Destroy(overlay.gameObject);}
            overlay=null;barLayer=null;lid=null;count=null;fill=null;
        }
        void OnDestroy(){Hide();}
        static RectTransform Node(string name,Transform parent)
        {
            var node=new GameObject(name,typeof(RectTransform));
            node.transform.SetParent(parent,false);
            return (RectTransform)node.transform;
        }
        static void Stretch(RectTransform rect)
        {rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;}
        static void Place(RectTransform rect,float x,float y,float w,float h)
        {rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.up;rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);}
        Image Icon(string key,Transform parent,float x,float y,float size)
        {
            var icon=Node(key,parent).gameObject.AddComponent<Image>();Place(icon.rectTransform,x,y,size,size);
            icon.sprite=assets.Find(key);icon.preserveAspect=true;icon.raycastTarget=false;
            return icon;
        }
        Text Label(string name,Transform parent,string value,int size,Color color,float x,float y,float w,float h)
        {
            var t=Node(name,parent).gameObject.AddComponent<Text>();Place(t.rectTransform,x,y,w,h);
            t.font=assets.home.fontRoles&&assets.home.fontRoles.primaryAction?assets.home.fontRoles.primaryAction:assets.home.boldFont;
            t.text=value;t.fontSize=size;t.color=color;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;
            t.horizontalOverflow=HorizontalWrapMode.Overflow;t.supportRichText=false;LabelFit.Apply(t,w,h,10);return t;
        }
    }
}
