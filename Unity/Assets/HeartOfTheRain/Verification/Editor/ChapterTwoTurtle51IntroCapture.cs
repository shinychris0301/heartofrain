#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    // Staged outside Assets. Only an actual graphics-enabled Editor run can
    // qualify these GameplayScreen captures. Foreground is controlled here;
    // this is not an Android lifecycle or saved-profile test.
    [InitializeOnLoad] public static class ChapterTwoTurtle51IntroCapture
    {
        const string Key="HOTR.Turtle51.PowerItemIntroCapture";
        const string IntroHash="d501a4ab95e4880d4228da1d7d39f82ac5a61e4f3c08ce375af326319e4b40d4";
        const BindingFlags Hidden=BindingFlags.Static|BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        static readonly Vector2Int[] Sizes={new Vector2Int(320,568),new Vector2Int(393,852)};
        static readonly string[] Names={"Obstacle intro arch","Obstacle intro artwork","Obstacle intro copy","Obstacle intro title","Obstacle intro instructions","Obstacle intro countdown"};
        [Serializable] sealed class CardResult {public string locale,screenshot,fingerprint;public int width,height;public double minimumVisibleSeconds,observedVisibleSeconds;public bool pauseCheckApplicable,pausedClock,countdownAdvanced;}
        [Serializable] sealed class Report {
            public string status="RUNNING",error="",unity,introductionSourceSHA256;
            public string scope="Actual Level51 Unity GameplayScreen/HUD at two portrait sizes and five existing locales. Real foreground reading gate and PNG captures; foreground is controlled in the Editor. No Android, profile, owner approval or Level52 claim.";
            public int checks;public List<CardResult> cards=new List<CardResult>();
        }
        static Report report;static IEnumerator routine;static GameplayScreen game;static int lastFrame=-1;static double deadline;
        public static string Output=>Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_TURTLE51_INTRO_OUTPUT")??Path.Combine(Application.dataPath,"../../Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/Introduction"));
        static object Group()=>typeof(ChapterTwoDraftVerification).GetMethod("CaptureResolutionGroup",Hidden).Invoke(null,null);
        static EditorWindow View=>(EditorWindow)typeof(ChapterTwoDraftVerification).GetProperty("CaptureView",Hidden).GetValue(null);
        static PropertyInfo Size=>View.GetType().GetProperty("selectedSizeIndex",Hidden);
        static ChapterTwoTurtle51IntroCapture(){if(SessionState.GetBool(Key,false)){report=new Report{unity=Application.unityVersion};deadline=EditorApplication.timeSinceStartup+200;EditorApplication.update+=Tick;}}
        public static void Run(){
            if(!Application.isBatchMode)throw new InvalidOperationException("Use native batch mode with graphics enabled.");
            if(!Output.StartsWith("E:",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Capture output must remain on E:.");
            Directory.CreateDirectory(Output);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var group=Group();var editor=typeof(Editor).Assembly;int first=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);
            SessionState.SetInt(Key+".first",first);SessionState.SetInt(Key+".previous",(int)Size.GetValue(View));SessionState.SetInt(Key+".locale",GameLocale.Current);
            foreach(var size in Sizes){var value=Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"),Hidden,null,new object[]{Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),size.x,size.y,"Level51 Turtle introduction proof"},null);group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{value});}
            Size.SetValue(View,first);View.Repaint();SessionState.SetBool(Key,true);report=new Report{unity=Application.unityVersion};deadline=EditorApplication.timeSinceStartup+200;
            EditorApplication.update-=Tick;EditorApplication.update+=Tick;EditorApplication.isPlaying=true;
        }
        static void Need(bool good,string detail){report.checks++;if(!good)throw new InvalidOperationException(detail);}
        static void Save()=>File.WriteAllText(Path.Combine(Output,"Verification.json"),JsonUtility.ToJson(report,true));
        static void Tick(){try{if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Level51 introduction capture timed out.");if(!EditorApplication.isPlaying||lastFrame==Time.frameCount)return;lastFrame=Time.frameCount;routine=routine??Capture();if(!routine.MoveNext())Finish(null);}catch(Exception error){Finish(error);}}
        static RectTransform Element(Transform parent,string name){var found=parent.GetComponentsInChildren<RectTransform>().SingleOrDefault(node=>node.name==name);Need(found,"Missing live introduction element: "+name);return found;}
        static Rect Bounds(RectTransform node){var corners=new Vector3[4];node.GetWorldCorners(corners);var points=corners.Select(corner=>RectTransformUtility.WorldToScreenPoint(null,corner)).ToArray();return Rect.MinMaxRect(points.Min(p=>p.x),points.Min(p=>p.y),points.Max(p=>p.x),points.Max(p=>p.y));}
        static void Safe(RectTransform node){var box=Bounds(node);var safe=Screen.safeArea;Need(box.width>0&&box.height>0&&box.xMin>=safe.xMin-1&&box.yMin>=safe.yMin-1&&box.xMax<=safe.xMax+1&&box.yMax<=safe.yMax+1,node.name+" leaves the actual screen safe area.");}
        static void TextFits(RectTransform node,string expected){
            var tmp=node.GetComponent<TMP_Text>();if(tmp){tmp.ForceMeshUpdate();Need(tmp.text==expected&&!tmp.isTextOverflowing&&tmp.textInfo.characterCount>0,node.name+" has clipped or missing localized text.");return;}
            var text=node.GetComponent<Text>();Need(text&&text.text==expected,node.name+" differs from the actual localized card.");
            Need(expected.All(c=>char.IsWhiteSpace(c)||text.font.HasCharacter(c)),node.name+" has unsupported glyphs.");
            Need(text.preferredHeight<=node.rect.height+.5f,node.name+" exceeds its measured text area.");
            var fitted=text.cachedTextGenerator;var settings=text.GetGenerationSettings(node.rect.size);settings.resizeTextForBestFit=false;settings.fontSize=fitted.fontSizeUsedForBestFit;settings.verticalOverflow=VerticalWrapMode.Overflow;
            using(var unclipped=new TextGenerator()){unclipped.Populate(expected,settings);Need(fitted.fontSizeUsedForBestFit>0&&fitted.lineCount>0&&fitted.characterCountVisible>=unclipped.characterCountVisible,node.name+" truncates localized characters.");}
            var mesh=text.canvasRenderer.GetMesh();Need(mesh&&mesh.vertexCount>0,node.name+" has no rendered glyph mesh.");
            Need(mesh.vertices.Min(v=>v.y)>=node.rect.yMin-2,node.name+" extends below its measured lines.");
        }
        static IEnumerator Capture(){
            Application.runInBackground=true;
            Need(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null,"Actual graphics-enabled Unity is required for native screenshot evidence.");
            string source=Path.GetFullPath(Path.Combine(Application.dataPath,"HeartOfTheRain/App/PreLevel/Runtime/ObstacleIntroductionRules.cs"));
            using(var sha=SHA256.Create())report.introductionSourceSHA256=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(source))).Replace("-","").ToLowerInvariant();
            Need(report.introductionSourceSHA256==IntroHash,"The introduction source changed since the frozen UTF-8 copy.");
            Need(GameLocale.Codes.SequenceEqual(new[]{"en","es","fr","de","ru"}),"Only the five existing app locales belong in this capture.");
            var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath,"../../Verification/Campaign/Chapter2Draft/C02_L051.json"))));
            game=(GameplayScreen)typeof(ChapterTwoDraftVerification).GetMethod("CreateDraftScreen",Hidden).Invoke(null,new object[]{new[]{level},51});game.HintsEnabled=false;game.ReviewInputBlocked=true;game.DeferTerminalPresentation=true;
            while(!game.InitializationComplete||game.Busy)yield return null;
            Need(game.CurrentLevel==51&&game.Model.Level.turtleRollVersion==1,"Actual GameplayScreen must use the revised Level51.");
            var hud=game.GetComponent<GameplayHUD>();var card=ObstacleIntroductionRules.Plan(level,50,false,false).Single(c=>c.Family=="millcart");
            Need(card.ArtKey=="turtle_1"&&Math.Abs(card.ReadSeconds-7)<.0001,"The revised Turtle must retain its real seven-second introduction policy.");
            var sprite=game.ObstacleIntroductionSprite(card.ArtKey);Need(sprite&&sprite.texture==Resources.Load<Texture2D>("HOTR_Turtle51/Turtle_Idle"),"The real introduction must use the current Turtle artwork.");
            game.ReviewInputBlocked=false;
            for(int index=0;index<Sizes.Length;index++){
                var size=Sizes[index];Size.SetValue(View,SessionState.GetInt(Key+".first",0)+index);View.Repaint();while(Screen.width!=size.x||Screen.height!=size.y)yield return null;yield return null;yield return null;
                for(int locale=0;locale<GameLocale.Codes.Length;locale++){
                    GameLocale.Select(locale);yield return null;int closed=0;string fingerprint=CampaignReplayRules.Fingerprint(game.Model);int moves=game.Model.Moves,turn=game.Model.Turn;
                    string checkpoint=JsonUtility.ToJson(game.Model.Checkpoint());var inventory=(BoosterInventory)typeof(GameplayScreen).GetField("inventory",Hidden).GetValue(game);string stock=JsonUtility.ToJson(inventory);
                    hud.VerificationObstacleForeground=true;hud.ShowObstacleIntroduction(card,()=>{closed++;game.SetPause(false);},sprite);
                    while(hud.ObstacleIntroductionFullyVisibleSeconds<.1&&closed==0)yield return null;
                    Need(closed==0&&hud.ObstacleIntroductionVisible&&hud.IsBlocking&&!game.CanAct,"The live reading window must block board input.");
                    Canvas.ForceUpdateCanvases();var dialog=Element(hud.transform,"Dialog");Safe(dialog);foreach(var name in Names)Safe(Element(dialog,name));
                    Need(!dialog.GetComponentsInChildren<Button>().Any(),"No button may bypass the reading clock.");
                    var title=Element(dialog,Names[3]);var body=Element(dialog,Names[4]);var rail=Element(dialog,Names[5]);TextFits(title,card.Title(locale));TextFits(body,card.Instruction(locale));
                    Need(!card.Instruction(locale).Contains("?"),"The updated instruction contains corrupt replacement punctuation.");
                    Need(Bounds(body).yMin>Bounds(rail).yMax,"The localized instructions overlap the reading rail.");
                    var icon=Element(dialog,Names[1]).GetComponent<Image>();Need(icon&&icon.sprite==sprite&&icon.preserveAspect,"Introduction artwork must preserve the approved sprite aspect.");
                    var countdown=rail.GetComponent<Image>();Need(countdown&&countdown.type==Image.Type.Filled,"Actual countdown fill is required.");float firstFill=countdown.fillAmount;
                    string imageName="Level051_Turtle_"+GameLocale.Codes[locale]+"_"+size.x+"x"+size.y+".png";string imagePath=Path.Combine(Output,imageName);var previous=File.Exists(imagePath)?File.GetLastWriteTimeUtc(imagePath):DateTime.MinValue;
                    ScreenCapture.CaptureScreenshot(imagePath);while(!File.Exists(imagePath)||File.GetLastWriteTimeUtc(imagePath)<=previous||new FileInfo(imagePath).Length==0)yield return null;
                    bool paused=false;if(index==0&&locale==0){hud.VerificationObstacleForeground=false;yield return null;yield return null;double held=hud.ObstacleIntroductionFullyVisibleSeconds;double until=Time.realtimeSinceStartupAsDouble+.2;while(Time.realtimeSinceStartupAsDouble<until)yield return null;Need(closed==0&&Math.Abs(hud.ObstacleIntroductionFullyVisibleSeconds-held)<.025,"Controlled backgrounding must pause the actual HUD clock.");hud.VerificationObstacleForeground=true;paused=true;}
                    while(hud.ObstacleIntroductionFullyVisibleSeconds<.6&&closed==0)yield return null;bool advanced=countdown&&countdown.fillAmount<firstFill-.01f;Need(advanced,"The real reading rail did not advance.");
                    while(hud.ObstacleIntroductionFullyVisibleSeconds<6.8&&closed==0)yield return null;Need(closed==0&&hud.IsBlocking&&!game.CanAct,"The seven-second gate closed early.");
                    double finishBy=Time.realtimeSinceStartupAsDouble+3;while(closed==0&&Time.realtimeSinceStartupAsDouble<finishBy)yield return null;
                    Need(closed==1&&!hud.ObstacleIntroductionVisible&&!hud.IsBlocking&&hud.LastObstacleIntroductionVisibleSeconds>=7,"The real introduction must close once after seven foreground seconds.");yield return null;
                    Need(closed==1&&game.Model.Moves==moves&&game.Model.Turn==turn&&CampaignReplayRules.Fingerprint(game.Model)==fingerprint&&JsonUtility.ToJson(game.Model.Checkpoint())==checkpoint&&JsonUtility.ToJson((BoosterInventory)typeof(GameplayScreen).GetField("inventory",Hidden).GetValue(game))==stock,"The introduction changed checkpoint/RNG/inventory or completed twice.");
                    report.cards.Add(new CardResult{locale=GameLocale.Codes[locale],width=size.x,height=size.y,screenshot=imageName,fingerprint=fingerprint,minimumVisibleSeconds=card.ReadSeconds,observedVisibleSeconds=hud.LastObstacleIntroductionVisibleSeconds,pauseCheckApplicable=index==0&&locale==0,pausedClock=paused,countdownAdvanced=advanced});Save();
                }
            }
            Need(report.cards.Count==10,"Ten actual portrait/locale screenshots are required.");report.status="PASS_LEVEL51_TURTLE_INTRO_GAMEPLAY_SCREEN";Save();
        }
        static void Finish(Exception error){
            EditorApplication.update-=Tick;SessionState.EraseBool(Key);if(report==null)report=new Report{unity=Application.unityVersion};
            if(error!=null){report.status="FAIL_LEVEL51_TURTLE_INTRO_GAMEPLAY_SCREEN";report.error=error.ToString();Debug.LogException(error);}Save();
            GameLocale.Select(SessionState.GetInt(Key+".locale",GameLocale.DefaultIndex));
            try{Size.SetValue(View,SessionState.GetInt(Key+".previous",0));var group=Group();int first=SessionState.GetInt(Key+".first",0);for(int i=Sizes.Length-1;i>=0;i--)group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{first+i});}catch(Exception restore){Debug.LogWarning(restore.Message);}
            EditorApplication.isPlaying=false;EditorApplication.delayCall+=()=>EditorApplication.Exit(error==null?0:1);
        }
    }
}
#endif
