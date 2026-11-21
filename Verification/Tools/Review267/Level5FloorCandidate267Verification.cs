#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    // Copy into an isolated Unity project; candidate JSON is not in the campaign bank.
    public static class Level5FloorCandidate267Verification {
        const string Candidate = "Assets/HeartOfTheRain/M47/Data/Levels/C01_L005_FloorCandidate_R1.json";
        [Serializable] sealed class Result {
            public string status = "FAIL", error = "";
            public int cells, rows, columns, openingMoves, openingFloor;
            public int firstMoves, firstFloor, firstPower, terminalMoves, terminalFloor, acceptedActions;
            public string terminalStatus, faultDetail;
            public int seedTrials, suggestedSeed, suggestedMovesRemaining;
            public int terminalGems, terminalPowers, terminalLegalSwaps, terminalPieces;
            public bool firstAccepted, firstSeeker, won, checkpointRecovered;
        }
        sealed class Move {
            public bool tap;
            public int ax, ay, bx, by;
            public TurnResult Execute(BoardModel b) => tap ? b.Tap(ax, ay) : b.Swap(ax, ay, bx, by);
        }
        static IEnumerable<Move> Moves(BoardModel b) {
            foreach (var p in b.Pieces.Values.Where(p => p.family == "power").OrderBy(p => p.id))
                yield return new Move { tap = true, ax = p.x, ay = p.y };
            foreach (var pair in b.LegalSwaps())
                yield return new Move { ax = pair[0].x, ay = pair[0].y, bx = pair[1].x, by = pair[1].y };
        }
        public static void Run() {
            var r = new Result();
            var output = Environment.GetEnvironmentVariable("HOTR_REVIEW267_OUTPUT");
            try {
                if (string.IsNullOrWhiteSpace(output) || !Path.GetFullPath(output).StartsWith("E:\\", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("E-drive verification output required");
                var source = AssetDatabase.LoadAssetAtPath<TextAsset>(Candidate);
                if (!source) throw new InvalidOperationException("Level 5 candidate was not imported");
                var level = JsonUtility.FromJson<LevelData>(source.text);
                var board = new BoardModel(level);
                r.cells = board.Active.Count; r.rows = level.rows; r.columns = level.columns;
                r.openingMoves = board.Moves; r.openingFloor = board.Goals["floor"];
                Need(r.cells == 59 && r.rows == 11 && r.columns == 9, "59-cell diamond geometry");
                Need(r.openingMoves == 25 && r.openingFloor == 58, "25/58 opening");
                Need(board.Pieces.Count == r.cells && board.CoveredFloor.Count == 1, "complete board and one floor seed");
                var first = board.Swap(4, 6, 4, 5);
                r.firstAccepted = first.accepted; r.firstMoves = board.Moves; r.firstFloor = board.Goals["floor"];
                var powers = board.Pieces.Values.Where(p => p.family == "power").OrderBy(p => p.id).ToArray();
                r.firstPower = powers.Length == 0 ? -1 : powers[0].power;
                r.firstSeeker = powers.Any(p => p.power == 11 || p.power == 16);
                Need(r.firstAccepted && r.firstMoves == 24 && r.firstFloor == 55 && r.firstSeeker,
                    "guided 2x2 must leave 24 moves, 55 floor cells and a seeker");
                var saved = board.Checkpoint();
                var resumed = BoardModel.FromCheckpoint(level, saved);
                r.checkpointRecovered = resumed.Moves == board.Moves && resumed.Goals["floor"] == board.Goals["floor"] &&
                    resumed.CoveredFloor.SetEquals(board.CoveredFloor) && resumed.Pieces.Count == board.Pieces.Count;
                Need(r.checkpointRecovered, "floor checkpoint roundtrip");
                var rng = new System.Random(267);
                while (board.Status == "Playing" && r.acceptedActions < 25) {
                    var checkpoint = board.Checkpoint();
                    Move best = null; double bestScore = double.NegativeInfinity;
                    foreach (var move in Moves(board).OrderBy(_ => rng.Next()).Take(28)) {
                        var projected = BoardModel.FromCheckpoint(level, checkpoint);
                        var turn = move.Execute(projected);
                        if (!turn.accepted || projected.Status == "Engine fault" || projected.Status == "Resolution limit") continue;
                        double score = (board.Goals["floor"] - projected.Goals["floor"]) * 100 +
                            projected.Pieces.Values.Count(p => p.family == "power") * 8 + rng.NextDouble();
                        if (projected.Status == "Won") score += 100000;
                        if (score > bestScore) { bestScore = score; best = move; }
                    }
                    if (best == null || !best.Execute(board).accepted) throw new InvalidOperationException("No accepted safe move");
                    r.acceptedActions++;
                    board.Validate();
                }
                r.terminalMoves = board.Moves; r.terminalFloor = board.Goals["floor"];
                r.terminalStatus = board.Status; r.faultDetail = board.FaultDetail;
                r.terminalGems = board.Pieces.Values.Count(p => p.family == "gem");
                r.terminalPowers = board.Pieces.Values.Count(p => p.family == "power");
                r.terminalLegalSwaps = board.LegalSwaps().Count;
                r.terminalPieces = board.Pieces.Count;
                r.won = board.Status == "Won";
                {
                    for (uint seed = 1; seed <= 128; seed++) {
                        r.seedTrials++;
                        var candidate = new BoardModel(level, seed);
                        if (!candidate.Swap(4, 6, 4, 5).accepted || candidate.Goals["floor"] != 55 ||
                            !candidate.Pieces.Values.Any(p => p.family == "power" && (p.power == 11 || p.power == 16))) continue;
                        var candidateRng = new System.Random(267);
                        int actions = 0;
                        while (candidate.Status == "Playing" && actions++ < 25) {
                            var savedCandidate = candidate.Checkpoint();
                            Move chosen = null; double high = double.NegativeInfinity;
                            foreach (var move in Moves(candidate).OrderBy(_ => candidateRng.Next()).Take(28)) {
                                var projected = BoardModel.FromCheckpoint(level, savedCandidate);
                                if (!move.Execute(projected).accepted || projected.Status == "Engine fault" ||
                                    projected.Status == "Resolution limit" || projected.Status == "No legal moves") continue;
                                double score = (candidate.Goals["floor"] - projected.Goals["floor"]) * 100 +
                                    projected.Pieces.Values.Count(p => p.family == "power") * 8 + candidateRng.NextDouble();
                                if (projected.Status == "Won") score += 100000;
                                if (score > high) { high = score; chosen = move; }
                            }
                            if (chosen == null || !chosen.Execute(candidate).accepted) break;
                        }
                        if (candidate.Status == "Won" && (r.suggestedSeed == 0 ||
                            Math.Abs(candidate.Moves - 17) < Math.Abs(r.suggestedMovesRemaining - 17))) {
                            r.suggestedSeed = (int)seed; r.suggestedMovesRemaining = candidate.Moves;
                        }
                    }
                }
                Need(r.won && r.terminalFloor == 0, "bounded objective-seeking win");
                r.status = "PASS_ISOLATED_LEVEL5_CANDIDATE";
            } catch (Exception e) { r.error = e.ToString(); }
            finally {
                if (!string.IsNullOrWhiteSpace(output)) {
                    Directory.CreateDirectory(Path.GetDirectoryName(output));
                    File.WriteAllText(output, JsonUtility.ToJson(r, true) + "\n");
                }
                Debug.Log("HOTR267 " + r.status + " " + r.error);
                if (Application.isBatchMode) EditorApplication.Exit(r.status.StartsWith("PASS", StringComparison.Ordinal) ? 0 : 1);
            }
        }
        static void Need(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
    }
}
#endif
