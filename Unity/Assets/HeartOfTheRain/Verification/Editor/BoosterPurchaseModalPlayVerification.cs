#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    [InitializeOnLoad]
    public static class BoosterPurchaseModalPlayVerification
    {
        const string Key = "HOTR.BoosterPurchaseModalPlayVerification";
        const string UiAsset = "Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset";
        const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        static readonly Vector2Int[] Sizes = { new Vector2Int(393, 852), new Vector2Int(320, 568) };
        static readonly string[] Tools = { "Hammer", "Axe", "Ram", "Atlas" };
        static readonly string[] Art = { "boosterHammer", "boosterAxe", "boosterRam", "boosterAtlas" };
        static readonly string[] Descriptions = { "Hits one cell.", "Hits a column.", "Hits a row.", "Shuffles movable tiles." };
        static readonly string[] Nodes = {
            "Booster purchase surface", "Booster display", "Dialog title", "Dialog body", "Booster artwork", "Booster quantity", "Booster purchase price",
            "Booster wallet balance", "Booster purchase status", "Buy booster", "Cancel booster purchase"
        };
        static string Output => Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_BOOSTER_PURCHASE_PLAY_OUT")
            ?? "../.runtime/BoosterPurchaseModal/Play");
        static IEnumerator verification;
        static int checks, frame = -1;
        static double deadline;

        static BoosterPurchaseModalPlayVerification()
        {
            if (!SessionState.GetBool(Key, false)) return;
            deadline = EditorApplication.timeSinceStartup + 100;
            EditorApplication.update += Tick;
        }

        public static void Run()
        {
            Directory.CreateDirectory(Output);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var group = ResolutionGroup();
            var editor = typeof(Editor).Assembly;
            var type = editor.GetType("UnityEditor.GameViewSize");
            var fixedSize = Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
            SessionState.SetInt(Key + ".first", (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null));
            SessionState.SetInt(Key + ".previous", (int)SelectedSize.GetValue(View));
            SessionState.SetInt(Key + ".locale", GameLocale.Current);
            foreach (var size in Sizes)
            {
                var item = Activator.CreateInstance(type, Instance, null,
                    new object[] { fixedSize, size.x, size.y, "Booster purchase test" }, null);
                group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { item });
            }
            SetSize(0);
            SessionState.SetBool(Key, true);
            EditorApplication.isPlaying = true;
        }

        static object ResolutionGroup()
        {
            var editor = typeof(Editor).Assembly;
            var groupTypes = editor.GetType("UnityEditor.GameViewSizeGroupType");
            var sizesType = editor.GetType("UnityEditor.GameViewSizes");
            var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var sizes = singleton.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            string family = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android ? "Android" : "Standalone";
            return sizesType.GetMethod("GetGroup").Invoke(sizes, new[] { Enum.Parse(groupTypes, family) });
        }

        static EditorWindow View => EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));
        static PropertyInfo SelectedSize => View.GetType().GetProperty("selectedSizeIndex", Instance);

        static void SetSize(int index)
        {
            SelectedSize.SetValue(View, SessionState.GetInt(Key + ".first", 0) + index);
            View.Repaint();
        }

        static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > deadline)
                    throw new TimeoutException($"Booster offer verification stalled at {Screen.width}x{Screen.height}.");
                if (!EditorApplication.isPlaying || Time.frameCount == frame) return;
                frame = Time.frameCount;
                verification ??= Verify();
                if (!verification.MoveNext()) Finish(null);
            }
            catch (Exception error) { Finish(error); }
        }

        static IEnumerator Verify()
        {
            Application.runInBackground = true;
            var assets = AssetDatabase.LoadAssetAtPath<GameplayUIAssets>(UiAsset);
            Check(assets && assets.boards, "The shipped M48 HUD and board assets are available.");
            var game = new GameObject("Booster purchase review board").AddComponent<GameplayScreen>();
            game.uiAssets = assets;
            game.initialLevel = 18;
            game.showLevelIntro = false;
            game.HintsEnabled = false;
            game.ReviewInputBlocked = true;
            var inventory = new BoosterInventory { hammer = 0, axe = 0, ram = 0, atlas = 0 };
            game.SharedToolInventory = inventory;
            while (!game.Ready || !game.InitializationComplete || game.Busy) yield return null;
            var hud = game.GetComponent<GameplayHUD>();
            int moves = game.Model.Moves, turn = game.Model.Turn;
            int[] locales = { 4, 1, 2, 4 };
            int[] balances = { 1250, 400, 850, 75 };
            for (int tool = 0; tool < Tools.Length; tool++)
            {
                game.ReviewInputBlocked = true;
                int layout = tool < 2 ? 0 : 1;
                var size = Sizes[layout];
                SetSize(layout);
                while (Screen.width != size.x || Screen.height != size.y) yield return null;
                yield return null;
                // Let the real HUD refresh its buttons after the board or viewport finishes initializing.
                hud.Close(true);
                game.ReviewInputBlocked = false;
                GameLocale.Select(locales[tool]);

                int requests = 0, submitted = 0;
                int price = ToolPurchaseRules.Price(tool), balance = balances[tool];
                Action<bool, string> complete = null;
                game.ToolPurchaseRequested = kind =>
                {
                    Check((int)kind == tool, "The empty footer button requested the selected booster.");
                    requests++;
                    hud.ShowToolOffer(tool, balance, price, done => { submitted++; complete = done; });
                };

                var footer = Find(game.transform, Tools[tool] + " booster").GetComponent<Button>();
                Check(game.CanAct && footer.interactable, $"The settled board and empty {Tools[tool]} are ready for input.");
                Tap(footer);
                Check(requests == 1, "The empty booster button opens the purchase offer.");
                var dialog = Find(game.transform, "Dialog");
                Check(requests == 1 && hud.IsBlocking && game.Paused && !game.CanAct,
                    "The empty stock opens one offer and pauses the actual board.");
                Check(dialog.parent.GetComponent<Image>().raycastTarget, "The dialog shield intercepts board taps.");
                double settled = Time.realtimeSinceStartupAsDouble + .22;
                while (Time.realtimeSinceStartupAsDouble < settled) yield return null;
                Canvas.ForceUpdateCanvases();
                Rect panel = ScreenBounds(dialog);
                Check(Contains(Screen.safeArea, panel), "The full panel stays within the portrait safe area.");
                var emblem = assets.Get("HeartEmblem");
                Check(emblem && !dialog.GetComponentsInChildren<Image>().Any(image => image.sprite == emblem),
                    "The card has no ornamental corner images.");
                foreach (string node in Nodes)
                {
                    var element = Find(dialog, node);
                    var bounds = ScreenBounds(element);
                    Check(bounds.width > 0 && bounds.height > 0 && Contains(panel, bounds), node + " stays within the modal.");
                }
                var image = Find(dialog, "Booster artwork").GetComponent<Image>();
                var surface = Find(dialog, "Booster purchase surface").GetComponent<Image>();
                var display = Find(dialog, "Booster display");
                var title = Find(dialog, "Dialog title").GetComponent<Text>();
                var body = Find(dialog, "Dialog body").GetComponent<Text>();
                Check(surface && surface.sprite && surface.preserveAspect && surface.sprite.name == "Booster celadon arch" &&
                    Mathf.Approximately(surface.sprite.rect.width / surface.sprite.rect.height, panel.width / panel.height),
                    "The single shaped surface preserves its authored portrait proportions.");
                Check(image.transform.IsChildOf(display) &&
                    ScreenBounds(display).yMin > ScreenBounds(title.rectTransform).yMax &&
                    ScreenBounds(title.rectTransform).yMin > ScreenBounds(body.rectTransform).yMax,
                    "The large display and item details stack clearly down the card.");
                Check(title.alignment == TextAnchor.MiddleCenter && body.alignment == TextAnchor.MiddleCenter &&
                    body.cachedTextGenerator.characterCountVisible >= body.text.Length,
                    "The full translated description fits below the item name.");
                Check(image && image.sprite == assets.Get(Art[tool]) && image.preserveAspect,
                    "The selected booster is shown with its original proportions.");
                Check(TextAt(dialog, "Dialog title") == GameLocale.T(Tools[tool]) &&
                      TextAt(dialog, "Dialog body") == GameLocale.T(Descriptions[tool]),
                    "The offer title and the specific booster description are localized.");
                Check(TextAt(dialog, "Booster quantity").Contains("1"), "The offer consistently displays one booster.");
                Check(Digits(TextAt(dialog, "Booster purchase price")) == price.ToString(), "The actual coin price is visible.");
                Check(Digits(TextAt(dialog, "Booster wallet balance")) == balance.ToString(), "The actual coin balance is visible.");
                var walletCoin = ScreenBounds(Find(dialog, "Booster wallet coin"));
                var walletBounds = ScreenBounds(Find(dialog, "Booster wallet balance"));
                Check(walletCoin.xMax < walletBounds.xMin && Mathf.Abs((walletCoin.xMin + walletBounds.xMax) * .5f - panel.center.x) < 1,
                    "The wallet icon and translated balance form a centered group.");
                var buy = Find(dialog, "Buy booster").GetComponent<Button>();
                var cancel = Find(dialog, "Cancel booster purchase").GetComponent<Button>();
                Check(buy && cancel && cancel.interactable && buy.interactable == (balance >= price),
                    "Buy reflects affordability and Cancel starts enabled.");
                var buyBounds = ScreenBounds((RectTransform)buy.transform);
                var cancelBounds = ScreenBounds((RectTransform)cancel.transform);
                var closeArt = (Image)cancel.targetGraphic;
                var closeArtBounds = ScreenBounds(closeArt.rectTransform);
                Check(closeArt.sprite == assets.Get("ToolOffer_Close") && closeArt.sprite && !closeArt.raycastTarget &&
                      assets.toolOfferCloseMaterial && closeArt.material == assets.toolOfferCloseMaterial &&
                      closeArt.material.shader.isSupported && closeArt.material.GetFloat("_CloseMark") == 1 &&
                      Contains(cancelBounds, closeArtBounds) && Contains(panel, closeArtBounds) &&
                      Vector2.Distance(closeArtBounds.center, cancelBounds.center) < 1,
                    "The jade enamel material draws a sharp X at the center of the active hit area.");
                Check(!buyBounds.Overlaps(cancelBounds) && buyBounds.height >= 44 && cancelBounds.height >= 44,
                    "Buy and Cancel have separate touch areas of at least 44 pixels.");
                var statusBounds = ScreenBounds(Find(dialog, "Booster purchase status"));
                Check(statusBounds.yMin - buyBounds.yMax >= 5 && buyBounds.yMin - panel.yMin >= 7,
                    "The status has visible breathing room and the action sits entirely inside the card rim.");

                if (tool == 0 || tool == 2 || tool == 3)
                {
                    string screenshot = Path.Combine(Output, $"{Tools[tool]}_{GameLocale.Codes[locales[tool]]}_{size.x}x{size.y}.png");
                    var previous = File.GetLastWriteTimeUtc(screenshot);
                    ScreenCapture.CaptureScreenshot(screenshot);
                    do { yield return null; } while (!File.Exists(screenshot) || File.GetLastWriteTimeUtc(screenshot) <= previous);
                    Check(new FileInfo(screenshot).Length > 0, "Unity rendered the portrait screenshot.");
                    VerifyClosePixels(screenshot, closeArtBounds);
                }

                if (tool == 0)
                {
                    Tap(buy);
                    Tap(buy);
                    Tap(cancel);
                    Check(submitted == 1 && !buy.interactable && !cancel.interactable && hud.IsBlocking,
                        "Rapid and disabled taps cannot duplicate a pending purchase or dismiss its modal.");
                    var oldCompletion = complete;
                    complete(false, "PurchasePending");
                    Check(buy.interactable && !cancel.interactable && Status(dialog) == GameLocale.T("Confirm purchase status"),
                        "Uncertain saves expose retry while preserving the pending offer.");
                    Tap(buy);
                    Check(submitted == 2 && !buy.interactable, "The explicit retry is submitted once.");
                    oldCompletion(true, null);
                    Check(hud.IsBlocking && !buy.interactable, "A late duplicate of the first callback cannot resolve the retry.");
                    complete(false, "Unavailable");
                    Check(buy.interactable && cancel.interactable &&
                          Status(dialog) == GameLocale.T("Purchase unavailable. Try again."),
                        "An ordinary rejection restores both controls with feedback.");
                    Tap(buy);
                    Check(submitted == 3, "The player can retry a rejected purchase.");
                    var initial = PlayerProfile.New(new[] { 5, 5, 3, 2 });
                    initial.coins = balance;
                    initial.tools[tool] = 0;
                    initial.currentLevel = game.CurrentLevel;
                    initial.completed = game.CurrentLevel - 1;
                    var wallet = new ProfileService(new MemoryProfileRepository(initial));
                    string attempt = Guid.NewGuid().ToString("N");
                    wallet.Reserve(attempt, game.CurrentLevel, "booster-modal-play", new[] { 0, 0, 0, 0 }, 50, 1);
                    wallet.CommitStart(attempt);
                    wallet.BuyTool(attempt, Guid.NewGuid().ToString("N"), tool);
                    var saved = wallet.Read();
                    inventory.hammer = saved.tools[tool];
                    complete(true, null);
                    Check(saved.coins == balance - price && inventory.hammer == 1,
                        "The successful fixture debits the shown price and grants one booster.");
                }
                else
                {
                    if (balance < price)
                    {
                        Tap(buy);
                        Check(Status(dialog) == GameLocale.T("Not enough coins") && hud.IsBlocking,
                            "The unaffordable offer stays open with a clear explanation.");
                    }
                    Tap(cancel);
                    Check(submitted == 0, "Cancel and unaffordable taps make no purchase request.");
                }
                yield return null;
                Check(!hud.IsBlocking && game.CanAct && game.Model.Moves == moves && game.Model.Turn == turn,
                    "Closing the offer resumes the same board without spending a move or applying a booster.");
            }

            Action<bool, string> late = null;
            hud.ShowToolOffer(0, 500, ToolPurchaseRules.Price(0), done => late = done);
            yield return null;
            Tap(Find(game.transform, "Buy booster").GetComponent<Button>());
            Check(late != null, "A pending purchase has a completion callback.");
            hud.Close(false);
            yield return null;
            late(true, null);
            Check(game.Paused && !hud.IsBlocking, "A completion after the offer is destroyed cannot resume the board.");
        }

        static string Status(Transform dialog) => TextAt(dialog, "Booster purchase status");
        static string Digits(string text) => new string(text.Where(char.IsDigit).ToArray());

        static string TextAt(Transform parent, string name)
        {
            var node = parent.GetComponentsInChildren<RectTransform>(true).SingleOrDefault(item => item.name == name);
            Check(node, "Missing offer text: " + name);
            var tmp = node.GetComponent<TMP_Text>();
            if (tmp) return tmp.text;
            var text = node.GetComponent<Text>();
            Check(text, "No text component on " + name);
            return text.text;
        }

        static void Tap(Button button)
        {
            Check(button && EventSystem.current, "A live button and EventSystem are required.");
            Canvas.ForceUpdateCanvases();
            var pointer = new PointerEventData(EventSystem.current) {
                button = PointerEventData.InputButton.Left,
                position = ScreenBounds((RectTransform)button.transform).center
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Check(hits.Count != 0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject,
                "The visible control is at the top of the hit stack: " + button.name);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        static RectTransform Find(Transform parent, string name)
        {
            var node = parent.GetComponentsInChildren<RectTransform>().SingleOrDefault(item => item.name == name);
            Check(node, "Missing active offer element: " + name);
            return node;
        }

        static Rect ScreenBounds(RectTransform node)
        {
            var corners = new Vector3[4];
            node.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        static void VerifyClosePixels(string screenshot, Rect bounds)
        {
            var frame = new Texture2D(2, 2);
            try
            {
                Check(frame.LoadImage(File.ReadAllBytes(screenshot)), "Unity screenshot decodes for the close button check.");
                int y = Mathf.FloorToInt(bounds.center.y);
                var mark = frame.GetPixel(Mathf.FloorToInt(bounds.center.x), y);
                var enamel = frame.GetPixel(Mathf.FloorToInt(bounds.center.x + bounds.width * .30f), y);
                Check(mark.r > .85f && mark.g > .75f && mark.b > .55f &&
                      enamel.g > enamel.r + .12f && enamel.g > enamel.b + .025f,
                    "The rendered close control separates the ivory X and jade face at its actual on-screen size.");

                const int rimSamples = 32;
                int continuousGold = 0;
                float radius = bounds.width * .426f;
                for (int i = 0; i < rimSamples; i++)
                {
                    float angle = i * (2 * Mathf.PI / rimSamples);
                    var point = bounds.center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    var color = frame.GetPixel(Mathf.FloorToInt(point.x), Mathf.FloorToInt(point.y));
                    if (color.r > .56f && color.r > color.g + .06f && color.g > color.b + .15f)
                        continuousGold++;
                }
                Check(continuousGold == rimSamples,
                    $"The gold rim is defined all the way around at {frame.width}x{frame.height} ({continuousGold}/{rimSamples} samples).");
            }
            finally { UnityEngine.Object.Destroy(frame); }
        }

        static bool Contains(Rect outer, Rect inner) => inner.xMin >= outer.xMin - 1 && inner.yMin >= outer.yMin - 1 &&
            inner.xMax <= outer.xMax + 1 && inner.yMax <= outer.yMax + 1;

        static void Check(bool condition, string message)
        {
            checks++;
            if (!condition) throw new InvalidOperationException(message);
        }

        static void Finish(Exception error)
        {
            EditorApplication.update -= Tick;
            SessionState.EraseBool(Key);
            GameLocale.Select(SessionState.GetInt(Key + ".locale", GameLocale.DefaultIndex));
            var result = error == null ? $"PASS: {checks} live Unity checks" : error.ToString();
            File.WriteAllText(Path.Combine(Output, "PlayMode.txt"), result);
            if (error == null) Debug.Log(result);
            else Debug.LogException(error);
            SelectedSize.SetValue(View, SessionState.GetInt(Key + ".previous", 0));
            var group = ResolutionGroup();
            int first = SessionState.GetInt(Key + ".first", 0);
            for (int i = Sizes.Length - 1; i >= 0; i--)
                group.GetType().GetMethod("RemoveCustomSize").Invoke(group, new object[] { first + i });
            EditorApplication.Exit(error == null ? 0 : 1);
        }
    }
}
#endif
