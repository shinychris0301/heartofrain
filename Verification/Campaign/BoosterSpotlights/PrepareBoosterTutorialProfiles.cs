#if UNITY_EDITOR
using System;
using System.IO;
using HeartOfTheRain.App.Profile;
using UnityEditor;
using UnityEngine;

public static class PrepareBoosterTutorialProfiles
{
    public static void Write()
    {
        foreach (int target in new[] { 17, 22, 29 })
        {
            string folder = Path.Combine("E:/HOTR_BuildTemp/BoosterSpotlights364/Profiles", target.ToString());
            var repo = new FileProfileRepository(folder, () => PlayerProfile.New(new[] { 5, 5, 3, 2 }));
            var service = new ProfileService(repo);
            for (int level = service.Read().completed + 1; level < target; level++)
            {
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/HeartOfTheRain/M47/Data/Levels/C01_L{level:D3}.json");
                string attempt = Guid.NewGuid().ToString("N");
                service.Reserve(attempt, level, ProfileJson.Hash(asset.text), new int[4], 50, 1);
                service.CommitStart(attempt);
                service.Win(attempt);
            }
            if (Array.Exists(service.Read().tools, count => count != 0))
                service.Change(p => { p.tools = new int[4]; return true; });
            var profile = service.Read();
            if (profile.currentLevel != target || profile.completed != target - 1 || profile.attempts.Count != target - 1)
                throw new InvalidDataException("Unexpected frontier in tutorial test fixture " + target);
        }
    }
}
#endif
