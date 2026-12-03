#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class ChapterTwoApprovedEmeraldVerification
    {
        [Serializable] sealed class Report
        {
            public string status = "RUNNING", error = "";
            public string scope = "Native Unity Editor model contacts and actual GPU renders of the approved 417/419 renderer; synthetic isolated contact fixtures, not GameplayScreen screenshots, Android play or human balance.";
            public int checks, gpuFrames;
            public List<int> levels = new List<int>();
        }
        static Report report;
        static string Output => Environment.GetEnvironmentVariable("HOTR_REFERENCE_EMERALD_OUTPUT") ??
            Path.GetFullPath(Path.Combine(Application.dataPath, "../../Verification/Campaign/Chapter2Reference/Emerald417"));
        static readonly MethodInfo Hit = typeof(BoardModel).GetMethod("Hit", BindingFlags.Instance | BindingFlags.NonPublic);
        static void Need(bool condition, string message)
        {
            report.checks++;
            if (!condition) throw new InvalidOperationException(message);
        }

        static BoardPresentation View(LevelData level) => new BoardPresentation
        {
            columns = level.columns, rows = level.rows, left = -.5f, right = level.columns - .5f, bottom = -.5f,
            ReferenceChapterTwo = true, ReferenceEmeraldVisual417 = true
        };

        static Piece[] Actors(BoardModel board) => board.Pieces.Values.Where(piece => piece.family == "emerald" && piece.IsAnchor).OrderBy(piece => piece.id).ToArray();

        static void VerifyDraws(BoardModel board, IList<DrawSprite> draws)
        {
            var actors = Actors(board);
            Need(!draws.Any(draw => draw.key == "emeraldMiddle" || draw.key == "amethystMiddle" || draw.key == "steelMiddle354" || draw.key == "amethystShatter324"),
                "Reference rods must never emit the earlier stretched body or chip keys.");
            Need(draws.Count(draw => draw.key == "emeraldRod417") == actors.Length && draws.Count(draw => draw.key == "emeraldBase417") == actors.Length,
                "Each live pillar must have its own approved continuous rod and grinder.");
            foreach (var draw in draws.Where(draw => EmeraldColumnVisual417.MeshKey(draw.key)))
            {
                var actor = actors.Single(piece => piece.id == draw.pieceId);
                Need(draw.masked && !float.IsNaN(draw.x) && !float.IsNaN(draw.sy), "Finite masked actor-owned geometry is required.");
                float sin = Mathf.Abs(Mathf.Sin(draw.angle * Mathf.Deg2Rad)), cos = Mathf.Abs(Mathf.Cos(draw.angle * Mathf.Deg2Rad));
                float halfWidth = (cos * draw.sx + sin * draw.sy) * .5f, halfHeight = (sin * draw.sx + cos * draw.sy) * .5f;
                float tipX = actor.x + (actor.horizontal ? (actor.reverse ? -1 : 1) * (actor.hp - 1) : 0);
                float tipY = actor.y + (actor.horizontal ? 0 : (actor.reverse ? -1 : 1) * (actor.hp - 1));
                Need(draw.x - halfWidth >= Math.Min(actor.x, tipX) - .5001f && draw.x + halfWidth <= Math.Max(actor.x, tipX) + .5001f &&
                     draw.y - halfHeight >= Math.Min(actor.y, tipY) - .5001f && draw.y + halfHeight <= Math.Max(actor.y, tipY) + .5001f,
                    "A pillar component escaped its exact oriented footprint.");
            }
        }

        static void Render(BoardModel board, BoardPresentation view, EmeraldColumnVisual417 renderer, GameObject parent, Camera camera, RenderTexture target, string stage)
        {
            var draws = view.Sample(null, board.Snapshot(), 0, 0);
            VerifyDraws(board, draws);
            renderer.SetPoses(draws);
            int actors = Actors(board).Length, covered = Actors(board).Count(piece => piece.coverHP > 0);
            Need(renderer.VisibleBases == actors && renderer.VisibleSleeves == covered && renderer.VisibleQuads == actors * 2 + covered,
                "Independent actor slots aliased or a casing was invented or lost.");
            foreach (var filter in parent.GetComponentsInChildren<MeshFilter>(true).Where(filter => filter.gameObject.activeSelf && filter.name.EndsWith("/emeraldRod417")))
            {
                var mesh = filter.sharedMesh;
                float length = Vector3.Distance(mesh.vertices[0], mesh.vertices[3]);
                float uvDensity = (mesh.uv[2].y - mesh.uv[1].y) / length;
                Need(Math.Abs(uvDensity - EmeraldColumnVisual417.RodPixels.width / (.82f * 1374)) < .0001f,
                    "Shortening changed the approved rod texture density.");
            }
            camera.Render();
            var previous = RenderTexture.active;
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
            try
            {
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); pixels.Apply();
                var colors = pixels.GetPixels32();
                Need(colors.Any(color => color.a > 240) && !colors.Any(color => color.a > 240 && color.r > 245 && color.b > 245 && color.g < 10),
                    "Actual GPU output is empty or contains a missing-material sentinel.");
                File.WriteAllBytes(Path.Combine(Output, $"Level{board.Level.globalLevel}_{stage}.png"), pixels.EncodeToPNG());
                report.gpuFrames++;
            }
            finally { RenderTexture.active = previous; UnityEngine.Object.DestroyImmediate(pixels); }
        }

        static BoardStep ContactActors(BoardModel board, string activation)
        {
            var step = new BoardStep { kind = "power", before = board.Snapshot(), duration = 1 };
            foreach (var actor in Actors(board)) Hit.Invoke(board, new object[] { actor, step, .1f, activation + "/" + actor.id, true, -1 });
            board.Validate(); step.after = board.Snapshot();
            return step;
        }

        static void CheckLevel(int number)
        {
            string file = Path.GetFullPath(Path.Combine(Application.dataPath, $"../../Verification/Campaign/Chapter2Draft/C02_L{number:D3}.json"));
            var level = JsonUtility.FromJson<LevelData>(File.ReadAllText(file));
            Need(EmeraldColumnVisual417.EnabledReference(level) && EmeraldColumnVisual417.EnabledFor(level), "Versioned reference rods did not select approved rendering.");
            var board = new BoardModel(level, (uint)level.tileSeed);
            var parent = new GameObject("Reference emerald native verification");
            var cameraObject = new GameObject("Reference emerald GPU camera");
            var camera = cameraObject.AddComponent<Camera>();
            var target = new RenderTexture(720, 960, 24, RenderTextureFormat.ARGB32);
            camera.orthographic = true; camera.orthographicSize = Mathf.Max(level.rows * .5f + .6f, level.columns / 1.5f + .6f);
            camera.transform.position = new Vector3(0, 0, -10); camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.clear; camera.targetTexture = target;
            try
            {
                using (var renderer = new EmeraldColumnVisual417(level, parent.transform))
                {
                    var view = View(level);
                    Render(board, view, renderer, parent, camera, target, "Opening");
                    if (level.emeraldSleeveLayers == 2)
                    {
                        Need(Actors(board).All(piece => piece.coverHP == 2 && piece.color == 3), "Cased variant must begin in the existing approved two-layer state.");
                        ContactActors(board, "casing-one");
                        Render(board, view, renderer, parent, camera, target, "CasingCracked");
                        ContactActors(board, "casing-two");
                        Need(Actors(board).All(piece => piece.coverHP == 0), "Second approved casing contact must expose the core.");
                        Render(board, view, renderer, parent, camera, target, "CoreExposed");
                    }
                    else Need(Actors(board).All(piece => piece.coverHP == 0 && piece.color == 1), "Bare green rods must not acquire casing health.");
                    var step = ContactActors(board, "core-section");
                    var draws = View(level);
                    draws.Add(step, 0);
                    var frame = draws.Sample(step, step.before, .3f, 0);
                    Need(frame.Count(draw => draw.key == "emeraldChip417") == Actors(board).Length * 5 && frame.All(draw => draw.key != "amethystShatter324"),
                        "Core hits must use approved chips from each actor's oriented tip.");
                    Render(board, view, renderer, parent, camera, target, "CoreShortened");
                    var restored = BoardModel.FromCheckpoint(level, board.Checkpoint());
                    Need(restored.Pieces.Values.Where(piece => piece.family == "emerald").All(piece => piece.coverHP == 0), "Casing state changed on restore.");
                    foreach (var actor in Actors(restored))
                        while (actor.hp > 1) Hit.Invoke(restored, new object[] { actor, new BoardStep(), .1f, "prepare-retirement/" + actor.id + "/" + actor.hp, true, -1 });
                    var retirement = ContactActors(restored, "retire-all");
                    var lateView = View(level); lateView.Add(retirement, 0);
                    var lateFrame = lateView.Sample(null, retirement.after, .3f, 0);
                    Need(lateFrame.Count(draw => draw.key == "emeraldChip417") == retirement.damage.Count * 5,
                        "Sampling directly after retirement must recover actor directions from recorded history.");
                    renderer.SetPoses(Array.Empty<DrawSprite>());
                    Need(renderer.VisibleQuads == 0, "Retired renderer slots remain visible.");
                }
            }
            finally
            {
                camera.targetTexture = null; target.Release(); UnityEngine.Object.DestroyImmediate(target);
                UnityEngine.Object.DestroyImmediate(parent); UnityEngine.Object.DestroyImmediate(cameraObject);
            }
            report.levels.Add(number);
        }

        public static void Run()
        {
            report = new Report();
            try
            {
                if (!Path.GetFullPath(Output).StartsWith("E:\\", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("E: evidence output is required.");
                Directory.CreateDirectory(Output);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                foreach (int level in new[] { 56, 58, 60, 66, 75, 78, 88, 90, 97 }) CheckLevel(level);
                var chapterOne = AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");
                foreach (var file in chapterOne.levels.Take(50))
                    Need(!EmeraldColumnVisual417.EnabledReference(JsonUtility.FromJson<LevelData>(file.text)), "A Chapter 1 level selected the new reference renderer mode.");
                report.status = "PASS_CHAPTER_TWO_APPROVED_EMERALD_VISUAL";
            }
            catch (Exception error) { report.status = "FAIL_CHAPTER_TWO_APPROVED_EMERALD_VISUAL"; report.error = error.ToString(); Debug.LogException(error); }
            File.WriteAllText(Path.Combine(Output, "Verification.json"), JsonUtility.ToJson(report, true) + "\n");
            Debug.Log(report.status + " checks=" + report.checks + " gpuFrames=" + report.gpuFrames);
            if (Application.isBatchMode) EditorApplication.Exit(report.error.Length == 0 ? 0 : 1);
        }
    }
}
#endif
