#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using HeartOfTheRain.App.Localization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Motion = HeartOfTheRain.M46.Motion;

namespace HeartOfTheRain.Verification {
    [InitializeOnLoad] public static class OriginalLevel59ScreenCapture {
        internal const string Project = @"E:\Projects\Heart_of_the_Rain";
        internal const string DefinitionSHA = "1583d980a0d4e0cbb316890fa5ba608a32bdb826d825d402873d0ba3f4aa23e4";
        internal const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;
        const string Session = "HOTR.Existing59.Screen";
        static IEnumerator routine; static double deadline; static int frame = -1;
        internal static string Review => Path.Combine(Project, "Verification/Campaign/Chapter2Draft/Level059DeviceReview");
        public static string Output => Environment.GetEnvironmentVariable("HOTR_EXISTING59_SCREEN_OUTPUT") ?? Path.Combine(Review, "AfterUpdatedObstacleDesigns/Visual/GameplayScreen");
        static object Group() => typeof(ChapterTwoDraftVerification).GetMethod("CaptureResolutionGroup", Hidden).Invoke(null, null);
        static EditorWindow View => (EditorWindow)typeof(ChapterTwoDraftVerification).GetProperty("CaptureView", Hidden).GetValue(null);
        static PropertyInfo Size => View.GetType().GetProperty("selectedSizeIndex", Hidden | BindingFlags.Public);
        static OriginalLevel59ScreenCapture() { if (SessionState.GetBool(Session, false)) { deadline = EditorApplication.timeSinceStartup + 900; EditorApplication.update += Tick; } }
        internal static string Hash(string value) { using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant(); }
        public static void Run() {
            if (!Application.isBatchMode || Application.unityVersion != "2022.3.62f3") throw new InvalidOperationException("Canonical Unity2022 graphics batch required.");
            if (!Path.GetPathRoot(Path.GetFullPath(Output)).Equals(@"E:\", StringComparison.OrdinalIgnoreCase) || File.Exists(Path.Combine(Output, "Verification.json"))) throw new InvalidOperationException("Fresh E: capture output required.");
            Directory.CreateDirectory(Output); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var group = Group(); var editor = typeof(Editor).Assembly;
            var size = Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"), BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null,
                new object[] { Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), 720, 1600, "Waterkeepers Steps existing59" }, null);
            int index = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
            SessionState.SetInt(Session + ".previous", (int)Size.GetValue(View)); SessionState.SetInt(Session + ".added", index);
            SessionState.SetInt(Session + ".locale", GameLocale.Current); group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size }); Size.SetValue(View, index); View.Repaint();
            SessionState.SetBool(Session, true); deadline = EditorApplication.timeSinceStartup + 900; EditorApplication.update -= Tick; EditorApplication.update += Tick; EditorApplication.isPlaying = true;
        }
        static void Tick() { try { if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Existing59 real screen capture timed out."); if (!EditorApplication.isPlaying || frame == Time.frameCount) return; frame = Time.frameCount; routine = routine ?? Capture(); if (!routine.MoveNext()) Finish(null); } catch (Exception e) { Finish(e); } }
        static IEnumerator Capture() {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) throw new InvalidOperationException("Actual graphics device required.");
            Application.runInBackground = true; QualitySettings.vSyncCount = 0; GameLocale.Select(0);
            string definition = File.ReadAllText(Path.Combine(Project, "Verification/Campaign/Chapter2Draft/C02_L059.json"));
            if (Hash(definition) != DefinitionSHA || Hash(File.ReadAllText(Path.Combine(Project, "Unity/Assets/HeartOfTheRain/M47/Data/Levels/C02_L059.json"))) != DefinitionSHA) throw new InvalidOperationException("Only Root's authorized existing59 definition may be captured.");
            string replayJson = File.ReadAllText(Path.Combine(Review, "Native/CurrentReplays.json")); var routes = JsonUtility.FromJson<CampaignReplaySet>(replayJson).runs;
            var level = JsonUtility.FromJson<LevelData>(definition); if (routes.Length != 3 || !routes.Select(r => r.seed).OrderBy(n => n).SequenceEqual(new[] { level.tileSeed }.Concat(level.retryOpeningSeeds).OrderBy(n => n)) || routes.Any(r => r.level != 59 || r.expectedStatus != "Won")) throw new InvalidOperationException("Three exact existing59 qualified routes required.");
            // Approved51-58 are passive bank entries. No later level or external reference definition is read.
            var levels = Enumerable.Range(51, 9).Select(n => JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Project, "Verification/Campaign/Chapter2Draft/C02_L" + n.ToString("D3") + ".json")))).ToArray();
            var game = (GameplayScreen)typeof(ChapterTwoDraftVerification).GetMethod("CreateDraftScreen", Hidden).Invoke(null, new object[] { levels, 59 });
            game.ManualPlaytestProtected = false; game.HintsEnabled = false; game.ReviewInputBlocked = true; game.DeferTerminalPresentation = true;
            var observer = game.gameObject.AddComponent<OriginalLevel59ScreenObserver>(); observer.game = game; observer.report.definitionSHA256 = DefinitionSHA; observer.report.replaysSHA256 = Hash(replayJson);
            while (!observer.Idle || Screen.width != 720 || Screen.height != 1600) yield return null; yield return null; Application.targetFrameRate = 60;
            observer.Need(game.CurrentLevel == 59 && game.uiAssets.boards.levels.Length == 59, "Actual factory must expose59 only, with earlier levels passive.");
            var selectedRoutes = routes;
            observer.report.expectedClears = 3; observer.report.routeScope = "All three freshly qualified existing local59 routes; no earlier-level replay credit";
            foreach (var route in selectedRoutes.OrderBy(r => r.seed == level.tileSeed ? 0 : 1).ThenBy(r => r.seed)) {
                observer.seed = route.seed; observer.action = -1; game.Load(58, (uint)route.seed, "existing59_native_capture");
                do { yield return null; } while (!observer.Idle); yield return null; yield return null;
                observer.CheckOpening(); observer.Request("Seed" + route.seed + "_Opening", "actual_original_opening"); while (observer.Pending) { observer.ThrowIfFaulted(); yield return null; }
                for (int action = 0; action < route.actions.Length; action++) {
                    observer.action = action; observer.Need(CampaignReplayRules.Fingerprint(game.Model) == route.actions[action].before, "Original route opening fingerprint differs.");
                    observer.Need(game.ReviewReplayMove(route.actions[action], out string why), why);
                    do { observer.ThrowIfFaulted(); yield return null; } while (!observer.Idle); yield return null;
                    observer.Need(CampaignReplayRules.Fingerprint(game.Model) == route.actions[action].after, "Actual normal handler differs from the original qualified route.");
                    observer.RecordHudWait("before"); float goalDeadline = Time.realtimeSinceStartup + 15; int goalFrame = Time.frameCount;
                    do { observer.ThrowIfFaulted(); observer.Need(Time.realtimeSinceStartup < goalDeadline, "Own-action goal flight/HUD settle timed out."); yield return null; } while (!observer.GoalsArrived || observer.lastRenderedFrame <= goalFrame);
                    observer.RecordHudWait("after"); observer.CheckScene(); if (action == 0) observer.Request("Seed" + route.seed + "_AfterFirstAction", "actual_first_action_settled_not_individual_credit");
                    while (observer.Pending) { observer.ThrowIfFaulted(); yield return null; }
                }
                observer.Need(game.Model.Status == "Won" && game.Model.Goals.Values.All(n => n == 0), "Original route did not clear all three goals."); observer.report.clears++;
                observer.Request("Seed" + route.seed + "_Cleared", "actual_clear"); while (observer.Pending) { observer.ThrowIfFaulted(); yield return null; }
            }
            observer.Need(observer.report.rawActorMotionLegs==0||observer.report.actorMovingSeen,"Existing legacy actor movement requires one actual current-source typed moving actor sample.");
            observer.Need(observer.report.clears == observer.report.expectedClears, "Selected full-route capture cohort incomplete.");
            observer.report.status = "PASS_EXISTING59_ACTUAL_GAMEPLAY_SCREEN"; observer.Save(); Debug.Log(observer.report.status + " checks=" + observer.report.checks);
        }
        static void Finish(Exception error) {
            EditorApplication.update -= Tick; SessionState.EraseBool(Session); var observer = UnityEngine.Object.FindFirstObjectByType<OriginalLevel59ScreenObserver>();
            if (error != null) { if (observer) { observer.report.status = "FAIL_EXISTING59_ACTUAL_GAMEPLAY_SCREEN"; observer.report.error = error.ToString(); observer.Save(); } Debug.LogException(error); }
            try { Size.SetValue(View, SessionState.GetInt(Session + ".previous", 0)); Group().GetType().GetMethod("RemoveCustomSize").Invoke(Group(), new object[] { SessionState.GetInt(Session + ".added", 0) }); GameLocale.Select(SessionState.GetInt(Session + ".locale", 0)); } catch (Exception e) { Debug.LogWarning(e.Message); }
            EditorApplication.isPlaying = false; EditorApplication.delayCall += () => EditorApplication.Exit(error == null ? 0 : 1);
        }
    }
    public sealed class OriginalLevel59ScreenObserver : MonoBehaviour {
        [Serializable] public sealed class CaptureFrame { public string name,scope,sha256,fingerprint; public int seed,action,requestedFrame,frame; public float phaseAge,capturePhaseAge; public string[] hudFamilies,hudTexts; }
        [Serializable] public sealed class HudWait { public string boundary; public int seed,action,frame,renderedFrame; public float clock; public bool currentNull,busy,pendingFlights; public string[] families,texts; public Goal[] modelGoals; }
        [Serializable] public sealed class ActorWitness { public int id,seed,action; public string currentKind,family,key,beforeSHA256,afterSHA256,bodyResource; public float x,y,age,fromX,fromY,toX,toY,delay,seconds; }
        [Serializable] public sealed class Stage { public string kind,fingerprint; public int seed,action,grass,ghosts,actors; }
        [Serializable] public sealed class Report {
            public string status="RUNNING_EXISTING59_ACTUAL_GAMEPLAY_SCREEN",error="",definitionSHA256,replaysSHA256,routeScope;
            public string scope="Existing local Waterkeepers' Steps, art-only updated epoch. Approved Turtle_Idle body/HUD, approved401SpiritChests and grass-only413mesh; legacy MillCart rules and trajectories preserved. No retract/shell/per-source/power-consume, external art, regular-gem-motion or device/human-balance claim.";
            public int checks,sceneSamples,clears,expectedClears,rawActorMotionLegs; public bool actorMovingSeen; public ActorWitness actorWitness;
            public List<CaptureFrame> frames=new List<CaptureFrame>(); public List<HudWait> hudWaits=new List<HudWait>(); public List<Stage> stages=new List<Stage>();
        }
        public GameplayScreen game; public int seed,action=-1,lastRenderedFrame=-1; public Report report=new Report(); Exception fault;
        readonly Queue<(CaptureFrame row,Texture2D image)> pending=new Queue<(CaptureFrame,Texture2D)>(); readonly Queue<CaptureFrame> requests=new Queue<CaptureFrame>(); readonly List<SpriteRenderer> sprites=new List<SpriteRenderer>(); readonly HashSet<string> capturedStages=new HashSet<string>();
        static readonly FieldInfo Current=typeof(GameplayScreen).GetField("current",OriginalLevel59ScreenCapture.Hidden),Presentation=typeof(GameplayScreen).GetField("presentation",OriginalLevel59ScreenCapture.Hidden),Draws=typeof(BoardPresentation).GetField("drawBuffer",OriginalLevel59ScreenCapture.Hidden),Root=typeof(GameplayScreen).GetField("root",OriginalLevel59ScreenCapture.Hidden),Bank=typeof(GameplayScreen).GetField("bank",OriginalLevel59ScreenCapture.Hidden);
        static readonly MethodInfo Position=typeof(GameplayScreen).GetMethod("Position",OriginalLevel59ScreenCapture.Hidden);
        public bool Pending=>requests.Count>0||pending.Count>0;
        public bool Idle=>game&&game.InitializationComplete&&!game.Busy&&!game.VerificationStartupPending&&Current.GetValue(game)==null;
        public bool GoalsArrived=>Idle&&!((BoardPresentation)Presentation.GetValue(game)).GoalFlightsPending(game.VerificationPlaybackClock);
        public void Need(bool good,string why){report.checks++;if(!good)throw new InvalidOperationException(why);}
        public void ThrowIfFaulted(){if(fault!=null)throw new InvalidOperationException("Existing59 actual observer failed.",fault);}
        void Start(){game.ModelTurnAccepted+=Accepted;StartCoroutine(Readbacks());}
        DrawSprite[] Buffer()=>((IEnumerable<DrawSprite>)Draws.GetValue(Presentation.GetValue(game))).Select(d=>d.Copy()).ToArray();
        public void RecordHudWait(string boundary){var hud=game.GetComponent<GameplayHUD>();report.hudWaits.Add(new HudWait{boundary=boundary,seed=seed,action=action,frame=Time.frameCount,renderedFrame=lastRenderedFrame,clock=game.VerificationPlaybackClock,currentNull=Current.GetValue(game)==null,busy=game.Busy,pendingFlights=((BoardPresentation)Presentation.GetValue(game)).GoalFlightsPending(game.VerificationPlaybackClock),families=((string[])typeof(GameplayHUD).GetField("goalFamilies",OriginalLevel59ScreenCapture.Hidden).GetValue(hud)).ToArray(),texts=((List<Text>)typeof(GameplayHUD).GetField("goalCounters",OriginalLevel59ScreenCapture.Hidden).GetValue(hud)).Select(t=>t.text).ToArray(),modelGoals=game.Model.Snapshot().goals});}
        void Accepted(TurnResult turn){try{foreach(var s in turn.steps)foreach(var m in s.motion.Where(m=>!m.spawned&&(m.fromX!=m.toX||m.fromY!=m.toY)))if(s.before.pieces.Any(p=>p.id==m.id&&p.family=="millcart"))report.rawActorMotionLegs++;}catch(Exception e){fault=e;}}
        public void CheckOpening(){
            var b=game.Model;Need(game.CurrentLevel==59&&b.Level.id=="C02_L059"&&b.Level.columns==9&&b.Level.rows==10&&b.Active.Count==90&&b.Pieces.Count==90&&b.Turn==0&&b.Moves==22,"Existing59 exact full-board opening/attempt differs.");
            Need(b.Pieces.Values.Count(p=>p.family=="gem")==20&&b.Pieces.Values.Count(p=>p.family=="violet"&&p.hp==1)==57&&b.Pieces.Values.Count(p=>p.family=="ghostbox"&&p.hp==1)==9&&b.Pieces.Values.Count(p=>p.family=="millcart"&&p.hp==1)==4,"Existing59 authored family counts differ.");
            Need(b.Goals.Count==3&&b.Goals["ghost"]==45&&b.Goals["millcart"]==4&&b.Goals["violet"]==57&&b.CoveredFloor.Count==0&&!b.Level.flowerGrassBeds&&b.Level.turtleRollVersion==0&&b.Level.ghostReleaseLimitPerTurn==-1,"Existing59 named goals or existing legacy rules differ.");
            Need(b.Level.initialTiles.All(t=>b.At(t.x,t.y)?.family=="gem"&&b.At(t.x,t.y).color==t.color)&&!b.Pieces.Values.Any(p=>p.family=="power"),"Existing59 fixed opening colors/start differ.");CheckScene();
        }
        void Actual(DrawSprite d){var sprite=((M46AtlasBank)Bank.GetValue(game)).Get(d);if(d.key=="millcart_1")Need(sprite&&sprite.texture==Resources.Load<Texture2D>("HOTR_Turtle51/Turtle_Idle"),"Existing59 actor must use the exact approved Turtle idle texture.");if(d.key=="ghostbox_1"||d.key=="ghostbox_open")Need(sprite&&sprite.texture==Resources.Load<Texture2D>(d.key=="ghostbox_1"?"HOTR_Obstacles401/SpiritChest_Closed":"HOTR_Obstacles401/SpiritChest_Open"),"Spirit body must reuse the exact approved401chest artwork.");var at=(Vector3)Position.Invoke(game,new object[]{d.x,d.y});Need(sprite&&sprites.Count(s=>s.enabled&&s.color.a>.1f&&s.sprite&&s.sprite.texture==sprite.texture&&s.sprite.rect==sprite.rect&&s.sortingOrder==d.order&&Vector3.Distance(s.transform.localPosition,at)<.002f)==1,"Owned body lacks one actual approved texture/rect/order/pose SpriteRenderer.");}
        public void CheckScene(){
            var b=game.Model;b.Validate();string checkpoint=JsonUtility.ToJson(b.Checkpoint());Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(b.Level,JsonUtility.FromJson<BoardCheckpoint>(checkpoint)).Checkpoint())==checkpoint,"Actual checkpoint/IDs/RNG roundtrip differs.");Need(b.Pieces.Values.Where(p=>p.family=="gem").All(p=>new[]{1,2,4,5}.Contains(p.color)),"Reserved regular colors reappeared.");
            game.GetComponentsInChildren(false,sprites);var all=Buffer();foreach(var p in b.Pieces.Values.Where(p=>p.family=="gem"||p.family=="ghostbox"||p.family=="millcart")){var owned=all.Where(d=>d.pieceId==p.id&&d.order==10&&d.alpha>.1f).ToArray();Need(owned.Length==1,"Stable gem/box/actor must own one body draw.");Actual(owned[0]);}
            var oldActor=Resources.Load<Texture2D>("HOTR_ChapterTwoObstacles/Armadillo");Need(!sprites.Any(s=>s.enabled&&s.color.a>.1f&&s.sprite&&s.sprite.texture==oldActor),"An old orange actor renderer is still visibly enabled.");
            OriginalLevel59MeshProof.Check(((Transform)Root.GetValue(game)).gameObject,b.Level,all,Need);
            var hud=game.GetComponent<GameplayHUD>();var families=(string[])typeof(GameplayHUD).GetField("goalFamilies",OriginalLevel59ScreenCapture.Hidden).GetValue(hud);var counters=(List<Text>)typeof(GameplayHUD).GetField("goalCounters",OriginalLevel59ScreenCapture.Hidden).GetValue(hud);Need(families.Length==3&&families.Distinct().Count()==3&&families.OrderBy(n=>n).SequenceEqual(b.Goals.Keys.OrderBy(n=>n))&&counters.Count==3,"Actual named59 HUD families differ.");for(int i=0;i<3;i++)Need(counters[i].text==(b.Goals[families[i]]==0?"\u2713":b.Goals[families[i]].ToString()),"Actual HUD differs seed="+seed+" action="+action+" family="+families[i]+" actual="+counters[i].text+" expected="+b.Goals[families[i]]+" pendingFlights="+((BoardPresentation)Presentation.GetValue(game)).GoalFlightsPending(game.VerificationPlaybackClock));Need(((Text)typeof(GameplayHUD).GetField("moves",OriginalLevel59ScreenCapture.Hidden).GetValue(hud)).text==b.Moves.ToString(),"Actual moves HUD differs.");
            var turtle=Resources.Load<Texture2D>("HOTR_Turtle51/Turtle_Idle");Need(turtle&&hud.TurtleIcons51&&hud.MillCartGoalIcon&&hud.MillCartGoalIcon.texture==turtle&&!((BoardPresentation)Presentation.GetValue(game)).TurtleRoll51,"Turtle artwork/HUD must be enabled while legacy presentation rules remain unchanged.");var goalObjects=(List<GameObject>)typeof(GameplayHUD).GetField("goalObjects",OriginalLevel59ScreenCapture.Hidden).GetValue(hud);int actorGoal=Array.IndexOf(families,"millcart");Need(actorGoal>=0&&goalObjects.Count==families.Length,"Exact named actor HUD slot required.");var goalImages=goalObjects[actorGoal].GetComponentsInChildren<Image>(false);Need(goalImages.Count(i=>i.isActiveAndEnabled&&i.sprite&&i.sprite.texture==turtle)==1&&!goalImages.Any(i=>i.isActiveAndEnabled&&i.sprite&&i.sprite.texture==oldActor),"Actual actor goal image must show the approved Turtle instead of the orange design.");
            var camera=(Camera)typeof(GameplayScreen).GetField("view",OriginalLevel59ScreenCapture.Hidden).GetValue(game);var root=(Transform)Root.GetValue(game);foreach(var c in b.Level.activeCells){var at=camera.WorldToScreenPoint(root.TransformPoint((Vector3)Position.Invoke(game,new object[]{(float)c.x,(float)c.y})));Need(at.z>0&&at.x>0&&at.x<Screen.width&&at.y>0&&at.y<Screen.height,"Active cell escaped actual viewport.");}Need(sprites.Where(s=>s.enabled&&s.sprite&&s.color.a>.1f).All(s=>s.sharedMaterial&&s.sharedMaterial.shader&&s.sharedMaterial.shader.isSupported&&s.sharedMaterial.shader.name!="Hidden/InternalErrorShader"),"Actual supported sprite materials required.");report.sceneSamples++;if(action>=0){if(b.Goals["violet"]<57)StageImage("GrassReduced");if(b.Goals["ghost"]<45&&b.Goals["ghost"]>0)StageImage("SharedGhostQuotaProgress");}
        }
        void StageImage(string kind){if(!capturedStages.Add(kind))return;report.stages.Add(new Stage{kind=kind,seed=seed,action=action,grass=game.Model.Goals["violet"],ghosts=game.Model.Goals["ghost"],actors=game.Model.Goals["millcart"],fingerprint=CampaignReplayRules.Fingerprint(game.Model)});Request("Seed"+seed+"_A"+action+"_"+kind,"actual_mesh_qualified_same_action_stable_progress_not_individual_contact_time");}
        void LateUpdate(){
            if(!game||!game.InitializationComplete||fault!=null)return;lastRenderedFrame=Time.frameCount;if(action<0||report.actorMovingSeen)return;
            try{var current=(BoardStep)Current.GetValue(game);if(current==null||current.kind!="gravity"&&current.kind!="powerFall"&&current.kind!="cartTravel")return;game.GetComponentsInChildren(false,sprites);var all=Buffer();float age=game.VerificationPlaybackAge;
                foreach(var m in current.motion.Where(m=>!m.spawned&&(m.fromX!=m.toX||m.fromY!=m.toY))){var p=current.before.pieces.SingleOrDefault(p=>p.id==m.id);if(p==null||p.family!="millcart")continue;float x,y;
                    if(current.kind=="gravity"||current.kind=="powerFall"){if(!TileFall.Moving(m,age))continue;TileFall.Position(m,age,out x,out y);}
                    else{float local;var leg=LocalCascadeContinuation.Segment(m,age,out local);float seconds=leg.seconds>0?leg.seconds:current.duration;if(local<=leg.delay||local>=leg.delay+seconds)continue;float e=Mathf.SmoothStep(0,1,Mathf.Clamp01((local-leg.delay)/seconds));x=leg.fromX+(leg.toX-leg.fromX)*e;y=leg.fromY+(leg.toY-leg.fromY)*e;}
                    if(Math.Abs(x-Mathf.Round(x))<.12f&&Math.Abs(y-Mathf.Round(y))<.12f)continue;var d=all.SingleOrDefault(q=>q.pieceId==m.id&&q.bank=="body"&&q.key=="millcart_1"&&q.order==10&&q.alpha>.1f);if(d==null||Math.Abs(d.x-x)>.015f||Math.Abs(d.y-y)>.015f)continue;Actual(d);
                    report.actorMovingSeen=true;report.actorWitness=new ActorWitness{id=m.id,seed=seed,action=action,currentKind=current.kind,family=p.family,key=d.key,bodyResource="HOTR_Turtle51/Turtle_Idle",beforeSHA256=OriginalLevel59ScreenCapture.Hash(JsonUtility.ToJson(current.before)),afterSHA256=OriginalLevel59ScreenCapture.Hash(JsonUtility.ToJson(current.after)),x=x,y=y,age=age,fromX=m.fromX,fromY=m.fromY,toX=m.toX,toY=m.toY,delay=m.delay,seconds=m.seconds};Request("Seed"+seed+"_MovingUpdatedActor_"+m.id,"actual_current_family_millcart_TurtleIdle_art_legacy_motion_no_retract_shell_or_gem_claim");break;}
            }catch(Exception e){fault=e;}
        }
        public void Request(string name,string scope){var hud=game.GetComponent<GameplayHUD>();requests.Enqueue(new CaptureFrame{name=name,scope=scope,seed=seed,action=action,requestedFrame=Time.frameCount,phaseAge=game.VerificationPlaybackAge,fingerprint=CampaignReplayRules.Fingerprint(game.Model),hudFamilies=((string[])typeof(GameplayHUD).GetField("goalFamilies",OriginalLevel59ScreenCapture.Hidden).GetValue(hud)).ToArray(),hudTexts=((List<Text>)typeof(GameplayHUD).GetField("goalCounters",OriginalLevel59ScreenCapture.Hidden).GetValue(hud)).Select(t=>t.text).ToArray()});}
        IEnumerator Readbacks(){while(true){yield return new WaitForEndOfFrame();while(requests.Count>0){var row=requests.Dequeue();row.frame=Time.frameCount;row.capturePhaseAge=game.VerificationPlaybackAge;pending.Enqueue((row,ScreenCapture.CaptureScreenshotAsTexture()));}if(!Idle)continue;while(pending.Count>0){var shot=pending.Dequeue();try{byte[] bytes=shot.image.EncodeToPNG();File.WriteAllBytes(Path.Combine(OriginalLevel59ScreenCapture.Output,shot.row.name+".png"),bytes);using(var h=SHA256.Create())shot.row.sha256=BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();report.frames.Add(shot.row);}finally{Destroy(shot.image);}}}}
        public void Save(){File.WriteAllText(Path.Combine(OriginalLevel59ScreenCapture.Output,"Verification.json"),JsonUtility.ToJson(report,true));}
    }
}
#endif
