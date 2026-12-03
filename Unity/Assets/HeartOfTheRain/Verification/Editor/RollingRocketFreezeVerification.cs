#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
using Motion = HeartOfTheRain.M46.Motion;

namespace HeartOfTheRain.Verification
{
    public static class RollingRocketFreezeVerification
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly Type Screen = typeof(GameplayScreen);
        static readonly MethodInfo Advance = Screen.GetMethod("AdvancePlayback", Hidden);
        static readonly MethodInfo Next = Screen.GetMethod("Next", Hidden);
        static readonly MethodInfo Resources = Screen.GetMethod("WholeQueueResources", Hidden);
        static readonly MethodInfo LoadTexture = typeof(M46AtlasBank).GetMethod("Texture", Hidden);
        static readonly FieldInfo Clock = Screen.GetField("clock", Hidden);
        static readonly FieldInfo Phase = Screen.GetField("current", Hidden);
        static readonly FieldInfo Queue = Screen.GetField("queue", Hidden);
        static readonly float[] LateFrames = { .104f, .151f, .247f, .400f };

        public static void Run() => Verify(false);
        public static void RunBaseline() => Verify(true);

        static void Verify(bool baseline)
        {
            // Use the refill layout recorded with this exact handset swipe.
            var definition = UnityEngine.Resources.Load<TextAsset>("HOTR_LegacyLevels400/C03_L138");
            Need(definition, "The recorded Level 138 refill layout is missing.");
            var level = JsonUtility.FromJson<LevelData>(definition.text);
            string fixture = Path.Combine(Application.dataPath,
                "../../Verification/Campaign/TurtlePowerStrike/RollingRocketFreeze/Level138BeforeRoll.json");
            var board = BoardModel.FromCheckpoint(level, JsonUtility.FromJson<BoardCheckpoint>(File.ReadAllText(fixture)));
            Need(CampaignReplayRules.Fingerprint(board) == "0eff6944d8bb9d7b", "The copied Level 138 opening differs.");
            var opening = board.Snapshot();
            var turn = board.Swap(5, 7, 6, 7);
            Need(turn.accepted && board.Status == "Playing" && CampaignReplayRules.Fingerprint(board) == "93088a70de83f044",
                "The copied Level 138 swipe must reach the same playable board.");
            Need(turn.steps.Count(step => step.turtleRoll != null) == 2 &&
                turn.steps.Count(step => step.powerPlan?.kind == 4 || step.powerPlan?.kind == 5) == 4,
                "The swipe must cause two Turtle rolls and four independent Rocket activations.");
            var queue = BoardPlayback.Build(turn.steps, level);
            float planned = queue.Sum(step => step.duration);
            Need(Math.Abs(planned - 5.59635f) < .02f, "The fixture's compiled duration differs.");

            var ui = AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
            Need(ui && ui.boards, "The gameplay resource bank is missing.");
            var node = new GameObject("Rolling Rocket Clock Verification");
            node.SetActive(false);
            var game = node.AddComponent<GameplayScreen>();
            try
            {
                using (var bank = new M46AtlasBank(ui.boards))
                {
                    Configure(game, ui.boards, bank, board, opening);
                    var regular = Drive(game, bank, queue, opening, 0, _ => .1f);
                    Need(!game.Busy && regular.settlements == 1, "The screen did not return to a playable board exactly once.");
                    if (baseline)
                        Need(regular.wall > planned + 5, "The original frame guard must reproduce seconds of sustained slow playback.");
                    else
                    {
                        Need(regular.wall <= planned + .6f,
                            $"Repeated ordinary frames slowed the Rocket chain: {regular.wall:F2}s for a {planned:F2}s plan.");
                        const float twelveHours = 43200f;
                        var late = Drive(game, bank, queue, opening, twelveHours, MixedFrame);
                        Need(!game.Busy && late.settlements == 1 && late.stoppedFrames == 0,
                            $"The long-session clock stopped with {late.stoppedFrames} repeated samples.");
                        Need(late.wall <= planned + 1,
                            $"The long-session Rocket chain took {late.wall:F2}s for a {planned:F2}s plan.");
                        Debug.Log($"PASS_ROLLING_ROCKET_LONG_CLOCK origin={twelveHours:F0}s wall={late.wall:F4}s " +
                            $"stoppedFrames={late.stoppedFrames} settled=true");
                    }

                    VerifyFallWitness(game, board.Snapshot());
                    Debug.Log($"PASS_ROLLING_ROCKET_CLOCK baseline={baseline} planned={planned:F4}s wall={regular.wall:F4}s " +
                        $"ratio={regular.wall / planned:F3} lateFall=true settled=true");
                }
            }
            finally
            {
                Set(game, "bank", null);
                UnityEngine.Object.DestroyImmediate(node);
            }
        }

        static float MixedFrame(int index) => index % 7 == 0 ? LateFrames[(index / 7) % LateFrames.Length] : 1f / 15;

        static (float wall, int settlements, int stoppedFrames) Drive(GameplayScreen game, M46AtlasBank bank,
            List<BoardStep> queue, BoardSnapshot opening, float origin, Func<int, float> delta)
        {
            ((List<BoardStep>)Queue.GetValue(game)).AddRange(queue);
            foreach (string path in (IEnumerable<string>)Resources.Invoke(game, null))
                if (!bank.Ready(new[] { path }))
                    LoadTexture.Invoke(bank, new object[] { null, path });
            ((BoardPresentation)Screen.GetField("presentation", Hidden).GetValue(game)).ClearPlayback();
            Clock.SetValue(game, origin);
            Set(game, "started", origin);
            Set(game, "idle", opening);
            Set(game, "playbackDebt", 0f);
            int settlements = 0, stoppedFrames = 0;
            float wall = 0;
            void Settle(string _) => settlements++;
            game.TurnSettled += Settle;
            try
            {
                Next.Invoke(game, null);
                for (int frame = 1; game.Busy && frame <= 160; frame++)
                {
                    float elapsed = delta(frame);
                    float before = game.VerificationPlaybackClock;
                    Advance.Invoke(game, new object[] { elapsed });
                    if (game.Busy && game.VerificationPlaybackClock <= before)
                        stoppedFrames++;
                    wall += elapsed;
                }
            }
            finally { game.TurnSettled -= Settle; }
            return (wall, settlements, stoppedFrames);
        }

        static void Configure(GameplayScreen game, M46Assets assets, M46AtlasBank bank, BoardModel board, BoardSnapshot opening)
        {
            Set(game, "assets", assets);
            Set(game, "bank", bank);
            Set(game, "board", board);
            Set(game, "idle", opening);
            Set(game, "presentation", new BoardPresentation { columns = board.Level.columns, rows = board.Level.rows, TurtleRoll51 = true });
            var feedback = game.gameObject.AddComponent<GameplayFeedback>();
            feedback.soundEnabled = false;
            Set(game, "feedback", feedback);
        }

        static void VerifyFallWitness(GameplayScreen game, BoardSnapshot snapshot)
        {
            var gem = snapshot.pieces.First(piece => piece.family == "gem" && piece.y > 0);
            var fall = new Motion { id = gem.id, fromX = gem.x, toX = gem.x, fromY = gem.y, toY = gem.y - 1,
                delay = .4f, seconds = .14f };
            var gravity = new BoardStep { kind = "gravity", duration = .54f, motion = new List<Motion> { fall } };
            var composite = new BoardStep
            {
                kind = "powerFall",
                duration = 1f,
                before = snapshot,
                after = snapshot,
                motion = new List<Motion> { fall },
                playbackTracks = new List<PlaybackTrack>
                {
                    new PlaybackTrack { step = new BoardStep { kind = "power", powerActivationId = "fall_witness" } },
                    new PlaybackTrack { step = gravity }
                }
            };

            Phase.SetValue(game, composite);
            Clock.SetValue(game, .35f);
            Set(game, "started", 0f);
            Set(game, "playbackDebt", 0f);
            Advance.Invoke(game, new object[] { .33333333f });
            float age = game.VerificationPlaybackAge;
            var view = (BoardPresentation)Screen.GetField("presentation", Hidden).GetValue(game);
            var pose = view.Sample(composite, snapshot, game.VerificationPlaybackClock, 0)
                .First(draw => draw.pieceId == gem.id && draw.bank == "body");
            Need(age > fall.delay && age < fall.delay + fall.seconds && pose.y < fall.fromY && pose.y > fall.toY,
                "A genuine late frame must still show the falling tile between its starting and landing cells.");
        }

        static void Set(GameplayScreen game, string name, object value) => Screen.GetField(name, Hidden).SetValue(game, value);

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
#endif
