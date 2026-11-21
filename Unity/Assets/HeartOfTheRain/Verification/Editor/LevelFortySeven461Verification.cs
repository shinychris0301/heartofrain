#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class LevelFortySeven461Verification {
        [Serializable] sealed class Move {
            public string kind;
            public int ax, ay, bx, by;

            public TurnResult Apply(BoardModel board) => kind == "tap"
                ? board.Tap(ax, ay)
                : board.Swap(ax, ay, bx, by);
        }

        [Serializable] sealed class Report {
            public string status = "FAIL", error;
            public int checks, movesUsed, movesLeft, crates, spirits, soil, boxes, spawns;
            public Move[] path;
        }

        static Report report;

        static void Check(bool valid, string description) {
            report.checks++;
            if(!valid) throw new InvalidOperationException(description);
        }

        static void Checkpoint(BoardModel board) {
            board.Validate();
            var saved = board.Checkpoint();
            Check(JsonUtility.ToJson(saved) ==
                JsonUtility.ToJson(BoardModel.FromCheckpoint(board.Level, saved).Checkpoint()),
                "Checkpoint preserves soil, obstacles and RNG");
        }

        static void CheckOpening(M46Assets assets, LevelData level) {
            var board = new BoardModel(level);
            board.ValidateCampaignOpening();
            Check(level.columns == 9 && level.rows == 10 && board.Active.Count == 86 &&
                board.Pieces.Count == 86 && level.initialTiles.Length == 12 &&
                !board.Pieces.Values.Any(p => p.family == "power"), "86-cell opening with ordinary tiles");
            Check(board.Moves == 24 && board.Goals["crate"] == 34 &&
                board.Goals["ghost"] == 30 && board.Goals["floor"] == 40 &&
                board.CoveredFloor.Count == 46 && level.soilMode, "Budget and three independent objectives");
            Check(!board.Inside(4, 8) && board.Inside(5, 9) && board.Inside(5, 8) &&
                !board.Swap(3, 8, 4, 8).accepted && board.Moves == 24, "Cutout is inactive and cannot consume a move");
            Check(board.At(5, 9)?.family == "ghostbox" &&
                level.spawnPoints.Single(p => p.x == 5).y == 9,
                "The top of column six begins with a Spirit Box over the column's refill entry");
            Checkpoint(board);

            Check(new[] { new Cell(3, 6), new Cell(0, 4), new Cell(4, 4) }.All(p =>
                board.At(p.x, p.y)?.family == "crate" && board.At(p.x, p.y).hp == 2 &&
                board.CoveredFloor.Contains(board.Key(p.x, p.y))),
                "The requested crate positions in rows four and six have two-hit crates without soil");
            Check(Enumerable.Range(5, 4).All(x => board.At(x, 5)?.family == "ghostbox") &&
                board.At(5, 3)?.family == "ghostbox",
                "Row five columns six through nine and row seven column six have Spirit Boxes");
            var firstMatch = new BoardModel(level).Swap(2, 7, 3, 7);
            Check(firstMatch.accepted && firstMatch.steps.Any(step => step.damage.Any(d =>
                d.family == "crate" && d.x == 2 && d.y == 6)),
                "An opening match damages the crate bank");


            var bank = board.Pieces.Values.Where(p => p.family == "ghostbox").ToArray();
            var soilCells = new HashSet<int>(board.Active.Except(board.CoveredFloor));
            Check(bank.Length == 40 && soilCells.SetEquals(bank.Select(p => board.Key(p.x, p.y))),
                "Every Spirit Box opens over exactly one soil cell");
            var box = bank[0];
            var floorKey = board.Key(box.x, box.y);
            var cover = typeof(BoardModel).GetMethod("CoverFloor", BindingFlags.Instance | BindingFlags.NonPublic);
            var hit = typeof(BoardModel).GetMethod("Hit", BindingFlags.Instance | BindingFlags.NonPublic);
            var step = new BoardStep { before = board.Snapshot() };
            cover.Invoke(board, new object[] { new[] { floorKey }, step, .1f });
            Check(board.Goals["floor"] == 40, "An intact box protects the soil underneath");
            foreach(var target in bank.Take(30))
                hit.Invoke(board, new object[] { target, step, .25f, "box-" + target.id, true, -1 });
            Check(board.Goals["ghost"] == 0 && board.Goals["floor"] == 40 &&
                step.removed.Count(p => p.cause == "ghost_release") == 40,
                "The spirit quota retires the bank and leaves the soil objective intact");
            cover.Invoke(board, new object[] { new[] { floorKey, floorKey }, step, .3f });
            Check(board.Goals["floor"] == 39 && step.floorChanges.Count == 1 &&
                step.floorChanges[0].time >= step.removed.Single(p => p.piece.id == box.id).time,
                "A floor contact counts once and waits for the box exit animation");

            const string oldHash = "3e9cc7666d6ebf7d6738ee8ae15519d27711fbf154cff9c5966eeafb07f526bb";
            var previous = new BoardModel(VersionedLevel117.Resolve(assets, 47, oldHash));
            Check(previous.Moves == 20 && previous.At(2, 6)?.family == "crate" &&
                previous.At(5, 5)?.family == "ghostbox" &&
                VersionedLevel117.ResolveGraphics(assets, 47, oldHash) == null,
                "Existing attempts use the exact previous twenty-move opening and procedural graphics");
            Check(previous.Swap(2, 7, 3, 7).accepted, "Previous opening move can still settle");
            Checkpoint(previous);

            const string prior24Hash = "2e6ca9ecfa534963b6afd66e06018577cafc0f6c2a4c836b01c7814d17e09362";
            var prior24 = new BoardModel(VersionedLevel117.Resolve(assets, 47, prior24Hash));
            Check(prior24.Moves == 24 && !prior24.Inside(5, 9) && prior24.At(5, 3)?.family == "ghostbox" &&
                VersionedLevel117.ResolveGraphics(assets, 47, prior24Hash) == null,
                "Saved attempts from the former 24-move board retain their cutout and Spirit Box");
            Check(prior24.Swap(2, 7, 3, 7).accepted, "Former 24-move opening still settles");
            Checkpoint(prior24);

            const string sixthColumnHash = "61c51011c59b197a8570a4c2d1eaa1ce6bd8864de6eb9d34dfcab373e0faf19e";
            var priorSixthColumn = new BoardModel(VersionedLevel117.Resolve(assets, 47, sixthColumnHash));
            Check(priorSixthColumn.At(2, 6)?.family == "ghostbox" &&
                priorSixthColumn.At(4, 3)?.family == "ghostbox" && priorSixthColumn.At(5, 3)?.family == "crate" &&
                VersionedLevel117.ResolveGraphics(assets, 47, sixthColumnHash) == null,
                "In-progress attempts keep the previous Spirit Box placements");
            Check(priorSixthColumn.Swap(2, 7, 3, 7).accepted, "The sixth-column opening still settles");
            Checkpoint(priorSixthColumn);

            const string groupedBanksHash = "64fc5ebba395ebebdfc5bd97597e6ef64e8db0a04369a578f5a8ed7c2f702317";
            var groupedBanks = new BoardModel(VersionedLevel117.Resolve(assets, 47, groupedBanksHash));
            Check(groupedBanks.At(0, 4)?.family == "crate" && groupedBanks.At(4, 5)?.family == "ghostbox" &&
                groupedBanks.Goals["floor"] == 40 &&
                VersionedLevel117.ResolveGraphics(assets, 47, groupedBanksHash) == null,
                "Previously saved attempts keep the grouped banks and their original objectives");
            Check(groupedBanks.Swap(2, 7, 3, 7).accepted, "The grouped-banks opening still settles");
            Checkpoint(groupedBanks);

            const string crateRowHash = "aa4c708a9084300e739e23d47f93bfe51a3210c2921adb972513056f852492f2";
            var crateRow = new BoardModel(VersionedLevel117.Resolve(assets, 47, crateRowHash));
            Check(crateRow.At(5, 9)?.family == "gem" && crateRow.At(5, 5)?.family == "crate" &&
                crateRow.At(0, 4)?.family == "gem" && crateRow.Goals["floor"] == 36 &&
                VersionedLevel117.ResolveGraphics(assets, 47, crateRowHash) == null,
                "The prior crate-row layout and exposed soil stay available to saved attempts");
            Check(crateRow.Swap(2, 7, 3, 7).accepted, "The crate-row board still accepts its opening");
            Checkpoint(crateRow);


            foreach(string folder in new[] {
                "HOTR_LegacyLevels462", "HOTR_LegacyLevels461", "HOTR_LegacyLevels460", "HOTR_LegacyLevels363"
            }) {
                var archived = Resources.Load<TextAsset>(folder + "/C01_L047");
                Check(archived, "Archived definition is packaged");
                string hash = ProfileJson.Hash(archived.text);
                var prior = VersionedLevel117.Resolve(assets, 47, hash);
                var graphics = VersionedLevel117.ResolveGraphics(assets, 47, hash);
                bool archivedGraphics = folder == "HOTR_LegacyLevels363";
                bool priorSoil = folder == "HOTR_LegacyLevels462";
                int expectedRows = archivedGraphics ? 9 : priorSoil ? 10 : 11;
                Check(prior.rows == expectedRows && prior.soilMode == priorSoil &&
                    (graphics != null) == archivedGraphics,
                    "Saved hash loads its original board and graphics: " + folder);
                if(priorSoil)
                    Check(prior.obstacles.Count(o => o.family == "ghostbox") == 36 &&
                        prior.initialTiles.Length == 17, "Review 461 saves retain their 36-box opening");
                Checkpoint(new BoardModel(prior));
            }
        }

        static IEnumerable<Move> Moves(BoardModel board) {
            foreach(var piece in board.Pieces.Values.Where(p => p.family == "power"))
                yield return new Move { kind = "tap", ax = piece.x, ay = piece.y };
            foreach(var swap in board.LegalSwaps())
                yield return new Move {
                    kind = "swap", ax = swap[0].x, ay = swap[0].y, bx = swap[1].x, by = swap[1].y
                };
        }

        static List<Move> FindClear(LevelData level) {
            int leastRemaining = int.MaxValue;
            for(int trial = 0; trial < 120; trial++) {
                var random = new System.Random(461047 + trial);
                var board = new BoardModel(level);
                var route = new List<Move>();
                while(board.Status == "Playing") {
                    var checkpoint = board.Checkpoint();
                    Move best = null;
                    double bestScore = double.NegativeInfinity;
                    foreach(var move in Moves(board)) {
                        var candidate = BoardModel.FromCheckpoint(level, checkpoint);
                        if(!move.Apply(candidate).accepted ||
                            (candidate.Status != "Playing" && candidate.Status != "Won")) continue;
                        double score = -(candidate.Pieces.Values.Where(p => p.family == "crate").Sum(p => p.hp) * 25
                            + candidate.Goals["ghost"] * (trial % 3 == 0 ? 160 : 115)
                            + candidate.Goals["floor"] * (trial % 3 == 1 ? 135 : 90))
                            + candidate.Pieces.Values.Count(p => p.family == "power") * 35
                            + random.NextDouble() * (trial == 0 ? 1 : 120)
                            + (candidate.Status == "Won" ? 100000 : 0);
                        if(score > bestScore) { best = move; bestScore = score; }
                    }
                    if(best == null) break;
                    best.Apply(board);
                    route.Add(best);
                }
                leastRemaining = Math.Min(leastRemaining, board.Goals.Values.Sum());
                if(board.Status == "Won") return route;
            }
            throw new InvalidOperationException("No 24-move clear found. Best remaining goal count: " + leastRemaining);
        }

        static void VerifyClear(LevelData level, List<Move> route) {
            var board = new BoardModel(level);
            var soil = new HashSet<int>(board.Active.Except(board.CoveredFloor));
            foreach(var move in route) {
                var turn = move.Apply(board);
                Check(turn.accepted, "Verified route uses accepted player inputs");
                Checkpoint(board);
                foreach(var step in turn.steps) {
                    report.crates += step.removed.Count(p => p.piece.family == "crate" && p.cause == "obstacle");
                    report.boxes += step.removed.Count(p => p.cause == "ghost_release");
                    report.spirits += step.collections.Where(p => p.family == "ghost").Sum(p => p.amount);
                    foreach(var change in step.floorChanges) {
                        Check(soil.Remove(board.Key(change.x, change.y)), "Soil clears once at an authored cell");
                        report.soil++;
                    }
                    foreach(var motion in step.motion.Where(m => m.spawned)) {
                        var entry = level.spawnPoints.Single(p => p.x == motion.fromX);
                        Check(motion.fromY > entry.y && board.Inside((int)motion.toX, (int)motion.toY),
                            "Refill starts above the authored column entry and lands in bounds");
                        report.spawns++;
                    }
                }
            }
            Check(board.Status == "Won" && soil.Count == 0 && report.soil == 40 &&
                report.crates == 34 && report.spirits == 30 && report.boxes == 40 && report.spawns > 0,
                "All three goals complete within the move budget");
            report.movesUsed = route.Count;
            report.movesLeft = board.Moves;
            report.path = route.ToArray();
        }

        static void VerifyVisuals(LevelData level) {
            var root = new GameObject("Level 47 soil geometry");
            try {
                var board = new BoardModel(level);
                using(var floor = new CoveredFloorVisual255(level))
                using(var soil = new ConnectedSoil443(level, root.transform)) {
                    Check(floor.Mask.texture.width == 606 && floor.Mask.texture.height == 670 &&
                        floor.Tile.name.StartsWith("Soil_Icon_R2"), "Ten-row production mask and soil HUD icon");
                    VerifyMask(floor.Mask.texture, board);
                    soil.SetCoverage(board.Active.Except(board.CoveredFloor), 0);
                    Check(soil.ActiveCellCount == 40 && soil.Mesh.vertexCount == 160,
                        "Soil overlay renders all forty authored cells");
                    soil.SetCoverage(Array.Empty<int>(), 1);
                    Check(soil.ActiveCellCount == 0 && soil.Mesh.vertexCount == 0,
                        "Cleared soil leaves no overlay mesh");
                }
            } finally {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        static void VerifyMask(Texture2D mask, BoardModel board) {
            var target = RenderTexture.GetTemporary(mask.width, mask.height, 0, RenderTextureFormat.ARGB32);
            var pixels = new Texture2D(mask.width, mask.height, TextureFormat.RGBA32, false);
            var previous = RenderTexture.active;
            try {
                Graphics.Blit(mask, target);
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, mask.width, mask.height), 0, 0);
                for(int x = 0; x < board.Level.columns; x++)
                for(int y = 0; y < board.Level.rows; y++)
                    Check((pixels.GetPixel(47 + x * 64, 47 + y * 64).a > .5f) ==
                        board.Inside(x, y), "Rendered mask follows the authored cells");
            } finally {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(pixels);
            }
        }

        public static void Run() {
            var output = Environment.GetEnvironmentVariable("HOTR_REVIEW461_NATIVE_OUTPUT");
            Directory.CreateDirectory(output);
            report = new Report();
            int exit = 1;
            try {
                var assets = AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");
                var level = JsonUtility.FromJson<LevelData>(assets.levels[46].text);
                CheckOpening(assets, level);
                VerifyVisuals(level);
                VerifyClear(level, FindClear(level));
                report.status = "PASS_LEVEL47_SOIL";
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
