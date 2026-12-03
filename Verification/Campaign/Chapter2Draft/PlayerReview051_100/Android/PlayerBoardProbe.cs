#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    // Staged as CampaignAssetProbe.cs by the shared isolated QA player builder.
    public sealed class CampaignAssetProbe : MonoBehaviour
    {
        public const string Revision = "manual-board-review-1-100";
        public GameplayUIAssets uiAssets;
        GameplayScreen game;
        string dir;
        Choice active;
        [Serializable] sealed class Choice { public int serial, level, seed; public bool retry; }
        [Serializable] sealed class Inspect { public int id; }
        [Serializable] sealed class State
        {
            public int serial, level, seed, turn, moves, columns, rows, width, height;
            public float x0, y0, dx, dy;
            public int freeTool;
            public float freeX, freeY, confirmX, confirmY;
            public string status, definitionSHA256;
            public Goal[] goals;
            public int hammer, axe, ram, atlas;
        }

        Vector2 ScreenPoint(float x, float y)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(GameplayScreen);
            var view = (Camera)type.GetField("view", flags).GetValue(game);
            var root = (Transform)type.GetField("root", flags).GetValue(game);
            var local = (Vector3)type.GetMethod("Position", flags).Invoke(game, new object[] { x, y });
            var px = view.WorldToScreenPoint(root.TransformPoint(local));
            return new Vector2(px.x, Screen.height - px.y);
        }

        void Publish(string definitionSHA256, string filename)
        {
            var board = game.Model;
            var top = ScreenPoint(0, board.Level.rows - 1);
            var next = ScreenPoint(1, board.Level.rows - 2);
            var data = new State {
                serial=active.serial, level=game.CurrentLevel, seed=(int)game.CurrentSeed, turn=board.Turn, moves=board.Moves,
                status=board.Status, definitionSHA256=definitionSHA256, rows=board.Level.rows, columns=board.Level.columns,
                width=Screen.width, height=Screen.height, x0=top.x, y0=top.y, dx=next.x-top.x, dy=next.y-top.y,
                goals=board.Goals.Select(g => new Goal { family=g.Key, count=g.Value }).ToArray(),
                hammer=game.SharedToolInventory.hammer, axe=game.SharedToolInventory.axe,
                ram=game.SharedToolInventory.ram, atlas=game.SharedToolInventory.atlas
            };
            var hud=game.GetComponent<GameplayHUD>();
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            int tool=board.OpeningHammerPending?0:board.GuidedOpeningAxePending?1:board.GuidedOpeningRamPending?2:board.OpeningAtlasPending?3:-1;
            data.freeTool=tool;
            if(tool>=0){
                var buttons=(UnityEngine.UI.Button[])typeof(GameplayHUD).GetField("boosterButtons",flags).GetValue(hud);
                var rect=(RectTransform)buttons[tool].transform;
                var point=rect.TransformPoint(rect.rect.center);
                data.freeX=point.x;data.freeY=Screen.height-point.y;
                if(tool==3){var confirm=hud.OpeningAtlasConfirmScreen441.center;data.confirmX=confirm.x;data.confirmY=Screen.height-confirm.y;}
            }
            string path = Path.Combine(dir, filename);
            File.WriteAllText(path + ".tmp", JsonUtility.ToJson(data));
            File.Move(path + ".tmp", path);
        }

        IEnumerator Start()
        {
            int playback = 1;
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var intent = activity.Call<AndroidJavaObject>("getIntent"))
            {
                string run = intent.Call<string>("getStringExtra", "reviewRun");
                if (!Guid.TryParseExact(run, "N", out _)) yield break;
                dir = Path.Combine(Application.persistentDataPath, run);
                playback = intent.Call<int>("getIntExtra", "reviewPlayback", 1) == 4 ? 4 : 1;
            }
            Directory.CreateDirectory(dir);
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            GameLocale.Select(0);
            var command = Path.Combine(dir, "choice.json");
            while (true)
            {
                if (!File.Exists(command)) { yield return null; continue; }
                var choice = JsonUtility.FromJson<Choice>(File.ReadAllText(command));
                if (choice == null || choice.level < 1 || choice.level > 100 || choice.serial <= (active?.serial ?? 0))
                { yield return null; continue; }
                active = choice;
                var definition = uiAssets.boards.levels[choice.level - 1];
                var level = JsonUtility.FromJson<LevelData>(definition.text);
                uint seed = (uint)(choice.seed == 0 ? level.tileSeed : choice.seed);
                if (!game)
                {
                    game = new GameObject("Player board").AddComponent<GameplayScreen>();
                    game.enabled = false;
                    game.uiAssets = uiAssets;
                    game.initialLevel = choice.level;
                    game.initialSeed = seed;
                    game.showLevelIntro = false;
                    game.HintsEnabled = true;
                    game.playbackSpeed = playback;
                    game.ManualPlaytestProtected = true;
                    game.DeferTerminalPresentation = true;
                    game.SharedToolInventory = new BoosterInventory();
                    game.enabled = true;
                }
                else { game.SharedToolInventory = new BoosterInventory(); game.Load(choice.level - 1, seed); }
                game.ReviewInputBlocked = true;
                do { yield return null; } while (!game.InitializationComplete || game.Busy);
                HeartOfTheRain.App.Launch.StartupMilestones99.SubmitLogoFrame();
                foreach (var card in ObstacleIntroductionRules.Plan(game.Model.Level,choice.level-1,choice.retry,false))
                {
                    bool dismissed = false;
                    game.GetComponent<GameplayHUD>().ShowObstacleIntroduction(card, () => dismissed=true, game.ObstacleIntroductionSprite(card.ArtKey), false);
                    File.WriteAllText(Path.Combine(dir, $"L{active.serial}_{card.Family}.txt"), card.Title(0));
                    while (!dismissed) yield return null;
                    if (card.Family == "camera" && game.Model.Level.cameraBindingVersion == 1) game.BeginCameraLesson();
                }
                if(!choice.retry && GameplayScreen.HasMatchLesson(choice.level))game.BeginMatchLesson();
                game.SetPause(false);
                game.ReviewInputBlocked = false;
                string sha = ProfileJson.Hash(definition.text);
                int published = -1;
                int inspected = 0;
                float nextPoll = 0;
                while (true)
                {
                    if (!game.Busy && published != game.Model.Turn)
                    {
                        yield return new WaitForEndOfFrame();
                        published = game.Model.Turn;
                        Publish(sha, $"S{active.serial}_T{published}.json");
                    }
                    if (Time.unscaledTime >= nextPoll)
                    {
                        nextPoll=Time.unscaledTime + .12f;
                        if (!game.Busy && File.Exists(command) && JsonUtility.FromJson<Choice>(File.ReadAllText(command)).serial > active.serial) break;
                        string inspectPath=Path.Combine(dir,"inspect.json");
                        if (!game.Busy && File.Exists(inspectPath))
                        {
                            var inspect=JsonUtility.FromJson<Inspect>(File.ReadAllText(inspectPath));
                            if (inspect.id>inspected)
                            {
                                inspected=inspect.id;
                                Publish(sha,$"I{active.serial}_{inspected}.json");
                            }
                        }
                    }
                    yield return null;
                }
            }
        }
    }
}
#endif
