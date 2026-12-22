#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Journey;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    [InitializeOnLoad]
    public static class JourneyGalleryVerification
    {
        const string Key = "HOTR.JourneyGalleryVerification";
        const int ScreenWidth = 720, ScreenHeight = 1600;
        const string ChapterArtRoot = "GoldenHeart/ChapterIllustrations/";
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [Serializable]
        sealed class Window
        {
            public string position;
            public int first, last, mounted, limit, residentIllustrations;
            public float normalized;
            public string illustratedTexture, capture;
        }

        [Serializable]
        sealed class Report
        {
            public string status, unity, error;
            public int width, height, catalogIllustrations;
            public string scope = "Unity Editor Play Mode with an isolated Home fixture. All chapter layouts in English and Russian, plus the live portrait Journey archive, retained navigation, illustration cache, reader, progression gates, locale switching and Home chapter artwork.";
            public List<Window> windows = new List<Window>();
            public List<string> checks = new List<string>();
        }

        static JourneyPage page;
        static ScrollRect scroll;
        static JourneyCatalog catalog;
        static Report report;
        static int phase, homeLevel;
        static double deadline;
        static bool finished, readerVerificationInProgress;
        static string Output => Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_JOURNEY_GALLERY_OUTPUT") ??
            "../Verification/Evidence/GoldenHeart/JourneyGallery");

        static JourneyGalleryVerification()
        {
            if (SessionState.GetBool(Key, false)) Attach();
        }

        public static void Run()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var journeyAssets = AssetDatabase.LoadAssetAtPath<JourneyAssets>("Assets/HeartOfTheRain/App/Journey/JourneyAssets.asset");
            if (!journeyAssets || !journeyAssets.home || !journeyAssets.catalog)
                throw new InvalidOperationException("Journey fixture assets are missing.");
            var root = new GameObject("Isolated Journey gallery verification");
            var home = root.AddComponent<HomePage>();
            var serializedHome = new SerializedObject(home);
            serializedHome.FindProperty("assets").objectReferenceValue = journeyAssets.home;
            serializedHome.ApplyModifiedPropertiesWithoutUndo();
            var journey = root.AddComponent<JourneyPage>();
            journey.home = home;
            journey.assets = journeyAssets;

            ConfigurePortrait();
            SessionState.SetInt(Key + ".locale", GameLocale.Current);
            SessionState.SetBool(Key, true);
            Attach();
            EditorApplication.isPlaying = true;
        }

        static void Attach()
        {
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
            deadline = EditorApplication.timeSinceStartup + 30;
        }

        static void OnLog(string message, string stack, LogType type)
        {
            if ((type == LogType.Error || type == LogType.Exception || type == LogType.Assert) && EditorApplication.isPlaying)
                Finish(message + "\n" + stack);
        }

        static EditorWindow GameView() => EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));
        static PropertyInfo SizeSelection(EditorWindow view) => view.GetType().GetProperty("selectedSizeIndex", Private | BindingFlags.Public);

        static object SizeGroup()
        {
            var assembly = typeof(Editor).Assembly;
            var type = assembly.GetType("UnityEditor.GameViewSizes");
            var singleton = typeof(ScriptableSingleton<>).MakeGenericType(type);
            var instance = singleton.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            string platform = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android ? "Android" : "Standalone";
            return type.GetMethod("GetGroup").Invoke(instance, new[] { Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeGroupType"), platform) });
        }

        static void ConfigurePortrait()
        {
            var view = GameView();
            var group = SizeGroup();
            int index = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
            var assembly = typeof(Editor).Assembly;
            var size = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"), Private | BindingFlags.Public,
                null, new[] { Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"),
                    (object)ScreenWidth, ScreenHeight, "HOTR Journey gallery" }, null);
            SessionState.SetInt(Key + ".previous", (int)SizeSelection(view).GetValue(view));
            SessionState.SetInt(Key + ".portrait", index);
            group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
            SizeSelection(view).SetValue(view, index);
            view.Repaint();
        }

        static void RestoreGameView()
        {
            int index = SessionState.GetInt(Key + ".portrait", -1);
            if (index < 0) return;
            var view = GameView();
            SizeSelection(view).SetValue(view, SessionState.GetInt(Key + ".previous", 0));
            var group = SizeGroup();
            group.GetType().GetMethod("RemoveCustomSize").Invoke(group, new object[] { index });
            SessionState.EraseInt(Key + ".portrait");
            SessionState.EraseInt(Key + ".previous");
        }

        static void Check(bool condition, string description)
        {
            if (!condition) throw new InvalidOperationException(description);
            report.checks.Add(description);
        }

        static string IllustrationKey(int chapter) => "Chapter" + chapter.ToString("000", CultureInfo.InvariantCulture);
        static string IllustrationResource(int chapter) => ChapterArtRoot + IllustrationKey(chapter);

        static bool ExactIllustration(Texture texture, int chapter)
        {
            if (!texture) return false;
            var path = Path.ChangeExtension(AssetDatabase.GetAssetPath(texture), null);
            return path != null && path.EndsWith("/Resources/" + IllustrationResource(chapter), StringComparison.Ordinal);
        }

        static void VerifyCatalog()
        {
            var expected = Enumerable.Range(1, 100).ToArray();
            catalog = JsonUtility.FromJson<JourneyCatalog>(page.assets.catalog.text);
            Check(catalog.chapters.Select(c => c.number).SequenceEqual(expected), "Catalog contains every story from Chapter 1 to 100 in sequence.");
            Check(catalog.chapters.All(c => !string.IsNullOrWhiteSpace(c.title) && !string.IsNullOrWhiteSpace(c.opening) && !string.IsNullOrWhiteSpace(c.ending)),
                "All stories have titles, opening text and ending text.");
            Check(catalog.chapters.Take(2).All(c => page.assets.Find(c.art)), "The first two approved chapter illustrations resolve through their existing sprites.");

            var artPaths = AssetDatabase.GetAllAssetPaths()
                .Where(path => (path.Contains("/Resources/" + ChapterArtRoot) || path.Contains("/Resources/GoldenHeart/JourneyIllustrations/")) &&
                    AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(Texture2D))
                .Select(path => Path.ChangeExtension(path.Substring(path.IndexOf("/Resources/", StringComparison.Ordinal) + "/Resources/".Length), null))
                .ToArray();
            Check(artPaths.Length == 98 && new HashSet<string>(artPaths, StringComparer.Ordinal).SetEquals(expected.Skip(2).Select(IllustrationResource)),
                "Chapters 3 through 100 each have one canonical illustration.");
            report.catalogIllustrations = artPaths.Length;
            foreach (var (number, sprite) in new[] { (3, page.assets.home.chapterThreeBackground), (4, page.assets.home.chapterFourBackground),
                (5, page.assets.home.chapterFiveBackground) })
                Check(sprite && ExactIllustration(sprite.texture, number) && page.assets.Find(IllustrationKey(number)) == sprite,
                    "Chapter " + number + " Journey artwork uses the same canonical sprite as Home.");
            Check(catalog.chapters.Skip(2).All(c => c.art == IllustrationKey(c.number)), "Every chapter after Chapter 2 links to its numbered illustration.");

            var session = new JourneySession(catalog);
            session.SetProgress(0);
            Check(session.Cards().Select(c => c.number).SequenceEqual(expected) && expected.Where(session.Unlocked).SequenceEqual(new[] { 1 }),
                "All 100 gallery cards appear at the start and only Chapter 1 is unlocked.");
            Check(!session.Open(2) && session.Open(1) && session.Next() && session.State.beat == 1 && !session.Complete(1),
                "The complete first story is readable while the next chapter card is locked.");
            session.SetProgress(29);
            Check(session.State.beat == 1 && session.Reading && session.Previous() && session.State.beat == 0,
                "Refreshing unfinished campaign progress preserves the reader page, and Back returns to the opening.");
            session.Close();
            session.SetProgress(49);
            Check(!session.Unlocked(2), "Chapter 2 stays locked through Level 49.");
            session.SetProgress(50);
            Check(session.Cards().Select(c => c.number).SequenceEqual(expected) &&
                expected.Where(session.Unlocked).SequenceEqual(new[] { 1, 2 }), "At Level 50 Chapters 1 and 2 are unlocked and all 100 cards stay in numerical order.");
            Check(!session.Open(3) && session.Open(2) && session.Next() && !session.Complete(2) && session.Open(1) && session.Complete(1),
                "Level 50 unlocks the Chapter 2 story card while Chapter 3 stays locked.");
            Check(session.Open(2) && session.Next(), "Open the second page of Chapter 2 before testing its unlock threshold.");
            session.SetProgress(49);
            Check(!session.Reading && !session.Open(2), "An open reader closes if its chapter is no longer unlocked.");
            session.SetProgress(50);
            Check(session.Open(1) && session.Next() &&
                JourneyLayout.Build(393, 852, session, animationAvailable: true).content.elements.Any(e => e.id == "reader-watch" && e.action == "celebration"),
                "Chapter completion still exposes the celebration on the second reader page.");
            session.Close();

            foreach (var size in new[] { new Vector2Int(320, 720), new Vector2Int(393, 852) })
            {
                var layout = JourneyLayout.Build(size.x, size.y, session);
                var cards = layout.content.elements.Where(e => e.kind == "group" && e.parent == "" && e.id.StartsWith("chapter-", StringComparison.Ordinal)).ToArray();
                Check(cards.Select(e => e.id).SequenceEqual(session.Cards().Select(c => "chapter-" + c.number)) &&
                    cards.All(e => e.x >= 0 && e.x + e.width <= layout.width + .01f && e.y + e.height <= layout.content.height + .01f),
                    "Full portrait layout holds all chapter panels within its scroll content at " + size.x + "×" + size.y + ".");
            }

            VerifyChapterCopy();
        }

        static string ChapterTitle(JourneyChapter chapter) => GameLocale.Current == 4 ? chapter.russianTitle : chapter.title;

        static string ChapterCopy(JourneyChapter chapter, bool ending) => GameLocale.Current == 4
            ? (ending ? chapter.russianEnding : chapter.russianOpening)
            : (ending ? chapter.ending : chapter.opening);

        static void VerifyChapterCopy()
        {
            int previousLocale = GameLocale.Current;
            var session = new JourneySession(catalog);
            session.SetProgress(JourneySession.LastLevel(100));
            try
            {
                foreach (int locale in new[] { 0, 4 })
                {
                    GameLocale.Select(locale);
                    string language = locale == 4 ? "Russian" : "English";
                    session.SetProgress(JourneySession.LastLevel(100));
                    var archive = JourneyLayout.Build(320, 480, session).content.elements;
                    foreach (var chapter in catalog.chapters)
                    {
                        string title = ChapterTitle(chapter);
                        Check(!string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(ChapterCopy(chapter, false)) &&
                            !string.IsNullOrWhiteSpace(ChapterCopy(chapter, true)),
                            language + " Chapter " + chapter.number + " has complete copy.");
                        var cardTitle = archive.Single(e => e.id == "chapter-" + chapter.number + "-title");
                        Check(cardTitle.text == JourneyText.Wrap(title, cardTitle.width, cardTitle.fontSize, true),
                            language + " Chapter " + chapter.number + " archive title matches its catalog entry.");

                        session.SetProgress(JourneySession.FirstLevel(chapter.number) - 1);
                        Check(session.Open(chapter.number) && !session.Complete(chapter.number), "The active fixture can open Chapter " + chapter.number + ".");
                        VerifyReaderLayout(session, chapter, false, language);
                        Check(session.Next(), "The active fixture can reach the ending of Chapter " + chapter.number + ".");
                        VerifyReaderLayout(session, chapter, true, language);
                        session.Close();
                    }
                }
            }
            finally { GameLocale.Select(previousLocale); }
        }

        static void VerifyReaderLayout(JourneySession session, JourneyChapter chapter, bool ending, string language)
        {
            var layout = JourneyLayout.Build(320, 480, session, animationAvailable: true).content.elements;
            var heading = layout.Single(e => e.id == "reader-heading");
            var prose = layout.Single(e => e.id == "reader-copy");
            var next = layout.Single(e => e.id == "reader-next");
            Check(heading.text == JourneyText.Wrap(ChapterTitle(chapter), heading.width - 4, heading.fontSize, true) &&
                prose.text == JourneyText.Wrap(ChapterCopy(chapter, ending), prose.width - 4, prose.fontSize) &&
                WithoutWhitespace(prose.text) == WithoutWhitespace(ChapterCopy(chapter, ending)),
                language + " Chapter " + chapter.number + (ending ? " ending" : " opening") +
                " retains its complete title and reader copy on the narrow portrait layout.");
            Check(next.action == (ending ? "reader-close" : "next") && !layout.Any(e => e.id == "reader-watch"),
                language + " Chapter " + chapter.number + " has its reader action while the completion celebration remains locked.");
        }

        static string WithoutWhitespace(string value) => new string(value.Where(c => !char.IsWhiteSpace(c)).ToArray());

        static T Field<T>(string name) => (T)typeof(JourneyPage).GetField(name, Private).GetValue(page);

        static int ChapterOf(RawImage cover)
        {
            string name = cover.name;
            if (!name.StartsWith("chapter-", StringComparison.Ordinal) || !name.EndsWith("-cover", StringComparison.Ordinal)) return 0;
            return int.TryParse(name.Substring(8, name.Length - 14), out int chapter) ? chapter : 0;
        }

        static RawImage[] MountedCovers() => scroll.content.GetComponentsInChildren<RawImage>().Where(cover => ChapterOf(cover) > 0).ToArray();
        static RawImage Cover(int chapter) => MountedCovers().FirstOrDefault(cover => ChapterOf(cover) == chapter);

        static bool CenterVisible(RawImage cover)
        {
            if (!cover) return false;
            var point = cover.rectTransform.TransformPoint(cover.rectTransform.rect.center);
            return scroll.viewport.rect.Contains(scroll.viewport.InverseTransformPoint(point));
        }

        static Button OpenButton(int chapter)
        {
            var label = scroll.content.GetComponentsInChildren<HomeControlLabel>().FirstOrDefault(item => item.action == "view:" + chapter);
            return label ? label.GetComponent<Button>() : null;
        }

        static void EnterJourney(int completed)
        {
            page.Hide();
            page.ApplyCampaignProgress(completed);
            page.home.NavigationRequested.Invoke("journey");
        }

        static void CheckEntry(int chapter, bool lastRow = false)
        {
            var button = OpenButton(chapter);
            Check(button && EventSystem.current.currentSelectedGameObject == button.gameObject,
                "Opening Journey focuses View Story for Chapter " + chapter + ".");
            var card = (RectTransform)button.transform.parent;
            var corners = new Vector3[4];
            card.GetWorldCorners(corners);
            float top = scroll.viewport.rect.yMax - scroll.viewport.InverseTransformPoint(corners[1]).y;
            float bottom = scroll.viewport.rect.yMax - scroll.viewport.InverseTransformPoint(corners[0]).y;
            Check(top >= -.5f && bottom <= scroll.viewport.rect.height + .5f &&
                (lastRow ? scroll.verticalNormalizedPosition < .001f : Mathf.Abs(top - 14) < 1),
                "The full Chapter " + chapter + " card is visible at its opening row, within the scroll limits.");
        }

        static void AssertLocked(RawImage cover)
        {
            int chapter = ChapterOf(cover);
            var mask = cover.transform.parent;
            var overlay = mask.Find("chapter-" + chapter + "-locked-overlay");
            Check(!OpenButton(chapter) && overlay && overlay.GetComponent<Image>().color.a > 0,
                "Chapter " + chapter + " shows its locked veil and has no View Story button.");
            page.Request("view:" + chapter);
            Check(!page.Reading, "Chapter " + chapter + " also rejects a direct reader request.");
        }

        static void MoveScroll(float position, int nextPhase)
        {
            scroll.StopMovement();
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = position;
            Move(nextPhase);
        }

        static void Move(int nextPhase)
        {
            phase = nextPhase;
            deadline = EditorApplication.timeSinceStartup + 15;
        }

        static void RecordWindow(string position, RawImage illustrated = null)
        {
            var mounted = MountedCovers();
            var mountedNumbers = mounted.Select(ChapterOf).ToArray();
            var order = new JourneySession(catalog);
            order.SetProgress(page.ReviewState.completedLevels);
            var layout = JourneyLayout.Build(scroll.viewport.rect.width, Screen.height / page.home.CurrentUIScale, order);
            var cards = layout.content.elements.Where(e => e.parent == "" && e.id.StartsWith("chapter-", StringComparison.Ordinal)).ToArray();
            int columns = cards.TakeWhile(e => e.y == cards[0].y).Count();
            float rowStride = cards[columns].y - cards[0].y;
            int limit = (Mathf.CeilToInt(scroll.viewport.rect.height / rowStride) + 3) * columns;
            var cache = Field<IDictionary>("loadedChapterArt");
            int archiveCount = Field<IDictionary>("archiveCards").Count;
            var mountedArt = new HashSet<string>(mountedNumbers.Where(n => n >= 5).Select(IllustrationResource), StringComparer.Ordinal);
            Check(mounted.Length > 0 && mounted.Length == archiveCount && mountedNumbers.Distinct().Count() == mounted.Length && mounted.Length <= limit,
                position + " mounts unique visible chapter cards within the window and overscan limit.");
            Check(cache.Count <= mountedArt.Count && cache.Keys.Cast<string>().All(mountedArt.Contains),
                position + " retains illustration textures only for the mounted gallery window.");
            report.windows.Add(new Window
            {
                position = position, first = mountedNumbers.Min(), last = mountedNumbers.Max(),
                normalized = scroll.verticalNormalizedPosition, mounted = mounted.Length, limit = limit,
                residentIllustrations = cache.Count, illustratedTexture = illustrated ? AssetDatabase.GetAssetPath(illustrated.texture) : ""
            });
        }

        static bool MountedIllustrationsReady() => MountedCovers().All(cover => ExactIllustration(cover.texture, ChapterOf(cover)));

        static bool MountedIllustrationCacheSettled()
        {
            var mounted = new HashSet<string>(MountedCovers().Where(c => ChapterOf(c) >= 5)
                .Select(c => IllustrationResource(ChapterOf(c))), StringComparer.Ordinal);
            return Field<IDictionary>("loadedChapterArt").Keys.Cast<string>().All(mounted.Contains);
        }

        static void Capture(string file, bool recordWindow = true, Canvas canvas = null)
        {
            if (!canvas) canvas = Field<Canvas>("canvas");
            var owner = new GameObject("Chapter artwork capture camera");
            owner.transform.position = new Vector3(-10000, 0, -10);
            var camera = owner.AddComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            var target = RenderTexture.GetTemporary(ScreenWidth, ScreenHeight, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            var mode = canvas.renderMode;
            var worldCamera = canvas.worldCamera;
            float distance = canvas.planeDistance;
            Texture2D pixels = null;
            try
            {
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                pixels = new Texture2D(ScreenWidth, ScreenHeight, TextureFormat.RGBA32, false);
                pixels.ReadPixels(new Rect(0, 0, ScreenWidth, ScreenHeight), 0, 0);
                pixels.Apply();
                Directory.CreateDirectory(Output);
                File.WriteAllBytes(Path.Combine(Output, file), pixels.EncodeToPNG());
                if (recordWindow) report.windows.Last().capture = file;
            }
            finally
            {
                canvas.renderMode = mode;
                canvas.worldCamera = worldCamera;
                canvas.planeDistance = distance;
                camera.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                if (pixels) UnityEngine.Object.Destroy(pixels);
                UnityEngine.Object.Destroy(owner);
            }
        }

        static void ClickReaderButton(string id)
        {
            var rect = Field<Dictionary<string, RectTransform>>("nodes")[id];
            var button = rect.GetComponent<Button>();
            Check(button && button.IsInteractable() && EventSystem.current, id + " is interactable in the live reader.");
            Canvas.ForceUpdateCanvases();
            var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, position = point, pressPosition = point };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            var graphic = button.targetGraphic;
            string detail = "point=" + point + " safe=" + Screen.safeArea + " depth=" + graphic.depth +
                " culled=" + graphic.canvasRenderer.cull + " hits=" + string.Join(",", hits.Select(hit => hit.gameObject.name + "/" + hit.depth));
            if (Application.isBatchMode && hits.Count == 0 && graphic.depth < 0)
            {
                Check(graphic.raycastTarget && RectTransformUtility.RectangleContainsScreenPoint(rect, point) && graphic.Raycast(point, null),
                    id + " center passes graphic hit filtering without headless render depth. " + detail);
            }
            else
            {
                Check(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == button,
                    id + " receives a native UI raycast at the center of the button. " + detail);
            }
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        static IEnumerator ReadChapter(int chapter, bool complete)
        {
            float archivePosition = scroll.verticalNormalizedPosition;
            bool reduceMotion = page.home.State.reduceMotion;
            page.home.State.reduceMotion = true;
            try
            {
                var button = OpenButton(chapter);
                Check(button && button.IsInteractable(), "Chapter " + chapter + " has a working View Story button.");
                button.onClick.Invoke();
                var art = Field<RawImage>("storyImage");
                Check(page.Reading && page.ReviewState.readingChapter == chapter && art &&
                    art.texture == page.assets.Find(catalog.chapters[chapter - 1].art).texture,
                    "Chapter " + chapter + " opens its reader with its own illustration.");
                CheckRenderedReader(chapter, false);
                // Reflow rebuilds every Graphic. A real tap arrives after the
                // new page has had a frame to establish its native draw order.
                yield return new WaitForSecondsRealtime(.12f);
                ClickReaderButton("reader-next");
                Check(page.ReviewState.beat == 1, "Clicking Next opens the second page of Chapter " + chapter + ".");
                CheckRenderedReader(chapter, true);
                if (!complete && chapter == 1 && GameLocale.Current == 4)
                {
                    yield return new WaitForSecondsRealtime(.12f);
                    Capture("Journey_Chapter1_Page2_Russian_720x1600.png", recordWindow: false);
                }
                if (!complete)
                {
                    Check(!Field<Dictionary<string, RectTransform>>("nodes").ContainsKey("reader-watch"),
                        "The active Chapter " + chapter + " reader has no completion celebration.");
                    page.ApplyCampaignProgress(page.ReviewState.completedLevels);
                    Check(page.ReviewState.beat == 1, "Refreshing campaign progress leaves the active reader on page two.");
                    CheckRenderedReader(chapter, true);
                }
                yield return new WaitForSecondsRealtime(.12f);
                ClickReaderButton("reader-prev");
                Check(page.ReviewState.beat == 0, "Clicking Back restores page one of Chapter " + chapter + ".");
                CheckRenderedReader(chapter, false);
                yield return new WaitForSecondsRealtime(.12f);
                ClickReaderButton("reader-next");
                yield return new WaitForSecondsRealtime(.12f);
                ClickReaderButton("reader-next");
                Check(!page.Reading && scroll.enabled && Mathf.Abs(scroll.verticalNormalizedPosition - archivePosition) < .001f,
                    "Clicking Done on Chapter " + chapter + " restores the previous gallery scroll position.");
            }
            finally { page.home.State.reduceMotion = reduceMotion; }
        }

        static void BeginReaderVerification(IEnumerator steps)
        {
            readerVerificationInProgress = true;
            page.StartCoroutine(RunReaderVerification(steps));
        }

        static IEnumerator RunReaderVerification(IEnumerator steps)
        {
            yield return steps;
            readerVerificationInProgress = false;
        }

        static IEnumerator ReadChapterThen(int chapter, bool complete, Action afterward)
        {
            yield return ReadChapter(chapter, complete);
            afterward();
        }

        static IEnumerator ReadFirstChapterInBothLanguages()
        {
            yield return ReadChapter(1, false);
            GameLocale.Select(0);
            page.ApplyCampaignProgress(29);
            yield return ReadChapter(1, false);
            GameLocale.Select(4);
            page.ApplyCampaignProgress(29);
            MoveScroll(.5f, 2);
        }

        static IEnumerator VerifyReplacementArtwork()
        {
            EnterJourney(100);
            var session = new JourneySession(catalog);
            session.SetProgress(100);
            var layout = JourneyLayout.Build(scroll.viewport.rect.width, Screen.height / page.home.CurrentUIScale, session);
            float travel = scroll.content.rect.height - scroll.viewport.rect.height;
            for (int chapter = 3; chapter <= 10; chapter++)
            {
                scroll.StopMovement();
                float top = layout.content.elements.Single(element => element.id == "chapter-" + chapter).y;
                scroll.verticalNormalizedPosition = 1 - Mathf.Clamp01(top / travel);
                yield return new WaitUntil(() => CenterVisible(Cover(chapter)) && ExactIllustration(Cover(chapter).texture, chapter));
                report.checks.Add("The live Chapter " + chapter + " card loads its replacement artwork.");
                if (chapter > 3) AssertLocked(Cover(chapter));
                if (chapter == 10) Capture("Journey_Chapter10_Locked_720x1600.png", recordWindow: false);
            }

            EnterJourney(100);
            var button = OpenButton(3);
            Check(button && button.IsInteractable(), "Chapter 3 opens for reading after 100 clears.");
            button.onClick.Invoke();
            yield return new WaitUntil(() => ExactIllustration(Field<RawImage>("storyImage").texture, 3));
            Check(page.Reading && page.ReviewState.readingChapter == 3, "The Chapter 3 reader uses the replacement illustration.");
            yield return VerifyHomeChapterArtwork();
        }

        static IEnumerator VerifyHomeChapterArtwork()
        {
            page.Hide();
            var home = page.home;
            var state = home.State;
            var original = (state.currentLevel, state.chapterNumber, state.completedLevelsInChapter);
            var artwork = new[] { page.assets.home.chapterBackground, page.assets.home.chapterTwoBackground,
                page.assets.home.chapterThreeBackground, page.assets.home.chapterFourBackground, page.assets.home.chapterFiveBackground };
            try
            {
                foreach (var (completed, chapter) in new[] { (49, 1), (50, 2), (99, 2), (100, 3), (149, 3), (150, 4), (199, 4), (200, 5) })
                {
                    state.currentLevel = CampaignFrontier.DisplayLevel(completed, CampaignProgression.NextPlayable(completed),
                        CampaignProgression.MaxSupportedLevel);
                    state.chapterNumber = CampaignProgression.HomeChapter(completed);
                    state.completedLevelsInChapter = CampaignProgression.CompletedInChapter(completed);
                    home.ApplyState(state);
                    var sprite = artwork[chapter - 1];
                    AssertHomeArtwork(sprite, "After " + completed + " clears, Home shows the Chapter " + chapter + " artwork.");
                    if (completed != 100 && completed != 150 && completed != 200) continue;

                    page.UseHomeProgress();
                    home.Request("journey");
                    yield return new WaitUntil(() => CenterVisible(Cover(chapter)));
                    Check(page.ReviewState.completedLevels == completed && Cover(chapter).texture == sprite.texture,
                        "Journey opens the same active chapter artwork after " + completed + " clears.");
                    scroll.StopMovement();
                    scroll.verticalNormalizedPosition = 0;
                    yield return new WaitUntil(() => CenterVisible(Cover(100)) && ExactIllustration(Cover(100).texture, 100));
                    Check(!Cover(3) && !Cover(4) && !Cover(5) && Field<IDictionary>("loadedChapterArt").Keys.Cast<string>()
                        .All(path => path != IllustrationResource(3) && path != IllustrationResource(4) && path != IllustrationResource(5)),
                        "Scrolling away retires the shared cards without adding their artwork to the pageable cache.");
                    page.Request("home");
                    AssertHomeArtwork(sprite, "Returning from Journey preserves the Chapter " + chapter + " Home and profile artwork.");
                    Capture($"Home_Chapter{chapter}_720x1600.png", recordWindow: false, canvas: home.GetComponentInChildren<Canvas>());
                }
            }
            finally
            {
                page.Hide();
                (state.currentLevel, state.chapterNumber, state.completedLevelsInChapter) = original;
                home.ApplyState(state);
            }
        }

        static bool HiddenIllustrationsReleased() => Field<ResourceRequest>("chapterArtRequest") == null &&
            Field<IDictionary>("loadedChapterArt").Count == 0;

        static IEnumerator VerifyDeferredIllustrationRetirement()
        {
            // The early chapters share their illustrations with Home. Exercise a cover owned by the archive cache.
            const int chapter = 50;
            EnterJourney((chapter - 1) * JourneySession.LevelsPerChapter);
            yield return new WaitUntil(() => CenterVisible(Cover(chapter)) && ExactIllustration(Cover(chapter).texture, chapter));
            var cover = Cover(chapter);
            var cache = Field<IDictionary>("loadedChapterArt");
            Check(cache.Contains(IllustrationResource(chapter)), "The archive cache owns the chapter illustration under test.");
            int resident = cache.Count;
            page.Request("home");
            Check(!page.IsVisible && resident > 0 && cache.Count == resident,
                "Returning Home defers chapter texture retirement beyond the navigation action.");
            yield return new WaitUntil(HiddenIllustrationsReleased);
            Check(cover && cover.texture && !ExactIllustration(cover.texture, chapter),
                "The hidden archive releases chapter art while retaining reusable cards with their placeholders.");
            page.home.NavigationRequested.Invoke("journey");
            Check(Cover(chapter) == cover, "Reopening after the cache drains reuses the visible chapter card.");
            CheckEntry(chapter);
            yield return new WaitUntil(() => ExactIllustration(cover.texture, chapter));
            Check(ExactIllustration(cover.texture, chapter), "Reopening reloads the exact illustration into the retained chapter card.");
            page.Hide();
            page.UseHomeProgress();
        }

        static void AssertHomeArtwork(Sprite sprite, string description)
        {
            var home = page.home;
            var background = home.GetComponentsInChildren<RawImage>().SingleOrDefault(image => image.name == "Chapter artwork");
            Check(home.PresentationInteractable && sprite && sprite.texture && home.ProfileBackground == sprite &&
                background && background.texture == sprite.texture, description);
        }

        static void CheckRenderedReader(int chapterNumber, bool ending)
        {
            var chapter = catalog.chapters[chapterNumber - 1];
            var nodes = Field<Dictionary<string, RectTransform>>("nodes");
            Check(RenderedCopyMatches(nodes["reader-heading"], ChapterTitle(chapter), true) &&
                RenderedCopyMatches(nodes["reader-copy"], ChapterCopy(chapter, ending), false),
                "Live Chapter " + chapterNumber + (ending ? " ending" : " opening") +
                " renders its own full text in locale " + GameLocale.Current + ".");
        }

        static bool RenderedCopyMatches(RectTransform node, string source, bool heading)
        {
            var lines = node.GetComponentsInChildren<Text>();
            var rendered = string.Join("\n", lines.Select(line => line.text));
            return lines.Length > 0 && rendered == JourneyText.Wrap(source, node.rect.width - 4, lines[0].fontSize, heading) &&
                WithoutWhitespace(rendered) == WithoutWhitespace(source);
        }

        static void Tick()
        {
            if (finished || !EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            try
            {
                if (EditorApplication.timeSinceStartup > deadline)
                    throw new TimeoutException("Journey gallery did not reach state " + phase + ". Screen " + Screen.width + "×" + Screen.height + ".");
                if (readerVerificationInProgress) return;
                if (phase == 0)
                {
                    page = UnityEngine.Object.FindFirstObjectByType<JourneyPage>();
                    if (!page || page.ReviewState == null || Screen.width != ScreenWidth || Screen.height != ScreenHeight) return;
                    report = new Report { unity = Application.unityVersion, width = Screen.width, height = Screen.height };
                    VerifyCatalog();
                    GameLocale.Select(4);
                    homeLevel = page.home.State.currentLevel;
                    page.ApplyCampaignProgress(29);
                    page.Show();
                    scroll = Field<ScrollRect>("scroll");
                    Check(page.IsVisible && scroll && scroll.enabled, "Journey opens its live archive in the portrait Game View.");
                    Move(1);
                    return;
                }
                if (phase == 1)
                {
                    var chapter1 = Cover(1);
                    var chapter2 = Cover(2);
                    if (!CenterVisible(chapter1) || !chapter2) return;
                    Check(chapter1.texture == page.assets.Find(catalog.chapters[0].art).texture &&
                        chapter2.texture == page.assets.Find(catalog.chapters[1].art).texture, "The first two gallery cards use their original, distinct illustrations.");
                    CheckEntry(1);
                    RecordWindow("top");
                    AssertLocked(chapter2);
                    var title = Field<Dictionary<string, RectTransform>>("nodes")["title"];
                    page.Hide();
                    page.home.NavigationRequested.Invoke("journey");
                    Check(Cover(1) == chapter1 && Cover(2) == chapter2 &&
                        Field<Dictionary<string, RectTransform>>("nodes")["title"] == title,
                        "Opening the unchanged archive reuses its title and visible chapter cards.");
                    CheckEntry(1);
                    EnterJourney(50);
                    Check(Field<Dictionary<string, RectTransform>>("nodes")["title"] != title && OpenButton(2),
                        "Completing Chapter 1 refreshes the archive and unlocks Chapter 2 on reentry.");
                    CheckEntry(2);
                    EnterJourney(29);
                    CheckEntry(1);
                    BeginReaderVerification(ReadFirstChapterInBothLanguages());
                    return;
                }
                if (phase == 2)
                {
                    var cover = MountedCovers().FirstOrDefault(c => ChapterOf(c) >= 47 && ChapterOf(c) <= 54 && CenterVisible(c) && ExactIllustration(c.texture, ChapterOf(c)));
                    if (!cover || !MountedIllustrationsReady() || !MountedIllustrationCacheSettled()) return;
                    RecordWindow("middle", cover);
                    AssertLocked(cover);
                    Capture("Journey_Middle_720x1600.png");
                    MoveScroll(0, 3);
                    return;
                }
                if (phase == 3)
                {
                    var cover = Cover(100);
                    if (!CenterVisible(cover) || !ExactIllustration(cover.texture, 100) || !MountedIllustrationsReady() || !MountedIllustrationCacheSettled()) return;
                    RecordWindow("bottom", cover);
                    AssertLocked(cover);
                    var range = cover.transform.parent.parent.Find("chapter-100-range").GetComponent<Text>().text;
                    Check(range.Contains("4951") && range.Contains("5000"), "Chapter 100 shows its own level range from 4951 to 5000.");
                    Check(scroll.verticalNormalizedPosition < .01f && !Cover(1), "The last card is reachable while the original window has unmounted.");
                    Capture("Journey_Chapter100_720x1600.png");
                    EnterJourney(50);
                    Move(4);
                    return;
                }
                if (phase == 4)
                {
                    var first = Cover(1);
                    var second = Cover(2);
                    var third = Cover(3);
                    if (!first || !CenterVisible(second) || !third || Field<CanvasGroup>("fade").alpha < .99f || !MountedIllustrationCacheSettled()) return;
                    CheckEntry(2);
                    Check(first.transform.position.y > second.transform.position.y && second.transform.position.y > third.transform.position.y,
                        "After 50 clears Chapter 1 is above the current Chapter 2 and Chapter 3 is below it.");
                    RecordWindow("entry after 50 clears", second);
                    Capture("Journey_Chapter2_Entry_720x1600.png");
                    AssertLocked(third);
                    BeginReaderVerification(ReadChapterThen(2, false, () => MoveScroll(.998f, 5)));
                    return;
                }
                if (phase == 5)
                {
                    if (!CenterVisible(Cover(1)) || Mathf.Abs(scroll.verticalNormalizedPosition - .998f) >= .001f) return;
                    BeginReaderVerification(ReadChapterThen(1, true, () =>
                    {
                        EnterJourney(100);
                        Move(6);
                    }));
                    return;
                }
                if (phase == 6)
                {
                    if (!CenterVisible(Cover(3)) || !ExactIllustration(Cover(3).texture, 3) || Field<CanvasGroup>("fade").alpha < .99f || !MountedIllustrationCacheSettled()) return;
                    CheckEntry(3);
                    Check(!OpenButton(4), "Chapter 4 stays locked until 150 clears.");
                    RecordWindow("entry after 100 clears", Cover(3));
                    Capture("Journey_Chapter3_Entry_720x1600.png");
                    page.home.SetUIScale(1);
                    EnterJourney(50);
                    CheckEntry(2);
                    Check(Mathf.Abs(Cover(1).transform.position.y - Cover(2).transform.position.y) < 1 &&
                        Cover(1).transform.position.x < Cover(2).transform.position.x,
                        "In two columns, Chapter 2 opens on the right of Chapter 1 in the first row.");
                    EnterJourney(100);
                    Move(7);
                    return;
                }
                if (phase == 7)
                {
                    if (!CenterVisible(Cover(3)) || !ExactIllustration(Cover(3).texture, 3) ||
                        !Cover(4) || !ExactIllustration(Cover(4).texture, 4) || Field<CanvasGroup>("fade").alpha < .99f || !MountedIllustrationCacheSettled()) return;
                    CheckEntry(3);
                    Check(Cover(2).transform.position.y > Cover(3).transform.position.y &&
                        Mathf.Abs(Cover(3).transform.position.y - Cover(4).transform.position.y) < 1 &&
                        Cover(3).transform.position.x < Cover(4).transform.position.x,
                        "The two-column archive opens at the row for Chapters 3 and 4, below Chapters 1 and 2.");
                    RecordWindow("two-column entry after 100 clears", Cover(3));
                    Capture("Journey_TwoColumns_Chapter3_720x1600.png");
                    page.home.SetUIScale(0);
                    EnterJourney(JourneySession.LastLevel(100));
                    Move(8);
                    return;
                }
                if (phase == 8)
                {
                    var cover = Cover(100);
                    var button = OpenButton(100);
                    if (!CenterVisible(cover) || !ExactIllustration(cover.texture, 100) || !button || !button.IsInteractable()) return;
                    CheckEntry(100, lastRow: true);
                    button.onClick.Invoke();
                    Check(page.Reading && page.ReviewState.readingChapter == 100, "Chapter 100 opens from its completed fixture card.");
                    Move(9);
                    return;
                }
                if (phase == 9)
                {
                    if (!ExactIllustration(Field<RawImage>("storyImage").texture, 100)) return;
                    CheckRenderedReader(100, false);
                    page.Request("next");
                    CheckRenderedReader(100, true);
                    GameLocale.Select(0);
                    Move(10);
                    return;
                }
                if (phase == 10)
                {
                    if (Field<int>("localeRevision") != GameLocale.Revision) return;
                    Check(page.Reading && page.ReviewState.readingChapter == 100 && page.ReviewState.beat == 1,
                        "Changing language inside the reader preserves the chapter and ending page.");
                    CheckRenderedReader(100, true);
                    page.Request("previous");
                    CheckRenderedReader(100, false);
                    Move(11);
                    BeginReaderVerification(VerifyReplacementArtwork());
                    return;
                }
                if (phase == 11)
                {
                    Move(12);
                    BeginReaderVerification(VerifyDeferredIllustrationRetirement());
                    return;
                }
                if (phase == 12)
                {
                    Check(!page.IsVisible && page.home.PresentationInteractable && page.home.State.currentLevel == homeLevel,
                        "Closing Journey restores Home input and leaves Home progression unchanged.");
                    Move(13);
                    return;
                }
                if (!HiddenIllustrationsReleased()) return;
                Check(Field<IDictionary>("loadedChapterArt").Count == 0, "Closing Journey releases its on-demand illustration cache after navigation.");
                Finish(null);
            }
            catch (Exception error) { Finish(error.ToString()); }
        }

        static void Finish(string error)
        {
            if (finished) return;
            finished = true;
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            SessionState.EraseBool(Key);
            GameLocale.Select(SessionState.GetInt(Key + ".locale", 4));
            SessionState.EraseInt(Key + ".locale");
            try { RestoreGameView(); }
            catch (Exception cleanupError) { error = error == null ? cleanupError.ToString() : error + "\n" + cleanupError; }
            report ??= new Report { unity = Application.unityVersion };
            report.status = error == null ? "PASS_NATIVE_JOURNEY_GALLERY" : "FAIL_NATIVE_JOURNEY_GALLERY";
            report.error = error;
            Directory.CreateDirectory(Output);
            File.WriteAllText(Path.Combine(Output, "JourneyGallery.json"), JsonUtility.ToJson(report, true));
            EditorApplication.Exit(error == null ? 0 : 1);
        }
    }
}
#endif
