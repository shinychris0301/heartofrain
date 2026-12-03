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
    [InitializeOnLoad] public static class OriginalLevel58CloverScreenCapture {
        internal const string Project = @"E:\Projects\Heart_of_the_Rain";
        internal const string DefinitionSHA = "6fbeead2fd8de9aa8849d744fbff7135e519077cb242dc8c3975086545197de7";
        internal const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;
        const string Session = "HOTR.Original58Clover.Screen";
        static IEnumerator routine; static double deadline; static int frame = -1;
        internal static string Review => Path.Combine(Project, "Verification/Campaign/Chapter2Draft/Level058DeviceReview/CloverGalleryReview");
        public static string Output => Environment.GetEnvironmentVariable("HOTR_ORIGINAL58_CLOVER_SCREEN_OUTPUT") ?? Path.Combine(Review, "Visual/GameplayScreen");
        static object Group() => typeof(ChapterTwoDraftVerification).GetMethod("CaptureResolutionGroup", Hidden).Invoke(null, null);
        static EditorWindow View => (EditorWindow)typeof(ChapterTwoDraftVerification).GetProperty("CaptureView", Hidden).GetValue(null);
        static PropertyInfo Size => View.GetType().GetProperty("selectedSizeIndex", Hidden | BindingFlags.Public);
        static OriginalLevel58CloverScreenCapture() { if (SessionState.GetBool(Session, false)) { deadline = EditorApplication.timeSinceStartup + 900; EditorApplication.update += Tick; } }
        internal static string Hash(string value) { using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant(); }
        public static void Run() {
            if (!Application.isBatchMode || Application.unityVersion != "2022.3.62f3") throw new InvalidOperationException("Canonical Unity2022 graphics batch required.");
            if (!Path.GetPathRoot(Path.GetFullPath(Output)).Equals(@"E:\", StringComparison.OrdinalIgnoreCase) || File.Exists(Path.Combine(Output, "Verification.json"))) throw new InvalidOperationException("Fresh E: capture output required.");
            Directory.CreateDirectory(Output); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var group = Group(); var editor = typeof(Editor).Assembly;
            var size = Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"), BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null,
                new object[] { Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), 720, 1600, "Clover Gallery original58" }, null);
            int index = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
            SessionState.SetInt(Session + ".previous", (int)Size.GetValue(View)); SessionState.SetInt(Session + ".added", index);
            SessionState.SetInt(Session + ".locale", GameLocale.Current); group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size }); Size.SetValue(View, index); View.Repaint();
            SessionState.SetBool(Session, true); deadline = EditorApplication.timeSinceStartup + 900; EditorApplication.update -= Tick; EditorApplication.update += Tick; EditorApplication.isPlaying = true;
        }
        static void Tick() { try { if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Original58 real screen capture timed out."); if (!EditorApplication.isPlaying || frame == Time.frameCount) return; frame = Time.frameCount; routine = routine ?? Capture(); if (!routine.MoveNext()) Finish(null); } catch (Exception e) { Finish(e); } }
        static IEnumerator Capture() {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) throw new InvalidOperationException("Actual graphics device required.");
            Application.runInBackground = true; QualitySettings.vSyncCount = 0; GameLocale.Select(0);
            string definition = File.ReadAllText(Path.Combine(Project, "Verification/Campaign/Chapter2Draft/C02_L058.json"));
            if (Hash(definition) != DefinitionSHA || Hash(File.ReadAllText(Path.Combine(Project, "Unity/Assets/HeartOfTheRain/M47/Data/Levels/C02_L058.json"))) != DefinitionSHA) throw new InvalidOperationException("Only Root's authorized original58 definition may be captured.");
            string replayJson = File.ReadAllText(Path.Combine(Review, "Native/CurrentReplays.json")); var routes = JsonUtility.FromJson<CampaignReplaySet>(replayJson).runs;
            var level = JsonUtility.FromJson<LevelData>(definition); if (routes.Length != 3 || !routes.Select(r => r.seed).OrderBy(n => n).SequenceEqual(new[] { level.tileSeed }.Concat(level.retryOpeningSeeds).OrderBy(n => n)) || routes.Any(r => r.level != 58 || r.expectedStatus != "Won")) throw new InvalidOperationException("Three exact original58 qualified routes required.");
            // Approved51-57 are passive bank entries. No later level or external reference definition is read.
            var levels = Enumerable.Range(51, 8).Select(n => JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Project, "Verification/Campaign/Chapter2Draft/C02_L" + n.ToString("D3") + ".json")))).ToArray();
            var game = (GameplayScreen)typeof(ChapterTwoDraftVerification).GetMethod("CreateDraftScreen", Hidden).Invoke(null, new object[] { levels, 58 });
            game.ManualPlaytestProtected = false; game.HintsEnabled = false; game.ReviewInputBlocked = true; game.DeferTerminalPresentation = true;
            var observer = game.gameObject.AddComponent<OriginalLevel58CloverScreenObserver>(); observer.game = game; observer.report.definitionSHA256 = DefinitionSHA; observer.report.replaysSHA256 = Hash(replayJson);
            while (!observer.Idle || Screen.width != 720 || Screen.height != 1600) yield return null; yield return null; Application.targetFrameRate = 60;
            observer.Need(game.CurrentLevel == 58 && game.uiAssets.boards.levels.Length == 58, "Actual factory must expose58 only, with earlier levels passive.");
            var selectedRoutes = routes;
            observer.report.expectedClears = 3; observer.report.routeScope = "All three restored original Clover Gallery routes; no Mirror Basin or imported-reference replay credit";
            foreach (var route in selectedRoutes.OrderBy(r => r.seed == level.tileSeed ? 0 : 1).ThenBy(r => r.seed)) {
                observer.seed = route.seed; observer.action = -1; game.Load(57, (uint)route.seed, "original58_native_capture");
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
            observer.Need(observer.report.floorSpreadSeen, "Actual complete blue floor spread must be observed on the qualified clears.");
            observer.Need(observer.report.rawEggFalls == 0 || observer.report.eggMovingSeen, "Native route egg falls require one actual own-ID moving egg sample.");
            observer.Need(observer.report.clears == observer.report.expectedClears, "Selected full-route capture cohort incomplete.");
            observer.report.status = "PASS_ORIGINAL58_CLOVER_ACTUAL_GAMEPLAY_SCREEN"; observer.Save(); Debug.Log(observer.report.status + " checks=" + observer.report.checks);
        }
        static void Finish(Exception error) {
            EditorApplication.update -= Tick; SessionState.EraseBool(Session); var observer = UnityEngine.Object.FindFirstObjectByType<OriginalLevel58CloverScreenObserver>();
            if (error != null) { if (observer) { observer.report.status = "FAIL_ORIGINAL58_CLOVER_ACTUAL_GAMEPLAY_SCREEN"; observer.report.error = error.ToString(); observer.Save(); } Debug.LogException(error); }
            try { Size.SetValue(View, SessionState.GetInt(Session + ".previous", 0)); Group().GetType().GetMethod("RemoveCustomSize").Invoke(Group(), new object[] { SessionState.GetInt(Session + ".added", 0) }); GameLocale.Select(SessionState.GetInt(Session + ".locale", 0)); } catch (Exception e) { Debug.LogWarning(e.Message); }
            EditorApplication.isPlaying = false; EditorApplication.delayCall += () => EditorApplication.Exit(error == null ? 0 : 1);
        }
    }
    public sealed class OriginalLevel58CloverScreenObserver : MonoBehaviour {
        [Serializable] public sealed class CaptureFrame { public string name,scope,sha256,fingerprint; public int seed,action,requestedFrame,frame; public float phaseAge,capturePhaseAge; public string[] hudFamilies,hudTexts; }
        [Serializable] public sealed class HudWait { public string boundary; public int seed,action,frame,renderedFrame; public float clock; public bool currentNull,busy,pendingFlights; public string[] families,texts; public Goal[] modelGoals; }
        [Serializable] public sealed class Stage { public string kind,fingerprint; public int seed,action,id,x,y,hp,floorCells; public float clock; }
        [Serializable] public sealed class BedDamage { public string sourceKind,sourceSHA256; public int seed,action,rawStepIndex,rawDamageIndex,id,beforeHP,afterHP; public float localTime; }
        [Serializable] public sealed class Report {
            public string status="RUNNING_ORIGINAL58_CLOVER_ACTUAL_GAMEPLAY_SCREEN",error="",definitionSHA256,replaysSHA256,routeScope;
            public string scope="Restored original Clover Gallery, actual Unity GameplayScreen with joined413grass/447flowers and approved blue407floor. Sparse opening/first/stage/moving-egg/clear captures; no Mirror Basin/imported-reference credit or human/device claim.";
            public int checks,sceneSamples,clears,expectedClears,rawEggFalls,eggId,eggSeed,eggAction; public float eggX,eggY,eggAge; public bool floorSpreadSeen,eggMovingSeen;
            public List<CaptureFrame> frames=new List<CaptureFrame>(); public List<HudWait> hudWaits=new List<HudWait>(); public List<Stage> stages=new List<Stage>(); public List<BedDamage> bedDamage=new List<BedDamage>();
        }
        public GameplayScreen game; public int seed,action=-1,lastRenderedFrame=-1; public Report report=new Report(); Exception fault;
        readonly Queue<(CaptureFrame row,Texture2D image)> pending=new Queue<(CaptureFrame,Texture2D)>(); readonly Queue<CaptureFrame> requests=new Queue<CaptureFrame>();
        readonly List<SpriteRenderer> sprites=new List<SpriteRenderer>(); readonly HashSet<int> eggIds=new HashSet<int>(); readonly HashSet<string> capturedStages=new HashSet<string>(); readonly Dictionary<int,Piece> openingBeds=new Dictionary<int,Piece>();
        static readonly FieldInfo Current=typeof(GameplayScreen).GetField("current",OriginalLevel58CloverScreenCapture.Hidden),Presentation=typeof(GameplayScreen).GetField("presentation",OriginalLevel58CloverScreenCapture.Hidden),Draws=typeof(BoardPresentation).GetField("drawBuffer",OriginalLevel58CloverScreenCapture.Hidden),Root=typeof(GameplayScreen).GetField("root",OriginalLevel58CloverScreenCapture.Hidden),Bank=typeof(GameplayScreen).GetField("bank",OriginalLevel58CloverScreenCapture.Hidden);
        static readonly MethodInfo Position=typeof(GameplayScreen).GetMethod("Position",OriginalLevel58CloverScreenCapture.Hidden);
        public bool Pending=>requests.Count>0||pending.Count>0;
        public bool Idle=>game&&game.InitializationComplete&&!game.Busy&&!game.VerificationStartupPending&&Current.GetValue(game)==null;
        public bool GoalsArrived=>Idle&&!((BoardPresentation)Presentation.GetValue(game)).GoalFlightsPending(game.VerificationPlaybackClock);
        public void Need(bool good,string why){report.checks++;if(!good)throw new InvalidOperationException(why);}
        public void ThrowIfFaulted(){if(fault!=null)throw new InvalidOperationException("Original58 Clover actual observer failed.",fault);}
        void Start(){game.ModelTurnAccepted+=Accepted;StartCoroutine(Readbacks());}
        DrawSprite[] Buffer()=>((IEnumerable<DrawSprite>)Draws.GetValue(Presentation.GetValue(game))).Select(d=>d.Copy()).ToArray();
        public void RecordHudWait(string boundary){var hud=game.GetComponent<GameplayHUD>();report.hudWaits.Add(new HudWait{boundary=boundary,seed=seed,action=action,frame=Time.frameCount,renderedFrame=lastRenderedFrame,clock=game.VerificationPlaybackClock,currentNull=Current.GetValue(game)==null,busy=game.Busy,pendingFlights=((BoardPresentation)Presentation.GetValue(game)).GoalFlightsPending(game.VerificationPlaybackClock),families=((string[])typeof(GameplayHUD).GetField("goalFamilies",OriginalLevel58CloverScreenCapture.Hidden).GetValue(hud)).ToArray(),texts=((List<Text>)typeof(GameplayHUD).GetField("goalCounters",OriginalLevel58CloverScreenCapture.Hidden).GetValue(hud)).Select(t=>t.text).ToArray(),modelGoals=game.Model.Snapshot().goals});}
        void Accepted(TurnResult turn){try{
            eggIds.Clear();for(int index=0;index<turn.steps.Count;index++){
                var step=turn.steps[index];foreach(var m in step.motion.Where(m=>!m.spawned&&(m.fromX!=m.toX||m.fromY!=m.toY)))if(step.before.pieces.Any(p=>p.id==m.id&&p.family=="egg")){report.rawEggFalls++;eggIds.Add(m.id);}
                for(int ordinal=0;ordinal<step.damage.Count;ordinal++){var d=step.damage[ordinal];if(d.family!="violet")continue;report.bedDamage.Add(new BedDamage{seed=seed,action=action,rawStepIndex=index,rawDamageIndex=ordinal,id=d.id,beforeHP=d.beforeHP,afterHP=d.afterHP,localTime=d.time,sourceKind=step.kind,sourceSHA256=OriginalLevel58CloverScreenCapture.Hash(JsonUtility.ToJson(step))});}
            }
        }catch(Exception e){fault=e;}}
        public void CheckOpening(){
            var b=game.Model;Need(game.CurrentLevel==58&&b.Level.id=="C02_L058"&&b.Level.columns==9&&b.Level.rows==9&&b.Active.Count==64&&b.Pieces.Count==64&&b.Turn==0&&b.Moves==19,"Original Clover exact opening geometry/attempt differs.");
            Need(b.Pieces.Values.Count(p=>p.family=="gem")==49&&b.Pieces.Values.Count(p=>p.family=="egg"&&p.hp==1)==5&&b.Pieces.Values.Count(p=>p.family=="violet"&&p.hp==1)==6&&b.Pieces.Values.Count(p=>p.family=="violet"&&p.hp==2)==4&&b.Level.flowerGrassBeds&&b.Level.fallingEggs,"Original mixed grass/flowers and eggs differ.");
            Need(b.Goals.Count==3&&b.Goals["egg"]==5&&b.Goals["violet"]==10&&b.Goals["floor"]==18&&b.CoveredFloor.Count==46,"Original Clover named goals/floor seeds differ.");
            Need(seed!=b.Level.tileSeed||b.Level.initialTiles.All(t=>b.At(t.x,t.y)?.family=="gem"&&b.At(t.x,t.y).color==t.color),"Authored Clover colors differ; shuffled retries are separately native-fingerprint bound.");
            Need(!b.Pieces.Values.Any(p=>p.family=="power"),"No opening powers are authored.");openingBeds.Clear();foreach(var p in b.Pieces.Values.Where(p=>p.family=="violet"))openingBeds.Add(p.id,p.Copy());CheckScene();
        }
        void Actual(DrawSprite d){var sprite=((M46AtlasBank)Bank.GetValue(game)).Get(d);var at=(Vector3)Position.Invoke(game,new object[]{d.x,d.y});Need(sprite&&sprites.Count(s=>s.enabled&&s.color.a>.1f&&s.sprite&&s.sprite.texture==sprite.texture&&s.sprite.rect==sprite.rect&&s.sortingOrder==d.order&&Vector3.Distance(s.transform.localPosition,at)<.002f)==1,"Owned gem/egg lacks one actual approved texture/rect/order/pose SpriteRenderer.");}
        public void CheckScene(){
            var b=game.Model;b.Validate();string checkpoint=JsonUtility.ToJson(b.Checkpoint());Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(b.Level,JsonUtility.FromJson<BoardCheckpoint>(checkpoint)).Checkpoint())==checkpoint,"Actual checkpoint/IDs/RNG roundtrip differs.");Need(b.Pieces.Values.Where(p=>p.family=="gem").All(p=>new[]{1,2,4,5}.Contains(p.color)),"Reserved regular colors reappeared.");
            game.GetComponentsInChildren(false,sprites);var all=Buffer();foreach(var p in b.Pieces.Values.Where(p=>p.family=="gem"||p.family=="egg")){var owned=all.Where(d=>d.pieceId==p.id&&d.order==10&&d.alpha>.1f).ToArray();Need(owned.Length==1,"Stable gem/egg must own one body draw.");Actual(owned[0]);}
            var boardRoot=((Transform)Root.GetValue(game)).gameObject;OriginalLevel58CloverMeshProof.Check(boardRoot,b.Level,all,Need);OriginalLevel58CloverMeshProof.CheckFloor(boardRoot,b.Level,b.Snapshot().coveredFloorCells??Array.Empty<Cell>(),Need);
            var hud=game.GetComponent<GameplayHUD>();var families=(string[])typeof(GameplayHUD).GetField("goalFamilies",OriginalLevel58CloverScreenCapture.Hidden).GetValue(hud);var counters=(List<Text>)typeof(GameplayHUD).GetField("goalCounters",OriginalLevel58CloverScreenCapture.Hidden).GetValue(hud);Need(families.Length==3&&families.Distinct().Count()==3&&families.OrderBy(n=>n).SequenceEqual(b.Goals.Keys.OrderBy(n=>n))&&counters.Count==3,"Actual named Clover HUD families differ.");for(int i=0;i<3;i++)Need(counters[i].text==(b.Goals[families[i]]==0?"\u2713":b.Goals[families[i]].ToString()),"Actual HUD differs seed="+seed+" action="+action+" family="+families[i]+" actual="+counters[i].text+" expected="+b.Goals[families[i]]+" pendingFlights="+((BoardPresentation)Presentation.GetValue(game)).GoalFlightsPending(game.VerificationPlaybackClock));Need(((Text)typeof(GameplayHUD).GetField("moves",OriginalLevel58CloverScreenCapture.Hidden).GetValue(hud)).text==b.Moves.ToString(),"Actual moves HUD differs.");
            var camera=(Camera)typeof(GameplayScreen).GetField("view",OriginalLevel58CloverScreenCapture.Hidden).GetValue(game);var root=(Transform)Root.GetValue(game);foreach(var c in b.Level.activeCells){var at=camera.WorldToScreenPoint(root.TransformPoint((Vector3)Position.Invoke(game,new object[]{(float)c.x,(float)c.y})));Need(at.z>0&&at.x>0&&at.x<Screen.width&&at.y>0&&at.y<Screen.height,"Active cell escaped actual viewport.");}Need(sprites.Where(s=>s.enabled&&s.sprite&&s.color.a>.1f).All(s=>s.sharedMaterial&&s.sharedMaterial.shader&&s.sharedMaterial.shader.isSupported&&s.sharedMaterial.shader.name!="Hidden/InternalErrorShader"),"Actual supported sprite materials required.");report.sceneSamples++;if(action>=0)SelectStableStages();
        }
        void StageImage(string kind,Piece p){if(!capturedStages.Add(kind))return;report.stages.Add(new Stage{kind=kind,seed=seed,action=action,id=p?.id??0,x=p?.x??-1,y=p?.y??-1,hp=p?.hp??0,floorCells=game.Model.CoveredFloor.Count,clock=game.VerificationPlaybackClock,fingerprint=CampaignReplayRules.Fingerprint(game.Model)});Request("Seed"+seed+"_A"+action+"_"+kind,"actual_stable_mesh_stage_bound_to_own_action_fingerprint_not_individual_damage_time");}
        void SelectStableStages(){var b=game.Model;var transitioned=b.Pieces.Values.FirstOrDefault(p=>p.family=="violet"&&p.hp==1&&openingBeds.ContainsKey(p.id)&&openingBeds[p.id].hp==2);if(transitioned!=null)StageImage("FlowerToGrass",transitioned);var retired=openingBeds.Values.FirstOrDefault(p=>!b.Pieces.ContainsKey(p.id));if(retired!=null)StageImage("GardenBedRemoved",retired);if(b.CoveredFloor.Count>46){report.floorSpreadSeen=true;StageImage("BlueFloorSpread",null);}}
        void LateUpdate(){if(!game||!game.InitializationComplete||fault!=null)return;lastRenderedFrame=Time.frameCount;if(action<0||report.eggMovingSeen)return;try{var current=(BoardStep)Current.GetValue(game);if(current==null)return;game.GetComponentsInChildren(false,sprites);var all=Buffer();foreach(var m in current.motion.Where(m=>!m.spawned&&eggIds.Contains(m.id))){float age=game.VerificationPlaybackAge;if(!TileFall.Moving(m,age))continue;TileFall.Position(m,age,out float x,out float y);var d=all.SingleOrDefault(q=>q.pieceId==m.id&&q.order==10&&q.alpha>.1f);if(d==null||Math.Abs(d.x-x)>.015f||Math.Abs(d.y-y)>.015f||Math.Abs(x-Mathf.Round(x))<.12f&&Math.Abs(y-Mathf.Round(y))<.12f)continue;Actual(d);report.eggMovingSeen=true;report.eggId=m.id;report.eggSeed=seed;report.eggAction=action;report.eggX=x;report.eggY=y;report.eggAge=age;Request("Seed"+seed+"_MovingEgg_"+m.id,"actual_own_ID_compiled_moving_pose_not_settled_endpoint");break;}}catch(Exception e){fault=e;}}
        public void Request(string name,string scope){var hud=game.GetComponent<GameplayHUD>();requests.Enqueue(new CaptureFrame{name=name,scope=scope,seed=seed,action=action,requestedFrame=Time.frameCount,phaseAge=game.VerificationPlaybackAge,fingerprint=CampaignReplayRules.Fingerprint(game.Model),hudFamilies=((string[])typeof(GameplayHUD).GetField("goalFamilies",OriginalLevel58CloverScreenCapture.Hidden).GetValue(hud)).ToArray(),hudTexts=((List<Text>)typeof(GameplayHUD).GetField("goalCounters",OriginalLevel58CloverScreenCapture.Hidden).GetValue(hud)).Select(t=>t.text).ToArray()});}
        IEnumerator Readbacks(){while(true){yield return new WaitForEndOfFrame();while(requests.Count>0){var row=requests.Dequeue();row.frame=Time.frameCount;row.capturePhaseAge=game.VerificationPlaybackAge;pending.Enqueue((row,ScreenCapture.CaptureScreenshotAsTexture()));}if(!Idle)continue;while(pending.Count>0){var shot=pending.Dequeue();try{byte[] bytes=shot.image.EncodeToPNG();File.WriteAllBytes(Path.Combine(OriginalLevel58CloverScreenCapture.Output,shot.row.name+".png"),bytes);using(var h=SHA256.Create())shot.row.sha256=BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();report.frames.Add(shot.row);}finally{Destroy(shot.image);}}}}
        public void Save(){File.WriteAllText(Path.Combine(OriginalLevel58CloverScreenCapture.Output,"Verification.json"),JsonUtility.ToJson(report,true));}
    }
}
#endif
