#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string GeneratorReviewFlag = "HOTR_CHAPTER8_GENERATORS";

        [InitializeOnLoadMethod]
        static void ResumeGeneratorReview()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(GeneratorReviewFlag) == "1")
                capture = GeneratorScreens();
        }

        public static void CaptureChapterEightGenerators()
        {
            Environment.SetEnvironmentVariable(GeneratorReviewFlag, "1");
            capture = GeneratorScreens();
            CaptureOpenings();
        }

        static IEnumerator GeneratorScreens()
        {
            GameLocale.Select(0);
            Application.runInBackground = true;
            var game = new GameObject("Chapter 8 generator review").AddComponent<GameplayScreen>();
            game.uiAssets = ChapterThreeAssets().gameplay;
            game.initialLevel = 364;
            game.showLevelIntro = false;
            game.HintsEnabled = false;
            game.ReviewInputBlocked = true;
            game.DeferTerminalPresentation = true;
            game.SharedToolInventory = new BoosterInventory { hammer = 32 };
            var report = new EffectFrameReport { renderer = nameof(GameplayScreen), width = CaptureWidth, height = CaptureHeight };
            var recorder = new ChapterFourEffectRecorder(game, report);
            while (!game.InitializationComplete || game.Busy || Screen.width != CaptureWidth || Screen.height != CaptureHeight)
                yield return null;

            foreach (bool reduced in new[] { false, true })
            {
                game.OpeningRamReducedMotion425 = () => reduced;
                string suffix = reduced ? "-ReducedMotion" : "";
                var load = recorder.Load(364);
                while (load.MoveNext()) yield return null;
                var reel = game.Model.Pieces.Values.First(p => p.family == "blossomreel" && p.IsAnchor && p.hp == 3);
                recorder.Tool(BoosterKind.Hammer, reel);
                while (game.Busy) yield return null;
                Require(game.Model.At(reel.x, reel.y)?.hp == 2, "The reel must wind once before release.");
                PetalChange first = null;
                var planting = recorder.Record(() => recorder.Tool(BoosterKind.Hammer, reel), step =>
                {
                    first = step.petalChanges?.Find(c => c.sourceId == reel.id && c.swept && c.placed);
                    return first?.time;
                }, "Reel364-Sweep" + suffix, -.012f, draws =>
                    draws.Any(d => d.pieceId == reel.id && d.key == "blossomreelTip" && d.order == 49) &&
                    draws.Any(d => (d.key == "woodSplinter" || d.key == "brassChip") && d.order == 46 && d.alpha > .6f) &&
                    draws.Any(d => d.pieceId == reel.id && d.key == "blossomPetal" && d.order == 13 && d.alpha > .7f) &&
                    draws.All(d => d.key != "petalBed" || d.x != first.x || d.y != first.y),
                    ("Reel364-Planting" + suffix, .11f, draws =>
                        draws.Any(d => d.key == "petalBed" && d.x == first.x && d.y == first.y) &&
                        draws.Any(d => d.key == "blossomPetal" && d.pieceId == reel.id && d.order == 13 && d.alpha > .5f) &&
                        draws.Any(d => d.key == "blossomLeaf" && d.pieceId == reel.id && d.order == 13) == !reduced));
                while (planting.MoveNext()) yield return null;

                load = recorder.Load(387);
                while (load.MoveNext()) yield return null;
                var coil = game.Model.Pieces.Values.First(p => p.family == "coil" && p.hp == 3 && p.color != 0);
                for (int i = 0; i < 2; i++)
                {
                    recorder.Tool(BoosterKind.Hammer, coil);
                    while (game.Busy) yield return null;
                }
                Require(game.Model.At(coil.x, coil.y)?.hp == 1, "The charged coil must be one contact from release.");
                // Find exact launch/arrival offsets for this playable board before sampling the same input live.
                var probe = BoardModel.FromCheckpoint(game.Model.Level, game.Model.Checkpoint());
                var trial = probe.UseBooster(BoosterKind.Hammer, coil.x, coil.y, new BoosterInventory { hammer = 1 });
                var stepWithVolts = trial.steps.First(s => s.emissions?.Any(e => e.sourceId == coil.id) == true);
                var volt = stepWithVolts.emissions.First(e => e.sourceId == coil.id && e.payload == ChapterPayload.Volt);
                int outgoing = stepWithVolts.removed.Single(r => r.cause == "volt_generation" &&
                    r.piece.x == volt.x && r.piece.y == volt.y).piece.id;
                float flight = volt.arrival - volt.launch;
                bool InFlight(DrawSprite d) => d.key == "volt" && d.pieceId == volt.targetId && d.order == 49;
                bool Resident(DrawSprite d) => d.key == "volt" && d.pieceId == volt.targetId && d.order == 10;
                var release = recorder.Record(() => recorder.Tool(BoosterKind.Hammer, coil),
                    s => s.emissions?.Find(e => e.targetId == volt.targetId && e.payload == ChapterPayload.Volt)?.arrival,
                    "Coil387-Primed" + suffix, -flight - .038f, draws => draws.Any(d => InFlight(d) &&
                        Mathf.Abs(d.x - coil.x) < .02f && d.y > coil.y && d.sx < .75f && d.alpha > .55f) &&
                        !draws.Any(Resident),
                    ("Coil387-InFlight" + suffix, -flight * .43f, draws => draws.Any(d => InFlight(d) && d.sx > (reduced ? .92f : 1.2f))
                        && !draws.Any(Resident)),
                    ("Coil387-Conversion" + suffix, -.037f, draws => draws.Any(InFlight) &&
                        draws.Any(d => d.pieceId == outgoing && d.order == 10 && d.alpha < .65f) && !draws.Any(Resident)),
                    ("Coil387-Landed" + suffix, .030f, draws => draws.Any(d => Resident(d) &&
                        Mathf.Abs(d.x - volt.x) < .01f && Mathf.Abs(d.y - volt.y) < .01f) &&
                        !draws.Any(InFlight) && draws.All(d => d.pieceId != outgoing || d.order != 10)));
                while (release.MoveNext()) yield return null;
            }
            report.status = "PASS";
            File.WriteAllText(Path.Combine(ScreenshotFolder, "ChapterEightGenerators.json"), JsonUtility.ToJson(report, true));
            Debug.Log("CHAPTER8_GENERATOR_CAPTURE_OK");
        }
    }
}
#endif
