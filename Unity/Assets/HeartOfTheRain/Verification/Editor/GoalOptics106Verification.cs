#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.Settings;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification {
    public static class GoalOptics106Verification {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static readonly string[] Families={"crate","moss","stone","pail","case","gate","crystal","ghost","rainlight","egg","coin","violet","emerald","laser","floor"};
        static readonly int[] BoundaryCounts={1,88,999,4,888};
        [Serializable] sealed class Row {public string family;public int slots,width,height;public Rect icon;public float physicalScale;}
        [Serializable] sealed class Report {
            public string status,utc,unity,scope="Actual Editor GameplayHUD.Build/UpdateState, approved imported sprites, static source-alpha verification and isolated GPU icon/glyph/painted-panel checks. Synthetic boundary counts and safe areas; real50-level goal definitions are read only. No gameplay board, Android/device, human playtest or runtime performance certification.";
            public int checks,layouts,gpuLayouts,sourceAssets,levels;public bool profilesPreserved,serverReviewPreserved,languagePreferencePreserved,settingsPreserved;
            public bool failureCaptured;
            public List<string> errors=new List<string>(),captures=new List<string>();public List<Row> alpha=new List<Row>();
        }
        sealed class Fixture:IDisposable {
            public GameObject owner;public GameplayHUD hud;public Canvas canvas;public int width,height;public float scale;public Goal[] goals;
            public Fixture(GameplayUIAssets assets,Goal[] goals,int width,int height,Rect area){
                this.width=width;this.height=height;this.goals=goals;scale=area.width/720;
                owner=new GameObject("106 actual objective HUD fixture");hud=owner.AddComponent<GameplayHUD>();hud.enabled=false;hud.assets=assets;hud.feedback=owner.AddComponent<GameplayFeedback>();hud.feedback.assets=assets;hud.feedback.soundEnabled=false;hud.feedback.hapticsEnabled=false;hud.Build();
                canvas=Field<Canvas>(hud,"canvas");canvas.renderMode=RenderMode.WorldSpace;canvas.GetComponent<CanvasScaler>().enabled=false;canvas.scaleFactor=scale;
                var root=(RectTransform)canvas.transform;root.anchorMin=root.anchorMax=root.pivot=Vector2.one*.5f;root.localPosition=Vector3.zero;root.localScale=Vector3.one;root.sizeDelta=new Vector2(width/scale,height/scale);
                var safe=Field<RectTransform>(hud,"safe");safe.anchoredPosition=new Vector2(area.x/scale,-(height-area.yMax)/scale);safe.sizeDelta=new Vector2(720,area.height/scale);Set(hud,"<Height>k__BackingField",area.height/scale);Field<RectTransform>(hud,"bar").anchoredPosition=new Vector2(0,-(area.height/scale-166));Set(hud,"first",false);Set(hud,"previousSafe",Screen.safeArea);
                hud.UpdateState(1,25,goals,new BoosterInventory(),-1,false,"");Canvas.ForceUpdateCanvases();
            }
            public Image Icon(string family)=>Field<Dictionary<string,RectTransform>>(hud,"goalRects")[family].GetComponentsInChildren<Image>().Single();
            public List<Text> Counters=>Field<List<Text>>(hud,"goalCounters");
            public Image Panel=>canvas.GetComponentsInChildren<Image>().Single(v=>v.name=="Panel_Goals");
            public void Peak(bool completed){
                if(completed){foreach(var goal in goals)goal.count=0;hud.UpdateState(1,25,goals,new BoosterInventory(),-1,false,"");}
                var pulse=Field<List<float>>(hud,"goalPulse");for(int i=0;i<pulse.Count;i++)pulse[i]=Time.unscaledTime-.12f;
                typeof(GameplayHUD).GetMethod("Update",Private).Invoke(hud,null);Canvas.ForceUpdateCanvases();
            }
            public void Dispose(){if(owner)UnityEngine.Object.DestroyImmediate(owner);}
        }
        static Report report;static string output;static GameplayUIAssets assets;
        static T Field<T>(object value,string name)=>(T)value.GetType().GetField(name,Private).GetValue(value);
        static void Set(object value,string name,object next)=>value.GetType().GetField(name,Private).SetValue(value,next);
        static void Check(bool value,string label){report.checks++;if(!value)throw new InvalidOperationException(label);}
        static void Case(string name,Action action){try{action();}catch(Exception e){report.errors.Add(name+": "+e);}}
        static string Digest(string path){using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)));}
        static string Tree(string root)=>!Directory.Exists(root)?"Absent":"Present:"+string.Join("\n",Directory.GetFiles(root,"*",SearchOption.AllDirectories).OrderBy(v=>v,StringComparer.Ordinal).Select(v=>v.Substring(root.Length)+":"+Digest(v)));
        public static void Run(){
            output=Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_REVIEW106_OUT")??"../Verification/Evidence/Review106");Directory.CreateDirectory(Path.Combine(output,"Native","GoalOptics106"));report=new Report{utc=DateTime.UtcNow.ToString("o"),unity=Application.unityVersion};
            int locale=GameLocale.Current;bool had=PlayerPrefs.HasKey(GameLocale.PreferenceKey);int saved=PlayerPrefs.GetInt(GameLocale.PreferenceKey,int.MinValue);
            string profiles=Path.Combine(Application.persistentDataPath,"Profiles"),server=Path.Combine(Application.persistentDataPath,"ServerReview"),beforeProfiles=Tree(profiles),beforeServer=Tree(server),settings=Digest("ProjectSettings/ProjectSettings.asset");Application.logMessageReceived+=Log;
            try {
                Check(Application.unityVersion=="2022.3.62f3","Pinned main editor engine");EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                assets=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");Check(assets&&assets.boards&&assets.boards.levels.Length==50,"Actual active Chapter1 M48 UI and fifty boards");
                foreach(string family in Families)Case("Source alpha "+family,()=>Source(family));
                GameLocale.Select(4);
                foreach(var size in new[]{new Vector2Int(720,1600),new Vector2Int(360,800),new Vector2Int(768,1024)})foreach(int slots in Enumerable.Range(1,5))foreach(int family in Enumerable.Range(0,Families.Length)){
                    int start=family;Case("Actual HUD "+size+" "+slots+" "+Families[start],()=>Layout(start,slots,size));
                }
                foreach(var resource in assets.boards.levels)Case("Campaign "+resource.name,()=>{
                    string raw=resource.text;var level=JsonUtility.FromJson<LevelData>(raw);Check(level.goals.Length>=1&&level.goals.Length<=5,"Current chapter fits the objective row");
                    using(var f=new Fixture(assets,level.goals,720,1600,new Rect(0,0,720,1600))){Geometry(f);Check(f.Counters.Select(v=>v.text).SequenceEqual(level.goals.Select(v=>v.count==0?"\u2713":v.count.ToString())),"Actual campaign goal counts preserved");}
                    Check(resource.text==raw,"Campaign definitions/masks/counts remain byte-identical");report.levels++;
                });
                Case("Gameplay footer controls and move counter",BoosterControls);
                Case("Coin objective texture survives board cache eviction",CoinGoalTexture);
                foreach(int language in Enumerable.Range(0,5))Case("Localized header "+language,()=>{GameLocale.Select(language);using(var f=new Fixture(assets,Goals(0,4),360,800,new Rect(0,24,360,744))){Geometry(f);Check(f.canvas.GetComponentsInChildren<Text>().All(v=>!v.text.Contains("<size=")),"Existing header text is retained without new markup");}});
            }catch(Exception e){report.errors.Add(e.ToString());}
            finally {
                GameLocale.Select(locale);Case("Preservation",()=>{report.profilesPreserved=Tree(profiles)==beforeProfiles;report.serverReviewPreserved=Tree(server)==beforeServer;report.languagePreferencePreserved=PlayerPrefs.HasKey(GameLocale.PreferenceKey)==had&&PlayerPrefs.GetInt(GameLocale.PreferenceKey,int.MinValue)==saved;report.settingsPreserved=Digest("ProjectSettings/ProjectSettings.asset")==settings;Check(report.profilesPreserved&&report.serverReviewPreserved&&report.languagePreferencePreserved&&report.settingsPreserved,"Ordinary profiles, protected journals, saved language and project settings preserved");});
                Application.logMessageReceived-=Log;report.status=report.errors.Count==0&&report.levels==50?"PASS_NATIVE_GOAL_OPTICS106":"FAIL_NATIVE_GOAL_OPTICS106";File.WriteAllText(Path.Combine(output,"Native","GoalOptics106.json"),JsonUtility.ToJson(report,true),new UTF8Encoding(false));
            }
            EditorApplication.Exit(report.status=="PASS_NATIVE_GOAL_OPTICS106"?0:1);
        }
        static Goal[] Goals(int start,int count)=>Enumerable.Range(0,count).Select(i=>new Goal{family=Families[(start+i)%Families.Length],count=BoundaryCounts[i]}).ToArray();
        static void Source(string family){
            string id=GameplayHUD.GoalSprite(family);var sprite=assets.Get(id);Check(sprite,"Approved goal sprite is bound: "+family);string path=AssetDatabase.GetAssetPath(sprite);var importer=(TextureImporter)AssetImporter.GetAtPath(path);Check(!importer.isReadable,"Original goal texture stays non-readable");
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            try{
                Check(texture.LoadImage(File.ReadAllBytes(path)),"Editor-only source alpha decoded without import mutation");var pixels=texture.GetPixels32();Rect bounds=Bounds(pixels,texture.width,texture.height);
                var normalized=new Rect(bounds.x/texture.width,1-bounds.yMax/texture.height,bounds.width/texture.width,bounds.height/texture.height);var actual=GoalIconLayout106.VisibleBounds(id);
                Check(Math.Abs(normalized.x-actual.x)<.00001f&&Math.Abs(normalized.y-actual.y)<.00001f&&Math.Abs(normalized.width-actual.width)<.00001f&&Math.Abs(normalized.height-actual.height)<.00001f,"Runtime optical constants match approved visible source alpha: "+family);report.sourceAssets++;
            }finally{UnityEngine.Object.DestroyImmediate(texture);}
        }
        static void Geometry(Fixture f){
            var header=Field<RectTransform>(f.hud,"header");
            Check(header.anchoredPosition==new Vector2(30,-38)&&header.sizeDelta==new Vector2(660,192),"Existing header bounds remain unchanged");
            Check(f.Panel.rectTransform.anchoredPosition==new Vector2(136,-44)&&f.Panel.rectTransform.sizeDelta==new Vector2(324,122),"Only sliced objective panel height extends120→122 within its existing painted backplate");
            var move=Field<Image>(f.hud,"movesPanel").rectTransform;Check(move.anchoredPosition==new Vector2(12,-44)&&move.sizeDelta==new Vector2(112,120),"Moves panel remains unchanged");
            var avatar=header.GetComponentsInChildren<Image>().Single(v=>v.name=="Avatar_Frame").rectTransform;Check(avatar.anchoredPosition==new Vector2(472,-6)&&avatar.sizeDelta==new Vector2(180,180),"Portrait remains unchanged");
            for(int i=0;i<f.goals.Length;i++){
                var goal=f.goals[i];var image=f.Icon(goal.family);var slot=(RectTransform)image.transform.parent;
                var root=(RectTransform)slot.parent;var counter=f.Counters[i];var countRect=counter.rectTransform;
                Check(!slot.GetComponent<RectMask2D>()&&Math.Abs(slot.rect.width-slot.rect.height)<.02f,"Fitted artwork occupies a square slot without clipping");
                Check(Math.Abs(slot.rect.width-GoalIconLayout106.Artwork(root.rect.width).width)<.1f,
                    "Artwork fills the available objective slot");
                Check(Math.Abs(slot.rect.width-Mathf.Min(74,root.rect.width-4))<.1f,
                    "Artwork uses the full height limit or available pair width");
                Check(image.preserveAspect&&!image.raycastTarget&&Math.Abs(image.rectTransform.rect.width/image.rectTransform.rect.height-image.sprite.rect.width/image.sprite.rect.height)<.0001f,"Approved artwork keeps its imported aspect and never intercepts input");
                Check(Inside(root,f.Panel.rectTransform)&&Inside(slot,root)&&Inside(countRect,root),"Icon and pulsing number remain inside the objective pair and panel");
                var iconCenter=slot.anchoredPosition+slot.rect.center;
                Check(countRect.anchoredPosition.x>iconCenter.x&&countRect.anchoredPosition.y<iconCenter.y-slot.rect.height*.15f&&countRect.pivot.x==1,
                    "Counter anchors to the artwork's lower-right and pulses away from neighbors");
                Check(counter.GetComponent<Outline>()&&counter.horizontalOverflow==HorizontalWrapMode.Overflow&&counter.alignment==TextAnchor.MiddleRight,
                    "Counters keep a contrasting right-aligned outline on one line");
                var generator=new TextGenerator();generator.Populate(counter.text,counter.GetGenerationSettings(countRect.rect.size));
                Check(generator.lineCount==1&&generator.characterCountVisible>=counter.text.Length,"Every counter glyph remains visible on one line");
                Vector2 point;Check(f.hud.TryGoalScreenPoint(goal.family,out point)&&Vector2.Distance(point,RectTransformUtility.WorldToScreenPoint(null,slot.TransformPoint(slot.rect.center)))<.02f,"Collection target follows the optical cell center");
            }
        }
        static void Layout(int start,int slots,Vector2Int size){
            Rect area=size.x==360?new Rect(0,24,360,744):size.x==768?new Rect(0,24,768,976):new Rect(0,0,720,1600);var goals=Goals(start,slots);string original=JsonUtility.ToJson(new GoalWrapper{goals=goals});
            using(var f=new Fixture(assets,goals,size.x,size.y,area)){
                try{
                Geometry(f);Check(original==JsonUtility.ToJson(new GoalWrapper{goals=goals}),"HUD presentation preserves supplied goal counts/families");
                // Exercise the GPU for all artwork families and for compact five-goal rows.
                bool gpu=slots==5&&start%5==0||slots==4&&(start==0||start==4)||size.x==720&&start==0;var panel=gpu?Render(f,f.Panel):null;var iconBounds=new List<Rect>();
                if(gpu){var backplate=f.canvas.GetComponentsInChildren<Image>().Single(v=>v.name=="Panel_Header");PanelInsideBackplate(f,panel,Render(f,backplate));}
                for(int i=0;gpu&&i<goals.Length;i++){
                    var icon=f.Icon(goals[i].family);var data=Render(f,icon);var bounds=Bounds(data,f.width,f.height);
                    float extent=Math.Max(bounds.width,bounds.height),expected=((RectTransform)icon.transform.parent).rect.width-2;
                    // Rendering a padded PNG without a hard mask can preserve another filtered edge pixel.
                    Check(Math.Abs(extent-expected*f.scale)<=Math.Max(3,3*f.scale),
                        "Actual imported visible icon extent matches its allotted slot: "+goals[i].family+
                        " (expected "+expected*f.scale+", rendered "+extent+")");
                    Painted(f,data,bounds,panel,1,"Icon remains inside painted cream/frame interior");iconBounds.Add(bounds);
                    report.alpha.Add(new Row{family=goals[i].family,slots=slots,width=f.width,height=f.height,icon=bounds,physicalScale=f.scale});
                }
                for(int i=0;i<iconBounds.Count;i++)for(int j=i+1;j<iconBounds.Count;j++)Check(!Overlap(iconBounds[i],iconBounds[j]),"Adjacent visible objective icons remain separate");
                for(int state=0;state<2;state++){
                    f.Peak(state==1);Geometry(f);var countBounds=new List<Rect>();
                    for(int i=0;i<goals.Length;i++){
                        var counter=f.Counters[i];Check(Math.Abs(counter.rectTransform.localScale.x-1.16f)<.002f,"Existing count pulse is verified at its actual peak");
                        if(state==1)Check(counter.text=="\u2713"&&counter.font.HasCharacter('\u2713'),"Completed objective uses a supported check glyph");
                        if(!gpu)continue;
                        var data=Render(f,counter);var bounds=Bounds(data,f.width,f.height);Painted(f,data,bounds,panel,2,"Pulsing count/check stays within the painted objective panel");countBounds.Add(bounds);
                        if(state==0)Check(bounds.height>=Mathf.Floor(20*f.scale),
                            "Goal numbers visibly render at a readable height: "+goals[i].family+" ("+bounds.height+" px)");
                        for(int j=0;j<iconBounds.Count;j++)if(j!=i)Check(!Overlap(bounds,iconBounds[j]),"Pulsing badge clears neighboring artwork");
                        var artworkBounds=iconBounds[i];
                        Check(bounds.center.y<artworkBounds.center.y&&bounds.xMax>artworkBounds.center.x&&
                            Mathf.Abs(bounds.center.y-artworkBounds.yMin)<=Mathf.Max(4,artworkBounds.height*.18f),
                            "Visible badge lands at its own artwork's lower-right: "+goals[i].family);
                        float overlapWidth=Mathf.Max(0,Mathf.Min(bounds.xMax,artworkBounds.xMax)-Mathf.Max(bounds.xMin,artworkBounds.xMin));
                        float overlapHeight=Mathf.Max(0,Mathf.Min(bounds.yMax,artworkBounds.yMax)-Mathf.Max(bounds.yMin,artworkBounds.yMin));
                        float overlap=overlapWidth*overlapHeight/(artworkBounds.width*artworkBounds.height);
                        Check(overlap<=.24f,
                            "Badge only overlaps a small part of the artwork at peak scale: "+goals[i].family+" ("+overlap.ToString("P0")+")");
                    }
                    for(int i=0;i<countBounds.Count;i++)for(int j=i+1;j<countBounds.Count;j++)Check(!Overlap(countBounds[i],countBounds[j]),"Adjacent goal counters remain separate at pulse peak");
                    if(state==0&&start==0&&slots==4&&(size.x==720||size.x==768))Capture(f,"Goals_ObstaclePeak_ru_"+size.x+".png");
                    if(state==0&&start==4&&slots==4&&size.x==720)Capture(f,"Goals_DeliveryPeak_ru_720.png");
                    if(state==1&&start==0&&slots==4&&size.x==360)Capture(f,"Goals_CompletedPeak_ru_360.png");
                    if(state==0&&start==10&&slots==5&&size.x==360)Capture(f,"Goals_FivePeak_ru_360.png");
                }
                report.layouts++;if(gpu)report.gpuLayouts++;
                }catch{
                    if(!report.failureCaptured){report.failureCaptured=true;try{Capture(f,"Goals_FirstFailure.png");}catch(Exception capture){report.errors.Add("First failure capture: "+capture.GetType().Name);}}
                    throw;
                }
            }
        }
        public static void RunBoosterControls(){
            output=Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_REVIEW106_OUT")??"../Verification/Evidence/Review106");
            Directory.CreateDirectory(Path.Combine(output,"Native","GoalOptics106"));
            report=new Report{utc=DateTime.UtcNow.ToString("o"),unity=Application.unityVersion,
                scope="Actual Unity HUD footer at 720, 390 and 320 pixels, including GPU rendering, booster stock and selection, and the Settings button."};
            Application.logMessageReceived+=Log;
            try{
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                assets=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
                Case("Gameplay footer controls",BoosterControls);
            }finally{
                Application.logMessageReceived-=Log;
                report.status=report.errors.Count==0?"PASS_NATIVE_BOOSTER_CONTROLS":"FAIL_NATIVE_BOOSTER_CONTROLS";
                File.WriteAllText(Path.Combine(output,"Native","BoosterControls.json"),JsonUtility.ToJson(report,true),new UTF8Encoding(false));
            }
            EditorApplication.Exit(report.errors.Count==0?0:1);
        }
        static void BoosterControls(){
            var jade=assets.Get("Booster_JadeBrass");
            var reviewAssets=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M47/GameplayUIAssets.asset");
            Check(jade&&jade.texture.width<=512&&jade.border==Vector4.zero&&reviewAssets.Get("Booster_JadeBrass")==jade,
                "Production and gameplay review share the approved compact sprite");
            var quickSettings=AssetDatabase.LoadAssetAtPath<GameplaySettingsAssets>("Assets/HeartOfTheRain/App/Settings/GameplaySettingsAssets.asset");
            var settingsDisc=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/HeartOfTheRain/M47/Art/Settings_EnamelBrass.png");
            var settingsIcon=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/HeartOfTheRain/M47/Art/Icon_Settings_Ivory.png");
            Check(settingsDisc&&settingsDisc!=quickSettings.Find("ToggleOn")&&assets.Get("Settings_Disc")==settingsDisc&&
                reviewAssets.Get("Settings_Disc")==settingsDisc&&settingsIcon&&assets.Get("Icon_Settings")==settingsIcon&&
                reviewAssets.Get("Icon_Settings")==settingsIcon,
                "Production and gameplay review share the dedicated Settings artwork");
            var goals=Goals(0,4);
            foreach(var size in new[]{new Vector2Int(720,1600),new Vector2Int(390,844),new Vector2Int(320,720)})
            using(var f=new Fixture(assets,goals,size.x,size.y,new Rect(0,18,size.x,size.y-36))){
                var bar=Field<RectTransform>(f.hud,"bar");
                var stock=new BoosterInventory{hammer=0,axe=12,ram=3,atlas=7};
                var buttons=new[]{"Hammer","Axe","Ram","Atlas"}.Select(name=>bar.Find(name+" booster").GetComponent<Button>()).ToArray();
                var expectedCounts=new[]{"+","12","3","7"};
                f.hud.UpdateState(1,3,goals,stock,-1,false,"");
                var unselected=Render(f,(Image)buttons[1].targetGraphic);
                f.hud.UpdateState(1,3,goals,stock,1,false,"");
                int invoked=-1;
                f.hud.BoosterPressed=index=>invoked=index;
                for(int i=0;i<buttons.Length;i++){
                    var button=buttons[i];
                    var frame=(Image)button.targetGraphic;
                    var badge=button.transform.Find("Booster quantity badge").GetComponent<Image>();
                    Check(frame.sprite==jade&&frame.type==Image.Type.Simple&&!frame.raycastTarget&&
                        button.GetComponent<RectTransform>().sizeDelta==new Vector2(126,126),
                        "Each booster keeps a full touch area and shares the same unsliced jade frame");
                    Check((frame.material==Field<Material>(f.hud,"selectedBoosterMaterial"))==(i==1)&&
                        badge.material==Field<Material>(f.hud,"boosterBadgeMaterial")&&
                        badge.rectTransform.sizeDelta==new Vector2(43,43)&&Inside(badge.rectTransform,bar),
                        "Only the active booster is highlighted and the stock badge fits the footer");
                    Check(button.GetComponentInChildren<Text>().text==expectedCounts[i]&&button.interactable,
                        "The badge displays live stock, including a two-digit quantity and the empty-stock plus sign");
                    if(i==0){
                        var badgePixels=Render(f,badge);
                        var badgeCenter=Bounds(badgePixels,f.width,f.height).center;
                        var badgeColor=badgePixels[(int)badgeCenter.y*f.width+(int)badgeCenter.x];
                        Check(badgeColor.r>=badgeColor.g+60&&badgeColor.r>=badgeColor.b+55,
                            "GPU renders the garnet stock badge");
                    }
                    button.onClick.Invoke();
                    Check(invoked==i,"The redesigned hit area retains its booster action");
                }
                var lit=Render(f,(Image)buttons[1].targetGraphic);
                var painted=Bounds(unselected,f.width,f.height);
                var litBounds=Bounds(lit,f.width,f.height);
                int sample=(int)painted.center.y*f.width+(int)painted.center.x;
                Check(painted==litBounds&&lit[sample].g>unselected[sample].g+8,
                    "GPU renders brighter selected enamel with the same silhouette "+painted+" / "+litBounds+
                    ", green "+unselected[sample].g+" to "+lit[sample].g);
                SettingsControl(f,bar,settingsDisc);
                var moves=Field<Text>(f.hud,"moves");
                var goal=f.Counters[0];
                var moveOutline=moves.GetComponent<Outline>();
                var goalOutline=goal.GetComponent<Outline>();
                Check(moves.text=="3" && moves.font==goal.font && moves.color==goal.color &&
                    moveOutline && goalOutline && moveOutline.effectColor==goalOutline.effectColor &&
                    moveOutline.effectDistance==new Vector2(1.35f,-1.35f) &&
                    goalOutline.effectDistance==new Vector2(GoalIconLayout106.CounterOutline,-GoalIconLayout106.CounterOutline),
                    "Moves and goals share white type and navy edging, with a stronger goal outline");
                if(size.x!=390)Capture(f,"GameplayHud_JadeBrass_"+size.x+".png");
                f.hud.UpdateState(1,3,goals,stock,-1,true,"");
                Check(buttons.All(button=>!button.interactable&&button.targetGraphic.material==Field<Material>(f.hud,"boosterMaterial")),
                    "Busy board disables every booster and restores the unselected appearance");
                report.layouts++;report.gpuLayouts++;
            }
        }
        static void SettingsControl(Fixture fixture,RectTransform bar,Sprite disc){
            var button=bar.Find("Settings").GetComponent<Button>();
            var face=button.image;
            var bounds=face.rectTransform;
            var glyph=button.transform.Find("Icon_Settings").GetComponent<Image>();
            Check(face.sprite==disc&&face.type==Image.Type.Simple&&face.preserveAspect&&face.raycastTarget&&
                bounds.sizeDelta==new Vector2(98,98)&&Inside(bounds,bar),
                "Settings keeps its square touch area and fits inside the gameplay footer");
            Check(glyph.sprite==assets.Get("Icon_Settings")&&glyph.preserveAspect&&!glyph.raycastTarget&&
                Inside(glyph.rectTransform,bounds)&&
                Vector3.Distance(bounds.TransformPoint(bounds.rect.center),glyph.rectTransform.TransformPoint(glyph.rectTransform.rect.center))<=1.1f,
                "The gear remains centered over the enamel face");
            Check(face.material==face.defaultMaterial,
                "The dedicated Settings artwork renders with its painted palette");
            var pixels=Render(fixture,face);
            var painted=Bounds(pixels,fixture.width,fixture.height);
            var center=pixels[(int)painted.center.y*fixture.width+(int)painted.center.x];
            var corner=pixels[(int)painted.yMin*fixture.width+(int)painted.xMin];
            Check(center.a>220&&center.b>=center.g+8&&center.g>=center.r+10&&corner.a<25&&
                pixels.Any(pixel=>pixel.a>220&&pixel.r>148&&pixel.r>=pixel.g+3&&pixel.g>=pixel.b+8),
                "GPU renders blue enamel with transparent corners and a warm metal rim");
            bool opened=false;
            fixture.hud.SettingsRequested=()=>opened=true;
            button.onClick.Invoke();
            Check(opened,"Pressing the footer gear still requests Settings");
        }
        static void CoinGoalTexture(){
            var icon=assets.Get("coin_1");
            var texture=icon.texture;
            using(var bank=new M46AtlasBank(assets.boards)){
                bank.RetainExternalTexture(texture);
                var body=bank.Get(new DrawSprite{bank="body",key="coin_1"});
                Check(body && body.texture==texture,"The coin body and HUD share their texture");
                var entries=Field<IDictionary>(bank,"textures");
                foreach(DictionaryEntry pair in entries)pair.Value.GetType().GetField("used").SetValue(pair.Value,-1000f);
                bank.TextureBudget=0;
                bank.BeginFrame();
                bank.EndFrame(true);
                Check(icon.texture==texture && texture,"Board eviction preserves the registered HUD coin texture");
            }
        }
        [Serializable] sealed class GoalWrapper {public Goal[] goals;}
        static bool Overlap(Rect a,Rect b)=>Math.Min(a.xMax,b.xMax)-Math.Max(a.xMin,b.xMin)>.1f&&Math.Min(a.yMax,b.yMax)-Math.Max(a.yMin,b.yMin)>.1f;
        static bool Inside(RectTransform inner,RectTransform outer){var points=new Vector3[4];inner.GetWorldCorners(points);return points.All(v=>{Vector3 p=outer.InverseTransformPoint(v);return p.x>=outer.rect.xMin-.02f&&p.x<=outer.rect.xMax+.02f&&p.y>=outer.rect.yMin-.02f&&p.y<=outer.rect.yMax+.02f;});}
        static Rect Bounds(Color32[] data,int width,int height){int left=width,right=-1,bottom=height,top=-1;for(int y=0;y<height;y++)for(int x=0;x<width;x++)if(data[y*width+x].a>24){left=Math.Min(left,x);right=Math.Max(right,x);bottom=Math.Min(bottom,y);top=Math.Max(top,y);}Check(right>=left&&top>=bottom,"Actual native graphic paints visible alpha");return new Rect(left,bottom,right-left+1,top-bottom+1);}
        static bool Cream(Color32 p)=>p.a>220&&p.r>180&&p.g>160&&p.b>140&&p.r-p.g>=3&&p.g-p.b>=4;
        static void PanelInsideBackplate(Fixture f,Color32[] panel,Color32[] backplate){
            bool contained=true;int first=-1;for(int i=0;i<panel.Length;i++)if(panel[i].a>24){var p=backplate[i];bool blue=p.a>200&&p.g>=p.r+5&&p.b>=p.g+5;if(!blue&&contained)first=i;contained&=blue;}
            Check(contained,"Objective panel actual alpha stays inside the painted blue header; first failing framebuffer pixel="+(first<0?-1:first%f.width)+","+(first<0?-1:first/f.width)+"; panelRGBA="+(first<0?"none":panel[first].ToString())+"; backplateRGBA="+(first<0?"none":backplate[first].ToString()));
        }
        static void Painted(Fixture f,Color32[] graphic,Rect bounds,Color32[] panel,int margin,string label){
            bool contained=true;int failedX=-1,failedY=-1;Color32 failedPanel=default(Color32),failedGraphic=default(Color32);var offsets=new[]{new Vector2Int(0,0),new Vector2Int(-margin,0),new Vector2Int(margin,0),new Vector2Int(0,-margin),new Vector2Int(0,margin)};
            for(int y=(int)bounds.yMin;y<(int)bounds.yMax;y++)for(int x=(int)bounds.xMin;x<(int)bounds.xMax;x++)if(graphic[y*f.width+x].a>24){
                foreach(var delta in offsets){int px=x+delta.x,py=y+delta.y;bool inFrame=px>=0&&px<f.width&&py>=0&&py<f.height;bool valid=inFrame&&Cream(panel[py*f.width+px]);if(!valid&&contained){failedX=px;failedY=py;failedGraphic=graphic[y*f.width+x];if(inFrame)failedPanel=panel[py*f.width+px];}contained&=valid;}
            }
            Check(contained,label+"; first failing framebuffer pixel="+failedX+","+failedY+"; panelRGBA="+failedPanel+"; graphicRGBA="+failedGraphic);
        }
        static Color32[] Render(Fixture f,Graphic only=null,bool whole=false){
            var graphics=f.canvas.GetComponentsInChildren<Graphic>();var enabled=graphics.Select(v=>v.enabled).ToArray();var owner=new GameObject("106 exact native objective camera");var camera=owner.AddComponent<Camera>();camera.enabled=false;camera.orthographic=true;camera.orthographicSize=f.height/(2*f.scale);camera.aspect=f.width/(float)f.height;camera.transform.position=f.canvas.transform.position-new Vector3(0,0,10);camera.nearClipPlane=.1f;camera.farClipPlane=100;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=whole?new Color(.035f,.08f,.14f,1):Color.clear;
            var target=new RenderTexture(f.width,f.height,24);target.Create();var active=RenderTexture.active;var old=f.canvas.worldCamera;Texture2D pixels=null;
            try{if(only){foreach(var g in graphics)g.enabled=false;only.enabled=true;}camera.targetTexture=target;f.canvas.worldCamera=camera;Canvas.ForceUpdateCanvases();camera.Render();camera.Render();RenderTexture.active=target;pixels=new Texture2D(f.width,f.height,TextureFormat.RGBA32,false);pixels.ReadPixels(new Rect(0,0,f.width,f.height),0,0);pixels.Apply();return pixels.GetPixels32();}
            finally{for(int i=0;i<graphics.Length;i++)graphics[i].enabled=enabled[i];f.canvas.worldCamera=old;camera.targetTexture=null;RenderTexture.active=active;if(pixels)UnityEngine.Object.DestroyImmediate(pixels);target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(owner);Canvas.ForceUpdateCanvases();}
        }
        static void Capture(Fixture f,string file){var data=Render(f,null,true);var pixels=new Texture2D(f.width,f.height,TextureFormat.RGBA32,false);try{pixels.SetPixels32(data);pixels.Apply();File.WriteAllBytes(Path.Combine(output,"Native","GoalOptics106",file),pixels.EncodeToPNG());report.captures.Add("Native/GoalOptics106/"+file);}finally{UnityEngine.Object.DestroyImmediate(pixels);}}
        static void Log(string text,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)report.errors.Add(text+"\n"+stack);}
    }
}
#endif
