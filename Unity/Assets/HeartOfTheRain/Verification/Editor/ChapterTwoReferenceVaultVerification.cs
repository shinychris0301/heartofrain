#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class ChapterTwoReferenceVaultVerification
    {
        static int checks;
        static readonly MethodInfo Collect = typeof(BoardModel).GetMethod("CollectSafeColor", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly MethodInfo Contact = typeof(BoardModel).GetMethod("Hit", BindingFlags.Instance | BindingFlags.NonPublic);

        static void Check(bool condition, string message)
        {
            checks++;
            if (!condition) throw new InvalidOperationException(message);
        }

        static LevelData Fixture()
        {
            var cells = Enumerable.Range(0, 36).Select(key => new Cell(key % 6, key / 6)).ToArray();
            return new LevelData
            {
                id = "C02_L055", globalLevel = 55, columns = 6, rows = 6,
                chapterTwoReferenceVersion = 1, tilePaletteVersion = 1,
                tileSeed = 7155, movesProposal = 30,
                activeColors = new[] { 1, 2, 4, 5 }, activeCells = cells,
                initialTiles = Array.Empty<GemCell>(), initialPowerUps = Array.Empty<OpeningPowerCell>(),
                spawnPoints = cells.Where(cell => cell.y == 5).ToArray(),
                obstacles = new[] { new ObstacleCell { x = 1, y = 1, family = "referencevault", color = 5, hp = 2 } },
                referenceVault = new ReferenceVaultDefinition
                {
                    x = 1, y = 1, width = 2, height = 2,
                    phases = new[] { new ReferenceVaultPhase { color = 5, count = 2 },
                        new ReferenceVaultPhase { color = 1, count = 3 }, new ReferenceVaultPhase { color = 2, count = 1 } },
                    payload = new[] { new ObstacleCell { x = 1, y = 1, family = "coin", hp = 1 },
                        new ObstacleCell { x = 2, y = 1, family = "crate", hp = 3 },
                        new ObstacleCell { x = 1, y = 2, family = "millcart", hp = 1 },
                        new ObstacleCell { x = 2, y = 2, family = "coin", hp = 1 } }
                },
                goals = new[] { new Goal { family = "coin", count = 2 }, new Goal { family = "crate", count = 1 },
                    new Goal { family = "millcart", count = 1 } }
            };
        }

        static BoardStep Color(BoardModel board, int color)
        {
            var step = new BoardStep { kind = "verificationColor", before = board.Snapshot() };
            Collect.Invoke(board, new object[] { color, step, .1f });
            board.Validate();
            return step;
        }

        public static void Run()
        {
            try
            {
                checks = 0;
                var withoutVault = Fixture();
                withoutVault.referenceVault = null;
                withoutVault.obstacles = new[] { new ObstacleCell { x = 1, y = 1, family = "crate", hp = 1 } };
                withoutVault.goals = new[] { new Goal { family = "crate", count = 1 } };
                var withoutVaultRoundTrip = JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(withoutVault));
                new BoardModel(withoutVaultRoundTrip).Validate();
                Check(withoutVaultRoundTrip.obstacles.All(piece => piece.family != "referencevault"),
                    "An empty serialized Vault definition must not configure an obstacle.");
                var level = Fixture(); var board = new BoardModel(level);
                Check(board.Pieces.Values.Count(piece => piece.family == "referencevault") == 4 &&
                    board.Pieces.Values.All(piece => piece.family != "coin" && piece.family != "crate" && piece.family != "millcart"),
                    "A closed Vault must reserve its payload without placing it on the board.");
                Check(board.Goals["coin"] == 2 && board.Goals["crate"] == 1 && board.Goals["millcart"] == 1,
                    "Closed Vault must conserve all three payload goal families.");
                var ignored = Color(board, 4);
                Check(ignored.damage.Count == 0 && board.At(1, 1).hp == 2, "Unrelated colors must not advance the lock.");
                var hit = new BoardStep { kind = "verificationPower" };
                Contact.Invoke(board, new object[] { board.At(2, 2), hit, .1f, "power", true, -1 });
                Check(hit.damage.Count == 0 && board.At(1, 1).hp == 2, "Direct power contact must not bypass the color lock.");
                Color(board, 5);
                Check(board.At(2, 2).hp == 1 && board.Goals["coin"] == 2, "Color contact must synchronize the shared footprint without collecting coins.");
                board = BoardModel.FromCheckpoint(level, board.Checkpoint());
                Check(board.At(2, 2).hp == 1 && board.At(2, 2).color == 5, "Partial first phase did not survive restoration.");
                Color(board, 5);
                Check(board.Pieces.Values.Where(piece => piece.family == "referencevault").All(piece => piece.hp == 3 && piece.color == 1),
                    "Completing blue must begin the authored green phase in all four cells.");
                board = BoardModel.FromCheckpoint(level, board.Checkpoint());
                Color(board, 1); Color(board, 1); Color(board, 1);
                Check(board.At(1, 1).hp == 1 && board.At(1, 1).color == 2, "Completing green must begin the red phase.");
                var reveal = Color(board, 2);
                Check(board.Pieces.Values.All(piece => piece.family != "referencevault") && reveal.removed.Count == 1 &&
                    reveal.removed[0].cause == "safe_open" && reveal.created.Count == 4,
                    "Last phase must retire one Vault and reveal the exact payload.");
                Check(board.At(1, 1).family == "coin" && board.At(2, 1).family == "crate" && board.At(2, 1).hp == 3 &&
                    board.At(1, 2).family == "millcart" && board.At(2, 2).family == "coin",
                    "Revealed coins, reinforced crate and Armadillo actor occupy the wrong authored cells.");
                Check(board.Goals["coin"] == 2 && board.Goals["crate"] == 1 && board.Goals["millcart"] == 1,
                    "Unsealing must conserve goals instead of awarding the hidden contents.");
                var ids = board.Pieces.Values.Select(piece => piece.id).OrderBy(id => id).ToArray();
                board = BoardModel.FromCheckpoint(level, board.Checkpoint());
                var repeat = Color(board, 2);
                Check(repeat.created.Count == 0 && ids.SequenceEqual(board.Pieces.Values.Select(piece => piece.id).OrderBy(id => id)),
                    "A restored open Vault must never reveal its payload twice.");
                foreach (int invalid in new[] { 0, 1, 2 })
                {
                    level = Fixture();
                    if (invalid == 0) level.chapterTwoReferenceVersion = 0;
                    if (invalid == 1) level.referenceVault.payload[0].x = 5;
                    if (invalid == 2) level.referenceVault.phases[1].color = 5;
                    bool rejected = false;
                    try { new BoardModel(level); } catch (ArgumentException) { rejected = true; }
                    Check(rejected, "Invalid Vault version, payload or phase must fail before play.");
                }
                Debug.Log("PASS_CHAPTER_TWO_REFERENCE_VAULT checks=" + checks);
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                if (Application.isBatchMode) EditorApplication.Exit(1); else throw;
            }
        }
    }
}
#endif
