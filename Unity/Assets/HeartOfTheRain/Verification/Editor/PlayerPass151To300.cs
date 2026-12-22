#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using HeartOfTheRain.App.Celebrations;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.Profile;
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
        const string LivePlayerPass = "HOTR_LIVE_PLAYER_PASS";

        [Serializable] sealed class LiveGesture
        {
            public string kind;
            public int ax, ay, bx, by, movesLeft;
            public Goal[] remaining;
        }

        [Serializable] sealed class LiveAttempt
        {
            public int level, budget, decisionSeed, movesLeft, accepted, settled, terminalCallbacks, minimumSprites, guidedGestures;
            public int hudChecks,goalLabelChecks,artworkChecks,rendererChecks,editorFocusResumes,freeTutorialActions;
            public string normalSpeedPhase;
            public float normalSpeedFirstTurnSeconds;
            public bool pendingPetalSource;
            public uint refillSeed;
            public string attemptId, definitionSHA256, status, error, terminalFingerprint;
            public Goal[] openingGoals, remaining;
            public List<LiveGesture> inputs=new List<LiveGesture>();
            public List<string> errors=new List<string>();
        }

        [InitializeOnLoadMethod]
        static void ResumeLivePlayerPass()
        {
            if(SessionState.GetBool(CaptureKey,false) && Environment.GetEnvironmentVariable(LivePlayerPass)=="1")
                capture=LivePlayerScreens();
        }

        public static void PlayCurrentCampaign()
        {
            Environment.SetEnvironmentVariable(LivePlayerPass,"1");
            capture=LivePlayerScreens();
            CaptureOpenings();
        }

        static Goal[] LiveGoals(BoardModel b)=>b.Goals.OrderBy(g=>g.Key).Select(g=>new Goal{family=g.Key,count=g.Value}).ToArray();

        [Serializable] sealed class LiveModelParity
        {
            public int levels,actions;
            public List<string> terminalFingerprints=new List<string>();
        }

        public static void ValidateRenderedPlayerReceipts()
        {
            string[] runs=Environment.GetEnvironmentVariable("HOTR_PLAYER_PASS_RENDERED_RECEIPTS").Split(';');
            var report=new LiveModelParity();
            foreach(int number in LiveLevels())
            {
                var row=runs.Select(run=>Path.Combine(run,$"Level{number}.json")).Where(File.Exists)
                    .Select(path=>JsonUtility.FromJson<LiveAttempt>(File.ReadAllText(path)))
                    .Last(r=>string.IsNullOrEmpty(r.error) && r.errors.Count==0);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/HeartOfTheRain/M47/Data/Levels/C{(number-1)/50+1:00}_L{number:000}.json");
                using(var hash=SHA256.Create())
                    Require(BitConverter.ToString(hash.ComputeHash(asset.bytes)).Replace("-","").ToLowerInvariant()==row.definitionSHA256,
                        $"Level {number} asset changed since its real gameplay attempt");
                var model=new BoardModel(RegularTiles402.Upgrade(JsonUtility.FromJson<LevelData>(asset.text)),row.refillSeed);
                foreach(var input in row.inputs)
                {
                    var result=input.kind=="atlas"?model.UseFreeOpeningAtlas():input.kind=="tap"?model.Tap(input.ax,input.ay):model.Swap(input.ax,input.ay,input.bx,input.by);
                    Require(result.accepted && model.Moves==input.movesLeft && input.remaining.Length==model.Goals.Count &&
                        input.remaining.All(g=>model.Goals.TryGetValue(g.family,out int count)&&count==g.count),
                        $"Level {number} turn {model.Turn} differs from its rendered player receipt");
                    model.Validate();report.actions++;
                }
                string final=CampaignReplayRules.Fingerprint(model);
                Require(row.terminalFingerprint==final&&row.status==model.Status&&row.accepted==model.Turn+row.freeTutorialActions,
                    $"Level {number} terminal fingerprint changed from its rendered attempt");
                report.levels++;report.terminalFingerprints.Add(final);
            }
            File.WriteAllText(Path.Combine(ScreenshotFolder,"ModelParity.json"),JsonUtility.ToJson(report,true));
            Debug.Log($"LIVE_PLAYER_MODEL_PARITY_OK {report.levels} boards {report.actions} moves");
        }

        static T LiveHudField<T>(GameplayHUD hud,string name)=>
            (T)typeof(GameplayHUD).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(hud);

        static bool ResumeEditorPause(GameplayScreen game,GameplayHUD hud)
        {
            if(!game.Paused)return false;
            var resume=hud.GetComponentsInChildren<Text>().FirstOrDefault(t=>t.text=="Resume" && t.GetComponentInParent<Button>());
            if(resume==null)return false;
            resume.GetComponentInParent<Button>().onClick.Invoke();
            return true;
        }

        static void ValidateLiveDisplay(GameplayScreen game,GameplayHUD hud,LiveAttempt row)
        {
            var board=game.Model;
            var moves=LiveHudField<Text>(hud,"moves");
            Require(moves.isActiveAndEnabled && moves.text==board.Moves.ToString(),"Incorrect visible move counter");
            string[] families=LiveHudField<string[]>(hud,"goalFamilies");
            var counters=LiveHudField<List<Text>>(hud,"goalCounters");
            var slots=LiveHudField<List<GameObject>>(hud,"goalObjects");
            Require(families.Length==board.Goals.Count && counters.Count==families.Length && slots.Count==families.Length,
                "Visible goal slots differ from the board");
            for(int i=0;i<families.Length;i++)
            {
                string family=families[i],label=counters[i].text;
                int count=board.Goals[family];
                bool zeroPetalsPending=family=="petal" && count==0 && LiveHudField<bool>(hud,"previousPetalSource");
                string expected=count==0&&!zeroPetalsPending?"\u2713":count.ToString();
                Require(counters[i].isActiveAndEnabled && label==expected,$"Incorrect visible {family} label '{label}', expected '{expected}'");
                var art=slots[i].GetComponentInChildren<Image>();
                Require(art && art.isActiveAndEnabled && art.sprite && art.sprite.texture && art.material && art.material.shader.isSupported,
                    $"Missing visible {family} goal artwork");
                row.goalLabelChecks++;row.artworkChecks++;
            }
            foreach(var sr in ArtField<Transform>(game,"root").GetComponentsInChildren<SpriteRenderer>())
            {
                if(!sr.enabled || !sr.gameObject.activeInHierarchy)continue;
                Require(sr.sprite && sr.sprite.texture && sr.sharedMaterial && sr.sharedMaterial.shader.isSupported,
                    $"Missing active board artwork on {sr.name}");
                row.rendererChecks++;
            }
            row.hudChecks++;
        }

        static int[] LiveLevels()
        {
            var selected=Environment.GetEnvironmentVariable("HOTR_LIVE_PLAYER_LEVELS");
            var numbers=string.IsNullOrWhiteSpace(selected)?Enumerable.Range(151,150).ToArray():selected.Split(',').Select(int.Parse).ToArray();
            Require(numbers.Distinct().Count()==numbers.Length && numbers.All(n=>n>=1&&n<=CampaignProgression.MaxSupportedLevel),"Invalid player pass level list.");
            return numbers;
        }

        static IEnumerator LivePlayerScreens()
        {
            Require(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null,"A graphics device is required.");
            Application.runInBackground=true;
            GameLocale.Select(0);
            var assets=ChapterThreeAssets();
            var numbers=LiveLevels();
            var game=new GameObject("Live campaign player").AddComponent<GameplayScreen>();
            game.uiAssets=assets.gameplay; game.initialLevel=numbers[0]; game.showLevelIntro=false;
            game.HintsEnabled=false; game.ReviewInputBlocked=true; game.DeferTerminalPresentation=true;
            game.playbackSpeed=48;
            while(Screen.width!=CaptureWidth || Screen.height!=CaptureHeight || !game.Ready)yield return null;
            Application.targetFrameRate=240;
            var hud=game.GetComponent<GameplayHUD>();
            foreach(string witnessKey in new[]{"HOTR_PLAYER_PASS_282_WITNESS","HOTR_PLAYER_PASS_269_WITNESS"})
            {
                string witnessPath=Environment.GetEnvironmentVariable(witnessKey);
                if(string.IsNullOrEmpty(witnessPath))continue;
                var witness=PlayReportedPlayerAttempt(game,hud,witnessPath);
                while(witness.MoveNext())yield return witness.Current;
                game.GetComponent<VictoryCelebrationPlayer>()?.Cancel();
            }
            int errors=0;
            foreach(int number in numbers)
            {
                var report=new LiveAttempt{level=number};
                void ObserveLog(string message,string stack,LogType kind)
                {
                    if(kind==LogType.Error || kind==LogType.Assert || kind==LogType.Exception)
                        report.errors.Add(message+"\n"+stack);
                }
                Application.logMessageReceived+=ObserveLog;
                var attempt=LivePlayerAttempt(game,hud,assets.gameplay.boards.levels[number-1],report);
                try
                {
                    while(true)
                    {
                        bool active;
                        try{active=attempt.MoveNext();}
                        catch(Exception problem){report.error=problem.ToString();break;}
                        if(!active)break;
                        yield return attempt.Current;
                    }
                }
                finally
                {
                    (attempt as IDisposable)?.Dispose();
                    Application.logMessageReceived-=ObserveLog;
                }
                if(report.error!=null || report.errors.Count>0)errors++;
                File.WriteAllText(Path.Combine(ScreenshotFolder,$"Level{number}.json"),JsonUtility.ToJson(report,true));
                Debug.Log($"LIVE_PLAYER_LEVEL {number} {report.status} {report.accepted}/{report.budget} errors={report.errors.Count} {report.error}");
                game.GetComponent<VictoryCelebrationPlayer>()?.Cancel();
                hud.Close(false);
            }
            Require(errors==0,$"Live player pass found {errors} level errors.");
            Debug.Log($"LIVE_PLAYER_COMPLETE levels={numbers.Length}");
        }

        static IEnumerator LivePlayerAttempt(GameplayScreen game,GameplayHUD hud,TextAsset authored,LiveAttempt row)
        {
            captureDeadline=EditorApplication.timeSinceStartup+150;
            // Repeatable attempt IDs exercise the same refill seed derivation used at Home.
            row.attemptId=$"0000000000004600800151300{row.level:D7}";
            row.refillSeed=ProfileService.AttemptSeed(row.attemptId);
            row.decisionSeed=746017+row.level*601;
            var choiceRandom=new System.Random(row.decisionSeed);
            using(var sha=SHA256.Create())row.definitionSHA256=BitConverter.ToString(sha.ComputeHash(authored.bytes)).Replace("-","").ToLowerInvariant();
            game.DeferTerminalPresentation=true;
            game.Load(row.level-1,row.refillSeed);
            do{yield return null;}while(!game.InitializationComplete||game.Busy);
            game.ReviewInputBlocked=false;
            if(GameplayScreen.HasMatchLesson(row.level))game.BeginMatchLesson();
            yield return null;
            yield return null;
            var board=game.Model;
            row.budget=board.Level.movesProposal;row.openingGoals=LiveGoals(board);row.minimumSprites=game.ActiveSpriteCount;
            Require(game.CurrentLevel==row.level && game.CurrentSeed==row.refillSeed && board.Turn==0 && board.Moves==row.budget &&
                !hud.IsBlocking && row.minimumSprites>0,"Invalid live opening");
            board.ValidateCampaignOpening();
            ValidateLiveDisplay(game,hud,row);
            var opening=CapturePlate($"Opening{row.level}.png");
            while(opening.MoveNext())yield return opening.Current;
            var camera=ArtField<Camera>(game,"view");
            var root=ArtField<Transform>(game,"root");
            var presentation=ArtField<BoardPresentation>(game,"presentation");
            Vector2 Point(int x,int y)=>camera.WorldToScreenPoint(root.TransformPoint(new Vector3(
                x-(board.Level.columns-1)*.5f,y-(board.Level.rows-1)*.5f)));
            void Accepted(TurnResult turn){Require(turn.accepted,"Rejected model turn event");row.accepted++;}
            void Settled(string status){row.settled++;}
            game.ModelTurnAccepted+=Accepted;
            game.TurnSettled+=Settled;
            try
            {
                while(board.Status=="Playing")
                {
                    captureDeadline=EditorApplication.timeSinceStartup+100;
                    bool normalSpeed=board.Turn==0 && (row.level==1 || row.level==51 || row.level==101 ||
                        row.level==151 || row.level==201 || row.level==261);
                    game.playbackSpeed=normalSpeed?1:48;
                    ReplayMove gesture;
                    bool free=board.OpeningHammerPending || board.GuidedOpeningRamPending || board.GuidedOpeningAxePending || board.OpeningAtlasPending;
                    if(free)
                    {
                        game.ReviewInputBlocked=false;
                        if(ResumeEditorPause(game,hud))row.editorFocusResumes++;
                        int tool=board.OpeningHammerPending?0:board.GuidedOpeningAxePending?1:board.GuidedOpeningRamPending?2:3;
                        var button=LiveHudField<Button[]>(hud,"boosterButtons")[tool];
                        for(int click=0;click<(tool==3?1:2);click++)
                        {
                            yield return null;
                            Require(button.isActiveAndEnabled && button.IsInteractable(),"Opening tool button unavailable");
                            button.onClick.Invoke();
                        }
                        yield return null;
                        int x=tool==0?board.Level.freeOpeningHammerX:tool==1?board.Level.freeOpeningAxeColumn:board.Level.columns/2;
                        int y=tool==0?board.Level.freeOpeningHammerY:tool==2?board.Level.freeOpeningRamRow:board.Level.rows/2;
                        gesture=new ReplayMove{kind=tool==3?"atlas":"tap",ax=x,ay=y,bx=x,by=y};
                        row.guidedGestures++;
                    }
                    else if(game.EarlyMatchActive)
                    {
                        game.ReviewInputBlocked=false;
                        yield return null;
                        if(ResumeEditorPause(game,hud))row.editorFocusResumes++;
                        row.guidedGestures++;
                        var from=ArtField<Cell>(game,"lessonFrom");
                        var to=ArtField<Cell>(game,"lessonTo")??from;
                        gesture=new ReplayMove{kind=ReferenceEquals(from,to)?"tap":"swap",ax=from.x,ay=from.y,bx=to.x,by=to.y};
                    }
                    else if(board.LaserOpeningPending442)
                    {
                        game.ReviewInputBlocked=false;
                        if(ResumeEditorPause(game,hud))row.editorFocusResumes++;
                        yield return null;
                        Require(hud.GuardianGuideVisible442,"Missing Guardian Seal tutorial guides");
                        Cell Highlight(string field)
                        {
                            var rect=LiveHudField<RectTransform>(hud,field);
                            var screen=RectTransformUtility.WorldToScreenPoint(null,rect.position);
                            return Enumerable.Range(0,board.Level.rows*board.Level.columns)
                                .Select(i=>new Cell(i%board.Level.columns,i/board.Level.columns))
                                .OrderBy(c=>(Point(c.x,c.y)-screen).sqrMagnitude).First();
                        }
                        var from=Highlight("guardianFocusA442");
                        var to=Highlight("guardianFocusB442");
                        gesture=new ReplayMove{kind="swap",ax=from.x,ay=from.y,bx=to.x,by=to.y};
                        row.guidedGestures++;
                    }
                    else if(board.LockerLessonRocket()!=null)
                    {
                        game.ReviewInputBlocked=false;
                        if(ResumeEditorPause(game,hud))row.editorFocusResumes++;
                        yield return null;
                        var rocket=board.LockerLessonRocket();
                        gesture=new ReplayMove{kind="tap",ax=rocket.x,ay=rocket.y,bx=rocket.x,by=rocket.y};
                        row.guidedGestures++;
                    }
                    else gesture=CampaignPlayerReview400.ChooseVisibleGesture(board,choiceRandom);
                    Require(gesture!=null,"Playing board offered no player action");
                    int before=board.Moves;
                    game.ReviewInputBlocked=false;
                    if(ResumeEditorPause(game,hud))row.editorFocusResumes++;
                    int previousAccepted=row.accepted;
                    bool submitted;
                    if(gesture.kind=="atlas")
                    {
                        var confirm=LiveHudField<RectTransform>(hud,"atlasConfirm441").GetComponent<Button>();
                        Require(confirm.isActiveAndEnabled && confirm.IsInteractable(),"Free Atlas confirmation unavailable");
                        confirm.onClick.Invoke();
                        submitted=row.accepted==previousAccepted+1;
                    }
                    else
                    {
                        submitted=game.VerificationPlayerGesture(Point(gesture.ax,gesture.ay),Point(gesture.bx,gesture.by));
                        if(free)submitted=row.accepted==previousAccepted+1;
                    }
                    game.ReviewInputBlocked=true;
                    Require(submitted,$"Live gesture was rejected: {gesture.kind} ({gesture.ax},{gesture.ay})->({gesture.bx},{gesture.by})");
                    double began=EditorApplication.timeSinceStartup, nextNote=began+8;
                    do
                    {
                        yield return null;
                        if(ResumeEditorPause(game,hud))row.editorFocusResumes++;
                        if(normalSpeed && row.normalSpeedPhase==null && game.Busy &&
                            game.VerificationPlaybackKind!="idle" && game.VerificationPlaybackKind!="swap")
                        {
                            row.normalSpeedPhase=game.VerificationPlaybackKind;
                            var motion=CapturePlate($"Motion{row.level}.png");
                            while(motion.MoveNext())yield return motion.Current;
                        }
                        if(EditorApplication.timeSinceStartup>=nextNote)
                        {
                            string note=$"Level {row.level} turn {board.Turn} phase {game.VerificationPlaybackKind} at {game.VerificationPlaybackAge:F4}s clock {game.VerificationPlaybackClock:F4} paused {game.Paused} busy {game.Busy}";
                            Require(EditorApplication.timeSinceStartup<began+60,note);
                            Debug.Log("LIVE_PLAYER_WAIT "+note);
                            nextNote+=8;
                        }
                    }while(game.Busy || presentation.GoalFlightsPending(game.VerificationPlaybackClock));
                    if(normalSpeed)row.normalSpeedFirstTurnSeconds=(float)(EditorApplication.timeSinceStartup-began);
                    yield return null;
                    board.Validate();
                    ValidateLiveDisplay(game,hud,row);
                    if(free)row.freeTutorialActions++;
                    Require(board.Moves==before-(free?0:1) && board.Turn==row.inputs.Count+1-row.freeTutorialActions &&
                        row.accepted==row.inputs.Count+1 && row.settled==row.accepted,"Turn, move debit or settlement event mismatch");
                    row.minimumSprites=Math.Min(row.minimumSprites,game.ActiveSpriteCount);
                    Require(row.minimumSprites>0,"Live renderer has no board sprites");
                    row.inputs.Add(new LiveGesture{kind=gesture.kind,ax=gesture.ax,ay=gesture.ay,bx=gesture.bx,by=gesture.by,
                        movesLeft=board.Moves,remaining=LiveGoals(board)});
                    if(row.inputs.Count%10==0)Debug.Log($"LIVE_PLAYER_INPUT {row.level} {row.inputs.Count}/{row.budget}");
                }
                row.status=board.Status;row.remaining=LiveGoals(board);row.movesLeft=board.Moves;
                row.pendingPetalSource=board.Level.UsesChapterFourObstacles && board.Goals.ContainsKey("petal") &&
                    !board.Goals.ContainsKey("blossomreel") && BoardModel.HasBlossomReel(board.Pieces.Values);
                row.terminalFingerprint=CampaignReplayRules.Fingerprint(board);
                bool objectivesRemain=row.remaining.Any(g=>g.count>0) || row.pendingPetalSource;
                Require(row.status=="Won"?!objectivesRemain:
                    (row.status=="No legal moves" || row.status=="Out of moves" && board.Moves==0) && objectivesRemain,
                    $"Unexpected terminal state {row.status}");
                var terminal=CapturePlate($"Terminal{row.level}.png");
                while(terminal.MoveNext())yield return terminal.Current;
                hud.ResultRequested=(won,level)=>{Require(level==row.level && won==(row.status=="Won"),"Mismatched result handoff");row.terminalCallbacks++;return false;};
                game.DeferTerminalPresentation=false;
                while(row.terminalCallbacks==0 || !hud.IsBlocking)yield return null;
                Require(row.terminalCallbacks==1,"Duplicate result callback");
                var result=CapturePlate($"Result{row.level}.png");
                while(result.MoveNext())yield return result.Current;
            }
            finally
            {
                game.ReviewInputBlocked=true;
                hud.ResultRequested=null;
                game.ModelTurnAccepted-=Accepted;game.TurnSettled-=Settled;
            }
        }
    }
}
#endif
