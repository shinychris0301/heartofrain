#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        [Serializable] sealed class CatalogOpeningRow
        {
            public int level, seed, width, height, magentaPixels;
            public string name, definitionSHA256, imageSHA256, openingFingerprint, artworkCheck;
        }

        [Serializable] sealed class CatalogOpeningReport
        {
            public string unity, graphicsDevice, status;
            public List<CatalogOpeningRow> levels = new List<CatalogOpeningRow>();
        }

        const string RangeStart = "HOTR_CATALOG_OPENING_FIRST";
        const string RangeEnd = "HOTR_CATALOG_OPENING_LAST";
        static partial void CreateAssetAudit(GameplayScreen game, PreLevelAssets assets, LevelData level, ref IEnumerator audit);

        [InitializeOnLoadMethod]
        static void ResumeCatalogOpenings()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(RangeStart) != null)
                capture = CaptureCatalogRange();
        }

        public static void CaptureCatalogOpenings()
        {
            capture = CaptureCatalogRange();
            CaptureOpenings();
        }

        static string CatalogDigest(byte[] bytes)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }


        [Serializable] sealed class SwordLaunchObservation
        {
            public string status, texture, step, definitionSHA256, imageSHA256, openingFingerprint;
            public ReplayMove[] inputs;
            public int seed, action, rackX, rackY, width, height;
            public float launch, observedAge, arrival, offsetX, offsetY, screenX, screenY;
        }

        [Serializable] sealed class OpenShelfObservation
        {
            public string texture, swordTexture, definitionSHA256, imageSHA256;
            public int action, width, height;
            public float visibleSwordHeightPixels, rowSpacingPixels;
            public Vector2[] swordCenters;
        }

        static float VisibleHeightFraction(Texture2D texture)
        {
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Require(source.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(texture))), "Sword alpha source is missing.");
                var pixels = source.GetPixels32();
                int first = Array.FindIndex(pixels, pixel => pixel.a >= 128);
                int last = Array.FindLastIndex(pixels, pixel => pixel.a >= 128);
                Require(first >= 0, "Sword is transparent.");
                return (1 + last / source.width - first / source.width) / (float)source.height;
            }
            finally { UnityEngine.Object.Destroy(source); }
        }

        static OpenShelfObservation FindFullSwordRack(GameplayScreen game, Texture2D rackTexture, Texture2D swordTexture, float opaqueHeight)
        {
            var bodies = game.GetComponentsInChildren<SpriteRenderer>();
            var view = game.GetComponentInChildren<Camera>();
            var visible = bodies.Where(body => body.enabled && body.sprite && body.color.a > .9f).ToArray();
            foreach (var rack in visible.Where(body => body.sprite.texture == rackTexture))
            {
                var bounds = rack.bounds;
                var swords = visible.Where(body => body.sprite.texture == swordTexture && body.sortingOrder > rack.sortingOrder &&
                    body.bounds.center.x >= bounds.min.x && body.bounds.center.x <= bounds.max.x &&
                    body.bounds.center.y >= bounds.min.y && body.bounds.center.y <= bounds.max.y).ToArray();
                if (swords.Length != 10) continue;
                var centers = swords.Select(body => (Vector2)view.WorldToScreenPoint(body.bounds.center))
                    .OrderByDescending(point => point.y).ThenBy(point => point.x).ToArray();
                var upper = centers.Take(5).Select(point => Mathf.RoundToInt(point.x)).OrderBy(x => x).ToArray();
                var lower = centers.Skip(5).Select(point => Mathf.RoundToInt(point.x)).OrderBy(x => x).ToArray();
                Require(centers[0].y - centers[4].y < 1 && centers[5].y - centers[9].y < 1 &&
                    centers[4].y - centers[5].y > 5 && upper.Distinct().Count() == 5 && upper.SequenceEqual(lower),
                    "Open Sword Rack must show five distinct swords on each shelf.");
                float pitch = centers[0].y - centers[5].y;
                var visibleHeights = swords.Select(body => opaqueHeight *
                    (view.WorldToScreenPoint(body.bounds.max).y - view.WorldToScreenPoint(body.bounds.min).y)).ToArray();
                Require(visibleHeights.All(height => height > .70f * pitch && height < .85f * pitch),
                    "At 720x1600 every displayed sword must fill 70–85% of the rack's shelf spacing.");
                return new OpenShelfObservation { texture = rackTexture.name, swordTexture = swordTexture.name,
                    swordCenters = centers, visibleSwordHeightPixels = visibleHeights.Min(), rowSpacingPixels = pitch };
            }
            return null;
        }

        static ReplayMove SelectSwordMove(BoardModel board)
        {
            var checkpoint = board.Checkpoint();
            string before = CampaignReplayRules.Fingerprint(board);
            var candidates = new List<ReplayMove>();
            foreach (var swap in board.LegalSwaps())
                candidates.Add(new ReplayMove { kind = "swap", ax = swap[0].x, ay = swap[0].y, bx = swap[1].x, by = swap[1].y });
            foreach (var power in board.Pieces.Values.Where(piece => piece.family == "power").OrderBy(piece => piece.id))
                candidates.Add(new ReplayMove { kind = "tap", ax = power.x, ay = power.y });

            ReplayMove best = null;
            int bestCollected = -1, bestHits = -1;
            foreach (var candidate in candidates)
            {
                var trial = BoardModel.FromCheckpoint(board.Level, checkpoint);
                var result = candidate.kind == "swap" ? trial.Swap(candidate.ax, candidate.ay, candidate.bx, candidate.by) :
                    trial.Tap(candidate.ax, candidate.ay);
                if (!result.accepted) continue;
                int collected = result.steps.Sum(step => step.collections.Count(item => item.family == "sword"));
                int hits = result.steps.Sum(step => step.damage.Count(item => item.family == "swordrack"));
                if (collected < bestCollected || collected == bestCollected && hits <= bestHits) continue;
                bestCollected = collected;
                bestHits = hits;
                candidate.before = before;
                candidate.after = CampaignReplayRules.Fingerprint(trial);
                best = candidate;
            }
            return best;
        }
        static IEnumerator CaptureSwordLaunch(GameplayScreen game, CatalogOpeningRow row)
        {
            ChapterTwoReferenceObstacleVerification.CheckSwordRack();
            var inputs = new List<ReplayMove>();
            var hud = game.GetComponent<GameplayHUD>();
            var bank = ArtField<M46AtlasBank>(game, "bank");
            var sword = bank.Get(new DrawSprite { bank = "body", key = "sword_1" });
            var expectedTexture = Resources.Load<Texture2D>("HOTR_ChapterTwoObstacles/Sword");
            var open = Resources.Load<Texture2D>("HOTR_ChapterTwoObstacles/SwordRack_Open");
            Require(sword && expectedTexture && sword.texture == expectedTexture, "Sword flight artwork is missing.");
            Require(open, "Open Sword Rack artwork is missing.");
            float opaqueHeight = VisibleHeightFraction(expectedTexture);
            bool shelfCaptured = false, flightCaptured = false;
            game.DeferTerminalPresentation = true;
            for (int i = 0; i < game.Model.Level.movesProposal && game.Model.Status == "Playing"; i++)
            {
                captureDeadline = EditorApplication.timeSinceStartup + 90;
                var move = SelectSwordMove(game.Model);
                Require(move != null, "No legal input remains for the sword check.");
                inputs.Add(move);
                Require(game.ReviewReplayMove(move, out string error), error);
                do
                {
                    yield return null;
                    var step = ArtField<BoardStep>(game, "current");
                    float age = game.VerificationPlaybackAge;
                    if (!shelfCaptured)
                    {
                        var shelf = FindFullSwordRack(game, open, expectedTexture, opaqueHeight);
                        if (shelf != null)
                        {
                            game.SetPause(true);
                            try
                            {
                                const string name = "SwordShelf91.png";
                                var plate = CapturePlate(name);
                                while (plate.MoveNext()) yield return null;
                                shelf.action = i + 1;
                                shelf.width = Screen.width;
                                shelf.height = Screen.height;
                                shelf.definitionSHA256 = row.definitionSHA256;
                                shelf.imageSHA256 = CatalogDigest(File.ReadAllBytes(Path.Combine(ScreenshotFolder, name)));
                                File.WriteAllText(Path.Combine(ScreenshotFolder, "SwordShelf91.json"), JsonUtility.ToJson(shelf, true));
                                shelfCaptured = true;
                            }
                            finally { game.SetPause(false); }
                            if (flightCaptured) yield break;
                        }
                    }
                    if (flightCaptured) continue;
                    var flight = step?.collections.FirstOrDefault(item => item.family == "sword" &&
                        age >= Mathf.Lerp(item.launch, item.arrival, .43f) && age <= item.arrival - .06f);
                    if (flight == null) continue;
                    var image = hud.GetComponentsInChildren<Image>().FirstOrDefault(item =>
                        item.name == "Goal collection" && item.enabled && item.sprite == sword && item.color.a > .5f);
                    if (!image) continue;
                    game.SetPause(true);
                    try
                    {
                        const string name = "SwordLaunch91.png";
                        var plate = CapturePlate(name);
                        while (plate.MoveNext()) yield return null;
                        Vector3 position = image.rectTransform.position;
                        Require(image.enabled && image.sprite == sword && position.x >= 0 && position.y >= 0 &&
                            position.x < Screen.width && position.y < Screen.height, "Flying sword is outside the Game View.");
                        var observation = new SwordLaunchObservation
                        {
                            status = "PASS_TEN_SLOTS_AND_GAMEPLAYSCREEN_SWORD_FLIGHT",
                            step = step.kind, action = i + 1, seed = row.seed, rackX = flight.x, rackY = flight.y,
                            launch = flight.launch, observedAge = age, arrival = flight.arrival,
                            offsetX = flight.offsetX, offsetY = flight.offsetY,
                            screenX = position.x, screenY = position.y, width = Screen.width, height = Screen.height,
                            texture = expectedTexture.name, definitionSHA256 = row.definitionSHA256,
                            openingFingerprint = row.openingFingerprint,
                            inputs = inputs.ToArray(),
                            imageSHA256 = CatalogDigest(File.ReadAllBytes(Path.Combine(ScreenshotFolder, name)))
                        };
                        File.WriteAllText(Path.Combine(ScreenshotFolder, "SwordLaunch91.json"), JsonUtility.ToJson(observation, true));
                        Debug.Log($"SWORD_LAUNCH level={row.level} turn={observation.action} image={observation.imageSHA256}");
                    }
                    finally { game.SetPause(false); }
                    flightCaptured = true;
                    if (shelfCaptured) yield break;
                } while (game.Busy);
            }
            throw new InvalidOperationException($"Level 91 sword verification incomplete. Full rack: {shelfCaptured}. Collection flight: {flightCaptured}.");
        }
        static IEnumerator CaptureCatalogRange()
        {
            int first = int.Parse(Environment.GetEnvironmentVariable(RangeStart));
            int last = int.Parse(Environment.GetEnvironmentVariable(RangeEnd));
            Require(first >= 51 && last >= first && last <= 100, "Invalid catalog range.");
            Require(SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null, "A graphics device is required.");
            Application.runInBackground = true;
            GameLocale.Select(0);
            var assets = AssetDatabase.LoadAssetAtPath<PreLevelAssets>(PreLevelAsset);
            Require(assets && assets.gameplay && assets.gameplay.boards.levels.Length >= last, "Missing campaign level.");
            var game = new GameObject("Chapter 2 catalog opening review").AddComponent<GameplayScreen>();
            game.uiAssets = assets.gameplay;
            game.initialLevel = first;
            game.showLevelIntro = false;
            game.HintsEnabled = false;
            game.ReviewInputBlocked = true;
            while (Screen.width != CaptureWidth || Screen.height != CaptureHeight || !game.Ready) yield return null;

            var report = new CatalogOpeningReport
            {
                unity = Application.unityVersion,
                graphicsDevice = SystemInfo.graphicsDeviceType.ToString(),
                status = "IN_PROGRESS"
            };
            string reportPath = Path.Combine(ScreenshotFolder, "CaptureReport.json");
            for (int number = first; number <= last; number++)
            {
                captureDeadline = EditorApplication.timeSinceStartup + 90;
                var definition = assets.gameplay.boards.levels[number - 1];
                var level = JsonUtility.FromJson<LevelData>(definition.text);
                string expectedId = $"C02_L{number:D3}";
                Require(level.id == expectedId && level.globalLevel == number, "Wrong catalog entry " + number);
                var row = new CatalogOpeningRow
                {
                    level = number,
                    name = level.name,
                    seed = level.tileSeed,
                    definitionSHA256 = CatalogDigest(definition.bytes)
                };
                Require(row.definitionSHA256 == CatalogDigest(File.ReadAllBytes(Path.Combine(Root, expectedId + ".json"))), "Draft/catalog differ for " + number);
                if (game.CurrentLevel != number) game.Load(number - 1, (uint)level.tileSeed);
                do { yield return null; } while (!game.InitializationComplete || game.Busy);
                Require(game.CurrentLevel == number && game.Model.Turn == 0 &&
                    game.CurrentSeed == (uint)level.tileSeed && !game.GetComponent<GameplayHUD>().IsBlocking &&
                    string.IsNullOrEmpty(game.StartingPowerError), "GameplayScreen opening blocked or wrong seed " + number);
                var board = new BoardModel(level, (uint)level.tileSeed);
                board.ValidateCampaignOpening();
                row.openingFingerprint = CampaignReplayRules.Fingerprint(game.Model);
                Require(row.openingFingerprint == CampaignReplayRules.Fingerprint(board), "Rendered board differs from the catalog opening " + number);
                try
                {
                    VerifyUpdatedChapterTwoArtwork(game, level);
                    row.artworkCheck = "PASS";
                }
                catch (Exception error)
                {
                    row.artworkCheck = error.Message;
                    Debug.LogWarning(error.Message);
                }
                string name = $"Level{number}.png";
                var plate = CapturePlate(name);
                while (plate.MoveNext()) yield return null;
                var bytes = File.ReadAllBytes(Path.Combine(ScreenshotFolder, name));
                row.imageSHA256 = CatalogDigest(bytes);
                var frame = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    Require(frame.LoadImage(bytes), "Could not decode " + name);
                    row.width = frame.width;
                    row.height = frame.height;
                    var pixels = frame.GetPixels32();
                    row.magentaPixels = pixels.Count(p => p.r > 250 && p.g < 5 && p.b > 250 && p.a > 240);
                    Require(row.width == CaptureWidth && row.height == CaptureHeight && row.magentaPixels < pixels.Length / 2000, "Invalid readback " + name);
                }
                finally { UnityEngine.Object.Destroy(frame); }
                if (number >= 74 && Environment.GetEnvironmentVariable("HOTR_CAPTURE_ASSET_REVIEW") == "1")
                {
                    IEnumerator audit = null;
                    CreateAssetAudit(game, assets, level, ref audit);
                    Require(audit != null, "The requested asset review helper must be staged.");
                    while (audit.MoveNext()) yield return null;
                }
                if (number == 91 && Environment.GetEnvironmentVariable("HOTR_CAPTURE_SWORD_LAUNCH") == "1")
                {
                    var swordLaunch = CaptureSwordLaunch(game, row);
                    while (swordLaunch.MoveNext()) yield return null;
                }
                report.levels.Add(row);
                File.WriteAllText(reportPath, JsonUtility.ToJson(report, true));
                Debug.Log($"CATALOG_OPENING level={number} definition={row.definitionSHA256} fingerprint={row.openingFingerprint} png={row.imageSHA256}");
            }
            report.status = report.levels.All(row => row.artworkCheck == "PASS") ? "PASS" : "OPENINGS_CAPTURED_WITH_ART_DIAGNOSTICS";
            File.WriteAllText(reportPath, JsonUtility.ToJson(report, true));
        }
    }
}
#endif
