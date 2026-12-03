#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class LateChapterTurtleVerification
    {
        // Coordinates read from the opening ledgers, converted to the model's bottom-left origin.
        static readonly (int level, Cell[] cells)[] Openings =
        {
            (76, new[] { new Cell(1, 10), new Cell(7, 10) }),
            (78, new[] { new Cell(5, 10), new Cell(6, 9), new Cell(7, 8) }),
            (88, new[] { new Cell(0, 10) }),
            (90, new[] { new Cell(5, 10) }),
            (94, new[] { new Cell(2, 10), new Cell(3, 10) }),
            (98, new[] { new Cell(0, 10) })
        };

        static IEnumerable<(string kind, int actor, float duration, float start, float lead, float holdAt, float holdFor)>
            TrackTimes(BoardStep step, float start = 0, float lead = 0, float holdAt = 0, float holdFor = 0)
        {
            yield return (step.kind, step.turtleRoll?.actorId ?? 0, step.duration, start, lead, holdAt, holdFor);
            if (step.playbackTracks == null) yield break;
            foreach (var track in step.playbackTracks)
                foreach (var timing in TrackTimes(track.step, track.start, track.leadIn, track.holdAt, track.holdFor))
                    yield return timing;
        }

        public static int RunChecks()
        {
            int checks = 0;
            foreach (var opening in Openings)
            {
                void Require(bool condition, string message)
                {
                    if (!condition) throw new InvalidOperationException($"Level {opening.level} Turtle: {message}");
                    checks++;
                }
                string filename = $"C02_L{opening.level:D3}.json";
                string json = File.ReadAllText(Path.Combine(Application.dataPath, "HeartOfTheRain/M47/Data/Levels", filename));
                var level = JsonUtility.FromJson<LevelData>(json);
                var model = new BoardModel(level);
                model.ValidateCampaignOpening();
                Require(level.UsesTurtleRoll && model.Goals["millcart"] == opening.cells.Length,
                    "The opening must enable rolling for the authored goal count.");
                var geometry = PlaybackPreparationJob79.CaptureGeometry(level);
                Require(geometry.UsesTurtleRoll && geometry.id == level.id && geometry.chapterTwoReferenceVersion == 1,
                    "The detached animation compiler lost the authored Turtle rule.");
                var legacy = JsonUtility.FromJson<LevelData>(json);
                legacy.turtleRollVersion = 0;
                var legacyBoard = new BoardModel(legacy);
                Require(JsonUtility.ToJson(legacyBoard.Snapshot()) == JsonUtility.ToJson(model.Snapshot()),
                    "Enabling Turtle contacts changed the opening positions or goals.");

                foreach (var cell in opening.cells)
                {
                    var board = BoardModel.FromCheckpoint(level, model.Checkpoint());
                    var actor = board.At(cell.x, cell.y);
                    Require(actor?.family == "millcart" && !actor.Swappable && actor.FallsIn(level),
                        $"Expected a falling Turtle at ({cell.x}, {cell.y}).");
                    var stock = new BoosterInventory { hammer = 1 };
                    var turn = board.UseBooster(BoosterKind.Hammer, cell.x, cell.y, stock);
                    var rolls = turn.steps.Where(step => step.turtleRoll != null).ToArray();
                    Require(turn.accepted && stock.hammer == 0 && board.Moves == level.movesProposal &&
                        rolls.Any(step => step.turtleRoll.actorId == actor.id && step.turtleRoll.sourceKind == "booster"),
                        "A direct tool contact must trigger a shell roll and spend one tool.");
                    Require(rolls.All(step => step.before.goals.Single(goal => goal.family == "millcart").count ==
                        step.after.goals.Single(goal => goal.family == "millcart").count),
                        "Rolls must keep the animal goal pending until delivery.");
                    Require(rolls.All(step => step.motion.Any(motion => motion.id == step.turtleRoll.actorId &&
                        motion.fromY == step.turtleRoll.row && motion.toY == step.turtleRoll.row)),
                        "Each shell needs motion along its actual row.");
                    var main = BoardPlayback.Build(turn.steps, level).SelectMany(step => TrackTimes(step)).ToArray();
                    var detached = BoardPlayback.BuildDetached(turn.steps, geometry, false).SelectMany(step => TrackTimes(step));
                    Require(main.SequenceEqual(detached) && main.Count(track => track.actor != 0) == rolls.Length,
                        "Main and detached playback must retain every roll at the same times.");
                    var restored = BoardModel.FromCheckpoint(level, board.Checkpoint());
                    Require(JsonUtility.ToJson(restored.Checkpoint()) == JsonUtility.ToJson(board.Checkpoint()) &&
                        restored.Goals["millcart"] == restored.Pieces.Values.Count(piece => piece.family == "millcart"),
                        "Settled animal identities, remaining goals and RNG must survive checkpoint recovery.");
                }
                var contact = opening.cells[0];
                var oldTurn = legacyBoard.UseBooster(BoosterKind.Hammer, contact.x, contact.y, new BoosterInventory { hammer = 1 });
                Require(oldTurn.steps.All(step => step.turtleRoll == null), "Saved unflagged definitions must keep their original contact rules.");
            }
            Debug.Log($"Late Chapter 2 Turtle model and playback passed {checks} checks across {Openings.Length} authored boards.");
            return checks;
        }
    }
}
#endif
