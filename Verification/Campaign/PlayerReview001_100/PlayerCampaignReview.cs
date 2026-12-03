#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.FirstStart;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.NoMoves;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.App.Settings;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        [Serializable] sealed class RetryRow
        {
            public int level,livesAtOffer,livesAfterLoss,freeToolActions,retryMoves;
            public string firstGuide,retryGuide;
            public List<string> firstCards=new List<string>(),retryCards=new List<string>();
            public List<string> renderedLessons=new List<string>();
            public List<string> spotlightChecks=new List<string>();
            public bool wrongInputBlocked,freeStockPreserved,newAttempt,fromHome,continuedSameAttempt;
            public int stockBeforeFree=-1;
        }
        [Serializable] sealed class CampaignRetryReport
        {
            public string unity,status;
            public int acceptedStartingSelections,blockedStartingSelections;
            public List<string> stockedBoosterChecks=new List<string>();
            public List<RetryRow> levels=new List<RetryRow>();
        }
        [Serializable] sealed class PersonalRun { public int level,seed,movesUsed;public string status;public string[] gestures,remainingGoals; }
        [Serializable] sealed class RecordedCampaign { public PersonalRun[] levels; }
        static bool NaturalLossReview=>Environment.GetEnvironmentVariable("HOTR_CAMPAIGN_REVIEW")=="natural";
        static readonly BindingFlags CampaignPrivate=BindingFlags.Instance|BindingFlags.NonPublic;
        static T Member<T>(object target,string name) => (T)target.GetType().GetField(name,CampaignPrivate).GetValue(target);
        static void SetMember(object target,string name,object value) => target.GetType().GetField(name,CampaignPrivate).SetValue(target,value);
        static void Gesture(GameplayScreen game,string name,params object[] args) => typeof(GameplayScreen).GetMethod(name,CampaignPrivate).Invoke(game,args);
        static GameplayScreen screen;
        static CampaignRetryReport review;
        static int reviewLevel;
        static void Note(string text)
        {
            Debug.Log("Campaign player review "+reviewLevel+" "+text);
            captureDeadline=EditorApplication.timeSinceStartup+100;
        }
        static IEnumerator FlattenReview(IEnumerator run)
        {
            var stack=new Stack<IEnumerator>(); stack.Push(run);
            while(stack.Count>0)
            {
                // Native focus may change while another test player is foreground.
                // Dismiss the real settings page through the same Resume button action.
                if(screen)
                {
                    var settings=screen.GetComponent<GameplaySettingsController>();
                    if(settings && settings.IsSettingsVisible)
                        screen.GetComponent<GameplaySettingsModal>().Requested("resume");
                }
                var top=stack.Peek();
                if(!top.MoveNext()){stack.Pop();continue;}
                if(top.Current is IEnumerator nested)stack.Push(nested);
                else yield return null;
            }
        }
        [InitializeOnLoadMethod] static void ResumeCampaignReview()
        {
            if(SessionState.GetBool(CaptureKey,false) && (NaturalLossReview || Environment.GetEnvironmentVariable("HOTR_CAMPAIGN_REVIEW")=="retry"))
                capture=FlattenReview(CampaignRetries());
        }
        public static void RunCampaignRetries(){capture=FlattenReview(CampaignRetries());CaptureOpenings();}
        static void RecordRetry(string status)
        {
            review.status=status;
            File.WriteAllText(Path.Combine(ScreenshotFolder,NaturalLossReview?"NaturalLosses.json":"Retries.json"),JsonUtility.ToJson(review,true));
        }
        static void CheckStarters(PreLevelAssets assets)
        {
            foreach(var asset in assets.gameplay.boards.levels.Take(100))
            {
                var level=JsonUtility.FromJson<LevelData>(asset.text);
                for(int mask=0;mask<16;mask++)
                {
                    var preview=new PreLevelSession(new[]{1,1,1,1});
                    preview.Open(level.globalLevel,5,null,0,0,"",false,level);
                    bool accepted=true;
                    for(int i=0;i<4;i++)if((mask&(1<<i))!=0)accepted &= preview.Toggle(i);
                    Require(preview.TryBegin(out var ticket),"No preview ticket");
                    var board=new BoardModel(level);
                    Require(board.TryPlaceStartingPowers(ticket.powerKinds,out var message),level.id+" rejected a selectable starting power: "+message);
                    bool noSpace=new[]{26,39,52,69,73,89}.Contains(level.globalLevel);
                    Require(accepted==(!noSpace || mask==0) && (!noSpace || ticket.powerKinds.Length==0),level.id+" starting capacity");
                    if(accepted)review.acceptedStartingSelections++;else review.blockedStartingSelections++;
                }
            }
        }
        static void ClickVisible(Button button)
        {
            Canvas.ForceUpdateCanvases();
            var t=(RectTransform)button.transform;
            var data=new PointerEventData(EventSystem.current){position=t.TransformPoint(t.rect.center),button=PointerEventData.InputButton.Left};
            var hits=new List<RaycastResult>(); EventSystem.current.RaycastAll(data,hits);
            Require(button.interactable && hits.Count>0 && hits[0].gameObject.GetComponentInParent<Button>()==button,
                button.name+" is not reachable through the tutorial shield. Top hit "+hits.FirstOrDefault().gameObject);
            ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerClickHandler);
        }
        static IEnumerator AwaitLaunch(List<string> seen)
        {
            screen=null;
            do {
                yield return null;
                screen=UnityEngine.Object.FindFirstObjectByType<GameplayScreen>();
                if(!screen)continue;
                var hud=screen.GetComponent<GameplayHUD>();
                if(!hud)continue;
                hud.VerificationObstacleForeground=true;
                if(hud.ObstacleIntroductionVisible && !seen.Contains(hud.ObstacleIntroductionFamily))seen.Add(hud.ObstacleIntroductionFamily);
            } while(!screen || !screen.CanAct);
            screen.playbackSpeed=12; yield return null;
        }
        static string Guide(GameplayScreen game)
        {
            var b=game.Model;
            if(game.EarlyMatchActive)return "match";
            if(b.OpeningHammerPending)return "Hammer";
            if(b.GuidedOpeningRamPending)return "Ram";
            if(b.GuidedOpeningAxePending)return "Axe";
            if(b.OpeningAtlasPending)return "Atlas";
            if(b.LaserOpeningPending442)return "Guardian Seal";
            if(b.MillCartOpeningPending)return "Turtle";
            if(Member<bool>(game,"cameraLesson"))return "Camera hint";
            return "none";
        }
        static void CheckVisibleText(Text label)
        {
            var copy=label.text;
            Require(label.isActiveAndEnabled && !string.IsNullOrWhiteSpace(copy) &&
                copy.All(c=>char.IsWhiteSpace(c) || label.font.HasCharacter(c)),"Missing tutorial text or glyph: "+copy);
            var fitted=label.cachedTextGenerator;
            var settings=label.GetGenerationSettings(label.rectTransform.rect.size);
            settings.resizeTextForBestFit=false;
            settings.fontSize=fitted.fontSizeUsedForBestFit;
            settings.verticalOverflow=VerticalWrapMode.Overflow;
            using(var full=new TextGenerator())
            {
                full.Populate(copy,settings);
                Require(fitted.lineCount>0 && full.characterCountVisible>0 &&
                    fitted.characterCountVisible==full.characterCountVisible,"Clipped tutorial text: "+copy);
            }
        }
        static IEnumerator CheckLessonLocales(RetryRow row,string step)
        {
            int previous=GameLocale.Current;
            var hud=screen.GetComponent<GameplayHUD>();
            var captions=new HashSet<string>();
            try
            {
                for(int locale=0;locale<GameLocale.Codes.Length;locale++)
                {
                    GameLocale.Select(locale);
                    yield return null;
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    var label=Member<Text>(hud,"guardianCaption442");
                    CheckVisibleText(label);
                    Require(captions.Add(label.text),"Tutorial caption did not switch to "+GameLocale.Codes[locale]);
                    if(row.level==12)CheckVisibleText(Member<Text>(hud,"hammerFreeLabel"));
                    row.renderedLessons.Add(step+"/"+GameLocale.Codes[locale]);
                    if(row.level==12 && step=="explain" && locale==2)
                        yield return CapturePlate("Level012-Explain-fr.png");
                }
            }
            finally {GameLocale.Select(previous);}
            yield return null;
            yield return null;
        }
        static void CheckSelectionBackdrop(GameplayScreen game,GameplayHUD hud,int kind)
        {
            Canvas.ForceUpdateCanvases();
            var shade=hud.GetComponentInChildren<BoosterSelectionShade>();
            if(kind<0){Require(!shade,"Booster backdrop still covers ordinary play");return;}
            Require(shade && !shade.raycastTarget && !shade.maskable && shade.color==new Color(0,0,0,.76f),"Missing black, non-interactive booster backdrop");
            var frames=Member<Image[]>(hud,"boosterFrames");
            for(int i=0;i<frames.Length;i++)
                Require((frames[i].depth>shade.depth)==(i==kind),"Only the selected icon panel draws above the backdrop");
            Require(Member<Button>(hud,"settings").image.depth<shade.depth && Member<Text>(hud,"moves").depth<shade.depth,"Settings or move counter above backdrop");
            var mesh=shade.canvasRenderer.GetMesh();
            var vertices=mesh.vertices;
            Require(mesh.colors32.All(c=>c.r==0 && c.g==0 && c.b==0 && c.a>=190 && c.a<=197),"Unexpected backdrop tint");
            var painted=new List<Rect>();
            for(int i=0;i<vertices.Length;i+=4)painted.Add(Rect.MinMaxRect(vertices[i].x,vertices[i].y,vertices[i+2].x,vertices[i+2].y));
            void Check(Vector2 pixel,bool dim){
                RectTransformUtility.ScreenPointToLocalPointInRectangle(shade.rectTransform,pixel,null,out var local);
                Require(painted.Count(r=>r.Contains(local))==(dim?1:0),"Incorrect exterior shading at "+pixel);
            }
            var level=game.Model.Level;
            var camera=Member<Camera>(game,"view");var root=Member<Transform>(game,"root");
            for(int y=0;y<level.rows;y++)for(int x=0;x<level.columns;x++){
                var cell=new Vector2(x-(level.columns-1)*.5f,y-(level.rows-1)*.5f);
                foreach(float d in new[]{-.45f,0,.45f})
                    Check(camera.WorldToScreenPoint(root.TransformPoint(cell+new Vector2(d,d))),!game.Model.Inside(x,y));
            }
            foreach(float x in new float[]{1,Screen.width-1})foreach(float y in new float[]{1,Screen.height-1})Check(new Vector2(x,y),true);
        }
        static IEnumerator CheckStockedBoosterSelection(GameplayScreen game,HomeLevelFlow flow)
        {
            var hud=game.GetComponent<GameplayHUD>();
            var buttons=Member<Button[]>(hud,"boosterButtons");
            var stock=flow.ToolStockSnapshot();
            int moves=game.Model.Moves;
            CheckSelectionBackdrop(game,hud,-1);
            yield return CapturePlate("Stocked-Idle.png");
            foreach(int kind in new[]{0,1,2}){
                ClickVisible(buttons[kind]);yield return null;yield return null;
                CheckSelectionBackdrop(game,hud,kind);
                yield return CapturePlate($"Stocked-{(BoosterKind)kind}.png");
            }
            ClickVisible(buttons[2]);yield return null;yield return null;
            CheckSelectionBackdrop(game,hud,-1);
            ClickVisible(buttons[1]);yield return null;
            game.SetPause(true);CheckSelectionBackdrop(game,hud,-1);game.SetPause(false);yield return null;
            CheckSelectionBackdrop(game,hud,-1);
            Require(flow.ToolStockSnapshot().SequenceEqual(stock) && game.Model.Moves==moves,"Switch, cancellation or pause spent a tool or move");
            game.playbackSpeed=1;
            ClickVisible(buttons[3]);yield return null;yield return null;
            CheckSelectionBackdrop(game,hud,3);
            yield return CapturePlate("Stocked-Atlas.png");
            game.playbackSpeed=12;while(game.Busy)yield return null;yield return null;
            CheckSelectionBackdrop(game,hud,-1);
            stock[3]--;
            Require(flow.ToolStockSnapshot().SequenceEqual(stock) && game.Model.Moves==moves,"Atlas must shuffle once on the icon tap");
            review.stockedBoosterChecks.AddRange(new[]{"Hammer","switch to Axe","switch to Ram","cancel","pause","Atlas shuffle"});
        }
        static void CheckBoosterSpotlight(GameplayScreen game,GameplayHUD hud,RetryRow row,int kind,bool retry)
        {
            Canvas.ForceUpdateCanvases();
            var shade=hud.GetComponentsInChildren<BoosterBoardShade>().Single(s=>s.HasBoardMask);
            Require(shade.isActiveAndEnabled && shade.raycastTarget==(kind!=0) && shade.color.a>=.7f,"Incorrect booster aiming shade or input shield");
            var level=game.Model.Level;
            var camera=Member<Camera>(game,"view");
            var board=Member<Transform>(game,"root");
            var vertices=shade.canvasRenderer.GetMesh().vertices;
            bool Target(int x,int y)=>kind==0?x==level.freeOpeningHammerX && y==level.freeOpeningHammerY:
                kind==1?x==level.freeOpeningAxeColumn:kind==2 && y==level.freeOpeningRamRow;
            int bright=level.activeCells.Count(c=>Target(c.x,c.y)),dimmed=level.activeCells.Length-bright;
            Require(vertices.Length==dimmed*4,"The shade must draw one quad per non-target tile");
            var painted=new List<Rect>();
            for(int i=0;i<vertices.Length;i+=4)
                painted.Add(Rect.MinMaxRect(vertices[i].x,vertices[i].y,vertices[i+2].x,vertices[i+2].y));
            var samples=new[]{new Vector2(-.45f,-.45f),new Vector2(.45f,.45f),Vector2.zero};
            for(int y=0;y<level.rows;y++)for(int x=0;x<level.columns;x++)
            {
                bool active=game.Model.Inside(x,y),target=active && Target(x,y);
                var center=new Vector2(x-(level.columns-1)*.5f,y-(level.rows-1)*.5f);
                foreach(var sample in samples)
                {
                    Vector2 pixel=camera.WorldToScreenPoint(board.TransformPoint(center+sample));
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(shade.rectTransform,pixel,null,out var local);
                    Require(painted.Any(rect=>rect.Contains(local))==(active && !target),$"L{row.level} incorrect shade at ({x},{y})");
                    if(kind==1 || kind==2){
                        bool accepts=kind==1?hud.AllowsOpeningAxeTarget432(pixel):hud.AllowsOpeningRamTarget425(pixel);
                        Require(accepts==target && ((RamSpotlight425)shade).IsRaycastLocationValid(pixel,null)==!target,"Board input and spotlight differ");
                        var card=kind==1?hud.OpeningAxeCardScreen432:hud.OpeningRamCardScreen425;
                        Require(!target || !card.Contains(pixel),"The instruction covers a selectable tile");
                    }
                    if(kind==3)Require(((RamSpotlight425)shade).IsRaycastLocationValid(pixel,null)==!hud.OpeningAtlasConfirmScreen441.Contains(pixel),"Only the Shuffle control accepts board-area input");
                }
            }
            row.spotlightChecks.Add($"{(retry?"retry":"first")}: {bright} target tiles, {dimmed} dimmed");
        }
        static IEnumerator CheckBoosterAimLocales(RetryRow row,GameplayHUD hud,int kind)
        {
            int previous=GameLocale.Current;
            var body=kind==1?Member<Text>(hud,"axeBody432"):kind==2?Member<Text>(hud,"ramBody425"):Member<Text>(hud,"atlasBody441");
            var captions=new HashSet<string>();
            try{
                for(int locale=0;locale<GameLocale.Codes.Length;locale++){
                    GameLocale.Select(locale);yield return null;yield return null;Canvas.ForceUpdateCanvases();
                    CheckVisibleText(body);
                    Require(captions.Add(body.text),"Booster instruction failed to switch locale");
                    if(kind==3)CheckVisibleText(Member<Text>(hud,"atlasConfirmText441"));
                    row.renderedLessons.Add("aim/"+GameLocale.Codes[locale]);
                }
            }finally{GameLocale.Select(previous);}
            yield return null;yield return null;
        }
        static IEnumerator CompleteGuide(RetryRow row,bool retry)
        {
            if(row.level==29)
            {
                // Seed 14 reproduces the formerly inescapable mandatory shuffle.
                var cp=screen.Model.Checkpoint();cp.random=14;
                var fixedSeed=BoardModel.FromCheckpoint(screen.Model.Level,cp);
                SetMember(screen,"board",fixedSeed);SetMember(screen,"idle",fixedSeed.Snapshot());
            }
            var g=screen;var b=g.Model;var hud=g.GetComponent<GameplayHUD>();
            string guide=Guide(g);
            if(retry)row.retryGuide=guide;else row.firstGuide=guide;
            int n=b.Level.globalLevel,turn=b.Turn,moves=b.Moves;
            if(GameplayScreen.HasMatchLesson(n))
                Require(g.EarlyMatchActive==!retry,"L"+n+" first/retry match lesson "+guide);
            if(g.EarlyMatchActive)
            {
                yield return CheckLessonLocales(row,"swap");
                var from=Member<Cell>(g,"lessonFrom");var to=Member<Cell>(g,"lessonTo");
                var wrong=b.LegalSwaps().First(pair=>!pair.Any(c=>c.x==from.x && c.y==from.y));
                Gesture(g,"PlayerSwap",wrong[0].x,wrong[0].y,wrong[1].x,wrong[1].y);
                Require(b.Turn==turn && b.Moves==moves && hud.GuardianGuideVisible442,"Unrelated move or missing spotlight");
                row.wrongInputBlocked=true;
                Gesture(g,"PlayerSwap",from.x,from.y,to.x,to.y);while(g.Busy)yield return null;
                if(n==5)
                {
                    var seeker=Member<Cell>(g,"lessonFrom");
                    Require(seeker!=null && b.At(seeker.x,seeker.y)?.power==11,"New Seeker target after gravity");
                    yield return CheckLessonLocales(row,"seeker");
                    yield return CapturePlate("Level005-Seeker.png");
                    Gesture(g,"PlayerTap",seeker.x==0?1:0,seeker.y);Require(b.Turn==turn+1,"Wrong second tap");
                    Gesture(g,"PlayerTap",seeker.x,seeker.y);while(g.Busy)yield return null;
                }
                Require(!g.EarlyMatchActive && b.Turn==turn+(n==5?2:1),"Lesson did not release input");
            }
            if(b.OpeningHammerPending || b.GuidedOpeningRamPending || b.GuidedOpeningAxePending || b.OpeningAtlasPending)
            {
                int kind=b.OpeningHammerPending?0:b.GuidedOpeningAxePending?1:b.GuidedOpeningRamPending?2:3;
                var stock=g.SharedToolInventory;int before=stock.Count((BoosterKind)kind);
                if(!retry)row.stockBeforeFree=before;
                Require(before==0,"Verify the free charge with empty owned stock");
                int x=kind==0?b.Level.freeOpeningHammerX:kind==1?b.Level.freeOpeningAxeColumn:b.Level.columns/2;
                int y=kind==0?b.Level.freeOpeningHammerY:kind==2?b.Level.freeOpeningRamRow:b.Level.rows/2;
                var button=Member<Button[]>(hud,"boosterButtons")[kind];
                CheckSelectionBackdrop(g,hud,-1);
                if(kind==0 && !retry)yield return CheckLessonLocales(row,"discover");
                if(kind==0){Gesture(g,"PlayerTap",x,y);Require(b.OpeningHammerPending && Member<int>(g,"hammerStage")==0,"Hammer bypassed discovery");}
                if(kind==1)Require(!hud.OpeningAxeExplanationSeen432,"Axe must restart at discovery");
                if(kind==2)Require(!hud.OpeningRamExplanationSeen425,"Ram must restart at discovery");
                if(kind==3)Require(!hud.OpeningAtlasExplanationSeen441,"Atlas must restart at discovery");
                ClickVisible(button);yield return null;
                yield return null;CheckSelectionBackdrop(g,hud,kind);
                if(kind!=3){
                    var shield=hud.GetComponentsInChildren<RamSpotlight425>().Single();
                    Require(shield.raycastTarget && shield.canvasRenderer.GetMesh().colors32.All(c=>c.a==0),"Explanation covers the playable board or drops its input shield");
                    if(!retry && kind!=0)yield return CapturePlate($"Level{n:D3}-Explain.png");
                }
                if(kind==0){Require(Member<int>(g,"hammerStage")==1,"Hammer explanation missing");if(!retry){yield return CheckLessonLocales(row,"explain");yield return CapturePlate("Level012-Explain.png");}}
                if(kind!=3){ClickVisible(button);yield return null;}
                CheckBoosterSpotlight(g,hud,row,kind,retry);
                CheckSelectionBackdrop(g,hud,kind);
                if(kind!=0 && !retry)yield return CheckBoosterAimLocales(row,hud,kind);
                yield return CapturePlate($"Level{n:D3}-{(retry?"RetryAim":"Aim")}.png");
                Gesture(g,"PlayerTap",(x+1)%b.Level.columns,(y+1)%b.Level.rows);
                if(kind==1)Gesture(g,"PlayerTap",x,0); // An empty cell in the highlighted column.
                Require(Guide(g)==guide && b.Moves==moves && stock.Count((BoosterKind)kind)==before,"Wrong target spent free action");
                row.wrongInputBlocked=true;
                if(kind==3)ClickVisible(hud.GetComponentsInChildren<Button>().Single(v=>v.name=="Confirm free shuffle"));
                else Gesture(g,"PlayerTap",x,y);
                while(g.Busy)yield return null;
                yield return null;
                Require(!hud.GetComponentsInChildren<BoosterBoardShade>().Any(s=>s.HasBoardMask),"Booster spotlight remained after the free action");
                CheckSelectionBackdrop(g,hud,-1);
                Require(Guide(g)=="none" && b.Turn==turn && b.Moves==moves && stock.Count((BoosterKind)kind)==before,
                    $"L{n} seed {g.CurrentSeed}: {Guide(g)}, turn {b.Turn}, moves {b.Moves}, stock {stock.Count((BoosterKind)kind)}, message {Member<string>(g,"uiHint")}");
                row.freeStockPreserved=true;row.freeToolActions++;
            }
            while(b.LaserOpeningPending442 || b.MillCartOpeningPending)
            {
                var pair=b.MillCartOpeningPending?b.Level.millCartOpeningSwap:
                    b.LegalSwaps().First(p=>b.IsLaserOpeningSwap442(p[0].x,p[0].y,p[1].x,p[1].y));
                int before=b.Turn;Gesture(g,"PlayerSwap",pair[0].x,pair[0].y,pair[1].x,pair[1].y);
                while(g.Busy)yield return null;
                Require(b.Turn==before+1,"Required opening rejected");
            }
        }
        static IEnumerator ReachContinueOffer(PersonalRun route=null)
        {
            var model=screen.Model;
            if(route==null)
            {
                var checkpoint=model.Checkpoint();checkpoint.board.moves=1;
                model=BoardModel.FromCheckpoint(model.Level,checkpoint);
                SetMember(screen,"board",model);SetMember(screen,"idle",model.Snapshot());
                var pair=model.LegalSwaps().FirstOrDefault();
                if(pair!=null)Gesture(screen,"PlayerSwap",pair[0].x,pair[0].y,pair[1].x,pair[1].y);
                else {var power=model.Pieces.Values.First(p=>p.family=="power"&&!p.CameraBound);Gesture(screen,"PlayerTap",power.x,power.y);}
            }
            else
            {
                int skip=model.Turn; // The Guardian lesson has already accepted its first two moves.
                foreach(var line in route.gestures.Skip(skip))
                {
                    var fields=line.Split(new[]{' '},5);int turn=int.Parse(fields[0]);
                    Require(fields[3]=="accepted" && turn==model.Turn && screen.CanAct,"Wrong point in personal playthrough");
                    var a=fields[1].Split(',');var z=fields[2].Split(',');
                    int x=int.Parse(a[0])-1,y=model.Level.rows-int.Parse(a[1]);
                    int tx=int.Parse(z[0])-1,ty=model.Level.rows-int.Parse(z[1]);
                    if(x==tx && y==ty)Gesture(screen,"PlayerTap",x,y);
                    else Gesture(screen,"PlayerSwap",x,y,tx,ty);
                    Require(model.Turn==turn+1,"The rendered game rejected a personally chosen move at turn "+turn);
                    if(turn%8==0)Note("personal playthrough turn "+turn);
                    while(screen.Busy)yield return null;
                }
                var goals=model.Goals.Where(g=>g.Value>0).Select(g=>g.Key+"="+g.Value).OrderBy(s=>s);
                Require(model.Turn==route.movesUsed && model.Moves==0 && model.Status==route.status &&
                    goals.SequenceEqual(route.remainingGoals.OrderBy(s=>s)),"Natural loss differs from the original personal attempt");
            }
            Require(model.Status=="Out of moves","Final input did not exhaust the attempt");
            var loss=screen.GetComponent<NoMovesController>();
            double until=EditorApplication.timeSinceStartup+55;
            while(!loss.Active||loss.Page.Screen!="offer")
            {
                Require(EditorApplication.timeSinceStartup<until,
                    $"L{reviewLevel} waiting for Continue: {loss.Active}/{loss.Page.Screen}, board {model.Status}, busy {screen.Busy}, paused {Member<bool>(screen,"pause")}");
                yield return null;
            }
        }
        static IEnumerator CampaignRetries()
        {
            Application.runInBackground=true;
            review=new CampaignRetryReport{unity=Application.unityVersion};
            var assets=AssetDatabase.LoadAssetAtPath<PreLevelAssets>(PreLevelAsset);
            if(!NaturalLossReview){Note("checking 1,600 preview selections");CheckStarters(assets);}
            var routes=NaturalLossReview?JsonUtility.FromJson<RecordedCampaign>(File.ReadAllText(Environment.GetEnvironmentVariable("HOTR_CAMPAIGN_JOURNAL"))).levels:null;
            var numbers=NaturalLossReview?new[]{13,30}:Enumerable.Range(1,100).Where(n=>{
                var l=JsonUtility.FromJson<LevelData>(assets.gameplay.boards.levels[n-1].text);
                return n==2 || GameplayScreen.HasMatchLesson(n) || new[]{12,17,22,29,30,51,52}.Contains(n) ||
                    ObstacleIntroductionRules.Plan(l,n-1,false,false).Length>0;
            }).ToArray();
            foreach(int n in numbers)
            {
                reviewLevel=n;Note("first launch");
                void UseTransient(Scene scene,LoadSceneMode mode){var page=UnityEngine.Object.FindFirstObjectByType<FirstStartPage>();if(page)page.reviewAlways=true;}
                SceneManager.sceneLoaded+=UseTransient;
                EditorSceneManager.LoadSceneInPlayMode("Assets/HeartOfTheRain/App/FirstStart/Scenes/M65_First_Start.unity",new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                SceneManager.sceneLoaded-=UseTransient;
                var first=UnityEngine.Object.FindFirstObjectByType<FirstStartPage>();while(!first.Initialized)yield return null;
                first.Request("skip");first.Request("skip");
                var home=first.GetComponent<HomePage>();var host=home.GetComponent<PlayerProfileHost>();
                Require(host.IsTransient,"Disposable profile required");
                host.Service.Change(p=>{p.completed=n-1;p.currentLevel=n;return true;});
                // A player already in Chapter 2 has finished the Chapter 1 chest on Home.
                for(int chapter=1;chapter<=(n-1)/CampaignProgression.LevelsPerChapter;chapter++)
                {
                    host.Service.OpenChapterChest(chapter);
                    host.Service.AcknowledgeChapterChest(chapter);
                }
                host.Service.Change(p=>{p.lives=5;p.tools=n==2?new[]{2,2,2,2}:new int[4];p.coins=1600;return true;});
                host.Refresh();
                var flow=home.GetComponent<HomeLevelFlow>();var modal=home.GetComponent<PreLevelModal>();
                var row=new RetryRow{level=n};
                flow.Open(n);modal.Requested("play");yield return AwaitLaunch(row.firstCards);
                var definition=screen.Model.Level;
                var route=routes?.Single(r=>r.level==n);
                if(route!=null)
                {
                    var cp=screen.Model.Checkpoint();
                    cp.random=new BoardModel(definition,(uint)route.seed).Checkpoint().random;
                    var authored=BoardModel.FromCheckpoint(definition,cp);
                    SetMember(screen,"board",authored);SetMember(screen,"idle",authored.Snapshot());
                }
                Require(row.firstCards.SequenceEqual(ObstacleIntroductionRules.Plan(definition,n-1,false,false).Select(c=>c.Family)),"First-entry card sequence");
                if(GameplayScreen.HasMatchLesson(n)||n==12)yield return CapturePlate($"Level{n:D3}-First.png");
                yield return CompleteGuide(row,false);
                if(n==2)yield return CheckStockedBoosterSelection(screen,flow);
                var paid=flow.ToolStockSnapshot();
                string attempt=Member<string>(flow,"attemptId");
                Note("out of moves");
                yield return ReachContinueOffer(route);
                var loss=screen.GetComponent<NoMovesController>();
                row.livesAtOffer=host.Service.Read().lives;
                if(route!=null)yield return CapturePlate($"Level{n:D3}-NaturalLoss.png");
                if(n==12)
                {
                    yield return CapturePlate("Level012-Offer.png");
                    var current=screen.Model;
                    loss.Request("play");while(loss.Active)yield return null;
                    row.continuedSameAttempt=current==screen.Model && current.Moves==5 && !current.OpeningHammerPending &&
                        Member<string>(flow,"attemptId")==attempt && host.Service.Read().lives==5 && host.Service.Read().coins==700;
                    Require(row.continuedSameAttempt,"Continue restarted the lesson or charged the wrong balance");
                    yield return ReachContinueOffer();
                }
                loss.Request("back");loss.Request("end");while(!flow.RetryVisible)yield return null;
                row.livesAfterLoss=host.Service.Read().lives;
                Require(row.livesAtOffer==5 && row.livesAfterLoss==4 && host.Service.Read().attempts.Single(a=>a.id==attempt).state=="Lost","Loss settlement");
                // Exercise returning Home as well as the direct Try Again button.
                row.fromHome=n==4 || n==22 || n==61;
                if(row.fromHome){modal.Requested("close");flow.Open(n);}
                Note("retry");modal.Requested("play");yield return AwaitLaunch(row.retryCards);
                row.newAttempt=Member<string>(flow,"attemptId")!=attempt && screen.Model.Turn==0;
                Require(row.newAttempt && row.retryCards.Count==0 && row.livesAfterLoss==host.Service.Read().lives,"Duplicate card, attempt, or life debit on retry");
                if(new[]{1,5,12,17,22,29,30,51,52,70}.Contains(n))yield return CapturePlate($"Level{n:D3}-Retry.png");
                yield return CompleteGuide(row,true);
                bool mandatory=new[]{12,17,22,29,30,51,52}.Contains(n);
                Require(mandatory?row.retryGuide==row.firstGuide && row.retryGuide!="none":row.retryGuide=="none","Incorrect retry tutorial on "+n);
                Require(flow.ToolStockSnapshot().SequenceEqual(paid),"Durable tool inventory changed");
                var b=screen.Model;
                var ordinary=b.LegalSwaps().FirstOrDefault();
                if(ordinary!=null)Gesture(screen,"PlayerSwap",ordinary[0].x,ordinary[0].y,ordinary[1].x,ordinary[1].y);
                else {var power=b.Pieces.Values.First(p=>p.family=="power"&&!p.CameraBound);Gesture(screen,"PlayerTap",power.x,power.y);}
                Require(b.Turn>0 && b.Moves<b.Level.movesProposal,"Retry does not accept regular input");
                row.retryMoves=b.Moves;review.levels.Add(row);RecordRetry("IN_PROGRESS");
            }
            RecordRetry("PASS");
        }
    }
}
#endif
