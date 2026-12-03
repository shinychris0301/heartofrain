#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public sealed class CampaignAssetProbe : MonoBehaviour
    {
        public const string Revision = "asset-review-74-100";
        public GameplayUIAssets uiAssets;
        public TextAsset checkedRoutes;
        GameplayScreen game;
        string directory;
        const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        [Serializable] sealed class Stage
        {
            public string unity, package, graphics, definitionSHA256, fingerprint, checkpointSHA256, kind, status;
            public int level, turn, moves, seed, remainingGoals, fromX, fromY, toX, toY, width, height;
        }

        Vector2Int TouchPosition(int x, int y)
        {
            var type = typeof(GameplayScreen);
            var view = (Camera)type.GetField("view", PrivateInstance).GetValue(game);
            var root = (Transform)type.GetField("root", PrivateInstance).GetValue(game);
            var local = (Vector3)type.GetMethod("Position", PrivateInstance).Invoke(game, new object[] { (float)x, (float)y });
            var screen = view.WorldToScreenPoint(root.TransformPoint(local));
            return new Vector2Int(Mathf.RoundToInt(screen.x), Mathf.RoundToInt(Screen.height - screen.y));
        }

        void Publish(TextAsset definition, ReplayMove next)
        {
            var b = game.Model;
            var stage = new Stage {
                unity = Application.unityVersion, package = Application.identifier, graphics = SystemInfo.graphicsDeviceType.ToString(),
                definitionSHA256 = ProfileJson.Hash(definition.text), checkpointSHA256 = ProfileJson.Hash(JsonUtility.ToJson(b.Checkpoint())),
                fingerprint = CampaignReplayRules.Fingerprint(b), kind = next?.kind ?? "complete", status = b.Status,
                level = game.CurrentLevel, seed = (int)game.CurrentSeed, turn = b.Turn, moves = b.Moves,
                remainingGoals = b.Goals.Values.Sum(), width = Screen.width, height = Screen.height
            };
            if (next != null)
            {
                var a = TouchPosition(next.ax, next.ay);
                var z = next.kind == "tap" ? a : TouchPosition(next.bx, next.by);
                stage.fromX = a.x; stage.fromY = a.y; stage.toX = z.x; stage.toY = z.y;
            }
            string path = Path.Combine(directory, $"L{stage.level}_{stage.turn}.json");
            File.WriteAllText(path + ".tmp", JsonUtility.ToJson(stage));
            File.Move(path + ".tmp", path);
        }

        IEnumerator Start()
        {
            int first, firstSeed;
            using (var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unity.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var intent = activity.Call<AndroidJavaObject>("getIntent"))
            {
                string run = intent.Call<string>("getStringExtra", "reviewRun");
                if (!Guid.TryParseExact(run, "N", out _)) yield break;
                first = Mathf.Clamp(intent.Call<int>("getIntExtra", "reviewFirst", 74), 74, 100);
                firstSeed = intent.Call<int>("getIntExtra", "reviewSeed", 0);
                directory = Path.Combine(Application.persistentDataPath, run);
            }
            Directory.CreateDirectory(directory);
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            GameLocale.Select(0);
            var routes = JsonUtility.FromJson<CampaignReplaySet>(checkedRoutes.text).runs;
            game = new GameObject("Campaign asset review").AddComponent<GameplayScreen>();
            game.enabled = false;
            game.uiAssets = uiAssets;
            game.initialLevel = first;
            game.initialSeed = (uint)firstSeed;
            game.showLevelIntro = false;
            game.HintsEnabled = false;
            game.ManualPlaytestProtected = true;
            game.DeferTerminalPresentation = true;
            game.playbackSpeed = 4;
            game.enabled = true;
            for (int number = first; number <= 100; number++)
            {
                var definition = uiAssets.boards.levels[number - 1];
                var level = JsonUtility.FromJson<LevelData>(definition.text);
                int seed = number == first && firstSeed != 0 ? firstSeed : level.tileSeed;
                var route = routes.Single(r => r.level == number && r.seed == seed);
                if (number != first) game.Load(number - 1, (uint)level.tileSeed);
                do { yield return null; } while (!game.InitializationComplete || game.Busy);
                if (number == first) HeartOfTheRain.App.Launch.StartupMilestones99.SubmitLogoFrame();
                for (int index = 0; index < route.actions.Length; index++)
                {
                    var move = route.actions[index];
                    if (!game.CanAct || game.Model.Turn != index || CampaignReplayRules.Fingerprint(game.Model) != move.before)
                        throw new InvalidOperationException($"Unexpected level {number} opening for action {index + 1}.");
                    yield return new WaitForEndOfFrame();
                    Publish(definition, move);
                    do { yield return null; } while (game.Model.Turn == index || game.Busy);
                    if (CampaignReplayRules.Fingerprint(game.Model) != move.after)
                        throw new InvalidOperationException($"Touch diverged on level {number}, action {index + 1}.");
                }
                if (game.Model.Status != "Won" || game.Model.Goals.Values.Any(count => count != 0))
                    throw new InvalidOperationException($"Goals remain on level {number}.");
                Publish(definition, null);
            }
        }
    }
}
#endif
