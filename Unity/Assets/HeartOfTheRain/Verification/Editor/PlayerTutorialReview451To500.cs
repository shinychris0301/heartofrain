#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Localization;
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
        const string TenTutorialFlag = "HOTR_CHAPTER10_PLAYER_TUTORIALS";

        [InitializeOnLoadMethod]
        static void ResumeTenTutorials()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(TenTutorialFlag)=="1")
                capture = PlayerTutorialScreens(10);
        }

        public static void CaptureTenTutorials()
        {
            Environment.SetEnvironmentVariable(TenTutorialFlag, "1");
            capture = PlayerTutorialScreens(10);
            CaptureOpenings();
        }

        static void CheckRewardStarterTicket(BoardModel board,int[] selected)
        {
            Require(board.Pieces.Values.Count(p=>p.family=="power")==34 &&
                board.Goals[BoardModel.RewardCoin]==0, "Level 500 starter replaced a scripted piece");
            var resumed = BoardModel.FromCheckpoint(board.Level,board.Checkpoint());
            var first = resumed.Tap(2,4);
            var delivered = first.steps.Where(s=>s.kind=="startingPowers").SelectMany(s=>s.created).ToArray();
            Require(first.accepted && resumed.Moves==17 && delivered.All(p=>p.x>=3 && p.x<=5) &&
                delivered.Select(p=>p.power).SequenceEqual(selected), "Level 500 deferred starters lost or duplicated");
            Require(!resumed.TryPlaceStartingPowers(selected,out _), "Level 500 received a second starter grant");
        }

        static void CheckHenArt(GameplayScreen game, Image art)
        {
            var images = art.GetComponentsInChildren<Image>();
            foreach (string key in new[]{"hen","goldenegg"})
            {
                var image = images.Single(i=>i.name==key);
                Require(image.sprite && image.sprite==game.uiAssets.Get(key) && !image.raycastTarget &&
                    image.rectTransform.rect.width>=80 && image.rectTransform.rect.height>=80,
                    $"Level 451 {key} missing, cropped or blocking input");
            }
        }

        static IEnumerator CheckVacantHammer(GameplayScreen game, Text helper)
        {
            string before = JsonUtility.ToJson(game.Model.Checkpoint());
            var empty = game.Model.Pieces.Values.First(p=>p.family=="coop" && !p.occupied);
            var at = BoardPoint(game,new Cell(empty.x,empty.y));
            game.HintsEnabled=true;
            bool IdleHintActive() => LessonField<SpriteRenderer[]>(game,"hintSprites").Any(s=>s && s.enabled);
            float start=Time.realtimeSinceStartup;
            while (!IdleHintActive() && Time.realtimeSinceStartup-start<16) yield return null;
            var hint=LessonField<Cell[]>(game,"hintCells");
            Require(IdleHintActive() && hint?.Length==2 && game.Model.LegalSwaps().Any(pair=>
                pair[0].x==hint[0].x && pair[0].y==hint[0].y && pair[1].x==hint[1].x && pair[1].y==hint[1].y),
                "Missing or illegal idle suggestion on 451");
            foreach (int locale in Enumerable.Range(0,GameLocale.Codes.Length))
            {
                GameLocale.Select(locale);
                game.SelectBooster((int)BoosterKind.Hammer);
                yield return null;
                Require(!IdleHintActive(), "Idle hint intrudes on tool targeting");
                game.VerificationPlayerGesture(at,at);
                yield return null;
                Require(game.CanAct && helper.text==GameLocale.T("No affected pieces") &&
                    (locale==0 || helper.text!="No affected pieces") && game.SharedToolInventory.hammer==1 &&
                    before==JsonUtility.ToJson(game.Model.Checkpoint()), "Vacant coop rejection or locale issue");
            }
            game.HintsEnabled=false;
            Debug.Log("CHAPTER10_VACANT_OK locales=5 validIdleHint=1 debits=0");
        }

        // Match the four recorded targets using legal route prefixes. The two
        // line tools map by direction, since the local art and names differ.
        static void CheckChapterTenToolExamples(LevelData[] levels)
        {
            string routes=Environment.GetEnvironmentVariable("HOTR_CHAPTER10_TUTORIAL_ROUTES");
            foreach (var item in new[] {
                (n:453, tool:BoosterKind.Axe,    x:0, y:4),
                (n:455, tool:BoosterKind.Hammer, x:8, y:2),
                (n:460, tool:BoosterKind.Ram,    x:7, y:4),
                (n:464, tool:BoosterKind.Atlas,  x:0, y:0)})
            {
                int n=item.n;
                var level=levels[n-1];
                bool tested=false;
                foreach (var seed in new[]{level.tileSeed}.Concat(level.retryOpeningSeeds))
                {
                    if (tested) break;
                    string suffix=seed==level.tileSeed ? "" : "-"+seed;
                    var route=JsonUtility.FromJson<CampaignReplay>(
                        File.ReadAllText(Path.Combine(routes,$"Level{n}{suffix}.json")));
                    var board=new BoardModel(level,(uint)seed);
                    foreach (var action in route.actions)
                    {
                        if (n==453 && board.At(0,8)?.occupied==true ||
                            n==455 && board.At(8,2)?.family=="syrupbottle" &&
                                (board.Snapshot().blueprintPins?.Length??0)==0 ||
                            n==460 && board.At(7,4)?.occupied==true || n==464)
                        {
                            int turn=board.Turn, moves=board.Moves;
                            // The recording hits the bottle on its final layer. If the solved
                            // route reaches it earlier, spend separate setup hits on that bottle.
                            int setup=0;
                            while (n==455 && board.At(8,2)?.hp>1 && setup<2)
                            {
                                Require(board.UseBooster(BoosterKind.Hammer,8,2,new BoosterInventory()).accepted,
                                    "455 cannot expose the last bottle layer");
                                setup++;
                            }
                            var inventory=new BoosterInventory();
                            var coils=board.Pieces.Values.Where(p=>p.family=="coil").Select(p=>p.Copy()).ToArray();
                            var result=board.UseBooster(item.tool,item.x,item.y,inventory);
                            Require(result.accepted && inventory.Count(item.tool)==2 && board.Moves==moves &&
                                board.Turn==turn, $"L{n} tool spent the wrong stock or a move");
                            var step=result.steps.First(s=>s.kind=="booster");
                            if (n==453 || n==460)
                            {
                                int eggs=step.collections.Count(c=>c.family=="goldenegg");
                                Require(eggs==(n==453?4:3) && step.booster.contacts.All(c=>n==453 ? c.x==0 : c.y==4),
                                    $"L{n} wrong sweep direction or number of direct hen contacts, got {eggs}");
                            }
                            if (n==455)
                                Require(step.damage.Any(d=>d.family=="syrupbottle" && d.beforeHP==1 && d.afterHP==0) &&
                                    step.collections.Any(c=>c.family=="syrupbottle" && c.x==8 && c.y==2) &&
                                    (step.after.coveredFloorCells?.Length??0)>(step.before.coveredFloorCells?.Length??0),
                                    "455 Hammer missed bottle or coverage");
                            if (n==464)
                                Require(coils.Length>0 && coils.All(p=>board.At(p.x,p.y)?.id==p.id) && step.motion.Count>0,
                                    "464 Atlas moved a Coil or failed to shuffle");
                            Debug.Log($"CHAPTER10_EXAMPLE_OK level={n} tool={item.tool} seed={seed} turn={turn} moves={moves} setup={setup} debit=1");
                            tested=true;
                            break;
                        }
                        Require(CampaignReplayRules.Apply(board,action,out _,out string error),$"L{n} {error}");
                    }
                }
                Require(tested, $"L{n} no suitable recorded tool target in the three routes");
            }
        }
    }
}
#endif
