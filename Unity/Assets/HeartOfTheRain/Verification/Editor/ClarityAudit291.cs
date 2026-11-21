#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using HeartOfTheRain.App.UIClarity;

namespace HeartOfTheRain.Verification {
    // Review 291: run the UI clarity import audit and the real build gate once, write the result and exit.
    // (UIClarityPreparation.Checks covers the same plus fault probes but does not exit the batch Editor.)
    public static class ClarityAudit291 {
        public static void Run() {
            string output = Environment.GetEnvironmentVariable("HOTR_REVIEW291_OUT"); if (string.IsNullOrEmpty(output)) output = Path.GetFullPath("../.verification-cache/Review291/ClarityAudit");
            Directory.CreateDirectory(output); string status; int errors;
            try {
                var problems = UIClarityGuard.Validate(out var log); errors = problems.Count;
                var astc = AndroidArtCompression.Validate(log); errors += astc.Count; foreach (var problem in astc) log.AppendLine("ANDROID ART: " + problem);
                try { HeartOfTheRain.App.PreLevel.Editor.PreLevelReview.ValidateArt(); } catch (Exception e) { errors++; log.AppendLine("PRELEVEL ART: " + e.Message); }
                File.WriteAllText(Path.Combine(output, "Import_Audit.txt"), log.ToString());
                bool gate = true; try { new UIClarityBuildGate().OnPreprocessBuild(null); } catch (BuildFailedException) { gate = false; }
                status = errors == 0 && gate ? "PASS_CLARITY_AUDIT291" : "FAIL_CLARITY_AUDIT291 errors=" + errors + " gate=" + gate;
            } catch (Exception e) { status = "FAIL_CLARITY_AUDIT291 " + e.GetType().Name + ": " + e.Message; errors = -1; }
            File.WriteAllText(Path.Combine(output, "ClarityAudit291.json"), "{\"status\":\"" + status.Replace("\"", "'") + "\",\"errors\":" + errors + "}");
            Debug.Log("HOTR291 " + status);
            if (Application.isBatchMode) EditorApplication.Exit(status.StartsWith("PASS", StringComparison.Ordinal) ? 0 : 1);
        }
    }
}
#endif
