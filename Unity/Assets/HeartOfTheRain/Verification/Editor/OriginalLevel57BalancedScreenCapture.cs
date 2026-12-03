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
    [InitializeOnLoad] public static class OriginalLevel57BalancedScreenCapture {
        internal const string Project = @"E:\Projects\Heart_of_the_Rain";
        internal const string DefinitionSHA = "525c8800390e87fef28eaecffaaa8d4dd03ff562bbe5b8ae19e2e22e92671b7c";
        internal const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;
        const string Session = "HOTR.Original57Balanced.Screen";
        static IEnumerator routine; static double deadline; static int frame = -1;
        internal static string Review => Path.Combine(Project, "Verification/Campaign/Chapter2Draft/Level057BalancedReview");
        public static string Output => Environment.GetEnvironmentVariable("HOTR_ORIGINAL57_BALANCED_SCREEN_OUTPUT") ?? Path.Combine(Review, "Visual/GameplayScreen");
        static object Group() => typeof(ChapterTwoDraftVerification).GetMethod("CaptureResolutionGroup", Hidden).Invoke(null, null);
        static EditorWindow View => (EditorWindow)typeof(ChapterTwoDraftVerification).GetProperty("CaptureView", Hidden).GetValue(null);
        static PropertyInfo Size => View.GetType().GetProperty("selectedSizeIndex", Hidden | BindingFlags.Public);
        static OriginalLevel57BalancedScreenCapture() { if (SessionState.GetBool(Session, false)) { deadline = EditorApplication.timeSinceStartup + 900; EditorApplication.update += Tick; } }
        internal static string Hash(string value) { using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant(); }
        public static void Run() {
            if (!Application.isBatchMode || Application.unityVersion != "2022.3.62f3") throw new InvalidOperationException("Canonical Unity2022 graphics batch required.");
            if (!Path.GetPathRoot(Path.GetFullPath(Output)).Equals(@"E:\", StringComparison.OrdinalIgnoreCase) || File.Exists(Path.Combine(Output, "Verification.json"))) throw new InvalidOperationException("Fresh E: capture output required.");
            Directory.CreateDirectory(Output); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var group = Group(); var editor = typeof(Editor).Assembly;
            var size = Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"), BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null,
                new object[] { Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), 720, 1600, "Willow Lantern Court balanced revision" }, null);
            int index = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
            SessionState.SetInt(Session + ".previous", (int)Size.GetValue(View)); SessionState.SetInt(Session + ".added", index);
            SessionState.SetInt(Session + ".locale", GameLocale.Current); group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size }); Size.SetValue(View, index); View.Repaint();
            SessionState.SetBool(Session, true); deadline = EditorApplication.timeSinceStartup + 900; EditorApplication.update -= Tick; EditorApplication.update += Tick; EditorApplication.isPlaying = true;
        }
        static void Tick() { try { if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Original57 real screen capture timed out."); if (!EditorApplication.isPlaying || frame == Time.frameCount) return; frame = Time.frameCount; routine = routine ?? Capture(); if (!routine.MoveNext()) Finish(null); } catch (Exception e) { Finish(e); } }
        static IEnumerator Capture() {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) throw new InvalidOperationException("Actual graphics device required.");
            Application.runInBackground = true; QualitySettings.vSyncCount = 0; GameLocale.Select(0);
            string definition = File.ReadAllText(Path.Combine(Project, "Verification/Campaign/Chapter2Draft/C02_L057.json"));
            if (Hash(definition) != DefinitionSHA || Hash(File.ReadAllText(Path.Combine(Project, "Unity/Assets/HeartOfTheRain/M47/Data/Levels/C02_L057.json"))) != DefinitionSHA) throw new InvalidOperationException("Only Root's authorized original57 definition may be captured.");
            string replayJson = File.ReadAllText(Path.Combine(Review, "Native/CurrentReplays.json")); var routes = JsonUtility.FromJson<CampaignReplaySet>(replayJson).runs;
            var level = JsonUtility.FromJson<LevelData>(definition); if (routes.Length != 3 || !routes.Select(r => r.seed).OrderBy(n => n).SequenceEqual(new[] { level.tileSeed }.Concat(level.retryOpeningSeeds).OrderBy(n => n)) || routes.Any(r => r.level != 57 || r.expectedStatus != "Won")) throw new InvalidOperationException("Three exact original57 qualified routes required.");
            // Approved51-56 are passive bank entries. No later or historical57 definition is read.
            var levels = Enumerable.Range(51, 7).Select(n => JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Project, "Verification/Campaign/Chapter2Draft/C02_L" + n.ToString("D3") + ".json")))).ToArray();
            var game = (GameplayScreen)typeof(ChapterTwoDraftVerification).GetMethod("CreateDraftScreen", Hidden).Invoke(null, new object[] { levels, 57 });
            game.ManualPlaytestProtected = false; game.HintsEnabled = false; game.ReviewInputBlocked = true; game.DeferTerminalPresentation = true;
            var observer = game.gameObject.AddComponent<OriginalLevel57BalancedScreenObserver>(); observer.game = game; observer.report.definitionSHA256 = DefinitionSHA; observer.report.replaysSHA256 = Hash(replayJson);
            while (!observer.Idle || Screen.width != 720 || Screen.height != 1600) yield return null; yield return null; Application.targetFrameRate = 60;
            observer.Need(game.CurrentLevel == 57 && game.uiAssets.boards.levels.Length == 57, "Actual factory must expose57 only, with earlier levels passive.");
            var selectedRoutes = routes;
            observer.report.expectedClears = 3; observer.report.routeScope = "All three newly authored balanced57 routes; no revision B subset or historical replay credit";
            foreach (var route in selectedRoutes.OrderBy(r => r.seed == level.tileSeed ? 0 : 1).ThenBy(r => r.seed)) {
                observer.seed = route.seed; observer.action = -1; game.Load(56, (uint)route.seed, "original57_native_capture");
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
            observer.Need(observer.report.firstSourceOpeningSeen, "Selected actual later closed-to-open root/lamp stage was not sampled.");
            observer.Need(observer.report.rawEggFalls == 0 || observer.report.eggMovingSeen, "Native normal actions contained egg falls but no actual moving egg was sampled.");
            observer.Need(observer.report.clears == observer.report.expectedClears, "Selected full-route capture cohort incomplete.");
            observer.report.status = "PASS_ORIGINAL57_BALANCED_ACTUAL_GAMEPLAY_SCREEN"; observer.Save(); Debug.Log(observer.report.status + " checks=" + observer.report.checks);
        }
        static void Finish(Exception error) {
            EditorApplication.update -= Tick; SessionState.EraseBool(Session); var observer = UnityEngine.Object.FindFirstObjectByType<OriginalLevel57BalancedScreenObserver>();
            if (error != null) { if (observer) { observer.report.status = "FAIL_ORIGINAL57_BALANCED_ACTUAL_GAMEPLAY_SCREEN"; observer.report.error = error.ToString(); observer.Save(); } Debug.LogException(error); }
            try { Size.SetValue(View, SessionState.GetInt(Session + ".previous", 0)); Group().GetType().GetMethod("RemoveCustomSize").Invoke(Group(), new object[] { SessionState.GetInt(Session + ".added", 0) }); GameLocale.Select(SessionState.GetInt(Session + ".locale", 0)); } catch (Exception e) { Debug.LogWarning(e.Message); }
            EditorApplication.isPlaying = false; EditorApplication.delayCall += () => EditorApplication.Exit(error == null ? 0 : 1);
        }
    }
    public sealed class OriginalLevel57BalancedScreenObserver : MonoBehaviour {
        [Serializable] public sealed class CaptureFrame { public string name,scope,sha256,fingerprint; public int seed,action,requestedFrame,frame; public float phaseAge,capturePhaseAge; public string[] hudFamilies,hudTexts; }
        [Serializable] public sealed class HudWait { public string boundary; public int seed,action,frame,renderedFrame; public float clock; public bool currentNull,busy,pendingFlights; public string[] families,texts; public Goal[] modelGoals; }
        [Serializable] public sealed class Report {
            public string status="RUNNING_ORIGINAL57_BALANCED_ACTUAL_GAMEPLAY_SCREEN",error="",definitionSHA256,replaysSHA256;
            public string scope="Real Unity GameplayScreen, independently authored Willow Lantern Court balanced revision only. Sparse opening/first-source/motion/clear captures; no external level/reference reconstruction, human balance or device claim.";
            public string routeScope; public int expectedClears; public List<HudWait> hudWaits=new List<HudWait>();
            public int checks,sceneSamples,clears,rawEggFalls,eggId,eggSeed,eggAction; public float eggX,eggY,eggAge; public bool eggMovingSeen,firstSourceOpeningSeen;
            public string firstSourceSHA256,firstDoorSourceKind; public int firstSourceRainlightBefore,firstSourceRainlightAfter,firstDoorRootId,firstDoorSeed,firstDoorAction,firstDoorRawStepIndex,firstDoorRawDamageIndex,openingMatchRainlightBefore,openingMatchRainlightAfter; public float firstDoorLocalTime; public bool firstDoorNoLightCollection; public List<CaptureFrame> frames=new List<CaptureFrame>();
        }
        public GameplayScreen game; public int seed,action=-1; public Report report=new Report(); Exception fault; BoardStep firstSource; Piece firstDoorRoot;
        readonly Queue<(CaptureFrame row,Texture2D image)> pending=new Queue<(CaptureFrame,Texture2D)>(); readonly Queue<CaptureFrame> requests=new Queue<CaptureFrame>();
        readonly List<SpriteRenderer> sprites=new List<SpriteRenderer>(); readonly HashSet<int> eggIds=new HashSet<int>();
        static readonly FieldInfo Current=typeof(GameplayScreen).GetField("current",OriginalLevel57BalancedScreenCapture.Hidden),Presentation=typeof(GameplayScreen).GetField("presentation",OriginalLevel57BalancedScreenCapture.Hidden),Draws=typeof(BoardPresentation).GetField("drawBuffer",OriginalLevel57BalancedScreenCapture.Hidden),Root=typeof(GameplayScreen).GetField("root",OriginalLevel57BalancedScreenCapture.Hidden),Bank=typeof(GameplayScreen).GetField("bank",OriginalLevel57BalancedScreenCapture.Hidden);
        static readonly MethodInfo Position=typeof(GameplayScreen).GetMethod("Position",OriginalLevel57BalancedScreenCapture.Hidden);
        public bool Pending=>requests.Count>0||pending.Count>0;
        public bool Idle=>game&&game.InitializationComplete&&!game.Busy&&!game.VerificationStartupPending&&Current.GetValue(game)==null;
        public int lastRenderedFrame=-1;
        public bool GoalsArrived=>Idle&&!((BoardPresentation)Presentation.GetValue(game)).GoalFlightsPending(game.VerificationPlaybackClock);
        public void RecordHudWait(string boundary){var hud=game.GetComponent<GameplayHUD>();report.hudWaits.Add(new HudWait{boundary=boundary,seed=seed,action=action,frame=Time.frameCount,renderedFrame=lastRenderedFrame,clock=game.VerificationPlaybackClock,currentNull=Current.GetValue(game)==null,busy=game.Busy,pendingFlights=((BoardPresentation)Presentation.GetValue(game)).GoalFlightsPending(game.VerificationPlaybackClock),families=((string[])typeof(GameplayHUD).GetField("goalFamilies",OriginalLevel57BalancedScreenCapture.Hidden).GetValue(hud)).ToArray(),texts=((List<Text>)typeof(GameplayHUD).GetField("goalCounters",OriginalLevel57BalancedScreenCapture.Hidden).GetValue(hud)).Select(t=>t.text).ToArray(),modelGoals=game.Model.Snapshot().goals});}
        public void Need(bool good,string why){report.checks++;if(!good)throw new InvalidOperationException(why);}
        public void ThrowIfFaulted(){if(fault!=null)throw new InvalidOperationException("Original57 actual observer failed.",fault);}
        void Start(){game.ModelTurnAccepted+=Accepted;StartCoroutine(Readbacks());}
        DrawSprite[] Buffer()=>((IEnumerable<DrawSprite>)Draws.GetValue(Presentation.GetValue(game))).Select(d=>d.Copy()).ToArray();
        void Accepted(TurnResult turn){try{
            eggIds.Clear();foreach(var step in turn.steps)foreach(var m in step.motion.Where(m=>!m.spawned&&(m.fromX!=m.toX||m.fromY!=m.toY)))if(step.before.pieces.Any(p=>p.id==m.id&&p.family=="egg")){report.rawEggFalls++;eggIds.Add(m.id);}
            if(action==0){var opening=turn.steps.First(s=>s.kind=="match");report.openingMatchRainlightBefore=opening.before.goals.Single(g=>g.family=="rainlight").count;report.openingMatchRainlightAfter=opening.after.goals.Single(g=>g.family=="rainlight").count;Need(report.openingMatchRainlightBefore==12&&report.openingMatchRainlightAfter==12,"The balanced opening match must leave lights12?12; it need not touch any cabinet.");}
            if(firstSource==null){for(int index=0;index<turn.steps.Count;index++){var source=turn.steps[index];var openings=source.damage.Select((d,i)=>new{damage=d,ordinal=i}).Where(d=>d.damage.family=="cabinet"&&d.damage.beforeHP==5&&d.damage.afterHP==4).OrderBy(d=>d.damage.time).ThenBy(d=>d.ordinal).ToArray();if(openings.Length==0)continue;var selected=openings[0];var hit=selected.damage;firstSource=source;firstDoorRoot=source.before.pieces.Single(p=>p.id==hit.id&&p.family=="cabinet"&&p.IsAnchor).Copy();report.firstSourceSHA256=OriginalLevel57BalancedScreenCapture.Hash(JsonUtility.ToJson(source));report.firstDoorSourceKind=source.kind;report.firstDoorRootId=hit.id;report.firstDoorSeed=seed;report.firstDoorAction=action;report.firstDoorRawStepIndex=index;report.firstDoorRawDamageIndex=selected.ordinal;report.firstDoorLocalTime=hit.time;report.firstSourceRainlightBefore=source.before.goals.Single(g=>g.family=="rainlight").count;report.firstSourceRainlightAfter=source.after.goals.Single(g=>g.family=="rainlight").count;report.firstDoorNoLightCollection=!source.collections.Any(c=>c.family=="rainlight"&&c.x==hit.x&&c.y==hit.y&&Math.Abs(c.launch-(hit.time+.1f))<.0002f);Need(report.firstDoorNoLightCollection,"The selected closed5?open4 damage must not itself collect a bulb; later source credits are separate.");break;}}
        }catch(Exception e){fault=e;}}
        public void CheckOpening(){var b=game.Model;Need(game.CurrentLevel==57&&b.Level.id=="C02_L057"&&b.Level.columns==8&&b.Level.rows==9&&b.Active.Count==66&&b.Pieces.Count==66&&b.Turn==0&&b.Moves==23,"Original57 opening geometry/attempt differs.");Need(b.Pieces.Values.Count(p=>p.family=="gem")==30&&b.Pieces.Values.Count(p=>p.family=="cabinet")==12&&b.Pieces.Values.Count(p=>p.family=="cabinet"&&p.IsAnchor&&p.hp==5)==3&&b.Pieces.Values.Count(p=>p.family=="ghostbox")==8&&b.Pieces.Values.Count(p=>p.family=="egg")==16,"Original authored family counts differ.");Need(b.Goals.Count==3&&b.Goals["rainlight"]==12&&b.Goals["ghost"]==12&&b.Goals["egg"]==16,"Original authored goals differ.");Need(b.Level.initialTiles.All(t=>b.At(t.x,t.y)?.family=="gem"&&b.At(t.x,t.y).color==t.color)&&!b.Pieces.Values.Any(p=>p.family=="power"),"Original authored colors/start differ.");CheckScene();}
        void Actual(DrawSprite d){var sprite=((M46AtlasBank)Bank.GetValue(game)).Get(d);var at=(Vector3)Position.Invoke(game,new object[]{d.x,d.y});Need(sprite&&sprites.Count(s=>s.enabled&&s.color.a>.1f&&s.sprite&&s.sprite.texture==sprite.texture&&s.sprite.rect==sprite.rect&&s.sortingOrder==d.order&&Vector3.Distance(s.transform.localPosition,at)<.002f)==1,"Owned body/slot lacks one actual approved texture/rect/order/pose SpriteRenderer.");}
        bool Cabinet(DrawSprite[] all,Piece p,int hp,int mask){var body=all.Where(d=>d.bank=="body"&&d.pieceId==p.id&&d.alpha>.1f).ToArray();var frame=body.Where(d=>d.key==(hp==5?"cabinetClosed431":"cabinetFrame431")).ToArray();var lights=body.Where(d=>d.key=="cabinetLight431").ToArray();if(frame.Length!=1||lights.Length!=(hp==5?0:BoardModel.CabinetLights431(mask)))return false;Need(lights.Select(d=>d.atlas).Distinct().Count()==lights.Length,"Cabinet slots must be unique.");Need(frame[0].masked&&frame[0].order==10&&Math.Abs(frame[0].x-p.x-.5f)<.001f&&Math.Abs(frame[0].y-p.y-.5f)<.001f,"Cabinet body must own its exact four-cell root center.");foreach(var d in frame.Concat(lights))Actual(d);foreach(var d in lights){Need(d.atlas>=0&&d.atlas<4&&(mask&(1<<d.atlas))!=0&&d.order==12&&d.masked,"Cabinet slot mask/order differs.");var tint=BoardPresentation.CabinetTint431(BoardModel.CabinetColor431(d.atlas));Need(Math.Abs(d.x-(p.x+.5f+(d.atlas%2==0?-.25f:.25f)))<.001f&&Math.Abs(d.y-(p.y+.5f+(d.atlas<2?.16f:-.38f)))<.001f&&Math.Abs(d.red-tint.r)<.001f&&Math.Abs(d.green-tint.g)<.001f&&Math.Abs(d.blue-tint.b)<.001f,"Cabinet colored slot geometry/tint differs.");}return true;}
        public void CheckScene(){var b=game.Model;b.Validate();var checkpoint=JsonUtility.ToJson(b.Checkpoint());Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(b.Level,JsonUtility.FromJson<BoardCheckpoint>(checkpoint)).Checkpoint())==checkpoint,"Actual checkpoint/IDs/RNG roundtrip differs.");Need(b.Pieces.Values.Where(p=>p.family=="gem").All(p=>new[]{1,2,4,5}.Contains(p.color)),"Reserved regular colors reappeared.");game.GetComponentsInChildren(false,sprites);var all=Buffer();foreach(var p in b.Pieces.Values.Where(p=>p.family=="gem"||p.family=="egg"||p.family=="ghostbox")){var owned=all.Where(d=>d.pieceId==p.id&&d.order==10&&d.alpha>.1f).ToArray();Need(owned.Length==1,"Stable piece must own one draw.");Actual(owned[0]);}foreach(var p in b.Pieces.Values.Where(p=>p.family=="cabinet"&&p.IsAnchor))Need(Cabinet(all,p,p.hp,p.color),"Actual stable cabinet stage differs.");
            var hud=game.GetComponent<GameplayHUD>();var families=(string[])typeof(GameplayHUD).GetField("goalFamilies",OriginalLevel57BalancedScreenCapture.Hidden).GetValue(hud);var counters=(List<Text>)typeof(GameplayHUD).GetField("goalCounters",OriginalLevel57BalancedScreenCapture.Hidden).GetValue(hud);Need(families.Length==3&&families.Distinct().Count()==3&&families.OrderBy(n=>n).SequenceEqual(b.Goals.Keys.OrderBy(n=>n))&&counters.Count==3,"Actual named HUD families differ.");for(int i=0;i<3;i++)Need(counters[i].text==(b.Goals[families[i]]==0?"\u2713":b.Goals[families[i]].ToString()),"Actual named HUD counter differs seed="+seed+" action="+action+" family="+families[i]+" actual="+counters[i].text+" expected="+b.Goals[families[i]]+" clock="+game.VerificationPlaybackClock+" pendingFlights="+((BoardPresentation)Presentation.GetValue(game)).GoalFlightsPending(game.VerificationPlaybackClock));var moves=(Text)typeof(GameplayHUD).GetField("moves",OriginalLevel57BalancedScreenCapture.Hidden).GetValue(hud);Need(moves.text==b.Moves.ToString(),"Actual moves HUD differs.");var camera=(Camera)typeof(GameplayScreen).GetField("view",OriginalLevel57BalancedScreenCapture.Hidden).GetValue(game);var root=(Transform)Root.GetValue(game);foreach(var c in b.Level.activeCells){var at=camera.WorldToScreenPoint(root.TransformPoint((Vector3)Position.Invoke(game,new object[]{(float)c.x,(float)c.y})));Need(at.z>0&&at.x>0&&at.x<Screen.width&&at.y>0&&at.y<Screen.height,"Active-cell center escaped actual viewport.");}Need(sprites.Where(s=>s.enabled&&s.sprite&&s.color.a>.1f).All(s=>s.sharedMaterial&&s.sharedMaterial.shader&&s.sharedMaterial.shader.isSupported&&s.sharedMaterial.shader.name!="Hidden/InternalErrorShader"),"Actual supported sprite materials required.");report.sceneSamples++;}
        void LateUpdate(){if(!game||!game.InitializationComplete||fault!=null)return;lastRenderedFrame=Time.frameCount;if(action<0)return;try{var current=(BoardStep)Current.GetValue(game);if(current==null)return;game.GetComponentsInChildren(false,sprites);var all=Buffer();if(!report.firstSourceOpeningSeen&&firstSource!=null&&firstDoorRoot!=null&&seed==report.firstDoorSeed&&action==report.firstDoorAction&&ContainsSource(current,firstSource)){if(Cabinet(all,firstDoorRoot,4,15)){report.firstSourceOpeningSeen=true;Request("Seed"+seed+"_FirstCabinetDoorTransition","selected_own_raw_closed5_to_open4_root_lamps_transition_overall_source_may_collect_later_bulbs");}}
            if(!report.eggMovingSeen)foreach(var m in current.motion.Where(m=>!m.spawned&&eggIds.Contains(m.id))){float age=game.VerificationPlaybackAge;if(!TileFall.Moving(m,age))continue;TileFall.Position(m,age,out float x,out float y);var d=all.SingleOrDefault(q=>q.pieceId==m.id&&q.order==10&&q.alpha>.1f);if(d==null||Math.Abs(d.x-x)>.015f||Math.Abs(d.y-y)>.015f||Math.Abs(x-Mathf.Round(x))<.12f&&Math.Abs(y-Mathf.Round(y))<.12f)continue;Actual(d);report.eggMovingSeen=true;report.eggId=m.id;report.eggSeed=seed;report.eggAction=action;report.eggX=x;report.eggY=y;report.eggAge=age;Request("Seed"+seed+"_MovingEgg_"+m.id,"actual_own_ID_compiled_motion_not_a_settled_endpoint");break;}
        }catch(Exception e){fault=e;}}
        static bool ContainsSource(BoardStep candidate,BoardStep source){if(candidate.kind==source.kind&&OriginalLevel57BalancedScreenCapture.Hash(JsonUtility.ToJson(candidate.before))==OriginalLevel57BalancedScreenCapture.Hash(JsonUtility.ToJson(source.before))&&OriginalLevel57BalancedScreenCapture.Hash(JsonUtility.ToJson(candidate.after))==OriginalLevel57BalancedScreenCapture.Hash(JsonUtility.ToJson(source.after)))return true;return (candidate.playbackTracks??new List<PlaybackTrack>()).Any(t=>ContainsSource(t.step,source));}
        public void Request(string name,string scope){var hud=game.GetComponent<GameplayHUD>();requests.Enqueue(new CaptureFrame{name=name,scope=scope,seed=seed,action=action,requestedFrame=Time.frameCount,phaseAge=game.VerificationPlaybackAge,fingerprint=CampaignReplayRules.Fingerprint(game.Model),hudFamilies=((string[])typeof(GameplayHUD).GetField("goalFamilies",OriginalLevel57BalancedScreenCapture.Hidden).GetValue(hud)).ToArray(),hudTexts=((List<Text>)typeof(GameplayHUD).GetField("goalCounters",OriginalLevel57BalancedScreenCapture.Hidden).GetValue(hud)).Select(t=>t.text).ToArray()});}
        IEnumerator Readbacks(){while(true){yield return new WaitForEndOfFrame();while(requests.Count>0){var row=requests.Dequeue();row.frame=Time.frameCount;row.capturePhaseAge=game.VerificationPlaybackAge;pending.Enqueue((row,ScreenCapture.CaptureScreenshotAsTexture()));}if(!Idle)continue;while(pending.Count>0){var shot=pending.Dequeue();try{byte[] bytes=shot.image.EncodeToPNG();File.WriteAllBytes(Path.Combine(OriginalLevel57BalancedScreenCapture.Output,shot.row.name+".png"),bytes);using(var h=SHA256.Create())shot.row.sha256=BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();report.frames.Add(shot.row);}finally{Destroy(shot.image);}}}}
        public void Save(){File.WriteAllText(Path.Combine(OriginalLevel57BalancedScreenCapture.Output,"Verification.json"),JsonUtility.ToJson(report,true));}
    }
}
#endif
