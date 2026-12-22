#if UNITY_EDITOR
using System;
using System.IO;
using System.IO.Compression;
using HeartOfTheRain.M48;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    internal static class CurrentCampaignReplay
    {
        public static CampaignReplay Read(int number, string root = null, string explicitDirectory = null)
        {
            string name = $"Level{number}.json";
            if (!string.IsNullOrEmpty(explicitDirectory))
                return LoadFile(Path.Combine(explicitDirectory, name));

            string current = Environment.GetEnvironmentVariable("HOTR_CURRENT_CAMPAIGN_REPLAYS");
            if (!string.IsNullOrEmpty(current) && File.Exists(Path.Combine(current, name)))
                return LoadFile(Path.Combine(current, name));

            root = root ?? Environment.GetEnvironmentVariable("HOTR_PLAYTEST_SOURCE_ROOT")
                ?? Directory.GetParent(Application.dataPath).Parent.FullName;
            string campaign = Path.Combine(root, "Verification/Campaign");
            string archive = Path.Combine(campaign, "PlayerPass151_300/Regression/CurrentRoutes.zip");
            var updated = ReadArchive(archive, name);
            if (updated != null) return updated;
            int chapter = (number - 1) / 50 + 1;
            if (chapter == 6)
                return ReadArchive(Path.Combine(campaign, "Chapter6/StandardReplays.zip"), name)
                    ?? throw new FileNotFoundException($"Missing campaign replay for level {number}");
            return LoadFile(Path.Combine(campaign, $"Chapter{chapter}/Replays", name));
        }

        static CampaignReplay ReadArchive(string archive, string name)
        {
            if (!File.Exists(archive)) return null;
            using (var stream = File.OpenRead(archive))
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Read))
            {
                var entry = zip.GetEntry(name);
                if (entry == null) return null;
                using (var reader = new StreamReader(entry.Open()))
                    return JsonUtility.FromJson<CampaignReplay>(reader.ReadToEnd());
            }
        }

        static CampaignReplay LoadFile(string path) => JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(path));
    }
}
#endif
