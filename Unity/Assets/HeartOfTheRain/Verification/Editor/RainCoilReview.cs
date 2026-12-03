#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        static int FillStage(BoardPresentation sampler, BoardStep step, BoardSnapshot idle, int coil, float time)
        {
            return sampler.Sample(step, idle, time, 0)
                .Single(d => d.key == "rainCoilFill" && d.pieceId == coil).atlas;
        }

        static int VoltGoal(BoardSnapshot snapshot) => snapshot.goals.Single(g => g.family == "volt").count;

        public static void VerifyRainCoil()
        {
            var catalog = ChapterThreeAssets().gameplay.boards.levels;
            var level = JsonUtility.FromJson<LevelData>(catalog[100].text);
            var model = new BoardModel(level);
            var coil = model.Pieces.Values.First(p => p.family == "coil" && p.x == 0 && p.y == 1);
            var sampler = new BoardPresentation { columns = level.columns, rows = level.rows };
            Require(FillStage(sampler, null, model.Snapshot(), coil.id, 0) == 0, "Opening reservoir was not empty");
            var stock = new BoosterInventory { hammer = 4 };
            ChapterEmission[] releases = null;
            for (int hitNumber = 1; hitNumber <= 3; hitNumber++)
            {
                var result = model.UseBooster(BoosterKind.Hammer, coil.x, coil.y, stock);
                var step = result.steps.First(s => s.kind == "booster");
                var hit = step.damage.Single(d => d.id == coil.id);
                sampler.Add(step, 0);
                Require(result.accepted && stock.hammer == 4 - hitNumber && model.Moves == level.movesProposal,
                    "Coil Hammer debit was incorrect");
                Require(FillStage(sampler, step, step.before, coil.id, hit.time + .02f) == hitNumber - 1 &&
                    FillStage(sampler, step, step.before, coil.id, hit.time + .07f) == hitNumber,
                    "Impact did not advance one visible fill level");
                Require(VoltGoal(step.before) == 48 && VoltGoal(step.after) == 48, "Charging collected a Volt");
                if (hitNumber < 3)
                {
                    Require(step.emissions == null, "Coil released a Volt before its third hit");
                }
                else
                {
                    releases = step.emissions.Where(e => e.payload == ChapterPayload.Volt).OrderBy(e => e.launch).ToArray();
                    Require(releases.Length == 3 && releases.Select(e => e.targetId).Distinct().Count() == 3 &&
                        releases.All(e => e.sourceId == coil.id && e.contact == hit.time),
                        "Full Coil did not release a three-Volt burst from the struck source");
                    float lastLaunch = releases.Last().launch;
                    Require(FillStage(sampler, step, step.before, coil.id, lastLaunch - .01f) == 3 &&
                        FillStage(sampler, step, step.before, coil.id, lastLaunch + .075f) == 0,
                        "Reservoir drained before the last Volt left");
                    CheckEmissionReceipts(model, result);
                }
                model = BoardModel.FromCheckpoint(level, JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(model.Checkpoint())));
                Require(model.At(coil.x, coil.y)?.id == coil.id &&
                    FillStage(sampler, null, model.Snapshot(), coil.id, 0) == hitNumber % 3,
                    "Restoring the board changed the Coil body or charge");
            }
            var volt = model.Pieces.Values.First(p => p.family == "volt" && releases.Any(e => e.targetId == p.id));
            var collection = model.UseBooster(BoosterKind.Hammer, volt.x, volt.y, stock).steps.First(s => s.kind == "booster");
            Require(VoltGoal(collection.before) - VoltGoal(collection.after) == 1 &&
                collection.collections.Count(c => c.family == "volt") == 1,
                "Removing a Volt did not collect exactly one");

            var lastSupply = new BoardModel(level).Checkpoint();
            lastSupply.board.goals.Single(g => g.family == "volt").count = 2;
            var closing = BoardModel.FromCheckpoint(level, lastSupply);
            var lastTools = new BoosterInventory { hammer = 4 };
            TurnResult last = null;
            for (int i = 0; i < 3; i++)
                last = closing.UseBooster(BoosterKind.Hammer, coil.x, coil.y, lastTools);
            Require(last.steps.First(s => s.kind == "booster").emissions.Count == 2 &&
                closing.Pieces.Values.Where(p => p.family == "coil").All(p => p.color == 0),
                "The last Coil release exceeded the remaining supply or left the sources lit");
            Require(!closing.UseBooster(BoosterKind.Hammer, coil.x, coil.y, lastTools).accepted && lastTools.hammer == 1,
                "An exhausted Coil spent a Hammer");

            string routes = Environment.GetEnvironmentVariable("HOTR_CHAPTER3_PLAYBACK");
            if (!string.IsNullOrEmpty(routes))
            {
                int normalBursts = 0;
                for (int number = 101; number <= 150; number++)
                {
                    var definition = JsonUtility.FromJson<LevelData>(catalog[number - 1].text);
                    var route = JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(Path.Combine(routes, $"Level{number}.json")));
                    var board = new BoardModel(definition, unchecked((uint)route.seed));
                    foreach (var move in route.actions)
                    {
                        Require(CampaignReplayRules.Apply(board, move, out var turn, out string error), $"L{number} {error}");
                        if (number == 101)
                            foreach (var step in turn.steps.Where(s => s.kind == "match" || s.kind == "power"))
                                normalBursts += step.emissions?.Count(e => e.payload == ChapterPayload.Volt) ?? 0;
                        board = BoardModel.FromCheckpoint(definition, board.Checkpoint());
                    }
                    Require(board.Status == "Won", $"L{number} did not clear");
                }
                Require(normalBursts > 0, "Level 101 did not release Volts during ordinary play");
                Debug.Log($"RAIN_COIL_ROUTES 50 wins with matching fingerprints, Level 101 launched {normalBursts} Volts");
            }
            Debug.Log("RAIN_COIL_OK charges, checkpoint restores, timed burst, last supply and collection");
        }

        static IEnumerator CaptureRainCoil()
        {
            var game = new GameObject("Rain Coil presentation review").AddComponent<GameplayScreen>();
            game.uiAssets = ChapterThreeAssets().gameplay;
            game.initialLevel = 101;
            game.showLevelIntro = false;
            game.HintsEnabled = false;
            game.SharedToolInventory = new BoosterInventory { hammer = 9 };
            Application.runInBackground = true;
            while (Screen.width != CaptureWidth || Screen.height != CaptureHeight ||
                !game.Ready || !game.InitializationComplete || game.Busy) yield return null;

            IEnumerator plate = CapturePlate("Opening.png");
            while (plate.MoveNext()) yield return null;
            for (int hit = 1; hit <= 3; hit++)
            {
                game.playbackSpeed = hit == 3 ? 1 : 6;
                float dischargeFrame = -1;
                void Observe(BoardStep step)
                {
                    if (dischargeFrame < 0 && step.emissions != null)
                        dischargeFrame = step.emissions.Where(e => e.payload == ChapterPayload.Volt)
                            .Select(e => e.launch).DefaultIfEmpty(-2).Max() + .03f;
                }
                if (hit == 3) game.StepStarted += Observe;
                game.UseBooster(BoosterKind.Hammer, 0, 1);
                Require(game.SharedToolInventory.hammer == 9 - hit, "Gameplay did not accept the Hammer");
                if (hit == 3)
                {
                    do
                    {
                        yield return null;
                        Require(game.Busy, "No rendered Coil discharge in the Hammer playback");
                    } while (dischargeFrame < 0 || game.VerificationPlaybackAge < dischargeFrame);
                    game.StepStarted -= Observe;
                    game.playbackSpeed = 0;
                    plate = CapturePlate("Discharge.png");
                    while (plate.MoveNext()) yield return null;
                    game.playbackSpeed = 6;
                }
                while (game.Busy) yield return null;
                float settled = game.VerificationPlaybackClock + .72f;
                while (game.VerificationPlaybackClock < settled) yield return null;
                plate = CapturePlate($"Hit{hit}.png");
                while (plate.MoveNext()) yield return null;
            }
            Require(game.Model.Goals["volt"] == 48 && game.Model.Pieces.Values.Count(p => p.family == "volt") == 3,
                "Rendered attempt did not settle with three uncollected Volts");
            Debug.Log("RAIN_COIL_SCREEN_OK level 101 opening, three charge stages and settled Volts");
        }
    }
}
#endif
