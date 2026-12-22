#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using HeartOfTheRain.App.Celebrations;
using HeartOfTheRain.App.Journey;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.App.RuStore.Editor;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const int ChapterFourStart = 151;
        const int ChapterFourEnd = ChapterFourStart + CampaignProgression.LevelsPerChapter - 1;

        [InitializeOnLoadMethod]
        static void ResumeChapterFourCapture()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable("HOTR_CHAPTER4_OPENINGS") == "1")
                capture = CampaignOpeningScreens(ChapterFourStart, 4);
        }

        public static void CaptureChapterFour()
        {
            capture = CampaignOpeningScreens(ChapterFourStart, 4);
            CaptureOpenings();
        }

        public static void VerifyChapterFour()
        {
            var assets = ChapterThreeAssets();
            var catalog = assets.gameplay.boards.levels;
            var dimensionBlockers = RuStoreReleasePreflight.CampaignDimensionBlockers();
            Require(dimensionBlockers.Count == 0, string.Join(", ", dimensionBlockers));
            var failures = new List<string>();
            for (int number = ChapterFourStart; number <= ChapterFourEnd; number++)
            {
                try
                {
                    var level = JsonUtility.FromJson<LevelData>(catalog[number - 1].text);
                    Require(VersionedLevel117.MatchesNumber(level, number) && level.chapterFourVersion == 1,
                        "Chapter 4 level identity differs from its catalog slot");
                    foreach (var goal in level.goals)
                        Require(assets.gameplay.Get(GameplayHUD.GoalSprite(goal.family)), "Missing goal artwork for " + goal.family);
                    var seeds = new[] { level.tileSeed }.Concat(level.retryOpeningSeeds).ToArray();
                    Require(seeds.Length == 3 && seeds.All(seed => seed > 0) && seeds.Distinct().Count() == 3,
                        "Three distinct opening seeds required");
                    foreach (int seed in seeds)
                    {
                        var model = new BoardModel(level, (uint)seed);
                        model.ValidateCampaignOpening();
                        CheckChapterFourCheckpoint(model);
                        var power = model.Pieces.Values.FirstOrDefault(model.CanActivatePower);
                        var pair = model.LegalSwaps().FirstOrDefault();
                        var turn = power != null ? model.Tap(power.x, power.y) : pair != null ?
                            model.Swap(pair[0].x, pair[0].y, pair[1].x, pair[1].y) : null;
                        Require(turn != null && turn.accepted && (model.Status == "Playing" || model.Status == "Won"),
                            "Opening does not settle after the first legal input on seed " + seed);
                        CheckChapterFourCheckpoint(model);
                    }
                    Debug.Log("CHAPTER4_MODEL_OK " + number + " " + seeds.Length);
                }
                catch (Exception error)
                {
                    failures.Add(number + " " + error.Message);
                    Debug.LogError("CHAPTER4_MODEL_FAILURE " + number + " " + error);
                }
            }
            CheckChapterFourIntroductions(assets);
            CheckChapterFourProgression(assets);
            CheckChapterFourRefillsAndLasers(catalog);
            CheckReferenceLockerRetirement(catalog);
            CheckChapterFourVoltSafe(assets);
            CheckReferenceFrostWalls(catalog);
            CheckChapterFourStartingPowers(catalog);
            ChapterFourObstacleVerification.Run();
            Require(failures.Count == 0, string.Join("\n", failures));
            Debug.Log("CHAPTER4_VERIFIED 50 levels");
        }

        static void CheckChapterFourStartingPowers(TextAsset[] catalog)
        {
            foreach(int number in new[] {161,169,182})
            {
                var level=JsonUtility.FromJson<LevelData>(catalog[number-1].text);
                var board=new BoardModel(level);
                var opening=JsonUtility.ToJson(board.Snapshot());
                var stock=new[]{2,2,2,2};
                var session=new PreLevelSession(stock);
                session.Open(number,5,null,0,0,definition:level);
                for(int index=0;index<4;index++)
                    Require(session.Toggle(index)==(number!=169),"Incorrect starting booster capacity on Level "+number);
                if(number==169)
                    Require(!board.TryPlaceStartingPowers(new[]{4},out _),"Level 169 granted an item on its ice-only opening");
                Require(session.TryBegin(out var ticket),"Pre-level refused Level "+number);
                var selected=session.View.selected.Select(chosen=>chosen?1:0).ToArray();
                var save=PlayerProfile.New(stock);
                save.completed=number-1;save.currentLevel=number;
                var repo=new MemoryProfileRepository(save);
                var profile=new ProfileService(repo);
                string attempt=Guid.NewGuid().ToString("N");
                profile.Reserve(attempt,number,level.id,selected,0,0);
                Require(board.TryPlaceStartingPowers(ticket.powerKinds,out _) && session.Complete(ticket),
                    "Could not initialize the selected starting powers on Level "+number);
                profile.CommitStart(attempt);
                Require(JsonUtility.ToJson(board.Snapshot())==opening,"Starting items altered the reference opening on Level "+number);
                BoardModel Restore() => BoardModel.FromCheckpoint(level,
                    JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(board.Checkpoint())));
                board=Restore();
                profile=new ProfileService(repo);
                profile.CommitStart(attempt);
                Require(!session.Complete(ticket) && !board.TryPlaceStartingPowers(ticket.powerKinds,out _) &&
                    profile.Read().starting.SequenceEqual(stock.Zip(selected,(owned,spent)=>owned-spent)),
                    "Restoring or replaying a start spent the selection twice on Level "+number);
                if(number==169)
                {
                    Require(ticket.powerKinds.Length==0 && profile.Read().starting.SequenceEqual(stock),
                        "A player lost starting stock on the ice-only Level 169 opening");
                    continue;
                }
                TurnResult delivery;
                if(number==161)
                {
                    var crack=board.Swap(6,7,5,7);
                    Require(crack.accepted && Enumerable.Range(0,9).All(x=>board.At(x,6)?.hp==(x>=3 && x<=5?3:4)) &&
                        board.Pieces.Values.All(p=>p.family!="power"),"Starting items interrupted the first ice-wall lesson move");
                    board=Restore();
                    delivery=board.Swap(6,8,5,8);
                    Require(delivery.accepted && delivery.steps.Any(s=>s.kind=="trellisMend"),
                        "Starting items interrupted the second ice-wall lesson move");
                }
                else
                {
                    delivery=board.Swap(8,8,8,9);
                    Require(delivery.accepted && board.Moves==39 && board.Goals["crate"]==24 && board.Goals["petal"]==24,
                        "Starting items interrupted the recorded three-reel discharge");
                }
                var grant=delivery.steps.Single(s=>s.kind=="startingPowers");
                Require(grant.created.Select(p=>p.power==5?4:p.power).SequenceEqual(ticket.powerKinds) &&
                    grant.created.All(p=>board.At(p.x,p.y)?.id==p.id),"A selected power is missing after the guided moves");
                Require(number==161 ? board.At(8,9)?.power==4 && board.At(0,9)?.power==7 : board.At(2,8)?.power==5,
                    "The photographed post-lesson power positions or directions differ on Level "+number);
                board=Restore();
                var next=board.Tap(grant.created[0].x,grant.created[0].y);
                Require(next.accepted && next.steps.All(s=>s.kind!="startingPowers"),"A restored grant was delivered twice");
            }
            Debug.Log("CHAPTER4_STARTING_POWERS_OK guided delivery, stock, and checkpoints on Levels 161, 169, and 182");
        }

        static void CheckReferenceFrostWalls(TextAsset[] catalog)
        {
            BoardModel Board(int number) => new BoardModel(JsonUtility.FromJson<LevelData>(catalog[number-1].text));
            var lesson = Board(161);
            var match = lesson.Swap(6,7,5,7);
            Require(match.accepted && lesson.Goals["frosttrellis"]==36 &&
                Enumerable.Range(0,9).All(x=>lesson.At(x,6)?.hp==(x>=3 && x<=5?3:4)),
                "First adjacent match must crack only the three contacted panes of the nine-cell wall");
            CheckChapterFourCheckpoint(lesson);
            var away=lesson.Swap(6,8,5,8);
            Require(away.accepted && away.steps.Any(step=>step.kind=="trellisMend") &&
                Enumerable.Range(0,9).All(x=>lesson.At(x,6)?.hp==4),
                "The recorded away match must restore the three cracked panes");

            var bank=Board(169);
            Require(bank.Pieces.Count==89 && bank.Goals["frosttrellis"]==85,"Level 169 must open with 85 ice cells and four Bombs");
            var blast=bank.Tap(4,3);
            Require(blast.accepted && bank.Moves==20 && bank.Goals["frosttrellis"]==0 &&
                !bank.Pieces.Values.Any(p=>p.family=="frosttrellis"),"Level 169 opening Bomb must clear the full connected wall");
            Require(bank.Goals["egg"]==15 && bank.Goals["pumpkin"]==15 && bank.Goals["floor"]==44 &&
                bank.Goals["ironseal"]==44, "Level 169 blast reached behind the ice: " +
                string.Join(", ", bank.Goals.Select(g=>g.Key+"="+g.Value)));
            for(int y=4;y<=6;y++)
                for(int x=2;x<=6;x++)
                {
                    var tile=bank.At(x,y);
                    Require(tile?.family=="gem" && tile.color==((x+y)%2==0?4:5),
                        "Level 169 reveal differs from the native Sun and Water Drop checkerboard");
                }
            CheckChapterFourCheckpoint(bank);
            Debug.Log("CHAPTER4_FROST_WALLS_OK adjacent crack, missed-move healing, 85-cell shatter and checkpoint restore");
        }

        static void CheckChapterFourCheckpoint(BoardModel model)
        {
            string json = JsonUtility.ToJson(model.Checkpoint());
            var restored = BoardModel.FromCheckpoint(model.Level, JsonUtility.FromJson<BoardCheckpoint>(json));
            Require(JsonUtility.ToJson(restored.Checkpoint()) == json, "Restored checkpoint differs from the saved board");
        }

        internal static BoardCheckpoint Locker190ReleaseCheckpoint(LevelData level, out Cell finalTarget)
        {
            var state = new BoardModel(level).Checkpoint();
            // Recreate the late L190 frame: three Lanterns directly above the
            // Locker bank, with both the crate and pumpkin counters checked.
            state.board.pieces = state.board.pieces.Where(p => p.family != "crate" && p.family != "pumpkin").ToArray();
            foreach (var lantern in state.board.pieces.Where(p => p.family == "watchlantern"))
                lantern.y = lantern.x == 4 ? 2 : 1;
            foreach (var goal in state.board.goals)
                if (goal.family == "lockergem") goal.count = 2;
                else if (goal.family == "crate" || goal.family == "pumpkin") goal.count = 0;
            var board = BoardModel.FromCheckpoint(level, state);
            finalTarget = new Cell(1,0);
            var first = board.UseBooster(BoosterKind.Hammer, finalTarget.x, finalTarget.y, new BoosterInventory { hammer = 1 });
            Require(first.accepted && board.Goals["lockergem"] == 1 &&
                board.Pieces.Values.Count(p => p.family == "locker") == 9, "L190 lost its bank before the last jewel");
            return board.Checkpoint();
        }

        static void CheckReferenceLockerRetirement(TextAsset[] catalog)
        {
            var level = JsonUtility.FromJson<LevelData>(catalog[189].text);
            var state = Locker190ReleaseCheckpoint(level, out var target);
            var board = BoardModel.FromCheckpoint(level, state);
            var last = board.UseBooster(BoosterKind.Hammer, target.x, target.y, new BoosterInventory { hammer = 1 });
            Require(last.accepted && board.Goals["lockergem"] == 0 && board.Goals["watchlantern"] == 0 &&
                board.Status == "Won" && last.steps.SelectMany(s=>s.collections).Count(c=>c.family=="lockergem") == 1 &&
                last.steps.SelectMany(s=>s.removed).Count(r=>r.piece.family=="locker") == 9 &&
                last.steps.SelectMany(s=>s.damage).Count(d=>d.family=="locker" && d.afterHP==0) == 9,
                "L190 final jewel must retire the nine Lockers and deliver three Lanterns through the opened bank");
            CheckChapterFourCheckpoint(board);

            var chamber = JsonUtility.FromJson<LevelData>(catalog[154].text);
            state = new BoardModel(chamber).Checkpoint();
            state.board.goals.Single(g=>g.family=="lockergem").count = 0;
            var hidden = BoardModel.FromCheckpoint(chamber,state);
            var vault = hidden.Pieces.Values.Single(p=>p.family=="referencevault" && p.IsAnchor);
            var advance = typeof(BoardModel).GetMethod("AdvanceReferenceVault",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var step = new BoardStep();
            int charges = vault.hp;
            for (int i=0;i<charges;i++) advance.Invoke(hidden,new object[] {vault,vault.color,step,0f});
            Require(hidden.Pieces.Values.All(p=>p.family!="locker" && p.family!="referencevault") &&
                hidden.Pieces.Values.Count(p=>p.family=="coin") == 10, "A later vault must release its remaining goals only");
            CheckChapterFourCheckpoint(hidden);
        }

        static void CheckChapterFourRefillsAndLasers(TextAsset[] catalog)
        {
            LevelData Read(int number) => JsonUtility.FromJson<LevelData>(catalog[number - 1].text);
            var board = new BoardModel(Read(151));
            int priorSupply = board.Checkpoint().remainingKnightReserve;
            var middle = board.UseBooster(BoosterKind.Hammer, 4, 6, new BoosterInventory { hammer = 1 });
            Require(middle.accepted && middle.steps.SelectMany(s => s.motion).Any(m => m.spawned && m.toY >= 4) &&
                board.Pieces.Values.Where(p => p.family == "ironseal").All(p => p.y <= 2),
                "The main chamber must refill with regular pieces while the Knight reserve is active");
            var lower = board.UseBooster(BoosterKind.Hammer, 4, 0, new BoosterInventory { hammer = 1 });
            Require(lower.accepted && board.At(4, 2)?.family == "ironseal" &&
                board.Checkpoint().remainingKnightReserve < priorSupply,
                "The lower island must receive a Knight from its own entrance after a hit");
            CheckChapterFourCheckpoint(board);

            var turtle = Read(157);
            var geometry = PlaybackPreparationJob79.CaptureGeometry(PlaybackPreparationJob79.CaptureGeometry(turtle));
            Require(geometry.UsesTurtleRoll && geometry.UsesTopFedGapPresentation &&
                geometry.activeCells.Length == turtle.activeCells.Length, "Worker dropped Chapter 4 Turtle or gap geometry");

            var crossing = typeof(BoardModel).GetMethod("InterceptFallingPower",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            foreach (int number in new[] { 160, 170, 180, 195 })
            {
                var level = Read(number);
                var model = new BoardModel(level);
                foreach (var guardian in model.Pieces.Values.Where(p => p.family == "laser" && p.IsAnchor))
                {
                    bool right = !(number == 160 && guardian.x == 7 || number == 180 && guardian.y == 6 ||
                        number == 195 && guardian.x == 3);
                    Require(level.GuardianFacesRight(guardian) == right, $"Wrong beam facing at L{number} ({guardian.x},{guardian.y})");
                    foreach (int offset in new[] { -1, 1 })
                    {
                        float x = guardian.x + offset;
                        var impact = new BoardStep();
                        var power = new Piece { family = "power", power = 4 };
                        bool intercepted = (bool)crossing.Invoke(model, new object[] { power, x, guardian.y+1f, x, (float)guardian.y, impact });
                        bool hitThisBeam = intercepted && impact.laserInterceptions.Single().laserId == guardian.id;
                        Require(hitThisBeam == (right == (offset == 1)), $"Wrong falling-power interception on L{number}");
                    }
                }
            }
        }

        static void CheckChapterFourVoltSafe(PreLevelAssets assets)
        {
            var level = JsonUtility.FromJson<LevelData>(assets.gameplay.boards.levels[154].text);
            var board = new BoardModel(level);
            Piece Vault() => board.Pieces.Values.FirstOrDefault(p => p.family == "referencevault" && p.IsAnchor);
            var safe = Vault();
            Require(safe?.color == BoardModel.VoltColor && safe.hp == 18 && !board.Goals.ContainsKey("volt"),
                "The Level 155 Safe must require 18 Volts without a separate Volt HUD objective");
            var canvas = new GameObject("Volt counter test", typeof(RectTransform));
            try
            {
                using var counter = new SafeLockHUD416((RectTransform)canvas.transform, assets.gameplay);
                var icon = counter.Bounds.Find("Required tile").GetComponent<UnityEngine.UI.Image>();
                var volt = assets.gameplay.Get(GameplayHUD.GoalSprite("volt"));
                Require(volt, "Missing Volt artwork");
                var tools = new BoosterInventory { hammer = 64 };
                int generated = 0, collected = 0;
                while ((safe = Vault()) != null && tools.hammer > 0)
                {
                    counter.Show(safe, Vector2.zero, false);
                    Require(counter.Visible && icon.sprite == volt && counter.Remaining == 18 - collected,
                        "Visible Volt icon or remaining Safe quota disagrees with collections");
                    var target = board.Pieces.Values.FirstOrDefault(piece => piece.family == "volt") ??
                        board.Pieces.Values.First(piece => piece.family == "coil" && piece.color != 0);
                    var turn = board.UseBooster(BoosterKind.Hammer, target.x, target.y, tools);
                    Require(turn.accepted, "Level 155 Coil or Volt could not receive a Hammer impact");
                    generated += turn.steps.Sum(s => s.created.Count(p => p.family == "volt"));
                    collected += turn.steps.Sum(s => s.removed.Count(r => r.piece.family == "volt"));
                    if (Vault() == null)
                    {
                        var reveal = turn.steps.Single(s => s.removed.Any(r => r.cause == "safe_open"));
                        Require(reveal.created.Count(p => p.family == "coin") == 10 &&
                            reveal.created.Count(p => p.family == "locker") == 10, "Volt Safe opened with the wrong payload");
                    }
                }
                Require(Vault() == null && generated == 18 && collected == 18, "Level 155 Volt generation and collection must reconcile");
                counter.Show(null, Vector2.zero, false);
                Require(!counter.Visible, "Opened Volt Safe still shows its badge");
            }
            finally { UnityEngine.Object.DestroyImmediate(canvas); }
        }

        static void CheckChapterFourIntroductions(PreLevelAssets assets)
        {
            var levels = assets.gameplay.boards.levels.Select(text => JsonUtility.FromJson<LevelData>(text.text)).ToArray();
            foreach (var (number, family, art) in new[]
            {
                (161, "frosttrellis", "frostGoal"), (181, "blossomreel", "blossomreel"),
                (185, "watchlantern", "watchlantern_2")
            })
            {
                var level = levels[number - 1];
                Require(levels.First(candidate => candidate.obstacles.Any(piece => piece.family == family)).globalLevel == number,
                    "First " + family + " encounter is scheduled on the wrong level");
                var card = ObstacleIntroductionRules.Plan(level, number - 1, false, false).Single();
                var byOccupancy = ObstacleIntroductionRules.Plan(level, levels, number - 1, false, false).Single();
                Require(card.Family == family && card.ArtKey == art && byOccupancy.Family == family && assets.gameplay.Get(art),
                    "Missing first-encounter tutorial or artwork for " + family);
                for (int locale = 0; locale < 5; locale++)
                    Require(!string.IsNullOrWhiteSpace(card.Title(locale)) && !string.IsNullOrWhiteSpace(card.Instruction(locale)),
                        "Missing localized instruction for " + family);
                Require(ObstacleIntroductionRules.Plan(level, number - 1, true, false).Length == 0 &&
                    ObstacleIntroductionRules.Plan(level, number - 1, false, true).Length == 0 &&
                    ObstacleIntroductionRules.Plan(level, number, false, false).Length == 0,
                    "Obstacle cards should not repeat on retry or replay");
            }
            Debug.Log("CHAPTER4_TUTORIALS_OK 15 locale cases and first-visit gates");
        }

        static void CheckChapterFourProgression(PreLevelAssets assets)
        {
            int available = assets.gameplay.boards.levels.Length;
            Require(CampaignFrontier.DisplayLevel(150, 150, available) == 151 && !CampaignFrontier.IsBeyondAvailable(151, 150, available),
                "A completed Chapter 3 save cannot open Level 151");
            int next = ChapterFourEnd + 1;
            Require(CampaignFrontier.DisplayLevel(ChapterFourEnd, ChapterFourEnd, ChapterFourEnd) == next &&
                CampaignFrontier.IsBeyondAvailable(next, ChapterFourEnd, ChapterFourEnd),
                "A catalog ending at Chapter 4 should show the Level 201 frontier");
            Require(CampaignFrontier.DisplayLevel(ChapterFourEnd, ChapterFourEnd, next) == next &&
                !CampaignFrontier.IsBeyondAvailable(next, ChapterFourEnd, next),
                "A completed Chapter 4 save should open Level 201 when the next board is available");

            var save = PlayerProfile.New(new int[4]);
            save.completed = 199;
            save.currentLevel = 200;
            var profile = new ProfileService(new MemoryProfileRepository(save));
            for (int chapter = 1; chapter < 4; chapter++)
            {
                profile.OpenChapterChest(chapter);
                profile.AcknowledgeChapterChest(chapter);
            }
            string attempt = Guid.NewGuid().ToString("N");
            profile.Reserve(attempt, 200, "chapter4-frontier", new int[4], 0, 1);
            profile.CommitStart(attempt);
            var win = profile.Win(attempt);
            var earned = profile.Read();
            Require(win.firstClear && earned.completed == ChapterFourEnd && earned.currentLevel == Math.Min(next, available) &&
                CampaignProgression.HomeChapter(earned.completed) == 5 && ProfileService.NextChapterChest(earned) == 4,
                "Level 200 did not settle into the Chapter 4 reward");
            Require(CelebrationMotion.ShouldPlayFinale(200, win.firstClear, earned.completed) &&
                !CelebrationMotion.ShouldPlayFinale(200, false, earned.completed) && ChapterCelebrationPlayer.Available(4),
                "The first clear should show the Chapter 4 finale once");
            profile.OpenChapterChest(4);
            profile.OpenChapterChest(4);
            Require(ProfileService.NextChapterChest(profile.Read()) == 4, "Paid chest should still await player confirmation");
            profile.AcknowledgeChapterChest(4);
            var paid = profile.Read();
            Require(paid.coins == earned.coins + 1000 && paid.tools.Zip(earned.tools, (a, b) => a - b).All(n => n == 3) &&
                paid.starting.Zip(earned.starting, (a, b) => a - b).All(n => n == 3) && ProfileService.NextChapterChest(paid) == 0,
                "Chapter 4 chest should grant 1,000 coins and three of each booster once");

            var finale = CelebrationAssets.Load().Chapter(4);
            var journey = AssetDatabase.LoadAssetAtPath<JourneyAssets>("Assets/HeartOfTheRain/App/Journey/JourneyAssets.asset");
            var story = new JourneySession(JsonUtility.FromJson<JourneyCatalog>(journey.catalog.text));
            story.SetProgress(199);
            Require(story.Unlocked(4) && !story.Complete(4) && !story.Unlocked(5), "Chapter 5 unlocks before Level 200 is clear");
            story.SetProgress(200);
            Require(story.Complete(4) && story.Open(5) && finale.restoration == assets.home.chapterFourBackground &&
                finale.hook == assets.home.chapterFiveBackground && journey.Find(story.Current.art) == finale.hook,
                "Journey, Home, and the finale must share the Chapter 5 illustration");
            Require(story.Open(4), "Completed Chapter 4 should still open in Journey");
            var chapterFour = story.Current;
            int previousLocale = GameLocale.Current;
            try
            {
                for (int locale = 0; locale < 5; locale++)
                {
                    GameLocale.Select(locale);
                    string title = StoryLocale.Title(4, finale.title);
                    Require(title == StoryLocale.Title(chapterFour) &&
                        CelebrationText.T("Chapter 4 · " + finale.title).EndsWith(" · " + title, StringComparison.Ordinal),
                        "Chapter 4 finale and Journey titles should match the localized chapter heading");
                    foreach (string key in finale.speakers.Concat(finale.captions))
                        Require(!string.IsNullOrEmpty(CelebrationText.T(key)), "Missing finale text for " + key);
                }
            }
            finally { GameLocale.Select(previousLocale); }
            Debug.Log("CHAPTER4_PROGRESSION_OK 150→151 and 200→Home chest→Chapter 5 preview");
        }
    }
}
#endif
