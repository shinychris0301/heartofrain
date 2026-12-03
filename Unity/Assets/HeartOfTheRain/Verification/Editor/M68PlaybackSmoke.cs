#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using HeartOfTheRain.App.Celebrations;
using HeartOfTheRain.App.FirstStart;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.LevelComplete;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
namespace HeartOfTheRain.Verification
{
    [InitializeOnLoad] public static class M68PlaybackSmoke
    {
        const BindingFlags PrivateInstance=BindingFlags.NonPublic|BindingFlags.Instance;
        const string Key="HOTR.M68Smoke";static int phase,callbacks,handoffs;static bool callbackSawCover,handoffSawCover=true;static double at;static HomePage home;static VictoryCelebrationPlayer player;static float pausedAt;static readonly List<string> checks=new List<string>();
        static Vector2 reducedCenter,reducedSize;
        static readonly string[] VictoryTitles={"Congratulations","Felicidades","Félicitations","Glückwunsch","Поздравляем"};
        static bool expectingHomeRefreshError;static int homeRefreshErrors;
        static HeartOfTheRain.M46.M46AtlasBank sharedBank;static string sharedPath;static int warmers;
        [Serializable] class Report {public string status,utc,scope="Native Unity Play Mode for the six-portrait victory rotation, localized title, full duration, pause, skip, reduced motion, legacy fallback and Home handoffs.";public string[] checks;public string error;}
        static M68PlaybackSmoke(){if(SessionState.GetBool(Key,false)){EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}}
        static void Log(string text,string stack,LogType type){
            if(expectingHomeRefreshError&&type==LogType.Exception&&text.StartsWith("ArgumentNullException",StringComparison.Ordinal)&&text.Contains("next")){homeRefreshErrors++;return;}
            if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)Finish(text+"\n"+stack);
        }
        static System.Collections.IEnumerator Warm(){yield return sharedBank.Prewarm(new[]{sharedPath});warmers++;}
        static string CaptureFolder => Environment.GetEnvironmentVariable("HOTR_M68_SMOKE_CAPTURE");
        static M68VictoryPortrait[] Portraits => M68CelebrationAssets.Load().victoryPortraits;
        static Texture2D LoadPortrait(M68VictoryPortrait entry)=>Resources.Load<Texture2D>(entry.resourcePath);
        public static void Run()
        {
            if(!string.IsNullOrEmpty(CaptureFolder))
            {
                if(!Application.isBatchMode || !Path.GetFullPath(CaptureFolder).StartsWith("E:\\", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Run the portrait capture in a separate Unity batch process with an E: output.");
                DariyaPosePreview.SelectPortraitView();
                SessionState.SetBool(Key+".portrait",true);
            }
            SessionState.SetBool(Key,true);
            SessionState.SetFloat(Key+".start",(float)EditorApplication.timeSinceStartup);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var host=new GameObject("Isolated celebration Home").AddComponent<HomePage>();
            var setup=new SerializedObject(host);
            setup.FindProperty("assets").objectReferenceValue=AssetDatabase.LoadAssetAtPath<HomePageAssets>("Assets/HeartOfTheRain/App/Home/HomePageAssets.asset");
            setup.ApplyModifiedPropertiesWithoutUndo();
            EditorApplication.isPlaying=true;
        }
        static void Check(bool ok,string text){if(!ok)throw new Exception(text);checks.Add(text);}
        static VictoryPlaybackSession Clock=>(VictoryPlaybackSession)typeof(VictoryCelebrationPlayer).GetField("clock",PrivateInstance).GetValue(player);
        static MethodInfo SampleMethod=>typeof(VictoryCelebrationPlayer).GetMethod("Sample",PrivateInstance);
        static RawImage Effect(string name)=>Array.Find(player.GetComponentsInChildren<RawImage>(true),v=>v.name==name);
        static RawImage Portrait=>Effect("Dariya victory portrait");
        static TMP_Text Title=>Array.Find(player.GetComponentsInChildren<TMP_Text>(true),v=>v.name=="Victory congratulations");
        static bool Visible(Graphic image)=>image&&image.isActiveAndEnabled;
        static void Capture(string name)
        {
            if(string.IsNullOrEmpty(CaptureFolder))return;
            WithCaptureCamera(save=>save(name));
        }
        static void WithCaptureCamera(Action<Action<string>> capture)
        {
            int width=Screen.width,height=Screen.height;
            var canvas=Array.Find(player.GetComponentsInChildren<Canvas>(),item=>item.name=="Victory animation");
            Check(canvas&&canvas.name=="Victory animation","Capture uses the live celebration canvas");
            var mode=canvas.renderMode;var originalCamera=canvas.worldCamera;float distance=canvas.planeDistance;
            var camera=new GameObject("Celebration capture camera").AddComponent<Camera>();
            var target=new RenderTexture(width,height,24);
            var frame=new Texture2D(width,height,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            try{
                camera.enabled=false;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
                camera.targetTexture=target;
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
                capture(name=>SaveFrame(name,camera,target,frame));
            }finally{
                canvas.renderMode=mode;canvas.worldCamera=originalCamera;canvas.planeDistance=distance;
                RenderTexture.active=previous;camera.targetTexture=null;target.Release();
                UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(frame);UnityEngine.Object.DestroyImmediate(camera.gameObject);
            }
        }
        static void SaveFrame(string name,Camera camera,RenderTexture target,Texture2D frame)
        {
            var path=Path.Combine(CaptureFolder,name);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if(File.Exists(path))throw new IOException("Choose a new celebration capture folder: "+path);
            Canvas.ForceUpdateCanvases();camera.Render();
            RenderTexture.active=target;
            frame.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
            if(!name.StartsWith("Frames",StringComparison.Ordinal))
                Check(Array.Exists(frame.GetPixels32(),pixel=>pixel.r>160&&pixel.g>100),"Celebration renders lit artwork in "+name);
            File.WriteAllBytes(path,frame.EncodeToPNG());
        }
        static void VerifyPortraitCatalog()
        {
            var catalog=Portraits;
            Check(catalog!=null && catalog.Length==6,"The live victory asset references six portraits");
            var textures=new HashSet<Texture>();
            foreach(var entry in catalog)
            {
                var texture=LoadPortrait(entry);
                var importer=AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) as TextureImporter;
                Check(texture && importer && importer.DoesSourceTextureHaveAlpha() && textures.Add(texture),
                    "The catalog uses a distinct imported cutout with source alpha: "+texture);
            }
        }
        static void CheckPortraitFrame(int index,bool settled)
        {
            var entry=Portraits[index];
            var pose=Portrait;
            var texture=LoadPortrait(entry);
            Check(Visible(pose) && texture && pose.texture==texture && !pose.raycastTarget && !Visible(Effect("Dariya crystal")),
                "Only the selected victory portrait is visible: "+texture);
            var rect=pose.rectTransform;
            var safe=((RectTransform)rect.parent).rect.size;
            var center=rect.anchoredPosition;
            Check(Vector2.Distance(rect.pivot,entry.pivot)<.001f && safe.x>0 && safe.y>0 &&
                Mathf.Abs(center.x/safe.x-(settled?.5f:.3f))<.001f && Mathf.Abs(center.y/safe.y+.5f)<.001f,
                settled?"The visible portrait settles at safe-area center":"The entrance starts left of center");
            float width=rect.rect.width,height=rect.rect.height;
            Check(Mathf.Abs(width/height-(float)texture.width/texture.height)<.001f &&
                (settled?pose.color.a>.95f:pose.color.a<.01f),"Portrait keeps aspect ratio and the authored opacity envelope");
            if(DariyaPosePreview.HasPortraitFrameSize)
            {
                float fraction=width/safe.x;
                float originalWidth=settled?.86f:.52f;
                Check(Mathf.Abs(fraction-originalWidth*.8f)<.001f,
                    settled?"The settled pose is 20 percent smaller":"The opening pose is 20 percent smaller");
            }
            if(!settled)
                Check(Title && Title.alpha<.01f,"The congratulations title begins transparent");
            if(!settled)return;
            Check(center.x-width*rect.pivot.x>=-.01f && center.x+width*(1f-rect.pivot.x)<=safe.x+.01f &&
                -center.y-height*(1f-rect.pivot.y)>=-.01f && -center.y+height*rect.pivot.y<=safe.y+.01f,
                "The settled portrait fits without clipping");
            Canvas.ForceUpdateCanvases();
            var mesh=pose.canvasRenderer.GetMesh();
            var colors=mesh.colors32;
            Check(colors.Length>4 && colors[0].a==0 && colors[1].a==0 && colors[2].a>0 && colors[2].a<colors[colors.Length-1].a,
                "The dress edge fades on the live CanvasRenderer mesh");
            CheckCenteredTitle(rect);
        }
        static void CheckCenteredTitle(RectTransform portrait)
        {
            var title=Title;
            string expected=VictoryTitles[GameLocale.Current];
            Check(Visible(title) && !title.raycastTarget && title.alpha>.95f && title.text==expected,
                "The settled title displays "+expected+" in the active game language");
            var font=M68CelebrationAssets.Load().victoryTitleFont;
            var material=title.fontSharedMaterial;
            Check(font && title.font==font && font.faceInfo.familyName=="Lobster" &&
                material && material.shader && material.shader.name=="TextMeshPro/HOTR Bitmap Outline" &&
                material.mainTexture==font.atlasTexture && material.GetFloat("_OutlinePixels")>0f,
                "The settled title uses its dedicated Lobster face and hinted atlas outline");
            title.ForceMeshUpdate();
            bool glyphsMatch=title.textInfo.characterCount==expected.Length;
            for(int index=0;glyphsMatch&&index<expected.Length;index++)
            {
                var glyph=title.textInfo.characterInfo[index];
                glyphsMatch=glyph.isVisible && glyph.textElement!=null && glyph.textElement.unicode==expected[index];
            }
            Check(glyphsMatch && !title.isTextOverflowing,"The title renders every localized glyph without text overflow");

            var safe=(RectTransform)portrait.parent;
            var textBounds=title.textBounds;
            var lower=safe.InverseTransformPoint(title.rectTransform.TransformPoint(textBounds.min));
            var upper=safe.InverseTransformPoint(title.rectTransform.TransformPoint(textBounds.max));
            float portraitBottom=safe.InverseTransformPoint(portrait.TransformPoint(new Vector3(0f,portrait.rect.yMin))).y;
            float titleGap=portraitBottom-upper.y;
            float glyphCenter=(lower.x+upper.x)*.5f;
            Check(Mathf.Abs(glyphCenter-safe.rect.center.x)<=safe.rect.width*.02f &&
                lower.x>=safe.rect.xMin && upper.x<=safe.rect.xMax && lower.y>=safe.rect.yMin && titleGap>=-.5f,
                "The centered title is fully inside the safe area below the portrait");
            Check(titleGap<=safe.rect.height*.07f,"The title stays close below the settled portrait");
        }
        static void VerifyTitleLocales()
        {
            int previous=GameLocale.Current;
            var sample=SampleMethod;
            try
            {
                for(int index=0;index<VictoryTitles.Length;index++)
                {
                    GameLocale.Select(index);
                    Check(VictoryCelebrationPlayer.TryPlay(home,1,null),"Victory opens with the selected game language");
                    SampleAt(2.57f,sample);
                    CheckCenteredTitle(Portrait.rectTransform);
                    string locale=GameLocale.Codes[index];
                    if(locale=="en" || locale=="ru")Capture($"Congratulations_{locale.ToUpperInvariant()}.png");
                    player.Finish();
                }
            }
            finally
            {
                player.Finish();
                GameLocale.Select(previous);
            }
        }
        static void CheckOriginalEffects(float time)
        {
            var assets=M68CelebrationAssets.Load();
            var authored=assets.Effects.samples[M68CelebrationAssets.Frame(VictoryMotion.ClipTime(time))];
            var shade=Array.Find(player.GetComponentsInChildren<Image>(true),v=>v.name=="Tap to skip animation");
            var halo=Effect("M68 warm light");
            float dim=authored.scrim_alpha;
            if(QualitySettings.activeColorSpace==ColorSpace.Linear)dim=1f-Mathf.GammaToLinearSpace(1f-dim);
            Check(shade && shade.color.r==0f && shade.color.g==0f && shade.color.b==0f && Mathf.Approximately(shade.color.a,dim) &&
                Visible(halo) && halo.texture==assets.halo && Mathf.Approximately(halo.color.a,authored.halo_alpha),
                "The black scrim and warm light follow the original authored frames");
            var particles=Array.FindAll(player.GetComponentsInChildren<RawImage>(),v=>v.name.StartsWith("M68 particle",StringComparison.Ordinal));
            Check(particles.Length==110 && Array.TrueForAll(particles,v=>!v.maskable),"The 110 original stars can fill the screen");
            int visible=0;
            foreach(var particle in authored.particles)
            {
                if(particle.opacity<=0f)continue;
                var image=Effect("M68 particle "+particle.id);
                Check(Visible(image) && Mathf.Approximately(image.color.a,particle.opacity),"Original particle "+particle.id+" follows its authored opacity");
                visible++;
            }
            Check(visible>0,"The original particles render during the celebration");
        }
        static void SampleAt(float time,MethodInfo sample)
        {
            var clock=Clock;
            clock.Advance(time-clock.Elapsed,true);
            sample.Invoke(player,null);
        }
        static void VerifyRotation()
        {
            const float settledTime=2.57f;
            var sample=SampleMethod;
            int done=0;
            Texture first=null;
            var seen=new HashSet<Texture>();
            for(int cycle=0;cycle<=Portraits.Length;cycle++)
            {
                // Repeat the same level to demonstrate the rotation also applies on replays.
                Check(VictoryCelebrationPlayer.TryPlay(home,1,()=>done++),"Repeated victory opens through Home");
                var pose=Portrait;
                Check(Visible(pose) && pose.texture,"The repeated victory displays a portrait");
                int index=Array.FindIndex(Portraits,entry=>LoadPortrait(entry)==pose.texture);
                Check(index>=0,"The repeated victory selects a catalog portrait");
                CheckPortraitFrame(index,false);
                float startWidth=pose.rectTransform.rect.width;
                if(cycle==0)first=pose.texture;
                if(cycle<Portraits.Length)
                {
                    Check(seen.Add(pose.texture),"No portrait repeats before a full rotation: "+pose.texture.name);
                    if(index==0 && !string.IsNullOrEmpty(CaptureFolder))
                    {
                        WithCaptureCamera(save=>{
                            const int frameRate=30;
                            int frameCount=Mathf.RoundToInt(VictoryMotion.Duration*frameRate);
                            for(int frame=0;frame<frameCount;frame++)
                            {
                                SampleAt(frame/(float)frameRate,sample);
                                if(frame==77)
                                {
                                    CheckPortraitFrame(index,true);
                                    save("Pose01.png");
                                }
                                save(Path.Combine("Frames",$"Frame{frame:D4}.png"));
                            }
                        });
                    }
                    else
                    {
                        SampleAt(settledTime,sample);
                        CheckPortraitFrame(index,true);
                        Capture($"Pose{index+1:D2}.png");
                    }
                    Check(pose.rectTransform.rect.width>startWidth,"The selected portrait grows during its entrance");
                    SampleAt(4.47f,sample);
                    Check(Title.alpha<.5f,"The congratulations title fades before the victory overlay closes");
                }
                else Check(pose.texture==first,"The seventh victory wraps to the first portrait of that rotation");
                player.Finish();
                player.Finish();
                Check(done==cycle+1 && !player.IsVisible && !pose.texture,
                    "A completed rotation entry releases its cover and texture and calls back once");
            }
        }
        static void VerifyLegacyFallback()
        {
            var assets=M68CelebrationAssets.Load();
            var catalog=assets.victoryPortraits;
            bool reduced=home.State.reduceMotion;
            try
            {
                assets.victoryPortraits=null;
                Check(VictoryCelebrationPlayer.TryPlay(home,1,null),"Victory opens when the portrait catalog is missing");
                SampleAt(.8f,SampleMethod);
                var mesh=player.GetComponentInChildren<M68MeshGraphic>();
                Check(!Visible(Portrait) && mesh && mesh.isActiveAndEnabled && mesh.GetComponent<CanvasRenderer>(),
                    "A missing catalog uses the original animated character mesh");
                CheckCrystal(false);
                Capture("RadiantCrystalFallback.png");
                player.Finish();
                home.State.reduceMotion=true;
                Check(VictoryCelebrationPlayer.TryPlay(home,1,null),"Reduced-motion victory opens when the portrait catalog is missing");
                SampleAt(.5f,SampleMethod);
                Check(!Visible(Portrait) && Visible(Effect("M68 reduced motion")) && !mesh.enabled,
                    "Reduced-motion legacy fallback keeps the original still visible");
                CheckCrystal(true);
            }
            finally
            {
                player.Finish();
                assets.victoryPortraits=catalog;
                home.State.reduceMotion=reduced;
            }
        }
        static void CheckCrystal(bool reduced)
        {
            var a=M68CelebrationAssets.Load();
            float time=reduced?Clock.Elapsed:VictoryMotion.ClipTime(Clock.Elapsed);
            var sample=a.Effects.samples[M68CelebrationAssets.Frame(time)];
            var expected=reduced?a.Design.reduced_motion_gemstone:sample.gemstone;
            var lighting=reduced?a.Design.reduced_motion_gemstone_lighting:sample.gemstone_lighting;
            var crystal=Effect("Dariya crystal");
            var glow=Effect("Dariya crystal glow");
            var palm=Effect("Dariya palm light");
            var contact=Effect("Dariya crystal contact");
            Check(crystal&&crystal.enabled&&crystal.texture==a.crystal&&crystal.material.shader==a.crystalGrip&&a.crystalGrip.isSupported,"Crystal draws with its imported texture and supported grip shader");
            Check(glow&&glow.enabled&&palm&&palm.enabled&&contact&&contact.enabled&&glow.texture==a.crystalGlow&&contact.texture==a.crystalContact,"Glow, palm reflection and contact render as independent layers");
            int portrait=Effect("M68 reduced motion").transform.GetSiblingIndex();
            Check(portrait<glow.transform.GetSiblingIndex()&&glow.transform.GetSiblingIndex()<palm.transform.GetSiblingIndex()&&
                palm.transform.GetSiblingIndex()<contact.transform.GetSiblingIndex()&&contact.transform.GetSiblingIndex()<crystal.transform.GetSiblingIndex(),"Crystal effects draw over Dariya in their authored order");
            var square=(RectTransform)crystal.transform.parent;
            var position=new Vector2(expected.x*square.rect.width,-expected.y*square.rect.height);
            Check(Vector2.Distance(crystal.rectTransform.anchoredPosition,position)<.01f&&Mathf.Abs(crystal.rectTransform.rect.width-expected.size*square.rect.width)<.01f,"Crystal follows its authored palm position and size");
            var points=crystal.material.GetVectorArray("_GripPoints");
            Check(crystal.material.GetFloat("_GripCount")==lighting.grip.Length/2&&Mathf.Abs(points[0].x-lighting.grip[0])<.001f&&Mathf.Abs(points[0].y-lighting.grip[1])<.001f,"The shader receives the authored fingertip grip in texture UV coordinates");
            for(int i=0;i<3;i++)
            {
                var glint=Effect("Dariya facet glint "+i);
                Check(glint&&glint.texture==a.crystalGlint&&glint.transform.GetSiblingIndex()>crystal.transform.GetSiblingIndex(),"Facet glint layer "+i+" is above the crystal");
                if(reduced)Check(!glint.enabled,"Reduced motion has no animated facet glint "+i);
            }
        }
        static void Pause(bool value)=>typeof(VictoryCelebrationPlayer).GetMethod("OnApplicationPause",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(player,new object[]{value});
        static void Handoff(){handoffs++;var shade=Array.Find(player.GetComponentsInChildren<Image>(true),v=>v.name=="Tap to skip animation");handoffSawCover&=player.IsVisible&&shade&&shade.color.a>=.95f;}
        static void VerifyThrowingHandoff(string name,Func<Action,bool> start,Func<bool> visible,Action finish)
        {
            var fault=new InvalidOperationException(name+" handoff fault");
            bool covered=false,reported=false;int calls=0;
            Check(start(()=>{covered=visible();calls++;throw fault;}),name+" starts with a throwing handoff");
            try{finish();}catch(InvalidOperationException e) when(ReferenceEquals(e,fault)){reported=true;}
            finish();
            Check(covered&&reported&&!visible()&&calls==1,name+" preserves covered handoff order, propagates the fault and releases its input shield once");
        }
        static void VerifyHomeRefreshFailure()
        {
            const BindingFlags privateInstance=BindingFlags.NonPublic|BindingFlags.Instance;
            var flow=home.gameObject.AddComponent<HomeLevelFlow>();flow.enabled=false;flow.home=home;
            var modal=home.gameObject.AddComponent<PreLevelModal>();
            typeof(HomeLevelFlow).GetField("modal",privateInstance).SetValue(flow,modal);
            var completion=(LevelCompleteSession)typeof(HomeLevelFlow).GetField("completion",privateInstance).GetValue(flow);
            var finish=typeof(HomeLevelFlow).GetMethod("FinishCompletion",privateInstance);
            Check(completion.Arm(1,1)&&completion.PresentReceipt(1,new AttemptRecord{state="Won",level=1,completedAfter=1},50),"Inject Home refresh failure after an already-settled win");
            var state=home.State;
            var stateField=typeof(HomePage).GetField("state",privateInstance);
            home.SetPresentation(true,false);
            expectingHomeRefreshError=true;
            try{
                stateField.SetValue(home,null);
                finish.Invoke(flow,new object[]{"home"});
                finish.Invoke(flow,new object[]{"home"});
            }finally{
                stateField.SetValue(home,state);
                expectingHomeRefreshError=false;
            }
            var start=Array.Find(home.GetComponentsInChildren<HomeControlLabel>(),label=>label.action=="prelevel");
            Check(homeRefreshErrors==1&&!completion.IsOpen&&home.PresentationInteractable&&start&&start.GetComponent<Button>().IsInteractable(),"Home refresh failure logs once and restores the Start Level button without reopening the settled result");
        }
        static void Next(){phase++;at=EditorApplication.timeSinceStartup;}
        static void Tick(){try{
            if(EditorApplication.timeSinceStartup-SessionState.GetFloat(Key+".start",0)>90)throw new TimeoutException("M68 smoke phase "+phase);
            if(!EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            if(SessionState.GetBool(Key+".portrait",false) && !DariyaPosePreview.HasPortraitFrameSize)return;
            double elapsed=EditorApplication.timeSinceStartup-at;
            switch(phase){
                case 0:home=UnityEngine.Object.FindFirstObjectByType<HomePage>();if(!home||!home.PresentationVisible)return;var gameplay=AssetDatabase.LoadAssetAtPath<HeartOfTheRain.M47.GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");sharedBank=new HeartOfTheRain.M46.M46AtlasBank(gameplay.boards);sharedPath=gameplay.boards.powerResources[2];home.StartCoroutine(Warm());home.StartCoroutine(Warm());Next();break;
                case 1:
                    if(elapsed<.4||warmers<2)return;
                    Check(sharedBank.LoadError==null,"Foreground and prefetch coroutines share one async texture request");
                    sharedBank.Dispose();sharedBank=null;callbackSawCover=true;
                    VerifyPortraitCatalog();
                    home.State.reduceMotion=false;
                    Check(VictoryCelebrationPlayer.TryPlay(home,1,()=>{callbackSawCover&=player.IsVisible;callbacks++;},Handoff),"M68 starts");
                    player=home.GetComponent<VictoryCelebrationPlayer>();
                    Check(handoffs==0,"Transparent opening does not reveal Home");
                    CheckPortraitFrame(0,false);
                    Next();break;
                case 2:
                    if(elapsed<.8)return;
                    Check(handoffs==1&&handoffSawCover,"Home handoff waits for opaque opening scrim");
                    Check(Visible(Portrait) && Portrait.GetComponent<CanvasRenderer>(),"The new portrait renders in the native canvas");
                    CheckOriginalEffects(Clock.Elapsed);
                    var cue=Array.Find(player.GetComponents<AudioSource>(),source=>source.clip&&source.clip.name=="Level_Complete");
                    Check(cue&&!cue.loop&&Mathf.Approximately(cue.volume,.60f),"Victory uses the supplied one-shot completion cue and original gain");
                    Check(cue.isPlaying==(PlayerPrefs.GetInt("HeartOfTheRain.Settings.v1.sound",1)!=0),"Victory cue playback follows the Sound setting");
                    Pause(true);pausedAt=Clock.Elapsed;Next();break;
                case 3:if(elapsed<.35)return;Check(Mathf.Abs(Clock.Elapsed-pausedAt)<.001f,"Suspension does not consume animation time");Pause(false);player.Skip();Check(player.IsVisible,"Skip starts a fade rather than cutting immediately");Next();break;
                case 4:
                    if(elapsed<.30)return;
                    Check(!player.IsVisible&&callbacks==1,"Skip finishes exactly once");
                    Check(callbackSawCover,"Completion runs while celebration covers the board");
                    player.Finish();
                    Check(callbacks==1,"Repeated finish cannot invoke completion twice");
                    home.State.reduceMotion=true;
                    Check(VictoryCelebrationPlayer.TryPlay(home,1,()=>{callbackSawCover&=player.IsVisible;callbacks++;},Handoff),"Reduced motion starts");
                    Check(handoffs==1,"Reduced-motion opening does not reveal Home");
                    reducedCenter=Portrait.rectTransform.anchoredPosition;
                    reducedSize=Portrait.rectTransform.sizeDelta;
                    Next();break;
                case 5:
                    if(elapsed<.45)return;
                    Check(handoffs==2&&handoffSawCover,"Reduced-motion Home handoff waits for opaque scrim");
                    CheckPortraitFrame(1,true);
                    Check(Portrait.rectTransform.anchoredPosition==reducedCenter && Portrait.rectTransform.sizeDelta==reducedSize,
                        "Reduced motion uses the next portrait without translation or scaling");
                    Check(!Visible(Effect("M68 warm light")),"Reduced motion omits halo movement");
                    var particles=Array.FindAll(player.GetComponentsInChildren<RawImage>(),v=>v.name.StartsWith("M68 particle",StringComparison.Ordinal));
                    Check(Array.TrueForAll(particles,v=>!v.enabled),"Reduced motion omits all falling stars");
                    Capture("DariyaReducedMotion.png");
                    Next();break;
                case 6:if(player.IsVisible)return;Check(callbacks==2,"Reduced motion completes once");Check(callbackSawCover,"Reduced motion handoff stays covered");
                    home.State.reduceMotion=false;
                    Check(VictoryCelebrationPlayer.TryPlay(home,1,()=>{callbackSawCover&=player.IsVisible;callbacks++;},Handoff),"Uninterrupted victory starts");
                    Next();break;
                case 7:
                    if(!player.IsVisible)throw new InvalidOperationException("Victory closed before the extended closing pose was checked");
                    if(Clock.Elapsed<3.55f)return;
                    Check(handoffs==3&&callbacks==2,"The normal celebration still owns the screen after the previous 3.5-second cutoff");
                    CheckPortraitFrame(2,true);
                    CheckOriginalEffects(Clock.Elapsed);
                    Next();break;
                case 8:
                    if(player.IsVisible)return;
                    Check(Mathf.Approximately(Clock.Elapsed,4.5f)&&callbacks==3&&callbackSawCover,"Normal playback completes once at 4.5 seconds before releasing the overlay");
                    Check(Mathf.Approximately(VictoryMotion.ClipTime(4.2f),3.2f)&&Mathf.Approximately(VictoryMotion.ClipTime(4.5f),3.5f),"The authored fade keeps its original duration");
                    VerifyRotation();
                    VerifyTitleLocales();
                    VerifyLegacyFallback();
                    ChapterCelebrationPlayer chapter=null;bool chapterSawCover=false;
                    Check(ChapterCelebrationPlayer.TryPlay(home,1,()=>chapterSawCover=chapter.IsVisible),"Chapter finale starts");
                    chapter=home.GetComponent<ChapterCelebrationPlayer>();chapter.Finish();
                    Check(chapterSawCover&&!chapter.IsVisible,"Chapter handoff stays covered until callback");
                    VerifyThrowingHandoff("Victory",done=>VictoryCelebrationPlayer.TryPlay(home,1,done),()=>player.IsVisible,player.Finish);
                    VerifyThrowingHandoff("Chapter finale",done=>ChapterCelebrationPlayer.TryPlay(home,1,done),()=>chapter.IsVisible,chapter.Finish);
                    VerifyHomeRefreshFailure();
                    Finish(null);break;
            }
        }catch(Exception e){Finish(e.ToString());}}
        static void Finish(string error)
        {
            SessionState.EraseBool(Key);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;
            if(SessionState.GetBool(Key+".portrait",false))
            {
                SessionState.EraseBool(Key+".portrait");
                try{DariyaPosePreview.RestoreView();}
                catch(Exception restoreError){error=error??restoreError.ToString();}
            }
            if(sharedBank!=null){sharedBank.Dispose();sharedBank=null;}
            string dir=Environment.GetEnvironmentVariable("HOTR_M68_SMOKE_OUTPUT");
            if(string.IsNullOrEmpty(dir))dir=Path.GetFullPath("../Verification/Evidence/Fluidity");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir,"M68_Play_Smoke.json"),JsonUtility.ToJson(new Report{status=error==null?"PASS_NATIVE_M68_PLAY_SMOKE":"FAIL_NATIVE_M68_PLAY_SMOKE",utc=DateTime.UtcNow.ToString("o"),checks=checks.ToArray(),error=error},true));
            EditorApplication.Exit(error==null?0:1);
        }
    }
}
#endif
