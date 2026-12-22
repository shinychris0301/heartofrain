#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string NineTutorialFlag = "HOTR_CHAPTER9_PLAYER_TUTORIALS";

        [InitializeOnLoadMethod]
        static void ResumeNineTutorials()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(NineTutorialFlag) == "1")
                capture = PlayerTutorialScreens(9);
        }

        public static void CaptureNineTutorials()
        {
            Environment.SetEnvironmentVariable(NineTutorialFlag, "1");
            capture = PlayerTutorialScreens(9);
            CaptureOpenings();
        }

        static void VerifyPlayerStarters(LevelData[] campaign, int chapter)
        {
            int grants=0, atlases=0, blooms=0, deferred=0;
            int[] kinds = {4,21,7,16};
            foreach (int n in Enumerable.Range((chapter-1)*50+1,50))
            {
                var level = campaign[n-1];
                var cards = ObstacleIntroductionRules.Plan(level,n-1,false,false);
                string expected = n==401 ? "snow" : n==405 ? "blueprint" : n==451 ? "coop" : null;
                Require(level.globalLevel==n && (expected==null ? cards.Length==0 :
                    cards.Length==1 && cards[0].Family==expected), $"Unexpected first-visit lesson on {n}");
                Require(!ObstacleIntroductionRules.Plan(level,n-1,true,false).Any() &&
                        !ObstacleIntroductionRules.Plan(level,n-1,false,true).Any() &&
                        !ObstacleIntroductionRules.Plan(level,n,false,false).Any(), $"Repeated introduction on {n}");
                Require(ObstacleIntroductionRules.Plan(level,campaign,n-1,false,false).Select(c=>c.Family)
                    .SequenceEqual(cards.Select(c=>c.Family)), $"Catalog and live introductions differ on {n}");
                Require(!level.freeOpeningHammer && !level.freeOpeningAxe && !level.freeOpeningRam &&
                    !level.freeOpeningAtlas && !GameplayScreen.HasMatchLesson(n), $"Stray guided booster or gesture on {n}");

                // Blueprint bodies can be ordinary tiles in the source definition.
                // Hidden contents must stay intact through a starter grant or Atlas.
                string Hidden(BoardModel board)
                {
                    if (!(level.blueprints?.Length>0)) return "";
                    return string.Join("/",board.Pieces.Values.Where(p=>level.blueprints.Any(s=>s.Contains(p.x,p.y)))
                        .OrderBy(p=>p.id).Select(p=>$"{p.id}.{p.family}.{p.x}.{p.y}.{p.color}.{p.power}.{p.hp}"));
                }

                for (int mask=0;mask<16;mask++)
                {
                    var session = new PreLevelSession(new[]{2,2,2,2});
                    session.Open(n,5,null,50,1,definition:level);
                    for (int i=0;i<4;i++)
                        if ((mask&(1<<i))!=0) Require(session.Toggle(i), $"Unavailable starter {i} on {n}");
                    Require(session.TryBegin(out var ticket) && ticket.powerKinds.SequenceEqual(
                        kinds.Where((k,i)=>(mask&(1<<i))!=0)), $"Unexpected starting ticket {mask} on {n}");

                    foreach (int seed in new[]{level.tileSeed}.Concat(level.retryOpeningSeeds))
                    {
                        var board = new BoardModel(level,(uint)seed);
                        string before = Hidden(board);
                        var preplaced = board.Pieces.Values.Where(p=>p.family=="power").Select(p=>p.id).ToArray();
                        bool ok = board.TryPlaceStartingPowers(ticket.powerKinds,out var error,out var opening);
                        Require(ok && board.Status=="Playing" && board.Moves==level.movesProposal && board.Turn==0 &&
                            Hidden(board)==before && (board.LegalSwaps().Count>0 || board.Pieces.Values.Any(board.CanActivatePower)),
                            $"L{n} seed {seed} starting set {mask} blocked or changed a covered cell. {error}");
                        if (level.IsRewardRound)
                        {
                            CheckRewardStarterTicket(board,ticket.powerKinds);
                            deferred++;
                        }
                        else if (opening==null)
                            Require(board.Pieces.Values.Where(p=>p.family=="power" && !preplaced.Contains(p.id))
                                .Select(p=>p.power).OrderBy(k=>k).SequenceEqual(ticket.powerKinds.OrderBy(k=>k)),
                                $"L{n} seed {seed} missing starter in set {mask}");
                        else
                        {
                            Require(opening.steps.First().created.Select(p=>p.power).SequenceEqual(ticket.powerKinds),
                                $"L{n} seed {seed} missing power before Bloom capture");
                            blooms++;
                        }
                        grants++;
                        if (before.Length==0 || mask!=0 && mask!=15) continue;
                        var stock = new BoosterInventory();
                        string checkpoint = JsonUtility.ToJson(board.Checkpoint());
                        var denied = board.UseBooster(BoosterKind.Atlas,0,0,stock,()=>false);
                        Require(!denied.accepted && stock.atlas==3 && checkpoint==JsonUtility.ToJson(board.Checkpoint()),
                            $"L{n} failed Atlas debit changed the board");
                        var shuffled = board.UseBooster(BoosterKind.Atlas,0,0,stock);
                        Require(shuffled.accepted && stock.atlas==2 && Hidden(board)==before && board.Moves==level.movesProposal,
                            $"L{n} Atlas changed a covered cell or charged incorrectly");
                        atlases++;
                    }
                    Require(session.Complete(ticket) && !session.Complete(ticket) &&
                        Enumerable.Range(0,4).All(i=>session.Count(i)==2-((mask>>i)&1)), $"Double debit on {n}");
                }
            }
            Debug.Log($"CHAPTER{chapter}_STARTERS_OK levels=50 grants={grants} bloomOpenings={blooms} guardedAtlas={atlases} rewardOpenings={deferred}");
        }

        static IEnumerator PlayerCard(GameplayScreen game, GameplayHUD hud, int chapter)
        {
            int n = game.CurrentLevel;
            var card = ObstacleIntroductionRules.Plan(game.Model.Level,n-1,false,false).Single();
            var sprite = game.ObstacleIntroductionSprite(card.ArtKey);
            string before = JsonUtility.ToJson(game.Model.Checkpoint());
            foreach (int locale in Enumerable.Range(0,GameLocale.Codes.Length))
            {
                GameLocale.Select(locale);
                int done = 0;
                hud.ShowObstacleIntroduction(card,()=>done++,sprite,reducedMotion:locale==1);
                do { yield return null; } while (hud.ObstacleIntroductionFullyVisibleSeconds < .1 && done==0);
                Require(sprite && hud.ObstacleIntroductionVisible && hud.IsBlocking && !game.CanAct &&
                    hud.ObstacleIntroductionFamily==card.Family, $"L{n} failed introduction gate");
                game.SelectBooster((int)BoosterKind.Atlas);
                var art = hud.GetComponentsInChildren<Image>().Single(i=>i.name=="Obstacle intro artwork");
                var pins = art.GetComponentsInChildren<Image>().Where(i=>i.name=="blueprint_pin").ToArray();
                Require(art.sprite==sprite && pins.Length==(n==405 ? 4 : 0) &&
                    pins.All(pin=>pin.sprite==game.uiAssets.Get("blueprint_pin") && !pin.raycastTarget) &&
                    pins.Select(i=>i.rectTransform.anchoredPosition).Distinct().Count()==pins.Length,
                    $"L{n} artwork missing or corner pins overlap");
                if (n==451) CheckHenArt(game,art);
                var labels = hud.GetComponentsInChildren<Text>();
                var title = labels.Single(t=>t.name=="Obstacle intro title");
                var copy = labels.Single(t=>t.name=="Obstacle intro instructions");
                Require(title.text==card.Title(locale) && copy.text==card.Instruction(locale) &&
                    !string.IsNullOrWhiteSpace(copy.text) && copy.preferredHeight<=copy.rectTransform.rect.height+1,
                    $"L{n} locale {locale} text missing, truncated or changed");
                var plate = CapturePlate($"Tutorial{n}-{GameLocale.Codes[locale]}.png");
                while (plate.MoveNext()) yield return null;
                if (locale==GameLocale.DefaultIndex)
                {
                    while (done==0) yield return null;
                    Require(done==1 && hud.LastObstacleIntroductionVisibleSeconds>=card.ReadSeconds &&
                        !hud.ObstacleIntroductionVisible, $"L{n} auto-dismissal failed");
                    game.SetPause(false);
                }
                else hud.Close(true);
                yield return null;
                Require(game.CanAct && game.SharedToolInventory.atlas==1 && before==JsonUtility.ToJson(game.Model.Checkpoint()),
                    $"L{n} card leaked a tool press or failed to give back control");
            }
            Debug.Log($"CHAPTER{chapter}_TUTORIAL_CARD_OK {n} locales=5 seconds={hud.LastObstacleIntroductionVisibleSeconds:F2}");
        }

        static IEnumerator PlayerToolPrompts(GameplayScreen game, GameplayHUD hud, int chapter)
        {
            string[] prompts = {"Hammer: choose a tile","Axe: choose a column","Ram: choose a row"};
            var helper = hud.GetComponentsInChildren<Text>().Single(t=>t.name=="HUD helper");
            string before = JsonUtility.ToJson(game.Model.Checkpoint());
            foreach (int locale in Enumerable.Range(0,GameLocale.Codes.Length))
            {
                GameLocale.Select(locale);
                for (int kind=0;kind<prompts.Length;kind++)
                {
                    game.SelectBooster(kind);
                    yield return null;
                    var shade = hud.GetComponentInChildren<BoosterSelectionShade>();
                    string translated = GameLocale.T(prompts[kind]);
                    Require(helper.text==translated && (locale==0 || translated!=prompts[kind]) &&
                            !helper.raycastTarget && shade && shade.gameObject.activeInHierarchy,
                        $"Missing or untranslated tool prompt {kind} in locale {locale}");
                    if (locale==GameLocale.DefaultIndex)
                    {
                        var plate = CapturePlate($"Level{game.CurrentLevel}-{(BoosterKind)kind}.png");
                        while (plate.MoveNext()) yield return null;
                        hud.ShowPause();
                        Require(hud.IsBlocking,"Pause must block aiming");
                        hud.Close(true);
                    }
                    else game.SelectBooster(kind);
                    yield return null;
                    Require(game.CanAct && !shade.gameObject.activeInHierarchy && helper.text=="" &&
                        game.SharedToolInventory.Count((BoosterKind)kind)==1 &&
                        before==JsonUtility.ToJson(game.Model.Checkpoint()),"Cancelling a booster changed the board or left a prompt");
                }
            }
            Debug.Log($"CHAPTER{chapter}_TOOL_PROMPTS_OK locales=5 prompts=15 sameButtonCancels=12 pauseCancels=3");
        }

        static IEnumerator PlayerTutorialScreens(int chapter)
        {
            Application.runInBackground=true;
            var assets = ChapterThreeAssets().gameplay;
            var campaign = assets.boards.levels.Select(a=>JsonUtility.FromJson<LevelData>(a.text)).ToArray();
            VerifyPlayerStarters(campaign,chapter);
            if (chapter==10) CheckChapterTenToolExamples(campaign);
            GameLocale.Select(GameLocale.DefaultIndex);
            var game = new GameObject($"Chapter {chapter} booster and introduction review").AddComponent<GameplayScreen>();
            game.uiAssets = assets;
            game.initialLevel = (chapter-1)*50+1;
            game.showLevelIntro = false;
            game.HintsEnabled = false;
            game.playbackSpeed = 4;
            game.SharedToolInventory = new BoosterInventory { hammer=1, axe=1, ram=1, atlas=1 };
            while (!game.InitializationComplete || game.Busy || Screen.width!=CaptureWidth || Screen.height!=CaptureHeight)
                yield return null;
            var hud = game.GetComponent<GameplayHUD>();
            var helper = hud.GetComponentsInChildren<Text>().Single(t=>t.name=="HUD helper");
            TurnResult observed = null;
            game.ModelTurnAccepted += turn=>observed=turn;
            int purchases = 0;
            game.ToolPurchaseRequested = _=>purchases++;

            foreach (var tool in new[]{BoosterKind.Hammer,BoosterKind.Axe,BoosterKind.Ram,BoosterKind.Atlas})
            {
                int n = chapter==10
                    ? tool==BoosterKind.Hammer ? 451 : tool==BoosterKind.Atlas ? 464 : 455
                    : tool==BoosterKind.Hammer ? 401 : tool==BoosterKind.Atlas ? 430 : 405;
                if (game.CurrentLevel!=n)
                {
                    game.Load(n-1);
                    do {yield return null;} while (!game.InitializationComplete || game.Busy);
                    Require(game.CanAct && game.CurrentLevel==n, $"Could not load {n}");
                }
                if (tool==BoosterKind.Hammer || chapter==9 && tool==BoosterKind.Axe)
                {
                    var intro = PlayerCard(game,hud,chapter);
                    while (intro.MoveNext()) yield return null;
                }
                if (tool==BoosterKind.Hammer)
                {
                    var prompts = PlayerToolPrompts(game,hud,chapter);
                    while (prompts.MoveNext()) yield return null;
                }

                // Authorize through a disposable profile. A repeated confirmation
                // for the same command must not spend an additional charge.
                var player = PlayerProfile.New(new[]{1,1,1,1});
                player.completed=n-1;
                player.currentLevel=n;
                player.tools=new[]{1,1,1,1};
                string folder = Path.Combine(ScreenshotFolder,"Profiles",Guid.NewGuid().ToString("N"));
                ProfileService Open() => new ProfileService(new FileProfileRepository(folder,()=>player));
                var service = Open();
                string id = Guid.NewGuid().ToString("N"), command = Guid.NewGuid().ToString("N");
                service.Reserve(id,n,ProfileJson.Hash(assets.boards.levels[n-1].text),new int[4],50,1);
                service.CommitStart(id);
                int debits = 0;
                game.CommitToolSpend=(k,x,y)=>{
                    Require(k==tool,"Unexpected spend request");
                    service.SpendTool(id,command,(int)k);
                    debits++;
                    return true;
                };

                if (n==451)
                {
                    var check = CheckVacantHammer(game,helper);
                    while (check.MoveNext()) yield return null;
                    Require(debits==0 && observed==null,"Vacant coop spent a tool or emitted a turn");
                }
                observed=null;
                int moves=game.Model.Moves;
                game.SelectBooster((int)tool);
                if (tool!=BoosterKind.Atlas)
                {
                    yield return null;
                    Cell target = n==451 ? new Cell(7,9) : n==401 ? game.Model.Snapshot().snowmanCells.First() : game.Model.Level.blueprints[0].pins[0];
                    var point = BoardPoint(game,target);
                    game.VerificationPlayerGesture(point,point);
                }
                do {yield return null;} while (game.Busy);
                yield return null;
                Require(game.CanAct && observed!=null && observed.accepted && debits==1 &&
                    game.SharedToolInventory.Count(tool)==0 && game.Model.Moves==moves && helper.text=="" &&
                    !hud.GetComponentInChildren<BoosterSelectionShade>(), $"Incorrect {tool} control handoff, debit or move cost");
                var step = observed.steps.First(s=>s.kind=="booster");
                Require(step.booster.kind==tool && (tool==BoosterKind.Atlas ? step.motion.Count>0 :
                    n==451 ? step.collections.Count(c=>c.family=="goldenegg")==1 && game.Model.Goals["goldenegg"]==49 :
                    step.winterChanges.Any(c=>c.kind==(n==401 ? "snowman" : "pin"))), $"L{n} missing {tool} impact");
                var restored = Open();
                restored.SpendTool(id,command,(int)tool);
                Require(restored.Read().tools[(int)tool]==0 && restored.Read().attempts.Single(a=>a.id==id).toolCommands.Count==1,
                    "Repeated confirmation changed the debit");
                string checkpoint = JsonUtility.ToJson(game.Model.Checkpoint());
                game.SelectBooster((int)tool);
                yield return null;
                Require(purchases==(int)tool+1 && debits==1 && checkpoint==JsonUtility.ToJson(game.Model.Checkpoint()),
                    $"L{n} empty {tool} should request a purchase without using the tool");
                Debug.Log($"CHAPTER{chapter}_TOOL_OK level={n} tool={tool} moves={moves} debit={debits}");
            }
            string numbers = chapter==10 ? "451" : "401,405";
            Debug.Log($"CHAPTER{chapter}_TUTORIALS_OK levels=50 cards={numbers} freeTools=0 gestures=0 tools=4 emptyRequests=4");
        }
    }
}
#endif
