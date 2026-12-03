using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class CameraLayerReplay
    {
        [Serializable] sealed class Stage
        {
            public int level, moves, camerasRemoved, protectedCellObservations, cellsExposedWithMud;
        }

        [Serializable] sealed class Report
        {
            public List<Stage> levels = new List<Stage>();
        }

        static bool IsMud(BoardSnapshot snapshot, Piece cell)
        {
            return !snapshot.coveredFloorCells.Any(p => p.x == cell.x && p.y == cell.y);
        }

        static void Inspect(BoardStep step, Stage stage)
        {
            foreach (var camera in step.before.pieces.Where(p => p.family == "camera" && p.IsAnchor))
            {
                bool survives = step.after.pieces.Any(p => p.id == camera.id);
                if (!survives)
                {
                    if (step.kind != "power" || !step.damage.Any(d => d.id == camera.id && d.afterHP == 0))
                        throw new Exception("A bound Camera retired without its closing power hit");
                    stage.camerasRemoved++;
                }
                foreach (var part in step.before.pieces.Where(p => p.FootprintOwnerId == camera.id && IsMud(step.before, p)))
                {
                    bool stillMud = IsMud(step.after, part);
                    if (survives)
                    {
                        if (!stillMud) throw new Exception("A still-standing Camera lost the mud underneath it");
                        stage.protectedCellObservations++;
                    }
                    else if (stillMud)
                    {
                        stage.cellsExposedWithMud++;
                    }
                }
            }
        }

        public static void Run()
        {
            string root = Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_SOURCE");
            string output = Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_OUTPUT");
            var report = new Report();
            foreach (int n in new[] { 100, 120, 130 })
            {
                var level = JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(root,
                    $"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C{(n-1)/50+1:00}_L{n:000}.json")));
                string folder = n == 100 ? "ObstacleLayers" : "Chapter3";
                var route = JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(Path.Combine(root,
                    $"Verification/Campaign/{folder}/Replays/Level{n}.json")));
                var board = new BoardModel(level, unchecked((uint)route.seed));
                var stage = new Stage { level = n };
                foreach (var action in route.actions)
                {
                    if (!CampaignReplayRules.Apply(board, action, out var result, out string error))
                        throw new Exception(error);
                    foreach (var step in result.steps) Inspect(step, stage);
                    stage.moves++;
                    board = BoardModel.FromCheckpoint(level, board.Checkpoint());
                }
                if (board.Status != "Won" || stage.camerasRemoved != level.obstacles.Count(o => o.family == "camera") ||
                    stage.protectedCellObservations == 0 || stage.cellsExposedWithMud == 0)
                    throw new Exception("Camera over mud replay failed on level " + n);
                report.levels.Add(stage);
            }
            File.WriteAllText(Path.Combine(output, "CameraPowerClears.json"), JsonUtility.ToJson(report, true));
            Debug.Log("CAMERA_LAYER end-to-end power clears passed on 100, 120 and 130");
            EditorApplication.Exit(0);
        }
    }
}
