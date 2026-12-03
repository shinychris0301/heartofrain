#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace HeartOfTheRain.Verification
{
    public static class ChapterThreeTurtleWorkerVerification
    {
        static readonly int[] Levels = { 108, 114, 126, 133, 138, 146 };
        const float Tolerance = .0002f;

        sealed class Fixture
        {
            public BoardModel model;
            public TurnResult turn;
            public BoardStep roll, power;
            public Cell[] move;
            public int setupMoves;
        }

        public static void Run()
        {
            foreach (int number in Levels)
            {
                var authored = Definition(number);
                var captured = PlaybackPreparationJob79.CaptureGeometry(authored);
                var worker = PlaybackPreparationJob79.CaptureGeometry(captured);
                var turtles = authored.obstacles.Where(cell => cell.family == "millcart").ToArray();
                Need(worker.IsChapterThree && worker.UsesTurtleRoll && worker.id == authored.id &&
                    worker.chapterThreeReferenceVersion == authored.chapterThreeReferenceVersion &&
                    worker.obstacles.Length == turtles.Length &&
                    worker.activeCells.Select(cell => (cell.x, cell.y))
                        .SequenceEqual(authored.activeCells.Select(cell => (cell.x, cell.y))),
                    $"A second capture lost the authored Level {number} Turtle geometry.");
                Need(!ReferenceEquals(worker.obstacles, captured.obstacles) &&
                    !ReferenceEquals(worker.obstacles[0], captured.obstacles[0]) &&
                    !ReferenceEquals(worker.obstacles[0], turtles[0]) &&
                    !ReferenceEquals(worker.activeCells[0], authored.activeCells[0]),
                    $"Level {number} preparation shared mutable authoring data with the worker.");
            }

            var level = Definition(138);
            var fixture = FindSwap(level);
            var raw = fixture.turn.steps.ToArray();
            string unchangedTurn = JsonUtility.ToJson(fixture.turn);
            string unchangedModel = JsonUtility.ToJson(fixture.model.Checkpoint());
            string unchangedLevel = JsonUtility.ToJson(level);
            var ui = AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
            Need(ui && ui.boards, "Production gameplay resource metadata is missing.");
            var resources = new CommandResourcePreparation(ui.boards);
            var foreground = BoardPlayback.Build(raw, level);

            var before = PlaybackPreparationJob79.CaptureGeometry(level);
            before.chapterThreeReferenceVersion = 0;
            before.obstacles = null;
            var oldResult = BuildWorker(raw, before, resources, 138397);
            Need(!SharesPhase(oldResult.Queue, fixture), "The dropped Chapter 3 metadata must reproduce the split roll and power phases.");

            var current = BuildWorker(raw, PlaybackPreparationJob79.CaptureGeometry(level), resources, 138398);
            var expectedResources = resources.Build(foreground);
            Need(Signature(current.Queue) == Signature(foreground) && current.Resources.Count == expectedResources.Count &&
                current.Resources.All.SetEquals(expectedResources.All) &&
                Enumerable.Range(0, expectedResources.Count).All(index =>
                    current.Resources.Phase(index).SetEquals(expectedResources.Phase(index))),
                "The production Level 138 worker differs from foreground timing or resources.");
            Need(SharesPhase(current.Queue, fixture), "The background worker again put the struck power after the complete Turtle roll.");

            var phase = current.Queue.Single(step => SharedTracks(step, fixture));
            var roll = phase.playbackTracks.Single(track => ReferenceEquals(track.step, fixture.roll));
            var power = phase.playbackTracks.Single(track => ReferenceEquals(track.step, fixture.power));
            var contact = fixture.power.turtlePowerTrigger;
            float crossing = BoardPlayback.TrackTime(roll, contact.time);
            float launch = BoardPlayback.TrackTime(power, fixture.power.powerPlan.primary);
            Need(Math.Abs(power.start - crossing) < Tolerance && Math.Abs(launch - crossing - 1f / 30f) < Tolerance,
                "The struck Bomb did not start at the shell contact on the actual worker queue.");
            var view = new BoardPresentation { columns = level.columns, rows = level.rows, TurtleRoll51 = true,
                ReferenceChapterTwo = true };
            view.Add(phase, 0);
            var draws = view.Sample(phase, phase.before, launch + .008f, 0);
            Need(draws.Any(draw => draw.key == "Flash" && draw.bank == "originalPower" && draw.alpha > .1f &&
                Math.Abs(draw.x - contact.x) < .1f && Math.Abs(draw.y - contact.y) < .1f) &&
                draws.Any(draw => draw.pieceId == contact.actorId && draw.key == "turtle_shell"),
                "The resulting Level 138 queue did not show the Bomb and rolling shell together.");
            Need(JsonUtility.ToJson(fixture.turn) == unchangedTurn && JsonUtility.ToJson(fixture.model.Checkpoint()) == unchangedModel &&
                JsonUtility.ToJson(level) == unchangedLevel, "Managed preparation changed the model, source geometry or saved-checkpoint representation.");
            Debug.Log($"PASS_CHAPTER_THREE_TURTLE_WORKER levels={Levels.Length} level=138 setupMoves={fixture.setupMoves} " +
                $"swap=({fixture.move[0].x},{fixture.move[0].y})-({fixture.move[1].x},{fixture.move[1].y}) " +
                $"bomb=({contact.x},{contact.y}) oldSplit=true workerParity=true contact={crossing:F4} launch={launch:F4}");
        }

        static LevelData Definition(int number) => JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(
            Application.dataPath, $"HeartOfTheRain/M47/Data/Levels/C03_L{number:D3}.json")));

        static Fixture FindSwap(LevelData level)
        {
            string replay = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Verification/Campaign/Chapter3/Replays/Level138.json"));
            var route = JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(replay));
            var opening = new BoardModel(level, (uint)route.seed);
            opening.ValidateCampaignOpening();
            for (int setup = 0; setup <= route.actions.Length && opening.Status == "Playing"; setup++)
            {
                var checkpoint = opening.Checkpoint();
                foreach (var move in opening.LegalSwaps())
                {
                    if (opening.At(move[0].x, move[0].y)?.family != "gem" ||
                        opening.At(move[1].x, move[1].y)?.family != "gem") continue;
                    var probe = BoardModel.FromCheckpoint(level, checkpoint);
                    var ordinary = probe.Swap(move[0].x, move[0].y, move[1].x, move[1].y);
                    foreach (var sweep in ordinary.steps.Where(step => step.turtleRoll != null))
                    foreach (var removal in sweep.removed.Where(r => r.cause == "cart"))
                    {
                        var piece = removal.piece;
                        if (opening.At(piece.x, piece.y)?.id != piece.id ||
                            move.Any(cell => cell.x == piece.x && cell.y == piece.y)) continue;
                        var model = BoardModel.FromCheckpoint(level, checkpoint);
                        if (!model.InjectReviewPower(piece.x, piece.y, 21)) continue;
                        var turn = model.Swap(move[0].x, move[0].y, move[1].x, move[1].y);
                        var roll = turn.steps.FirstOrDefault(step => step.turtleRoll != null &&
                            step.turtlePowerContacts.Any(contact => contact.itemId == piece.id && !contact.alreadyQueued));
                        if (roll == null || !PlaybackPreparationJob79.TryCreatePureSwapPrefix(turn.steps, out _)) continue;
                        var power = turn.steps.Single(step => step.powerSourceSnapshot?.id == piece.id);
                        return new Fixture { model = model, turn = turn, roll = roll, power = power, move = move, setupMoves = setup };
                    }
                }
                if (setup == route.actions.Length) break;
                var action = route.actions[setup];
                var next = action.kind == "tap" ? opening.Tap(action.ax, action.ay) :
                    opening.Swap(action.ax, action.ay, action.bx, action.by);
                if (!next.accepted) break;
            }
            throw new InvalidOperationException("No ordinary swap on the authored Level 138 route reached a Turtle-struck Bomb.");
        }

        static PlaybackPreparationJob79.Result BuildWorker(BoardStep[] raw, LevelData geometry,
            CommandResourcePreparation resources, int generation)
        {
            Need(PlaybackPreparationJob79.TryCreatePureSwapPrefix(raw, out var head),
                "The component must qualify for the same background branch as a player swap.");
            using (var job = new PlaybackPreparationJob79(raw, geometry, head, resources, false, generation))
            {
                job.Start();
                var timer = Stopwatch.StartNew();
                while (!job.IsCompleted && timer.Elapsed.TotalSeconds < 20) Thread.Sleep(1);
                Need(job.TryTake(out var completed, out var error) && completed != null && error == null,
                    "Production background preparation failed: " + error);
                Need(ReferenceEquals(completed.Queue[0], head) && completed.Timing.WorkerThreadId != completed.Timing.CallerThreadId,
                    "The background job failed to preserve the published prefix or run on a worker.");
                return completed;
            }
        }

        static bool SharesPhase(IEnumerable<BoardStep> steps, Fixture fixture) => steps.Any(step => SharedTracks(step, fixture));

        static bool SharedTracks(BoardStep step, Fixture fixture) =>
            step.playbackTracks != null && step.playbackTracks.Any(track => ReferenceEquals(track.step, fixture.roll)) &&
            step.playbackTracks.Any(track => ReferenceEquals(track.step, fixture.power));

        static string Signature(IEnumerable<BoardStep> queue)
        {
            var text = new StringBuilder();
            void Add(BoardStep step)
            {
                text.AppendLine(JsonUtility.ToJson(step));
                if (step.playbackTracks == null) return;
                foreach (var track in step.playbackTracks)
                {
                    foreach (float time in new[] { track.start, track.leadIn, track.holdAt, track.holdFor, track.windup })
                        text.Append(time.ToString("R", CultureInfo.InvariantCulture)).Append(',');
                    Add(track.Shown);
                }
            }
            foreach (var step in queue) Add(step);
            return text.ToString();
        }

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
#endif
