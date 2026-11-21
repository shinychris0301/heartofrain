#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class LevelFifty467Verification {
        [Serializable] sealed class Report {
            public string status, error = "";
            public int checks, trials, movesUsed, movesLeft, firstEggs, firstCoins, firstLights, firstFloor;
            public int eggs, eggMotions, coins, lights, floor, safeOpenings, cabinetReveals, cabinets, spawns;
            public int firstSafeRevealMove, firstCabinetClearMove, firstFloorMove, maxVacancies, finalVacancies;
            public int cabinetContacts, cabinetOpenContacts, cabinetRenderedLights;
            public int safeCounterContacts, safeDoorGpuSamples;
            public bool safeCounterHidden, mainAssetLinked, unchangedSafeRules;
            public int[] cabinetColors = Array.Empty<int>();
            public List<string> settledVacancies = new List<string>();
            public ReplayMove[] path;
        }

        static Report report;
        static readonly string[] Families = { "coin", "egg", "floor", "rainlight" };
        static readonly int[] LampColors = { 1, 5, 2, 4 };

        static void Check(bool valid, string message) {
            report.checks++;
            if(!valid) throw new InvalidOperationException(message);
        }

        static void Checkpoint(BoardModel board) {
            board.Validate();
            var saved = board.Checkpoint();
            Check(JsonUtility.ToJson(saved) == JsonUtility.ToJson(BoardModel.FromCheckpoint(board.Level, saved).Checkpoint()),
                "Checkpoint preserves safe locks, payloads, falling eggs, floor, and RNG");
        }

        static BoardPresentation View(LevelData level) => new BoardPresentation {
            columns = level.columns, rows = level.rows, EggScatter453 = true,
            CabinetColors431 = level.cabinetColorVersion == 1,
            left = -.5f, right = level.columns - .5f, bottom = -.5f
        };

        static IEnumerable<ReplayMove> Choices(BoardModel board) {
            foreach(var pair in board.LegalSwaps())
                yield return new ReplayMove { kind = "swap", ax = pair[0].x, ay = pair[0].y, bx = pair[1].x, by = pair[1].y };
            foreach(var power in board.Pieces.Values.Where(p => p.family == "power"))
                yield return new ReplayMove { kind = "tap", ax = power.x, ay = power.y };
        }

        static TurnResult Apply(BoardModel board, ReplayMove move) => move.kind == "tap"
            ? board.Tap(move.ax, move.ay)
            : board.Swap(move.ax, move.ay, move.bx, move.by);

        static Piece Safe(IEnumerable<Piece> pieces) => pieces.FirstOrDefault(p => p.family == "safe" && p.IsAnchor);

        static void CheckMainAsset(M46Assets boards) {
            var pre = AssetDatabase.LoadAssetAtPath<PreLevelAssets>("Assets/HeartOfTheRain/App/PreLevel/PreLevelAssets.asset");
            var ui = AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
            var path = AssetDatabase.GetAssetPath(boards.levels[49]);
            Check(pre != null && ui != null && pre.gameplay == ui && ui.boards == boards &&
                path == "Assets/HeartOfTheRain/M47/Data/Levels/C01_L050.json",
                "The main PreLevel asset links to the same M48 UI, board catalog, and authored Level 50");
            report.mainAssetLinked = true;
        }

        static void CheckOpening(M46Assets assets, LevelData level, bool coloredCabinet, string doorOutput) {
            var board = new BoardModel(level);
            board.ValidateCampaignOpening();
            Check(level.globalLevel == 50 && level.columns == 9 && level.rows == 11 &&
                board.Active.Count == 83 && board.Pieces.Count == 83 && level.tileSeed == 467050,
                "The finale has an eleven-row, 83-cell board and its authored seed");
            Check(board.Moves == 24 && level.movesProposal == 24 && board.Goals.Count == Families.Length &&
                board.Goals["egg"] == 55 && board.Goals["coin"] == 12 && board.Goals["rainlight"] == 4 && board.Goals["floor"] == 79,
                "Egg, coin, light and floor requirements are intact");
            Check(level.cabinetColorVersion == (coloredCabinet ? 1 : 0) && level.cabinetHitLimitPerTurn == 0 &&
                View(level).DisplayGoalsLive(null, board.Snapshot(), 0).Select(g => g.family).SequenceEqual(Families),
                "The finale has the expected cabinet rules and preserves objective display order");
            Check(level.fallingEggs && !level.refillBelowFixedObstacles && level.floorTransportVersion == 3 && !level.soilMode &&
                board.Pieces.Values.Count(p => p.family == "egg" && p.hp == 1 && p.FallsIn(level) && !p.Swappable) == 55,
                "Eggs fall without swapping, refill enters at the top, and floor updates at contact");
            Check(level.initialTiles.Length == 12 && level.initialPowerUps.Length == 0 &&
                board.Pieces.Values.Count(p => p.family == "gem" && RegularTiles402.Contains(p.color)) == 12 &&
                board.Pieces.Values.All(p => p.family != "power" && p.family != "coin" && p.family != "cabinet"),
                "The opening has twelve ordinary tiles and hides all Safe payloads");
            var safe = Safe(board.Pieces.Values);
            Check(safe != null && safe.x == 5 && safe.y == 0 && safe.safeWidth == 4 && safe.safeCoinCount == 12 &&
                safe.hp == 10 && safe.color == 2 && board.Pieces.Values.Count(p => p.ownerId == safe.id) == 16,
                "A fixed sixteen-cell Safe opens with a ten-heart lock");
            var seeds = new[] { board.Key(5, 2), board.Key(6, 2), board.Key(5, 3), board.Key(6, 3) };
            Check(board.CoveredFloor.SetEquals(seeds) && level.coveredFloorCells.All(c => board.At(c.x, c.y)?.ownerId == safe.id),
                "All four floor seeds begin beneath the concealed cabinet");
            var saved = board.Checkpoint();
            var cutout = Enumerable.Range(0, level.columns).First(x => !board.Inside(x, level.rows - 1));
            Check(!board.Tap(cutout, level.rows - 1).accepted &&
                JsonUtility.ToJson(saved) == JsonUtility.ToJson(board.Checkpoint()),
                "Input outside the top stair step preserves the opening");
            var openingSwap = new ReplayMove { kind = "swap", ax = 1, ay = 9, bx = 1, by = 10 };
            var probe = BoardModel.FromCheckpoint(level, saved);
            Check(Apply(probe, openingSwap).steps.FirstOrDefault(s => s.kind == "match")?.created.Any(p => p.family == "power") == true,
                "The ordinary four-match available at the opening creates a power");
            Checkpoint(board);

            var archive = Resources.Load<TextAsset>("HOTR_LegacyLevels467/C01_L050");
            Check(archive != null && ProfileJson.Hash(archive.text) == "60de42e723f1dc549077cafece898a2793a6706af6b9bed3b3e6b3b9776205ae",
                "Archived Review 368 definition has its original content hash");
            string hash = ProfileJson.Hash(archive.text);
            var prior = VersionedLevel117.Resolve(assets, 50, hash);
            Check(JsonUtility.ToJson(prior) == JsonUtility.ToJson(JsonUtility.FromJson<LevelData>(archive.text)) &&
                VersionedLevel117.ResolveGraphics(assets, 50, hash) == null && prior.movesProposal == 44 &&
                prior.initialPowerUps.Length == 4 && prior.refillBelowFixedObstacles && !prior.fallingEggs && prior.floorTransportVersion == 0,
                "Save recovery uses the former four starters and archived movement rules");
            Checkpoint(new BoardModel(prior));
            if(!coloredCabinet) return;

            const string previousHash = "95ecd7147e6dcbee7de70a3262e4fef45fb0e3f0bfa899cb08052315bdc2d1dc";
            var previous = Resources.Load<TextAsset>("HOTR_LegacyLevels468/C01_L050");
            Check(previous != null && ProfileJson.Hash(previous.text) == previousHash,
                "Review 467 Level 50 is retained byte-for-byte");
            var previousLevel = VersionedLevel117.Resolve(assets, 50, previousHash);
            Check(JsonUtility.ToJson(previousLevel) == JsonUtility.ToJson(JsonUtility.FromJson<LevelData>(previous.text)) &&
                VersionedLevel117.ResolveGraphics(assets, 50, previousHash) == null && previousLevel.cabinetColorVersion == 0,
                "Review 467 resolves its original uncolored cabinet and board graphics");
            CheckCabinetFixture(previousLevel, false);
            CheckCabinetFixture(level, true, doorOutput);
        }

        static void CheckCabinetFixture(LevelData level, bool colored, string doorOutput = null) {
            var board = new BoardModel(level);
            const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            var collectSafe = typeof(BoardModel).GetMethod("CollectSafeColor", PrivateInstance);
            var hit = typeof(BoardModel).GetMethod("Hit", PrivateInstance);
            Check(collectSafe != null && hit != null, "The targeted fixture uses production obstacle contacts");

            var reveal = new BoardStep { kind = "match", duration = 1.25f, before = board.Snapshot() };
            int contactIndex = 0;
            foreach(var stage in new[] { (color: 2, quota: 10), (color: 1, quota: 14), (color: 4, quota: 12) }) {
                var safe = Safe(board.Pieces.Values);
                Check(safe?.color == stage.color && safe.hp == stage.quota, "Safe lock color and quota are unchanged");
                for(int i = 0; i < stage.quota; i++) {
                    float at = .125f + contactIndex++ * .0625f;
                    collectSafe.Invoke(board, new object[] { stage.color, reveal, at });
                    if(!colored) continue;
                    var before = SafePresentation416.Visible(reveal.before, reveal, at - .001f, finaleLock: true);
                    Check(before?.color == stage.color && before.hp == stage.quota - i &&
                        SafePresentation416.CounterCell(before) == new Vector2(6.5f, 1.5f),
                        "The centered Safe badge keeps the prior color and quota before the contact");
                    var visible = SafePresentation416.Visible(reveal.before, reveal, at, finaleLock: true);
                    var model = Safe(board.Pieces.Values);
                    Check(model == null ? visible == null : visible?.color == model.color && visible.hp == model.hp &&
                        SafePresentation416.CounterCell(visible) == new Vector2(6.5f, 1.5f),
                        "The badge matches the model on the contact tick, including phase changes and retirement");
                    report.safeCounterContacts++;
                }
            }
            if(colored) {
                report.safeCounterHidden = SafePresentation416.Visible(board.Snapshot(), null, 0, finaleLock: true) == null;
                Check(report.safeCounterContacts == 36 && report.safeCounterHidden,
                    "The three phases produce 36 timed badge contacts and no badge remains after reveal");
            }
            if(doorOutput != null) {
                reveal.after = board.Snapshot();
                CheckSafeDoors(level, reveal, doorOutput);
            }
            var cabinet = board.At(5, 2);
            Check(cabinet?.family == "cabinet" && cabinet.IsAnchor && cabinet.hp == 5 &&
                board.Pieces.Values.Count(p => p.ownerId == cabinet.id && p.color == (colored ? 15 : -1)) == 4 &&
                board.Goals["coin"] == 12 && board.Goals["rainlight"] == 4 && board.Goals["floor"] == 79,
                "The final lock reveals one closed 2x2 cabinet, twelve coins, and all covered goals intact");
            var afterReveal = board.Checkpoint();
            Check(afterReveal.version == (colored ? 8 : 3), "The cabinet checkpoint uses the version of its saved attempt");
            Checkpoint(board);

            var touches = new BoardStep { kind = "match", duration = 1.25f, before = board.Snapshot() };
            void CabinetHit(string activation, int color) => hit.Invoke(board, new object[] { cabinet, touches, .1f, activation, false, color });
            CabinetHit("open", 2);
            Check(cabinet.hp == 4 && touches.collections.Count == 0 && board.Goals["rainlight"] == 4,
                "The first cabinet contact opens the case without collecting a light");
            Checkpoint(board);
            if(!colored) {
                CabinetHit("legacy-red-1", 2);
                CabinetHit("legacy-red-2", 2);
                Check(cabinet.hp == 2 && touches.collections.Count == 2 && touches.collections.All(c => c.color < 0),
                    "A resumed Review 467 cabinet keeps its fixed-order uncolored collection");
                Checkpoint(board);
                return;
            }

            var view = View(level);
            var closed = view.Sample(null, touches.before, 0, 0).Single(p => p.key == "cabinetClosed431");
            var opened = view.Sample(null, board.Snapshot(), 0, 0);
            var frame = opened.Single(p => p.key == "cabinetFrame431");
            Check(closed.pieceId == cabinet.id && frame.pieceId == cabinet.id && closed.masked && frame.masked &&
                Mathf.Approximately(closed.x, 5.5f) && Mathf.Approximately(closed.y, 2.5f) &&
                Mathf.Approximately(frame.x, 5.5f) && Mathf.Approximately(frame.y, 2.5f),
                "Approved closed and open cabinet frames are centered in their 2x2 footprint");
            var bulbs = opened.Where(p => p.key == "cabinetLight431").ToArray();
            Check(bulbs.Length == 4, "The open cabinet renders four separate bulbs");
            for(int slot = 0; slot < LampColors.Length; slot++) {
                var bulb = bulbs.Single(p => p.atlas == slot);
                var tint = BoardPresentation.CabinetTint431(LampColors[slot]);
                Check(bulb.pieceId == cabinet.id && bulb.masked &&
                    Mathf.Approximately(bulb.x, 5.5f + (slot % 2 == 0 ? -.25f : .25f)) &&
                    Mathf.Approximately(bulb.y, 2.5f + (slot < 2 ? .16f : -.38f)) &&
                    Mathf.Approximately(bulb.red, tint.r) && Mathf.Approximately(bulb.green, tint.g) && Mathf.Approximately(bulb.blue, tint.b),
                    "Each lamp uses the approved palette and stays in its cabinet slot");
            }
            report.cabinetRenderedLights = bulbs.Length;
            CabinetHit("wrong-color", -1);
            Check(cabinet.color == 15 && cabinet.hp == 4 && touches.collections.Count == 0,
                "An indirect contact without a matching color leaves all four lights intact");
            CabinetHit("red", 2);
            CabinetHit("repeat-red", 2);
            Check(cabinet.color == 11 && cabinet.hp == 3 && touches.collections.Count == 1 &&
                touches.collections[0].color == 2 && board.Goals["rainlight"] == 3,
                "A repeated color leaves the other three lights intact");
            Checkpoint(board);
            foreach(int color in new[] { 4, 1, 5 }) CabinetHit("color-" + color, color);
            Check(touches.collections.Select(c => c.color).SequenceEqual(new[] { 2, 4, 1, 5 }) &&
                touches.removed.Single().piece.id == cabinet.id && board.Goals["rainlight"] == 0 &&
                level.coveredFloorCells.All(c => board.At(c.x, c.y) == null),
                "Four unique color contacts collect four bulbs and retire the full cabinet");
            Checkpoint(board);
        }

        static void CheckSafeDoors(LevelData level, BoardStep reveal, string output) {
            Check(level.safeDoorVisual469 == 1 && SafePresentation416.EnabledFor(level),
                "The fresh finale opts into the approved Safe body");
            var parent = new GameObject("Level 50 Safe render verification");
            var cameraObject = new GameObject("Level 50 Safe verification camera");
            try {
                using(var visual = new SafeVisual416(level, parent.transform)) {
                    var anchor = Safe(reveal.before.pieces);
                    var midpoint = SafePresentation416.CounterCell(anchor);
                    var center = new Vector3(midpoint.x - (level.columns - 1) * .5f, midpoint.y - (level.rows - 1) * .5f);
                    var history = new[] { new TimedStep { step = reveal, start = 0 } };
                    visual.Sample(reveal.before, reveal, 0, 0, history);
                    var meshes = parent.GetComponentsInChildren<MeshFilter>();
                    Check(visual.Visible && !visual.Opening && meshes.Length == 3 &&
                        midpoint == new Vector2(6.5f, 1.5f) && visual.Preview.texture == Resources.Load<Texture2D>("HOTR_Safe416/Safe"),
                        "One fixed frame and both approved doors share the centered Safe artwork");
                    foreach(var mesh in meshes) {
                        var bounds = mesh.GetComponent<MeshRenderer>().bounds;
                        Check(mesh.transform.position == center && bounds.min.x >= center.x - 2.001f &&
                            bounds.max.x <= center.x + 2.001f && bounds.min.y >= center.y - 2.001f && bounds.max.y <= center.y + 2.001f,
                            "The frame and doors stay within the Safe's four-by-four footprint");
                        mesh.gameObject.layer = 31;
                    }
                    var frame = meshes.Single(m => m.name == "Fixed safe frame");
                    var doors = meshes.Where(m => m != frame).ToArray();
                    Check(Mathf.Approximately(frame.GetComponent<MeshRenderer>().bounds.size.x, 4) &&
                        Mathf.Approximately(frame.GetComponent<MeshRenderer>().bounds.size.y, 4),
                        "The fixed frame fills the four-by-four footprint without stretching it");
                    var doorWidths = doors.Select(d => d.sharedMesh.bounds.size.x).ToArray();
                    var camera = cameraObject.AddComponent<Camera>();
                    camera.transform.position = center + Vector3.back * 10;
                    camera.orthographic = true;
                    camera.orthographicSize = 2.25f;
                    camera.clearFlags = CameraClearFlags.SolidColor;
                    camera.backgroundColor = Color.clear;
                    camera.cullingMask = 1 << 31;
                    SampleSafeGpu(camera, output, "NativeSafeClosed.png", true);

                    var openContact = reveal.removed.Single(r => r.cause == "safe_open").time;
                    var intermediate = reveal.damage.Where(d => d.family == "safe" && d.afterHP == 0 && d.time < openContact).ToArray();
                    Check(intermediate.Length == 2, "The first two lock phases finish before the door contact");
                    foreach(var phase in intermediate) {
                        visual.Sample(reveal.before, reveal, phase.time, phase.time, history);
                        Check(visual.Visible && !visual.Opening && doors.Select(d => d.sharedMesh.bounds.size.x).SequenceEqual(doorWidths),
                            "Changing the required color leaves both doors closed");
                    }
                    visual.Sample(reveal.before, reveal, openContact - .001f, openContact - .001f, history);
                    Check(visual.Visible && !visual.Opening, "The Safe remains closed before the final contact");
                    visual.Sample(reveal.before, reveal, openContact, openContact, history);
                    Check(visual.Visible && visual.Opening && Mathf.Approximately(visual.OpeningAge, 0),
                        "The final lock starts one door animation at the contact time");
                    float midway = openContact + .32f;
                    visual.Sample(reveal.before, reveal, midway, midway, history);
                    Check(visual.Visible && visual.Opening && doors.Select((d, i) => d.sharedMesh.bounds.size.x < doorWidths[i] * .65f).All(v => v) &&
                        Mathf.Approximately(frame.GetComponent<MeshRenderer>().bounds.size.x, 4),
                        "Both doors fold aside while the Safe frame remains fixed");
                    SampleSafeGpu(camera, output, "NativeSafeOpening.png", true);

                    float late = openContact + .52f;
                    visual.Sample(reveal.before, reveal, late, late, history);
                    Check(visual.Opening && frame.sharedMesh.colors.All(c => c.a > 0 && c.a < .5f),
                        "The fixed frame fades at the end of the door animation");
                    float settled = openContact + SafeVisual416.OpenSeconds + .01f;
                    visual.Sample(reveal.after, null, 0, settled, history);
                    Check(!visual.Visible && !visual.Opening && Safe(reveal.after.pieces) == null &&
                        reveal.after.pieces.Count(p => p.family == "coin") == 12 &&
                        reveal.after.pieces.Count(p => p.family == "cabinet" && p.IsAnchor) == 1,
                        "Only the revealed coin and cabinet payload remains after the doors retire");
                    SampleSafeGpu(camera, output, "NativeSafeRetired.png", false);
                }
            } finally {
                UnityEngine.Object.DestroyImmediate(cameraObject);
                UnityEngine.Object.DestroyImmediate(parent);
            }
        }

        static void SampleSafeGpu(Camera camera, string output, string filename, bool expectSafe) {
            if(SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            const int size = 384;
            var target = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32);
            var image = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var previous = RenderTexture.active;
            try {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                image.Apply();
                var pixels = image.GetPixels32();
                Check(pixels.Any(p => p.a > 32) == expectSafe && !pixels.Any(p => p.a > 200 && p.r > 245 && p.g < 10 && p.b > 245),
                    "GPU Safe render has the expected visible artwork and material: " + filename);
                File.WriteAllBytes(Path.Combine(output, filename), image.EncodeToPNG());
                report.safeDoorGpuSamples++;
            } finally {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(image);
            }
        }

        static double Progress(BoardModel board, int trial) {
            var safe = Safe(board.Pieces.Values);
            int locks = safe == null ? 36 : safe.color == 2 ? 10 - safe.hp : safe.color == 1 ? 24 - safe.hp : 36 - safe.hp;
            return (55 - board.Goals["egg"]) * 3 + (12 - board.Goals["coin"]) * 5 +
                (4 - board.Goals["rainlight"]) * 10 + (79 - board.Goals["floor"]) * (trial % 3 == 0 ? 2 : trial % 3 == 1 ? 3.5 : 5) +
                locks * (trial % 2 == 0 ? 2.5 : 4);
        }

        static List<ReplayMove> FindClear(LevelData level) {
            int leastRemaining = int.MaxValue;
            for(int trial = 0; trial < 128; trial++) {
                report.trials++;
                var random = new System.Random(467050 + trial * 101);
                var board = new BoardModel(level);
                var route = new List<ReplayMove>();
                while(board.Status == "Playing" && route.Count < level.movesProposal) {
                    var saved = board.Checkpoint();
                    ReplayMove best = null;
                    double bestScore = double.NegativeInfinity;
                    foreach(var move in Choices(board).OrderBy(_ => random.Next()).Take(60)) {
                        var probe = BoardModel.FromCheckpoint(level, saved);
                        var turn = Apply(probe, move);
                        if(!turn.accepted || (probe.Status != "Playing" && probe.Status != "Won" && probe.Status != "Out of moves"))
                            continue;
                        double score = Progress(probe, trial) * 40 + probe.Pieces.Values.Count(p => p.family == "power") * 15 +
                            random.NextDouble() * (trial == 0 ? .5 : 155) + (probe.Status == "Won" ? 100000 : 0);
                        if(score > bestScore) { best = move; bestScore = score; }
                    }
                    if(best == null) break;
                    Apply(board, best);
                    route.Add(best);
                }
                leastRemaining = Math.Min(leastRemaining, board.Goals.Values.Sum());
                if(board.Status == "Won" && board.Pieces.Count == board.Active.Count) return route;
            }
            throw new InvalidOperationException("No full clear within " + level.movesProposal + " moves. Best remaining objectives: " + leastRemaining);
        }

        static bool IsShell(DrawSprite sprite) => sprite.key.StartsWith("eggShell401_", StringComparison.Ordinal);

        static void CheckShells(LevelData level, BoardStep step) {
            var damage = step.damage.First(d => d.family == "egg" && d.afterHP == 0);
            var view = View(level);
            view.Add(step, 0);
            var early = view.Sample(step, step.before, damage.time + .12f, 0).Where(IsShell).ToArray();
            var late = view.Sample(step, step.before, damage.time + .86f, 0).Where(IsShell).ToArray();
            Check(early.Length >= 6 && late.Length >= 6 && late.All(s => s.masked) &&
                early.Any(s => late.Any(t => t.key == s.key && t.y < s.y - 2 && t.alpha < s.alpha && t.alpha > 0)),
                "Egg fragments are animated, board-masked, and fade after falling");
        }

        static void InspectContacts(LevelData level, BoardStep step, HashSet<int> covered, HashSet<int> newFloor,
            HashSet<int> lockColors, HashSet<int> cabinetColors, int turnNumber) {
            foreach(var damage in step.damage.Where(d => d.family == "safe")) {
                int color = int.Parse(damage.activation.Substring("collected_color_".Length));
                Check(damage.activation.StartsWith("collected_color_", StringComparison.Ordinal) &&
                    damage.beforeHP == damage.afterHP + 1 && (color == 2 || color == 1 || color == 4),
                    "Each Safe contact credits one matching regular tile");
                lockColors.Add(color);
            }
            if(step.removed.Any(r => r.piece.family == "safe" && r.cause == "safe_open")) {
                report.safeOpenings++;
                report.firstSafeRevealMove = turnNumber;
                Check(lockColors.SetEquals(new[] { 2, 1, 4 }) &&
                    step.created.Count(p => p.family == "coin") == 12 &&
                    step.created.Count(p => p.family == "cabinet" && p.x >= 5 && p.x <= 6 && p.y >= 2 && p.y <= 3 &&
                        p.hp == 5 && p.color == (level.cabinetColorVersion == 1 ? 15 : -1)) == 4,
                    "Three locks reveal twelve coins and one 2x2 cabinet at the protected floor seeds");
                report.cabinetReveals++;
            }
            report.eggs += step.removed.Count(r => r.piece.family == "egg");
            report.coins += step.removed.Count(r => r.piece.family == "coin");
            foreach(var damage in step.damage.Where(d => d.family == "cabinet")) {
                report.cabinetContacts++;
                if(damage.beforeHP == 5 && damage.afterHP == 4) report.cabinetOpenContacts++;
            }
            foreach(var collection in step.collections.Where(c => c.family == "rainlight")) {
                report.lights += collection.amount;
                if(level.cabinetColorVersion == 1)
                    Check(collection.amount == 1 && LampColors.Contains(collection.color) && cabinetColors.Add(collection.color),
                        "A real route collects each approved bulb color once");
            }
            if(step.removed.Any(r => r.piece.family == "cabinet" && r.cause == "obstacle")) {
                report.cabinets++;
                report.firstCabinetClearMove = turnNumber;
            }
            foreach(var change in step.floorChanges) {
                int key = change.y * level.columns + change.x;
                Check(covered.Add(key) && newFloor.Add(key), "A floor cell is covered once");
                report.floor++;
                if(report.firstFloorMove == 0) report.firstFloorMove = turnNumber;
                Check(report.firstSafeRevealMove > 0 && report.firstSafeRevealMove <= turnNumber,
                    "Floor stays isolated until the Safe reveals its payload");
            }
            var before = step.before.pieces.ToDictionary(p => p.id);
            foreach(var motion in step.motion) {
                if(motion.spawned) {
                    var spawn = level.spawnPoints.Single(c => c.x == motion.fromX);
                    Check(motion.fromY > spawn.y && level.activeCells.Any(c => c.x == motion.toX && c.y == motion.toY),
                        "Every new tile enters from its authored top opening");
                    report.spawns++;
                } else if(before.TryGetValue(motion.id, out var piece) && piece.family == "egg") {
                    Check(step.kind == "gravity" && motion.toY < motion.fromY, "Eggs descend in a gravity step");
                    report.eggMotions++;
                }
            }
        }

        static void CheckFloorPlayback(LevelData level, TurnResult turn, HashSet<int> newFloor) {
            var playback = BoardPlayback.Build(turn.steps, level);
            var contacts = playback.SelectMany(s => s.floorChanges.Select(c => c.y * level.columns + c.x)).ToArray();
            Check(contacts.Length == newFloor.Count && newFloor.SetEquals(contacts), "Playback shows every floor contact exactly once");
            var view = View(level);
            foreach(var step in playback.Where(s => s.floorChanges.Count != 0)) {
                int opening = step.before.goals.Single(g => g.family == "floor").count;
                float last = step.floorChanges.Max(c => c.time);
                Check(view.DisplayGoalsLive(step, step.before, -.001f).Single(g => g.family == "floor").count == opening &&
                    view.DisplayGoalsLive(step, step.before, last + .001f).Single(g => g.family == "floor").count == opening - step.floorChanges.Count,
                    "Floor HUD changes only at the visible contact times");
            }
        }

        static CampaignReplay VerifyClear(LevelData level, List<ReplayMove> route) {
            var board = new BoardModel(level);
            var covered = new HashSet<int>(board.CoveredFloor);
            var lockColors = new HashSet<int>();
            var cabinetColors = new HashSet<int>();
            bool shellsChecked = false;
            foreach(var move in route) {
                int priorMoves = board.Moves;
                move.before = CampaignReplayRules.Fingerprint(board);
                var turn = Apply(board, move);
                move.after = CampaignReplayRules.Fingerprint(board);
                Check(turn.accepted && board.Moves == priorMoves - 1, "Checked action accepts once and costs one move");
                Checkpoint(board);
                report.maxVacancies = Math.Max(report.maxVacancies, board.Active.Count - board.Pieces.Count);
                if(report.movesUsed++ == 0) {
                    report.firstEggs = board.Goals["egg"];
                    report.firstCoins = board.Goals["coin"];
                    report.firstLights = board.Goals["rainlight"];
                    report.firstFloor = board.Goals["floor"];
                }
                foreach(int vacant in board.Active.Except(board.Pieces.Keys).OrderBy(k => k))
                    report.settledVacancies.Add($"Move {report.movesUsed}: ({vacant % level.columns},{vacant / level.columns})");
                var newFloor = new HashSet<int>();
                foreach(var step in turn.steps) {
                    if(!shellsChecked && step.damage.Any(d => d.family == "egg" && d.afterHP == 0)) {
                        CheckShells(level, step);
                        shellsChecked = true;
                    }
                    InspectContacts(level, step, covered, newFloor, lockColors, cabinetColors, report.movesUsed);
                }
                Check(covered.SetEquals(board.CoveredFloor) && covered.IsSubsetOf(board.Active),
                    "Timed floor contacts reconcile with settled coverage inside the board");
                CheckFloorPlayback(level, turn, newFloor);
            }
            report.finalVacancies = board.Active.Count - board.Pieces.Count;
            Check(board.Status == "Won" && board.Goals.Values.All(n => n == 0) && report.finalVacancies == 0 &&
                shellsChecked && report.eggs == 55 && report.eggMotions > 0 && report.coins == 12 && report.lights == 4 &&
                report.safeOpenings == 1 && report.cabinetReveals == 1 && report.cabinets == 1 && report.floor == 79 && report.spawns > 0,
                "All four goals and concealed payloads settle exactly once, with no final vacancies");
            Check(report.cabinetContacts == 5 && report.cabinetOpenContacts == 1 &&
                (level.cabinetColorVersion == 0 || cabinetColors.SetEquals(LampColors)),
                "The cabinet opens once and receives exactly four collection contacts");
            report.cabinetColors = LampColors.Where(cabinetColors.Contains).ToArray();
            report.movesLeft = board.Moves;
            report.path = route.ToArray();
            var replay = new CampaignReplay { level = 50, seed = level.tileSeed, budget = level.movesProposal,
                expectedStatus = "Won", actions = report.path };
            CampaignValidation.ValidateReplayContract(replay, level);
            return replay;
        }

        static void CheckDoorPredecessor(M46Assets assets, CampaignReplay replay) {
            const string hash = "6d711765acfed2bee6a33073351dad9faecbbbc106754af2a4042f15cee166f3";
            var archived = Resources.Load<TextAsset>("HOTR_LegacyLevels469/C01_L050");
            Check(archived != null && ProfileJson.Hash(archived.text) == hash, "Review 468 retains its exact saved definition");
            var previous = VersionedLevel117.Resolve(assets, 50, hash);
            Check(JsonUtility.ToJson(previous) == JsonUtility.ToJson(JsonUtility.FromJson<LevelData>(archived.text)) &&
                previous.safeDoorVisual469 == 0 && previous.cabinetColorVersion == 1 && !SafePresentation416.EnabledFor(previous) &&
                VersionedLevel117.ResolveGraphics(assets, 50, hash) == null,
                "Saved Review 468 attempts keep their former Safe artwork and colored cabinet rules");
            var priorBoard = new BoardModel(previous);
            Checkpoint(priorBoard);
            foreach(var move in replay.actions) {
                Check(move.before == CampaignReplayRules.Fingerprint(priorBoard) && Apply(priorBoard, move).accepted &&
                    move.after == CampaignReplayRules.Fingerprint(priorBoard),
                    "The revised Safe artwork preserves the exact gameplay state on every replay action");
            }
            report.unchangedSafeRules = priorBoard.Status == "Won" && priorBoard.Moves == report.movesLeft;
            Check(report.unchangedSafeRules, "The archived and current Safe designs settle the same winning route");
        }

        public static void Run() {
            string output = Environment.GetEnvironmentVariable("HOTR_REVIEW469_NATIVE_OUTPUT");
            int review = 469;
            if(string.IsNullOrWhiteSpace(output)) {
                output = Environment.GetEnvironmentVariable("HOTR_REVIEW468_NATIVE_OUTPUT");
                review = 468;
            }
            if(string.IsNullOrWhiteSpace(output)) {
                output = Environment.GetEnvironmentVariable("HOTR_REVIEW467_NATIVE_OUTPUT");
                review = 467;
            }
            if(string.IsNullOrWhiteSpace(output)) throw new InvalidOperationException("Level 50 report directory is required");
            Directory.CreateDirectory(output);
            report = new Report { status = "FAIL_LEVEL50_NATIVE" + review };
            int exit = 1;
            try {
                var assets = AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");
                Check(assets != null && assets.levels[49] != null, "Active Level 50 definition exists");
                CheckMainAsset(assets);
                var definition = review < 469 ? Resources.Load<TextAsset>("HOTR_LegacyLevels" + (review + 1) + "/C01_L050") : null;
                if(definition == null) definition = assets.levels[49];
                var level = JsonUtility.FromJson<LevelData>(definition.text);
                CheckOpening(assets, level, review >= 468, review == 469 ? output : null);
                var replay = VerifyClear(level, FindClear(level));
                if(review == 469) CheckDoorPredecessor(assets, replay);
                File.WriteAllText(Path.Combine(output, "CheckedReplay.json"), JsonUtility.ToJson(replay, true));
                report.status = "PASS_LEVEL50_NATIVE" + review;
                exit = 0;
            } catch(Exception exception) {
                report.error = exception.ToString();
            }
            File.WriteAllText(Path.Combine(output, "NativeChecks.json"), JsonUtility.ToJson(report, true));
            EditorApplication.Exit(exit);
        }
    }
}
#endif
