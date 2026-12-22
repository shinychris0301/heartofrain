#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.App.Celebrations;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        static PreLevelAssets ChapterThreeAssets() => AssetDatabase.LoadAssetAtPath<PreLevelAssets>(PreLevelAsset);

        public static void VerifyChapterThree()
        {
            var catalog=ChapterThreeAssets().gameplay.boards.levels;
            var failures=new List<string>();
            for(int number=1;number<=150;number++)
            {
                try
                {
                    var level=JsonUtility.FromJson<LevelData>(catalog[number-1].text);
                    Require(level.globalLevel==number,"Wrong catalog slot");
                    var model=new BoardModel(level);
                    if(number<101) continue;
                    model.ValidateCampaignOpening();
                    var saved=model.Checkpoint();
                    var restored=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(saved)));
                    Require(JsonUtility.ToJson(restored.Checkpoint())==JsonUtility.ToJson(saved),"Opening did not restore");
                    foreach(var goal in level.goals)Require(ChapterThreeAssets().gameplay.Get(GameplayHUD.GoalSprite(goal.family))!=null,"Missing goal sprite "+goal.family);
                    var tap=model.Pieces.Values.FirstOrDefault(p=>p.family=="power");
                    var pair=model.LegalSwaps().FirstOrDefault();
                    var turn=tap!=null?model.Tap(tap.x,tap.y):pair!=null?model.Swap(pair[0].x,pair[0].y,pair[1].x,pair[1].y):null;
                    Require(turn!=null && turn.accepted,"Opening has no playable input");
                    saved=model.Checkpoint();
                    Require(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,saved).Checkpoint())==JsonUtility.ToJson(saved),"Post-move checkpoint changed");
                    Debug.Log("CHAPTER3_MODEL_OK "+number);
                }
                catch(Exception e){failures.Add(number+" "+e);Debug.Log("CHAPTER3_MODEL_FAILURE "+number+" "+e);}
            }
            CheckChapterThreeContacts(catalog);
            CheckChapterThreeProgression();
            CheckChapterThreeTranslations(catalog);
            if(failures.Count>0)throw new InvalidOperationException(failures.Count+" level failures");
        }

        static void CheckChapterThreeTranslations(TextAsset[] catalog)
        {
            int saved=GameLocale.Current;
            try{
                foreach(int number in new[]{101,121,141,145}){
                    var level=JsonUtility.FromJson<LevelData>(catalog[number-1].text);
                    var card=ObstacleIntroductionRules.Plan(level,number-1,false,false).Single();
                    for(int locale=0;locale<5;locale++){
                        GameLocale.Select(locale);
                        var title=card.Title(locale);var body=card.Instruction(locale);
                        Require(title==GameLocale.T(card.Title(0)) && body==GameLocale.T(card.Instruction(0)) &&
                            !string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(body) &&
                            !title.Contains("?") && !body.Contains("?") && !title.Contains("\uFFFD") && !body.Contains("\uFFFD"),"Damaged translation "+number+"/"+locale);
                        if(locale==4)Require(title.Any(c=>c>='\u0400'&&c<='\u04ff') && body.Any(c=>c>='\u0400'&&c<='\u04ff'),"Missing Cyrillic tutorial "+number);
                    }
                }
            }finally{GameLocale.Select(saved);}
            Debug.Log("CHAPTER3_TUTORIAL_TEXT_OK 20");
        }

        static void CheckChapterThreeProgression()
        {
            Require(CampaignFrontier.DisplayLevel(100,100,150)==101,"Updated player could not enter Chapter 3");
            var saved=PlayerProfile.New(new int[4]);
            saved.completed=149; saved.currentLevel=150;
            var profile=new ProfileService(new MemoryProfileRepository(saved));
            for(int previous=1;previous<=2;previous++){
                profile.OpenChapterChest(previous);profile.AcknowledgeChapterChest(previous);
            }
            string attempt=Guid.NewGuid().ToString("N");
            profile.Reserve(attempt,150,"chapter3-frontier",new int[4],0,1);
            profile.CommitStart(attempt);
            var win=profile.Win(attempt);
            Require(win.firstClear && profile.Read().completed==150 && ChapterCelebrationPlayer.Available(3),"Chapter 3 finale missing");
            var initial=profile.Read();
            Require(ProfileService.NextChapterChest(initial)==3,"Home cannot present Chapter 3 chest");
            profile.OpenChapterChest(3); profile.OpenChapterChest(3); profile.AcknowledgeChapterChest(3);
            var paid=profile.Read();
            Require(paid.coins==initial.coins+1000 && paid.tools.Zip(initial.tools,(a,b)=>a-b).All(n=>n==3) &&
                paid.starting.Zip(initial.starting,(a,b)=>a-b).All(n=>n==3) && ProfileService.NextChapterChest(paid)==0,"Chapter 3 reward settlement mismatch");
            var finale=CelebrationAssets.Load().Chapter(3);
            int available=ChapterThreeAssets().gameplay.boards.levels.Length;
            Require(finale.hook==ChapterThreeAssets().home.chapterFourBackground && CampaignFrontier.DisplayLevel(150,150,available)==151 &&
                !CampaignFrontier.IsBeyondAvailable(151,150,available),"Wrong Chapter 4 frontier");
            foreach(string line in finale.captions.Concat(finale.speakers))Require(!string.IsNullOrEmpty(CelebrationText.T(line)),"Missing finale caption");
            Debug.Log("CHAPTER3_PROGRESSION_OK");
        }

        static void CheckChapterThreeContacts(TextAsset[] catalog)
        {
            BoardModel Open(int n)=>new BoardModel(JsonUtility.FromJson<LevelData>(catalog[n-1].text));
            CheckKnightBank134(Open(134));
            var stock=new BoosterInventory{hammer=20};
            foreach(var test in new[]{(101,"coil",3),(121,"launcher",4),(141,"sculpture",3)})
            {
                var model=Open(test.Item1);
                var target=model.Pieces.Values.First(p=>p.family==test.Item2 && p.IsAnchor);
                int x=target.x,y=target.y;
                if(test.Item2=="launcher"){x++;y++;}
                for(int hit=1;hit<=test.Item3;hit++)
                {
                    var result=model.UseBooster(BoosterKind.Hammer,x,y,stock);
                    Require(result.accepted && model.Moves==model.Level.movesProposal,"Hammer must be a free move");
                    var step=result.steps.First(s=>s.kind=="booster");
                    CheckEmissionReceipts(model,result);
                    var damage=step.damage.First(d=>d.id==target.id);
                    Require(damage.beforeHP==test.Item3-hit+1 && damage.afterHP==(hit==3&&test.Item2=="coil"?3:test.Item3-hit),"Wrong impact phase");
                    CheckMaterialImpact(step,damage);
                    if(hit==test.Item3 && test.Item2=="coil"){
                        Require(step.created.Count(p=>p.family=="volt")>0,"No Volt generated");
                        Require(step.before.goals.Single(g=>g.family=="volt").count==step.after.goals.Single(g=>g.family=="volt").count,"Generation collected a Volt");
                    }
                    if(hit==test.Item3 && test.Item2=="launcher")
                        Require(step.obstacleContacts.Count(c=>c.activation.Contains("/pod/"))==4 && !model.Pieces.Values.Any(p=>p.FootprintOwnerId==target.id),"Launcher discharge or retirement failed");
                    model=BoardModel.FromCheckpoint(model.Level,model.Checkpoint());
                }
            }
            var lockers=Open(145);
            int beforeStock=stock.hammer;
            Require(!lockers.Tap(0,0).accepted && !lockers.UseBooster(BoosterKind.Hammer,2,0,stock).accepted && stock.hammer==beforeStock,"Locker lesson accepted an unrelated input");
            for(int turn=0;turn<2;turn++){
                var rocket=lockers.LockerLessonRocket();Require(rocket!=null,"Missing tutorial Rocket");
                var activation=lockers.Tap(rocket.x,rocket.y);
                CheckEmissionReceipts(lockers,activation);
                Require(activation.accepted && lockers.Moves==34-turn && lockers.Pieces.Values.Count(p=>p.family=="locker")==25,"Locker tutorial lost a source or move");
                if(turn==0)Require(lockers.Goals["lockergem"]==95,"First Rocket must collect five jewels");
                else Require(activation.steps.SelectMany(s=>s.created).Any(p=>p.family=="power"&&p.power==16),"Shining locker did not release its Seeker");
                lockers=BoardModel.FromCheckpoint(lockers.Level,lockers.Checkpoint());
            }
            Require(lockers.LockerLessonRocket()==null && Open(145).LockerLessonRocket()!=null,"Fresh and resumed locker tutorial stages differ");
            // Actual signed Android attempt. The two guided inputs reproduced
            // the 100 → 95 → 84 jewel counter sequence in the reference video.
            var deviceLesson=new BoardModel(Open(145).Level,1959383467u);
            foreach(int remaining in new[]{95,84}){
                var rocket=deviceLesson.LockerLessonRocket();
                Require(rocket!=null && deviceLesson.Tap(rocket.x,rocket.y).accepted &&
                    deviceLesson.Goals["lockergem"]==remaining,"Signed-device Locker lesson counter drift");
            }
        }

        static void CheckKnightBank134(BoardModel board)
        {
            Require(board.Goals["ironseal"] == 60 && board.Pieces.Values.Count(p => p.family == "ironseal") == 28,
                "Level 134 changed its opening Knight inventory");
            // Top-down player coordinates (7,4) -> (7,3), then tap the TNT.
            var match = board.Swap(6,6,6,7);
            Require(match.accepted && board.At(6,6)?.power == 21, "Level 134 reproduction lost its TNT");
            var checkpoint = board.Checkpoint();
            var restored = BoardModel.FromCheckpoint(board.Level,JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(checkpoint)));
            var burst = board.Tap(6,6);
            Require(burst.accepted && restored.Tap(6,6).accepted && board.Status == "Playing" &&
                board.Moves == 24 && (board.LegalSwaps().Count > 0 || board.Pieces.Values.Any(p => p.family == "power" && !p.CameraBound)),
                "Level 134 ran out of actions after two moves");
            Require(JsonUtility.ToJson(board.Checkpoint()) == JsonUtility.ToJson(restored.Checkpoint()),
                "Knight bank diverged after restoring the TNT");
            Require(board.Goals["ironseal"] < 60 && board.Goals["ironseal"] ==
                board.Pieces.Values.Count(p => p.family == "ironseal") + board.Checkpoint().remainingKnightReserve,
                "Level 134 lost a Knight or counted one twice");
            var knightBirths = burst.steps.Where(s => s.kind == "gravity").SelectMany(s => s.motion.Where(m => m.spawned)
                .Select(m => s.after.pieces.FirstOrDefault(p => p.id == m.id))).Where(p => p?.family == "ironseal").ToArray();
            Require(knightBirths.Length > 0 && knightBirths.All(p => board.Level.referenceKnightReserveByColumn[p.x] > 0),
                "Knight births missed their designated refill lanes");
            var impact = burst.steps.First(s => s.damage.Any(d => d.family == "ironseal"));
            var hit = impact.damage.First(d => d.family == "ironseal");
            Require(impact.damage.Where(d => d.family == "ironseal").All(d => d.afterHP == 0 &&
                impact.removed.Any(r => r.piece.id == d.id && r.time == d.time)),
                "A Knight registered a hit without breaking");
            var presentation = new BoardPresentation { FallingKnightBank = true };
            presentation.Add(impact,0);
            var draws = presentation.Sample(impact,impact.after,hit.time+.08f,0);
            Require(!draws.Any(d => d.pieceId == hit.id) && draws.Any(d => d.bank == "chapterCut" && d.key.StartsWith("knight")),
                "An intact Knight remained visible during its break, or helmet debris was missing");

            var settled = board.Checkpoint();
            Require(settled.knightReserveByColumn.Sum() == settled.remainingKnightReserve &&
                settled.remainingKnightReserve == checkpoint.remainingKnightReserve - knightBirths.Length,
                "Knight birth changed the goal or issued the same reserve twice");
            settled.knightReserveByColumn = null; // Signed versions recorded the aggregate only.
            var oldSave = BoardModel.FromCheckpoint(board.Level,JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(settled))).Checkpoint();
            Require(oldSave.remainingKnightReserve == settled.remainingKnightReserve &&
                oldSave.knightReserveByColumn.Sum() == settled.remainingKnightReserve &&
                JsonUtility.ToJson(oldSave.board) == JsonUtility.ToJson(settled.board),
                "A legacy Knight checkpoint changed the board or lost reserve during migration");

            var singleHit = new BoardModel(board.Level);
            int survivorId = singleHit.At(4,1).id;
            var hammer = singleHit.UseBooster(BoosterKind.Hammer,4,0,new BoosterInventory{hammer=1});
            Require(hammer.accepted && singleHit.Goals["ironseal"] == 59 && singleHit.At(4,0)?.id == survivorId &&
                singleHit.Checkpoint().knightReserveByColumn[4] == board.Level.referenceKnightReserveByColumn[4]-1,
                "A helmet did not fall into the vacancy or its lane spent the wrong reserve");

            var noReserveHit = new BoardModel(board.Level);
            int noReserveSurvivor = noReserveHit.At(6,1).id;
            var quotaBefore = noReserveHit.Checkpoint().knightReserveByColumn;
            var noReserveHammer = noReserveHit.UseBooster(BoosterKind.Hammer,6,0,new BoosterInventory{hammer=1});
            Require(noReserveHammer.accepted && noReserveHit.Goals["ironseal"] == 59 &&
                noReserveHit.At(6,0)?.id == noReserveSurvivor &&
                noReserveHit.Checkpoint().knightReserveByColumn.SequenceEqual(quotaBefore),
                "A helmet in a lane without reserve did not fall, or its hit issued a reserve helmet");
            Debug.Log("LEVEL134_KNIGHT_LANES_OK");
        }

        [InitializeOnLoadMethod]
        static void ResumeChapterThreeCapture()
        {
            if(SessionState.GetBool(CaptureKey,false) && Environment.GetEnvironmentVariable("HOTR_CHAPTER3_OPENINGS")=="1")
                capture=ChapterThreeCaptureSequence();
        }

        public static void CaptureChapterThree()
        {
            if(Environment.GetEnvironmentVariable("HOTR_CHAPTER3_CARDS")=="1")VerifyChapterThree();
            capture=ChapterThreeCaptureSequence();
            CaptureOpenings();
        }

        [Serializable] sealed class PlayerJournal { public PlayerStage[] levels; }
        [Serializable] sealed class PlayerStage
        {
            public int level, seed, movesUsed, movesLeft;
            public string status, openingFingerprint, terminalFingerprint;
            public string[] gestures;
        }

        // Exercise the two handlers reached after the normal pointer recognizer
        // accepts a board gesture. The signed Android pass covers that recognizer.
        static IEnumerator PlayPersonalJournal(GameplayScreen game, string file, int[] selected)
        {
            var archive=JsonUtility.FromJson<PlayerJournal>(File.ReadAllText(file));
            var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            var tap=(Action<int,int>)Delegate.CreateDelegate(typeof(Action<int,int>),game,typeof(GameplayScreen).GetMethod("PlayerTap",flags));
            var swap=(Action<int,int,int,int>)Delegate.CreateDelegate(typeof(Action<int,int,int,int>),game,typeof(GameplayScreen).GetMethod("PlayerSwap",flags));
            game.ReviewInputBlocked=true;
            game.DeferTerminalPresentation=true;
            game.playbackSpeed=20;
            foreach(var stage in archive.levels.Where(s=>selected.Contains(s.level)))
            {
                captureDeadline=EditorApplication.timeSinceStartup+120;
                Debug.Log("CHAPTER3_PERSONAL_OPEN "+stage.level);
                game.Load(stage.level-1,(uint)stage.seed);
                do {yield return null;} while(!game.InitializationComplete || game.Busy);
                Require(CampaignReplayRules.Fingerprint(game.Model)==stage.openingFingerprint,"Different personal opening "+stage.level);
                foreach(string record in stage.gestures)
                {
                    var fields=record.Split(new[]{' '},5);
                    var from=fields[1].Split(',');var to=fields[2].Split(',');
                    int x=int.Parse(from[0])-1,y=game.Model.Level.rows-int.Parse(from[1]);
                    int x2=int.Parse(to[0])-1,y2=game.Model.Level.rows-int.Parse(to[1]);
                    int turn=game.Model.Turn;
                    game.ReviewInputBlocked=false;
                    Require(game.CanAct && turn==int.Parse(fields[0]) && fields[3]=="accepted","Player input unavailable at "+stage.level+"/"+turn);
                    captureDeadline=EditorApplication.timeSinceStartup+120;
                    if(x==x2 && y==y2)tap(x,y);else swap(x,y,x2,y2);
                    game.ReviewInputBlocked=true;
                    double issuedAt=EditorApplication.timeSinceStartup;
                    do {
                        yield return null;
                        if(EditorApplication.timeSinceStartup-issuedAt>60)
                            throw new TimeoutException($"Player animation on {stage.level}/{turn} status {game.Model.Status}, paused {game.Paused}, preparing {game.VerificationPreparing}, phase {game.VerificationPlaybackKind}, age {game.VerificationPlaybackAge}, clock {game.VerificationPlaybackClock}");
                    } while(game.Busy);
                    Require(game.Model.Turn==turn+1,"Player gesture failed at "+stage.level+"/"+turn);
                }
                Require(game.Model.Status==stage.status && game.Model.Turn==stage.movesUsed && game.Model.Moves==stage.movesLeft &&
                    CampaignReplayRules.Fingerprint(game.Model)==stage.terminalFingerprint,"Personal result differs on level "+stage.level);
                Debug.Log("CHAPTER3_PERSONAL_SETTLED "+stage.level);
                var frame=CapturePlate($"Player{stage.level}-Terminal.png");
                while(frame.MoveNext())yield return null;
                Debug.Log($"CHAPTER3_PERSONAL_SCREEN {stage.level} {stage.movesUsed} {stage.movesLeft} {stage.status}");
            }
        }

        static IEnumerator CaptureKnightBankMovement(GameplayScreen game)
        {
            float previousSpeed = game.playbackSpeed;
            game.playbackSpeed = 1;
            var stock=ArtField<BoosterInventory>(game,"inventory");
            int hammerBefore=stock.hammer;
            Require(hammerBefore>0,"Level 134 capture needs one Hammer");
            int survivorId=game.Model.At(6,1).id;
            M46.Motion drop=null;
            void Observe(BoardStep step)
            {
                drop=step.motion.FirstOrDefault(m=>m.id==survivorId && !m.spawned && m.fromY==1 && m.toY==0);
            }
            game.StepStarted+=Observe;
            try
            {
                bool captured=false;
                game.ReviewInputBlocked=false;
                game.UseBooster(BoosterKind.Hammer,6,0);
                game.ReviewInputBlocked=true;
                Require(stock.hammer==hammerBefore-1,"Level 134 GameplayScreen did not accept the Hammer");
                do
                {
                    yield return null;
                    float age=game.VerificationPlaybackAge;
                    if(captured || drop==null || age<drop.delay+drop.seconds*.5f || !TileFall.Moving(drop,age))continue;
                    game.SetPause(true);
                    try
                    {
                        var photo=CapturePlate("Level134-HelmetFall.png");
                        while(photo.MoveNext())yield return null;
                    }
                    finally { game.SetPause(false); }
                    captured=true;
                }while(game.Busy);
                Require(captured && game.Model.At(6,0)?.id==survivorId && game.Model.Goals["ironseal"]==59,
                    "Level 134 did not render a falling helmet or settle at the expected board");
                float settledAt=game.VerificationPlaybackClock+.6f;
                while(game.VerificationPlaybackClock<settledAt)yield return null;
                var settled=CapturePlate("Level134-AfterHelmetHit.png");
                while(settled.MoveNext())yield return null;
                Debug.Log($"LEVEL134_KNIGHT_DROP_SCREEN_OK remaining={game.Model.Goals["ironseal"]}");
            }
            finally
            {
                game.StepStarted-=Observe;
                game.playbackSpeed=previousSpeed;
            }
        }


        static IEnumerator ChapterThreeScreens() => CampaignOpeningScreens(101,3);

        [Serializable] sealed class TerminalBoardReceipt
        {
            public int level,budget,turns,movesLeft;
            public uint seed;
            public string status,terminalFingerprint;
            public Goal[] remaining;
        }

        static IEnumerator CampaignOpeningScreens(int firstLevel, int chapter)
        {
            Require(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null,"Graphics device required");
            Application.runInBackground=true;
            string key="CHAPTER"+chapter;
            string Option(string suffix)=>Environment.GetEnvironmentVariable("HOTR_"+key+"_"+suffix);
            bool terminalCapture=chapter==6 && Option("TERMINAL_CAPTURE")=="1";
            bool photographCards=Option("CARDS")=="1";
            GameLocale.Select(photographCards?4:0);
            var assets=ChapterThreeAssets();
            var game=new GameObject("Chapter "+chapter+" opening review").AddComponent<GameplayScreen>();
            game.uiAssets=assets.gameplay; game.initialLevel=firstLevel; game.showLevelIntro=false;
            game.HintsEnabled=false;game.ReviewInputBlocked=true;
            string play=Option("PLAYBACK");
            if(!string.IsNullOrEmpty(play))
            {
                game.DeferTerminalPresentation=true;
                game.playbackSpeed=Option("FAST_REVIEW")=="1" ? 48 : 12;
            }
            while(Screen.width!=CaptureWidth || Screen.height!=CaptureHeight || !game.Ready)yield return null;
            string selected=Option("SCREEN_LEVELS");
            var numbers=string.IsNullOrEmpty(selected)?Enumerable.Range(firstLevel,CampaignProgression.LevelsPerChapter).ToArray():selected.Split(',').Select(int.Parse).ToArray();
            string journal=Option("PERSONAL_JOURNAL");
            if(!string.IsNullOrEmpty(journal))
            {
                var playback=PlayPersonalJournal(game,journal,numbers);
                while(playback.MoveNext())yield return playback.Current;
                yield break;
            }
            foreach(int number in numbers)
            {
                captureDeadline=EditorApplication.timeSinceStartup+100;
                var level=JsonUtility.FromJson<LevelData>(assets.gameplay.boards.levels[number-1].text);
                var route=string.IsNullOrEmpty(play)?null:JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(Path.Combine(play,$"Level{number}.json")));
                if(route!=null || game.CurrentLevel!=number)game.Load(number-1,(uint)(route?.seed??level.tileSeed));
                do {yield return null;}while(!game.InitializationComplete || game.Busy);
                Require(game.CurrentLevel==number && game.Model.Turn==0 && !game.GetComponent<GameplayHUD>().IsBlocking,"Unexpected opening "+number);
                Require(game.Model.Active.Count==level.activeCells.Length && game.Model.Moves==level.movesProposal,"Opening mismatch "+number);
                if(chapter==5 && level.referenceVault?.width>0)CheckChapterFiveVaultScreen(game,level);
                int foliage=level.obstacles.Count(piece=>piece.family=="violet");
                if(foliage>0){
                    var bed=ArtField<ConnectedGrassBed413>(game,"grassBed");
                    var hud=game.GetComponent<GameplayHUD>();
                    Require(bed!=null && bed.VisibleCells==foliage && hud.VioletGoalIcon==bed.Icon,
                        "Chapter "+chapter+" must use the connected bed art on the board and in the HUD on level "+number);
                    Debug.Log($"{key}_FOLIAGE_OK {number} {bed.VisibleCells} ({bed.FlowerCells447} flower cells)");
                }
                if(photographCards){
                    foreach(var card in ObstacleIntroductionRules.Plan(level,number-1,false,false)){
                        var hud=game.GetComponent<GameplayHUD>();bool dismissed=false;
                        hud.ShowObstacleIntroduction(card,()=>dismissed=true,game.ObstacleIntroductionSprite(card.ArtKey));
                        double reveal=Time.realtimeSinceStartupAsDouble+.45;
                        while(Time.realtimeSinceStartupAsDouble<reveal)yield return null;
                        var photo=CapturePlate($"Tutorial{number}.png");
                        while(photo.MoveNext())yield return null;
                while(!dismissed)yield return null;
                        game.SetPause(false);
                        Debug.Log(key+"_CARD_OK "+number);
                    }
                }
                if(string.IsNullOrEmpty(play)){
                    var plate=CapturePlate($"Level{number}.png");
                    while(plate.MoveNext())yield return null;
                    Debug.Log(key+"_CAPTURE_OK "+number);
                }else{
                    if(Option("REFRESH_OPENINGS")=="1"){
                        if(route.seed!=level.tileSeed){
                            game.Load(number-1,(uint)level.tileSeed);
                            do{yield return null;}while(!game.InitializationComplete || game.Busy);
                        }
                        var opening=CapturePlate($"Level{number}.png");
                        while(opening.MoveNext())yield return null;
                        Debug.Log(key+"_CAPTURE_OK "+number);
                        bool captureKnightDrop=number==134 && Option("KNIGHT_DROP_CAPTURE")=="1";
                        if(captureKnightDrop){
                            var drop=CaptureKnightBankMovement(game);
                            while(drop.MoveNext())yield return drop.Current;
                        }
                        if(captureKnightDrop || route.seed!=level.tileSeed){
                            game.Load(number-1,(uint)route.seed);
                            do{yield return null;}while(!game.InitializationComplete || game.Busy);
                        }
                    }
                    string idFile=Path.Combine(play,$"Level{number}-attempt.txt");
                    Require(route.seed==level.tileSeed || level.retryOpeningSeeds.Contains(route.seed) ||
                        File.Exists(idFile) && ProfileService.AttemptSeed(File.ReadAllText(idFile).Trim())==(uint)route.seed,"Unexpected playback seed");
                    foreach(var move in route.actions){
                        captureDeadline=EditorApplication.timeSinceStartup+120;
                        if(photographCards && number==145 && game.Model.Turn<2){
                            game.ReviewInputBlocked=false;
                            for(int frame=0;frame<4;frame++)yield return null;
                            var guide=CapturePlate("LockerRocket"+(game.Model.Turn+1)+".png");
                            while(guide.MoveNext())yield return null;
                            game.ReviewInputBlocked=true;
                        }
                        Require(game.ReviewReplayMove(move,out string error),"Level "+number+" turn "+game.Model.Turn+" "+error);
                        do{yield return null;}while(game.Busy);
                    }
                    if(terminalCapture)
                    {
                        var fingerprint=CampaignReplayRules.Fingerprint(game.Model);
                        Require(route.actions.Length>0 && fingerprint==route.actions.Last().after &&
                            game.Model.Status==route.expectedStatus && game.Model.Turn==route.actions.Length &&
                            game.Model.Moves==level.movesProposal-route.actions.Length,"Terminal replay differs on "+number);
                        Require(game.Model.Status=="Won" && game.Model.Goals.Values.All(value=>value==0) ||
                            game.Model.Status=="Out of moves" && game.Model.Moves==0 && game.Model.Goals.Values.Any(value=>value>0),
                            "Invalid terminal objective state on "+number);
                        var frame=CapturePlate($"Terminal{number}.png");
                        while(frame.MoveNext())yield return frame.Current;
                        var receipt=new TerminalBoardReceipt {level=number,budget=level.movesProposal,turns=game.Model.Turn,
                            movesLeft=game.Model.Moves,seed=unchecked((uint)route.seed),status=game.Model.Status,
                            terminalFingerprint=fingerprint,remaining=game.Model.Snapshot().goals};
                        File.WriteAllText(Path.Combine(ScreenshotFolder,$"Terminal{number}.json"),JsonUtility.ToJson(receipt,true));
                        Debug.Log(key+"_SCREEN_TERMINAL "+number+" "+game.Model.Status+" "+route.actions.Length+"/"+level.movesProposal+" "+fingerprint);
                    }
                    else
                    {
                        Require(game.Model.Status=="Won" && (level.IsRewardRound ? game.Model.Moves==0 && game.Model.Goals[BoardModel.RewardCoin]>0 : game.Model.Goals.Values.All(n=>n==0)),"Incomplete screen replay "+number);
                        Debug.Log(key+"_SCREEN_WIN "+number+" "+route.actions.Length+"/"+level.movesProposal);
                    }
                }
            }
        }
    }
}
#endif
