#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using HeartOfTheRain.App.Profile;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
namespace HeartOfTheRain.Verification {
    public static class ChapterTwoAndroid68ABuild {
        const string Package="com.hotr.chaptertwo20261123",Review="Assets/HeartOfTheRain/Verification/ChapterTwoAndroid20261124/Level68",Scene=Review+"/Level068Review.unity",Key="E:/HOTR_BuildTemp/ChapterTwo20261123/qa-debug.keystore";
        [Serializable] sealed class Result {
            public string status="FAIL_LEVEL68_QA_PLAYER_EXPORT",error="",unity,generatedProject,revision=ChapterTwoAndroid68AProbe.Revision,package=Package;
            public string scriptingBackend="Mono", architecture="armeabi-v7a", graphicsApi="OpenGLES3";
            public string scope="Qualified isolated Unity6 diagnostic export of canonical2022 sources. Level 68 preflight and Mono/ARMv7 Gradle-project generation only; no APK packaging, Android/player or owner-approval claim.";
            public int versionCode=38,allowedLevel=68,levels=100,errors,warnings,loggedErrors;
        }
        [Serializable] sealed class Preflight {
            public string status, definitionSHA256, routesSHA256, terminal, scope;
            public int checks, actions, seed, budget;
        }
        static void ValidateRoute(GameplayUIAssets ui, TextAsset routes, string output) {
            if (!ui || !ui.boards || ui.boards.levels.Length < 68 || !routes)
                throw new InvalidOperationException("The current level and native replay are required.");
            var definition = ui.boards.levels[67];
            var level = JsonUtility.FromJson<LevelData>(definition.text);
            var cohort = ChapterTwoAndroid68AProbe.ValidatedRoutes(level, routes);
            int checks = 0;
            void Need(bool good, string reason) {
                checks++;
                if (!good) throw new InvalidOperationException(reason);
            }
            Need(level.id == "C02_L068" && level.globalLevel == 68, "Wrong catalog level.");
            Need(level.initialPowerUps.Length == 0, "An authored starter was not expected.");
            Need(level.fallingEggs && level.cabinetColorVersion == 1 && level.floorTransportVersion == 3 &&
                 level.activeCells.Length == 74 && level.initialTiles.Length == 12 && level.movesProposal == 19 &&
                 level.coveredFloorCells.Length == 4 && level.spawnPoints.Count(p => p.y < level.rows - 1) == 2,
                 "The pinned Egg, cabinet and split-port Rainwater board differs.");
            using (var bank = new M46AtlasBank(ui.boards)) {
                foreach (var art in new[] {
                    ("egg_1", "HOTR_Level41/Egg_Intact"),
                    ("cabinetClosed431", "HOTR_GameplayR2/Obstacles/Obstacle_Cabinet_Closed"),
                    ("cabinetFrame431", "HOTR_GameplayR2/Obstacles/Obstacle_Cabinet_OpenEmpty"),
                    ("cabinetLight431", "HOTR_GameplayR2/Obstacles/Obstacle_Rainlight_Child")
                }) {
                    var texture = Resources.Load<Texture2D>(art.Item2);
                    var worldSprite = bank.Get(new DrawSprite { bank = "body", key = art.Item1 });
                    Need(texture && worldSprite && worldSprite.texture == texture &&
                         worldSprite.rect == new Rect(0, 0, texture.width, texture.height),
                         "The imported Android world texture differs for " + art.Item1);
                }
            }
            foreach (var route in cohort) {
                var board = new BoardModel(level, (uint)route.seed);
                foreach (var move in route.actions) {
                    int moves = board.Moves;
                    Need(CampaignReplayRules.Apply(board, move, out var turn, out string reason), reason);
                    Need(turn.steps.SelectMany(step => step.motion).Where(m => m.spawned)
                        .All(m => ChapterTwoAndroid68AProbe.UsesAuthoredPort(level, m)),
                        "A replay used an incorrect refill entrance or destination.");
                    board.Validate();
                    Need(board.Moves == moves - 1, "A replay action must cost one move.");
                    var cp = board.Checkpoint();
                    Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level, cp).Checkpoint()) == JsonUtility.ToJson(cp),
                        "Checkpoint identity or RNG differs after restore.");
                }
                Need(board.Status == "Won" && board.Goals.Values.All(n => n == 0), "Replay did not clear all targets.");
            }
            var report = new Preflight {
                status = "PASS_LEVEL68_PROBE_PREFLIGHT", checks = checks, actions = cohort.Sum(r => r.actions.Length),
                seed = cohort[0].seed, budget = level.movesProposal, definitionSHA256 = ProfileJson.Hash(definition.text),
                routesSHA256 = ProfileJson.Hash(routes.text), terminal = cohort[0].actions.Last().after,
                scope = "Unity6 Android-target Editor validation of all three Level 68 routes, checkpoint round trips, and world sprite resource identity."
            };
            File.WriteAllText(Path.Combine(output, "ProbePreflight.json"), JsonUtility.ToJson(report,true));
        }
        public static bool IsReviewBuild(BuildReport report)=>Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_ANDROID_BUILD")=="1"&&report!=null&&report.summary.platform==BuildTarget.Android&&(report.summary.options&BuildOptions.Development)!=0&&(report.summary.options&BuildOptions.AllowDebugging)==0&&PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)==Package&&PlayerSettings.Android.bundleVersionCode==38&&PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android)==ScriptingImplementation.Mono2x&&PlayerSettings.Android.targetArchitectures==AndroidArchitecture.ARMv7&&PlayerSettings.Android.useCustomKeystore&&PlayerSettings.Android.keystoreName==Key&&PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android)=="HOTR_INTERNAL_LEVEL_PREVIEW264"&&EditorBuildSettings.scenes.Count(s=>s.enabled)==1&&EditorBuildSettings.scenes.Single(s=>s.enabled).path==Scene;
        public static void Run() {
            string output=Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_ANDROID_OUTPUT"),generated=Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_ANDROID_GENERATED");var result=new Result{unity=Application.unityVersion,generatedProject=generated};int exit=1;
            Application.LogCallback log=(message,stack,type)=>{if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)result.loggedErrors++;};Application.logMessageReceived+=log;
            try {
                if(Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_ANDROID_BUILD")!="1"||Application.unityVersion!="6000.3.27f1"||Path.GetFullPath(Application.dataPath)!=@"E:\HOTR_BuildTemp\ChapterTwo20261123\Game\Assets"||string.IsNullOrEmpty(output)||string.IsNullOrEmpty(generated)||!Path.GetFullPath(generated).StartsWith(@"E:\HOTR_BuildTemp\ChapterTwo20261123\Build068",StringComparison.OrdinalIgnoreCase)||Directory.Exists(generated))throw new InvalidOperationException("Explicit fresh Level 68 export in the qualified isolated E: projection required.");
                var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
                var routes=AssetDatabase.LoadAssetAtPath<TextAsset>(Review+"/CheckedRoutes.json");
                ValidateRoute(ui, routes, output);
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var probe=new GameObject("Isolated Level 68 review").AddComponent<ChapterTwoAndroid68AProbe>();
                probe.uiAssets=ui;
                probe.checkedRoutes=routes;
                EditorSceneManager.SaveScene(scene,Scene);
                if(result.loggedErrors!=0)throw new InvalidOperationException("Probe construction logged a Unity error.");
                EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,Package);PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android,"HOTR_INTERNAL_LEVEL_PREVIEW264");PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.Mono2x);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARMv7;PlayerSettings.Android.minSdkVersion=(AndroidSdkVersions)26;PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)36;
                PlayerSettings.Android.useCustomKeystore=true;PlayerSettings.Android.keystoreName=Key;PlayerSettings.Android.keystorePass="android";PlayerSettings.Android.keyaliasName="androiddebugkey";PlayerSettings.Android.keyaliasPass="android";PlayerSettings.Android.bundleVersionCode=38;PlayerSettings.bundleVersion="0.9.182-level68a-mono-qa";PlayerSettings.productName="Golden Heart Level68 Bronze Trellis QA";PlayerSettings.companyName="HeartRainChapterTwoQA";HeartOfTheRain.App.Editor.PortraitBuildPolicy.Configure();
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
                EditorUserBuildSettings.buildAppBundle=false;EditorUserBuildSettings.development=true;EditorUserBuildSettings.allowDebugging=false;EditorUserBuildSettings.exportAsGoogleAndroidProject=true;
                string tools=Path.Combine(EditorApplication.applicationContentsPath,"PlaybackEngines/AndroidPlayer");
                foreach(var property in typeof(AndroidExternalToolsSettings).GetProperties(System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static).Where(p=>p.CanWrite&&p.PropertyType==typeof(bool)&&new[]{"sdkUseEmbedded","ndkUseEmbedded","jdkUseEmbedded","gradleUseEmbedded"}.Contains(p.Name)))property.SetValue(null,false);
                AndroidExternalToolsSettings.sdkRootPath=Path.Combine(tools,"SDK");AndroidExternalToolsSettings.ndkRootPath=Path.Combine(tools,"NDK");AndroidExternalToolsSettings.jdkRootPath=Path.Combine(tools,"OpenJDK");var gradle=typeof(AndroidExternalToolsSettings).GetProperty("gradlePath",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static);if(gradle!=null&&gradle.CanWrite)gradle.SetValue(null,Path.Combine(tools,"Tools/gradle"));
                AssetDatabase.SaveAssets();var build=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Scene},locationPathName=generated,target=BuildTarget.Android,options=BuildOptions.Development|BuildOptions.AcceptExternalModificationsToPlayer});result.errors=(int)build.summary.totalErrors;result.warnings=(int)build.summary.totalWarnings;
                if(build.summary.result!=BuildResult.Succeeded||result.errors!=0||result.loggedErrors!=0||!File.Exists(Path.Combine(generated,"launcher/build.gradle"))||!File.Exists(Path.Combine(generated,"unityLibrary/src/main/AndroidManifest.xml")))throw new InvalidOperationException("Level 68 Mono/ARMv7 Gradle export or Unity error audit failed.");
                result.status="PASS_LEVEL68_QA_PLAYER_EXPORT";exit=0;
            }catch(Exception error){result.error=error.ToString();Debug.LogException(error);}finally{Application.logMessageReceived-=log;Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"UnityExportReceipt.json"),JsonUtility.ToJson(result,true));}EditorApplication.Exit(exit);
        }
    }
}
#endif
