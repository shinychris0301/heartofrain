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
    [InitializeOnLoad] public static class OriginalLevel58PlacementCapture {
        internal const string Project = @"E:\Projects\Heart_of_the_Rain";
        internal const string DefinitionSHA = "7732987bac85cc891dbbe46d99b28728a40f399779abd6761e06da00bc386b82";
        internal const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;
        const string Session = "HOTR.Original58Placement.Screen";
        static IEnumerator routine; static double deadline; static int frame = -1;
        internal static string Review => Path.Combine(Project, "Verification/Campaign/Chapter2Draft/Level058DeviceReview");
        public static string Output => Environment.GetEnvironmentVariable("HOTR_ORIGINAL58_PLACEMENT_OUTPUT") ?? Path.Combine(Review, "PlacementPreview/ActualOpening");
        static object Group() => typeof(ChapterTwoDraftVerification).GetMethod("CaptureResolutionGroup", Hidden).Invoke(null, null);
        static EditorWindow View => (EditorWindow)typeof(ChapterTwoDraftVerification).GetProperty("CaptureView", Hidden).GetValue(null);
        static PropertyInfo Size => View.GetType().GetProperty("selectedSizeIndex", Hidden | BindingFlags.Public);
        static OriginalLevel58PlacementCapture() { if (SessionState.GetBool(Session, false)) { deadline = EditorApplication.timeSinceStartup + 900; EditorApplication.update += Tick; } }
        internal static string Hash(string value) { using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant(); }
        public static void Run() {
            if (!Application.isBatchMode || Application.unityVersion != "2022.3.62f3") throw new InvalidOperationException("Canonical Unity2022 graphics batch required.");
            if (!Path.GetPathRoot(Path.GetFullPath(Output)).Equals(@"E:\", StringComparison.OrdinalIgnoreCase) || File.Exists(Path.Combine(Output, "Verification.json"))) throw new InvalidOperationException("Fresh E: capture output required.");
            Directory.CreateDirectory(Output); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var group = Group(); var editor = typeof(Editor).Assembly;
            var size = Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"), BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null,
                new object[] { Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), 720, 1600, "Mirror Basin placement preview" }, null);
            int index = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
            SessionState.SetInt(Session + ".previous", (int)Size.GetValue(View)); SessionState.SetInt(Session + ".added", index);
            SessionState.SetInt(Session + ".locale", GameLocale.Current); group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size }); Size.SetValue(View, index); View.Repaint();
            SessionState.SetBool(Session, true); deadline = EditorApplication.timeSinceStartup + 900; EditorApplication.update -= Tick; EditorApplication.update += Tick; EditorApplication.isPlaying = true;
        }
        static void Tick() { try { if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Original57 real screen capture timed out."); if (!EditorApplication.isPlaying || frame == Time.frameCount) return; frame = Time.frameCount; routine = routine ?? Capture(); if (!routine.MoveNext()) Finish(null); } catch (Exception e) { Finish(e); } }
        static IEnumerator Capture() {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) throw new InvalidOperationException("Actual graphics device required.");
            Application.runInBackground=true;QualitySettings.vSyncCount=0;GameLocale.Select(0);
            string draft=File.ReadAllText(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L058.json"));
            if(Hash(draft)!=DefinitionSHA||Hash(File.ReadAllText(Path.Combine(Project,"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C02_L058.json")))!=DefinitionSHA)throw new InvalidOperationException("Current untouched Mirror Basin definition required.");
            var level=JsonUtility.FromJson<LevelData>(draft);
            var levels=Enumerable.Range(51,8).Select(n=>JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L"+n.ToString("D3")+".json")))).ToArray();
            var game=(GameplayScreen)typeof(ChapterTwoDraftVerification).GetMethod("CreateDraftScreen",Hidden).Invoke(null,new object[]{levels,58});
            game.ManualPlaytestProtected=false;game.HintsEnabled=false;game.ReviewInputBlocked=true;game.DeferTerminalPresentation=true;
            while(!game.InitializationComplete||game.Busy||Screen.width!=720||Screen.height!=1600)yield return null;
            yield return null;yield return null;yield return null;
            var b=game.Model;b.Validate();if(game.CurrentLevel!=58||b.Level.id!=level.id||b.Turn!=0||b.Moves!=level.movesProposal||CampaignReplayRules.Fingerprint(b)!=CampaignReplayRules.Fingerprint(new BoardModel(level,(uint)level.tileSeed)))throw new InvalidOperationException("Actual untouched opening differs from authored data.");
            if(b.Active.Count!=level.activeCells.Length||b.Pieces.Values.Count(p=>p.family=="gem")!=level.initialTiles.Length||b.Pieces.Values.Count(p=>p.family=="crate")!=level.obstacles.Count(o=>o.family=="crate")||b.Pieces.Values.Count(p=>p.family=="emerald")!=level.obstacles.Where(o=>o.family=="emerald").Sum(o=>o.hp)||b.CoveredFloor.Count!=level.coveredFloorCells.Length)throw new InvalidOperationException("Actual authored family or floor placement counts differ.");
            var hud=game.GetComponent<GameplayHUD>();var families=(string[])typeof(GameplayHUD).GetField("goalFamilies",Hidden).GetValue(hud);var texts=((List<Text>)typeof(GameplayHUD).GetField("goalCounters",Hidden).GetValue(hud)).Select(t=>t.text).ToArray();
            if(!families.OrderBy(x=>x).SequenceEqual(b.Goals.Keys.OrderBy(x=>x))||families.Select((x,i)=>texts[i]==b.Goals[x].ToString()).Any(ok=>!ok))throw new InvalidOperationException("Actual opening named HUD differs.");
            var meshes=game.GetComponentsInChildren<MeshRenderer>(true);if(!meshes.Any(m=>m.gameObject.activeInHierarchy&&m.name.Contains("emeraldRod417"))||!meshes.Any(m=>m.gameObject.activeInHierarchy&&m.name.Contains("emeraldSleeve419"))||!meshes.Any(m=>m.name=="Connected floor region"&&m.GetComponent<MeshFilter>().sharedMesh.vertexCount==b.CoveredFloor.Count*4))throw new InvalidOperationException("Actual emerald/floor meshes missing.");
            var o=game.gameObject.AddComponent<OriginalLevel58PlacementObserver>();o.report.definitionSHA256=DefinitionSHA;o.report.unity=Application.unityVersion;o.report.fingerprint=CampaignReplayRules.Fingerprint(b);o.report.opening=b.Snapshot();o.report.hudFamilies=families;o.report.hudTexts=texts;o.report.width=Screen.width;o.report.height=Screen.height;
            while(!o.done)yield return null;o.report.status="PASS_CURRENT_MIRROR_BASIN_ACTUAL_OPENING_PREVIEW";o.Save();Debug.Log(o.report.status);
        }
        static void Finish(Exception error) {
            EditorApplication.update-=Tick;SessionState.EraseBool(Session);var o=UnityEngine.Object.FindFirstObjectByType<OriginalLevel58PlacementObserver>();
            if(error!=null){if(o){o.report.status="FAIL_MIRROR_BASIN_OPENING_PREVIEW";o.report.error=error.ToString();o.Save();}Debug.LogException(error);}
            try{Size.SetValue(View,SessionState.GetInt(Session+".previous",0));Group().GetType().GetMethod("RemoveCustomSize").Invoke(Group(),new object[]{SessionState.GetInt(Session+".added",0)});GameLocale.Select(SessionState.GetInt(Session+".locale",0));}catch(Exception e){Debug.LogWarning(e.Message);}
            EditorApplication.isPlaying=false;EditorApplication.delayCall+=()=>EditorApplication.Exit(error==null?0:1);
        }
    }
    public sealed class OriginalLevel58PlacementObserver:MonoBehaviour {
        [Serializable] public class Report {public string status="RUNNING",error="",scope="One actual graphics GameplayScreen opening of untouched current Mirror Basin. No solve, input, balance, device or owner approval claim.",definitionSHA256,unity,fingerprint,pngSHA256;public int width,height,frame;public BoardSnapshot opening;public string[] hudFamilies,hudTexts;}
        public Report report=new Report();public bool done;
        IEnumerator Start(){yield return new WaitForEndOfFrame();var image=ScreenCapture.CaptureScreenshotAsTexture();try{var bytes=image.EncodeToPNG();File.WriteAllBytes(Path.Combine(OriginalLevel58PlacementCapture.Output,"Level58.png"),bytes);using(var hash=SHA256.Create())report.pngSHA256=BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();report.frame=Time.frameCount;done=true;}finally{Destroy(image);}}
        public void Save(){File.WriteAllText(Path.Combine(OriginalLevel58PlacementCapture.Output,"Verification.json"),JsonUtility.ToJson(report,true));}
    }
}
#endif
