#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        [Serializable] sealed class PlayerTutorialReport
        {
            public string status, unity, device;
            public int width,height;
            public List<PlayerTutorialLevel> levels=new List<PlayerTutorialLevel>();
        }
        [Serializable] sealed class PlayerTutorialLevel
        {
            public int level;
            public string card="",sprite="",screenshot="";
            public List<string> renderedLocales=new List<string>();
            public List<string> cameraGuideFrames=new List<string>();
            public bool retrySuppressed,completedSuppressed,startedSuppressed,foregroundResumed,inputShield,ordinaryGuide,optionalToolHelp;
            public bool cameraReleasedBomb,cameraAlternativeAccepted;
            public double readingSeconds;
        }
        static readonly Dictionary<int,string> ChapterIntroductions=new Dictionary<int,string>
        {
            {51,"millcart"},{52,"millcart"},{61,"pumpkin"},{70,"camera"},{71,"syrupbottle"},{81,"ironseal"},{91,"swordrack"}
        };
        [InitializeOnLoadMethod] static void ResumePlayerTutorials()
        {
            if(SessionState.GetBool(CaptureKey,false)&&Environment.GetEnvironmentVariable("HOTR_START_TEST_MODE")=="Cards") capture=PlayerTutorials();
        }
        public static void CapturePlayerTutorials(){capture=PlayerTutorials();CaptureOpenings();}

        static RectTransform TutorialNode(Component parent,string name)=>parent.GetComponentsInChildren<RectTransform>().Single(node=>node.name==name);
        static void AssertCardText(RectTransform node,string expected)
        {
            var rich=node.GetComponent<TMPro.TMP_Text>();
            if(rich)
            {
                rich.ForceMeshUpdate();
                Require(rich.text==expected&&!rich.isTextOverflowing&&rich.textInfo.characterCount>0,"Clipped or missing "+node.name);
                return;
            }
            var text=node.GetComponent<Text>();
            Require(text&&text.isActiveAndEnabled&&text.text==expected&&expected.All(c=>char.IsWhiteSpace(c)||text.font.HasCharacter(c)),"Incorrect copy or missing glyphs in "+node.name);
            var fitted=text.cachedTextGenerator;
            var settings=text.GetGenerationSettings(node.rect.size);
            settings.resizeTextForBestFit=false;
            settings.fontSize=fitted.fontSizeUsedForBestFit;
            settings.verticalOverflow=VerticalWrapMode.Overflow;
            using(var full=new TextGenerator())
            {
                full.Populate(expected,settings);
                Require(fitted.lineCount>0&&fitted.characterCountVisible>=full.characterCountVisible,"Clipped copy in "+node.name);
            }
        }
        static void VerifyLocalizedCard(GameplayHUD hud,ObstacleIntroductionCard card,int locale,Sprite sprite)
        {
            var dialog=TutorialNode(hud,"Dialog");
            var title=TutorialNode(dialog,"Obstacle intro title");
            var body=TutorialNode(dialog,"Obstacle intro instructions");
            var rail=TutorialNode(dialog,"Obstacle intro countdown");
            AssertCardText(title,card.Title(locale));
            AssertCardText(body,card.Instruction(locale));
            var corners=new Vector3[4];
            body.GetWorldCorners(corners);
            float bodyBottom=corners.Min(p=>p.y);
            rail.GetWorldCorners(corners);
            Require(bodyBottom>corners.Max(p=>p.y),"Instructions overlap reading timer.");
            var artwork=TutorialNode(dialog,"Obstacle intro artwork").GetComponent<Image>();
            Require(artwork.sprite==sprite&&artwork.preserveAspect&&dialog.parent.GetComponent<Image>().raycastTarget&&!dialog.GetComponentsInChildren<Button>().Any(),"Card art or modal shield differs.");
        }

        static IEnumerator PlayerTutorials()
        {
            var assets=AssetDatabase.LoadAssetAtPath<PreLevelAssets>(PreLevelAsset);
            var game=new GameObject("Player tutorial review").AddComponent<GameplayScreen>();
            var stock=new BoosterInventory{hammer=3,axe=3,ram=3,atlas=3};
            game.SharedToolInventory=stock;
            game.uiAssets=assets.gameplay;
            game.initialLevel=51;
            game.showLevelIntro=false;
            game.HintsEnabled=false;
            game.ReviewInputBlocked=true;
            game.SettingsBlocked=()=>game.ReviewInputBlocked;
            Application.runInBackground=true;
            while(Screen.width!=CaptureWidth||Screen.height!=CaptureHeight||!game.Ready)yield return null;
            var hud=game.GetComponent<GameplayHUD>();
            var report=new PlayerTutorialReport{status="IN_PROGRESS",unity=Application.unityVersion,device=SystemInfo.graphicsDeviceName,width=Screen.width,height=Screen.height};
            string path=Path.Combine(ScreenshotFolder,"Cards.json");
            foreach(int number in Enumerable.Range(51,50))
            {
                captureDeadline=EditorApplication.timeSinceStartup+90;
                GameLocale.Select(0);
                var level=JsonUtility.FromJson<LevelData>(assets.gameplay.boards.levels[number-1].text);
                var row=new PlayerTutorialLevel{level=number};
                game.ReviewInputBlocked=true;
                if(game.CurrentLevel!=number)game.Load(number-1,(uint)level.tileSeed);
                do{yield return null;}while(!game.InitializationComplete||game.Busy);
                var plan=ObstacleIntroductionRules.Plan(level,number-1,false,false);
                row.retrySuppressed=ObstacleIntroductionRules.Plan(level,number-1,true,false).Length==0;
                row.completedSuppressed=ObstacleIntroductionRules.Plan(level,number,false,false).Length==0;
                row.startedSuppressed=ObstacleIntroductionRules.Plan(level,number-1,false,true).Length==0;
                Require(row.retrySuppressed&&row.completedSuppressed&&row.startedSuppressed,"Unexpected repeat on "+number);
                var board=game.Model;
                Require(board.Level.globalLevel==number&&!board.OpeningAxePending&&!board.OpeningRamPending&&!board.OpeningHammerPending&&!board.OpeningAtlasPending,"Unexpected compulsory tool on "+number);
                Require(ChapterIntroductions.TryGetValue(number,out var family)?plan.Length==1&&plan[0].Family==family:plan.Length==0,"Unexpected first-entry card on "+number);
                if(plan.Length>0)
                {
                    var card=plan.Single();
                    var sprite=game.ObstacleIntroductionSprite(card.ArtKey);
                    Require(sprite,"Missing live art "+card.ArtKey);
                    row.card=card.Family;
                    row.sprite=sprite.name;
                    for(int locale=0;locale<GameLocale.Codes.Length;locale++)
                    {
                        GameLocale.Select(locale);
                        hud.VerificationObstacleForeground=true;
                        int closed=0;
                        hud.ShowObstacleIntroduction(card,()=>closed++,sprite,locale%2==1);
                        while(hud.ObstacleIntroductionFullyVisibleSeconds<.1&&closed==0)yield return null;
                        Canvas.ForceUpdateCanvases();
                        VerifyLocalizedCard(hud,card,locale,sprite);
                        hud.ShowPause();
                        game.SelectBooster(0);
                        game.UseBooster(BoosterKind.Hammer,0,0);
                        Require(hud.IsBlocking&&hud.ObstacleIntroductionVisible&&!game.CanAct&&ArtField<int>(game,"boosterSelection")==-1&&board.Turn==0&&board.Moves==level.movesProposal&&stock.hammer==3,"Card input leaked on "+number);
                        row.inputShield=true;
                        row.renderedLocales.Add(GameLocale.Codes[locale]);
                        if(locale!=4){hud.Close(false);continue;}
                        row.screenshot="Introduction"+number+".png";
                        var plate=CapturePlate(row.screenshot);
                        while(plate.MoveNext())yield return null;
                        hud.VerificationObstacleForeground=false;
                        yield return null;
                        yield return null;
                        double held=hud.ObstacleIntroductionFullyVisibleSeconds;
                        double until=Time.realtimeSinceStartupAsDouble+.25;
                        while(Time.realtimeSinceStartupAsDouble<until)yield return null;
                        Require(closed==0&&Math.Abs(held-hud.ObstacleIntroductionFullyVisibleSeconds)<.012,"Background timer advanced on "+number);
                        hud.VerificationObstacleForeground=true;
                        while(closed==0)yield return null;
                        yield return null;
                        row.foregroundResumed=true;
                        row.readingSeconds=hud.LastObstacleIntroductionVisibleSeconds;
                        Require(closed==1&&row.readingSeconds>=card.ReadSeconds&&!hud.IsBlocking&&board.Turn==0&&stock.hammer==3,"Incomplete foreground reading on "+number);
                    }
                }
                game.ReviewInputBlocked=false;
                game.SetPause(false);
                yield return null;
                if(number==70)
                {
                    // HomeLevelFlow calls this when the first-use Camera card has completed.
                    game.BeginCameraLesson();
                    var swap=typeof(GameplayScreen).GetMethod("PlayerSwap",BindingFlags.NonPublic|BindingFlags.Instance);
                    var tap=typeof(GameplayScreen).GetMethod("PlayerTap",BindingFlags.NonPublic|BindingFlags.Instance);
                    int bombId=0;
                    for(int step=0;step<3;step++)
                    {
                        while(game.Busy)yield return null;
                        yield return null;
                        var expected=step==0?new[]{new Cell(2,7),new Cell(3,7)}:step==1?new[]{new Cell(4,9),new Cell(4,8)}:new[]{new Cell(4,7)};
                        string fingerprint=CampaignReplayRules.Fingerprint(board);
                        var match=board.CameraLessonHint();
                        var shown=ArtField<Cell[]>(game,"hintCells");
                        Require(match!=null&&shown!=null&&shown.Length==expected.Length&&expected.Select((c,i)=>c.x==shown[i].x&&c.y==shown[i].y&&c.x==match[i].x&&c.y==match[i].y).All(ok=>ok)&&
                            game.GetComponentsInChildren<SpriteRenderer>().Count(s=>s.enabled&&s.name=="Idle hint")==expected.Length&&CampaignReplayRules.Fingerprint(board)==fingerprint,"Missing or mutating Camera suggestion "+step);
                        string name="CameraGuide"+(step+1)+".png";
                        var frame=CapturePlate(name);
                        while(frame.MoveNext())yield return null;
                        row.cameraGuideFrames.Add(name);
                        if(step==0||step==1)swap.Invoke(game,new object[]{expected[0].x,expected[0].y,expected[1].x,expected[1].y});
                        else tap.Invoke(game,new object[]{expected[0].x,expected[0].y});
                        Require(board.Turn==step+1&&board.Moves==level.movesProposal-step-1,"The Camera suggestion failed to resolve.");
                        if(step==0)
                        {
                            var bomb=board.At(3,7);
                            Require(bomb?.power==21&&bomb.CameraTargeted,"The Camera did not mark the created Bomb.");
                            bombId=bomb.id;
                        }
                        if(step==1)Require(board.At(3,7)?.id==bombId&&board.At(3,7).CameraBound&&board.At(4,7)?.power==11&&board.At(4,7).CameraTargeted,"The Camera did not cage the Bomb and mark the Seeker.");
                    }
                    Require(board.Pieces.Values.Any(p=>p.id==bombId&&!p.CameraBound)&&!board.Pieces.Values.Any(p=>p.CameraBound),"The Seeker did not release the Bomb.");
                    row.cameraReleasedBomb=true;
                    while(game.Busy)yield return null;
                    game.Load(number-1,(uint)level.tileSeed);
                    do { yield return null; } while(!game.InitializationComplete||game.Busy);
                    yield return null;
                    Require(ArtField<Cell[]>(game,"hintCells")==null,"The first-encounter guide leaked into a reload without the card.");
                    game.BeginCameraLesson();
                    yield return null;
                    swap.Invoke(game,new object[]{1,7,2,7});
                    Require(game.Model.Turn==1&&game.Model.Moves==level.movesProposal-1,"A different legal Camera opening was blocked.");
                    row.cameraAlternativeAccepted=true;
                }
                if(board.MillCartOpeningPending)
                {
                    var pair=level.millCartOpeningSwap;
                    var unused=board.Level.initialTiles.First(tile=>Math.Abs(tile.x-pair[0].x)+Math.Abs(tile.y-pair[0].y)>1);
                    game.SelectBooster(0);
                    game.UseBooster(BoosterKind.Hammer,unused.x,unused.y);
                    Require(board.Turn==0&&board.Moves==level.movesProposal&&stock.hammer==3&&ArtField<int>(game,"boosterSelection")==-1,"A tool bypassed the ordinary tutorial.");
                    var swap=typeof(GameplayScreen).GetMethod("PlayerSwap",BindingFlags.NonPublic|BindingFlags.Instance);
                    swap.Invoke(game,new object[]{unused.x,unused.y,pair[1].x,pair[1].y});
                    Require(board.MillCartOpeningPending&&board.Turn==0,"Off-guide swipe consumed a move.");
                    Require(game.CanAct,"Guide never became interactive.");
                    swap.Invoke(game,new object[]{pair[0].x,pair[0].y,pair[1].x,pair[1].y});
                    Require(board.Turn==1&&board.Moves==level.movesProposal-1&&!BoardModel.FromCheckpoint(level,board.Checkpoint()).MillCartOpeningPending,"Guided swap did not survive resume.");
                    row.ordinaryGuide=true;
                    while(game.Busy)yield return null;
                }
                if(number==64||number==69)
                {
                    foreach(int locale in Enumerable.Range(0,GameLocale.Codes.Length))
                    {
                        GameLocale.Select(locale);
                        for(int tool=0;tool<3;tool++)
                        {
                            var hint=new[]{"Hammer: choose a tile","Axe: choose a column","Ram: choose a row"}[tool];
                            game.SelectBooster(tool);
                            yield return null;
                            var helper=TutorialNode(hud,"HUD helper").GetComponent<Text>();
                            Require(helper.isActiveAndEnabled&&helper.text==GameLocale.T(hint)&&ArtField<int>(game,"boosterSelection")==tool,"Missing paid-tool instruction on "+number);
                            game.SelectBooster(tool);
                            yield return null;
                            Require(ArtField<int>(game,"boosterSelection")==-1&&helper.text==""&&board.Turn==0&&stock.Count((BoosterKind)tool)==3,"Cancelling cost stock or left stale help.");
                        }
                    }
                    row.optionalToolHelp=true;
                }
                report.levels.Add(row);
                File.WriteAllText(path,JsonUtility.ToJson(report,true));
            }
            report.status="PASS";
            File.WriteAllText(path,JsonUtility.ToJson(report,true));
            UnityEngine.Object.Destroy(game.gameObject);
        }
    }
}
#endif
