#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.EndLevel;
using HeartOfTheRain.App.Settings;
using HeartOfTheRain.App.FirstStart;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M47;

namespace HeartOfTheRain.Verification
{
    [InitializeOnLoad]
    public static class NativePlaySmoke
    {
        const string Key = "HOTR.Verification.PlaySmoke";
        [Serializable] sealed class Result
        {
            public string status = "RUNNING", utc, unity;
            public string scope = "Native Editor lifecycle and programmatic app actions, including forced terminal statuses (failed reshuffle, resolution guard) and the launch-window pause guard on a transient in-memory profile. Default79 startup observes an actual own-camera witness or supplies an offscreen render in batchmode; this may show the active head or a held post-swap pose, while Lifecycle79 separately verifies the first head. Not physical touch, full win flow, onboarding completion, device performance or visual approval.";
            public string bootStage;
            public int bootLevel, width, height;
            public string startupMode;public bool startupWitnessed,startupExplicitOffscreenWitness;
            public int startupHeadSubmittedFrame,startupCameraWitnessFrame,startupJobStartedFrame;
            public GameplayScreen.StartupTrace79 startupTrace;
            public List<string> checks = new List<string>(), errors = new List<string>();
        }
        static Result report;
        static HomeLevelFlow flow;
        static HomePage home;
        static GameplayScreen screen;
        static Sprite selectedPortrait;
        static Transform preparedExitPanel;
        static int phase, moves, lives, reviewCompleted, reviewCurrentLevel;
        static bool expectFault, faultLogged;
        static uint firstSeed;
        static double phaseAt;
        static string Output => Path.GetFullPath(
            Environment.GetEnvironmentVariable("HOTR_PLAY_SMOKE_OUTPUT") ?? "../Verification/Evidence/Native");
        static NativePlaySmoke()
        {
            if (SessionState.GetBool(Key, false))
                Attach();
        }
        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Use the batch runner to isolate this smoke test.");
            SessionState.SetBool(Key, true);
            SessionState.SetFloat(Key + ".started", (float)EditorApplication.timeSinceStartup);
            EditorSceneManager.OpenScene("Assets/HeartOfTheRain/App/FirstStart/Scenes/M65_First_Start.unity");
            // Use the delivered review memory store, preserving the user's real
            // tutorial preference keys while exercising the same page lifecycle.
            var firstStart = UnityEngine.Object.FindFirstObjectByType<FirstStartPage>();
            if (firstStart) firstStart.reviewAlways = true;
            EditorApplication.isPlaying = true;
        }
        public static void RunPortrait()
        {
            SetPortraitView(true);
            Run();
        }
        public static void RunCompactPortrait()
        {
            SetPortraitView(true, 320, 568);
            Run();
        }
        static void SetPortraitView(bool enable, int width = 720, int height = 1600)
        {
            int index = SessionState.GetInt(Key + ".portrait", -1);
            if (!enable && index < 0) return;
            var assembly = typeof(Editor).Assembly;
            var view = EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));
            var selected = view.GetType().GetProperty("selectedSizeIndex", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            var sizes = assembly.GetType("UnityEditor.GameViewSizes");
            var instance = typeof(ScriptableSingleton<>).MakeGenericType(sizes).GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            string platform = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android ? "Android" : "Standalone";
            var group = sizes.GetMethod("GetGroup").Invoke(instance, new[] { Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeGroupType"), platform) });
            if (enable)
            {
                index = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
                var sizeType = Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
                var size = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"),
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null,
                    new object[] { sizeType, width, height, "HOTR pre-level" }, null);
                SessionState.SetInt(Key + ".previousSize", (int)selected.GetValue(view));
                SessionState.SetInt(Key + ".portrait", index);
                group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
                selected.SetValue(view, index);
            }
            else
            {
                selected.SetValue(view, SessionState.GetInt(Key + ".previousSize", 0));
                group.GetType().GetMethod("RemoveCustomSize").Invoke(group, new object[] { index });
                SessionState.EraseInt(Key + ".portrait");
                SessionState.EraseInt(Key + ".previousSize");
            }
            view.Repaint();
        }
        static void Attach()
        {
            report = new Result { utc = DateTime.UtcNow.ToString("o"), unity = Application.unityVersion };
            phaseAt = EditorApplication.timeSinceStartup;
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Tick;
        }
        static void OnLog(string message, string stack, LogType type)
        {
            // The resolution-guard / engine-fault diagnostics are the expected output of the fault phases.
            if (type == LogType.Error && expectFault && (message.StartsWith("Resolution guard reached", StringComparison.Ordinal) || message.StartsWith("Engine fault (", StringComparison.Ordinal))) { faultLogged = true; return; }
            if (type == LogType.Exception && expectFault && message.Contains("Verification engine fault")) return;
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                report.errors.Add(message + "\n" + stack);
        }
        static PlayerProfileHost Profile => home.GetComponent<PlayerProfileHost>();
        static AttemptRecord LastAttempt => Profile.Service.Read().attempts.Last();
        static void InvokePause(GameplayScreen target, bool suspended)
        {
            typeof(GameplayScreen).GetMethod("OnApplicationPause", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, new object[] { suspended });
        }
        static T ScreenField<T>(string name)=>(T)typeof(GameplayScreen).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(screen);
        static void WitnessStartup()
        {
            if(!screen||report.startupWitnessed)return;var trace=screen.VerificationStartup;
            if(trace.jobStartedFrame>0||trace.cameraWitnessFrame>0){RecordStartupWitness(false);return;}
            if(!screen.VerificationStartupPending)return;
            if(typeof(GameplayScreen).GetField("current",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(screen)==null&&!trace.held)return;
            typeof(GameplayScreen).GetMethod("Render",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(screen,null);
            if(ScreenField<int>("startupSubmitted79")!=Time.frameCount)throw new InvalidOperationException("Connected startup has no submitted pose in the witness frame.");
            var camera=ScreenField<Camera>("view");var previous=camera.targetTexture;var active=RenderTexture.active;var target=new RenderTexture(720,1280,24);
            try{camera.targetTexture=target;camera.Render();}
            finally{camera.targetTexture=previous;RenderTexture.active=active;UnityEngine.Object.Destroy(target);}
            trace=screen.VerificationStartup;if(trace.cameraWitnessFrame!=Time.frameCount||trace.jobStartedFrame!=Time.frameCount)throw new InvalidOperationException("Connected offscreen own-camera render did not witness/start startup in its actual frame.");
            RecordStartupWitness(true);
        }
        static void RecordStartupWitness(bool offscreen)
        {
            var trace=screen.VerificationStartup;report.startupHeadSubmittedFrame=trace.headSubmittedFrame;report.startupCameraWitnessFrame=trace.cameraWitnessFrame;report.startupJobStartedFrame=trace.jobStartedFrame;
            report.startupWitnessed=trace.cameraWitnessFrame>0&&trace.cameraWitnessFrame==trace.jobStartedFrame;report.startupExplicitOffscreenWitness=offscreen;
            report.startupMode=offscreen?"default79-leading-swap-offscreen-own-camera":"default79-leading-swap-automatic-own-camera";
            if(!report.startupWitnessed||trace.headSubmittedTicks<=0||trace.headSubmittedTicks>trace.cameraWitnessTicks||trace.cameraWitnessTicks>trace.jobStartedTicks)throw new InvalidOperationException("Connected startup camera/submitted-pose chronology differs.");
            report.checks.Add("Actual own-camera onPostRender witnessed a submitted board pose before default managed startup work; no Editor tick is substituted for that witness.");
        }
        static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + ".started", 0) > 180)
                    throw new TimeoutException("Play smoke exceeded 180 seconds at phase " + phase);
                if (!EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
                if (report.errors.Count > 0) throw new InvalidOperationException("Runtime error captured.");
                // Batchmode does not promise an automatically rendered GameView.
                // Observe/supply the own-camera witness before the phase delay
                // or Busy wait, including a head already held at its endpoint.
                if(phase==3)WitnessStartup();
                if (EditorApplication.timeSinceStartup - phaseAt < 1) return;
                switch (phase)
                {
                    case 0:
                        home = UnityEngine.Object.FindFirstObjectByType<HomePage>();
                        flow = UnityEngine.Object.FindFirstObjectByType<HomeLevelFlow>();
                        var boot = UnityEngine.Object.FindFirstObjectByType<FirstStartPage>();
                        if (!home || !flow || (boot && !boot.Initialized)) return;
                        report.bootLevel = home.State.currentLevel;
                        report.bootStage = boot ? boot.Stage.ToString() : "NO_FIRST_START_PAGE";
                        report.width = Screen.width; report.height = Screen.height;
                        report.checks.Add("Boot scene created Home and HomeLevelFlow; initial level/stage recorded without changing saved preferences.");
                        if (boot && boot.IsVisible)
                        {
                            boot.Request("skip"); boot.Request("skip");
                            if (boot.IsVisible) throw new InvalidOperationException("Review-memory tutorial skip did not return Home.");
                            report.checks.Add("Review-memory first-start story/practice skip returned Home without writing tutorial preferences.");
                        }
                        // Deliberate in-memory fixture for connected gameplay; this is not
                        // a persisted new-player profile or a first-start completion test.
                        home.State.currentLevel = 1; home.State.completedLevelsInChapter = 0; home.State.cupVisible = true;
                        home.ApplyState(home.State);
                        // Checkpoint 60: a status badge is patched in place, not by rebuilding Home.
                        // A short view (batchmode is 640x480) folds the events into the drawer, where the same label is patched.
                        string badgeId = "cup-status"; var badge = FindNode(home.transform, badgeId);
                        if (!badge) { home.ShowEvents(true); badgeId = "drawer-cup-status"; badge = FindNode(home.transform, badgeId); }
                        if (!badge) throw new InvalidOperationException("Home has no cup-status label to patch.");
                        int nodesBefore = home.GetComponentsInChildren<RectTransform>(true).Length;
                        if (!home.UpdateLabel(badgeId, "1:02:03")) throw new InvalidOperationException("UpdateLabel found no cup-status label.");
                        if (!badge || badge.GetComponent<UnityEngine.UI.Text>().text != "1:02:03" || home.GetComponentsInChildren<RectTransform>(true).Length != nodesBefore) throw new InvalidOperationException("Patching the cup badge rebuilt Home or missed the label.");
                        report.checks.Add("A live event badge updates its label in place; Home keeps its nodes (no rebuild under a tap or scroll).");
                        if (home.EventsOpen) home.ShowEvents(false);
                        var beforeRefresh = Profile.Service.Read();
                        reviewCompleted = beforeRefresh.completed; reviewCurrentLevel = beforeRefresh.currentLevel;
                        Profile.Service.Change(p => { p.completed = 1; p.currentLevel = 2; return true; });
                        if (home.State.currentLevel != 1) throw new InvalidOperationException("The stale Home level fixture was not established.");
                        home.PreLevelRequested.Invoke(home.State.currentLevel);
                        var routedPreview = home.GetComponent<PreLevelModal>();
                        var nextLevel = JsonUtility.FromJson<HeartOfTheRain.M46.LevelData>(flow.assets.gameplay.boards.levels[1].text);
                        if (!routedPreview.IsVisible || flow.Preview.level != 2 ||
                            !flow.Preview.goals.Select(g => (g.family, g.count)).SequenceEqual(nextLevel.goals.Select(g => (g.family, g.count))))
                            throw new InvalidOperationException("Home opened the stale level or used its objectives after refreshing progression.");
                        Next(13); break;
                    case 13:
                        var replayPreview = home.GetComponent<PreLevelModal>();
                        var headerClose = VerifyPreLevelClose(replayPreview);
                        var closePointer = new PointerEventData(EventSystem.current)
                        {
                            button = PointerEventData.InputButton.Left,
                            position = ButtonCenter(headerClose)
                        };
                        var closeHits = new List<RaycastResult>();
                        EventSystem.current.RaycastAll(closePointer, closeHits);
                        if (closeHits.Count == 0 || closeHits[0].gameObject != headerClose.gameObject)
                            throw new InvalidOperationException("The preview X is not the top hit at its visible center.");
                        ExecuteEvents.Execute(headerClose.gameObject, closePointer, ExecuteEvents.pointerClickHandler);
                        if (replayPreview.IsVisible) throw new InvalidOperationException("The preview X did not dismiss the modal.");
                        report.checks.Add("A raycast to the enlarged preview X closes the live level preview.");
                        VerifyPreLevelFeedback(replayPreview);
                        flow.Open(27);
                        var grassIndex = Array.FindIndex(flow.Preview.goals, goal => goal.family == "violet");
                        var grassIcon = replayPreview.GetComponentsInChildren<Image>()
                            .SingleOrDefault(image => image.name == "target-" + grassIndex);
                        var grassTexture = Resources.Load<Texture2D>("HOTR_Grass413/Icon");
                        if (!replayPreview.IsVisible || flow.Preview.level != 27 || grassIndex < 0 ||
                            !grassIcon || !grassIcon.sprite || grassIcon.sprite.texture != grassTexture)
                            throw new InvalidOperationException("The live Level 27 start panel did not show the board's grass artwork.");
                        VerifyPreLevelPresentation(replayPreview, flow.Preview);
                        report.checks.Add("The actual Level 27 Start Level modal uses the authored green grass goal artwork.");
                        replayPreview.Requested("close");
                        flow.Open(1);
                        if (!replayPreview.IsVisible || flow.Preview.level != 1)
                            throw new InvalidOperationException("Refreshing progression changed an explicitly selected replay.");
                        Next(14); break;
                    case 14:
                        home.GetComponent<PreLevelModal>().Requested("close");
                        Profile.Service.Change(p => { p.completed = reviewCompleted; p.currentLevel = reviewCurrentLevel; return true; });
                        if (!Profile.Refresh()) throw new InvalidOperationException("Could not restore the review profile.");
                        report.checks.Add("A stale Home tap opens the refreshed level with its objectives, and explicit replays keep the requested level.");
                        var profilePage=home.GetComponent<ProfilePage>();
                        profilePage.Show();
                        var choice=FindNode(profilePage.transform,"Choice Fevronia");
                        if(!choice)throw new InvalidOperationException("The live profile picker does not show Fevronia.");
                        choice.GetComponent<Button>().onClick.Invoke();
                        selectedPortrait=Resources.Load<ProfileAssets>(ProfileAssets.ResourcePath).Find("Avatar_Fevronia");
                        profilePage.Hide();
                        if(!selectedPortrait||home.PlayerAvatar!=selectedPortrait)
                            throw new InvalidOperationException("The selected Murom portrait was not applied on Home.");
                        report.checks.Add("Selecting Fevronia in the actual avatar picker applies her portrait to Home.");
                        flow.Open(1);
                        Next(1); break;
                    case 1:
                        var modal = home.GetComponent<PreLevelModal>();
                        if (!modal || !modal.IsVisible) return;
                        var previewCanvas = modal.transform.Find("Pre-level Canvas");
                        if (previewCanvas.GetComponent<CanvasGroup>().alpha < .999f) return;
                        VerifyPreLevelPresentation(modal, flow.Preview);
                        Directory.CreateDirectory(Output);
                        CaptureFrame(Path.Combine(Output, "Connected_PreLevel.png"), saveBoardOnly: false);
                        int[] stock = flow.StartingStockSnapshot();
                        modal.Requested("play");
                        report.checks.Add("Pre-level opened and programmatic Play requested with no starting items selected; stock " + string.Join(",", stock));
                        Next(); break;
                    case 2:
                        screen = UnityEngine.Object.FindFirstObjectByType<GameplayScreen>();
                        if (!screen || !screen.InitializationComplete || !screen.Ready || screen.ReviewInputBlocked || screen.Busy) return;
                        if(FindNode(screen.transform,"Player avatar").GetComponent<Image>().sprite!=selectedPortrait)
                            throw new InvalidOperationException("The board did not use the selected player portrait.");
                        report.checks.Add("The live gameplay header renders the same selected portrait as Home.");
                        if (!screen.HasStartedWithPowers || !string.IsNullOrEmpty(screen.StartingPowerError))
                            throw new InvalidOperationException("Connected launch/grant did not complete.");
                        screen.Model.Validate(); moves = screen.Model.Moves;
                        if (screen.CurrentLevel != LastAttempt.level || !VersionedLevel117.MatchesNumber(screen.Model.Level, LastAttempt.level))
                            throw new InvalidOperationException("The live board does not match the reserved level.");
                        firstSeed = screen.CurrentSeed;
                        if (firstSeed != ProfileService.AttemptSeed(LastAttempt.id) || firstSeed != (uint)LastAttempt.seed) throw new InvalidOperationException("Connected launch did not use the attempt's recorded seed.");
                        if (!screen.ReviewNaturalMove()) throw new InvalidOperationException($"Programmatic legal action was rejected. CanAct={screen.CanAct}, paused={screen.Paused}, status={screen.Model.Status}.");
                        report.startupMode="default79-leading-swap-awaiting-own-camera";
                        if(!screen.VerificationStartup.eligible)throw new InvalidOperationException("Connected smoke did not exercise the default leading-swap startup path.");
                        report.checks.Add("Connected launch completed with the attempt's recorded refill seed; real GameplayScreen accepted a natural model move.");
                        Next(); break;
                    case 3:
                        if (screen.Busy) return;
                        report.startupTrace=screen.VerificationStartup;
                        if(!report.startupWitnessed||screen.VerificationStartupPending||report.startupTrace.tailInstalledFrame<=0)throw new InvalidOperationException("Connected startup completed without its own-camera witness and installed tail.");
                        screen.Model.Validate();
                        if (screen.Model.Moves != moves - 1) throw new InvalidOperationException("Move charge differs after playback.");
                        report.checks.Add("Gameplay presentation settled with one move spent and valid occupancy/goals.");
                        foreach (var renderer in screen.GetComponentsInChildren<SpriteRenderer>().Where(r=>r.enabled && r.name=="Sampled sprite" && r.sprite))
                        {
                            var block = new MaterialPropertyBlock();
                            renderer.GetPropertyBlock(block);
                            if (block.GetFloat("_Glow")>0 && block.GetTexture("_MainTex") != renderer.sprite.texture)
                                throw new InvalidOperationException("Sprite texture missing from glow property block: " + renderer.sprite.name);
                        }
                        report.checks.Add("Glowing sprites retain their source texture; ordinary sprites use native automatic binding (also covered by the native render probe).");
                        Directory.CreateDirectory(Output);
                        CaptureFrame(Path.Combine(Output, "Connected_Gameplay.png"));
                        report.checks.Add("Saved a native camera-rendered gameplay/HUD frame; overlay canvases temporarily use that camera for capture. This is not a phone or approved portrait screenshot.");
                        var settings = screen.GetComponent<GameplaySettingsController>();
                        if (!settings) throw new InvalidOperationException("Connected settings controller missing.");
                        lives = home.State.lives;
                        screen.GetComponentsInChildren<Button>().Single(button => button.name == "Settings").onClick.Invoke();
                        Next(15); break;
                    case 15:
                        var settingsModal = screen.GetComponent<GameplaySettingsModal>();
                        if (!settingsModal || !settingsModal.IsVisible || !screen.Paused)
                            throw new InvalidOperationException("Gameplay Settings did not open and pause the board.");
                        var preparedExit = screen.GetComponent<EndLevelModal>();
                        var hiddenConfirmation = screen.transform.Find("End Level Canvas");
                        preparedExitPanel = hiddenConfirmation ? hiddenConfirmation.Find("Safe area/Modal content/panel") : null;
                        if (!preparedExit || preparedExit.IsVisible || !preparedExitPanel)
                            throw new InvalidOperationException("Quick Settings did not prepare a hidden End Level hierarchy.");
                        var settingsCanvas = settingsModal.transform.Find("Gameplay Settings Canvas");
                        var exitButton = VerifyQuickSettings(settingsModal, settingsCanvas);
                        CaptureFrame(Path.Combine(Output, "Gameplay_Quick_Settings.png"));
                        exitButton.onClick.Invoke();
                        if (settingsModal.IsVisible || !preparedExit.IsVisible || FindNode(hiddenConfirmation,"panel") != preparedExitPanel ||
                            hiddenConfirmation.GetComponent<CanvasGroup>().alpha < .7f)
                            throw new InvalidOperationException("The Settings Exit button did not immediately present the prepared confirmation.");
                        report.checks.Add("The gear opens a black overlay and three stacked quick controls. Music and sound toggle independently and save their preferences. The gear closes the overlay and Exit opens End Level.");
                        report.checks.Add("The actual Settings Exit tap immediately reveals its prepared panel without rebuilding it, and the hidden panel does not replace Settings.");
                        Next(4); break;
                    case 4:
                        var exit = screen.GetComponent<EndLevelModal>();
                        if (!exit || !exit.IsVisible) return;
                        var confirmationCanvas = exit.transform.Find("End Level Canvas");
                        if(FindNode(confirmationCanvas,"Player avatar").GetComponent<Image>().sprite!=selectedPortrait)
                            throw new InvalidOperationException("The End Level confirmation did not use the selected player portrait.");
                        report.checks.Add("The End Level confirmation renders the same selected portrait as gameplay.");
                        var confirmationButtons = confirmationCanvas.GetComponentsInChildren<Button>();
                        var confirmArt = FindNode(confirmationCanvas, "exit-art").GetComponent<Image>();
                        if (confirmationButtons.Length != 2 || confirmArt.sprite != exit.assets.Find("R4_Start") ||
                            confirmArt.material != exit.assets.approvedSettings.exitButtonMaterial)
                            throw new InvalidOperationException("End Level must show the red Exit Level action and the close button.");
                        CaptureFrame(Path.Combine(Output, "Gameplay_End_Level_Exit.png"));
                        confirmationButtons.Single(b => b.name == "close").onClick.Invoke();
                        if (home.State.lives != lives || screen.Paused) throw new InvalidOperationException("Cancel exit changed lives or left gameplay paused.");
                        report.checks.Add("The End Level confirmation shows the red Exit Level action. Its close button preserved lives and resumed gameplay.");
                        VerifyExitWithdrawal(exit, confirmationCanvas);
                        Next(); break;
                    case 5:
                        screen.transform.Find("End Level Canvas").GetComponentsInChildren<Button>().Single(b => b.name == "exit").onClick.Invoke();
                        Next(); break;
                    case 6:
                        if (!flow.RetryVisible) return;
                        VerifyPreLevelClose(home.GetComponent<PreLevelModal>());
                        if (home.State.lives != Math.Max(0, lives - 1)) throw new InvalidOperationException("Confirmed exit life charge differs.");
                        if (LastAttempt.state != "Lost") throw new InvalidOperationException("Confirmed exit did not settle the attempt as Lost: " + LastAttempt.state);
                        report.checks.Add("Confirmed exit charged one life, settled the attempt as Lost and opened the HomeLevelFlow retry pre-level.");
                        if (!Profile.IsTransient) throw new InvalidOperationException("Terminal-status phases require the transient review profile.");
                        home.GetComponent<PreLevelModal>().Requested("play");
                        Next(); break;
                    case 7:
                        screen = UnityEngine.Object.FindFirstObjectByType<GameplayScreen>();
                        if (!screen || !screen.InitializationComplete || !screen.Ready || screen.ReviewInputBlocked) return;
                        var hud = screen.GetComponent<GameplayHUD>();
                        var controller = screen.GetComponent<GameplaySettingsController>();
                        if (!controller) throw new InvalidOperationException("Connected settings controller missing on retry launch.");
                        if (screen.CurrentSeed != ProfileService.AttemptSeed(LastAttempt.id) || screen.CurrentSeed == firstSeed) throw new InvalidOperationException("Retry attempt did not get its own refill seed.");
                        report.checks.Add("The retry attempt plays with its own recorded refill seed, different from the first attempt's.");
                        // Launch-window guard: while the flow blocks input, backgrounding opens nothing.
                        screen.ReviewInputBlocked = true; InvokePause(screen, true);
                        if (hud.IsBlocking || screen.Paused || controller.IsVisible) throw new InvalidOperationException("Backgrounding while input was blocked opened a pause dialog.");
                        screen.ReviewInputBlocked = false;
                        report.checks.Add("Backgrounding while the flow blocks input opens no pause or restart dialog (launch-window guard).");
                        InvokePause(screen, true);
                        if (!controller.IsSettingsVisible) throw new InvalidOperationException("Backgrounding during play did not open the connected settings modal.");
                        var retryModal = screen.GetComponent<GameplaySettingsModal>();
                        var retryControls = screen.transform.Find("Gameplay Settings Canvas").GetComponentsInChildren<Button>();
                        if (retryControls.Length != 4 || retryControls.Any(control => control.image.sprite != retryModal.gear.image.sprite))
                            throw new InvalidOperationException("The retry board must use the shared settings frame when opened by a pause.");
                        hud.Close(true);
                        if (controller.IsVisible || screen.Paused) throw new InvalidOperationException("Closing the settings modal did not resume gameplay.");
                        report.checks.Add("Backgrounding during play routes to the connected settings modal, never the legacy restart dialog; closing it resumes.");
                        lives = home.State.lives; screen.Model.VerificationForceStatus("No legal moves");
                        Next(); break;
                    case 8:
                        var lossHud = screen ? screen.GetComponent<GameplayHUD>() : null;
                        if (lossHud && lossHud.LossPending)
                        {
                            if (lossHud.LossTitle != "No moves left") throw new InvalidOperationException("Failed reshuffle showed the wrong loss title: " + lossHud.LossTitle);
                            if (home.State.lives != lives || LastAttempt.state != "Started") throw new InvalidOperationException("Life charged before the loss dialog was acknowledged.");
                            report.checks.Add("A failed reshuffle shows the approved loss dialog titled 'No moves left' with the life still intact until acknowledged.");
                            lossHud.AcknowledgeLoss();
                            return;
                        }
                        if (!flow.RetryVisible) return;
                        if (UnityEngine.Object.FindFirstObjectByType<GameplayScreen>()) throw new InvalidOperationException("Failed-reshuffle end state left a GameplayScreen alive.");
                        if (home.State.lives != Math.Max(0, lives - 1)) throw new InvalidOperationException("No legal moves did not charge exactly one life.");
                        if (LastAttempt.state != "Lost") throw new InvalidOperationException("No legal moves did not settle the attempt as Lost: " + LastAttempt.state);
                        report.checks.Add("A failed reshuffle (No legal moves) settles through HomeLevelFlow: one life, attempt Lost, board destroyed, retry pre-level open, no legacy dialog.");
                        home.GetComponent<PreLevelModal>().Requested("play");
                        Next(); break;
                    case 9:
                        screen = UnityEngine.Object.FindFirstObjectByType<GameplayScreen>();
                        if (!screen || !screen.InitializationComplete || !screen.Ready || screen.ReviewInputBlocked) return;
                        lives = home.State.lives; expectFault = true; faultLogged = false;
                        screen.Model.VerificationForceStatus("Resolution limit");
                        Next(); break;
                    case 10:
                        if (!flow.RetryVisible) return;
                        expectFault = false;
                        if (UnityEngine.Object.FindFirstObjectByType<GameplayScreen>()) throw new InvalidOperationException("Resolution-guard end state left a GameplayScreen alive.");
                        if (home.State.lives != lives) throw new InvalidOperationException("Resolution guard charged a life.");
                        if (LastAttempt.state != "Released") throw new InvalidOperationException("Resolution guard did not release the attempt: " + LastAttempt.state);
                        if (!faultLogged) throw new InvalidOperationException("Resolution guard did not log its diagnostic.");
                        if (!Profile.Service.Read().starting.SequenceEqual(new[] { 5, 5, 3, 2 })) throw new InvalidOperationException("Released attempt left starting stock inconsistent: " + string.Join(",", Profile.Service.Read().starting));
                        report.checks.Add("The resolution guard (Resolution limit) is diagnosed, releases the attempt as Released without a life charge, keeps starting stock whole and reopens the pre-level.");
                        home.GetComponent<PreLevelModal>().Requested("play");
                        Next(); break;
                    case 11:
                        screen = UnityEngine.Object.FindFirstObjectByType<GameplayScreen>();
                        if (!screen || !screen.InitializationComplete || !screen.Ready || screen.ReviewInputBlocked || screen.Busy) return;
                        lives = home.State.lives; expectFault = true; faultLogged = false;
                        // Checkpoint 60: a player command that throws is an engine fault, not a lost input.
                        screen.VerificationFaultOnNextInput = true;
                        var swap = screen.Model.LegalSwaps()[0];
                        typeof(GameplayScreen).GetMethod("PlayerSwap", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(screen, new object[] { swap[0].x, swap[0].y, swap[1].x, swap[1].y });
                        if (screen.Model.Status != "Engine fault") throw new InvalidOperationException("The throwing command did not end the board as an engine fault: " + screen.Model.Status);
                        Next(); break;
                    case 12:
                        if (!flow.RetryVisible) return;
                        expectFault = false;
                        if (UnityEngine.Object.FindFirstObjectByType<GameplayScreen>()) throw new InvalidOperationException("Engine-fault end state left a GameplayScreen alive.");
                        if (home.State.lives != lives) throw new InvalidOperationException("Engine fault charged a life.");
                        if (LastAttempt.state != "Released") throw new InvalidOperationException("Engine fault did not release the attempt: " + LastAttempt.state);
                        if (!faultLogged) throw new InvalidOperationException("Engine fault did not log its diagnostic.");
                        if (!Profile.Service.Read().starting.SequenceEqual(new[] { 5, 5, 3, 2 })) throw new InvalidOperationException("Released attempt left starting stock inconsistent: " + string.Join(",", Profile.Service.Read().starting));
                        report.checks.Add("A player command that throws (injected) is diagnosed as an engine fault: logged with seed and turn, attempt Released without a life charge, starting stock whole, pre-level reopened.");
                        Finish(); break;
                }
            }
            catch (Exception ex) { report.errors.Add(ex.ToString()); Finish(); }
        }
        static void Next(int? index=null) { phase = index ?? phase + 1; phaseAt = EditorApplication.timeSinceStartup; }
        static void VerifyExitWithdrawal(EndLevelModal exit, Transform confirmation)
        {
            var controller = screen.GetComponent<GameplaySettingsController>();
            controller.ShowEndLevel();
            if (!exit.IsVisible || FindNode(confirmation,"panel") != preparedExitPanel)
                throw new InvalidOperationException("Reopening End Level rebuilt the unchanged confirmation.");

            var callback = typeof(GameplaySettingsController).GetField("exitConfirmed", BindingFlags.Instance | BindingFlags.NonPublic);
            var connected = (Action<EndLevelDecision>)callback.GetValue(controller);
            int confirmations = 0;
            callback.SetValue(controller,(Action<EndLevelDecision>)(_ => confirmations++));
            try
            {
                var button = confirmation.GetComponentsInChildren<Button>().Single(control => control.name == "exit");
                button.onClick.Invoke();
                if (!exit.IsVisible || !screen.Paused || !screen.ReviewInputBlocked ||
                    !confirmation.GetComponent<CanvasGroup>().blocksRaycasts ||
                    confirmation.GetComponentsInChildren<Button>().Any(control => control.IsInteractable()))
                    throw new InvalidOperationException("The End Level modal must hold and block input during settlement.");
                button.onClick.Invoke();
                exit.Requested("cancel");
                if (!exit.IsVisible || confirmations != 1)
                    throw new InvalidOperationException("Repeated confirmation or cancel changed the pending exit.");
            }
            finally { callback.SetValue(controller,connected); }
            controller.CancelExit();
            screen.SetPause(false);
            if (controller.IsVisible || screen.Paused || screen.ReviewInputBlocked ||
                home.State.lives != lives || LastAttempt.state != "Started")
                throw new InvalidOperationException("Withdrawing a simulated unsubmitted exit must preserve the live attempt.");

            controller.ShowEndLevel();
            if (!exit.IsVisible || !screen.Paused || FindNode(confirmation,"panel") != preparedExitPanel)
                throw new InvalidOperationException("A withdrawn exit must allow a new confirmation using the same view.");
            report.checks.Add("While an exit awaits settlement, the modal remains visible and blocks input. Repeated confirm and cancel are ignored.");
            report.checks.Add("Cancel and a simulated unsubmitted exit withdrawal preserve the active attempt. A later exit opens normally and reuses the unchanged view.");
        }

        // Reflow leaves the previous nodes inactive until Destroy runs at end of frame; only live nodes count.
        static Button VerifyQuickSettings(GameplaySettingsModal modal, Transform canvas)
        {
            var buttons = canvas.GetComponentsInChildren<Button>();
            if (buttons.Length != 4) throw new InvalidOperationException("Expected three controls and the gear.");
            var musicButton = buttons.Single(b => b.name == "music");
            var soundButton = buttons.Single(b => b.name == "sound");
            var exitButton = buttons.Single(b => b.name == "exit");
            var gear = buttons.Single(b => b.name == "resume");
            var hud = modal.GetComponent<GameplayHUD>();
            var hudFace = modal.gear.image;
            if (!hudFace.sprite || hudFace.sprite != hud.assets.Get("Settings_Gear") ||
                hudFace.sprite == modal.assets.Find("ToggleOn") || hudFace.type != Image.Type.Simple ||
                !hudFace.preserveAspect || hudFace.rectTransform.sizeDelta != new Vector2(98, 98) ||
                hudFace.material != hudFace.defaultMaterial)
                throw new InvalidOperationException("The HUD gear must use the painted blue and gold sprite with its full touch area.");
            if (gear.image.sprite != hudFace.sprite || gear.image.material != hudFace.material ||
                gear.image.color != hudFace.color || !gear.image.preserveAspect)
                throw new InvalidOperationException("The overlay gear must match the HUD gear.");
            report.checks.Add("The HUD and overlay gears share the same painted sprite and proportions.");
            var shade = canvas.Find("Settings shade").GetComponent<Image>();
            if (!shade.raycastTarget || shade.color.r != 0 || shade.color.g != 0 || shade.color.b != 0 ||
                shade.color.a < .5f || shade.rectTransform.anchorMin != Vector2.zero || shade.rectTransform.anchorMax != Vector2.one)
                throw new InvalidOperationException("Gameplay Settings requires a full-screen, input-blocking black shade.");
            var face = modal.assets.Find("QuickControl");
            var activePaint = modal.assets.quickControlActive;
            var mutedPaint = modal.assets.quickControlMuted;
            var exitPaint = modal.assets.quickControlExit;
            if (!face || face == hudFace.sprite || buttons.Any(button =>
                button.image.sprite != hudFace.sprite || !button.image.preserveAspect || !button.colors.Equals(modal.gear.colors)) ||
                !activePaint || !mutedPaint || !exitPaint ||
                new[] { activePaint, mutedPaint, exitPaint }.Distinct().Count() != 3 ||
                activePaint.shader != mutedPaint.shader || activePaint.shader != exitPaint.shader || exitButton.image.material != exitPaint ||
                new[] { activePaint, mutedPaint, exitPaint }.Any(material =>
                    material.GetFloat("_UseGearFrame") != 1 || material.GetTexture("_FaceTex") != face.texture))
                throw new InvalidOperationException("The quick controls must share the gear's frame and transition colors while retaining three enamel palettes.");
            Canvas.ForceUpdateCanvases();
            var exitGlyph = exitButton.GetComponentInChildren<GameplayExitGlyph>();
            var exitMesh = exitGlyph ? exitGlyph.canvasRenderer.GetMesh() : null;
            if (!exitMesh || exitMesh.vertexCount <= 4)
                throw new InvalidOperationException("The Exit glyph did not render its arrow and door.");
            var prior = ButtonCenter(gear);
            if (Vector2.Distance(prior, ButtonCenter(modal.gear)) > 1f)
                throw new InvalidOperationException("The overlay gear has moved away from the HUD gear.");
            foreach (var button in new[] { musicButton, soundButton, exitButton })
            {
                var center = ButtonCenter(button);
                if (Mathf.Abs(center.x - prior.x) > 1f || center.y <= prior.y ||
                    Vector2.Distance(button.image.rectTransform.rect.size, gear.image.rectTransform.rect.size) > 1f)
                    throw new InvalidOperationException("The quick controls must match the gear's size and stack upward from it.");
                prior = center;
            }
            report.checks.Add("Settings, Music, Sound and Exit use the same gold frame, button size and interaction colors.");

            var game = modal.GetComponent<GameplayScreen>();
            var audio = modal.GetComponents<AudioSource>().Single(source => source.clip == modal.assets.reviewMusic);
            var feedback = modal.GetComponent<GameplayFeedback>();
            int movesBefore = game.Model.Moves;
            const string musicKey = "HeartOfTheRain.Settings.v1.music";
            const string soundKey = "HeartOfTheRain.Settings.v1.sound";
            int originalMusic = PlayerPrefs.GetInt(musicKey, -1);
            int originalSound = PlayerPrefs.GetInt(soundKey, -1);
            bool muted = audio.mute, soundEnabled = feedback.soundEnabled;
            try
            {
                if (musicButton.image.material != (muted ? mutedPaint : activePaint) ||
                    soundButton.image.material != (soundEnabled ? activePaint : mutedPaint) ||
                    musicButton.transform.Find("Music off").gameObject.activeSelf != muted ||
                    soundButton.transform.Find("Sound off").gameObject.activeSelf == soundEnabled)
                    throw new InvalidOperationException("The quick controls must open with the indicators for the saved audio states.");
                musicButton.onClick.Invoke();
                if (audio.mute == muted || feedback.soundEnabled != soundEnabled ||
                    PlayerPrefs.GetInt(musicKey, -1) != (audio.mute ? 0 : 1) ||
                    musicButton.image.material != (audio.mute ? mutedPaint : activePaint) ||
                    musicButton.transform.Find("Music off").gameObject.activeSelf != audio.mute)
                    throw new InvalidOperationException("The music button did not update music, its icon and its saved preference independently.");
                musicButton.onClick.Invoke();
                soundButton.onClick.Invoke();
                if (audio.mute != muted || feedback.soundEnabled == soundEnabled ||
                    PlayerPrefs.GetInt(soundKey, -1) != (feedback.soundEnabled ? 1 : 0) ||
                    soundButton.image.material != (feedback.soundEnabled ? activePaint : mutedPaint) ||
                    soundButton.transform.Find("Sound off").gameObject.activeSelf == feedback.soundEnabled)
                    throw new InvalidOperationException("The sound button did not update SFX, its icon and its saved preference independently.");
                soundButton.onClick.Invoke();
                if (!audio.mute) musicButton.onClick.Invoke();
                if (feedback.soundEnabled) soundButton.onClick.Invoke();
                CaptureFrame(Path.Combine(Output, "Gameplay_Quick_Settings_Muted.png"));
                VerifyQuickSettingsPress(modal, musicButton, "Music icon", "Music off");
                VerifyQuickSettingsPress(modal, soundButton, "Sound icon", "Sound off");
                VerifyQuickSettingsPress(modal, exitButton, "Exit icon");
                report.checks.Add("Pressing the quick controls shades their emblems and mute indicators with the button face.");
                if (audio.mute != muted) musicButton.onClick.Invoke();
                if (feedback.soundEnabled != soundEnabled) soundButton.onClick.Invoke();
                report.checks.Add("The gold-rimmed quick controls show green for active audio, slate and a slash for muted audio, and garnet for Exit.");
                if (!game.Paused || game.Model.Moves != movesBefore)
                    throw new InvalidOperationException("Toggling audio changed gameplay.");
                gear.onClick.Invoke();
                if (modal.IsVisible || game.Paused)
                    throw new InvalidOperationException("The gear did not dismiss Settings and resume gameplay.");
                modal.gear.onClick.Invoke();
                if (!modal.IsVisible || !game.Paused)
                    throw new InvalidOperationException("The HUD gear did not reopen Settings.");
            }
            finally
            {
                if (originalMusic == -1) PlayerPrefs.DeleteKey(musicKey);
                else PlayerPrefs.SetInt(musicKey, originalMusic);
                if (originalSound == -1) PlayerPrefs.DeleteKey(soundKey);
                else PlayerPrefs.SetInt(soundKey, originalSound);
                PlayerPrefs.Save();
            }
            return exitButton;
        }

        static void VerifyQuickSettingsPress(GameplaySettingsModal modal, Button button, params string[] layers)
        {
            var oldColors = button.colors;
            var colors = oldColors;
            colors.fadeDuration = 0;
            var oldSelection = EventSystem.current.currentSelectedGameObject;
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            var update = typeof(GameplaySettingsModal).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            button.colors = colors;
            try
            {
                ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
                update.Invoke(modal, null);
                var tint = button.image.canvasRenderer.GetColor();
                if (tint != colors.pressedColor || layers.Any(name =>
                    button.transform.Find(name).GetComponent<Image>().canvasRenderer.GetColor() != tint))
                    throw new InvalidOperationException("The entire control must show the same pressed state: " + button.name);
            }
            finally
            {
                ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
                EventSystem.current.SetSelectedGameObject(oldSelection);
                button.colors = oldColors;
                update.Invoke(modal, null);
            }
        }

        static Vector2 ButtonCenter(Button button)
        {
            var rect = (RectTransform)button.transform;
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        }

        static Button VerifyPreLevelClose(PreLevelModal modal)
        {
            Canvas.ForceUpdateCanvases();
            var panel = FindNode(modal.transform, "panel");
            var close = FindNode(panel, "close").GetComponent<Button>();
            var art = FindNode(panel, "close-art").GetComponent<Image>();
            var rect = (RectTransform)close.transform;
            if (art.sprite != modal.assets.Find("Close") || Mathf.Abs(art.rectTransform.rect.width - 41.6f) > .01f ||
                Mathf.Abs(art.rectTransform.rect.height - 41.6f) > .01f || rect.rect.size != new Vector2(44, 44) ||
                Vector3.Distance(rect.TransformPoint(rect.rect.center), art.rectTransform.TransformPoint(art.rectTransform.rect.center)) > .1f)
                throw new InvalidOperationException("The preview X must enlarge by 30 percent around the existing touch center.");
            return close;
        }

        static Transform FindNode(Transform root, string name)
        {
            if (!root.gameObject.activeSelf) return null;
            if (root.name == name) return root;
            foreach (Transform child in root) { var found = FindNode(child, name); if (found) return found; }
            return null;
        }
        static void VerifyPreLevelFeedback(PreLevelModal modal)
        {
            const string soundKey="HeartOfTheRain.Settings.v1.sound";
            bool hadSoundSetting=PlayerPrefs.HasKey(soundKey);
            int soundSetting=PlayerPrefs.GetInt(soundKey,1);
            var soundField=typeof(HomeLevelFlow).GetField("preLevelSound",BindingFlags.Instance|BindingFlags.NonPublic);
            var start=home.GetComponentsInChildren<HomeControlLabel>().Single(control=>control.action=="prelevel");
            var button=start.GetComponent<Button>();
            var stock=Profile.Service.Read().starting;
            var sound=(AudioSource)soundField.GetValue(flow);
            try
            {
                PlayerPrefs.SetInt(soundKey,1);
                if(sound)sound.Stop();
                button.onClick.Invoke();
                sound=(AudioSource)soundField.GetValue(flow);
                if(!modal.IsVisible||!start.gameObject.activeInHierarchy||!sound||!sound.isPlaying)
                    throw new InvalidOperationException("The Home button must open the modal without rebuilding Home and play its cue.");
                report.checks.Add("With the saved profile already displayed, the Home button opens the preview in the same call, retains its Home node, and plays the tap cue.");

                sound.Stop();
                var rocket=modal.GetComponentsInChildren<HomeControlLabel>().Single(control=>control.action=="toggle:0").GetComponent<Button>();
                rocket.onClick.Invoke();
                if(!sound.isPlaying||!flow.Preview.selected[0]||!flow.Preview.stock.SequenceEqual(stock))
                    throw new InvalidOperationException("Selecting an available booster must play its cue without changing stock.");

                sound.Stop();
                PlayerPrefs.SetInt(soundKey,0);
                rocket=modal.GetComponentsInChildren<HomeControlLabel>().Single(control=>control.action=="toggle:0").GetComponent<Button>();
                rocket.onClick.Invoke();
                if(sound.isPlaying||flow.Preview.selected[0]||!Profile.Service.Read().starting.SequenceEqual(stock))
                    throw new InvalidOperationException("Booster deselection must respect Sound Off and preserve saved stock.");
                modal.Requested("close");
                button.onClick.Invoke();
                if(!modal.IsVisible||sound.isPlaying)
                    throw new InvalidOperationException("The Home button must open the preview silently with Sound Off.");
                modal.Requested("close");
                report.checks.Add("The booster cue plays on selection without spending stock. Sound Off keeps booster and Home taps silent.");
            }
            finally
            {
                if(hadSoundSetting)PlayerPrefs.SetInt(soundKey,soundSetting);
                else PlayerPrefs.DeleteKey(soundKey);
            }
        }
        static void VerifyPreLevelPresentation(PreLevelModal modal, PreLevelViewData preview)
        {
            var panel = (RectTransform)FindNode(modal.transform, "panel");
            for (int i = 0; i < preview.goals.Length; i++)
            {
                var slot = (RectTransform)FindNode(panel, "target-slot-" + i);
                var icon = FindNode(slot, "target-" + i).GetComponent<Image>();
                var label = FindNode(slot, "target-count-" + i).GetComponent<Text>();
                var outline = label.GetComponent<Outline>();
                string artworkId = GameplayHUD.GoalSprite(preview.goals[i].family);
                if (icon.sprite != modal.assets.gameplay.Get(artworkId)) artworkId = null;
                Rect artwork = GoalIconLayout106.Artwork(slot.rect.width);
                Rect alpha = GoalIconLayout106.VisibleBounds(artworkId);
                Vector2 visibleSize = Vector2.Scale(icon.rectTransform.rect.size, alpha.size);
                Rect expected = GoalIconLayout106.Counter(slot.rect.width, artwork, visibleSize);
                Bounds count = RectTransformUtility.CalculateRelativeRectTransformBounds(slot, label.rectTransform);
                if (!icon.sprite || !icon.preserveAspect || Mathf.Max(visibleSize.x, visibleSize.y) < 46 ||
                    Mathf.Abs(count.min.x - slot.rect.xMin - expected.xMin) > .1f ||
                    Mathf.Abs(slot.rect.yMax - count.max.y - expected.yMin) > .1f ||
                    Mathf.Abs(count.size.x - expected.width) > .1f || Mathf.Abs(count.size.y - expected.height) > .1f ||
                    label.text != preview.goals[i].count.ToString() || label.alignment != TextAnchor.MiddleRight ||
                    label.color != Color.white || !outline || outline.effectColor != (Color)new Color32(14, 34, 53, 255) ||
                    outline.effectDistance != new Vector2(GoalIconLayout106.CounterOutline, -GoalIconLayout106.CounterOutline))
                    throw new InvalidOperationException("The live Start Level target does not use the gameplay icon and lower-right badge format.");
            }

            foreach (var reward in new[] { ("coin", "coins", "RewardCoin", preview.rewardCoins),
                ("star", "stars", "RewardStar_R2", preview.rewardStars) })
            {
                var icon = FindNode(panel, "reward-" + reward.Item1).GetComponent<Image>();
                var label = FindNode(panel, "reward-" + reward.Item2).GetComponent<Text>();
                if (icon.sprite != modal.assets.Find(reward.Item3) || icon.rectTransform.rect.width < 32 ||
                    icon.rectTransform.rect.height < 32 || label.fontSize < 20 || label.text != reward.Item4.ToString())
                    throw new InvalidOperationException("The live Start Level reward does not preserve its icon and value at the larger size.");
            }
            var boosterLabel = (RectTransform)FindNode(panel, "booster-label");
            var rewards = (RectTransform)FindNode(panel, "reward-label");
            if (panel.rect.width <= 344 &&
                RectTransformUtility.CalculateRelativeRectTransformBounds(panel, boosterLabel).max.y >=
                RectTransformUtility.CalculateRelativeRectTransformBounds(panel, rewards).min.y)
                throw new InvalidOperationException("The Choose Boosters label overlaps the rewards above it.");
            report.checks.Add($"Level {preview.level} renders larger goal and reward icons, gameplay-style objective counters, and clear booster separation.");
        }

        static void CaptureFrame(string path, bool saveBoardOnly = true)
        {
            var camera = UnityEngine.Object.FindObjectsByType<Camera>(UnityEngine.FindObjectsSortMode.InstanceID).First(c => c.enabled && c.orthographic);
            var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(UnityEngine.FindObjectsSortMode.InstanceID).Where(c => c.isActiveAndEnabled && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
            var previousCameras = canvases.Select(c => c.worldCamera).ToArray();
            var distances = canvases.Select(c => c.planeDistance).ToArray();
            var previousTarget = camera.targetTexture;
            int previousMask = camera.cullingMask;
            var previousActive = RenderTexture.active;
            var target = RenderTexture.GetTemporary(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32);
            Texture2D pixels = null;
            try
            {
                camera.targetTexture = target;
                if (!saveBoardOnly) camera.cullingMask = -1;
                if (saveBoardOnly)
                {
                    camera.Render();
                    SavePixels(target,Path.Combine(Path.GetDirectoryName(path),"Connected_BoardOnly.png"));
                }
                foreach (var canvas in canvases)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = 1;
                }
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                pixels = new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);
                pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0,false);
                pixels.Apply(false,false);
                File.WriteAllBytes(path,pixels.EncodeToPNG());
            }
            finally
            {
                for (int i=0;i<canvases.Length;i++)
                {
                    canvases[i].renderMode = RenderMode.ScreenSpaceOverlay;
                    canvases[i].worldCamera = previousCameras[i];
                    canvases[i].planeDistance = distances[i];
                }
                camera.targetTexture = previousTarget;
                camera.cullingMask = previousMask;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(target);
                if (pixels) UnityEngine.Object.Destroy(pixels);
            }
        }
        static void SavePixels(RenderTexture target,string path)
        {
            var previous = RenderTexture.active;
            var pixels = new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);
            try
            {
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0,false);
                pixels.Apply(false,false);
                File.WriteAllBytes(path,pixels.EncodeToPNG());
            }
            finally { RenderTexture.active = previous; UnityEngine.Object.Destroy(pixels); }
        }
        static void Finish()
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            SessionState.EraseBool(Key);
            report.status = report.errors.Count == 0 ? "PASS_NATIVE_PLAY_SMOKE" : "FAIL_NATIVE_PLAY_SMOKE";
            Directory.CreateDirectory(Output);
            File.WriteAllText(Path.Combine(Output, "Play_Smoke.json"), JsonUtility.ToJson(report, true));
            SetPortraitView(false);
            EditorApplication.Exit(report.errors.Count == 0 ? 0 : 1);
        }
    }
}
#endif
