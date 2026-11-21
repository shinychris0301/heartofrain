using System;
using HeartOfTheRain.App.Celebrations;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.M47;
namespace HeartOfTheRain.App.PreLevel
{
    public sealed class PreLevelModal:MonoBehaviour
    {
        public PreLevelAssets assets;public HomePage home;public Action<string> Requested;
        Canvas canvas;CanvasScaler scaler;RectTransform safe,content;ScrollRect scroll;CanvasGroup fade;
        PreLevelViewData data;Vector2Int lastSize;Rect lastSafe;float lastScale,opened;Vector2 panelOrigin;
        readonly Dictionary<string,RectTransform> nodes=new Dictionary<string,RectTransform>();
        readonly Dictionary<string,Sprite> goalSprites=new Dictionary<string,Sprite>();
        readonly List<UnityEngine.Object> ownedGoalArt=new List<UnityEngine.Object>();
        public bool IsVisible {get{return canvas&&canvas.gameObject.activeSelf;}}
        public void Show(PreLevelViewData state)
        {
            if(data!=state)
            {
                ReleaseGoalArt();
                data=state;
                for(int i=0;i<Math.Min(PreLevelLayout.VisibleGoalSlots,state.goals.Length);i++)
                    goalSprites.Add("target-"+i,assets.GoalSprite(state.definition,state.goals[i].family,ownedGoalArt));
            }
            if(!canvas)
            {
                var root=Rect("Pre-level Canvas",transform);canvas=root.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=240;
#if UNITY_2022_3_OR_NEWER
                canvas.vertexColorAlwaysGammaSpace=true;
#endif
                scaler=root.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;
                root.gameObject.AddComponent<GraphicRaycaster>();fade=root.gameObject.AddComponent<CanvasGroup>();
                var dim=Rect("Modal shade",root);dim.anchorMin=Vector2.zero;dim.anchorMax=Vector2.one;dim.sizeDelta=Vector2.zero;
                var shade=dim.gameObject.AddComponent<Image>();shade.color=new Color(.02f,.04f,.08f,.74f);shade.raycastTarget=true;
                safe=Rect("Safe area",root);safe.gameObject.AddComponent<RectMask2D>();scroll=safe.gameObject.AddComponent<ScrollRect>();scroll.viewport=safe;scroll.movementType=ScrollRect.MovementType.Clamped;
                content=Rect("Modal content",safe);scroll.content=content;
            }
            bool wasVisible=canvas.gameObject.activeSelf&&opened>0;canvas.gameObject.SetActive(true);if(!wasVisible)opened=Time.unscaledTime;
            Reflow();
        }
        public void Hide(){if(canvas)canvas.gameObject.SetActive(false);opened=0;ReleaseGoalArt();}
        void OnDestroy()=>ReleaseGoalArt();
        void ReleaseGoalArt()
        {
            data=null;
            goalSprites.Clear();
            foreach(var art in ownedGoalArt)if(art)Destroy(art);
            ownedGoalArt.Clear();
        }
        void Update()
        {
            if(!IsVisible)return;
            if(lastSize.x!=Screen.width||lastSize.y!=Screen.height||lastSafe!=Screen.safeArea||Mathf.Abs(lastScale-home.CurrentUIScale)>.01f)Reflow();
            float progress=home.State.reduceMotion?1:Mathf.Clamp01((Time.unscaledTime-opened)/.22f);
            fade.alpha=Mathf.Min(1,progress*1.5f);
            RectTransform panel;if(nodes.TryGetValue("panel",out panel))panel.anchoredPosition=panelOrigin+new Vector2(0,-8*Mathf.Pow(1-progress,3));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            bool back=UnityEngine.InputSystem.Keyboard.current!=null&&UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            bool back=Input.GetKeyDown(KeyCode.Escape);
#endif
            if(back&&!data.busy&&!VictoryCelebrationPlayer.ConsumedInputThisFrame&&!ChapterCelebrationPlayer.ConsumedInputThisFrame&&!HeartOfTheRain.App.GameplayLoading.GameplayLoadingPage.ConsumedInputThisFrame)Requested?.Invoke("close");
        }
        void Reflow()
        {
            foreach(Transform t in content){t.gameObject.SetActive(false);Destroy(t.gameObject);}nodes.Clear();
            float scale=home.CurrentUIScale;scaler.scaleFactor=scale;canvas.scaleFactor=scale;
            var r=Screen.safeArea;if(r.width<=0||r.height<=0)r=new Rect(0,0,Screen.width,Screen.height);
            float w=r.width/scale,h=r.height/scale;Place(safe,r.x/scale,(Screen.height-r.yMax)/scale,w,h);
            var frame=PreLevelLayout.Build(w,h,data);Place(content,0,0,frame.width,frame.height);
            scroll.horizontal=frame.width>w+.1f;scroll.vertical=frame.height>h+.1f;scroll.enabled=scroll.horizontal||scroll.vertical;
            scroll.horizontalNormalizedPosition=0;scroll.verticalNormalizedPosition=1;
            foreach(var e in frame.elements)
            {
                var parent=string.IsNullOrEmpty(e.parent)?content:nodes[e.parent];var rt=Rect(e.id,parent);Place(rt,e.x,e.y,e.width,e.height);nodes.Add(e.id,rt);
                if(e.kind=="group")
                {
                    if(string.IsNullOrEmpty(e.action))continue;
                    var hit=rt.gameObject.AddComponent<Image>();hit.color=Color.clear;
                    var b=rt.gameObject.AddComponent<Button>();b.targetGraphic=hit;b.transition=Selectable.Transition.None;b.interactable=!data.busy&&(e.action!="play"||data.lives>0)&&(e.action!="refill"||data.canRefill);
                    if(e.action.StartsWith("toggle:",StringComparison.Ordinal)){int index;if(int.TryParse(e.action.Substring(7),out index))b.interactable=b.interactable&&data.stock[index]>0&&(!data.retry||data.lives>0);}
                    string action=e.action;b.onClick.AddListener(()=>Requested?.Invoke(action));
                    var a=rt.gameObject.AddComponent<HomeControlLabel>();a.action=action;a.label=e.label;
                }
                else if(e.kind=="text")
                {
                    var t=rt.gameObject.AddComponent<Text>();t.font=assets.home.fontRoles?assets.home.fontRoles.Dialog(e.id):assets.home.boldFont;if(!t.font)t.font=assets.home.boldFont;t.text=e.text;t.color=ColorOf(e.color);t.fontSize=e.fontSize;
                    t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;t.supportRichText=false;t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Truncate;
                    LabelFit.Apply(t,e.width,e.height);
                    if(e.shadow){var shadow=rt.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(0,.025f,.06f,.9f);shadow.effectDistance=new Vector2(0,-1);}
                }
                else
                {
                    var im=rt.gameObject.AddComponent<Image>();im.sprite=goalSprites.TryGetValue(e.id,out var goal)?goal:assets.Find(e.asset);im.color=ColorOf(e.color);im.raycastTarget=false;
                    im.type=e.sliced?Image.Type.Sliced:Image.Type.Simple;im.preserveAspect=e.preserveAspect;SpriteFit.Center(im);im.pixelsPerUnitMultiplier=e.sliced?4:1;
                }
            }
            if(!data.livesOnly)FitGoals();
            // Art and labels deliberately stay siblings so they can share exported geometry.
            HeartOfTheRain.Branding.Fonts.OutlinedUiText.ApplyNamed(nodes,"level","play-text");
            HeartOfTheRain.Branding.Fonts.OutlinedUiText.ApplyActionLabels(nodes);
            foreach(var e in frame.elements)if(!string.IsNullOrEmpty(e.action))
            {
                var visuals=new List<Graphic>();
                foreach(var pair in nodes)if(pair.Key.StartsWith(e.id+"-",StringComparison.Ordinal))
                {var graphic=pair.Value.GetComponent<Graphic>();if(graphic)visuals.Add(graphic);}
                nodes[e.id].gameObject.AddComponent<PreLevelButtonFeedback>().Configure(visuals.ToArray(),home.State.reduceMotion);
            }
            panelOrigin=nodes["panel"].anchoredPosition;
            lastSize=new Vector2Int(Screen.width,Screen.height);lastSafe=Screen.safeArea;lastScale=scale;
        }
        void FitGoals()
        {
            var gameplay=assets.gameplay;
            for(int i=0;i<Math.Min(PreLevelLayout.VisibleGoalSlots,data.goals.Length);i++)
            {
                float width=nodes["target-slot-"+i].rect.width;
                var artwork=GoalIconLayout106.Artwork(width);
                var icon=nodes["target-"+i].GetComponent<Image>();
                string family=data.goals[i].family,id=GameplayHUD.GoalSprite(family);
                string artworkId=gameplay&&icon.sprite==gameplay.Get(id)?id:null;
                if(family=="laser"&&data.definition?.guardianSealVersion442==1)artworkId="guardian_3";
                var visibleArtwork=GoalIconLayout106.Fit(icon,artworkId,artwork);

                var count=nodes["target-count-"+i].GetComponent<Text>();
                if(gameplay)
                {
                    var roles=gameplay.fontRoles;
                    var font=roles?roles.GameplayHud("goal-count"):null;
                    if(font||gameplay.bold)count.font=font?font:gameplay.bold;
                }
                count.fontSize=GoalIconLayout106.CounterFontSize(artwork.width);
                count.resizeTextForBestFit=true;
                GoalIconLayout106.PlaceCounter(count,GoalIconLayout106.Counter(width,artwork,visibleArtwork));
                GoalIconLayout106.ApplyCounterOutline(count,GoalIconLayout106.CounterOutline);
                GoalIconLayout106.FitCount(count);
            }
        }
        static Color ColorOf(string value){Color c;return ColorUtility.TryParseHtmlString(value,out c)?c:Color.white;}
        static RectTransform Rect(string name,Transform parent){var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(parent,false);return (RectTransform)g.transform;}
        static void Place(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
    }
}
