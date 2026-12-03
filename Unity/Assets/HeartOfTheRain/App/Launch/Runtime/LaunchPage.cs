using System;
using System.Collections;
using HeartOfTheRain.App.FirstStart;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Localization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HeartOfTheRain.App.Launch
{
    // Only this lightweight scene owns the transient launch artwork. The original
    // game scene remains responsible for saved-game recovery and tutorial routing.
    public sealed class LaunchPage:MonoBehaviour
    {
        public const string ScenePath="Assets/HeartOfTheRain/App/Launch/Scenes/Launch.unity";
        public const string GameScenePath="Assets/HeartOfTheRain/App/FirstStart/Scenes/M65_First_Start.unity";
        public Texture2D keyArt,logoEnglish,logoRussian;
        public Sprite loadingTrack,loadingFill,loadingFrame;
        public Font font;
        Canvas canvas;
        RawImage art,logo;
        Image footer,track,fill,outline;
        RectTransform fillArea;
        RectTransform offlinePanel;
        Text offlineTitle,offlineBody,offlineAction;
        Button offlineContinue;
        Text status;
        Vector2Int dimensions;
        Rect safe;
        int locale=-1;
        bool failed,finishing,offlineAcknowledged;
        public float Progress {get;private set;}
        public bool Failed=>failed;
#if UNITY_EDITOR
        [HideInInspector] public bool HoldForReview;
        [NonSerialized] public NetworkReachability? ReachabilityForReview;
#endif
        static readonly string[] Loading={"Loading…","Cargando…","Chargement…","Wird geladen…","Загрузка…"};
        static readonly string[] Error={"Unable to start. Please restart the app.","No se pudo iniciar. Reinicia la aplicación.","Démarrage impossible. Redémarrez l’application.","Start nicht möglich. Bitte starte die App neu.","Не удалось запустить. Перезапустите приложение."};
        static readonly (string title,string body,string action)[] Offline={
            ("No internet connection", "Connect to Wi-Fi or mobile data and restart the game to use online features.", "Play offline"),
            ("Sin conexión a internet", "Conéctate a una red Wi-Fi o activa los datos móviles y reinicia el juego para usar las funciones en línea.", "Jugar sin conexión"),
            ("Pas de connexion Internet", "Connectez-vous au Wi-Fi ou activez les données mobiles, puis relancez le jeu pour accéder aux fonctions en ligne.", "Jouer hors ligne"),
            ("Keine Internetverbindung", "Stelle eine WLAN- oder Mobilfunkverbindung her und starte das Spiel neu, um Online-Funktionen zu nutzen.", "Offline spielen"),
            ("Нет подключения к интернету", "Подключитесь к Wi-Fi или мобильному интернету и перезапустите игру, чтобы пользоваться онлайн-функциями.", "Играть офлайн")
        };

        void Awake()
        {
#if !UNITY_EDITOR
            HeartOfTheRain.App.Profile.DailyGiftLaunchPolicy.RecordFirstOpen();
#endif
            Application.targetFrameRate=60;
            StartupMilestones99.Mark("launch_awake");
            DontDestroyOnLoad(gameObject);
            var root=Node("Launch Canvas",transform);canvas=root.gameObject.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32760;canvas.referencePixelsPerUnit=100;
#if UNITY_2022_3_OR_NEWER
            canvas.vertexColorAlwaysGammaSpace=true;
#endif
            root.gameObject.AddComponent<GraphicRaycaster>();
            var matte=Node("Launch matte and input shield",root);matte.anchorMin=Vector2.zero;matte.anchorMax=Vector2.one;matte.sizeDelta=Vector2.zero;
            matte.gameObject.AddComponent<Image>().color=new Color(.035f,.085f,.16f,1);
            art=Node("Opening artwork",root).gameObject.AddComponent<RawImage>();art.texture=keyArt;art.raycastTarget=false;
            logo=Node("Golden Heart logo",root).gameObject.AddComponent<RawImage>();logo.texture=logoRussian?logoRussian:logoEnglish;logo.raycastTarget=false;
            footer=Node("Loading footer",root).gameObject.AddComponent<Image>();footer.color=Color.clear;footer.raycastTarget=false;
            track=Skin("Loading track",root,loadingTrack);
            fillArea=Node("Loading fill area",track.transform);fillArea.anchorMin=Vector2.zero;fillArea.anchorMax=Vector2.one;
            fill=Skin("Actual loading progress",fillArea,loadingFill);
            outline=Skin("Loading frame",track.transform,loadingFrame);outline.rectTransform.anchorMin=Vector2.zero;outline.rectTransform.anchorMax=Vector2.one;outline.rectTransform.offsetMin=outline.rectTransform.offsetMax=Vector2.zero;
            status=Node("Loading status",root).gameObject.AddComponent<Text>();status.font=font;status.alignment=TextAnchor.MiddleCenter;status.color=new Color(1,.96f,.85f);status.raycastTarget=false;
            status.resizeTextForBestFit=true;status.resizeTextMinSize=10;status.resizeTextMaxSize=28;
            status.horizontalOverflow=HorizontalWrapMode.Wrap;status.verticalOverflow=VerticalWrapMode.Truncate;
            var shadow=status.gameObject.AddComponent<Outline>();shadow.effectColor=new Color(0,.025f,.07f,.9f);shadow.effectDistance=new Vector2(1,-1);
            Reflow();SetProgress(0);
            StartupMilestones99.Mark("launch_ui_created");
            StartCoroutine(TraceSubmittedLaunchFrame());
        }

        IEnumerator Start()
        {
#if UNITY_EDITOR
            if(HoldForReview)yield break;
#endif
            // Render the supplied artwork before starting scene IO; no branding timer.
            yield return null;
            StartupMilestones99.Mark("begin_game_scene_load");
            AsyncOperation operation=BeginLoad();
            if(operation==null)yield break;
            while(!operation.isDone){SetProgress(Mathf.Min(.9f,operation.progress));yield return null;}
            StartupMilestones99.Mark("game_scene_loaded");
            // FirstStart yields once while Home/profile initialization runs. Do not
            // dismiss the shield during that frame or manufacture 100% readiness.
            float deadline=Time.realtimeSinceStartup+30;
            string readyRoute="route_unknown";
            HomePage readyHome=null;
            while(true)
            {
                var first=FindFirstObjectByType<FirstStartPage>();
                if(first&&first.Failed){Fail();yield break;}
                if(first&&first.Initialized)
                {
                    var home=first.home;
                    if(home&&(first.IsVisible||home.PresentationVisible)){
                        readyRoute=first.IsVisible?"route_tutorial":"route_home";
                        if(!first.IsVisible)readyHome=home;
                        break;
                    }
                }
                if(Time.realtimeSinceStartup>deadline){Fail();yield break;}
                yield return null;
            }
            SetProgress(1);yield return null;
            var reachability=Application.internetReachability;
#if UNITY_EDITOR
            reachability=ReachabilityForReview??reachability;
#endif
            if(reachability==NetworkReachability.NotReachable)
            {
                var events=EventSystem.current;
                var priorSelection=events?events.currentSelectedGameObject:null;
                ShowOfflineNotice();
                if(events)events.SetSelectedGameObject(offlineContinue.gameObject);
                while(!offlineAcknowledged)yield return null;
                if(events)events.SetSelectedGameObject(priorSelection&&priorSelection.activeInHierarchy?priorSelection:null);
            }
            if(readyHome&&readyHome.TryGetComponent<HeartOfTheRain.App.Profile.DailyGiftPage>(out var dailyGift))
                yield return dailyGift.PrepareStartupOffer();
            StartupMilestones99.Mark(readyRoute);
            finishing=true;ReleaseArtwork();Destroy(gameObject);
        }
        IEnumerator TraceSubmittedLaunchFrame()
        {
            // The first frame is still in the render and present queue at its end of frame.
            // Removing the native cover then exposed one to two grey or black frames.
            yield return new WaitForEndOfFrame();yield return null;yield return null;yield return new WaitForEndOfFrame();
            StartupMilestones99.SubmitLogoFrame();
        }

        AsyncOperation BeginLoad()
        {
            try
            {
                if(!Application.CanStreamedLevelBeLoaded(GameScenePath))throw new InvalidOperationException("Game scene is missing from the build.");
                return SceneManager.LoadSceneAsync(GameScenePath,LoadSceneMode.Single);
            }
            catch(Exception e){Debug.LogError("Launch failed: "+e.Message,this);Fail();return null;}
        }
        void Fail(){failed=true;track.gameObject.SetActive(false);RefreshText();}
        void SetProgress(float value)
        {
            Progress=Mathf.Max(Progress,Mathf.Clamp01(value));
            if(fill){fill.gameObject.SetActive(Progress>0);var r=fill.rectTransform;r.anchorMin=Vector2.zero;r.anchorMax=new Vector2(Progress,1);r.offsetMin=r.offsetMax=Vector2.zero;}
        }
        void RefreshText()
        {
            locale=GameLocale.Current;
            int language=GameLocale.Valid(locale)?locale:0;
            if(status)status.text=(failed?Error:Loading)[language];
            if(logo)logo.texture=logoRussian?logoRussian:logoEnglish;
            if(!offlinePanel)return;
            var text=Offline[language];
            offlineTitle.text=text.title;
            offlineBody.text=text.body;
            offlineAction.text=text.action;
        }
        void Update()
        {
            if(dimensions.x!=Screen.width||dimensions.y!=Screen.height||safe!=Screen.safeArea)Reflow();
            if(locale!=GameLocale.Current)RefreshText();
        }
        public void Reflow()
        {
            if(!canvas)return;dimensions=new Vector2Int(Screen.width,Screen.height);safe=Screen.safeArea;
            var f=LaunchLayout.Build(Screen.width,Screen.height,safe);
            Place(art.rectTransform,f.art);art.uvRect=f.uv;Place(logo.rectTransform,f.logo);
            Place(footer.rectTransform,f.footer);Place(track.rectTransform,f.track);Place(status.rectTransform,f.status);
            // Four source pixels per reference unit; scale the complete 240x12
            // composition uniformly, including its inset and sliced round ends.
            float barScale=f.track.height/12f;
            fillArea.offsetMin=Vector2.one*barScale;fillArea.offsetMax=-Vector2.one*barScale;
            track.pixelsPerUnitMultiplier=fill.pixelsPerUnitMultiplier=outline.pixelsPerUnitMultiplier=1/barScale;
            status.fontSize=Mathf.Clamp(Mathf.RoundToInt(f.status.width*.055f),14,28);
            if(offlinePanel)
            {
                Rect area=safe.width>0&&safe.height>0?safe:new Rect(0,0,Screen.width,Screen.height);
                float width=Mathf.Min(area.width*.90f,area.height,620);
                float height=width*.56f;
                Place(offlinePanel,new Rect(area.center.x-width*.5f,area.center.y-height*.5f,width,height));
                Place(offlineTitle.rectTransform,new Rect(width*.08f,height*.74f,width*.84f,height*.19f));
                Place(offlineBody.rectTransform,new Rect(width*.08f,height*.33f,width*.84f,height*.39f));
                Place(offlineContinue.GetComponent<RectTransform>(),new Rect(width*.16f,height*.09f,width*.68f,height*.21f));
                offlineTitle.resizeTextMaxSize=Mathf.Max(10,Mathf.RoundToInt(width*.056f));
                offlineBody.resizeTextMaxSize=Mathf.Max(10,Mathf.RoundToInt(width*.047f));
                offlineAction.resizeTextMaxSize=Mathf.Max(10,Mathf.RoundToInt(width*.050f));
            }
            RefreshText();
        }
        void ShowOfflineNotice()
        {
            track.gameObject.SetActive(false);
            status.gameObject.SetActive(false);
            var shade=Node("Offline launch input shield",canvas.transform);
            shade.anchorMax=Vector2.one;
            shade.sizeDelta=Vector2.zero;
            shade.gameObject.AddComponent<Image>().color=new Color(.035f,.085f,.16f,.7f);
            offlinePanel=Node("Offline launch notice",shade);
            var plate=offlinePanel.gameObject.AddComponent<Image>();
            plate.color=new Color(1,.96f,.85f);
            var trim=offlinePanel.gameObject.AddComponent<Outline>();
            trim.effectColor=new Color(.72f,.48f,.19f);
            trim.effectDistance=new Vector2(2,-2);
            var ink=new Color(.045f,.13f,.22f);
            offlineTitle=OfflineText("Offline launch title",offlinePanel,ink,true);
            offlineBody=OfflineText("Offline launch instructions",offlinePanel,ink,false);
            var button=Node("Play offline",offlinePanel);
            var face=button.gameObject.AddComponent<Image>();
            face.color=new Color(.045f,.36f,.62f);
            offlineContinue=button.gameObject.AddComponent<Button>();
            offlineContinue.targetGraphic=face;
            offlineContinue.navigation=new Navigation{mode=Navigation.Mode.None};
            offlineContinue.onClick.AddListener(()=>offlineAcknowledged=true);
            offlineAction=OfflineText("Play offline label",button,Color.white,true);
            var label=offlineAction.rectTransform;
            label.anchorMax=Vector2.one;
            label.offsetMin=new Vector2(8,0);
            label.offsetMax=new Vector2(-8,0);
            Reflow();
        }
        Text OfflineText(string name,Transform parent,Color color,bool bold)
        {
            var text=Node(name,parent).gameObject.AddComponent<Text>();
            text.font=font;
            text.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            text.color=color;
            text.alignment=TextAnchor.MiddleCenter;
            text.raycastTarget=false;
            text.supportRichText=false;
            text.resizeTextForBestFit=true;
            text.resizeTextMinSize=10;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;
            text.verticalOverflow=VerticalWrapMode.Truncate;
            return text;
        }
        void ReleaseArtwork()
        {
            if(art)art.texture=null;if(logo)logo.texture=null;
            var a=keyArt;var en=logoEnglish;var ru=logoRussian;keyArt=null;logoEnglish=logoRussian=null;
            if(a)Resources.UnloadAsset(a);if(en&&en!=a)Resources.UnloadAsset(en);if(ru&&ru!=a&&ru!=en)Resources.UnloadAsset(ru);
            var skins=new[]{loadingTrack,loadingFill,loadingFrame};track.sprite=fill.sprite=outline.sprite=null;loadingTrack=loadingFill=loadingFrame=null;
            foreach(var sprite in skins)if(sprite){var texture=sprite.texture;Resources.UnloadAsset(sprite);if(texture)Resources.UnloadAsset(texture);}
        }
        void OnDestroy()
        {
            // Editor review scenes share AssetDatabase objects. Only the completed
            // real load explicitly releases its private launch textures.
            if(!finishing){if(art)art.texture=null;if(logo)logo.texture=null;}
        }
        static RectTransform Node(string name,Transform parent){var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=Vector2.zero;return r;}
        static Image Skin(string name,Transform parent,Sprite sprite){var image=Node(name,parent).gameObject.AddComponent<Image>();image.sprite=sprite;image.color=Color.white;image.type=Image.Type.Sliced;image.raycastTarget=false;return image;}
        static void Place(RectTransform node,Rect r){node.anchorMin=node.anchorMax=node.pivot=Vector2.zero;node.anchoredPosition=r.position;node.sizeDelta=r.size;}
    }
}
