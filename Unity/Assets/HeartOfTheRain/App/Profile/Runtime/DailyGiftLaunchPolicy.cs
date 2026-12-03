using System;
using System.IO;
using HeartOfTheRain.App.FirstStart;
using UnityEngine;

namespace HeartOfTheRain.App.Profile
{
    // The launch gate belongs to the installation. Claims still belong to the
    // current player's existing reward ledger and its authoritative UTC day.
    internal static class DailyGiftLaunchPolicy
    {
        const string Key = "HeartOfTheRain.DailyGift.v1.eligibleDay";
        const string SaveName = "profile.json", BackupName = "profile.backup.json";
        internal static long FirstEligibleDay => PlayerPrefs.GetInt(Key, 0);
        internal static bool OpenRecorded { get; private set; }

        internal static void RecordFirstOpen()
        {
            OpenRecorded = true;
            if (PlayerPrefs.HasKey(Key)) return;
            var profiles = Path.Combine(Application.persistentDataPath, "Profiles");
            bool returning = PlayerPrefs.HasKey(FirstStartSession.StageKey) ||
                PlayerPrefs.HasKey(FirstStartSession.CompleteKey) ||
                HasProfile(Path.Combine(profiles, "Direct132-v1")) ||
                HasProfile(Path.Combine(profiles, "Player-v1"));
            long today = Math.Max(0, DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 86400);
            PlayerPrefs.SetInt(Key, checked((int)EligibleDay(today, returning)));
            PlayerPrefs.Save();
        }

        internal static long EligibleDay(long firstDay, bool returning) => returning ? 0 : checked(firstDay + 1);

        static bool HasProfile(string directory) =>
            File.Exists(Path.Combine(directory, SaveName)) || File.Exists(Path.Combine(directory, BackupName));
    }
}
