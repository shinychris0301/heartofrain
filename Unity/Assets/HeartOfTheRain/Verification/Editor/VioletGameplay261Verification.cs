#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.App.Profile;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification {
    // Isolated candidate through the actual GameplayScreen, never a live level edit.
    [InitializeOnLoad] public static class VioletGameplay261Verification {
        const string Key="HOTR.VioletGameplay261.Native";
        static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        [Serializable] sealed class Report {
            public string status="INCOMPLETE",error="";
            public string scope="Native Unity Editor Play Mode on isolated Level 7 candidate; no Android or full reference-rule parity claim.";
            public int openingViolets,afterViolets,afterMoves,afterGems;
            public bool objectiveUsesVioletArt,liveLevelIntact;
            public string[] captures;
        }
        static Report report;static GameplayScreen game;static string output;static double deadline;
        static bool launched,swapped,reloaded,witnessed,done;
        static VioletGameplay261Verification(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
        public static void Run(){SessionState.SetBool(Key,true);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EditorApplication.update-=Tick;EditorApplication.update+=Tick;EditorApplication.isPlaying=true;}
        static T Field<T>(object target,string name)=>(T)target.GetType().GetField(name,Private).GetValue(target);
        static void Check(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
        static LevelData Candidate(){
            var source=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L007_VioletCandidate_R1.json");
            Check(source!=null,"Candidate JSON missing");return JsonUtility.FromJson<LevelData>(source.text);
        }
        static void Capture(string name,int width,int height){
            var camera=Field<Camera>(game,"view");var previous=camera.targetTexture;var oldSize=camera.orthographicSize;
            var active=RenderTexture.active;var target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);Texture2D pixels=null;
            try {
                camera.orthographicSize=10.7f*height/(2f*width);camera.targetTexture=target;camera.Render();
                RenderTexture.active=target;pixels=new Texture2D(width,height,TextureFormat.RGBA32,false);
                pixels.ReadPixels(new Rect(0,0,width,height),0,0);pixels.Apply();
                File.WriteAllBytes(Path.Combine(output,name),pixels.EncodeToPNG());
            }finally{
                camera.targetTexture=previous;camera.orthographicSize=oldSize;RenderTexture.active=active;
                if(pixels)UnityEngine.Object.Destroy(pixels);target.Release();UnityEngine.Object.Destroy(target);
            }
        }
        static void Tick(){try {
            if(done||!EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            if(!launched){
                launched=true;report=new Report();output=Environment.GetEnvironmentVariable("HOTR_VIOLET261_OUT");
                Check(!string.IsNullOrEmpty(output),"Explicit E: output required");Directory.CreateDirectory(output);
                deadline=EditorApplication.timeSinceStartup+30;
                var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
                Check(ui!=null,"M48 gameplay UI missing");
                game=new GameObject("Isolated Violet gameplay261").AddComponent<GameplayScreen>();
                game.uiAssets=ui;game.initialLevel=7;game.VerificationLevelOverride=Candidate();
                game.showLevelIntro=false;game.HintsEnabled=false;game.DeferTerminalPresentation=true;game.VerificationSkipWarmup=true;
                return;
            }
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Violet playback timed out: busy="+game.Busy+" ready="+game.InitializationComplete+" startup="+game.VerificationStartupPending+" status="+game.Model.Status+" phase="+game.VerificationPlaybackKind+" moves="+game.Model.Moves+" goal="+game.Model.Goals["violet"]+" powerError="+game.StartingPowerError);
            if(swapped&&!witnessed&&game.VerificationStartupPending){
                var camera=Field<Camera>(game,"view");var old=camera.targetTexture;
                var target=new RenderTexture(32,32,16);
                try {
                    typeof(GameplayScreen).GetMethod("Render",Private).Invoke(game,null);
                    camera.targetTexture=target;camera.Render();witnessed=true;
                }finally{camera.targetTexture=old;target.Release();UnityEngine.Object.Destroy(target);}
            }
            if(!game||!game.CanAct)return;
            if(reloaded){
                report.liveLevelIntact=!game.Model.Goals.ContainsKey("violet");
                Check(report.liveLevelIntact,"Violet candidate leaked into live Level 7");Finish(null);return;
            }
            if(!swapped){
                report.openingViolets=game.Model.Goals["violet"];
                Check(report.openingViolets==63&&game.Model.Moves==30,"Opening HUD/model state changed");
                var hud=game.GetComponent<GameplayHUD>();
                var icons=Field<List<GameObject>>(hud,"goalObjects");
                var art=game.uiAssets.Get("violet_1");
                report.objectiveUsesVioletArt=icons.Count==1&&icons[0].GetComponentsInChildren<Image>().Any(i=>i.sprite==art);
                Check(report.objectiveUsesVioletArt,"Violet objective art is missing");
                Capture("Violet_Opening_360x640.png",360,640);Capture("Violet_Opening_390x844.png",390,844);
                typeof(GameplayScreen).GetMethod("PlayerSwap",Private).Invoke(game,new object[]{5,2,5,1});swapped=true;return;
            }
            report.afterViolets=game.Model.Goals["violet"];report.afterMoves=game.Model.Moves;
            report.afterGems=game.Model.Pieces.Values.Count(p=>p.family=="gem");
            Check(report.afterViolets==60&&report.afterMoves==29&&game.Model.Pieces.Count==90,"First-turn render/model result differs");
            Capture("Violet_AfterFirstTurn_360x640.png",360,640);Capture("Violet_AfterFirstTurn_390x844.png",390,844);
            report.captures=new[]{"Violet_Opening_360x640.png","Violet_Opening_390x844.png","Violet_AfterFirstTurn_360x640.png","Violet_AfterFirstTurn_390x844.png"};
            var archived=Resources.Load<TextAsset>("HOTR_LegacyLevels265/C01_L007");
            Check(archived!=null,"Archived Level 7 missing");
            game.VerificationLevelOverride=null;
            game.RestoredLevelConfiguration=VersionedLevel117.Resolve(game.uiAssets.boards,7,ProfileJson.Hash(archived.text));
            game.RestoredLevelGraphics=VersionedLevel117.ResolveGraphics(game.uiAssets.boards,7,ProfileJson.Hash(archived.text));
            game.Load(6);reloaded=true;
        }catch(Exception error){Finish(error.ToString());}}
        static void Finish(string error){
            if(done)return;done=true;if(report==null)report=new Report();report.error=error??"";
            report.status=error==null?"PASS_VIOLET_GAMEPLAY261":"FAIL_VIOLET_GAMEPLAY261";
            if(!string.IsNullOrEmpty(output)){
                Directory.CreateDirectory(output);
                File.WriteAllText(Path.Combine(output,"VioletGameplay_Checks.json"),JsonUtility.ToJson(report,true));
            }
            EditorApplication.update-=Tick;SessionState.EraseBool(Key);EditorApplication.isPlaying=false;
            EditorApplication.delayCall+=()=>EditorApplication.Exit(error==null?0:1);
        }
    }
}
#endif
