#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string GoalPreviewFlag = "HOTR_CAMPAIGN_GOAL_PREVIEWS";
        const string ChapterFiveResources = "Assets/HeartOfTheRain/Resources/HOTR_ChapterFive";
        const string ChapterSixResources = "Assets/HeartOfTheRain/Resources/HOTR_ChapterSix";

        [Serializable] sealed class PreviewGoalRow
        {
            public int level, count;
            public string family, sprite, source;
        }

        [Serializable] sealed class PreviewGoalReport
        {
            public string unity;
            public int width, height, levels, families, previewLayouts, localizedPetalViews;
            public List<int> generatedPetalLevels = new List<int>();
            public string[] chapterFiveSprites, chapterSixSprites;
            public List<PreviewGoalRow> goals = new List<PreviewGoalRow>();
            public List<string> captures = new List<string>();
        }

        [InitializeOnLoadMethod]
        static void ResumeGoalPreviewVerification()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(GoalPreviewFlag) == "1")
                capture = VerifyGoalPreviews();
        }

        public static void CaptureCampaignGoalPreviews()
        {
            Require(Environment.GetEnvironmentVariable(GoalPreviewFlag) == "1", "Set the campaign goal preview capture flag.");
            capture = VerifyGoalPreviews();
            CaptureOpenings();
        }

        static IEnumerator VerifyGoalPreviews()
        {
            Application.runInBackground = true;
            GameLocale.Select(0);
            while (Screen.width != CaptureWidth || Screen.height != CaptureHeight) yield return null;
            var assets = ChapterThreeAssets();
            var levels = assets.gameplay.boards.levels.Select(text => JsonUtility.FromJson<LevelData>(text.text)).ToArray();
            Require(levels.Length == CampaignProgression.MaxSupportedLevel &&
                levels.Select(level => level.globalLevel).SequenceEqual(Enumerable.Range(1, levels.Length)),
                "The preview catalog must contain every playable level in campaign order.");
            var report = new PreviewGoalReport { unity = Application.unityVersion, width = Screen.width,
                height = Screen.height, levels = levels.Length };
            report.chapterFiveSprites = Directory.GetFiles(ChapterFiveResources, "*.png")
                .Select(Path.GetFileNameWithoutExtension).OrderBy(name => name, StringComparer.Ordinal).ToArray();
            foreach (var key in report.chapterFiveSprites)
            {
                var art = Resources.Load<Sprite>("HOTR_ChapterFive/" + key);
                Require(art && art.texture && AssetDatabase.GetAssetPath(art) == ChapterFiveResources + "/" + key + ".png",
                    "Missing registered Chapter Five resource " + key);
            }
            report.chapterSixSprites = new[] { "mummy_1", "mummy_2", "mummy_3", "mummy_band", "mummy_free" };
            foreach (var key in report.chapterSixSprites)
            {
                var art = assets.gameplay.Get(key);
                Require(art && art.texture && art == Resources.Load<Sprite>("HOTR_ChapterSix/" + key) &&
                    AssetDatabase.GetAssetPath(art) == ChapterSixResources + "/" + key + ".png",
                    "Missing registered Linen Sprout resource " + key);
            }
            foreach (var level in levels)
            {
                CheckPreviewCounts(level, assets, report);
                var owned = new List<UnityEngine.Object>();
                foreach (var goal in level.goals)
                {
                    var sprite = assets.GoalSprite(level, goal.family, owned);
                    Require(sprite && sprite.texture && sprite.rect.width > 1 && sprite.rect.height > 1,
                        level.id + " has no usable preview image for " + goal.family);
                    if (goal.family == "riverfish" || goal.family == "bloom" || goal.family == "spiketrap")
                    {
                        var key = GameplayHUD.GoalSprite(goal.family);
                        Require(sprite == Resources.Load<Sprite>("HOTR_ChapterFive/" + key) &&
                            sprite == assets.gameplay.Get(key), level.id + " preview differs from its approved HUD resource " + key);
                    }
                    if (goal.family == "mummy")
                        Require(sprite == assets.gameplay.Get("mummy_free") && GameplayHUD.GoalSprite(goal.family) == "mummy_free",
                            level.id + " must preview the released Linen Sprout.");
                    report.goals.Add(new PreviewGoalRow { level = level.globalLevel, count = goal.count, family = goal.family,
                        sprite = sprite.name, source = AssetDatabase.GetAssetPath(sprite) });
                }
                foreach (var item in owned) if (item) UnityEngine.Object.Destroy(item);
                if (level.globalLevel % 20 == 0) yield return null;
            }
            report.families = report.goals.Select(goal => goal.family).Distinct().Count();
            Require(report.generatedPetalLevels.Count == 35, "Expected 35 authored Reel levels with a generated Petal goal.");
            Debug.Log($"Resolved {report.goals.Count} pre-level objectives across {report.levels} boards and {report.families} families.");

            var home = new GameObject("Goal preview Home").AddComponent<HomePage>();
            var serialized = new SerializedObject(home);
            serialized.FindProperty("assets").objectReferenceValue = assets.home;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var host = home.gameObject.AddComponent<PlayerProfileHost>();
            var profile = PlayerProfile.New(assets.initialStock);
            profile.completed = 200;
            profile.currentLevel = 201;
            host.VerificationRepository = new MemoryProfileRepository(profile);
            home.Build();
            host.Initialize(home, assets);
            while (!host.Ready || !home.PresentationVisible) yield return null;
            home.State.reduceMotion = true;
            var modal = home.gameObject.AddComponent<PreLevelModal>();
            modal.assets = assets;
            modal.home = home;
            foreach (int number in new[] {161, 200, 201, 231, 235, 251, 261, 300})
            {
                var level = levels.Single(data => data.globalLevel == number);
                var session = new PreLevelSession(assets.initialStock);
                var goals = level.goals.Select(goal => new PreLevelGoal { family = goal.family, count = goal.count }).ToArray();
                session.Open(number, 5, goals, assets.rewardCoins, assets.rewardStars, definition: level);
                modal.Show(session.View);
                yield return null;
                var images = modal.GetComponentsInChildren<Image>();
                for (int i = 0; i < goals.Length; i++)
                {
                    var icon = images.Single(image => image.name == "target-" + i);
                    Require(icon.enabled && icon.sprite && icon.sprite.texture, "Blank rendered preview at " + level.id + "/" + goals[i].family);
                }
                var filename = "L" + number + "-Preview.png";
                var preview = CapturePlate(filename);
                while (preview.MoveNext()) yield return null;
                report.captures.Add(filename);
                modal.Hide();
                yield return null;
            }
            var petalViews = CheckLocalizedPetalViews(modal, assets, levels.Single(level => level.globalLevel == 251), report);
            while (petalViews.MoveNext()) yield return null;
            home.gameObject.SetActive(false);
            var game = new GameObject("Campaign goal art review").AddComponent<GameplayScreen>();
            game.uiAssets = assets.gameplay;
            game.initialLevel = 201;
            game.showLevelIntro = false;
            game.HintsEnabled = false;
            game.ReviewInputBlocked = true;
            while (!game.Ready || game.Busy || !game.InitializationComplete) yield return null;
            Require(game.Model.Level.globalLevel == 201 && game.Model.Goals["riverfish"] == 20 &&
                game.Model.Pieces.Values.Any(piece => piece.IsAnchor && piece.family == "springreservoir"),
                "The natural level 201 opening must contain the River Fish objective and a reservoir.");
            var board = CapturePlate("L201-Opening.png");
            while (board.MoveNext()) yield return null;
            report.captures.Add("L201-Opening.png");
            File.WriteAllText(Path.Combine(ScreenshotFolder, "PreviewGoals.json"), JsonUtility.ToJson(report, true));
        }

        static void CheckPreviewCounts(LevelData level, PreLevelAssets assets, PreviewGoalReport report)
        {
            var session = new PreLevelSession(assets.initialStock);
            var goals = level.goals.Select(g => new PreLevelGoal { family = g.family, count = g.count }).ToArray();
            int generated = Array.FindIndex(goals, g => g.family == "petal" && g.count == 0);
            if (generated >= 0)
            {
                Require(level.obstacles.Any(o => o.family == "blossomreel"), level.id + " has no source for its Petal goal.");
                report.generatedPetalLevels.Add(level.globalLevel);
            }
            foreach (bool retry in new[] { false, true })
            {
                session.Open(level.globalLevel, 3, goals, assets.rewardCoins, assets.rewardStars, retry: retry, definition: level);
                var frame = PreLevelLayout.Build(320, 570, session.View);
                Require(frame.elements.Any(e => e.id == "petal-source") == (generated >= 0), level.id + " incorrect Reel instruction");
                for (int i = 0; i < goals.Length; i++)
                {
                    var count = frame.elements.Single(e => e.id == "target-count-" + i);
                    Require(count.text == (i == generated ? "" : level.goals[i].count.ToString()) &&
                        session.View.goals[i].count == level.goals[i].count, level.id + " incorrect preview count for " + goals[i].family);
                }
                session.Close();
                report.previewLayouts++;
            }
        }

        static IEnumerator CheckLocalizedPetalViews(PreLevelModal modal, PreLevelAssets assets, LevelData level, PreviewGoalReport report)
        {
            var goals = level.goals.Select(g => new PreLevelGoal { family = g.family, count = g.count }).ToArray();
            int petal = Array.FindIndex(goals, g => g.family == "petal");
            var instructions = new HashSet<string>();
            for (int language = 0; language < GameLocale.Codes.Length; language++)
            {
                GameLocale.Select(language);
                foreach (bool retry in new[] { false, true })
                {
                    var session = new PreLevelSession(assets.initialStock);
                    session.Open(level.globalLevel, 3, goals, assets.rewardCoins, assets.rewardStars, retry: retry, definition: level);
                    modal.Show(session.View);
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    var labels = modal.GetComponentsInChildren<Text>();
                    var hint = labels.Single(t => t.name == "petal-source");
                    Require(hint.text == GameLocale.T("Blossom Reels leave petals.") && hint.cachedTextGenerator.vertexCount > 0 &&
                        hint.preferredWidth <= hint.rectTransform.rect.width + 1 && hint.preferredHeight <= hint.rectTransform.rect.height + 1,
                        "Generated Petal explanation is clipped in " + GameLocale.Codes[language]);
                    Require(labels.Single(t => t.name == "target-count-" + petal).text == "" &&
                        goals[petal].count == 0 && modal.GetComponentsInChildren<Image>().Single(i => i.name == "target-" + petal).sprite,
                        "The generated Petal preview must retain its art and authored zero.");
                    instructions.Add(hint.text);
                    if (language == 4)
                    {
                        string name = retry ? "L251-Retry-RU.png" : "L251-Preview-RU.png";
                        var captureFrame = CapturePlate(name);
                        while (captureFrame.MoveNext()) yield return null;
                        report.captures.Add(name);
                    }
                    modal.Hide();
                    yield return null;
                    report.localizedPetalViews++;
                }
            }
            Require(instructions.Count == GameLocale.Codes.Length, "Missing a translated Blossom Reel preview instruction.");
            GameLocale.Select(0);
        }
    }
}
#endif
