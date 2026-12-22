#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string SevenEffectsFlag = "HOTR_CHAPTER7_EFFECTS";

        [InitializeOnLoadMethod]
        static void ResumeChapterSevenEffects()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(SevenEffectsFlag) == "1")
                capture = ChapterSevenEffectScreens();
        }

        public static void CaptureChapterSevenEffects()
        {
            Environment.SetEnvironmentVariable(SevenEffectsFlag, "1");
            capture = ChapterSevenEffectScreens();
            CaptureOpenings();
        }

        static IEnumerator ChapterSevenEffectScreens()
        {
            GameLocale.Select(0);
            Application.runInBackground = true;
            var game = new GameObject("Chapter 7 obstacle effects").AddComponent<GameplayScreen>();
            game.uiAssets = ChapterThreeAssets().gameplay;
            game.initialLevel = 301;
            game.showLevelIntro = false;
            game.HintsEnabled = false;
            game.ReviewInputBlocked = true;
            game.DeferTerminalPresentation = true;
            game.SharedToolInventory = new BoosterInventory { hammer=20 };
            var report = new EffectFrameReport { renderer=nameof(GameplayScreen), width=CaptureWidth, height=CaptureHeight };
            var recorder = new ChapterFourEffectRecorder(game, report)
            {
                FollowAcrossPhaseBoundary = true,
                CountFragments = draws => draws.Count(IsChapterSevenFragment)
            };
            while (!game.InitializationComplete || game.Busy || Screen.width!=CaptureWidth || Screen.height!=CaptureHeight)
                yield return null;
            var bank = (M46AtlasBank)typeof(GameplayScreen).GetField("bank",BindingFlags.Instance | BindingFlags.NonPublic).GetValue(game);
            foreach (var key in new[] {"crownlion_2","crownlion_1","guardianCrown","guardianBrass","diamondcase",
                "diamondkey","roseJewel","caseGlass","rainKeyBow","rainKeyShaft","rainKeyTip"})
            {
                var art = Resources.Load<Sprite>("HOTR_ChapterSeven/" + key);
                Require(art && art.rect.width==art.pixelsPerUnit && art.rect.height==art.pixelsPerUnit &&
                    bank.Get(new DrawSprite {bank="body",key=key})==art && game.uiAssets.Get(key)==art,
                    "The authored sprite must reach both the gameplay board and the preview: " + key);
            }

            var caseLevel = JsonUtility.FromJson<LevelData>(game.uiAssets.boards.levels[304].text);
            BoardCheckpoint beforeOpening = BeforeLastCaseKey(caseLevel, out Cell lastHit);
            foreach (bool reduced in new[] {false,true})
            {
                string suffix = reduced ? "-ReducedMotion" : "";
                game.OpeningRamReducedMotion425 = () => reduced;
                var load = recorder.Load(301);
                while (load.MoveNext()) yield return null;
                var guardian = game.Model.At(3, 5);
                Require(guardian?.family=="crownlion" && guardian.hp==2, "Level 301 needs its center-row Guardian.");
                int id = guardian.id;
                var location = new Vector2(guardian.x, guardian.y);
                var crownAfter = reduced ? Array.Empty<(string, float, Func<List<DrawSprite>, bool>)>() : new[]
                {
                    ("Guardian-Crown-Scattered", .36f, (Func<List<DrawSprite>, bool>)(draws =>
                        draws.Any(d => d.key=="guardianCrown" && d.alpha>.8f && Mathf.Abs(d.x-location.x)>.75f) &&
                        draws.Count(d => IsChapterSevenFragment(d) && Distance(d,location)>.65f) >= 5))
                };
                var hit = recorder.Record(()=>recorder.Tool(BoosterKind.Hammer,guardian),
                    step=>step.damage.Find(d=>d.family=="crownlion" && d.id==id && d.beforeHP==2)?.time,
                    "Guardian-Crown"+suffix, .11f, draws => draws.Any(d=>d.key=="guardianCrown" && d.sx>=.6f) &&
                    draws.Count(IsChapterSevenFragment) >= (reduced ? 4 : 10) &&
                    draws.Any(d=>d.pieceId==id && d.key=="crownlion_1"), crownAfter);
                while (hit.MoveNext()) yield return null;
                var exposed = game.Model.Pieces.Values.Single(p=>p.id==id);
                var releaseOrigin = new Vector2(exposed.x, exposed.y);
                var releaseAfter = reduced ? Array.Empty<(string, float, Func<List<DrawSprite>, bool>)>() : new[]
                {
                    ("Guardian-Release-Scattered", .39f, (Func<List<DrawSprite>, bool>)(draws =>
                        draws.Count(d => IsChapterSevenFragment(d) && Distance(d,releaseOrigin)>.60f) >= 6))
                };
                var release = recorder.Record(()=>recorder.Tool(BoosterKind.Hammer,exposed),
                    step=>step.damage.Find(d=>d.family=="crownlion" && d.id==id && d.afterHP==0)?.time,
                    "Guardian-Release"+suffix, .10f, draws=>draws.Any(d=>d.key=="crownlion_1" && d.uiOverlay) &&
                    Chips(draws,"woodSplinter") >= (reduced ? 3 : 8) && Chips(draws,"blossomPetal") >= 1, releaseAfter);
                while (release.MoveNext()) yield return null;

                game.pendingCheckpoint = beforeOpening;
                var loadCase = recorder.Load(305);
                while (loadCase.MoveNext()) yield return null;
                var target = game.Model.At(lastHit.x,lastHit.y);
                var caseRoot = game.Model.Pieces.Values.Single(p => p.family=="diamondcase" && p.IsAnchor);
                var caseCenter = new Vector2(caseRoot.x + 1, caseRoot.y + 1);
                var waiting = recorder.Still("Case-LastKey"+suffix, draws=>draws.Any(d=>d.key=="diamondcase" && d.sx==3f) &&
                    game.GetComponent<GameplayHUD>().SafeLocks416.Remaining == game.Model.Pieces.Values.First(p=>p.family=="diamondcase").hp);
                while (waiting.MoveNext()) yield return null;
                var caseSamples = new List<(string name, float offset, Func<List<DrawSprite>, bool> validate)>
                {
                    ("Case-Shatter"+suffix, .14f, draws=>draws.Any(d=>d.key=="roseJewel" && d.uiOverlay) &&
                        Chips(draws,"caseGlass") >= (reduced ? 8 : 16) && Chips(draws,"guardianBrass") >= 4 &&
                        draws.All(d=>d.key!="diamondcase"))
                };
                if (!reduced)
                    caseSamples.Add(("Case-Shatter-Scattered", .43f, draws=>
                        draws.Count(d=>IsChapterSevenFragment(d) && Mathf.Max(Mathf.Abs(d.x-caseCenter.x),
                            Mathf.Abs(d.y-caseCenter.y)) > 1.5f) >= 9 && draws.All(d=>d.key!="diamondcase") &&
                        game.Model.Goals["diamondcase"]==0));
                var open = recorder.Record(()=>recorder.Tool(BoosterKind.Hammer,target),
                    step=>step.damage.Find(d=>d.family=="diamondcase" && d.afterHP==0)?.time,
                    "Key-Flight"+suffix, -.15f, draws=>draws.Any(d=>d.order==44 &&
                        (d.key=="rainKeyBow" || d.key=="diamondkey") && d.sx<.98f && d.sx>.26f) &&
                        draws.Any(d=>d.key=="diamondcase"), caseSamples.ToArray());
                while (open.MoveNext()) yield return null;
            }
            report.status = "PASS";
            File.WriteAllText(Path.Combine(ScreenshotFolder,"ChapterSevenEffects.json"),JsonUtility.ToJson(report,true));
            Debug.Log("CHAPTER7_EFFECT_CAPTURE_OK");
        }

        static float Distance(DrawSprite sprite, Vector2 center) => Vector2.Distance(new Vector2(sprite.x, sprite.y), center);

        static bool IsChapterSevenFragment(DrawSprite sprite) => sprite.order >= 46 && sprite.order <= 47 && sprite.alpha > .4f &&
            (sprite.key == "guardianBrass" || sprite.key == "caseGlass" || sprite.key == "woodSplinter" ||
             sprite.key == "brassChip" || sprite.key == "blossomPetal");

        // Build a reachable capture checkpoint with ordinary model actions so the final
        // case opens through its real key event, on the same board the player sees.
        static BoardCheckpoint BeforeLastCaseKey(LevelData level, out Cell lastHit)
        {
            var board = new BoardModel(level);
            var tools = new BoosterInventory { hammer=99 };
            for (int i=0; i<80; i++)
            {
                var before = board.Checkpoint();
                var remaining = before.board.diamondKeyCells;
                var footprint = level.diamondKeys.Where(k=>remaining.Any(c=>c.x==k.x && c.y==k.y))
                    .SelectMany(k=>k.cells?.Length > 0 ? k.cells : new Cell[] {k});
                var target = footprint.FirstOrDefault(c=>!board.CoveredFloor.Contains(board.Key(c.x,c.y)) && board.At(c.x,c.y)!=null);
                Require(target!=null, "Level 305 must have a covered section of a remaining key.");
                var turn = board.UseBooster(BoosterKind.Hammer,target.x,target.y,tools);
                Require(turn.accepted, "Level 305 key setup must accept the Hammer.");
                if (turn.steps.Any(s=>s.damage.Any(d=>d.family=="diamondcase" && d.afterHP==0)))
                {
                    lastHit = target;
                    return before;
                }
            }
            throw new InvalidOperationException("The level 305 case did not open in the effect setup.");
        }
    }
}
#endif
