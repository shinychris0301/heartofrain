#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    // Run in an isolated Unity project. This candidate is not in the campaign bank.
    public static class Level6CrateFloor268Verification {
        const string Candidate = "Assets/HeartOfTheRain/M47/Data/Levels/C01_L006_FloorCandidate_R1.json";
        [Serializable] sealed class Result {
            public string status = "FAIL", error = "";
            public int columns, rows, cells, openingGems, openingCrates, openingEmptyLower;
            public int openingMoves, openingFloor, firstMoves, firstCrates, firstFloor;
            public int firstDamagedCrates, firstEmptyLower, firstPlaybackSteps;
            public int rocketOneCrates, rocketTwoCrates, rocketTwoBottomPieces;
            public int playActions, playMoves, playCrates, playFloor;
            public string playStatus;
            public bool firstAccepted, checkpointRecovered, legacyFalls;
        }
        sealed class Move {
            public bool tap;
            public int ax, ay, bx, by;
            public TurnResult Execute(BoardModel board) => tap ? board.Tap(ax, ay) : board.Swap(ax, ay, bx, by);
        }
        static IEnumerable<Move> Moves(BoardModel board) {
            foreach (var piece in board.Pieces.Values.Where(p => p.family == "power").OrderBy(p => p.id))
                yield return new Move { tap = true, ax = piece.x, ay = piece.y };
            foreach (var pair in board.LegalSwaps())
                yield return new Move { ax = pair[0].x, ay = pair[0].y, bx = pair[1].x, by = pair[1].y };
        }
        static void Need(bool ok, string description) {
            if (!ok) throw new InvalidOperationException(description);
        }
        static int LowerPieces(BoardModel board) => board.Pieces.Values.Count(p => p.y < 2);
        public static void Run() {
            var result = new Result();
            string output = Environment.GetEnvironmentVariable("HOTR_REVIEW268_OUTPUT");
            try {
                if (string.IsNullOrWhiteSpace(output) || !Path.GetFullPath(output).StartsWith("E:\\", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("E-drive verification output required");
                var source = AssetDatabase.LoadAssetAtPath<TextAsset>(Candidate);
                Need(source, "candidate JSON was not imported");
                var level = JsonUtility.FromJson<LevelData>(source.text);
                var board = new BoardModel(level);
                result.columns = level.columns; result.rows = level.rows; result.cells = board.Active.Count;
                result.openingGems = board.Pieces.Values.Count(p => p.family == "gem");
                result.openingCrates = board.Goals["crate"];
                result.openingEmptyLower = 18 - LowerPieces(board);
                result.openingMoves = board.Moves; result.openingFloor = board.Goals["floor"];
                Need(level.anchoredCrates && result.columns == 9 && result.rows == 10 && result.cells == 90,
                    "opt-in 9x10 full board");
                Need(result.openingGems == 36 && result.openingCrates == 36 && result.openingEmptyLower == 18 &&
                     result.openingMoves == 36 && result.openingFloor == 72, "36/36/18 opening occupancy and goals");
                var first = board.Swap(3, 7, 3, 6);
                result.firstAccepted = first.accepted; result.firstMoves = board.Moves;
                result.firstCrates = board.Goals["crate"]; result.firstFloor = board.Goals["floor"];
                result.firstDamagedCrates = board.Pieces.Values.Count(p => p.family == "crate" && p.hp == 1);
                result.firstEmptyLower = 18 - LowerPieces(board);
                result.firstPlaybackSteps = BoardPlayback.Build(first.steps, level).Count;
                Need(result.firstAccepted && result.firstMoves == 35 && result.firstCrates == 36 &&
                     result.firstFloor == 72 && result.firstDamagedCrates >= 4 && result.firstEmptyLower == 18,
                    "first match must damage crates without clearing them or filling lower rows");
                var restored = BoardModel.FromCheckpoint(level, board.Checkpoint());
                result.checkpointRecovered = restored.Moves == board.Moves && restored.Goals["crate"] == board.Goals["crate"] &&
                    restored.Goals["floor"] == board.Goals["floor"] && restored.Pieces.Count == board.Pieces.Count &&
                    LowerPieces(restored) == LowerPieces(board);
                Need(result.checkpointRecovered, "anchored-crate checkpoint roundtrip");

                // Synthetic rockets test the new gravity gate independently of
                // the candidate's authored first move and RNG. No paid item is used.
                var rockets = new BoardModel(level);
                for (int turn = 0; turn < 2; turn++) {
                    var gem = rockets.Pieces.Values.Where(p => p.family == "gem" && p.x == 0).OrderBy(p => p.y).First();
                    Need(rockets.InjectReviewPower(gem.x, gem.y, 5), "inject a review-only vertical rocket");
                    Need(rockets.Tap(gem.x, gem.y).accepted, "activate a review-only vertical rocket");
                    rockets.Validate();
                    if (turn == 0) result.rocketOneCrates = rockets.Goals["crate"];
                    else { result.rocketTwoCrates = rockets.Goals["crate"]; result.rocketTwoBottomPieces = LowerPieces(rockets); }
                }
                Need(result.rocketOneCrates == 36 && result.rocketTwoCrates < 36 &&
                     result.rocketTwoBottomPieces > 0, "crates open a lower-column gravity route after destruction");

                // With the flag disabled, the prior falling-crate behavior is
                // still present. This is a regression probe, not a game rule.
                level.anchoredCrates = false;
                var legacy = new BoardModel(level);
                Need(legacy.Swap(3, 7, 3, 6).accepted, "legacy control first move");
                result.legacyFalls = LowerPieces(legacy) > 0;
                Need(result.legacyFalls, "legacy crate gravity remains opt-out");

                // Bounded objective-seeking model path. This checks whether
                // the candidate is completable, not how easy it is for humans.
                var play = new BoardModel(JsonUtility.FromJson<LevelData>(source.text));
                Need(play.Swap(3, 7, 3, 6).accepted, "guided candidate opening");
                result.playActions = 1;
                var rng = new System.Random(268);
                while (play.Status == "Playing" && result.playActions < 36) {
                    var checkpoint = play.Checkpoint();
                    Move best = null;
                    double high = double.NegativeInfinity;
                    foreach (var move in Moves(play).OrderBy(_ => rng.Next()).Take(40)) {
                        var projection = BoardModel.FromCheckpoint(play.Level, checkpoint);
                        if (!move.Execute(projection).accepted || projection.Status == "Engine fault" ||
                            projection.Status == "Resolution limit" || projection.Status == "No legal moves") continue;
                        double score = (play.Goals["crate"] - projection.Goals["crate"]) * 70 +
                            (play.Goals["floor"] - projection.Goals["floor"]) * 45 +
                            projection.Pieces.Values.Count(p => p.family == "power") * 9 + rng.NextDouble();
                        if (projection.Status == "Won") score += 100000;
                        if (score > high) { high = score; best = move; }
                    }
                    if (best == null || !best.Execute(play).accepted) break;
                    result.playActions++;
                    play.Validate();
                }
                result.playStatus = play.Status; result.playMoves = play.Moves;
                result.playCrates = play.Goals["crate"]; result.playFloor = play.Goals["floor"];
                Need(play.Status == "Won" && result.playCrates == 0 && result.playFloor == 0,
                    "candidate must admit a bounded model win");
                result.status = "PASS_ISOLATED_LEVEL6_CRATE_FLOOR";
            } catch (Exception e) { result.error = e.ToString(); }
            finally {
                if (!string.IsNullOrWhiteSpace(output)) {
                    Directory.CreateDirectory(Path.GetDirectoryName(output));
                    File.WriteAllText(output, JsonUtility.ToJson(result, true) + "\n");
                }
                Debug.Log("HOTR268 " + result.status + " " + result.error);
                if (Application.isBatchMode) EditorApplication.Exit(result.status.StartsWith("PASS", StringComparison.Ordinal) ? 0 : 1);
            }
        }
    }
}
#endif
