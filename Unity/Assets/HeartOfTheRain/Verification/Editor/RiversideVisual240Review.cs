#if UNITY_EDITOR
using System;
using System.IO;
using HeartOfTheRain.App.Editor;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Journey;
using HeartOfTheRain.App.Leaderboard;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.App.Shop;
using HeartOfTheRain.App.Teams;
using HeartOfTheRain.App.TeamsAccess;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    // Import and binding check for the concept art. This does not prove visual parity.
    public static class RiversideVisual240Review
    {
        [Serializable] sealed class Result
        {
            public string status = "FAIL", unity, home, pages, portrait, error;
            public bool portraitOnly;
        }

        static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("Missing imported asset: " + path);
            return asset;
        }

        static void Require(bool valid, string message)
        {
            if (!valid) throw new InvalidOperationException(message);
        }

        public static void Run()
        {
            var result = new Result { unity = Application.unityVersion };
            int exit = 1;
            try
            {
                const string root = "Assets/HeartOfTheRain/App/";
                var home = Load<HomePageAssets>(root + "Home/HomePageAssets.asset");
                var homeArt = Load<Sprite>(root + "Home/Art/Home_Riverside_R1.png");
                Require(home.chapterBackground == homeArt && home.Find("Chapter01_VillageWell") == homeArt,
                    "Portrait Home binding does not resolve the new composition.");
                Require(homeArt.rect.height > homeArt.rect.width * 1.5f,
                    "Home concept art is not portrait.");
                result.home = homeArt.name;

                var pageArt = Load<Sprite>(root + "TeamsAccess/Art/Page_Riverside_R1.png");
                var access = Resources.Load<TeamsAccessAssets109>("HOTR_TeamsAccess109/Assets");
                var journey = Load<JourneyAssets>(root + "Journey/JourneyAssets.asset");
                var leaderboard = Load<LeaderboardAssets>(root + "Leaderboard/LeaderboardAssets.asset");
                var teams = Load<TeamsAssets>(root + "Teams/TeamsAssets.asset");
                var shop = Load<ShopAssets>(root + "Shop/ShopAssets.asset");
                Require(access && access.Find("TA_Background") == pageArt &&
                        journey.Find("TA_Background") == pageArt &&
                        leaderboard.Find("TA_Background") == pageArt &&
                        teams.Find("TA_Background") == pageArt &&
                        shop.Find("TA_Background") == pageArt,
                    "Shop, Rankings, Teams and Journey do not share the new backdrop.");
                Require(pageArt.rect.height > pageArt.rect.width * 1.5f,
                    "Shared backdrop is not portrait.");
                result.pages = pageArt.name;

                var portrait = Load<Sprite>(root + "Profile/Art/Avatar_Dariya_Riverside_R1.png");
                var profile = Resources.Load<ProfileAssets>("HeartOfTheRainProfile/Config");
                Require(profile && profile.Find("Avatar_Dariya").texture == portrait.texture,
                    "Dariya profile binding does not resolve the new portrait.");
                Require(Mathf.Abs(portrait.rect.width - portrait.rect.height) < 2,
                    "Dariya avatar is not square.");
                result.portrait = portrait.name;

                result.portraitOnly = PortraitBuildPolicy.IsPortraitOnly;
                Require(result.portraitOnly, "Player Settings are not portrait-only.");
                result.status = "PASS_UNITY_ASSET_BINDINGS";
                exit = 0;
            }
            catch (Exception ex) { result.error = ex.GetType().Name + ": " + ex.Message; }
            var output = Environment.GetEnvironmentVariable("HOTR_VISUAL240_OUT");
            if (!string.IsNullOrEmpty(output))
            {
                Directory.CreateDirectory(output);
                File.WriteAllText(Path.Combine(output, "UnityBindings.json"), JsonUtility.ToJson(result, true));
            }
            Debug.Log(result.status + (string.IsNullOrEmpty(result.error) ? "" : ": " + result.error));
            if (Application.isBatchMode) EditorApplication.Exit(exit);
        }
    }
}
#endif
