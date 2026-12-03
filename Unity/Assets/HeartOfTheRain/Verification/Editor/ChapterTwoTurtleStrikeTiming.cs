#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEngine;
using ItemCase = HeartOfTheRain.Verification.ChapterTwoTurtlePowerItems51Verification.ItemCase;
using ItemContact = HeartOfTheRain.Verification.ChapterTwoTurtlePowerItems51Verification.Expectation;

namespace HeartOfTheRain.Verification
{
    public static class ChapterTwoTurtleStrikeTiming
    {
        const float ClockTolerance = .0002f;
        const float PromptLaunch = .060f;

        [Serializable]
        sealed class Fixtures
        {
            public int version, level;
            public ItemCase[] cases;
        }

        sealed class Results
        {
            public int strikes, queued, deferredPayloads, multiple, downstreamHits;
            public bool verifyHandoffs;
            public int handoffs, crossingsBeforePriorHit, releasesAfterCrossing;
            public readonly List<string> handoffGaps = new List<string>();
            public readonly HashSet<int> visibleKinds = new HashSet<int>();
            public int visibleLaunches;
            public float longestUnobstructedLaunch;
        }

        public static void Run() => Run(false);

        public static void RunHandoffs() => Run(true);

        static Fixtures LoadFixtures()
        {
            string path = Environment.GetEnvironmentVariable("HOTR_TURTLE51_STRIKE_FIXTURES") ??
                Path.GetFullPath(Path.Combine(Application.dataPath,
                    "../../Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/ItemContacts/PowerItemScenarios.json"));
            var fixtures = JsonUtility.FromJson<Fixtures>(File.ReadAllText(path));
            Need(fixtures.version == 1 && fixtures.level == 51 && fixtures.cases.Length == 72,
                "Expected the full archived Turtle fixture bundle.");
            return fixtures;
        }

        static void Run(bool verifyHandoffs)
        {
            var fixtures = LoadFixtures();
            var results = new Results { verifyHandoffs = verifyHandoffs };
            foreach (var fixture in fixtures.cases)
            {
                // The archived mixed fall inputs predate the approved 486 refill rule.
                var current = fixture.name.StartsWith("Competing_PriorFall_", StringComparison.Ordinal)
                    ? ChapterTwoTurtlePowerItems51Verification.Competing(fixture.itemExpectations.Single().itemKind, false)
                    : fixture;
                VerifyCase(current, results);
            }

            Need(results.strikes + results.queued == 80 && results.queued == 12 && results.multiple == 4,
                "The full set of single, queued, and multiple-item contacts was not exercised.");
            Need(results.visibleLaunches == 36 && results.visibleKinds.SetEquals(new[] { 4, 5, 7, 11, 16, 21 }),
                "A prompt mid-route launch was not observed in all 36 controls. Item kinds seen: " +
                string.Join(", ", results.visibleKinds.OrderBy(kind => kind)));
            Need(results.deferredPayloads > 0, "The mixed-item chain must exercise a payload that waits for clearance.");
            if (verifyHandoffs)
            {
                Need(results.handoffs == 80, "The full set of fresh and already-queued handoffs must be checked.");
                Need(results.handoffGaps.Count == 0, "Source artwork disappeared near its ownership handoff:\n" +
                    string.Join("\n", results.handoffGaps));
                Debug.Log($"PASS_TURTLE_POWER_HANDOFFS contacts={results.handoffs} " +
                    $"crossingsBeforePriorHit={results.crossingsBeforePriorHit} releasesAfterCrossing={results.releasesAfterCrossing}");
            }
            Debug.Log($"PASS_TURTLE_STRIKE_TIMING cases={fixtures.cases.Length} strikes={results.strikes} " +
                $"queued={results.queued} multiple={results.multiple} deferredPayloads={results.deferredPayloads} " +
                $"downstreamHits={results.downstreamHits} visibleLaunches={results.visibleLaunches} " +
                $"longestMidRouteLaunch={results.longestUnobstructedLaunch:F4}s");
        }

        internal const string DescendantFixture = "Multiple_4_5_21_Left_WithFollowOnBomb";

        internal static ItemCase AddFollowOnBomb(ItemCase fixture)
        {
            var level = JsonUtility.FromJson<LevelData>(fixture.definitionJson);
            var board = BoardModel.FromCheckpoint(level, JsonUtility.FromJson<BoardCheckpoint>(fixture.initialCheckpointJson));
            Need(board.InjectReviewPower(2,0,21),"Cannot place the follow-on Bomb in the lower Rocket lane.");
            var checkpoint = board.Checkpoint();
            var original = fixture.route.actions.Single();
            var move = new ReplayMove
            {
                kind = original.kind, ax = original.ax, ay = original.ay, bx = original.bx, by = original.by,
                before = CampaignReplayRules.Fingerprint(board)
            };
            Need(board.Swap(move.ax,move.ay,move.bx,move.by).accepted,"Follow-on Bomb fixture swap was rejected.");
            move.after = CampaignReplayRules.Fingerprint(board);
            return new ItemCase
            {
                name = DescendantFixture, definitionJson = fixture.definitionJson,
                initialCheckpointJson = JsonUtility.ToJson(checkpoint), seed = fixture.seed,
                route = new CampaignReplay { level = 51, seed = fixture.seed, budget = level.movesProposal,
                    expectedStatus = board.Status, actions = new[] { move } }
            };
        }

        public static void VerifyDescendantTiming()
        {
            var fixture = AddFollowOnBomb(LoadFixtures().cases.Single(source => source.name == "Multiple_4_5_21_Left"));
            var level = JsonUtility.FromJson<LevelData>(fixture.definitionJson);
            var board = BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(fixture.initialCheckpointJson));
            int bombId = board.At(2,0).id;
            Need(CampaignReplayRules.Apply(board,fixture.route.actions.Single(),out var turn,out string error),error);
            var source = turn.steps.Single(step => step.turtlePowerTrigger?.itemId == 76);
            var child = turn.steps.Single(step => step.triggerOriginId == 76 && step.removed.Any(removed =>
                removed.piece.id == bombId && removed.cause == "source"));
            var phases = BoardPlayback.Build(turn.steps,level);
            var phase = phases.Single(step => Tracks(step).Any(track => track.step == source));
            var tracks = Tracks(phase).ToArray();
            var rocket = tracks.Single(track => track.step == source);
            var bomb = tracks.Single(track => track.step == child);
            var contact = source.powerPlan.effects.Single(effect => effect.clip == "Contact" && effect.x == 2 && effect.y == 0);
            float hit = BoardPlayback.TrackTime(rocket,contact.start);
            float launch = BoardPlayback.TrackTime(bomb,child.powerPlan.primary);
            var upperHits = rocket.Shown.removed.Where(visible => visible.piece.x == 2 && visible.piece.y > 4 &&
                source.removed.Any(raw => raw.piece.id == visible.piece.id && visible.time - raw.time > .30f)).ToArray();
            Debug.Log($"TURTLE_DESCENDANT hit={hit:F4} start={bomb.start:F4} launch={launch:F4} blockedUpperTargets={upperHits.Length}");
            Need(!phase.motion.Any(move => move.id == bombId && move.delay+move.seconds > hit+ClockTolerance),
                "The lower-lane Bomb must be stable before the Rocket hits it.");
            Need(Close(bomb.start,hit) && launch-hit <= 1f/30+ClockTolerance,
                "The follow-on Bomb waited after the lower Rocket head reached it.");
            Need(upperHits.Any(target => BoardPlayback.TrackTime(rocket,target.time) > launch &&
                phase.motion.Any(move => move.id == target.piece.id && move.delay+move.seconds <=
                    BoardPlayback.TrackTime(rocket,target.time)+ClockTolerance)),
                "The example must launch the Bomb while the opposite Rocket ray still waits for a physical target to land.");

            var view = new BoardPresentation { columns=9, rows=9, left=-.5f, right=8.5f,
                bottom=-.5f, ReferenceChapterTwo=true, TurtleRoll51=true };
            view.Add(phase,0);
            bool Shows(string clip,float time) => view.Sample(phase,phase.before,time,0).Any(draw =>
                draw.bank == "originalPower" && draw.key == clip && draw.alpha > .1f &&
                Math.Abs(draw.x-2) < .1f && Math.Abs(draw.y) < .1f);
            Need(Shows("Contact",hit+.007f) && Shows("Flash",launch+.007f),
                "The production renderer did not show the actual lower Rocket hit and prompt Bomb flash.");
            Debug.Log("PASS_TURTLE_DESCENDANT_RELEASE");
        }

        public static void RunSameHit()
        {
            VerifySameHit(false);
            VerifySameHit(true);
            VerifyHeldLaunchPose(7, "OR_Release");
            VerifyHeldLaunchPose(11, "RS_Flight");
            VerifyHeldLaunchPose(16, "GS_Duplicate");
            Debug.Log("PASS_TURTLE_SAME_HIT_RELEASE");
        }

        static void VerifyHeldLaunchPose(int kind, string nextClip)
        {
            var snapshot = new BoardSnapshot { pieces = Array.Empty<Piece>(), goals = Array.Empty<Goal>(),
                coveredFloorCells = Array.Empty<Cell>(), status = "Playing" };
            var plan = ReviewPlan.Build(9, 9, kind, new Vector2Int(4, 4), false);
            var launch = plan.effects.Single(effect => effect.clip == LaunchClip(kind));
            var source = new BoardStep { kind = "power", before = snapshot, after = snapshot, powerPlan = plan,
                duration = plan.duration, powerSourceSnapshot = new Piece { id = 1, x = 4, y = 4, power = kind, family = "power" },
                turtlePowerTrigger = new TurtlePowerContact { itemId = 1 } };
            var track = new PlaybackTrack { step = source, start = .25f, leadIn = launch.start - .10f,
                holdAt = launch.start - .0005f, holdFor = 2 };
            var phase = new BoardStep { kind = "powerFall", before = snapshot, after = snapshot,
                playbackTracks = new List<PlaybackTrack> { track } };
            var view = new BoardPresentation { columns = 9, rows = 9 };
            view.Add(phase, 0);

            float handoff = launch.start + launch.duration;
            float earlySample = track.start + handoff - track.leadIn + .01f;
            float releaseSample = BoardPlayback.TrackTime(track, handoff) + .01f;
            bool Shows(string clip, float time) => view.Sample(phase, snapshot, time, 0)
                .Any(draw => draw.bank == "originalPower" && draw.key == clip && draw.alpha > .1f);
            Need(Shows(launch.clip, earlySample) && !Shows(nextClip, earlySample),
                launch.clip + ": a held source must remain visible after its unheld clip ends.");
            Need(!Shows(launch.clip, releaseSample) && Shows(nextClip, releaseSample),
                launch.clip + ": the source must hand off to its next pose when the payload clock catches up.");
        }

        static void VerifySameHit(bool crossed)
        {
            int y = crossed ? 6 : 3;
            int rocketKind = crossed ? 4 : 5;
            var cells = Enumerable.Range(0, 81).Select(index => new Cell(index % 9, index / 9)).ToArray();
            var obstacles = new[]
            {
                new ObstacleCell { family = "millcart", x = crossed ? 0 : 2, y = crossed ? y : 7, hp = 1 },
                new ObstacleCell { family = "crate", x = 8, y = 0, hp = 3 }
            };
            var powers = new[]
            {
                new OpeningPowerCell { x = 3, y = crossed ? y - 1 : y, kind = 21 },
                new OpeningPowerCell { x = 2, y = y, kind = rocketKind },
                new OpeningPowerCell { x = 4, y = y, kind = 21 }
            };
            int[] colors = { 1, 2, 4, 5 };
            var level = new LevelData
            {
                id = "C02_L051", globalLevel = 51, columns = 9, rows = 9, tileSeed = 51023, movesProposal = 23,
                tilePaletteVersion = 1, chapterTwoReferenceVersion = 1, turtleRollVersion = 1, millCartCrateSweep = true,
                millCartSweepVersion = 1, anchoredCrates = true, activeColors = colors, activeCells = cells,
                spawnPoints = Array.Empty<Cell>(), obstacles = obstacles, initialPowerUps = powers,
                initialTiles = cells.Where(cell => !obstacles.Any(o => o.x == cell.x && o.y == cell.y) &&
                    !powers.Any(p => p.x == cell.x && p.y == cell.y))
                    .Select(cell => new GemCell { x = cell.x, y = cell.y, color = colors[(cell.x + 2 * cell.y) % 4] }).ToArray(),
                goals = new[] { new Goal { family = "crate", count = 1 }, new Goal { family = "millcart", count = 1 } },
                mossRegrowth = new GrowthRule { enabled = false }
            };
            var model = new BoardModel(level);
            model.ValidateCampaignOpening();
            int parentId = model.At(3, powers[0].y).id;
            int secondId = model.At(4, y).id;
            var turn = model.Tap(3, powers[0].y);
            string label = crossed ? "Queued crossed Bomb" : "Bomb with a refill dependency";
            Need(turn.accepted, label + ": fixture power tap was rejected.");
            var siblings = turn.steps.Where(step => step.triggerOriginId == parentId && step.powerPlan != null).ToArray();
            Need(siblings.Length == 2 && siblings[0].powerPlan.kind == rocketKind && siblings[1].powerPlan.kind == 21 &&
                Close(siblings[0].triggerTime, siblings[1].triggerTime), label + ": the parent must hit both powers at the same instant.");
            var between = turn.steps.Skip(turn.steps.IndexOf(siblings[0]) + 1)
                .Take(turn.steps.IndexOf(siblings[1]) - turn.steps.IndexOf(siblings[0]) - 1).ToArray();
            Need(between.Any(step => step.turtleRoll != null) && between.Any(step => step.kind == "gravity"),
                label + ": a real roll and refill must occur between model activations.");
            Need(crossed ? siblings[1].turtlePowerTrigger?.alreadyQueued == true && siblings[1].powerSourceSnapshot?.id == secondId
                : siblings[1].turtlePowerTrigger == null, label + ": fixture source ownership changed.");

            var phase = BoardPlayback.Build(turn.steps, level).Single(step => Tracks(step).Any(track => track.step == siblings[1]));
            var tracks = Tracks(phase).ToArray();
            var rocket = tracks.Single(track => track.step == siblings[0]);
            var bomb = tracks.Single(track => track.step == siblings[1]);
            Need(Close(rocket.start, bomb.start) && HasDeferredPayload(bomb),
                label + $": expected synchronized starts and a later payload impact, rocket={rocket.start:F4}, " +
                $"bomb={bomb.start:F4}, hold={bomb.holdFor:F4}.");

            float Release(PlaybackTrack track) => track.start +
                BoardPlayback.ClockTime(track.step.powerPlan.primary, track.leadIn, 0, 0, track.windup);
            float release = Release(rocket);
            Need(Close(release, Release(bomb)), label + ": Rocket and Bomb release times differ.");
            var view = new BoardPresentation { columns = 9, rows = 9, left = -.5f, right = 8.5f,
                bottom = -.5f, ReferenceChapterTwo = true, TurtleRoll51 = true };
            view.Add(phase, 0);
            var draws = view.Sample(phase, phase.before, release + .012f, 0);
            bool LaunchAt(string clip, int x) => draws.Any(draw => draw.bank == "originalPower" && draw.key == clip &&
                draw.alpha > .1f && Math.Abs(draw.x - x) < .1f && Math.Abs(draw.y - y) < .1f);
            Need(LaunchAt("Ignition", 2) && LaunchAt("Flash", 4), label + ": launch clips were not visible together.");
            var affected = bomb.Shown.removed.Where(removed => removed.cause == "power" &&
                phase.motion.Any(move => move.id == removed.piece.id)).ToArray();
            Need(affected.Length > 0 && affected.All(removed =>
                {
                    var move = phase.motion.Single(motion => motion.id == removed.piece.id);
                    return move.delay + move.seconds <= BoardPlayback.TrackTime(bomb, removed.time) + ClockTolerance;
                }), label + ": the delayed payload hit a tile before it reached the board cell.");

            if (crossed)
            {
                // Force the already-queued hit after the actual shell contact.
                siblings[1].triggerTime += 2;
                var delayed = BoardPlayback.Build(turn.steps,level).Single(step => Tracks(step).Any(track => track.step == siblings[1]));
                var queuedBomb = Tracks(delayed).Single(track => track.step == siblings[1]);
                var item = queuedBomb.step.turtlePowerTrigger;
                var roll = Tracks(delayed).Single(track => track.step.turtleRoll?.sourceId == item.rollSourceId);
                float crossing = BoardPlayback.TrackTime(roll,item.time);
                Need(Close(queuedBomb.start,crossing) && Close(Release(queuedBomb)-crossing,1f/30),
                    "An earlier physical crossing must launch the queued Bomb immediately instead of playing the later hit's windup.");
            }
        }

        static void VerifyCase(ItemCase fixture, Results results)
        {
            var level = JsonUtility.FromJson<LevelData>(fixture.definitionJson);
            var checkpoint = JsonUtility.FromJson<BoardCheckpoint>(fixture.initialCheckpointJson);
            var model = BoardModel.FromCheckpoint(level, checkpoint);
            for (int actionIndex = 0; actionIndex < fixture.route.actions.Length; actionIndex++)
            {
                var move = fixture.route.actions[actionIndex];
                Need(CampaignReplayRules.Apply(model, move, out var turn, out string error), fixture.name + ": " + error);
                var phases = BoardPlayback.Build(turn.steps, level);
                var contacts = fixture.itemExpectations.Where(contact => contact.actionIndex == actionIndex).ToArray();
                foreach (var contact in contacts)
                    VerifyContact(fixture, level, phases, contact, results);
                if (contacts.Length > 1)
                    results.multiple++;
            }
            Need(model.Status == fixture.route.expectedStatus, fixture.name + ": replay settlement changed.");
        }

        static void VerifyContact(ItemCase fixture, LevelData level, IEnumerable<BoardStep> phases, ItemContact item, Results results)
        {
            string label = $"{fixture.name} item {item.itemId}";
            var owned = phases.SelectMany(phase => Tracks(phase)
                .Where(track => track.step.powerActivationId == item.triggerSourceId)
                .Select(track => new { Phase = phase, Source = track })).ToArray();
            Need(owned.Length == 1, label + ": expected exactly one compiled power activation.");
            var phase = owned[0].Phase;
            var source = owned[0].Source;
            var roll = Tracks(phase).Single(track =>
                track.step.turtleRoll?.actorId == item.actorId && track.step.turtleRoll.sourceId == item.rollSourceId &&
                track.step.turtleRoll.fromX == item.fromX && track.step.turtleRoll.toX == item.toX);
            var hit = roll.step.turtlePowerContacts.Single(contact => contact.itemId == item.itemId);
            Need(hit.alreadyQueued == item.alreadyQueued && hit.powerActivationId == item.triggerSourceId &&
                Close(hit.time, item.contactLocalTime), label + ": the model's archived contact changed.");
            var origin = source.step.powerSourceSnapshot;
            Need(origin != null && origin.id == item.itemId && origin.power == item.itemKind &&
                origin.x == item.itemX && origin.y == item.itemY, label + ": the power must launch from its struck cell.");

            float crossing = BoardPlayback.TrackTime(roll, hit.time);
            if (item.alreadyQueued)
            {
                Need(source.step.triggerOriginId == item.priorTriggerOriginId &&
                    Close(source.step.triggerTime, item.priorTriggerTime), label + ": the earlier activation lost its original trigger.");
                if (item.powerTrackStart < item.rollTrackStart + item.contactLocalTime - ClockTolerance)
                    Need(source.start < crossing, label + ": the turtle delayed an activation already underway.");
                results.queued++;
                if (results.verifyHandoffs)
                {
                    var parent = Tracks(phase).Single(track => track.step.kind == "power" && track.step.removed.Any(removed =>
                        removed.cause == "source" && removed.piece.id == item.priorTriggerOriginId));
                    float priorHit = BoardPlayback.TrackTime(parent,source.step.triggerTime-parent.step.triggerTime);
                    float release = BoardPlayback.TrackTime(source,source.step.powerPlan.effects.First(effect =>
                        effect.clip == LaunchClip(item.itemKind)).start);
                    if (crossing+ClockTolerance < priorHit)
                    {
                        results.crossingsBeforePriorHit++;
                        Debug.Log($"TURTLE_QUEUED_CROSSING {label}: crossing={crossing:F4} priorHit={priorHit:F4}");
                    }
                    if (release > crossing+1f/30+ClockTolerance)
                    {
                        results.releasesAfterCrossing++;
                        Debug.Log($"TURTLE_QUEUED_RELEASE {label}: crossing={crossing:F4} release={release:F4}");
                    }
                }
            }
            else
            {
                Need(Close(source.start, crossing), label + ": the activation must begin at shell contact.");
                results.strikes++;
            }

            float retired = phase.removed.Single(removal => removal.piece.id == item.itemId && removal.cause == "turtle_power").time;
            Need(Close(retired, item.alreadyQueued ? Math.Min(crossing, source.start) : crossing),
                label + ": the idle piece must retire at its single ownership handoff.");

            var view = new BoardPresentation
            {
                columns = level.columns, rows = level.rows, left = -.5f, right = level.columns - .5f,
                bottom = -.5f, ReferenceChapterTwo = true, TurtleRoll51 = true
            };
            view.Add(phase, 0);
            if (retired > .002f)
                Need(IdleItemCount(view, phase, item, retired - .002f) == 1, label + ": idle piece disappeared before handoff.");
            Need(IdleItemCount(view, phase, item, retired + .002f) == 0, label + ": idle piece survived handoff.");
            if (results.verifyHandoffs)
                VerifyVisibleHandoff(view, phase, item, retired, label, results);

            if (item.downstreamTargetId != 0)
            {
                float rawHit = roll.step.damage.Single(damage => damage.id == item.downstreamTargetId).time;
                float visibleHit = BoardPlayback.TrackTime(roll, rawHit);
                Need(visibleHit > crossing && phase.damage.Any(damage =>
                    damage.id == item.downstreamTargetId && Close(damage.time, visibleHit)),
                    label + ": the turtle must keep rolling and hit its downstream obstacle after the power contact.");
                results.downstreamHits++;
            }
            foreach (var damage in source.Shown.damage)
            {
                float expected = BoardPlayback.TrackTime(source, damage.time);
                Need(expected >= source.start && phase.damage.Any(merged => SameDamage(merged, damage) && Close(merged.time, expected)),
                    label + $": damage to piece {damage.id} escaped its activation clock.");
            }

            if (item.alreadyQueued)
                return;
            var plan = source.step.powerPlan;
            string clip = LaunchClip(item.itemKind);
            float rawLaunch = plan.effects.Single(effect => effect.clip == clip).start;
            float launch = source.start + BoardPlayback.ClockTime(rawLaunch, source.leadIn, 0, 0, source.windup);
            float delay = launch - crossing;
            bool deferredPayload = HasDeferredPayload(source);
            if (deferredPayload)
                results.deferredPayloads++;
            float rollEnd = BoardPlayback.TrackTime(roll, roll.step.turtleRoll.unrollStart);
            Need(delay >= 0 && delay <= PromptLaunch && (item.itemX == item.toX || launch < rollEnd),
                label + $": {clip} began {delay:F4}s after impact (limit {PromptLaunch:F3}s), " +
                $"roll end={rollEnd:F4}, hold={source.holdAt:F4}+{source.holdFor:F4}.");
            const float launchSampleOffset = .009f;
            float sample = launch + launchSampleOffset;
            var draws = view.Sample(phase, phase.before, sample, 0);
            Need(item.itemX == item.toX || draws.Count(draw => draw.pieceId == item.actorId && draw.bank == "body" &&
                draw.key == "turtle_shell" && draw.alpha > .1f && item.direction * (draw.x - item.itemX) > 0) == 1,
                label + ": the shell should be visibly rolling past the item when it launches.");
            Need(draws.Any(draw => draw.bank == "originalPower" && draw.key == clip && draw.alpha > .1f &&
                Math.Abs(draw.age - launchSampleOffset) < .001f && Math.Abs(draw.x - item.itemX) < .25f &&
                Math.Abs(draw.y - item.itemY) < .25f), label + $": the sampler did not show {clip} at the struck cell " +
                $"after {sample - crossing:F4}s. Hold={source.holdAt:F4}+{source.holdFor:F4}.");
            if (deferredPayload && (item.itemKind == 4 || item.itemKind == 5 || item.itemKind == 21))
            {
                string cueId = item.itemKind == 21 ? "bomb_blast" : "rocket_launch";
                Need(FeedbackPlan.Build(phase).Any(cue => cue.id == cueId && cue.haptic == "impact" && Close(cue.time, launch)),
                    label + ": launch feedback did not follow the visible source effect.");
                if (item.itemKind == 4 || item.itemKind == 5)
                {
                    int atlas = item.itemKind == 4 ? 9 : 10;
                    bool RocketHead(DrawSprite draw, int direction) => draw.bank == "originalPower" &&
                        draw.key == "Flight" && draw.atlas == atlas && draw.alpha > .1f &&
                        Close(draw.age, launchSampleOffset) &&
                        direction * (item.itemKind == 4 ? draw.x - item.itemX : draw.y - item.itemY) > .05f;
                    Need(draws.Any(draw => RocketHead(draw, 1)) && draws.Any(draw => RocketHead(draw, -1)),
                        label + ": both rocket heads must start moving before the dependent tile is ready.");
                }
            }
            if (fixture.itemExpectations.Count != 1 || !fixture.name.StartsWith("Item_", StringComparison.Ordinal) ||
                item.itemX == item.toX)
                return;
            results.visibleLaunches++;
            results.visibleKinds.Add(item.itemKind);
            results.longestUnobstructedLaunch = Math.Max(results.longestUnobstructedLaunch, delay);
        }

        static bool HasDeferredPayload(PlaybackTrack track) => track.holdFor > 0 ||
            track.Shown.removed.Any(visible => track.step.removed.Any(raw =>
                visible.piece.id == raw.piece.id && visible.cause == raw.cause && visible.time > raw.time + ClockTolerance)) ||
            track.Shown.damage.Any(visible => track.step.damage.Any(raw => SameDamage(visible,raw) &&
                visible.time > raw.time + ClockTolerance));

        static void VerifyVisibleHandoff(BoardPresentation view, BoardStep phase, ItemContact item, float retired,
            string label, Results results)
        {
            int atlas = BoardPresentation.PowerAtlas(item.itemKind);
            string ignition = LaunchClip(item.itemKind);
            float firstBlank = -1;
            for (float offset = .002f; offset <= .078f; offset += .004f)
            {
                bool visible = view.Sample(phase, phase.before, retired + offset, 0).Any(draw =>
                    draw.bank == "originalPower" && draw.alpha > .1f &&
                    Math.Abs(draw.x - item.itemX) < .20f && Math.Abs(draw.y - item.itemY) < .20f &&
                    (draw.pieceId == item.itemId || draw.atlas == atlas || draw.key == ignition));
                if (!visible && firstBlank < 0) firstBlank = offset;
            }
            results.handoffs++;
            if (firstBlank >= 0)
                results.handoffGaps.Add($"{label}: first blank {1000 * firstBlank:F0} ms after retirement" +
                    (item.alreadyQueued ? " (already queued)" : " (fresh strike)"));
        }

        static string LaunchClip(int kind)
        {
            switch (kind)
            {
                case 4:
                case 5: return "Ignition";
                case 7: return "OR_Channel";
                case 11: return "RS_Lift";
                case 16: return "GS_Lift";
                case 21: return "Flash";
                default: throw new InvalidOperationException("Unexpected standalone power " + kind);
            }
        }

        static int IdleItemCount(BoardPresentation view, BoardStep phase, ItemContact item, float time) =>
            view.Sample(phase, phase.before, time, 0).Count(draw => draw.pieceId == item.itemId && draw.order <= 10 && draw.alpha > .1f);

        static bool SameDamage(Damage lhs, Damage rhs) =>
            lhs.id == rhs.id && lhs.activation == rhs.activation && lhs.beforeHP == rhs.beforeHP && lhs.afterHP == rhs.afterHP &&
            lhs.beforeCoverHP == rhs.beforeCoverHP && lhs.afterCoverHP == rhs.afterCoverHP &&
            lhs.beforeColor == rhs.beforeColor && lhs.afterColor == rhs.afterColor;

        static IEnumerable<PlaybackTrack> Tracks(BoardStep phase) =>
            Tracks(new PlaybackTrack { step = phase });

        static IEnumerable<PlaybackTrack> Tracks(PlaybackTrack track)
        {
            yield return track;
            if (track.step.playbackTracks == null)
                yield break;
            foreach (var child in track.step.playbackTracks)
            {
                var nested = new PlaybackTrack
                {
                    step = child.step, view = child.view, start = BoardPlayback.TrackTime(track, child.start),
                    leadIn = child.leadIn, holdAt = child.holdAt, holdFor = child.holdFor, windup = child.windup
                };
                foreach (var descendant in Tracks(nested))
                    yield return descendant;
            }
        }

        static bool Close(float lhs, float rhs) => Math.Abs(lhs - rhs) <= ClockTolerance;

        static void Need(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
#endif
