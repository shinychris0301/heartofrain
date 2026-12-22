#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string StormEffectsFlag = "HOTR_CHAPTER8_EFFECTS";
        const string VaultEffectsRoutes = "HOTR_CHAPTER8_VAULT_ROUTES";

        [Serializable] sealed class StormEffectReport : EffectFrameReport
        {
            public string level352Sha256;
            public int level352Pumpkins;
        }

        [InitializeOnLoadMethod]
        static void ResumeStormEffects()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(StormEffectsFlag) == "1")
                capture = StormEffectScreens();
        }

        public static void CaptureChapterEightEffects()
        {
            Environment.SetEnvironmentVariable(StormEffectsFlag, "1");
            capture = StormEffectScreens();
            CaptureOpenings();
        }

        [InitializeOnLoadMethod]
        static void ResumeVaultEffects()
        {
            if (SessionState.GetBool(CaptureKey, false) && !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(VaultEffectsRoutes)))
                capture = VaultEffectScreens();
        }

        public static void CaptureChapterEightVaultEffects()
        {
            capture = VaultEffectScreens();
            CaptureOpenings();
        }

        static bool VaultChip(DrawSprite d) => d.bank == "chapterCut" && d.alpha > .4f &&
            (d.key == "vaultLatchChip" || d.key == "vaultWoodChip");

        static void CheckVisibleVaultHalo(GameplayScreen game, ReferenceVaultDefinition vault, string controlName, string hitName)
        {
            var control = new Texture2D(2, 2);
            var hit = new Texture2D(2, 2);
            try
            {
                Require(control.LoadImage(File.ReadAllBytes(Path.Combine(ScreenshotFolder, controlName + ".png"))) &&
                    hit.LoadImage(File.ReadAllBytes(Path.Combine(ScreenshotFolder, hitName + ".png"))), "Load the vault comparison captures.");
                var anchor = BoardPoint(game, new Cell(vault.x, vault.y));
                var far = BoardPoint(game, new Cell(vault.x + vault.width - 1, vault.y + vault.height - 1));
                var center = (anchor + far) * .5f;
                float tile = Mathf.Abs(far.x - anchor.x) / (vault.width - 1);
                var before = control.GetPixels32();
                var after = hit.GetPixels32();
                int brightened = 0;
                // Sample the illuminated wood beyond the opaque badge at the top and bottom of the halo.
                for (int y = Mathf.CeilToInt(center.y - .67f * tile); y <= center.y + .67f * tile; y++)
                {
                    if (Mathf.Abs(y - center.y) < .48f * tile) continue;
                    for (int x = Mathf.CeilToInt(center.x - .28f * tile); x <= center.x + .28f * tile; x++)
                    {
                        int index = x + y * hit.width;
                        if (after[index].b >= before[index].b + 16 && after[index].g >= before[index].g + 10) brightened++;
                    }
                }
                Require(brightened >= 15, $"The vault halo lit only {brightened} pixels beyond the badge in {hitName}.");
                Debug.Log($"CHAPTER8_VAULT_RIM_VISIBLE {hitName} litPixels={brightened}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(control);
                UnityEngine.Object.DestroyImmediate(hit);
            }
        }

        static IEnumerator VaultEffectScreens()
        {
            GameLocale.Select(0);
            Application.runInBackground = true;
            var game = new GameObject("Chapter 8 Color Vault effects").AddComponent<GameplayScreen>();
            game.uiAssets = ChapterThreeAssets().gameplay;
            game.initialLevel = 370;
            game.showLevelIntro = false;
            game.HintsEnabled = false;
            game.ReviewInputBlocked = true;
            game.DeferTerminalPresentation = true;
            var report = new EffectFrameReport { renderer = nameof(GameplayScreen), width = CaptureWidth, height = CaptureHeight };
            var recorder = new ChapterFourEffectRecorder(game, report)
            {
                FollowAcrossPhaseBoundary = true,
                CountFragments = draws => draws.Count(VaultChip)
            };
            while (!game.InitializationComplete || game.Busy || Screen.width != CaptureWidth || Screen.height != CaptureHeight)
                yield return null;
            var routeFolder = Environment.GetEnvironmentVariable(VaultEffectsRoutes);
            foreach (int number in new[] { 370, 395 })
            {
                var route = JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(Path.Combine(routeFolder, $"Level{number}.json")));
                var load = recorder.Load(number);
                while (load.MoveNext()) yield return null;
                var level = game.Model.Level;
                var vaults = level.obstacles.Where(o => o.family == "referencevault").Select(o => level.VaultAt(o.x, o.y)).ToArray();
                foreach (var vault in vaults)
                foreach (bool reduced in new[] { false, true })
                {
                    game.OpeningRamReducedMotion425 = () => reduced;
                    load = recorder.Load(number);
                    while (load.MoveNext()) yield return null;
                    Require(route.level == number && game.CurrentSeed == (uint)route.seed, "Expected the published opening seed.");
                    var probe = new BoardModel(level, (uint)route.seed);
                    var source = probe.At(vault.x, vault.y);
                    var dial = new Vector2(source.x + (vault.width - 1) * .5f, source.y + (vault.height - 1) * .5f);
                    string name = $"Vault{number}-{source.x}-{source.y}";
                    string mode = reduced ? "-ReducedMotion" : "";
                    bool released = false, firstQuota = true;
                    foreach (var move in route.actions)
                    {
                        Require(CampaignReplayRules.Apply(probe, move, out var turn, out var replayIssue), replayIssue);
                        void PlayMove() => Require(game.ReviewReplayMove(move, out var liveIssue), liveIssue);
                        bool opening = turn.steps.Any(s => s.removed.Any(r => r.piece.id == source.id && r.cause == "safe_open"));
                        bool quota = firstQuota && turn.steps.Any(s => s.damage.Any(d => d.id == source.id && d.afterHP > 0) &&
                            s.removed.All(r => r.cause != "safe_open"));
                        if (opening)
                        {
                            var effect = recorder.Record(PlayMove,
                                s => s.removed.Find(r => r.piece.id == source.id && r.cause == "safe_open")?.time,
                                name + "-Release" + mode, .27f, draws =>
                                    draws.Count(d => VaultChip(d) && Mathf.Abs(d.x - dial.x) < vault.width * .5f + 1.5f &&
                                        Mathf.Abs(d.y - dial.y) < vault.height * .5f + 1f) >= (reduced ? 4 : 9) &&
                                    draws.Any(d => VaultChip(d) && d.x < dial.x - vault.width * .5f * (reduced ? .55f : .91f) &&
                                        Mathf.Abs(d.y - dial.y) < vault.height * .5f + 1f) &&
                                    draws.Any(d => VaultChip(d) && d.x > dial.x + vault.width * .5f * (reduced ? .55f : .91f) &&
                                        Mathf.Abs(d.y - dial.y) < vault.height * .5f + 1f));
                            while (effect.MoveNext()) yield return null;
                            Require(game.Model.Pieces.Values.All(p => p.id != source.id), "The paid vault must leave the live board.");
                            released = true;
                            break;
                        }
                        if (quota)
                        {
                            string control = name + "-BeforeQuota" + mode;
                            string hit = name + "-Quota" + mode;
                            var effect = recorder.Record(PlayMove,
                                s => s.damage.Find(d => d.id == source.id && d.afterHP > 0)?.time,
                                control, -.002f, draws => !draws.Any(VaultChip),
                                (hit, .065f, draws => !draws.Any(VaultChip) &&
                                    draws.Count(d => d.bank == "primitive" && d.key == "cameraBindingHalo" && d.order == 44 &&
                                        d.sx >= 2.45f && d.sy >= 1.57f && d.alpha > .3f &&
                                        Mathf.Abs(d.x - dial.x) < .001f && Mathf.Abs(d.y - dial.y) < .001f) == 1));
                            while (effect.MoveNext()) yield return null;
                            CheckVisibleVaultHalo(game, vault, control, hit);
                            firstQuota = false;
                            continue;
                        }
                        PlayMove();
                        while (game.Busy) yield return null;
                    }
                    Require(released && !firstQuota, $"Expected a quota update and final reveal for {name}.");
                }
            }
            report.status = "PASS";
            File.WriteAllText(Path.Combine(ScreenshotFolder, "ChapterEightVaultEffects.json"), JsonUtility.ToJson(report, true));
            Debug.Log("CHAPTER8_VAULT_EFFECT_CAPTURE_OK");
        }

        static readonly string[] bellCorners = { "bellLowerLeft", "bellLowerRight", "bellUpperLeft", "bellUpperRight" };
        static readonly string[] shutterChips = { "bellEnamel", "bellRivet", "bellBrace" };
        static bool StormChip(DrawSprite d) => d.alpha > .4f && d.order >= 46 && d.order <= 47 &&
            (d.bank == "chapterCut" && (shutterChips.Contains(d.key) ||
                bellCorners.Contains(d.key) || d.key == "bellRail" || d.key == "bellLining" ||
                PumpkinChip(d)) ||
             d.key == "mummy_band");

        static bool PumpkinChip(DrawSprite d) => d.bank == "chapterCut" && d.alpha > .4f &&
            (d.key == "pumpkinRind" || d.key == "pumpkinTrim" || d.key == "pumpkinCrown" ||
             d.key == "pumpkinLeftShell" || d.key == "pumpkinRightShell");

        static bool StormShutter(DrawSprite draw) => draw.alpha > .4f && draw.bank == "chapterCut" &&
            (draw.key == "stormBellLeftDoor" || draw.key == "stormBellRightDoor");

        static bool ConnectedStormCross(List<DrawSprite> draws, Vector2 center, Vector2[] ends)
        {
            var bolts = draws.Where(d => d.bank=="primitive" && d.order==48 && d.blue>.95f && d.red<.50f && d.alpha>.5f).ToArray();
            foreach (var end in ends)
            {
                int samples = Mathf.CeilToInt(Vector2.Distance(center,end)/.25f);
                for (int i=0; i<=samples; i++)
                {
                    var point = Vector2.Lerp(center,end,i/(float)samples);
                    if (!bolts.Any(bolt=>StormBoltCovers(bolt,point))) return false;
                }
            }
            return true;
        }

        static bool StormBoltCovers(DrawSprite bolt, Vector2 point)
        {
            float angle = bolt.angle*Mathf.Deg2Rad;
            var along = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            var across = new Vector2(-along.y,along.x);
            var delta = point-new Vector2(bolt.x,bolt.y);
            return Mathf.Abs(Vector2.Dot(delta,along))<=bolt.sx*.5f+.026f && Mathf.Abs(Vector2.Dot(delta,across))<=.12f;
        }

        static IEnumerator StormEffectScreens()
        {
            GameLocale.Select(0);
            Application.runInBackground = true;
            var shared = ChapterThreeAssets();
            var fixture = ChapterEightObstacleReview.StormBellFixture();
            // Install the independent two-cabinet test board in a private catalog for this capture.
            var reviewUi = UnityEngine.Object.Instantiate(shared.gameplay);
            reviewUi.boards = UnityEngine.Object.Instantiate(shared.gameplay.boards);
            reviewUi.boards.levels = shared.gameplay.boards.levels.ToArray();
            reviewUi.boards.levels[fixture.globalLevel - 1] = new TextAsset(JsonUtility.ToJson(fixture));
            var game = new GameObject("Storm Bell and Linen Sprout effects").AddComponent<GameplayScreen>();
            game.uiAssets = reviewUi;
            game.initialLevel = fixture.globalLevel;
            game.showLevelIntro = false;
            game.HintsEnabled = false;
            game.ReviewInputBlocked = true;
            game.DeferTerminalPresentation = true;
            game.SharedToolInventory = new BoosterInventory { hammer=32 };
            var report = new StormEffectReport { renderer=nameof(GameplayScreen), width=CaptureWidth, height=CaptureHeight };
            var recorder = new ChapterFourEffectRecorder(game, report)
            {
                FollowAcrossPhaseBoundary = true,
                CountFragments = draws => draws.Count(StormChip)
            };
            while (!game.InitializationComplete || game.Busy || Screen.width != CaptureWidth || Screen.height != CaptureHeight)
                yield return null;
            var bank = (M46AtlasBank)typeof(GameplayScreen).GetField("bank",BindingFlags.Instance | BindingFlags.NonPublic).GetValue(game);
            foreach (var key in new[] {"stormBellClosed","stormBellNiche","stormBell"})
            {
                var art = Resources.Load<Sprite>("HOTR_ChapterEight/" + key);
                Require(art && art.rect.width == 512 && art.rect.height == 512 && art.pixelsPerUnit == 512 &&
                    bank.Get(new DrawSprite {bank="body",key=key}) == art && game.uiAssets.Get(key) == art,
                    "Missing board or UI artwork " + key);
            }
            var cabinet = Resources.Load<Sprite>("HOTR_ChapterEight/stormBellClosed");
            foreach (string key in new[] {"stormBellLeftDoor", "stormBellRightDoor"})
            {
                var shutter = bank.Get(new DrawSprite { bank="chapterCut", key=key });
                Require(shutter && shutter.texture==cabinet.texture && shutter.vertices.Length==6,
                    "Detached shutter must retain the cabinet's painted enamel and beveled edge.");
            }
            Require(shared.GoalSprite(game.Model.Level,"stormbell",null) == game.uiAssets.Get("stormBell"),
                "The preview must use the painted bell.");
            var material = Resources.Load<Material>("HOTR_ChapterEight/StormBellCharge");
            Require(material && material.shader.isSupported && !ShaderUtil.ShaderHasError(material.shader), "Bell charge shader failed.");
            foreach (bool reduced in new[] {false,true})
            {
                string suffix = reduced ? "-ReducedMotion" : "";
                game.OpeningRamReducedMotion425 = () => reduced;
                var load = recorder.Load(fixture.globalLevel);
                while (load.MoveNext()) yield return null;
                var bell = game.Model.Pieces.Values.Where(p => p.family=="stormbell" && p.IsAnchor)
                    .OrderBy(p => Mathf.Abs(game.Model.Level.columns / 2f - .5f - p.x))
                    .ThenBy(p => Mathf.Abs(game.Model.Level.rows / 2f - .5f - p.y)).First();
                int id = bell.id, x = bell.x, y = bell.y;
                int cabinets = fixture.obstacles.Length;
                var closed = recorder.Still("Bell-Closed"+suffix, draws => draws.Count(d => d.key=="stormBellClosed") == cabinets);
                while (closed.MoveNext()) yield return null;
                string[] events = {"Bell-Opened","Bell-Clapper","Bell-Lip","Bell-Casting"};
                float[] heights = {0f,.23f,.54f,.91f};
                for (int i = 0; i < events.Length; i++)
                {
                    int hp = 5-i;
                    var target = game.Model.At(x,y);
                    Require(target.id==id && target.hp==hp,"The next tool must contact the same cabinet.");
                    var lateOpening = i==0 && !reduced ? new[] { ("Bell-Doors-Scattered", .33f,
                        (Func<List<DrawSprite>, bool>)(draws =>
                            draws.Any(d => StormShutter(d) && d.key=="stormBellLeftDoor" && d.x<x-.5f) &&
                            draws.Any(d => StormShutter(d) && d.key=="stormBellRightDoor" && d.x>x+1.5f))) }
                        : Array.Empty<(string, float, Func<List<DrawSprite>, bool>)>();
                    var hit = recorder.Record(() => recorder.Tool(BoosterKind.Hammer,target),
                        step => step.damage.Find(d => d.id==id && d.beforeHP==hp)?.time,
                        events[i]+suffix,.13f,draws => draws.Any(d => d.pieceId==id && d.key=="stormBellNiche") &&
                            draws.Any(d => d.pieceId==id && d.key=="stormBell" && Mathf.Approximately(d.glow,heights[i])) &&
                            draws.Count(StormChip)>=(reduced ? 2 : 4) && draws.Count(StormShutter)==(i==0 ? 2 : 0) &&
                            (i==0 || !draws.Any(d=>StormChip(d) && shutterChips.Contains(d.key))), lateOpening);
                    while (hit.MoveNext()) yield return null;
                }
                var last = game.Model.At(x,y);
                // Use the identical checkpoint and accepted tool to locate the contact inside
                // this particular flight. The screen still executes and renders the real input.
                var replay = BoardModel.FromCheckpoint(game.Model.Level,game.Model.Checkpoint());
                var trial = replay.UseBooster(BoosterKind.Hammer,x,y,new BoosterInventory {hammer=1});
                var emission = trial.steps.SelectMany(s => s.emissions ?? Enumerable.Empty<ChapterEmission>())
                    .Single(e => e.sourceId==id && e.payload==ChapterPayload.StormBellStrike);
                float shatter = emission.contact - emission.arrival + .12f;
                var strikeCenter = new Vector2(emission.x,emission.y);
                var strikeEdges = new[] {new Vector2(-.45f,emission.y),new Vector2(fixture.columns-.55f,emission.y),
                    new Vector2(emission.x,-.45f),new Vector2(emission.x,fixture.rows-.55f)};
                float afterEdgeArrival = .032f*strikeEdges.Max(edge=>Vector2.Distance(strikeCenter,edge))+(reduced ? .031f : .065f);
                var releaseSamples = new List<(string name, float offset, Func<List<DrawSprite>, bool> validate)>
                {
                    ("Bell-Flight"+suffix,-.17f,draws=>draws.Any(d=>d.key=="stormBell" && d.order==49 && d.glow>.9f)),
                    ("Bell-Discharge"+suffix,.12f,draws=>draws.Count(d=>d.bank=="primitive" && d.order==48 && d.blue>.95f &&
                        d.red<.50f && d.alpha>.05f)>=4),
                    ("Bell-Full-Cross"+suffix,afterEdgeArrival,draws=>ConnectedStormCross(draws,strikeCenter,strikeEdges)),
                    ("Bell-Collection"+suffix,.37f,draws=>draws.Any(d=>d.key=="stormBell" && d.uiOverlay))
                };
                if (!reduced)
                    releaseSamples.Insert(0, ("Bell-Frame-Scattered", shatter+.23f, draws =>
                        draws.Count(d => StormChip(d) && Mathf.Max(Mathf.Abs(d.x-x-.5f), Mathf.Abs(d.y-y-.5f))>1f)>=8 &&
                        bellCorners.All(key => draws.Any(d => d.key==key && d.sx>.78f && d.sy>=1f && d.alpha>.95f &&
                            Mathf.Abs(d.x-x-.5f)>1.18f))));
                var release = recorder.Record(() => recorder.Tool(BoosterKind.Hammer,last),
                    step => step.emissions?.Find(e => e.sourceId==id && e.payload==ChapterPayload.StormBellStrike)?.arrival,
                    "Bell-Shatter"+suffix,shatter,draws => draws.Count(StormChip)>=(reduced ? 6 : 12) &&
                        draws.Count(d => StormChip(d) && bellCorners.Contains(d.key) && d.sy>=1f && d.alpha>.95f) == 4 &&
                        !draws.Any(d => StormChip(d) && shutterChips.Contains(d.key)) &&
                        draws.All(d => d.pieceId!=id || d.key!="stormBellNiche"), releaseSamples.ToArray());
                while (release.MoveNext()) yield return null;
                Require(game.Model.Goals["stormbell"]==cabinets-1,"One Storm Bell must leave the other cabinet on the board.");
                var activeBank = (M46AtlasBank)typeof(GameplayScreen).GetField("bank",BindingFlags.Instance | BindingFlags.NonPublic).GetValue(game);
                var niche = Resources.Load<Sprite>("HOTR_ChapterEight/stormBellNiche");
                foreach (string key in bellCorners)
                {
                    var plate = activeBank.Get(new DrawSprite { bank="chapterCut", key=key });
                    Require(plate.texture==niche.texture && plate.vertices.Length==12 && plate.triangles.Length==30 &&
                        plate.rect.width*2==niche.rect.width && plate.rect.height*2==niche.rect.height,
                        "Each broken corner must carry both of its painted rails at the original cabinet scale.");
                }

                var loadPumpkins = recorder.Load(352);
                while (loadPumpkins.MoveNext()) yield return null;
                var input = game.uiAssets.boards.levels[game.Model.Level.globalLevel-1];
                using (var sha = SHA256.Create())
                    report.level352Sha256 = BitConverter.ToString(sha.ComputeHash(input.bytes)).Replace("-","").ToLowerInvariant();
                report.level352Pumpkins = game.Model.Pieces.Values.Count(p=>p.family=="pumpkin" && p.hp==2);
                Require(report.level352Pumpkins==44 && game.Model.Goals["pumpkin"]==44,
                    "The production level 352 capture requires all 44 opening Pumpkins.");
                var pumpkin = game.Model.Pieces.Values.Where(p => p.family=="pumpkin" && p.hp==2)
                    .OrderBy(p => Mathf.Abs(p.x-(game.Model.Level.columns-1)*.5f) + Mathf.Abs(p.y-(game.Model.Level.rows-1)*.5f))
                    .First();
                int pumpkinId = pumpkin.id;
                recorder.Tool(BoosterKind.Hammer,pumpkin);
                while (game.Busy) yield return null;
                pumpkin = game.Model.Pieces.Values.Single(p => p.id==pumpkinId && p.hp==1);
                var origin = new Vector2(pumpkin.x,pumpkin.y);
                var shatterPumpkin = recorder.Record(() => recorder.Tool(BoosterKind.Hammer,pumpkin),
                    step => step.damage.Find(d => d.id==pumpkinId && d.afterHP==0)?.time,
                    "Pumpkin-Release"+suffix,.26f,draws => draws.Count(PumpkinChip)==(reduced ? 3 : 7) &&
                        draws.Any(d => PumpkinChip(d) && d.key=="pumpkinLeftShell" && d.x<origin.x-(reduced ? .35f : .70f)) &&
                        draws.Any(d => PumpkinChip(d) && d.key=="pumpkinRightShell" && d.x>origin.x+(reduced ? .35f : .70f)) &&
                        draws.Any(d => PumpkinChip(d) && d.key=="pumpkinCrown" && d.y>origin.y+.45f));
                while (shatterPumpkin.MoveNext()) yield return null;

                var loadSprouts = recorder.Load(261);
                while (loadSprouts.MoveNext()) yield return null;
                var sprout = game.Model.Pieces.Values.First(p=>p.family=="mummy" && p.hp==3 && p.IsAnchor);
                int sproutId = sprout.id;
                for (int hp=3; hp>=1; hp--)
                {
                    var target = game.Model.Pieces.Values.Single(p=>p.id==sproutId);
                    if (hp>1)
                    {
                        recorder.Tool(BoosterKind.Hammer,target);
                        while (game.Busy) yield return null;
                        continue;
                    }
                    var looseWrapping = reduced ? Array.Empty<(string, float, Func<List<DrawSprite>, bool>)>() : new[]
                    {
                        ("Linen-Scattered", .33f, (Func<List<DrawSprite>, bool>)(draws => draws.Count(d => d.key=="mummy_band" &&
                            StormChip(d) && Vector2.Distance(new Vector2(d.x,d.y),new Vector2(target.x,target.y))>.52f)>=3))
                    };
                    var unwrap = recorder.Record(()=>recorder.Tool(BoosterKind.Hammer,target),
                        step=>step.damage.Find(d=>d.id==sproutId && d.afterHP==0)?.time,
                        "Linen-Release"+suffix,.16f,draws=>draws.Any(d=>d.key=="mummy_free" && d.uiOverlay) &&
                        draws.Count(d=>d.key=="mummy_band" && StormChip(d))>=(reduced?3:7), looseWrapping);
                    while (unwrap.MoveNext()) yield return null;
                }
            }
            report.status = "PASS";
            File.WriteAllText(Path.Combine(ScreenshotFolder,"ChapterEightEffects.json"),JsonUtility.ToJson(report,true));
            Debug.Log("CHAPTER8_EFFECT_CAPTURE_OK");
        }
    }
}
#endif
