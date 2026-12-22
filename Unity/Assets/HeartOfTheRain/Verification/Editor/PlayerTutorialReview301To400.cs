#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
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
        const string PlayerTutorialRangeFlag = "HOTR_PLAYER_TUTORIALS_301_400";

        [Serializable] sealed class OwnedOpeningReceipt
        {
            public int level, budget;
            public long seed;
            public string attemptId, status;
            public int[] selected, grantedKinds, remainingStock;
            public Piece[] granted;
            public List<ReplayMove> actions = new List<ReplayMove>();
        }

        public static void VerifyOwnedStartingItemsAndReferenceTargets()
        {
            VerifyOwnedStartingItems301To400();
            ComboObstacleAudit301To400.RunReferenceTargets();
        }

        [Serializable] sealed class OwnedGoldenReceipt
        {
            public string attemptId;
            public long seed;
            public int level, startingId, secondId, createdSeekers, assigned, unassigned;
            public int[] selected, remainingStock;
            public List<ReplayMove> actions = new List<ReplayMove>();
        }

        public static void VerifyOwnedGolden301()
        {
            const int level = 301;
            string text = ChapterThreeAssets().gameplay.boards.levels[level-1].text;
            var definition = JsonUtility.FromJson<LevelData>(text);
            int[] initial = {2,2,2,2};
            var prelevel = new PreLevelSession(initial);
            prelevel.Open(level,5,null,50,1,definition:definition);
            Require(prelevel.Toggle(3), "Could not select the owned Golden Seeker.");
            Require(prelevel.TryBegin(out var ticket), "Could not start with the owned Golden Seeker.");
            var id = ProfileJson.Hash("Owned starter review|301|8").Substring(0,32);
            var folder = Path.Combine(ScreenshotFolder,"Profiles",Guid.NewGuid().ToString("N"));
            PlayerProfile NewPlayer()
            {
                var p = PlayerProfile.New(initial);
                p.completed=level-1;p.currentLevel=level;
                return p;
            }
            var profile = new ProfileService(new FileProfileRepository(folder,NewPlayer));
            int[] selected = {0,0,0,1};
            var held = profile.Reserve(id,level,ProfileJson.Hash(text),selected,50,1);
            var board = new BoardModel(definition,(uint)held.seed);
            var openingGems = new HashSet<int>(board.Pieces.Values.Where(p=>p.family=="gem").Select(p=>p.id));
            Require(ticket.powerKinds.SequenceEqual(new[]{16}) && board.TryPlaceStartingPowers(ticket.powerKinds,out _),
                "The paid selection failed to grant Golden Seeker.");
            var owned = board.Pieces.Values.Single(p=>p.family=="power" && p.power==16);
            Require(openingGems.Contains(owned.id), "Owned Golden Seeker was already on the scheduled board.");
            profile.CommitStart(id);
            Require(prelevel.Complete(ticket), "The Golden Seeker ticket did not complete.");
            var stock = profile.Read().starting;
            Require(stock.SequenceEqual(new[]{2,2,2,1}), "Incorrect debit for the Golden Seeker.");
            var receipt = new OwnedGoldenReceipt{level=level,seed=held.seed,attemptId=id,startingId=owned.id,
                selected=selected,remainingStock=stock};
            int[,] coords = {{1,5,2,5},{0,8,1,8},{0,2,1,2},{1,4,2,4}};
            for (int i=0;i<coords.GetLength(0);i++)
            {
                var move = new ReplayMove{kind="swap",ax=coords[i,0],ay=coords[i,1],bx=coords[i,2],by=coords[i,3],
                    before=CampaignReplayRules.Fingerprint(board)};
                var isDouble = i==coords.GetLength(0)-1;
                if (isDouble)
                {
                    var a=board.At(move.ax,move.ay);var b=board.At(move.bx,move.by);
                    Require(a.family=="power" && a.power==16 && b.family=="power" && b.power==16 &&
                        a.id!=b.id && (a.id==owned.id || b.id==owned.id), "The pair lost the owned Golden Seeker.");
                    receipt.secondId=a.id==owned.id?b.id:a.id;
                    Require(openingGems.Contains(receipt.secondId), "The other Golden Seeker was not made from a regular tile.");
                }
                var outcome = board.Swap(move.ax,move.ay,move.bx,move.by);
                Require(outcome.accepted && board.Moves==definition.movesProposal-i-1,"Golden Seeker swipe was rejected.");
                move.after=CampaignReplayRules.Fingerprint(board);
                receipt.actions.Add(move);
                if (isDouble)
                {
                    var plan=outcome.steps.First(s=>s.powerPlan!=null).powerPlan;
                    Require(plan.kind==BoardModel.DoubleGoldenSeekerCombo && plan.createdSeekers==5 &&
                        plan.flights.Length==5 && plan.unassignedSeekers==0, "The double Golden pair failed to launch five targeted seekers.");
                    receipt.createdSeekers=plan.createdSeekers;receipt.assigned=plan.flights.Length;receipt.unassigned=plan.unassignedSeekers;
                }
            }
            File.WriteAllText(Path.Combine(ScreenshotFolder,"OwnedGolden301.json"),JsonUtility.ToJson(receipt,true));
            Debug.Log("OWNED_GOLDEN_301_OK oneStockDebit=1 paidAndFormedPairTurn=4 seekersLaunched=5 assigned=5");
        }

        public static void VerifyOwnedStartingItems301To400()
        {
            var catalog = ChapterThreeAssets().gameplay.boards.levels;
            var tutorial = JsonUtility.FromJson<LevelData>(catalog[304].text);
            int[] kinds = {4,21,7,16};
            foreach (int seed in new[]{tutorial.tileSeed}.Concat(tutorial.retryOpeningSeeds))
            for (int mask=0; mask<16; mask++)
            {
                var prelevel = new PreLevelSession(new[]{2,2,2,2});
                prelevel.Open(305,5,null,50,1,definition:tutorial);
                for (int slot=0; slot<4; slot++)
                    if ((mask & (1<<slot))!=0) Require(prelevel.Toggle(slot),"Owned starter unavailable on 305.");
                Require(prelevel.TryBegin(out var ticket) && ticket.powerKinds.SequenceEqual(
                    kinds.Where((kind,slot)=>(mask & (1<<slot))!=0)), "Pre-level selection changed its item kind.");
                VerifyRainKeyOpening(tutorial,seed,ticket.powerKinds);
            }

            var profileRun = Path.Combine(ScreenshotFolder,"Profiles",Guid.NewGuid().ToString("N"));
            foreach (int level in new[]{301,351})
            foreach (int mask in new[]{1,2,4,8,3,15})
            {
                string text=catalog[level-1].text;
                var definition=JsonUtility.FromJson<LevelData>(text);
                int[] initial={2,2,2,2};
                var prelevel=new PreLevelSession(initial);
                prelevel.Open(level,5,null,50,1,definition:definition);
                int[] chosen=Enumerable.Range(0,4).Select(slot=>(mask>>slot)&1).ToArray();
                for (int slot=0;slot<4;slot++)
                    if(chosen[slot]!=0) Require(prelevel.Toggle(slot),"Owned starting item is unavailable.");
                Require(prelevel.TryBegin(out var ticket) && !prelevel.TryBegin(out _),"Duplicate pre-level start.");
                var id=ProfileJson.Hash($"Owned starter review|{level}|{mask}").Substring(0,32);
                string folder=Path.Combine(profileRun,id);
                PlayerProfile NewPlayer()
                {
                    var value=PlayerProfile.New(initial);
                    value.completed=level-1;value.currentLevel=level;value.stars=level-1;value.coins=2500;
                    return value;
                }
                ProfileService Reopen()=>new ProfileService(new FileProfileRepository(folder,NewPlayer));
                var profile=Reopen();
                var before=profile.Read();
                var held=profile.Reserve(id,level,ProfileJson.Hash(text),chosen,50,1);
                Require(held.state=="Reserved" && profile.Read().starting.SequenceEqual(initial),"Reservation spent stock early.");
                var board=new BoardModel(definition,(uint)held.seed);
                var original=board.Pieces.Values.ToDictionary(p=>p.id,p=>p.family);
                Require(board.TryPlaceStartingPowers(ticket.powerKinds,out var error),error);
                var granted=board.Pieces.Values.Where(p=>p.family=="power" && original[p.id]=="gem")
                    .OrderBy(p=>p.power).Select(p=>p.Copy()).ToArray();
                Require(granted.Select(p=>p.power).SequenceEqual(ticket.powerKinds.OrderBy(v=>v)) &&
                    board.Turn==0 && board.Moves==definition.movesProposal, "One-shot grant did not match the ticket.");
                string opening=CampaignReplayRules.Fingerprint(board);
                Require(!board.TryPlaceStartingPowers(ticket.powerKinds,out _) &&
                    CampaignReplayRules.Fingerprint(board)==opening, "A repeated board grant changed the opening.");
                board=BoardModel.FromCheckpoint(definition,board.Checkpoint());
                Require(!board.TryPlaceStartingPowers(ticket.powerKinds,out _) &&
                    CampaignReplayRules.Fingerprint(board)==opening, "A restored opening accepted a second grant.");
                profile.CommitStart(id);
                Require(prelevel.Complete(ticket) && !prelevel.Complete(ticket),"Duplicate pre-level completion.");
                profile=Reopen();profile.CommitStart(id);
                var committed=Reopen().Read();
                var stock=initial.Select((n,slot)=>n-chosen[slot]).ToArray();
                Require(committed.starting.SequenceEqual(stock) && committed.tools.SequenceEqual(before.tools) &&
                    committed.lives==before.lives && committed.coins==before.coins, "Invalid durable item debit.");
                var receipt=new OwnedOpeningReceipt{level=level,budget=definition.movesProposal,seed=held.seed,
                    attemptId=id,selected=chosen,grantedKinds=ticket.powerKinds,granted=granted,remainingStock=stock};
                if (mask==3)
                {
                    var rocket=granted.Single(p=>p.power==4);var bomb=granted.Single(p=>p.power==21);
                    var move=new ReplayMove{kind="swap",ax=rocket.x,ay=rocket.y,bx=bomb.x,by=bomb.y,before=opening};
                    Require(board.LegalSwaps().Any(pair=>pair.Any(p=>p.x==rocket.x&&p.y==rocket.y) &&
                        pair.Any(p=>p.x==bomb.x&&p.y==bomb.y)),"Owned Rocket and Bomb did not form a legal pair.");
                    var turn=board.Swap(move.ax,move.ay,move.bx,move.by);
                    Require(turn.accepted && board.Moves==receipt.budget-1 &&
                        turn.steps.First(s=>s.powerPlan!=null).powerPlan.kind==2,"Owned pair failed its Rocket + Bomb activation.");
                    move.after=CampaignReplayRules.Fingerprint(board);receipt.actions.Add(move);
                    var tieBreaks=new System.Random(unchecked((int)held.seed));
                    while(board.Status=="Playing")
                    {
                        move=CampaignPlayerReview400.ChooseVisibleGesture(board,tieBreaks);
                        Require(move!=null,"No visible follow-up gesture.");
                        move.before=CampaignReplayRules.Fingerprint(board);
                        var result=move.kind=="swap"?board.Swap(move.ax,move.ay,move.bx,move.by):board.Tap(move.ax,move.ay);
                        Require(result.accepted && board.Moves==receipt.budget-receipt.actions.Count-1,"Invalid follow-up cost.");
                        move.after=CampaignReplayRules.Fingerprint(board);receipt.actions.Add(move);
                    }
                    Require(board.Status=="Won" || board.Status=="Out of moves","Paid opening failed to reach a normal outcome.");
                }
                receipt.status=board.Status;
                File.WriteAllText(Path.Combine(ScreenshotFolder,$"Owned-{level}-{mask}.json"),JsonUtility.ToJson(receipt,true));
            }
            Debug.Log("OWNED_STARTING_POWERS_301_400_OK ticketAndWalletCases=12 guidedOpenings=48 paidPairSwipes=2");
        }

        [InitializeOnLoadMethod]
        static void ResumePlayerTutorials301To400()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(PlayerTutorialRangeFlag) == "1")
                capture = PlayerTutorialScreens301To400();
        }

        public static void CapturePlayerTutorials301To400()
        {
            Environment.SetEnvironmentVariable(PlayerTutorialRangeFlag, "1");
            capture = PlayerTutorialScreens301To400();
            CaptureOpenings();
        }

        static IEnumerator PlayerTutorialScreens301To400()
        {
            GameLocale.Select(0);
            var assets = ChapterThreeAssets().gameplay;
            foreach (int number in Enumerable.Range(301, 100))
            {
                var level = JsonUtility.FromJson<LevelData>(assets.boards.levels[number-1].text);
                var cards = ObstacleIntroductionRules.Plan(level, number-1, false, false);
                string family = number == 301 ? "crownlion" : number == 305 ? "diamondcase" : number == 351 ? "stormbell" : null;
                Require(level.globalLevel == number && (family == null ? cards.Length == 0 : cards.Length == 1 && cards[0].Family == family),
                    $"Unexpected first-visit introduction at level {number}.");
                if (family != null)
                {
                    Require(ObstacleIntroductionRules.Plan(level, number-1, true, false).Length == 0 &&
                        ObstacleIntroductionRules.Plan(level, number-1, false, true).Length == 0 &&
                        ObstacleIntroductionRules.Plan(level, number, false, false).Length == 0, $"Repeated {family} introduction.");
                    Require(Enumerable.Range(0,5).All(locale => !string.IsNullOrWhiteSpace(cards[0].Title(locale)) &&
                            !string.IsNullOrWhiteSpace(cards[0].Instruction(locale))), $"Missing {family} copy.");
                }
                Require(!level.freeOpeningHammer && !level.freeOpeningAxe && !level.freeOpeningRam && !level.freeOpeningAtlas &&
                        GameplayScreen.HasMatchLesson(number) == (number == 305), $"Unexpected guided input at level {number}.");
                if (number == 305)
                {
                    var kinds = new[] {4,21,7,16};
                    foreach (int seed in new[] { level.tileSeed }.Concat(level.retryOpeningSeeds))
                    for (int mask = 0; mask < 16; mask++)
                        VerifyRainKeyOpening(level, seed, kinds.Where((kind,index) => (mask & 1 << index) != 0).ToArray());
                }
            }

            var game = new GameObject("Owned booster instruction review").AddComponent<GameplayScreen>();
            game.uiAssets = assets;
            game.initialLevel = 353;
            game.showLevelIntro = false;
            game.HintsEnabled = false;
            game.SharedToolInventory = new BoosterInventory { hammer=1, axe=1, ram=1 };
            while (!game.InitializationComplete || game.Busy || Screen.width != CaptureWidth || Screen.height != CaptureHeight)
                yield return null;
            var hud = game.GetComponent<GameplayHUD>();
            var helper = hud.GetComponentsInChildren<Text>().Single(label => label.name == "HUD helper");
            string board = JsonUtility.ToJson(game.Model.Checkpoint());
            string[] prompts = {"Hammer: choose a tile", "Axe: choose a column", "Ram: choose a row"};
            for (int kind = 0; kind < prompts.Length; kind++)
            {
                game.SelectBooster(kind);
                yield return null;
                var shade = hud.GetComponentInChildren<BoosterSelectionShade>();
                Require(helper.text == prompts[kind] && shade && shade.gameObject.activeInHierarchy,
                    $"Owned tool {kind} should show its targeting instruction and selection shade.");
                if (kind == 0)
                {
                    var armed = CapturePlate("Level353-HammerArmed.png");
                    while (armed.MoveNext()) yield return null;
                    CheckAimingInstructionPixels(helper);
                }
                hud.ShowPause();
                Require(hud.IsBlocking, "Opening pause with a tool armed must block input.");
                hud.Close(true);
                yield return null;
                Require(game.CanAct && !shade.gameObject.activeInHierarchy && helper.text == "" &&
                        JsonUtility.ToJson(game.Model.Checkpoint()) == board && game.SharedToolInventory.Count((BoosterKind)kind) == 1,
                    $"Resuming after cancelling tool {kind} must clear its instruction and preserve the board and stock.");
                if (kind == 0)
                {
                    var cancelled = CapturePlate("Level353-HammerCancelled.png");
                    while (cancelled.MoveNext()) yield return null;
                }
            }
            game.SelectBooster((int)BoosterKind.Hammer);
            yield return null;
            var bell = game.Model.Pieces.Values.First(p => p.family == "stormbell" && p.IsAnchor && p.hp == 5);
            var target = BoardPoint(game, new Cell(bell.x, bell.y));
            int moves = game.Model.Moves;
            game.VerificationPlayerGesture(target, target);
            do { yield return null; } while (game.Busy);
            Require(game.SharedToolInventory.hammer == 0 && game.Model.At(bell.x, bell.y).hp == 4 &&
                    game.Model.Moves == moves && helper.text == "" && !hud.GetComponentInChildren<BoosterSelectionShade>(),
                "The rearmed Hammer must hit the tapped Bell once, retire the instruction and preserve the move budget.");
            UnityEngine.Object.Destroy(game.gameObject);
            yield return null;
            var rainKey = CaptureRainKeyTutorial();
            while (rainKey.MoveNext()) yield return null;
            Debug.Log("PLAYER_TUTORIALS_301_400_OK levels=100 cards=301,305,351 freeTools=0 paidCancel=3 paidHit=1 rainKeySwipes=2 starterOpenings=48");
        }

        static void CheckAimingInstructionPixels(Text helper)
        {
            var image = new Texture2D(2, 2);
            try
            {
                var file = Path.Combine(ScreenshotFolder, "Level353-HammerArmed.png");
                Require(!helper.raycastTarget && image.LoadImage(File.ReadAllBytes(file)), "Missing aiming instruction plate.");
                var corners = new Vector3[4];
                helper.rectTransform.GetWorldCorners(corners);
                var min = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
                var max = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
                var pixels = image.GetPixels32();
                int bright = 0;
                for (int y = Mathf.Max(0, Mathf.CeilToInt(min.y)); y < Mathf.Min(image.height, (int)max.y); y++)
                for (int x = Mathf.Max(0, Mathf.CeilToInt(min.x)); x < Mathf.Min(image.width, (int)max.x); x++)
                {
                    var c = pixels[y * image.width + x];
                    if (Mathf.Min(c.r, Mathf.Min(c.g, c.b)) >= 170) bright++;
                }
                Require(bright >= 80, $"Targeting text is covered by the aiming shade. Bright instruction pixels: {bright}.");
                Debug.Log($"PLAYER_TUTORIAL_L353_ARMED_GLYPHS {bright}");
            }
            finally { UnityEngine.Object.DestroyImmediate(image); }
        }
    }
}
#endif
