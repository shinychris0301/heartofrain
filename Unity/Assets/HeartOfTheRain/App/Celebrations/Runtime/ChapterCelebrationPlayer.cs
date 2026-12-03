using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.Branding.Fonts;
namespace HeartOfTheRain.App.Celebrations
{
    // Presentation only. Rewards and progression belong to LevelCompleteSession.
    public sealed class ChapterCelebrationPlayer:MonoBehaviour
    {
        CelebrationAssets assets;ChapterCelebrationArt chapter;HomePage home;
        Canvas canvas;CanvasScaler scaler;RectTransform safe,stage,caption;
        RawImage well,hook;Image halo;DariaCelebrationView daria;
        Text title,chapterName,range,speaker,copy,buttonText;Button close;
        RectTransform[] stars;Image[] starImages;bool refit;AudioSource music,completionSound;AudioListener ownedListener;
        Action closed;GameObject previousFocus;readonly CelebrationPlaybackSession playback=new CelebrationPlaybackSession();float elapsed=>playback.Elapsed;int locale=-1;
        bool focused=true,suspended;Vector2Int lastSize;Rect lastSafe;
        float lastScale;CelebrationGeometry geometry;
        OptionFFontRoles FontRoles=>assets&&assets.ui&&assets.ui.preLevel&&assets.ui.preLevel.home?assets.ui.preLevel.home.fontRoles:null;
        Font Fallback(Text t)=>t.name=="Story text"?assets.ui.preLevel.home.regularFont:assets.ui.preLevel.home.boldFont;
        void AssignFont(Text t,string value){
            var roles=FontRoles;Font candidate=roles?roles.ChapterCelebration(t.name):null;
            if(candidate)foreach(char c in value)if(!char.IsControl(c)&&!candidate.HasCharacter(c)){candidate=null;break;}
            t.font=candidate?candidate:Fallback(t);
        }
        static int closedFrame=-1;
        public static bool ConsumedInputThisFrame=>closedFrame==Time.frameCount;
        public bool IsVisible=>canvas&&canvas.gameObject.activeSelf;
        public static bool IsPlaying(HomePage home)
        {var p=home?home.GetComponent<ChapterCelebrationPlayer>():null;return p&&p.IsVisible;}
        public static bool Available(int chapter)
        {var a=CelebrationAssets.Load();var c=a?a.Chapter(chapter):null;return c!=null&&c.restoration&&c.hook&&a.ui&&c.speakers?.Length==3&&c.captions?.Length==3;}
        public static bool TryPlay(HomePage home,int chapter,Action after)
        {
            if(!home||!Available(chapter)||IsPlaying(home))return false;
            var p=home.GetComponent<ChapterCelebrationPlayer>();if(!p)p=home.gameObject.AddComponent<ChapterCelebrationPlayer>();
            p.home=home;p.assets=CelebrationAssets.Load();p.chapter=p.assets.Chapter(chapter);p.closed=after;
            p.playback.Open();p.locale=-1;p.previousFocus=EventSystem.current?EventSystem.current.currentSelectedGameObject:null;
            if(!p.canvas)p.Build();p.canvas.gameObject.SetActive(true);p.Reflow();p.Sample();
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(p.close.gameObject);
            p.PlayMusic();p.PlayCompletionSound();return true;
        }
        void Build()
        {
            var root=Rect("Chapter celebration",transform);canvas=root.gameObject.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=260;
#if UNITY_2022_3_OR_NEWER
            canvas.vertexColorAlwaysGammaSpace=true;
#endif
            scaler=root.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;
            root.gameObject.AddComponent<GraphicRaycaster>();
            var matte=Rect("Input shield",root);matte.anchorMin=Vector2.zero;matte.anchorMax=Vector2.one;matte.offsetMin=matte.offsetMax=Vector2.zero;
            var block=matte.gameObject.AddComponent<Image>();block.color=new Color(.035f,.075f,.12f);block.raycastTarget=true;
            stage=Rect("Story stage",root);stage.gameObject.AddComponent<RectMask2D>();
            well=Raw("Restored well",stage);hook=Raw("Golden Heart courtyard",stage);
            Stretch(well.rectTransform);Stretch(hook.rectTransform);
            safe=Rect("Safe area",root);safe.gameObject.AddComponent<RectMask2D>();
            var dr=Rect("Animated Daria",safe);daria=dr.gameObject.AddComponent<DariaCelebrationView>();daria.Configure(assets);
            stars=new RectTransform[12];starImages=new Image[12];
            for(int i=0;i<stars.Length;i++){var s=Sprite("Celebration mote "+i,safe,assets.ui.Find("RewardStar_R2"),false);stars[i]=s.rectTransform;starImages[i]=s;}
            var plaque=Sprite("Chapter plaque",safe,assets.ui.Find("R4_Chapter"),false);plaque.name="Chapter plaque";
            title=Label("Chapter title",safe,24,Color.white);chapterName=Label("Chapter name",safe,16,new Color(1,.94f,.80f));range=Label("Chapter range",safe,12,new Color(1,.88f,.64f));
            // This centered, single-line heading has its own plaque row. At fractional
            // Android canvas scales TextGenerator can discard an otherwise fitted line.
            title.verticalOverflow=VerticalWrapMode.Overflow;
            caption=Rect("Story caption",safe);var panel=Sprite("Caption well",caption,assets.ui.Find("LC_RewardWell"),true);Stretch(panel.rectTransform);
            speaker=Label("Speaker",caption,14,new Color(.53f,.38f,.16f));
            copy=Label("Story text",caption,17,new Color(.09f,.20f,.30f));copy.horizontalOverflow=HorizontalWrapMode.Wrap;
            var br=Rect("Continue",safe);var bi=br.gameObject.AddComponent<Image>();bi.sprite=assets.ui.Find("R4_Start");bi.preserveAspect=false;
            close=br.gameObject.AddComponent<Button>();close.targetGraphic=bi;close.onClick.AddListener(Finish);
            buttonText=Label("Continue text",br,22,Color.white);Stretch(buttonText.rectTransform);
        }
        void Reflow()
        {
            var sr=Screen.safeArea;if(sr.width<=0||sr.height<=0)sr=new Rect(0,0,Screen.width,Screen.height);
            float scale=Mathf.Min(home.CurrentUIScale,Mathf.Max(.25f,sr.width/320),Mathf.Max(.25f,sr.height/320));
            scaler.scaleFactor=canvas.scaleFactor=scale;
            geometry=CelebrationGeometry.Build(sr.width/scale,sr.height/scale);var g=geometry;
            float safeX=sr.x/scale,safeY=(Screen.height-sr.yMax)/scale;
            Place(safe,safeX,safeY,g.width,g.height);
            if(g.landscape)
                Place(stage,safeX+g.stageX,safeY+g.stageY,g.stageW,g.stageH);
            else
                Place(stage,0,0,Screen.width/scale,Screen.height/scale);
            well.texture=chapter.restoration.texture;hook.texture=chapter.hook.texture;
            Place((RectTransform)daria.transform,g.dariaX,g.dariaY,g.dariaSize,g.dariaSize);
            float plaqueW=g.landscape?g.captionW:Math.Min(360,g.width-28),plaqueX=g.landscape?g.captionX:(g.width-plaqueW)/2;
            float plaqueTop=CelebrationGeometry.PlaqueTop;
            float plaqueHeight=g.landscape?96:CelebrationGeometry.PortraitPlaqueHeight;
            float plaqueScale=plaqueHeight/96;
            Place((RectTransform)safe.Find("Chapter plaque"),plaqueX,plaqueTop,plaqueW,plaqueHeight);
            // The raised gold crest overlaps the plaque's upper text inset. Keep
            // the three lines visually centered within the usable blue area.
            Place(title.rectTransform,plaqueX+18,plaqueTop+18*plaqueScale,plaqueW-36,30*plaqueScale);
            Place(chapterName.rectTransform,plaqueX+18,plaqueTop+43*plaqueScale,plaqueW-36,24*plaqueScale);
            Place(range.rectTransform,plaqueX+18,plaqueTop+68*plaqueScale,plaqueW-36,20*plaqueScale);
            Place(caption,g.captionX,g.captionY,g.captionW,g.captionH);
            Place(speaker.rectTransform,16,g.landscape?12:8,g.captionW-32,g.landscape?22:18);
            float storyTop=g.landscape?38:29;
            float storyHeight=g.buttonY-g.captionY-storyTop-(g.landscape?7:2);
            Place(copy.rectTransform,18,storyTop,g.captionW-36,storyHeight);
            Place(close.GetComponent<RectTransform>(),g.buttonX,g.buttonY,g.buttonW,g.buttonH);
            chapterName.text=StoryLocale.Title(chapter.chapter,chapter.title);AssignFont(chapterName,chapterName.text);Fit(chapterName);
            title.text=CelebrationText.Format("Chapter {0} complete",chapter.chapter);AssignFont(title,title.text);Fit(title);
            range.text=CelebrationText.Format("Levels {0}–{1}",CelebrationMotion.FirstLevel(chapter.chapter),CelebrationMotion.LastLevel(chapter.chapter));AssignFont(range,range.text);
            lastSize=new Vector2Int(Screen.width,Screen.height);lastSafe=Screen.safeArea;lastScale=home.CurrentUIScale;locale=GameLocale.Revision;refit=true;
        }
        // Labels are regenerated only when their text or geometry changes, not
        // every frame of the 9 s cinematic.
        void SetText(Text t,string value){if(!refit&&t.text==value)return;t.text=value;AssignFont(t,value);Fit(t);}
        void Update()
        {
            if(!IsVisible)return;
            if(lastSize.x!=Screen.width||lastSize.y!=Screen.height||lastSafe!=Screen.safeArea||lastScale!=home.CurrentUIScale||locale!=GameLocale.Revision)Reflow();
            playback.Advance(Time.unscaledDeltaTime,focused&&!suspended);
            Sample();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            bool back=UnityEngine.InputSystem.Keyboard.current!=null&&UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            bool back=Input.GetKeyDown(KeyCode.Escape);
#endif
            if(back)Finish();
            if(music)music.volume=.14f*Mathf.Clamp01((CelebrationMotion.FinaleDuration-elapsed)/1.2f);
        }
        void Sample()
        {
            bool reduced=home.State.reduceMotion;var g=geometry;var pose=CelebrationMotion.Finale(elapsed,reduced);int beat=pose.beat;
            float mix=pose.mix;
            // Separate the live portrait from the figures in the illustration.
            well.color=g.landscape?Color.white:Color.Lerp(Color.white,new Color(.47f,.55f,.59f),pose.dariaAlpha);
            hook.color=new Color(1,1,1,mix);
            var stageSize=stage.rect.size;
            well.uvRect=Cover(well.texture,stageSize.x,stageSize.y,pose.wellZoom);
            hook.uvRect=Cover(hook.texture,stageSize.x,stageSize.y,pose.hookZoom);
            daria.Sample(Mathf.Max(0,elapsed-2.4f),0,reduced,pose.dariaAlpha);
            SetText(speaker,CelebrationText.T(chapter.speakers[beat]));
            string story=CelebrationText.T(chapter.captions[Mathf.Min(beat,chapter.captions.Length-1)]);
            if(refit||copy.text!=story){copy.text=story;AssignFont(copy,story);copy.fontSize=17;while(copy.fontSize>12&&copy.preferredHeight>copy.rectTransform.rect.height)copy.fontSize--;}
            SetText(buttonText,CelebrationText.T(elapsed>=CelebrationMotion.FinaleDuration?"Continue":"Skip"));refit=false;
            for(int i=0;i<stars.Length;i++)
            {
                float phase=(elapsed*.28f+i*.173f)%1;float x=g.stageW*(.08f+.84f*((i*.618f)%1));float y=g.stageH*(.25f+.53f*(1-phase));
                float size=5+i%4;Place(stars[i],x,y,size,size);stars[i].localRotation=Quaternion.Euler(0,0,elapsed*24+i*39);
                starImages[i].color=new Color(1,.91f,.68f,reduced?0:Mathf.Sin(phase*Mathf.PI)*.65f*(1-mix));
            }
        }
        static Rect Cover(Texture t,float w,float h,float zoom)
        {
            float scale=Mathf.Max(w/t.width,h/t.height)*zoom,fx=w/(t.width*scale),fy=h/(t.height*scale);
            return new Rect((1-fx)*.5f,(1-fy)*.68f,fx,fy);
        }
        void PlayMusic()
        {
            if(!assets.music)return;if(!music){music=gameObject.AddComponent<AudioSource>();music.playOnAwake=false;music.spatialBlend=0;}
            EnsureListener();
            music.clip=assets.music;music.loop=false;music.volume=.14f;music.mute=PlayerPrefs.GetInt("HeartOfTheRain.Settings.v1.music",1)==0;music.Play();
        }
        void PlayCompletionSound()
        {
            if(PlayerPrefs.GetInt("HeartOfTheRain.Settings.v1.sound",1)==0)return;
            var victory=M68CelebrationAssets.Load();if(!victory||!victory.sound)return;
            if(!completionSound){completionSound=gameObject.AddComponent<AudioSource>();completionSound.playOnAwake=false;completionSound.spatialBlend=0;completionSound.volume=.60f;}
            EnsureListener();completionSound.clip=victory.sound;completionSound.Play();
        }
        void EnsureListener()
        {
            foreach(var listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if(listener.isActiveAndEnabled)return;
            ownedListener=gameObject.AddComponent<AudioListener>();
        }
        public void Finish()
        {
            if(!IsVisible||!playback.Close())return;closedFrame=Time.frameCount;
            if(music)music.Stop();if(completionSound)completionSound.Stop();
            if(ownedListener){Destroy(ownedListener);ownedListener=null;}
            // Complete the Home handoff while the cinematic still covers gameplay.
            var callback=closed;closed=null;
            try{callback?.Invoke();}
            finally{
                if(canvas)canvas.gameObject.SetActive(false);
                if(EventSystem.current&&previousFocus&&previousFocus.activeInHierarchy)EventSystem.current.SetSelectedGameObject(previousFocus);
            }
        }
        public void Cancel(){closed=null;Finish();}
        void OnApplicationPause(bool value){suspended=value;AudioFocus();}
        void OnApplicationFocus(bool value){focused=value;AudioFocus();}
        void AudioFocus(){if(suspended||!focused){if(music)music.Pause();if(completionSound)completionSound.Pause();}else if(IsVisible){if(music)music.UnPause();if(completionSound)completionSound.UnPause();}}
        void OnDestroy(){playback.Close();closed=null;if(music)music.Stop();if(completionSound)completionSound.Stop();if(ownedListener)Destroy(ownedListener);}
        Text Label(string name,Transform parent,int size,Color color)
        {var t=Rect(name,parent).gameObject.AddComponent<Text>();AssignFont(t,"");t.fontSize=size;t.color=color;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;t.supportRichText=false;t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Truncate;return t;}
        static void Fit(Text t){int start=t.name=="Chapter title"?24:t.name=="Continue text"?22:t.name=="Chapter name"?16:14;t.fontSize=start;LabelFit.Apply(t,t.rectTransform.rect.width-12,t.rectTransform.rect.height,11);}
        static RawImage Raw(string name,Transform parent){var r=Rect(name,parent).gameObject.AddComponent<RawImage>();r.raycastTarget=false;return r;}
        static Image Sprite(string name,Transform parent,Sprite sprite,bool sliced){var im=Rect(name,parent).gameObject.AddComponent<Image>();im.sprite=sprite;im.type=sliced?Image.Type.Sliced:Image.Type.Simple;im.pixelsPerUnitMultiplier=sliced?4:1;im.raycastTarget=false;return im;}
        static RectTransform Rect(string name,Transform parent){var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(parent,false);return (RectTransform)g.transform;}
        static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
        static void Place(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
    }
}
