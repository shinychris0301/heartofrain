using System;
using UnityEngine;
using UnityEngine.UI;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.Branding.Fonts;

namespace HeartOfTheRain.App.GameplayLoading {
    // Presentation only. Reservations, starting items and failures belong to HomeLevelFlow/profile services.
    public sealed class GameplayLoadingPage:MonoBehaviour {
        public HomePage home;public PreLevelAssets levelAssets;public Font font;public OptionFFontRoles fontRoles;public GameplayLoadingAssets art;
        public Action RetryRequested,BackRequested;
        const float DiagramWidth=360,DiagramHeight=240;
        static readonly string[] RainTiles={"tile5","tile1","tile2","tile4","tile5","tile1","tile2","tile1","tile5"};
        static readonly string[] OrbTiles={"tile1","tile5","tile2","tile4","tile1","tile5","tile2","tile4","tile1"};
        Canvas canvas;CanvasGroup group;RectTransform safe,diagram;Text title,tipDetail,status,detail;Image pattern;
        readonly Text[] dots=new Text[3];Button retry,back;Vector2Int size;Rect safeArea;float scale;int locale=-1;
        string tip="",lastTip="";bool failed;float began;static int consumedFrame=-1;
        // The frame in which the failure screen answered Escape/back, so the pre-level it re-shows does not close on the same press.
        public static bool ConsumedInputThisFrame=>consumedFrame==Time.frameCount;
        public bool IsVisible=>canvas&&canvas.gameObject.activeSelf;
        public bool IsFailure=>IsVisible&&failed;
        public string Tip=>tip;
        public string LastAnnouncement {get;private set;}
        public event Action<string> Announcement;
        public bool DecorativeReady=>art&&art.Find("LT_Background")&&art.Find("LT_RainPattern");

        public void Prepare(){Build();Hide();}
        public void Begin(bool hints,bool rainEligible,bool orbEligible,bool keepTip=false){
            Build();if(!keepTip){tip=SelectTip(hints,rainEligible,orbEligible,lastTip);if(tip!="")lastTip=tip;}
            failed=false;began=Time.unscaledTime;canvas.gameObject.SetActive(true);Reflow();Announce(GameplayLoadingText.T("loading"));
        }
        // The current M46 rules permit both kinds from the first board (no progression unlock table).
        // Explicit eligibility arguments keep the presentation ready for an authoritative unlock source.
        public static string SelectTip(bool hints,bool rain,bool orb,string last){if(!hints)return "";if(rain&&orb)return last=="rain"?"orb":"rain";return rain?"rain":orb?"orb":"";}
        public void ShowFailure(){Build();canvas.gameObject.SetActive(true);failed=true;Reflow();Announce(GameplayLoadingText.T("error"));}
        public void Hide(){if(canvas)canvas.gameObject.SetActive(false);failed=false;}
        // Art arrives or leaves while the overlay exists: rebuild the bound images, keeping the visible state.
        public void Rebuild(){if(!canvas)return;bool visible=IsVisible;canvas.gameObject.SetActive(false);Destroy(canvas.gameObject);canvas=null;Build();canvas.gameObject.SetActive(visible);if(visible)Reflow();}
        void Announce(string value){LastAnnouncement=value;Announcement?.Invoke(value);}
        void Build(){
            if(canvas)return;var root=Rect("Gameplay Loading Canvas",transform);canvas=root.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=280;
#if UNITY_2022_3_OR_NEWER
            canvas.vertexColorAlwaysGammaSpace=true;
#endif
            root.gameObject.AddComponent<CanvasScaler>().uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;
            root.gameObject.AddComponent<GraphicRaycaster>();group=root.gameObject.AddComponent<CanvasGroup>();group.alpha=1;
            var bg=CreateImage("Sapphire background",root,"LT_Background");Stretch(bg.rectTransform);bg.color=bg.sprite?Color.white:new Color(.025f,.12f,.3f);bg.raycastTarget=true;
            pattern=CreateImage("Raindrops",root,"LT_RainPattern");Stretch(pattern.rectTransform);pattern.type=Image.Type.Tiled;pattern.pixelsPerUnitMultiplier=1;pattern.gameObject.SetActive(pattern.sprite);pattern.raycastTarget=false;
            safe=Rect("Safe area",root);title=Label("Power-up tip",safe,40);title.color=new Color(1,.953f,.851f);title.resizeTextForBestFit=true;title.resizeTextMinSize=24;title.resizeTextMaxSize=40;
            var outline=title.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.043f,.18f,.357f);outline.effectDistance=new Vector2(1,-1);
            diagram=Rect("Static ability diagram",safe);
            tipDetail=Label("Power-up instruction",safe,18);tipDetail.resizeTextForBestFit=true;
            tipDetail.resizeTextMinSize=14;tipDetail.resizeTextMaxSize=18;tipDetail.color=new Color32(196,225,249,255);
            status=Label("Loading status",safe,26);status.resizeTextForBestFit=true;status.resizeTextMinSize=16;status.resizeTextMaxSize=26;
            // The animated dots live on a nested canvas so their per-frame alpha does not re-batch the whole overlay during the prewarm.
            var dotsRoot=Rect("Loading dots",safe);Stretch(dotsRoot);dotsRoot.gameObject.AddComponent<Canvas>();
            for(int i=0;i<3;i++){dots[i]=Label("Decorative dot "+i,dotsRoot,26);dots[i].text=".";}
            detail=Label("Recovery detail",safe,18);detail.resizeTextForBestFit=true;detail.resizeTextMinSize=14;detail.resizeTextMaxSize=18;
            retry=Button("Retry loading",safe,"GL_Primary",()=>{if(IsFailure)RetryRequested?.Invoke();});back=Button("Back to level",safe,"GL_Secondary",()=>{if(IsFailure)BackRequested?.Invoke();});
        }
        void Update(){
            if(!IsVisible)return;
            if(size.x!=Screen.width||size.y!=Screen.height||safeArea!=Screen.safeArea||Math.Abs(scale-home.CurrentUIScale)>.01f||locale!=GameLocale.Current)Reflow();
            for(int i=0;i<3;i++){var c=dots[i].color;c.a=home.State.reduceMotion?1:DotAlpha(Time.unscaledTime-began,i);dots[i].color=c;}
            // Recovery alone can go back. No cancellation while a reservation is unresolved.
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            bool escape=UnityEngine.InputSystem.Keyboard.current!=null&&UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            bool escape=Input.GetKeyDown(KeyCode.Escape);
#endif
            if(failed&&escape){consumedFrame=Time.frameCount;BackRequested?.Invoke();}
        }
        public static float DotAlpha(float elapsed,int index){float t=Mathf.Repeat((elapsed-index*.16f)/1.2f,1);if(t<.28f)return Mathf.Lerp(.3f,1,t/.28f);if(t<.48f)return 1;if(t<.75f)return Mathf.Lerp(1,.3f,(t-.48f)/.27f);return .3f;}
        void Reflow(){
            if(!canvas)return;scale=home.CurrentUIScale;canvas.GetComponent<CanvasScaler>().scaleFactor=scale;canvas.scaleFactor=scale;
            var r=Screen.safeArea;if(r.width<=0||r.height<=0)r=new Rect(0,0,Screen.width,Screen.height);safeArea=Screen.safeArea;size=new Vector2Int(Screen.width,Screen.height);locale=GameLocale.Current;
            float w=r.width/scale,h=r.height/scale;
            Place(safe,r.x/scale,(Screen.height-r.yMax)/scale,w,h);
            var power=art&&levelAssets?tip=="rain"?art.rainSeeker:levelAssets.Find("RainbowOrb"):null;
            bool showTip=!failed&&tip!=""&&power&&levelAssets.gameplay;
            title.gameObject.SetActive(showTip);tipDetail.gameObject.SetActive(showTip);diagram.gameObject.SetActive(showTip);
            float textWidth=Mathf.Min(400,w-36),textX=(w-textWidth)/2;
            float statusY=failed?(h-190)/2:(h-42)/2;
            if(showTip){
                bool wide=w/h>=1.18f;
                float diagramWidth,diagramX,diagramY,titleY,detailY;
                if(wide){
                    diagramWidth=Mathf.Min(DiagramWidth,w*.43f,h*1.35f);
                    textWidth=Mathf.Min(360,w-diagramWidth-52);
                    diagramX=(w-diagramWidth-24-textWidth)/2;
                    diagramY=(h-diagramWidth*DiagramHeight/DiagramWidth)/2;
                    textX=diagramX+diagramWidth+24;titleY=(h-162)/2;detailY=titleY+56;statusY=detailY+64;
                }else{
                    diagramWidth=Mathf.Min(DiagramWidth,w-36,(h-156)*DiagramWidth/DiagramHeight);
                    float diagramHeight=diagramWidth*DiagramHeight/DiagramWidth;
                    diagramX=(w-diagramWidth)/2;
                    titleY=(h-diagramHeight-148)/2;
                    diagramY=titleY+48;detailY=diagramY+diagramHeight-4;statusY=detailY+62;
                }
                title.text=GameplayLoadingText.T(tip);AssignFont(title);title.resizeTextMaxSize=wide?34:Mathf.Min(40,Mathf.FloorToInt(w*.104f));
                Place(title.rectTransform,textX,titleY,textWidth,52);
                tipDetail.text=GameplayLoadingText.T(tip=="rain"?"rainTip":"orbTip");AssignFont(tipDetail);
                Place(tipDetail.rectTransform,textX,detailY,textWidth,42);
                Place(diagram,diagramX,diagramY,DiagramWidth,DiagramHeight);
                diagram.localScale=Vector3.one*(diagramWidth/DiagramWidth);
                BuildDiagram(power);
            }
            PlaceStatus(textX,textWidth,statusY);
            detail.gameObject.SetActive(failed);retry.gameObject.SetActive(failed);back.gameObject.SetActive(failed);
            if(failed){
                detail.text=GameplayLoadingText.T("detail");AssignFont(detail);
                Place(detail.rectTransform,textX,statusY+42,textWidth,32);
                float buttonWidth=Mathf.Min(280,textWidth),buttonX=textX+(textWidth-buttonWidth)/2;
                Place(retry.GetComponent<RectTransform>(),buttonX,statusY+82,buttonWidth,48);
                Place(back.GetComponent<RectTransform>(),buttonX,statusY+139,buttonWidth,48);
                SetButton(retry,GameplayLoadingText.T("retry"));SetButton(back,GameplayLoadingText.T("back"));
            }
            // Fixed decorative dots are excluded from announcements; no percentage is invented.
            var tipLabel=diagram.GetComponent<HomeControlLabel>();if(!tipLabel)tipLabel=diagram.gameObject.AddComponent<HomeControlLabel>();tipLabel.action="loading-tip";tipLabel.label=showTip?GameplayLoadingText.T(tip=="rain"?"rainAlt":"orbAlt"):"";
        }
        void PlaceStatus(float x,float width,float y){
            status.text=GameplayLoadingText.T(failed?"error":"loading");AssignFont(status);status.resizeTextMaxSize=failed?24:26;
            float dotsWidth=failed?0:24;
            float labelWidth=Mathf.Min(width-dotsWidth,status.preferredWidth+4);
            float labelX=x+(width-labelWidth-dotsWidth)/2;
            Place(status.rectTransform,labelX,y,labelWidth,42);
            for(int i=0;i<dots.Length;i++){
                dots[i].gameObject.SetActive(!failed);
                Place(dots[i].rectTransform,labelX+labelWidth+i*8,y,8,42);
            }
        }
        void BuildDiagram(Sprite power){
            foreach(Transform child in diagram){child.gameObject.SetActive(false);Destroy(child.gameObject);}
            Art("Gameplay power-up",power,8,52,146,146);
            string[] tiles=tip=="rain"?RainTiles:OrbTiles;
            for(int i=0;i<tiles.Length;i++){
                float x=198+i%3*49,y=56+i/3*49;
                Art("Cell "+i,"LT_Tip_Cell",x,y,46,46,true);
            }
            if(tip=="rain")Art("Flight arrow","LT_Flight_Arrow",132,96,72,29);else Art("Color links","LT_Orb_Links",0,0,360,240);
            for(int i=0;i<tiles.Length;i++){
                float x=198+i%3*49,y=56+i/3*49;
                Art("Tile "+i,levelAssets.gameplay.Get(tiles[i]),x+3,y+3,40,40);
            }
            foreach(int i in tip=="rain"?new[]{3}:new[]{0,4,8})Art("Target "+i,"LT_Target",196+i%3*49,54+i/3*49,50,50,true);
        }
        void Art(string name,string key,float x,float y,float w,float h,bool sliced=false)=>Art(name,art.Find(key),x,y,w,h,sliced);
        void Art(string name,Sprite sprite,float x,float y,float w,float h,bool sliced=false){var im=CreateImage(name,diagram,sprite);Place(im.rectTransform,x,y,w,h);im.type=sliced?Image.Type.Sliced:Image.Type.Simple;im.pixelsPerUnitMultiplier=1;im.preserveAspect=!sliced;}
        Image CreateImage(string name,Transform parent,string key)=>CreateImage(name,parent,art?art.Find(key):null);
        Image CreateImage(string name,Transform parent,Sprite sprite){var rt=Rect(name,parent);var im=rt.gameObject.AddComponent<Image>();im.sprite=sprite;im.raycastTarget=false;if(!sprite)im.color=Color.clear;return im;}
        void AssignFont(Text t){var candidate=fontRoles?fontRoles.GameplayLoading(t.name):null;if(candidate)foreach(char c in t.text)if(!char.IsControl(c)&&!candidate.HasCharacter(c)){candidate=null;break;}t.font=candidate?candidate:font;}
        Text Label(string name,Transform parent,int fontSize){var rt=Rect(name,parent);var t=rt.gameObject.AddComponent<Text>();AssignFont(t);t.fontSize=fontSize;t.alignment=TextAnchor.MiddleCenter;t.color=new Color(1,.953f,.851f);t.raycastTarget=false;t.supportRichText=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;return t;}
        Button Button(string name,Transform parent,string key,Action action){var im=CreateImage(name,parent,key);im.type=Image.Type.Sliced;im.pixelsPerUnitMultiplier=1;im.raycastTarget=true;if(!im.sprite)im.color=key=="GL_Primary"?new Color32(25,112,81,255):new Color32(30,67,103,255);var b=im.gameObject.AddComponent<Button>();b.targetGraphic=im;b.onClick.AddListener(()=>action());var text=Label("Label",im.transform,16);Stretch(text.rectTransform);im.gameObject.AddComponent<HomeControlLabel>();return b;}
        void SetButton(Button b,string label){var t=b.GetComponentInChildren<Text>();t.text=label;AssignFont(t);var a=b.GetComponent<HomeControlLabel>();a.label=label;a.action=b.name;}
        static RectTransform Rect(string name,Transform parent){var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);return (RectTransform)go.transform;}
        static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
        static void Place(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
        void OnDestroy(){if(canvas)Destroy(canvas.gameObject);}
    }
}
