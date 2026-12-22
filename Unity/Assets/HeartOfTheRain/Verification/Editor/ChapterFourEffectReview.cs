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
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string ChapterFourEffectsOption = "HOTR_CHAPTER4_EFFECTS_CAPTURE";

        [InitializeOnLoadMethod]
        static void ResumeChapterFourEffects()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(ChapterFourEffectsOption) == "1")
                capture = ChapterFourEffectFrames();
        }

        public static void CaptureChapterFourEffects()
        {
            Require(Environment.GetEnvironmentVariable(ChapterFourEffectsOption) == "1", $"Set {ChapterFourEffectsOption}=1");
            capture = ChapterFourEffectFrames();
            CaptureOpenings();
        }

        [Serializable] sealed class EffectFrame
        {
            public string file, phase;
            public int level, fragments, visibleDraws;
            public float eventTime, phaseTime;
        }

        [Serializable] class EffectFrameReport
        {
            public string status, renderer;
            public int width, height;
            public List<EffectFrame> frames = new List<EffectFrame>();
        }

        static IEnumerator ChapterFourEffectFrames()
        {
            Require(SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null, "Chapter 4 effects need a graphics device.");
            GameLocale.Select(0);
            Application.runInBackground = true;
            var game = new GameObject("Chapter 4 effects on GameplayScreen").AddComponent<GameplayScreen>();
            game.uiAssets = ChapterThreeAssets().gameplay;
            game.initialLevel = 161;
            game.showLevelIntro = false;
            game.ReviewInputBlocked = true;
            game.DeferTerminalPresentation = true;
            game.HintsEnabled = false;
            game.SharedToolInventory = new BoosterInventory { hammer = 45, axe = 10 };
            var report = new EffectFrameReport { renderer = nameof(GameplayScreen), width = CaptureWidth, height = CaptureHeight };
            var recorder = new ChapterFourEffectRecorder(game, report);
            while (Screen.width != CaptureWidth || Screen.height != CaptureHeight || !game.Ready) yield return null;
            VerifyPaintedChapterFourAssets(game);

            bool frostOnly = Environment.GetEnvironmentVariable("HOTR_CHAPTER4_FROST_ONLY") == "1";
            bool reelOnly = Environment.GetEnvironmentVariable("HOTR_CHAPTER4_REEL_ONLY") == "1";
            if (!frostOnly)
            {
                var reel = RecordBlossomReel(recorder);
                while (reel.MoveNext()) yield return null;
            }
            if (!frostOnly && !reelOnly)
            {
                var lantern = RecordWatchLantern(recorder);
                while (lantern.MoveNext()) yield return null;
            }
            if (!reelOnly || frostOnly)
            {
                var frost = RecordFrostTrellis(recorder);
                while (frost.MoveNext()) yield return null;
                var frostJoins = RecordFrostTrellisJoins(recorder);
                while (frostJoins.MoveNext()) yield return null;
                var reveal = RecordFrostPayload(recorder);
                while (reveal.MoveNext()) yield return null;
            }
            if (!frostOnly && !reelOnly)
            {
                var lockers = RecordJewelLockers(recorder);
                while (lockers.MoveNext()) yield return null;
            }

            report.status = "PASS";
            File.WriteAllText(Path.Combine(ScreenshotFolder, "ChapterFourEffects.json"), JsonUtility.ToJson(report, true));
            Debug.Log($"PASS_CHAPTER4_EFFECT_CAPTURE frames={report.frames.Count} width={report.width} height={report.height}");
        }

        static void VerifyPaintedChapterFourAssets(GameplayScreen game)
        {
            var bank = (M46AtlasBank)typeof(GameplayScreen)
                .GetField("bank", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(game);
            foreach (var key in new[] { "blossomreel", "blossomreelMiddle", "blossomreelTip",
                "watchlantern_1", "watchlantern_2", "watchlanternHolding", "petal", "petalBed" })
            {
                var art = Resources.Load<Sprite>("HOTR_ChapterFourPaint/" + key);
                Require(art && art.rect.size == new Vector2(256, 256) && art.pivot == new Vector2(128, 128) &&
                    art.pixelsPerUnit == 256 && bank.Get(new DrawSprite { bank = "body", key = key }) == art &&
                    game.uiAssets.Get(key) == art, $"Missing painted Chapter 4 sprite binding for {key}.");
            }
            var frost = Resources.Load<Sprite>("HOTR_ChapterFourPaint/frostPane");
            Require(frost && game.uiAssets.Get("frostGoal") == frost && frost.texture.isReadable,
                "The Frost panels and goal icon need the painted pane.");
            var panelTextures = new HashSet<Texture2D>();
            for (int neighbors = 0; neighbors < 16; neighbors++)
            {
                var panel = bank.Get(new DrawSprite { bank = "body", key = "frostPanel_" + neighbors });
                Require(panel && panel.rect.size == new Vector2(224, 224) && panel.pivot == new Vector2(112, 112) &&
                    panel.pixelsPerUnit == 224 && panelTextures.Add(panel.texture),
                    $"Incorrect Frost glass binding for neighbor mask {neighbors}.");
            }
            for (int hp = 1; hp < 4; hp++)
            {
                var crack = bank.Get(new DrawSprite { bank = "body", key = "frostCrack_" + hp });
                Require(crack && crack.rect.size == new Vector2(224, 224) && crack.pixelsPerUnit == 224,
                    $"Incorrect Frost crack detail for HP {hp}.");
            }
            Debug.Log("PASS_CHAPTER4_PAINTED_ASSETS sprites=9 frostPanels=16 frostCracks=3 frostPixelsPerUnit=224");
        }

        static IEnumerator RecordFrostTrellis(ChapterFourEffectRecorder recorder)
        {
            const string family = "frosttrellis";
            var game = recorder.Game;
            var load = recorder.Load(161);
            while (load.MoveNext()) yield return null;
            var trellis = game.Model.Pieces.Values.Where(p => p.family == family).OrderBy(p => p.y).ThenBy(p => p.x).First();
            var panels = new Dictionary<(int x,int y),string>();
            foreach (var wall in game.Model.Level.frostWalls ?? Array.Empty<FrostWallDefinition>())
            {
                var cells = new HashSet<(int x, int y)>(wall.cells.Select(c => (c.x,c.y)));
                foreach (var cell in cells)
                {
                    int edges = (cells.Contains((cell.x-1,cell.y)) ? 1 : 0) |
                        (cells.Contains((cell.x+1,cell.y)) ? 2 : 0) |
                        (cells.Contains((cell.x,cell.y-1)) ? 4 : 0) |
                        (cells.Contains((cell.x,cell.y+1)) ? 8 : 0);
                    panels.Add(cell,"frostPanel_" + edges);
                }
            }
            var baseline = recorder.Still("Trellis-Intact",
                draws => draws.Count(d=>d.key.StartsWith("frostPanel_",StringComparison.Ordinal))==panels.Count &&
                    panels.All(pair=>draws.Any(d=>d.x==pair.Key.x && d.y==pair.Key.y && d.key==pair.Value)) &&
                    draws.All(d=>!d.key.StartsWith("frostCrack_",StringComparison.Ordinal)));
            while (baseline.MoveNext()) yield return null;

            var neighboringMatch = RecordedSwap(game.Model,6,7,5,7);
            Require(game.ReviewReplayMove(neighboringMatch, out string matchError), matchError);
            while (game.Busy) yield return null;
            var localMarks = recorder.Still("Trellis-AdjacentMatch", draws => game.Model.Moves == 25 &&
                draws.Where(d=>d.key=="frostCrack_3").Select(d=>new Vector2(d.x,d.y)).ToHashSet().SetEquals(
                    new[] {new Vector2(3,6),new Vector2(4,6),new Vector2(5,6)}));
            while (localMarks.MoveNext()) yield return null;
            var awayMatch = RecordedSwap(game.Model,6,8,5,8);
            Require(game.ReviewReplayMove(awayMatch, out string awayError), awayError);
            while (game.Busy) yield return null;
            var recovered = recorder.Still("Trellis-AwayMatch", draws => game.Model.Moves == 24 &&
                draws.All(d=>!d.key.StartsWith("frostCrack_",StringComparison.Ordinal)));
            while (recovered.MoveNext()) yield return null;
            var restart = recorder.Load(161);
            while (restart.MoveNext()) yield return null;
            trellis = game.Model.Pieces.Values.Where(p=>p.family==family).OrderBy(p=>p.y).ThenBy(p=>p.x).First();

            var first = recorder.Record(() => recorder.Tool(BoosterKind.Hammer, trellis),
                step => step.damage.Find(d => d.id == trellis.id && d.afterHP == 3)?.time,
                "Trellis-FirstHit", .23f, draws => draws.Count(d => d.key == "frostCrack_3") == 1 &&
                    draws.Count(IsFrostShard) >= 5 && draws.Any(d => d.key == "frostPowder" && d.alpha > .06f) &&
                    draws.Any(d => IsFrostShard(d) &&
                        Vector2.Distance(new Vector2(d.x,d.y),new Vector2(trellis.x,trellis.y)) > .35f) &&
                    draws.All(d => !IsFrostShard(d) || d.sy < .25f));
            while (first.MoveNext()) yield return null;

            var missed = FindTrellisMend(game.Model, trellis.id);
            var heal = recorder.Record(() => Require(game.ReviewReplayMove(missed, out string error), error),
                step => step.damage.Find(d => d.id == trellis.id && d.afterHP > d.beforeHP)?.time,
                "Trellis-Mending", .12f, draws => draws.All(d => d.pieceId != trellis.id ||
                    !d.key.StartsWith("frostCrack_",StringComparison.Ordinal)) &&
                    draws.Any(d => d.order == 47 && d.key == "collectionGlint" && d.alpha > .25f));
            while (heal.MoveNext()) yield return null;

            for (int hp = 3; hp >= 1; hp--)
            {
                int remaining = hp;
                var layer = recorder.Record(() => recorder.Tool(BoosterKind.Hammer, trellis),
                    step => step.damage.Find(d => d.id == trellis.id && d.afterHP == remaining)?.time,
                    "Trellis-Layer" + remaining, .22f, draws => draws.Any(d => d.pieceId == trellis.id && d.key == "frostCrack_" + remaining));
                while (layer.MoveNext()) yield return null;
                var settled = recorder.Still("Trellis-SettledLayer" + remaining,
                    draws => draws.Any(d => d.pieceId == trellis.id && d.key == "frostCrack_" + remaining));
                while (settled.MoveNext()) yield return null;
            }
            const float firstBreakBeat = .08f;
            int panesBrokenAtFirstBeat = 0;
            var shatter = recorder.Record(() => recorder.Tool(BoosterKind.Hammer, trellis),
                step =>
                {
                    float? impact = step.damage.Find(d => d.id == trellis.id && d.afterHP == 0)?.time;
                    if (!impact.HasValue) return null;
                    float sample = Mathf.Min(impact.Value + firstBreakBeat, step.duration - .001f);
                    panesBrokenAtFirstBeat = step.removed.Count(r => r.piece.family == family &&
                        r.cause == "obstacle" && r.time <= sample);
                    return impact;
                },
                "Trellis-Shattered", firstBreakBeat, draws => panesBrokenAtFirstBeat > 0 &&
                    !draws.Any(d => d.pieceId == trellis.id && d.key.StartsWith("frostPanel_", StringComparison.Ordinal)) &&
                    draws.Count(IsFrostPanePiece) == 2 * panesBrokenAtFirstBeat &&
                    FrostDebrisIsCompact(draws, .96f, 2 * panesBrokenAtFirstBeat) &&
                    draws.Any(d => d.key == "frostPowder" && d.alpha > .05f),
                ("Trellis-ShardsInFlight", .21f, draws =>
                    draws.Where(IsFrostShard).Select(d => d.key).Distinct().Count() >= 3 &&
                    draws.Count(d => IsFrostPanePiece(d) && d.alpha > .15f &&
                        Vector2.Distance(new Vector2(d.x, d.y), new Vector2(trellis.x, trellis.y)) > .24f) >= 4 &&
                    draws.Count(d => IsFrostShard(d) && !d.uiOverlay && d.sy <= .24f) >= 6 &&
                    FrostDebrisIsCompact(draws, .96f, 18)));
            while (shatter.MoveNext()) yield return null;
        }

        static IEnumerator RecordFrostTrellisJoins(ChapterFourEffectRecorder recorder)
        {
            var game = recorder.Game;
            var load = recorder.Load(198);
            while (load.MoveNext()) yield return null;

            var panels = new Dictionary<(int x, int y), string>
            {
                [(0, 7)] = "frostPanel_8",
                [(0, 8)] = "frostPanel_38",
                [(1, 8)] = "frostPanel_73",
                [(1, 9)] = "frostPanel_38",
                [(2, 9)] = "frostPanel_73",
                [(2, 10)] = "frostPanel_4",
                [(1, 0)] = "frostPanel_8",
                [(1, 1)] = "frostPanel_38",
                [(2, 1)] = "frostPanel_73",
                [(2, 2)] = "frostPanel_38",
                [(3, 2)] = "frostPanel_73",
                [(3, 3)] = "frostPanel_4"
            };
            bool ShowsPanels(List<DrawSprite> draws, Dictionary<(int x, int y), string> expected) =>
                draws.Count(d => d.key.StartsWith("frostPanel_", StringComparison.Ordinal)) == expected.Count &&
                expected.All(panel => draws.Any(d => d.x == panel.Key.x && d.y == panel.Key.y && d.key == panel.Value));
            IEnumerable<(int x, int y, int dx, int dy)> InsideCorners(Dictionary<(int x, int y), string> expected) =>
                expected.Where(panel => panel.Value == "frostPanel_38" || panel.Value == "frostPanel_73")
                    .Select(panel => (panel.Key.x, panel.Key.y, panel.Value == "frostPanel_38" ? 1 : -1,
                        panel.Value == "frostPanel_38" ? -1 : 1));

            var opening = recorder.Still("Trellis-StepJoins", draws => ShowsPanels(draws, panels));
            while (opening.MoveNext()) yield return null;
            recorder.CheckPhotographedFrostCorners("Trellis-StepJoins.png", InsideCorners(panels), true);

            var tip = game.Model.At(2, 10);
            Require(tip?.family == "frosttrellis" && tip.hp == 4, "Missing Frost staircase end pane.");
            for (int hp = 3; hp > 0; hp--)
            {
                recorder.Tool(BoosterKind.Hammer, tip);
                while (game.Busy) yield return null;
                Require(game.Model.At(2, 10)?.hp == hp && game.Model.Goals["frosttrellis"] == 12,
                    "A staircase must survive the first three Frost hits.");
            }

            var partlyBroken = new Dictionary<(int x, int y), string>(panels);
            partlyBroken.Remove((2, 10));
            partlyBroken[(2, 9)] = "frostPanel_1";
            var middle = new Dictionary<(int x, int y), string>(partlyBroken);
            middle.Remove((2, 9));
            middle.Remove((1, 9));
            middle[(1, 8)] = "frostPanel_1";
            var survivor = panels.Where(panel => panel.Key.y < 4).ToDictionary(panel => panel.Key, panel => panel.Value);
            float airborneOpacity = 0;
            var shatter = recorder.Record(() => recorder.Tool(BoosterKind.Hammer, tip),
                step =>
                {
                    var contact = step.removed.Find(removed => removed.piece.id == tip.id);
                    if (contact == null) return null;
                    var panes = step.removed.Where(IsFrostPaneRemoval).OrderBy(removed => removed.time).ToArray();
                    Require(panes.Length == 6 && panes[0] == contact, "Only the struck Frost staircase should break.");
                    float span = panes[panes.Length - 1].time - contact.time;
                    Require(span >= .24f && span <= .32f,
                        "The Frost staircase should break from the struck tip to the far pane in a visible wave.");
                    Debug.Log($"CHAPTER4_FROST_WAVE level=198 panes={panes.Length} span={span:F3}");
                    return contact.time;
                },
                "Trellis-StepShatter", .008f, draws =>
                {
                    var halves = draws.Where(IsFrostPanePiece).ToArray();
                    return ShowsPanels(draws, partlyBroken) && halves.Length == 2 &&
                        halves.Select(half => half.key).ToHashSet().SetEquals(new[] { "frostPanePiece_0", "frostPanePiece_1" }) &&
                        halves.All(half => Vector2.Distance(new Vector2(half.x, half.y), new Vector2(tip.x, tip.y)) < .42f) &&
                        FrostDebrisIsCompact(draws, .96f, 2);
                },
                ("Trellis-StepWave", .133f, draws => ShowsPanels(draws, middle) &&
                    draws.Any(draw => draw.key == "frostFractureFlash") &&
                    draws.Count(IsFrostPanePiece) == 6 && FrostDebrisIsCompact(draws, .96f, 6)),
                ("Trellis-StepWallClear", .31f, draws =>
                {
                    airborneOpacity = draws.Where(IsFrostPanePiece).Sum(draw => draw.alpha);
                    return ShowsPanels(draws, survivor) &&
                        draws.Any(draw => draw.key == "frostRailShard" && draw.alpha > .10f) &&
                        draws.Any(draw => draw.uiOverlay && draw.order == 70 && draw.key == "frostShard_3" &&
                            draw.sx <= .34f && draw.sy <= .34f) &&
                        airborneOpacity > 1 && FrostDebrisIsCompact(draws, .96f, 12);
                }),
                ("Trellis-StepDebrisTail", .53f, draws => ShowsPanels(draws, survivor) &&
                    draws.Any(draw => IsFrostPanePiece(draw) && draw.alpha > .08f) &&
                    draws.Where(IsFrostPanePiece).Sum(draw => draw.alpha) < airborneOpacity &&
                    FrostDebrisIsCompact(draws, .96f, 12)));
            while (shatter.MoveNext()) yield return null;

            var settled = recorder.Still("Trellis-StepSurvivor",
                draws => game.Model.Goals["frosttrellis"] == 6 && ShowsPanels(draws, survivor));
            while (settled.MoveNext()) yield return null;
            recorder.CheckPhotographedFrostCorners("Trellis-StepSurvivor.png", InsideCorners(survivor), true);
        }

        static ReplayMove FindTrellisMend(BoardModel board, int trellisId)
        {
            var checkpoint = board.Checkpoint();
            foreach (var swap in board.LegalSwaps())
            {
                var copy = BoardModel.FromCheckpoint(board.Level, checkpoint);
                var a = swap[0]; var b = swap[1];
                var turn = copy.Swap(a.x, a.y, b.x, b.y);
                if (!turn.steps.Any(step => step.damage.Any(damage => damage.id == trellisId && damage.afterHP > damage.beforeHP))) continue;
                return new ReplayMove { kind = "swap", before = CampaignReplayRules.Fingerprint(board),
                    after = CampaignReplayRules.Fingerprint(copy), ax = a.x, ay = a.y, bx = b.x, by = b.y };
            }
            throw new InvalidOperationException("The Trellis fixture had no accepted move away from the damaged pane.");
        }

        static IEnumerator RecordFrostPayload(ChapterFourEffectRecorder recorder)
        {
            var game = recorder.Game;
            var load = recorder.Load(169);
            while (load.MoveNext()) yield return null;
            var forecast = BoardModel.FromCheckpoint(game.Model.Level, game.Model.Checkpoint());
            var input = forecast.Tap(4,3);
            Require(input.accepted, "Level 169 cannot start the embedded Bomb chain.");
            var replay = new ReplayMove { kind="tap", ax=4, ay=3, before=CampaignReplayRules.Fingerprint(game.Model),
                after=CampaignReplayRules.Fingerprint(forecast) };
            const int column = 2, row = 8;
            var birth = forecast.At(column,row);
            Require(birth?.family == "egg", "Payload fixture missing its covered egg.");
            var phase = recorder.Record(() => Require(game.ReviewReplayMove(replay,out string failure),failure),
                step => step.kind == "frostRelease" ? step.removed.Single(r => r.piece.x == column && r.piece.y == row).time : (float?)null,
                "FrostPayload-StillCovered", -.015f, draws => draws.All(d=>d.pieceId!=birth.id) &&
                    draws.Any(d=>d.key.StartsWith("frostPanel_",StringComparison.Ordinal) && d.x==column && d.y==row) &&
                    draws.Any(d => d.key == "frostPanel_14" && d.x == 0 && d.y == 9),
                ("FrostPayload-Emerges", .185f, draws => draws.Any(d => d.pieceId == birth.id && d.y > row + .45f && d.alpha > .2f && d.alpha < 1f) &&
                    !draws.Any(d=>d.key.StartsWith("frostPanel_",StringComparison.Ordinal) && d.x==column && d.y==row) &&
                    draws.Any(d => IsFrostPanePiece(d) && d.alpha > .15f) &&
                    draws.Any(d => IsFrostShard(d) && !d.uiOverlay && d.sy <= .24f && d.alpha > .20f) &&
                    draws.Any(d => d.key == "frostPowder" && d.alpha > .05f) &&
                    FrostDebrisIsCompact(draws, .70f, 23)));
            while (phase.MoveNext()) yield return null;
            recorder.CheckPhotographedFrostCorners("FrostPayload-StillCovered.png", new[] { (0, 9, 1, 1) }, false);
        }

        static bool IsFrostShard(DrawSprite draw) => draw.key.StartsWith("frostShard_", StringComparison.Ordinal);
        static bool IsFrostPanePiece(DrawSprite draw) => draw.key == "frostPanePiece_0" || draw.key == "frostPanePiece_1";
        static bool IsFrostRailFragment(DrawSprite draw) => draw.key == "frostRailShard";
        static bool FrostDebrisIsCompact(List<DrawSprite> draws, float paneScale, int maxPanePieces) =>
            draws.Count(IsFrostPanePiece) <= maxPanePieces &&
            draws.All(draw =>
                (!IsFrostPanePiece(draw) || draw.order == 8 && draw.masked && !draw.uiOverlay &&
                    Mathf.Abs(draw.sx - paneScale) < .001f && Mathf.Abs(draw.sy - paneScale) < .001f) &&
                (!IsFrostRailFragment(draw) || draw.order == 8 && !draw.uiOverlay && draw.sx < .90f) &&
                (draw.uiOverlay ? draw.key != "frostGoal" : !IsFrostShard(draw) || draw.sy <= .24f));
        static bool IsFrostPaneRemoval(Removed removal) => removal.piece.family == "frosttrellis" && removal.cause == "obstacle";

        static IEnumerator RecordBlossomReel(ChapterFourEffectRecorder recorder)
        {
            var game = recorder.Game;
            var load = recorder.Load(182);
            while (load.MoveNext()) yield return null;
            var reel = game.Model.Pieces.Values.Where(p => p.IsAnchor && p.family == "blossomreel" && p.horizontal)
                .OrderByDescending(p => p.y).First();
            int length = reel.hp;
            var opening = recorder.Still("Reel-FullSpindle",
                draws => draws.Count(d => d.pieceId == reel.id && d.key.StartsWith("blossomreel", StringComparison.Ordinal)) == length &&
                    draws.Any(d => d.pieceId == reel.id && d.key == "blossomreel" && d.alpha == 1));
            while (opening.MoveNext()) yield return null;
            var retract = recorder.Record(() => recorder.Tool(BoosterKind.Hammer, reel),
                step => step.damage.Find(d => d.id == reel.id && d.afterHP == length - 1)?.time,
                "Reel-Winding", .075f, draws => ReelIsWinding(draws, reel, length),
                ("Reel-TipRetracts", .20f, draws => ReelHasRetracted(draws, reel, length - 1)));
            while (retract.MoveNext()) yield return null;

            int finalLength = game.Model.Level.chapterFourReferenceVersion == 1 ? 2 : 1;
            while (game.Model.At(reel.x,reel.y)?.hp > finalLength)
            {
                recorder.Tool(BoosterKind.Hammer, reel);
                while (game.Busy) yield return null;
            }
            var flower = recorder.Record(() => recorder.Tool(BoosterKind.Hammer, reel),
                step => step.petalChanges?.FirstOrDefault(change => change.placed && change.sourceId == reel.id)?.time,
                "Reel-PetalsInFlight", -.025f, draws =>
                    draws.Any(d => d.order == 12 && d.key == "blossomPetal" && d.alpha > .3f) &&
                    draws.Any(d => d.order == 12 && d.key == "reelPollen" && d.alpha > .2f) &&
                    draws.Any(d => d.order == 11 && d.key == "blossomPetal") &&
                    draws.Any(d => d.order == 8 && IsReelCaseFragment(d)) &&
                    draws.Count(d => IsReleasedReelHead(d) && d.pieceId == reel.id) == 1 &&
                    draws.Any(d => IsReleasedReelHead(d) && d.pieceId == reel.id && d.sx < 0 &&
                        Mathf.Abs(d.x - reel.x + 1) < .02f && Mathf.Abs(d.y - reel.y) < .02f && ReelHeadHasUniformScale(d)) &&
                    draws.All(d => !IsReelCase(d, reel)),
                ("Reel-LaneImpact", .28f, draws => draws.Count(d => d.key == "petalBed") >= 3 &&
                    draws.Any(d => d.order == 7 && d.key == "blossomPetal") &&
                    draws.All(d => !IsReelCase(d, reel))));
            while (flower.MoveNext()) yield return null;
            var bed = recorder.Still("Reel-PetalBeds", draws => game.Model.Petals.Count > 0 &&
                draws.Count(IsSettledPetalBed) == game.Model.Petals.Count && draws.All(d => d.key != "petalBedGlint"));
            while (bed.MoveNext()) yield return null;

            if (game.Model.Level.chapterFourReferenceVersion != 1) yield break;
            var fresh = recorder.Load(182);
            while (fresh.MoveNext()) yield return null;
            var move = RecordedSwap(game.Model,8,8,8,9);
            const float waveSampleOffset = .23f;
            float firstPlanting = 0;
            var wave = recorder.Record(() => Require(game.ReviewReplayMove(move,out string reason),reason),
                step =>
                {
                    var firstBed = step.petalChanges?.Where(c => c.placed).OrderBy(c => c.time).FirstOrDefault();
                    if (firstBed == null) return null;
                    return firstPlanting = firstBed.time;
                },
                "Reel-LessonWave", waveSampleOffset, draws => draws.Count(d => d.key == "petalBed") >= 12 &&
                    ReelGlintsFollowPlanting(draws, recorder.SelectedPhase, firstPlanting + waveSampleOffset) &&
                    draws.Count(IsReelReviewFragment) <= 100 &&
                    draws.Count(IsReleasedReelHead) == 3 &&
                    draws.Count(d => IsReleasedReelHead(d) && d.x < 2 && ReelHeadHasUniformScale(d)) == 3 &&
                    draws.Where(IsReleasedReelHead)
                        .Select(d => d.pieceId).Distinct().Count() == 3);
            while (wave.MoveNext()) yield return null;
            float quietBoardAt = game.VerificationPlaybackClock + .9f;
            while (game.VerificationPlaybackClock < quietBoardAt) yield return null;
            var settled = recorder.Still("Reel-LessonSettled", draws => game.Model.Moves == 39 &&
                game.Model.Goals["crate"] == 24 && game.Model.Goals["petal"] == 24 &&
                draws.Count(IsSettledPetalBed) == 24 && draws.All(d => d.key != "petalBedGlint"));
            while (settled.MoveNext()) yield return null;
            CheckPetalGoalArt(game);
            recorder.CheckPhotographedPetalBeds("Reel-LessonSettled.png");

            // Expose an actual planted cell and an unplanted control on the same board.
            const int bedX = 3, controlX = 8, testRow = 8;
            var checkpoint = game.Model.Checkpoint();
            Require(game.Model.At(bedX, testRow)?.family == "gem" && game.Model.At(controlX, testRow)?.family == "gem",
                "The floor fixture needs the covered bed and its bare-floor control.");
            checkpoint.board.pieces = checkpoint.board.pieces.Where(p => p.y != testRow || (p.x != bedX && p.x != controlX)).ToArray();
            game.pendingCheckpoint = checkpoint;
            var exposed = recorder.Load(182);
            while (exposed.MoveNext()) yield return null;
            var plate = recorder.Still("Reel-PetalBedExposed", draws =>
                game.Model.At(bedX, testRow) == null && game.Model.At(controlX, testRow) == null &&
                draws.Count(IsSettledPetalBed) == 24 && draws.All(d => d.key != "petalBedGlint"));
            while (plate.MoveNext()) yield return null;
            recorder.CheckPhotographedPetalBeds("Reel-PetalBedExposed.png", (bedX, testRow), (controlX, testRow));

            var lesson = recorder.Load(181);
            while (lesson.MoveNext()) yield return null;
            var upwardReels = game.Model.Pieces.Values.Where(p => p.IsAnchor && p.family == "blossomreel" &&
                !p.horizontal && !p.reverse).ToDictionary(p => p.id);
            var lessonSwap = RecordedSwap(game.Model, 3, 2, 4, 2);
            Damage[] windingHits = null;
            var guide = recorder.Record(() => Require(game.ReviewReplayMove(lessonSwap, out string reason), reason),
                step =>
                {
                    windingHits = step.damage.Where(d => upwardReels.ContainsKey(d.id)).GroupBy(d => d.id)
                        .FirstOrDefault(hits => hits.Count() >= 2 && hits.All(d => d.beforeHP > d.afterHP && d.afterHP > 1) &&
                            hits.Select(d => d.time).Distinct().Count() == 1)?.ToArray();
                    return windingHits?.Last().time;
                },
                "Reel-VerticalWinding", .075f, draws =>
                {
                    var first = windingHits[0];
                    int afterLength = windingHits.Last().afterHP;
                    float headOffset = Mathf.Lerp(first.beforeHP - 1, afterLength - 1, Mathf.SmoothStep(0, 1, .075f / .16f));
                    Debug.Log($"CHAPTER4_REEL_WIND level=181 hits={windingHits.Length} length={first.beforeHP}->{afterLength} sample={headOffset:F3}");
                    return ReelIsWinding(draws, upwardReels[first.id], first.beforeHP, headOffset);
                },
                ("Reel-VerticalRetracted", .20f, draws => ReelHasRetracted(draws, upwardReels[windingHits[0].id], windingHits.Last().afterHP)));
            while (guide.MoveNext()) yield return null;
            Require(game.Model.Moves == 24 && game.Model.Goals["petal"] == 0,
                "The first vertical Reel tutorial move must spend one move and wind an intact Reel.");

            var downwardLevel = recorder.Load(183);
            while (downwardLevel.MoveNext()) yield return null;
            var downward = game.Model.Pieces.Values.Where(p => p.IsAnchor && p.family == "blossomreel" &&
                !p.horizontal && p.reverse).OrderBy(p => p.x).First();
            int downwardLength = downward.hp;
            var windDown = recorder.Record(() => recorder.Tool(BoosterKind.Hammer, downward),
                step => step.damage.Find(d => d.id == downward.id && d.afterHP == downwardLength - 1)?.time,
                "Reel-DownwardWinding", .075f, draws => ReelIsWinding(draws, downward, downwardLength));
            while (windDown.MoveNext()) yield return null;
        }

        static bool IsReelCase(DrawSprite draw, Piece reel) =>
            draw.pieceId == reel.id && draw.order == 10 && draw.key == "blossomreel";

        static bool IsSettledPetalBed(DrawSprite draw) => draw.key == "petalBed" && draw.order == 6 && draw.masked &&
            Mathf.Abs(draw.alpha - 1) < .001f && Mathf.Abs(Mathf.Abs(draw.sx) - 1) < .001f && Mathf.Abs(draw.sy - 1) < .001f;

        static void CheckPetalGoalArt(GameplayScreen game)
        {
            var painted = Resources.Load<Sprite>("HOTR_ChapterFourPaint/petal");
            var hud = game.GetComponent<GameplayHUD>();
            var artwork = hud.GetComponentsInChildren<UnityEngine.UI.Image>().Single(image =>
                image.name == "petal" && image.transform.parent.parent.name == "Goal petal");
            var count = hud.GetComponentsInChildren<UnityEngine.UI.Text>().Single(label =>
                label.name == "HUD goal-count" && label.transform.parent.name == "Goal petal");
            var previewArt = new List<UnityEngine.Object>();
            try
            {
                Require(artwork.isActiveAndEnabled && artwork.sprite == painted && count.text == "24" &&
                    ChapterThreeAssets().GoalSprite(game.Model.Level, "petal", previewArt) == painted,
                    "The live level 182 HUD and pre-level target must use the painted petal objective.");
                Debug.Log($"CHAPTER4_PETAL_GOAL_ART liveHud={artwork.sprite.name} preLevel={painted.name} count={count.text}");
            }
            finally
            {
                foreach (var sprite in previewArt) UnityEngine.Object.DestroyImmediate(sprite);
            }
        }

        static bool ReelGlintsFollowPlanting(List<DrawSprite> draws, BoardStep step, float sample)
        {
            var planted = new HashSet<(int x, int y)>(step.petalChanges.Where(change => change.placed &&
                sample >= change.time && sample - change.time < .18f).Select(change => (change.x, change.y)));
            var glints = draws.Where(d => d.key == "petalBedGlint").ToArray();
            return glints.Length == planted.Count && glints.Any(d => d.alpha > .40f) && glints.All(d =>
                d.order == 7 && d.masked && d.alpha > 0 && planted.Remove((Mathf.RoundToInt(d.x), Mathf.RoundToInt(d.y))));
        }

        static bool IsReleasedReelHead(DrawSprite draw) => draw.order == 49 && draw.key == "blossomreelTip";

        static bool ReelHeadHasUniformScale(DrawSprite draw) =>
            Mathf.Abs(Mathf.Abs(draw.sx) - draw.sy) < .001f;

        static bool IsReelCaseFragment(DrawSprite draw) => draw.key == "woodSplinter" || draw.key == "brassChip";

        static bool IsReelReviewFragment(DrawSprite draw) => draw.order >= 46 && draw.order <= 48 ||
            draw.order == 8 && IsReelCaseFragment(draw) || draw.order >= 7 && draw.order <= 12 &&
            (draw.key == "blossomPetal" || draw.key == "blossomLeaf" || draw.key == "reelPollen");

        static float ReelLaneOffset(DrawSprite draw, Piece reel) =>
            (reel.horizontal ? draw.x - reel.x : draw.y - reel.y) * (reel.reverse ? -1 : 1);

        static bool ReelHeadFollowsLane(DrawSprite draw, Piece reel) =>
            draw.pieceId == reel.id && draw.order == 10 && draw.key == "blossomreelTip" &&
            Mathf.Abs(draw.sx - (reel.reverse ? -1 : 1)) < .001f && Mathf.Abs(draw.sy - 1) < .001f &&
            Mathf.Abs(draw.angle - (reel.horizontal ? 0 : 90)) < .001f &&
            Mathf.Abs(reel.horizontal ? draw.y - reel.y : draw.x - reel.x) < .001f;

        static bool ReelIsWinding(List<DrawSprite> draws, Piece reel, int previousLength, float? expectedOffset = null)
        {
            var head = draws.SingleOrDefault(d => ReelHeadFollowsLane(d, reel));
            var spring = draws.SingleOrDefault(d => d.pieceId == reel.id && d.order == 10 &&
                d.key == "blossomreelMiddle" && Mathf.Abs(d.sx) > 0 && Mathf.Abs(d.sx) < 1);
            if (head == null || spring == null) return false;
            float headOffset = ReelLaneOffset(head, reel);
            float springEnd = ReelLaneOffset(spring, reel) + .5f * Mathf.Abs(spring.sx);
            bool headIsRetracting = expectedOffset.HasValue ? Mathf.Abs(headOffset - expectedOffset.Value) < .01f :
                headOffset > previousLength - 2 && headOffset < previousLength - 1;
            return headIsRetracting &&
                Mathf.Abs(headOffset - .5f * Mathf.Abs(head.sx) - springEnd) < .005f &&
                draws.Any(d => IsReelCase(d, reel) && d.x == reel.x && d.y == reel.y && Mathf.Abs(d.sx) == 1 &&
                    Mathf.Abs(d.angle - (reel.horizontal ? 0 : 90)) > .5f) &&
                draws.Any(d => d.pieceId == reel.id && d.key == "collectionGlint" && d.alpha > .05f) &&
                draws.All(d => d.order != 8 || !IsReelCaseFragment(d) || Mathf.Abs(d.x - reel.x) > previousLength ||
                    Mathf.Abs(d.y - reel.y) > previousLength);
        }

        static bool ReelHasRetracted(List<DrawSprite> draws, Piece reel, int length) =>
            draws.Count(d => d.pieceId == reel.id && d.order == 10 && d.key.StartsWith("blossomreel", StringComparison.Ordinal)) == length &&
            draws.Count(d => ReelHeadFollowsLane(d, reel) && Mathf.Abs(ReelLaneOffset(d, reel) - (length - 1)) < .001f) == 1;

        static IEnumerator RecordWatchLantern(ChapterFourEffectRecorder recorder)
        {
            CheckLanternSharedHoldRendering();
            var game = recorder.Game;
            var load = recorder.Load(185);
            while (load.MoveNext()) yield return null;
            bool recorded = game.Model.Level.chapterFourReferenceVersion == 1;
            if (!game.Model.Pieces.Values.Any(game.Model.WatchLanternLocksPower))
            {
                var ready = recorder.Still("Lantern-Ready", draws =>
                    draws.Count(d => d.key == "watchlantern_2") == 3 &&
                    draws.All(d => d.key != "watchlanternHolding" && !IsLanternCaptureVisual(d)));
                while (ready.MoveNext()) yield return null;
                var central = game.Model.Pieces.Values.Single(p => p.family == "watchlantern" && p.x == 4);
                var match = RecordedSwap(game.Model,5,7,5,8);
                var fall = recorder.Record(() => Require(game.ReviewReplayMove(match, out string error), error),
                    step => LanternFallSample(step, central.id), "Lantern-Falling", 0, draws =>
                    {
                        var body = draws.FirstOrDefault(d => d.pieceId == central.id && d.key == "watchlantern_2");
                        if (body == null) return false;
                        return draws.Any(d => d.key == "lanternTether" && d.order == 11 && d.alpha > .9f &&
                            Mathf.Abs(d.angle - 90) < 1 && Mathf.Abs(d.x - body.x) < .02f &&
                            Mathf.Abs(d.y - body.y - .43f) < .02f);
                    }, ("Lantern-CatchFlash", .069f, draws =>
                        draws.Any(d => d.key == "lanternCaptureBeam" && d.masked && d.order == 8 && d.alpha > .15f &&
                            Mathf.Abs(d.x - 4.5f) < .25f && Mathf.Abs(d.y - 8) < .2f) &&
                        draws.Any(d => d.key == "lanternHeldLight" && d.masked && d.order == 8 && d.alpha > .15f &&
                            Mathf.Abs(d.x - 5) < .15f && Mathf.Abs(d.y - 7.72f) < .2f)));
                while (fall.MoveNext()) yield return null;
            }
            var held = game.Model.Pieces.Values.First(game.Model.WatchLanternLocksPower);
            var lantern = game.Model.Pieces.Values.First(p => p.family == "watchlantern" && p.hp == 2 &&
                Math.Abs(p.x - held.x) + Math.Abs(p.y - held.y) == 1);
            float quietLockAt = game.VerificationPlaybackClock + .25f;
            while (game.VerificationPlaybackClock < quietLockAt) yield return null;
            var locked = recorder.Still("Lantern-HeldInLight",
                draws => draws.Any(d => d.pieceId == lantern.id && d.key == "watchlantern_2") &&
                    draws.Any(d => d.key == "watchlanternHolding") && LanternReviewHeldPose(draws, held) &&
                    draws.Count(d => IsLanternPool(d, held)) == 1 &&
                    draws.Any(d => d.key == "lanternCaptureBeam" && d.masked && d.order == 8 && d.alpha > .15f) &&
                    NoLanternMetalIndicators(draws) &&
                    (!recorded || draws.Any(d => d.key == "lanternThreshold" && d.x == lantern.x - 1 && d.y == lantern.y)));
            while (locked.MoveNext()) yield return null;
            var lights = UnityEngine.Object.FindObjectsOfType<SpriteRenderer>().Where(renderer =>
                renderer.enabled && !renderer.forceRenderingOff && renderer.sprite &&
                (renderer.sprite.name == "lanternCaptureBeam" || renderer.sprite.name == "lanternHeldLight")).ToArray();
            Require(lights.Any(r => r.sprite.name == "lanternCaptureBeam") && lights.Any(r => r.sprite.name == "lanternHeldLight"),
                "The held board must render both the beam and the pool through the board mask.");
            // A firing Rocket crosses this row on release. Isolate the Lantern light on the same board.
            float previousSpeed = game.playbackSpeed;
            try
            {
                game.playbackSpeed = 0;
                foreach (var light in lights) light.forceRenderingOff = true;
                var control = CapturePlate("Lantern-HoldControl.png");
                while (control.MoveNext()) yield return null;
            }
            finally
            {
                foreach (var light in lights) light.forceRenderingOff = false;
                game.playbackSpeed = previousSpeed;
            }
            recorder.CheckPhotographedLanternCapture("Lantern-HeldInLight.png", "Lantern-HoldControl.png", held, lantern);
            Action stun = () => recorder.Tool(BoosterKind.Hammer, lantern);
            if (recorded)
            {
                var rocket = RecordedSwap(game.Model,2,7,2,8);
                stun = () => Require(game.ReviewReplayMove(rocket,out string error),error);
            }
            var dark = recorder.Record(stun,
                step => step.damage.Find(d => d.id == lantern.id && d.afterHP == 1)?.time,
                "Lantern-Discharging", .065f, draws => draws.Any(d => d.pieceId == lantern.id && d.key == "watchlantern_1") &&
                    NoLanternMetalIndicators(draws) && LanternReviewLowering(draws, held) &&
                    draws.Count(d => IsLanternPool(d, held)) == 1 &&
                    draws.Count(d => d.key == "reelPollen" && d.order == 13) == 5 &&
                    Chips(draws, "lanternBronze") == 0 && Chips(draws, "lanternGlass") == 0,
                ("Lantern-Stunned", .31f, draws => draws.Any(d => d.pieceId == lantern.id && d.key == "watchlantern_1") &&
                    NoLanternMetalIndicators(draws) && LanternReviewRestingPose(draws, held, game.VerificationPlaybackClock) &&
                    draws.All(d => !IsLanternCaptureVisual(d)) &&
                    Chips(draws, "lanternBronze") == 0 && Chips(draws, "lanternGlass") == 0));
            while (dark.MoveNext()) yield return null;

            if (recorded)
            {
                var afterStun = FindLanternMove(game.Model, (after, turn) => turn.steps.Any(s =>
                    s.kind == "lanternRelight" && s.damage.Any(d => d.id == lantern.id)) &&
                    after.Pieces.Values.Any(p => p.id == held.id && after.WatchLanternLocksPower(p)));
                var relit = recorder.Record(() => Require(game.ReviewReplayMove(afterStun, out string error), error),
                    step => step.damage.Find(d => d.id == lantern.id && d.afterHP > d.beforeHP)?.time,
                    "Lantern-Relit", .12f, draws => draws.Any(d => d.pieceId == lantern.id && d.key == "watchlantern_2") &&
                        draws.Any(d => d.key == "watchlanternHolding") && draws.Any(d => IsLanternPool(d, held)) &&
                        draws.Any(d => d.key == "lanternCaptureBeam" && d.masked && d.order == 8 && d.alpha > .15f));
                while (relit.MoveNext()) yield return null;
            }
            recorder.WatchDelivery(lantern.id);
            for (int i = 0; i < 25 && recorder.SelectedPhase == null; i++)
            {
                var current = game.Model.Pieces.Values.Single(p => p.id == lantern.id);
                var support = game.Model.At(current.x, current.y - 1);
                Require(support != null, "The disabled Lantern had no support to clear.");
                recorder.Tool(BoosterKind.Hammer, support);
                while (game.Busy && recorder.SelectedPhase == null) yield return null;
            }
            var exit = recorder.CaptureSelected("Lantern-Delivered", .15f,
                draws => draws.All(d => d.pieceId != lantern.id) &&
                    Chips(draws, "brassChip") + Chips(draws, "lanternBronze") >= 7 && Chips(draws, "lanternGlass") >= 3);
            while (exit.MoveNext()) yield return null;
        }

        static bool IsLanternCaptureVisual(DrawSprite draw) =>
            draw.key == "lanternCaptureBeam" || draw.key == "lanternHeldLight";

        static bool NoLanternMetalIndicators(IEnumerable<DrawSprite> draws) =>
            draws.All(d => d.key != "watchlanternLock" && d.key != "lanternHoldAura");

        static bool IsLanternPool(DrawSprite draw, Piece power) => draw.key == "lanternHeldLight" &&
            draw.masked && draw.order == 8 && draw.alpha > 0 && Mathf.Abs(draw.x - power.x) < .04f &&
            Mathf.Abs(draw.y - (power.y - .28f)) < .04f;

        static DrawSprite LanternReviewBody(IEnumerable<DrawSprite> draws, Piece power) =>
            draws.SingleOrDefault(d => d.bank == "body" && d.key == "powerIdle" + power.power &&
                d.pieceId == power.id && d.order == 10);

        static float LanternReviewNormalScale(Piece power) => BoardPresentation.PowerDisplayScale(BoardPresentation.PowerAtlas(power.power));

        static bool LanternReviewHeldPose(IEnumerable<DrawSprite> draws, Piece power, bool reducedMotion = false)
        {
            var body = LanternReviewBody(draws, power);
            float normalScale = LanternReviewNormalScale(power);
            return body != null && Mathf.Abs(body.x - power.x) < .02f && Mathf.Abs(body.y - power.y - .105f) < .015f &&
                Mathf.Abs(body.sx - .90f * normalScale) < .015f && Mathf.Abs(body.sy - .90f * normalScale) < .015f &&
                Mathf.Abs(body.angle - (reducedMotion ? 0f : -7f)) < .1f && body.blue < .98f;
        }

        static bool LanternReviewLowering(IEnumerable<DrawSprite> draws, Piece power)
        {
            var body = LanternReviewBody(draws, power);
            return body != null && body.y > power.y + .008f && body.y < power.y + .104f &&
                Mathf.Abs(body.angle) > .1f && Mathf.Abs(body.angle) < 7f;
        }

        static bool LanternReviewRestingPose(IEnumerable<DrawSprite> draws, Piece power, float playbackClock)
        {
            var body = LanternReviewBody(draws, power);
            if (body == null) return false;
            var baseline = new BoardPresentation { columns = 9, rows = 11 };
            var freelyMoving = LanternReviewBody(baseline.Sample(null, new BoardSnapshot { pieces = new[] { power } }, playbackClock, 0), power);
            bool restored = freelyMoving != null && Mathf.Abs(body.x - freelyMoving.x) < .02f && Mathf.Abs(body.y - freelyMoving.y) < .02f &&
                Mathf.Abs(body.sx - freelyMoving.sx) < .015f && Mathf.Abs(body.sy - freelyMoving.sy) < .015f &&
                Mathf.Abs(body.angle - freelyMoving.angle) < .1f && body.blue > .98f;
            if (!restored)
                Debug.Log($"CHAPTER4_RELEASE_POSE_MISMATCH time={playbackClock:F3} age={body.age:F3} at={body.x:F3},{body.y:F3} scale={body.sx:F3},{body.sy:F3} angle={body.angle:F2} blue={body.blue:F2} freeScale={freelyMoving?.sx:F3},{freelyMoving?.sy:F3}");
            return restored;
        }

        static void CheckLanternSharedHoldRendering()
        {
            var left = new Piece { id = 1, family = "watchlantern", x = 1, y = 1, hp = 2 };
            var right = new Piece { id = 2, family = "watchlantern", x = 3, y = 1, hp = 2 };
            var power = new Piece { id = 3, family = "power", power = 4, x = 2, y = 1, hp = 1 };
            var before = new BoardSnapshot { pieces = new[] { left, power, right } };
            var presentation = new BoardPresentation { columns = 5, rows = 3 };
            var held = presentation.Sample(null, before, 0, 0);
            Require(held.Count(d => d.key == "watchlanternHolding") == 2 && held.Count(d => d.key == "lanternCaptureBeam") == 2 &&
                LanternReviewHeldPose(held, power) && held.Count(d => IsLanternPool(d, power)) == 1 && NoLanternMetalIndicators(held),
                "Two Lanterns holding the same power must share one suspended pose and one pool of light.");
            foreach (int kind in new[] { 4, 5, 7, 11, 16, 21 })
            {
                var testPower = power.Copy();
                testPower.power = kind;
                var snapshot = new BoardSnapshot { pieces = new[] { left, testPower, right } };
                var view = new BoardPresentation { columns = 5, rows = 3 };
                var firstPose = LanternReviewBody(view.Sample(null, snapshot, 0, 0), testPower);
                var laterPose = LanternReviewBody(view.Sample(null, snapshot, .75f, 0), testPower);
                Require(firstPose != null && laterPose != null && Mathf.Abs(firstPose.x - laterPose.x) < .001f &&
                    Mathf.Abs(firstPose.y - laterPose.y) < .001f && Mathf.Abs(firstPose.sx - laterPose.sx) < .001f &&
                    Mathf.Abs(firstPose.sy - laterPose.sy) < .001f && Mathf.Abs(firstPose.angle - laterPose.angle) < .01f,
                    "The Watch Lantern must hold refreshed power " + kind + " still between animation frames.");
            }

            var darkLeft = left.Copy();
            darkLeft.hp = 1;
            var hit = new Damage { id = left.id, x = left.x, y = left.y, family = left.family, beforeHP = 2, afterHP = 1, time = .1f };
            var first = new BoardStep { kind = "power", duration = .76f, before = before,
                after = new BoardSnapshot { pieces = new[] { darkLeft, power, right } } };
            first.damage.Add(hit);
            presentation.Add(first, 1);
            var oneRemains = presentation.Sample(first, before, 1.165f, 1);
            Require(oneRemains.Count(d => d.key == "watchlanternHolding") == 1 && LanternReviewHeldPose(oneRemains, power) &&
                oneRemains.Count(d => IsLanternPool(d, power)) == 1,
                "The power must stay suspended without a second pool while another Lantern holds it.");
            var oneSettled = presentation.Sample(first, before, 1.32f, 1);
            Require(oneSettled.Count(d => d.key == "lanternCaptureBeam") == 1 && LanternReviewHeldPose(oneSettled, power),
                "Only the surviving Lantern should contribute a beam after partial release settles.");

            var darkRight = right.Copy();
            darkRight.hp = 1;
            var simultaneous = new BoardStep { kind = "power", duration = .76f, before = before,
                after = new BoardSnapshot { pieces = new[] { darkLeft, power, darkRight } } };
            simultaneous.damage.Add(hit);
            simultaneous.damage.Add(new Damage { id = right.id, x = right.x, y = right.y, family = right.family,
                beforeHP = 2, afterHP = 1, time = hit.time });
            presentation.ClearPlayback();
            presentation.Add(simultaneous, 3);
            var bothRelease = presentation.Sample(simultaneous, before, 3.165f, 3);
            Require(NoLanternMetalIndicators(bothRelease) && LanternReviewLowering(bothRelease, power) &&
                bothRelease.Count(d => IsLanternPool(d, power)) == 1,
                "Simultaneous hits must lower the power and fade one pool of light.");
            var bothSettled = presentation.Sample(simultaneous, before, 3.41f, 3);
            Require(bothSettled.All(d => !IsLanternCaptureVisual(d)) && LanternReviewRestingPose(bothSettled, power, 3.41f),
                "Once release ends, the power must return to the ordinary pose and all capture light must clear.");

            var reduced = new BoardPresentation { columns = 5, rows = 3 };
            var reducedMotion = typeof(BoardPresentation).GetField("ChapterFourReducedMotion", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(reducedMotion != null, "Reduced Motion flag unavailable on the Watch Lantern presentation.");
            reducedMotion.SetValue(reduced, true);
            var reducedHeld = reduced.Sample(null, before, 0, 0);
            var reducedLater = reduced.Sample(null, before, 1, 0);
            Require(LanternReviewHeldPose(reducedHeld, power, reducedMotion: true) && LanternReviewHeldPose(reducedLater, power, reducedMotion: true) &&
                reducedHeld.Count(d => IsLanternPool(d, power)) == 1 && reducedHeld.Count(d => d.key == "lanternCaptureBeam") == 2,
                "Reduced Motion must communicate a static held pose through both the body and the light.");
            reduced.Add(simultaneous, 3);
            var reducedRelease = reduced.Sample(simultaneous, before, 3.165f, 3);
            Require(reducedRelease.All(d => !IsLanternCaptureVisual(d)) && LanternReviewRestingPose(reducedRelease, power, 3.165f),
                "Reduced Motion must restore the ordinary pose immediately on release.");
            Debug.Log("CHAPTER4_WATCH_LANTERN_SHARED_HOLD horizontal Rocket, one suspension, single simultaneous discharge, distinct Reduced Motion pose");
        }

        static float? LanternFallSample(BoardStep step, int lanternId)
        {
            if (step.kind != "gravity" && step.kind != "powerFall") return null;
            var motion = step.motion.Find(m => m.id == lanternId && m.toY < m.fromY);
            if (motion == null) return null;
            var leg = motion.path?.FirstOrDefault(l => l.toY < l.fromY && l.delay + l.seconds > 0);
            float start = leg?.delay ?? motion.delay;
            float end = Mathf.Min(start + (leg?.seconds ?? motion.seconds), step.duration);
            float sample = Mathf.Lerp(Mathf.Max(0, start), end, .55f);
            return sample >= 0 && sample < step.duration && TileFall.Moving(motion, sample) ? sample : (float?)null;
        }

        static ReplayMove RecordedSwap(BoardModel board,int ax,int ay,int bx,int by)
        {
            var copy = BoardModel.FromCheckpoint(board.Level,board.Checkpoint());
            Require(copy.Swap(ax,ay,bx,by).accepted, "Recorded tutorial swap must be legal on the authored board");
            return new ReplayMove {kind="swap", ax=ax, ay=ay, bx=bx, by=by,
                before=CampaignReplayRules.Fingerprint(board), after=CampaignReplayRules.Fingerprint(copy)};
        }

        static IEnumerator RecordJewelLockers(ChapterFourEffectRecorder recorder)
        {
            var game = recorder.Game;
            var level = JsonUtility.FromJson<LevelData>(game.uiAssets.boards.levels[189].text);
            game.pendingCheckpoint = Locker190ReleaseCheckpoint(level,out var target);
            var load = recorder.Load(190);
            while (load.MoveNext()) yield return null;
            var waiting = recorder.Still("Locker-BeforeLastJewel", draws =>
                game.Model.Goals["lockergem"] == 1 && draws.Count(d => d.key == "locker" && d.order == 10) == 9);
            while (waiting.MoveNext()) yield return null;
            var clear = recorder.Record(() => recorder.Tool(BoosterKind.Hammer,game.Model.At(target.x,target.y)),
                step => step.damage.FindLast(d => d.family=="locker" && d.afterHP==0)?.time,
                "Locker-BankBreaks", .19f, draws => Chips(draws,"lockerBrass") >= 4 &&
                    Chips(draws,"lockerWood") >= 4 && Chips(draws,"lockerEnamel") >= 4);
            while (clear.MoveNext()) yield return null;
            Require(game.Model.Goals["lockergem"]==0 && game.Model.Goals["watchlantern"]==0 && game.Model.Status=="Won",
                "All three Lanterns must drop through the cleared Locker bank");
        }

        static ReplayMove FindLanternMove(BoardModel board, Func<BoardModel, TurnResult, bool> matches)
        {
            var checkpoint = board.Checkpoint();
            foreach (var swap in board.LegalSwaps())
            {
                var copy = BoardModel.FromCheckpoint(board.Level, checkpoint);
                var a = swap[0]; var b = swap[1];
                var turn = copy.Swap(a.x,a.y,b.x,b.y);
                if (!turn.accepted || !matches(copy,turn)) continue;
                return new ReplayMove { kind="swap", before=CampaignReplayRules.Fingerprint(board),
                    after=CampaignReplayRules.Fingerprint(copy), ax=a.x, ay=a.y, bx=b.x, by=b.y };
            }
            throw new InvalidOperationException("No legal swap produced the recorded Lantern state.");
        }

        static int Chips(IEnumerable<DrawSprite> draws, string art) =>
            draws.Count(draw => draw.key == art && draw.order >= 46 && draw.order <= 47 && draw.alpha > .4f);

        sealed class ChapterFourEffectRecorder
        {
            readonly FieldInfo clock = LiveField("clock"), presentation = LiveField("presentation");
            readonly EffectFrameReport report;
            Func<BoardStep, float?> select;
            float startTime, eventTime;
            public GameplayScreen Game { get; }
            public BoardStep SelectedPhase { get; private set; }
            public bool FollowAcrossPhaseBoundary { get; set; }
            public Func<List<DrawSprite>, int> CountFragments { get; set; }

            public ChapterFourEffectRecorder(GameplayScreen game, EffectFrameReport report)
            {
                Game = game;
                this.report = report;
                Game.StepStarted += SelectPhase;
            }

            static FieldInfo LiveField(string name) => typeof(GameplayScreen).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)
                ?? throw new InvalidOperationException("Missing live capture field " + name);

            public IEnumerator Load(int number)
            {
                captureDeadline = EditorApplication.timeSinceStartup + 100;
                Game.playbackSpeed = 8;
                Game.Load(number - 1);
                while (!Game.InitializationComplete || Game.Busy) yield return null;
                Require(Game.Model.Level.globalLevel == number, "The requested Chapter 4 level did not load.");
            }

            public void Tool(BoosterKind kind, Piece target)
            {
                int stock = Game.SharedToolInventory.Count(kind);
                Game.ReviewInputBlocked = false;
                Require(Game.CanAct, "The live board could not accept the impact fixture.");
                Game.UseBooster(kind, target.x, target.y);
                Game.ReviewInputBlocked = true;
                Require(Game.SharedToolInventory.Count(kind) == stock - 1, "The live board did not accept the tool exactly once.");
            }

            void SelectPhase(BoardStep phase)
            {
                float? selected = select?.Invoke(phase);
                if (!selected.HasValue) return;
                select = null;
                SelectedPhase = phase;
                eventTime = selected.Value;
                startTime = Game.VerificationPlaybackClock - Game.VerificationPlaybackAge;
                Game.playbackSpeed = 0;
            }

            public IEnumerator Record(Action command, Func<BoardStep, float?> when, string name, float offset,
                Func<List<DrawSprite>, bool> validate,
                params (string name, float offset, Func<List<DrawSprite>, bool> validate)[] additional)
            {
                select = when;
                command();
                while (Game.Busy && SelectedPhase == null) yield return null;
                var capture = CaptureSelected(name, offset, validate, additional);
                while (capture.MoveNext()) yield return null;
            }

            public void WatchDelivery(int id) => select = step => step.removed.Find(r => r.piece.id == id && r.cause == "delivery")?.time;

            public IEnumerator CaptureSelected(string name, float offset, Func<List<DrawSprite>, bool> validate,
                params (string name, float offset, Func<List<DrawSprite>, bool> validate)[] additional)
            {
                Require(SelectedPhase != null, "Gameplay did not produce the capture event for " + name);
                var first = SampleEvent(name,offset,validate);
                while (first.MoveNext()) yield return null;
                bool staircase = name == "Trellis-StepShatter";
                if (staircase) CheckFrostWaveCounter();
                foreach (var frame in additional)
                {
                    var sample = SampleEvent(frame.name, frame.offset, frame.validate);
                    while (sample.MoveNext()) yield return null;
                    if (staircase) CheckFrostWaveCounter();
                }
                if (name == "FrostPayload-StillCovered")
                {
                    int opening = SelectedPhase.before.goals.Single(g => g.family == "frosttrellis").count;
                    var panes = SelectedPhase.removed.Where(IsFrostPaneRemoval)
                        .Select(r => r.time).OrderBy(time => time).ToArray();
                    Require(panes.Length == opening && panes.Length > 1, "The embedded Frost fixture must shatter all panes.");
                    float span = panes[panes.Length - 1] - panes[0];
                    Require(span >= .50f && span <= .75f, "The embedded Frost fixture must shatter on a staggered timeline.");
                    Debug.Log($"CHAPTER4_FROST_WAVE level=169 panes={panes.Length} span={span:F3}");
                    CheckFrostGoalCounter(opening - panes.Count(time => time <= Game.VerificationPlaybackAge));
                    float[] waves = panes.Distinct().ToArray();
                    float middle = (waves[waves.Length / 2 - 1] + waves[waves.Length / 2]) * .5f;
                    int remaining = opening - panes.Count(time => time <= middle);
                    Require(remaining > 0 && remaining < opening, "The selected Frost sample must contain broken and covered panes.");
                    var counting = SampleEvent("FrostPayload-GoalCounting", middle - eventTime, draws =>
                        draws.Count(draw => draw.key.StartsWith("frostPanel_", StringComparison.Ordinal)) == remaining &&
                        draws.Any(draw => draw.key == "frostFractureFlash") &&
                        FrostDebrisIsCompact(draws, .70f, 23));
                    while (counting.MoveNext()) yield return null;
                    CheckFrostGoalCounter(remaining);
                    var late = SampleEvent("FrostPayload-GoalSettled", panes[panes.Length - 1] + .02f - eventTime,
                        draws => FrostDebrisIsCompact(draws, .70f, 23));
                    while (late.MoveNext()) yield return null;
                    Require(SelectedPhase.after.goals.Single(g => g.family == "frosttrellis").count == 0,
                        "The embedded Frost fixture must clear the ice objective.");
                    CheckFrostGoalCounter(0);
                }
                if (Environment.GetEnvironmentVariable("HOTR_CHAPTER4_EFFECT_MOTION") == "1" &&
                    (staircase || name == "Trellis-Shattered" || name == "FrostPayload-StillCovered" ||
                     name == "Reel-Winding" || name == "Reel-LessonWave" || name == "Reel-VerticalWinding" || name == "Lantern-Falling" ||
                     name == "Lantern-Stunned"))
                {
                    var series = CaptureMotionSeries(name);
                    while (series.MoveNext()) yield return null;
                }
                SelectedPhase = null;
                Game.playbackSpeed = 8;
                while (Game.Busy) yield return null;
            }

            IEnumerator SampleEvent(string name,float offset,Func<List<DrawSprite>,bool> validate)
            {
                if(FollowAcrossPhaseBoundary && (SelectedPhase == null || eventTime+offset >= SelectedPhase.duration))
                    return SampleAcrossPhaseBoundary(name, startTime+eventTime+offset, validate);
                float sample = Mathf.Clamp(eventTime + offset, 0, SelectedPhase.duration - .001f);
                clock.SetValue(Game, startTime + sample);
                return Capture(name, validate, sample);
            }

            IEnumerator SampleAcrossPhaseBoundary(string name,float target,Func<List<DrawSprite>,bool> validate)
            {
                // HUD flights can continue through the next refill or into idle.
                // Advance the actual screen so phase handoffs and their history run normally.
                float impact = startTime + eventTime;
                Game.playbackSpeed = .35f;
                while(Game.VerificationPlaybackClock<target) yield return null;
                Game.playbackSpeed=0;
                SelectedPhase=(BoardStep)LiveField("current").GetValue(Game);
                float actual=Game.VerificationPlaybackClock;
                float phaseAge=Game.VerificationPlaybackAge;
                startTime=actual-phaseAge;
                eventTime=impact-startTime;
                var frame=Capture(name,validate,phaseAge);
                while(frame.MoveNext()) yield return null;
                Debug.Log($"EFFECT_ACROSS_PHASE {name} {Game.VerificationPlaybackKind} secondsAfterContact={actual-impact:F3}");
            }

            void CheckFrostWaveCounter()
            {
                int opening = SelectedPhase.before.goals.Single(goal => goal.family == "frosttrellis").count;
                int broken = SelectedPhase.removed.Count(removal => IsFrostPaneRemoval(removal) &&
                    removal.time <= Game.VerificationPlaybackAge);
                CheckFrostGoalCounter(opening - broken);
            }

            void CheckFrostGoalCounter(int count)
            {
                var hud = Game.GetComponent<GameplayHUD>();
                var counter = hud.GetComponentsInChildren<UnityEngine.UI.Text>()
                    .Single(label => label.name == "HUD goal-count" && label.transform.parent.name == "Goal frosttrellis");
                string expected = count == 0 ? "\u2713" : count.ToString();
                Require(counter.text == expected, $"Frost goal HUD at {Game.VerificationPlaybackAge:F3}: expected {expected}, displayed {counter.text}.");
                Debug.Log($"CHAPTER4_FROST_GOAL_HUD age={Game.VerificationPlaybackAge:F3} target={count}");
            }

            IEnumerator CaptureMotionSeries(string name)
            {
                int frames = 17;
                float start = Mathf.Max(0,eventTime - .09f);
                float end = Mathf.Min(SelectedPhase.duration - .001f,eventTime + .67f);
                if (name == "Trellis-StepShatter" || name == "FrostPayload-StillCovered")
                {
                    var times = SelectedPhase.removed.Where(IsFrostPaneRemoval).Select(removal => removal.time).ToArray();
                    start = Mathf.Max(0, times.Min() - .09f);
                    end = Mathf.Min(SelectedPhase.duration - .001f, times.Max() + .48f);
                    frames = name == "Trellis-StepShatter" ? 25 : 29;
                }
                for (int index = 0; index < frames; index++)
                {
                    float sample = Mathf.Lerp(start,end,index / (frames - 1f));
                    clock.SetValue(Game,startTime + sample);
                    var plate = CapturePlate($"{name}-motion-{index:00}.png");
                    while (plate.MoveNext()) yield return null;
                }
                Debug.Log($"CHAPTER4_EFFECT_MOTION {name} frames={frames} start={start:F3} end={end:F3}");
            }

            public IEnumerator Still(string name, Func<List<DrawSprite>, bool> validate) => Capture(name, validate, 0);

            public void CheckPhotographedFrostCorners(string name, IEnumerable<(int x, int y, int dx, int dy)> corners,
                bool bronzeExpected)
            {
                var frame = new Texture2D(2, 2);
                try
                {
                    Require(frame.LoadImage(File.ReadAllBytes(Path.Combine(ScreenshotFolder, name))), "Load live Frost capture");
                    var root = (Transform)LiveField("root").GetValue(Game);
                    var camera = Game.GetComponentInChildren<Camera>();
                    float[] offsets = { .45f, .46f, .47f };
                    int tested = 0;
                    foreach (var corner in corners)
                    {
                        var center = new Vector3(corner.x - (Game.Model.Level.columns - 1) * .5f,
                            corner.y - (Game.Model.Level.rows - 1) * .5f, 0);
                        int bronze = 0;
                        foreach (float dx in offsets)
                            foreach (float dy in offsets)
                            {
                                var sample = camera.WorldToScreenPoint(root.TransformPoint(center +
                                    new Vector3(corner.dx * dx, corner.dy * dy, 0)));
                                Color32 pixel = frame.GetPixel(Mathf.RoundToInt(sample.x), Mathf.RoundToInt(sample.y));
                                if (pixel.r > pixel.g + 8 && pixel.g > pixel.b + 8) bronze++;
                            }
                        Require(bronzeExpected ? bronze >= 3 : bronze == 0,
                            $"Unexpected Frost trim at ({corner.x},{corner.y}) toward ({corner.dx},{corner.dy}) in {name}: {bronze} samples.");
                        tested++;
                    }
                    Require(tested > 0, "Frost corner capture did not test any tiles.");
                    Debug.Log($"CHAPTER4_RENDERED_FROST_CORNERS {tested} bronze={bronzeExpected} in {name}");
                }
                finally { UnityEngine.Object.DestroyImmediate(frame); }
            }

            public void CheckPhotographedLanternCapture(string heldName, string controlName, Piece power, Piece lantern)
            {
                var held = new Texture2D(2, 2);
                var control = new Texture2D(2, 2);
                try
                {
                    Require(held.LoadImage(File.ReadAllBytes(Path.Combine(ScreenshotFolder, heldName))) &&
                        control.LoadImage(File.ReadAllBytes(Path.Combine(ScreenshotFolder, controlName))),
                        "Load the held board and its light-isolation control.");
                    var center = BoardPoint(Game, new Cell(power.x, power.y));
                    float cell = Mathf.Abs(BoardPoint(Game, new Cell(power.x + 1, power.y)).x - center.x);
                    int CountWarmLight(Texture2D frame, Rect area)
                    {
                        int count = 0;
                        for (int y = Mathf.CeilToInt(center.y + area.yMin * cell); y <= center.y + area.yMax * cell; y++)
                            for (int x = Mathf.CeilToInt(center.x + area.xMin * cell); x <= center.x + area.xMax * cell; x++)
                            {
                                Color32 pixel = frame.GetPixel(x, y);
                                if (pixel.r >= 164 && pixel.r >= pixel.g + 3 && pixel.g >= pixel.b + 14) count++;
                            }
                        return count;
                    }
                    var beam = new Rect(lantern.x < power.x ? -.66f : .45f, -.19f, .21f, .34f);
                    var pool = new Rect(-.235f, -.46f, .47f, .174f);
                    int heldBeam = CountWarmLight(held, beam), controlBeam = CountWarmLight(control, beam);
                    int heldPool = CountWarmLight(held, pool), controlPool = CountWarmLight(control, pool);
                    Require(heldBeam >= controlBeam + 8 && heldPool >= controlPool + 8,
                        $"Expected visible light between the cells and beneath the held Rocket. Hold beam/pool {heldBeam}/{heldPool}, control {controlBeam}/{controlPool}.");
                    Debug.Log($"CHAPTER4_RENDERED_LANTERN_CAPTURE heldBeam={heldBeam} heldPool={heldPool} controlBeam={controlBeam} controlPool={controlPool}");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(held);
                    UnityEngine.Object.DestroyImmediate(control);
                }
            }

            public void CheckPhotographedPetalBeds(string name, (int x, int y)? exposed = null, (int x, int y)? control = null)
            {
                var frame = new Texture2D(2,2);
                try
                {
                    Require(frame.LoadImage(File.ReadAllBytes(Path.Combine(ScreenshotFolder,name))), "Load live GameplayScreen capture");
                    var root = (Transform)LiveField("root").GetValue(Game);
                    var camera = Game.GetComponentInChildren<Camera>();
                    int columns = Game.Model.Level.columns, rows = Game.Model.Level.rows;
                    Color32 Pixel(int x, int y, float dx, float dy)
                    {
                        var position = new Vector3(x - (columns - 1) * .5f + dx, y - (rows - 1) * .5f + dy, 0);
                        var sample = camera.WorldToScreenPoint(root.TransformPoint(position));
                        return frame.GetPixel(Mathf.RoundToInt(sample.x), Mathf.RoundToInt(sample.y));
                    }
                    bool WarmPetal(Color32 color) => color.r >= 153 && color.g >= 50 &&
                        color.r > color.g + 32 && color.r > color.b + 31 && Math.Abs(color.g - color.b) < 46;
                    var cornerOffsets = new[] { -.43f, -.36f, -.29f, .29f, .36f, .43f };
                    int VisiblePetals(int x, int y)
                    {
                        int lit = 0;
                        foreach (float dx in cornerOffsets)
                            foreach (float dy in cornerOffsets)
                                if (WarmPetal(Pixel(x, y, dx, dy))) lit++;
                        return lit;
                    }
                    foreach (int key in Game.Model.Petals)
                    {
                        int x = key % columns, y = key / columns;
                        int petals = VisiblePetals(x, y);
                        Require(petals >= 5, $"Petal bed at ({x},{y}) needs painted petals around the gem in {name}, found {petals} samples.");
                    }
                    if (exposed.HasValue && control.HasValue)
                    {
                        var bed = exposed.Value;
                        var blank = control.Value;
                        Require(Game.Model.Petals.Contains(bed.y * columns + bed.x) &&
                            !Game.Model.Petals.Contains(blank.y * columns + blank.x) && VisiblePetals(blank.x, blank.y) == 0,
                            "The exposed petal bed needs a visibly distinct bare floor control.");
                        int petals = 0, shadow = 0, brightest = 0, darkest = 255;
                        var offsets = new[] { -.38f, -.28f, -.19f, -.09f, 0, .09f, .19f, .28f, .38f };
                        foreach (float dx in offsets)
                            foreach (float dy in offsets)
                            {
                                Color32 color = Pixel(bed.x, bed.y, dx, dy);
                                if (WarmPetal(color)) petals++;
                                if (color.r < 133 && color.r > color.g + 17 && color.r > color.b + 11) shadow++;
                                int lightness = (color.r + 2 * color.g + color.b) / 4;
                                brightest = Math.Max(brightest, lightness);
                                darkest = Math.Min(darkest, lightness);
                            }
                        int tonalRange = brightest - darkest;
                        Require(petals >= 12 && shadow >= 15 && tonalRange >= 70,
                            $"The exposed bed needs distinct petal relief and dark ground in {name}, found {petals} petal, {shadow} shadow samples and {tonalRange} contrast.");
                        Debug.Log($"CHAPTER4_RENDERED_PETAL_RELIEF bed=({bed.x},{bed.y}) petalPixels={petals} shadowPixels={shadow} contrast={tonalRange} controlPetals=0");
                    }
                    Debug.Log($"CHAPTER4_RENDERED_PETAL_BEDS {Game.Model.Petals.Count} visible in {name}");
                }
                finally { UnityEngine.Object.DestroyImmediate(frame); }
            }

            IEnumerator Capture(string name, Func<List<DrawSprite>, bool> validate, float sample)
            {
                string path = name + ".png";
                bool reelFrame = name.StartsWith("Reel-", StringComparison.Ordinal);
                var sampler = (BoardPresentation)presentation.GetValue(Game);
                var board = SelectedPhase?.before ?? Game.Model.Snapshot();
                float time = SelectedPhase == null ? Game.VerificationPlaybackClock : startTime + sample;
                var draws = sampler.Sample(SelectedPhase, board, time, SelectedPhase == null ? time : startTime);
                Require(validate(draws), "The sampled live renderer did not show " + name +
                    $" at {sample:F3}. Effects: " + string.Join(", ", draws.Where(d =>
                            d.order >= 43 && d.order <= 48 || IsFrostPanePiece(d) || IsFrostRailFragment(d) ||
                            reelFrame && (IsReelReviewFragment(d) || IsReleasedReelHead(d) || d.key == "petalBedGlint"))
                        .GroupBy(d => d.key).Select(group => group.Key + "=" + group.Count())));
                var plate = CapturePlate(path);
                while (plate.MoveNext()) yield return null;
                report.frames.Add(new EffectFrame { file = path, phase = SelectedPhase?.kind ?? "idle", level = Game.CurrentLevel,
                    fragments = CountFragments?.Invoke(draws) ?? draws.Count(d => d.order >= 46 && d.order <= 48 ||
                        IsFrostPanePiece(d) || IsFrostRailFragment(d) || IsFrostShard(d) && !d.uiOverlay || reelFrame && IsReelReviewFragment(d)),
                    visibleDraws = draws.Count,
                    eventTime = SelectedPhase == null ? 0 : eventTime, phaseTime = sample });
                Debug.Log($"CHAPTER4_EFFECT_CAPTURE {name} level={Game.CurrentLevel} age={sample:F3}");
            }
        }
    }
}
#endif
