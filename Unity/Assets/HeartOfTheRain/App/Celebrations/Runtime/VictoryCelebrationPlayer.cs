using System;
using HeartOfTheRain.Branding.Fonts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using HeartOfTheRain.App.Home;
namespace HeartOfTheRain.App.Celebrations
{
    // Presentation only. Model settlement precedes playback; finish/skip never grant.
    public sealed class VictoryCelebrationPlayer:MonoBehaviour
    {
        HomePage home;M68CelebrationAssets data;Canvas canvas;CanvasScaler scaler;
        RectTransform safe,actor;DariaCelebrationView daria;Image shade;RawImage halo;RawImage[] particles;
        DariyaFeatheredPoseImage portrait;
        TextMeshProUGUI title;
        static int nextPortrait;
        M68Particle[] particleSamples;
        RawImage crystalGlow,palmLight,crystalContact,crystal;
        readonly RawImage[] crystalGlints=new RawImage[3];
        readonly Vector4[] gripPoints=new Vector4[16];
        static readonly int GripCount=Shader.PropertyToID("_GripCount"),GripPoints=Shader.PropertyToID("_GripPoints");
        Material gripMaterial;
        Rect screenInSafe;
        Button input;AudioSource sound;AudioListener ownedListener;Action complete,covered;GameObject previousFocus;
        readonly CelebrationFrameTiming timing=new CelebrationFrameTiming();
        public CelebrationTimingReport LastTiming=>timing.Report;
        readonly VictoryPlaybackSession clock=new VictoryPlaybackSession();
        bool focused=true,suspended,soundStarted,soundTail,skipping;float skipTime;Vector2Int lastSize;Rect lastSafe;float lastScale;
        VictoryGeometry geometry;static int closedFrame=-1;
        public static bool ConsumedInputThisFrame=>closedFrame==Time.frameCount;
        public bool IsVisible=>canvas&&canvas.gameObject.activeSelf;
        public static bool IsPlaying(HomePage h){var p=h?h.GetComponent<VictoryCelebrationPlayer>():null;return p&&p.IsVisible;}
        public static bool HasSoundTail(HomePage h){var p=h?h.GetComponent<VictoryCelebrationPlayer>():null;return p&&p.soundTail;}
        float UIScale=>home?home.CurrentUIScale:Mathf.Max(.25f,Screen.safeArea.width/430f);
        public static bool TryPlay(HomePage h,int level,Action after,Action onCovered=null)=>h&&PlayOn(h.gameObject,h,h.State.reduceMotion,after,onCovered);
        public static bool TryPlayStandalone(MonoBehaviour owner,int level,Action after)=>owner&&PlayOn(owner.gameObject,null,false,after,null);
        static bool PlayOn(GameObject owner,HomePage h,bool reduced,Action after,Action onCovered)
        {
            var a=M68CelebrationAssets.Load();if(!a)return false;
            var p=owner.GetComponent<VictoryCelebrationPlayer>();if(p&&p.IsVisible)return false;if(!p)p=owner.AddComponent<VictoryCelebrationPlayer>();
            p.StopSound();p.home=h;p.data=a;p.complete=after;p.covered=onCovered;p.clock.Open(reduced);p.timing.Reset();p.soundStarted=false;p.skipping=false;p.skipTime=0;
            p.previousFocus=EventSystem.current?EventSystem.current.currentSelectedGameObject:null;
            if(!p.canvas)p.Build();
            p.title.text=CelebrationText.T("Congratulations");
            p.SelectPortrait();p.canvas.gameObject.SetActive(true);p.Reflow();p.Sample();
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(p.input.gameObject);return true;
        }
        void Build()
        {
            var root=Rect("Victory animation",transform);canvas=root.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=260;
            canvas.vertexColorAlwaysGammaSpace=true;scaler=root.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;root.gameObject.AddComponent<GraphicRaycaster>();
            shade=Rect("Tap to skip animation",root).gameObject.AddComponent<Image>();Stretch(shade.rectTransform);shade.raycastTarget=true;
            input=shade.gameObject.AddComponent<Button>();input.targetGraphic=shade;input.transition=Selectable.Transition.None;input.onClick.AddListener(Skip);
            safe=Rect("Safe area",root);safe.gameObject.AddComponent<RectMask2D>();
            halo=Art("M68 warm light",safe,data.halo);particles=new RawImage[data.Design.seeds.Length];
            particleSamples=new M68Particle[particles.Length];
            foreach(var seed in data.Design.seeds)
            {
                var particle=Art("M68 particle "+seed.id,safe,seed.star?data.star:Texture2D.whiteTexture);
                particle.maskable=!data.Design.full_screen_particles;
                particles[seed.id]=particle;
            }
            actor=Rect("Daria",safe);daria=actor.gameObject.AddComponent<DariaCelebrationView>();daria.Configure((CelebrationAssets)null);
            crystalGlow=Art("Dariya crystal glow",actor,data.crystalGlow);
            palmLight=Art("Dariya palm light",actor,data.crystalGlow);
            crystalContact=Art("Dariya crystal contact",actor,data.crystalContact);
            crystal=Art("Dariya crystal",actor,data.crystal);
            if(data.crystalGrip){gripMaterial=new Material(data.crystalGrip);crystal.material=gripMaterial;}
            for(int i=0;i<crystalGlints.Length;i++) crystalGlints[i]=Art("Dariya facet glint "+i,actor,data.crystalGlint);
            portrait=Rect("Dariya victory portrait",safe).gameObject.AddComponent<DariyaFeatheredPoseImage>();
            portrait.raycastTarget=false;
            title=Rect("Victory congratulations",safe).gameObject.AddComponent<TextMeshProUGUI>();
            if(data.victoryTitleFont)title.font=data.victoryTitleFont;
            title.enableVertexGradient=true;
            var warmGold=new Color32(232,216,179,255);
            title.colorGradient=new VertexGradient(Color.white,Color.white,warmGold,warmGold);
            title.alignment=TextAlignmentOptions.Center;
            title.enableAutoSizing=true;
            OptionFFontRoles.SetNoWrap(title);
            title.richText=false;
            title.raycastTarget=false;
            sound=gameObject.AddComponent<AudioSource>();sound.playOnAwake=false;sound.spatialBlend=0;sound.volume=.60f;sound.clip=data.sound;
        }
        void SelectPortrait()
        {
            portrait.texture=null;
            var poses=data.victoryPortraits;
            if(poses!=null)
            {
                for(int offset=0;offset<poses.Length;offset++)
                {
                    int index=(nextPortrait+offset)%poses.Length;
                    var choice=poses[index];
                    if(choice==null||string.IsNullOrEmpty(choice.resourcePath))continue;
                    var texture=Resources.Load<Texture2D>(choice.resourcePath);
                    if(!texture)continue;
                    portrait.texture=texture;
                    portrait.rectTransform.pivot=choice.pivot;
                    nextPortrait=(index+1)%poses.Length;
                    break;
                }
            }
            portrait.enabled=portrait.texture!=null;
            actor.gameObject.SetActive(!portrait.enabled);
        }
        void Reflow()
        {
            var sr=Screen.safeArea;if(sr.width<=0||sr.height<=0)sr=new Rect(0,0,Screen.width,Screen.height);
            float scale=Mathf.Max(.1f,Mathf.Min(UIScale,sr.width/320,sr.height/320));scaler.scaleFactor=canvas.scaleFactor=scale;
            geometry=VictoryGeometry.Build(sr.width/scale,sr.height/scale);Place(safe,sr.x/scale,(Screen.height-sr.yMax)/scale,geometry.width,geometry.height);
            screenInSafe=new Rect(-sr.x/scale,(sr.yMax-Screen.height)/scale,Screen.width/scale,Screen.height/scale);
            var safeSize=new Vector2(geometry.width,geometry.height);
            float titleTop=geometry.height*.86f;
            if(portrait.texture)
            {
                var pivot=portrait.rectTransform.pivot;
                float portraitHeight=VictoryPortraitMotion.SettledSize(portrait.texture,safeSize,pivot).y;
                titleTop=geometry.height*.515f+portraitHeight*pivot.y;
            }
            Place(title.rectTransform,geometry.width*.06f,titleTop,geometry.width*.88f,geometry.height*.08f);
            float titleSize=Mathf.Min(geometry.width*.106f,geometry.height*.076f);
            title.fontSizeMin=titleSize*.58f;
            title.fontSizeMax=titleSize;
            title.fontSize=titleSize;
            Place(actor,geometry.x,geometry.y,geometry.size,geometry.size);lastSize=new Vector2Int(Screen.width,Screen.height);lastSafe=Screen.safeArea;lastScale=UIScale;
        }
        void Update()
        {
            if(!IsVisible){if(soundTail&&focused&&!suspended&&!sound.isPlaying)StopSound();return;}
            if(lastSize.x!=Screen.width||lastSize.y!=Screen.height||lastSafe!=Screen.safeArea||lastScale!=UIScale)Reflow();
            bool active=focused&&!suspended;timing.Record(Time.unscaledDeltaTime,active);clock.Advance(Time.unscaledDeltaTime,active);if(skipping&&active)skipTime+=Time.unscaledDeltaTime;
            if(!soundStarted&&clock.Elapsed>=.18f){soundStarted=true;if(PlayerPrefs.GetInt("HeartOfTheRain.Settings.v1.sound",1)!=0&&data.sound){if(FindObjectsByType<AudioListener>(UnityEngine.FindObjectsSortMode.InstanceID).Length==0)ownedListener=gameObject.AddComponent<AudioListener>();sound.Play();}}
            Sample();if(covered!=null&&shade.color.a>=.95f)RevealUnderlay();
            if(clock.Finished||skipping&&skipTime>=.18f){Finish(!skipping&&home);return;}
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            bool back=UnityEngine.InputSystem.Keyboard.current!=null&&UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            bool back=Input.GetKeyDown(KeyCode.Escape);
#endif
            if(back)Skip();
        }
        void Sample()
        {
            float t=clock.Reduced?clock.Elapsed:VictoryMotion.ClipTime(clock.Elapsed);
            float fade=skipping?1-Mathf.SmoothStep(0,1,skipTime/.18f):1;var g=geometry;var sample=data.Effects.samples[M68CelebrationAssets.Frame(t)];
            float stillAlpha=Mathf.Clamp01(t/.18f)*(1-Mathf.Clamp01((t-1.68f)/.2f));
            float dim=(clock.Reduced?.96f*stillAlpha:sample.scrim_alpha)*fade;
            if(QualitySettings.activeColorSpace==ColorSpace.Linear)dim=1-Mathf.GammaToLinearSpace(1-dim);shade.color=new Color(0,0,0,dim);input.interactable=clock.CanSkip&&!skipping;
            halo.enabled=!clock.Reduced;
            float hs=g.size*sample.halo_size;Place(halo.rectTransform,g.x+g.size*sample.halo_center[0]-hs/2,g.y+g.size*sample.halo_center[1]-hs/2,hs,hs);halo.color=new Color(1,1,1,sample.halo_alpha*fade);halo.rectTransform.localRotation=Quaternion.Euler(0,0,sample.halo_angle);
            Array.Clear(particleSamples,0,particleSamples.Length);
            if(!clock.Reduced)foreach(var v in sample.particles)particleSamples[v.id]=v;
            var bounds=data.Design.full_screen_particles?screenInSafe:new Rect(g.x,g.y,g.size,g.size);
            for(int i=0;i<particles.Length;i++)
            {
                var color=data.Design.seeds[i].star&&!data.Design.full_screen_particles?Color.white:data.Colors[i];
                SampleLayer(particles[i],particleSamples[i],bounds,fade,color);
            }
            float portraitAlpha=clock.Reduced?stillAlpha:data.Clip.samples[M68CelebrationAssets.Frame(t)].opacity;
            float titleReveal=clock.Reduced?1f:Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.72f,1.14f,clock.Elapsed));
            title.alpha=portraitAlpha*titleReveal*fade;
            if(portrait.enabled)
            {
                float motionTime=clock.Reduced?VictoryPortraitMotion.EntranceSeconds:clock.Elapsed;
                VictoryPortraitMotion.Apply(portrait,new Vector2(g.width,g.height),portrait.rectTransform.pivot,motionTime,portraitAlpha*fade);
                return;
            }
            daria.SampleLevel(t,clock.Reduced,fade);
            if(clock.Reduced)
            {
                var design=data.Design;
                SampleCrystal(design.reduced_motion_gemstone,design.reduced_motion_gemstone_shadow,design.reduced_motion_gemstone_lighting,stillAlpha*fade);
                return;
            }
            SampleCrystal(sample.gemstone,sample.gemstone_shadow,sample.gemstone_lighting,fade);
        }
        void SampleCrystal(M68Particle jewel,M68Particle contact,M68CrystalLight light,float fade)
        {
            var bounds=new Rect(0,0,geometry.size,geometry.size);
            SampleLayer(crystalGlow,light?.glow,bounds,fade,Color.white);
            SampleLayer(palmLight,light?.palm_light,bounds,fade,Color.white);
            SampleLayer(crystalContact,contact,bounds,fade,Color.white);
            SampleLayer(crystal,jewel,bounds,fade,Color.white);
            var glints=light?.glints;
            for(int i=0;i<crystalGlints.Length;i++)
                SampleLayer(crystalGlints[i],glints!=null&&i<glints.Length?glints[i]:null,bounds,fade,Color.white);
            if(!gripMaterial)return;
            var uv=light?.grip;
            int count=uv==null?0:Mathf.Min(uv.Length/2,gripPoints.Length);
            gripMaterial.SetFloat(GripCount,count);
            if(count<3)return;
            for(int i=0;i<count;i++) gripPoints[i]=new Vector4(uv[2*i],uv[2*i+1],0,0);
            gripMaterial.SetVectorArray(GripPoints,gripPoints);
        }
        static void SampleLayer(RawImage image,M68Particle sample,Rect bounds,float fade,Color color)
        {
            bool visible=sample!=null&&sample.opacity*fade>0f;
            image.enabled=visible;
            if(!visible)return;
            float width=Mathf.Min(bounds.width,bounds.height)*sample.size,height=width*sample.height_ratio;
            Place(image.rectTransform,bounds.x+bounds.width*sample.x-width/2,bounds.y+bounds.height*sample.y-height/2,width,height);
            image.rectTransform.localRotation=Quaternion.Euler(0,0,sample.angle);
            color.a=sample.opacity*fade;
            image.color=color;
        }
        public void Skip(){if(clock.CanSkip&&!skipping){skipping=true;skipTime=0;}}
        void RevealUnderlay(){var callback=covered;covered=null;callback?.Invoke();}
        public void Finish()=>Finish(false);
        void Finish(bool keepSound)
        {
            if(!IsVisible||!clock.Close())return;closedFrame=Time.frameCount;
            soundTail=keepSound&&sound&&sound.isPlaying;
            if(!soundTail)StopSound();
            // Completion always hides gameplay before the overlay is removed,
            // even if playback ended before its opening scrim covered the board.
            covered=null;
            var done=complete;complete=null;
            try{done?.Invoke();}
            finally{
                if(canvas)canvas.gameObject.SetActive(false);
                if(portrait){portrait.enabled=false;portrait.texture=null;}
                if(EventSystem.current&&previousFocus&&previousFocus.activeInHierarchy)EventSystem.current.SetSelectedGameObject(previousFocus);
            }
        }
        public void Cancel(){complete=null;covered=null;StopSound();Finish();}
        void StopSound(){soundTail=false;if(sound)sound.Stop();if(ownedListener){Destroy(ownedListener);ownedListener=null;}}
        void OnApplicationFocus(bool value){focused=value;AudioFocus();}void OnApplicationPause(bool value){suspended=value;AudioFocus();}
        void AudioFocus(){if(!sound)return;if(!focused||suspended)sound.Pause();else if((IsVisible||soundTail)&&soundStarted)sound.UnPause();}
        void OnDestroy(){clock.Close();complete=null;covered=null;StopSound();if(gripMaterial)Destroy(gripMaterial);}
        static RectTransform Rect(string name,Transform parent){var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(parent,false);return (RectTransform)g.transform;}
        static RawImage Art(string name,Transform parent,Texture texture){var im=Rect(name,parent).gameObject.AddComponent<RawImage>();im.texture=texture;im.raycastTarget=false;return im;}
        static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
        static void Place(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x+w/2,-y-h/2);r.sizeDelta=new Vector2(w,h);}
    }
}
