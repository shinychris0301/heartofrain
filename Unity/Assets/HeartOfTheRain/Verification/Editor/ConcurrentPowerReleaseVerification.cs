#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const float ReleaseTolerance = .002f;
        const int ConcurrentPowerSlot = 73;
        const string ConcurrentCaptureEnvironment = "HOTR_CONCURRENT_POWER_CAPTURE";
        static readonly int[] PowerFixtureColors = { 1, 2, 4, 5 };
        static readonly (int x, int y, int power)[] BombSiblings = { (2,4,5), (6,4,21), (4,2,7), (4,6,11), (6,6,16) };

        static BoardModel ReleaseBoard(int source, params (int x, int y, int power)[] children)
        {
            var level = MixedPowerSwapFixtures.Match(4);
            level.globalLevel = ConcurrentPowerSlot;
            level.id = "verification-concurrent-power-release";
            level.tilePaletteVersion = 1;
            level.activeColors = PowerFixtureColors;
            foreach (var tile in level.initialTiles)
                tile.color = PowerFixtureColors[(tile.x + 2 * tile.y) % PowerFixtureColors.Length];
            var model = new BoardModel(level);
            Require(model.InjectReviewPower(4,4,source), "Cannot place the parent power");
            foreach (var child in children)
                Require(model.InjectReviewPower(child.x,child.y,child.power), "Cannot place a child power");
            return model;
        }

        static ReviewFx ReleaseEffect(PlaybackTrack track)
        {
            var plan = track.step.powerPlan;
            string clip;
            switch (plan.kind)
            {
                case 4: case 5: clip = "Ignition"; break;
                case 7: clip = "OR_Channel"; break;
                case 11: clip = "RS_Lift"; break;
                case 16: clip = "GS_Lift"; break;
                case 21: clip = "Flash"; break;
                default: throw new InvalidOperationException("Unknown chained power " + plan.kind);
            }
            return plan.effects.First(effect => effect.clip == clip);
        }

        static PlaybackTrack PowerTrack(BoardStep phase, int x, int y) => phase.playbackTracks.Single(track =>
            track.step.powerPlan?.originX == x && track.step.powerPlan.originY == y);

        static float ReleaseTime(PlaybackTrack track) => BoardPlayback.TrackTime(track, ReleaseEffect(track).start);

        static bool ShowsRelease(IEnumerable<DrawSprite> draws, PlaybackTrack track, float age)
        {
            var effect = ReleaseEffect(track);
            float effectAge = BoardPlayback.TrackAge(track,age) - effect.start;
            if (effectAge < 0 || effectAge >= effect.duration) return false;
            var pose = track.step.powerPlan.EffectTransform(effect,effectAge);
            return draws.Any(draw => draw.bank == "originalPower" && draw.key == effect.clip &&
                draw.atlas == effect.atlas && draw.alpha > .1f && Math.Abs(draw.age-effectAge) < .001f &&
                Math.Abs(draw.x-pose.x) < .001f && Math.Abs(draw.y-pose.y) < .001f);
        }

        static BoardStep CompileReleaseTurn(BoardModel board)
        {
            var turn = board.Tap(4,4);
            Require(turn.accepted && board.Turn == 1 && board.Moves == board.Level.movesProposal-1,
                "Chained sibling fixture must settle one move");
            string immutable = JsonUtility.ToJson(turn);
            var phase = BoardPlayback.Build(turn.steps,board.Level).Single(step =>
                step.playbackTracks?.Any(track => track.step.powerPlan?.originX == 4 &&
                    track.step.powerPlan.originY == 4 && track.step.triggerOriginId == 0) == true);
            Require(JsonUtility.ToJson(turn) == immutable, "Playback changed raw model contacts");
            return phase;
        }

        static void CheckSiblingReleases(string label, BoardStep phase, params (int x, int y, int power)[] siblings)
        {
            var parent = PowerTrack(phase,4,4);
            var children = siblings.Select(s => PowerTrack(phase,s.x,s.y)).ToArray();
            int parentId = parent.step.removed.Single(r => r.cause == "source").piece.id;
            float hit = parent.step.powerPlan.TileAt(siblings[0].x,siblings[0].y).hit;
            Require(children.All(child => child.step.triggerOriginId == parentId &&
                Math.Abs(child.step.triggerTime - parent.step.triggerTime - hit) < ReleaseTolerance),
                label + ": children must all be reached at the same instant by one real parent wave");
            float contact = BoardPlayback.TrackTime(parent,hit);
            var releases = children.Select(ReleaseTime).ToArray();
            Debug.Log(label + " first releases after contact " + string.Join(", ", children.Zip(releases,
                (child, release) => $"{child.step.powerPlan.kind}={1000*(release-contact):F1}ms")));
            Require(releases.Min() >= contact-ReleaseTolerance && releases.Max()-releases.Min() < ReleaseTolerance,
                label + ": mixed siblings must visibly release together after their shared contact");

            var view = new BoardPresentation();
            view.Add(phase,0);
            float sample = releases.Max()+.009f;
            var draws = view.Sample(phase,phase.before,sample,0);
            Require(children.All(child => ShowsRelease(draws,child,sample)),
                label + ": the production sampler did not render all sibling release effects together");
            foreach (var child in children)
            {
                var effect = ReleaseEffect(child);
                float release = ReleaseTime(child);
                Require(child.step.obstacleContacts.Where(contactEvent => contactEvent.time >= effect.start).All(contactEvent =>
                    Math.Abs(BoardPlayback.TrackTime(child,contactEvent.time)-release - (contactEvent.time-effect.start)) < ReleaseTolerance),
                    label + ": a projectile or hit changed its authored timing after release");
            }
        }

        public static void VerifyConcurrentPowerReleases()
        {
            var failures = new List<string>();
            void Exercise(string name,int parent,params (int x,int y,int power)[] siblings)
            {
                try { CheckSiblingReleases(name,CompileReleaseTurn(ReleaseBoard(parent,siblings)),siblings); }
                catch (Exception error) { failures.Add(error.ToString()); }
            }
            Exercise("Bomb wave",21,BombSiblings);
            Exercise("Rocket wave",4,(2,4,21),(6,4,16));

            var solo = CompileReleaseTurn(ReleaseBoard(21,(2,4,5)));
            var rocket = PowerTrack(solo,2,4);
            Require(Math.Abs(ReleaseTime(rocket)-BoardPlayback.TrackTime(PowerTrack(solo,4,4),1.05f)-.28f) < ReleaseTolerance,
                "A single Rocket child must retain its authored ignition delay");

            var staggered = CompileReleaseTurn(ReleaseBoard(4,(3,4,21),(7,4,21)));
            Require(Math.Abs(ReleaseTime(PowerTrack(staggered,7,4))-ReleaseTime(PowerTrack(staggered,3,4))-2f/14) < ReleaseTolerance,
                "Two different parent contact times must retain their stagger");

            Require(failures.Count == 0,string.Join("\n",failures));
            Debug.Log("PASS_CONCURRENT_POWER_RELEASE_MODEL siblings=7 controls=2");
        }

        [InitializeOnLoadMethod]
        static void ResumeConcurrentPowerCapture()
        {
            if (SessionState.GetBool(CaptureKey,false) && Environment.GetEnvironmentVariable(ConcurrentCaptureEnvironment) == "1")
                capture = ConcurrentPowerScreen();
        }

        public static void CaptureConcurrentPowerReleases()
        {
            Require(Environment.GetEnvironmentVariable(ConcurrentCaptureEnvironment) == "1",
                "Enable the concurrent power capture before entering Play Mode");
            capture = ConcurrentPowerScreen();
            CaptureOpenings();
        }

        static IEnumerator ConcurrentPowerScreen()
        {
            Application.runInBackground = true;
            var board = ReleaseBoard(21,BombSiblings);
            var checkpoint = board.Checkpoint();
            string before = CampaignReplayRules.Fingerprint(board);
            CompileReleaseTurn(board);
            string after = CampaignReplayRules.Fingerprint(board);

            var assets = UnityEngine.Object.Instantiate(ChapterThreeAssets().gameplay);
            assets.boards = UnityEngine.Object.Instantiate(assets.boards);
            assets.boards.levels[ConcurrentPowerSlot-1] = new TextAsset(JsonUtility.ToJson(board.Level));
            var game = new GameObject("Concurrent power release fixture").AddComponent<GameplayScreen>();
            game.uiAssets = assets;
            game.initialLevel = ConcurrentPowerSlot;
            game.pendingCheckpoint = checkpoint;
            game.showLevelIntro = false;
            game.HintsEnabled = false;
            game.ReviewInputBlocked = true;
            game.DeferTerminalPresentation = true;
            while (!game.InitializationComplete || game.Busy || Screen.width != CaptureWidth || Screen.height != CaptureHeight)
                yield return null;

            var sampled = ArtField<BoardPresentation>(game,"presentation");
            var draws = (IEnumerable<DrawSprite>)typeof(BoardPresentation).GetField("drawBuffer",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(sampled);
            var firstSeen = new int[BombSiblings.Length];
            PlaybackTrack[] siblings = null;
            void Observe(BoardStep step)
            {
                if (siblings == null && step.playbackTracks?.Any(t => t.step.powerPlan?.kind == 21 &&
                    t.step.powerPlan.originX == 4 && t.step.powerPlan.originY == 4) == true)
                    siblings = BombSiblings.Select(child => PowerTrack(step,child.x,child.y)).ToArray();
            }
            game.StepStarted += Observe;
            try
            {
                var input = new ReplayMove { kind="tap",ax=4,ay=4,before=before,after=after };
                Require(game.ReviewReplayMove(input,out string error),error);
                bool captured = false;
                do
                {
                    yield return null;
                    if (captured || siblings == null) continue;
                    float age = game.VerificationPlaybackAge;
                    for (int i=0; i<siblings.Length; i++)
                        if (firstSeen[i] == 0 && ShowsRelease(draws,siblings[i],age)) firstSeen[i] = Time.frameCount;
                    if (!siblings.All(child => ShowsRelease(draws,child,age))) continue;
                    game.playbackSpeed = 0;
                    var shot = CapturePlate("ConcurrentPowerRelease.png");
                    while (shot.MoveNext()) yield return null;
                    game.playbackSpeed = 1;
                    captured = true;
                } while (game.Busy);
                Require(captured && firstSeen.All(frame => frame > 0) && firstSeen.Max()-firstSeen.Min() <= 1,
                    "Simultaneous sibling launches must be visible together to within one live frame. Frames: " + string.Join(", ",firstSeen));
                Require(CampaignReplayRules.Fingerprint(game.Model) == after,"GameplayScreen resolved a different turn");
                Debug.Log($"PASS_CONCURRENT_POWER_RELEASE_SCREEN siblings={siblings.Length} frameSpread={firstSeen.Max()-firstSeen.Min()}");
            }
            finally { game.StepStarted -= Observe; }
        }
    }
}
#endif
