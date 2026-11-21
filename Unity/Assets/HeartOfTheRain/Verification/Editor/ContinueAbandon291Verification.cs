#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Profile;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    // Review 291: a saved continue board the app cannot rebuild used to trap every launch in local-economy mode
    // (the direct-pay app). ProfileService.AbandonUnrestorable settles it with the ordinary one-loss rule.
    // Native Editor model check on an in-memory profile; not a device test.
    public static class ContinueAbandon291Verification
    {
        [Serializable] sealed class Report { public string status = "FAIL", error = ""; public int checks; }

        static void Need(bool condition, string message, Report report)
        {
            report.checks++;
            if (!condition) throw new InvalidOperationException(message);
        }

        static string Started(ProfileService profile, int level)
        {
            var id = Guid.NewGuid().ToString("N");
            profile.Reserve(id, level, "archived-config", new[] { 0, 0, 0, 0 }, 50, 1);
            profile.CommitStart(id);
            return id;
        }

        static void SaveBoard(ProfileService profile, string id, string pending = "")
        {
            profile.Change(p =>
            {
                var j = p.attempts.First(a => a.id == id).continuation;
                j.phase = "Awaiting"; j.checkpoint = "{\"board\":{}}";
                j.pending = pending; j.pendingQuote = pending == "" ? "" : "quote";
                return true;
            });
        }

        public static void Run()
        {
            var report = new Report();
            try
            {
                var saved = PlayerProfile.New(new[] { 0, 0, 0, 0 });
                saved.completed = 9; saved.currentLevel = 10;
                var profile = new ProfileService(new MemoryProfileRepository(saved));
                int lives = profile.Read().lives;

                var stuck = Started(profile, 10);
                SaveBoard(profile, stuck);
                Need(profile.Read().attempts.Count(a => a.state == "Started" && ContinueJournal.Restorable(a)) == 1, "Saved board is restorable before abandon", report);
                Need(profile.AbandonUnrestorable() == 1, "One unrestorable attempt settled", report);
                var after = profile.Read(); var record = after.attempts.First(a => a.id == stuck);
                Need(record.state == "Lost" && after.lives == lives - 1 && record.livesAfter == after.lives, "Settled with exactly one life", report);
                Need(after.currentLevel == 10 && after.completed == 9, "Abandon never moves the current level", report);
                Need(!after.attempts.Any(a => a.state == "Started" && ContinueJournal.Restorable(a)), "Nothing left to reopen on the next launch", report);
                Need(profile.AbandonUnrestorable() == 0 && profile.Read().lives == lives - 1, "Repeat call charges nothing", report);

                var paid = Started(profile, 10);
                SaveBoard(profile, paid, pending: "operation");
                int before = profile.Read().lives; bool refused = false;
                try { profile.AbandonUnrestorable(); } catch (InvalidOperationException) { refused = true; }
                var held = profile.Read();
                Need(refused && held.attempts.First(a => a.id == paid).state == "Started" && held.lives == before, "A continue purchase awaiting reconciliation is never discarded", report);
                profile.Change(p => { var j = p.attempts.First(a => a.id == paid).continuation; j.pending = ""; j.pendingQuote = ""; return true; });
                Need(profile.AbandonUnrestorable() == 1, "Settles once reconciled", report);

                var live = Started(profile, 10);
                Need(profile.AbandonUnrestorable() == 0 && profile.Read().attempts.First(a => a.id == live).state == "Started", "An ordinary started attempt without a saved board is untouched", report);
                report.status = "PASS_CONTINUE_ABANDON291";
            }
            catch (Exception e) { report.error = e.GetType().Name + ": " + e.Message; }
            string output = Environment.GetEnvironmentVariable("HOTR_REVIEW291_OUT");
            if (string.IsNullOrEmpty(output)) output = Path.GetFullPath("../.verification-cache/Review291/ContinueAbandon");
            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output, "ContinueAbandon291.json"), JsonUtility.ToJson(report, true));
            Debug.Log("HOTR291 " + report.status + " checks=" + report.checks + " " + report.error);
            if (Application.isBatchMode) EditorApplication.Exit(report.status.StartsWith("PASS", StringComparison.Ordinal) ? 0 : 1);
        }
    }
}
#endif
