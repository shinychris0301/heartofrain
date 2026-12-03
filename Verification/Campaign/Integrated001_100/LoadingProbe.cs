#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static partial class ChapterTwoDraftVerification {
        [Serializable] sealed class OpeningTime {public long seed;public int milliseconds;public string fingerprint;public bool acceptedMove;}
        [Serializable] sealed class OpeningProbe {public string status="RUNNING";public List<OpeningTime> openings=new List<OpeningTime>();}
        [InitializeOnLoadMethod] static void RestoreLoadingProbe(){
            if(SessionState.GetBool(CaptureKey,false)&&Environment.GetEnvironmentVariable("HOTR_LOADING_SEED_PROBE")=="361")capture=ProbeOpeningTime();
        }
        public static void RunLoadingSeedProbe(){capture=ProbeOpeningTime();CaptureOpenings();}
        static IEnumerator ProbeOpeningTime(){
            var report=new OpeningProbe();
            uint cancelled=uint.Parse(Environment.GetEnvironmentVariable("HOTR_LOADING_CANCELLED_SEED"));
            uint retry=uint.Parse(Environment.GetEnvironmentVariable("HOTR_LOADING_RETRY_SEED"));
            var data=AssetDatabase.LoadAssetAtPath<PreLevelAssets>(PreLevelAsset);
            foreach(uint seed in new[]{cancelled,retry,cancelled}){
                yield return null;
                var unload=Resources.UnloadUnusedAssets();while(!unload.isDone)yield return null;
                double began=EditorApplication.timeSinceStartup;
                var go=new GameObject("Level 55 Android launch reproduction");
                var game=go.AddComponent<GameplayScreen>();game.uiAssets=data.gameplay;game.initialLevel=55;game.initialSeed=seed;game.showLevelIntro=false;game.pendingStartingPowers=Array.Empty<int>();
                while(!game.InitializationComplete){Require(EditorApplication.timeSinceStartup-began<40,"Level 55 preparation timed out");yield return null;}
                var row=new OpeningTime{seed=seed,milliseconds=(int)((EditorApplication.timeSinceStartup-began)*1000),fingerprint=CampaignReplayRules.Fingerprint(game.Model)};
                report.openings.Add(row);File.WriteAllText(Path.Combine(ScreenshotFolder,"OpeningTimes.partial.json"),JsonUtility.ToJson(report,true));
                Require(game.CurrentLevel==55&&game.CurrentSeed==seed&&game.HasStartedWithPowers&&string.IsNullOrEmpty(game.StartingPowerError),"Could not prepare the signed attempt's board");
                Require(row.milliseconds<15000,"Preparation exceeded the production loading budget");
                while(!game.CanAct)yield return null;
                if(report.openings.Count==1){var pic=CapturePlate("Level055-CancelledSeed.png");while(pic.MoveNext())yield return null;}
                var move=game.Model.LegalSwaps().First();int turn=game.Model.Turn;
                typeof(GameplayScreen).GetMethod("PlayerSwap",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,new object[]{move[0].x,move[0].y,move[1].x,move[1].y});
                row.acceptedMove=game.Model.Turn==turn+1;Require(row.acceptedMove,"The opening did not accept its first match");
                UnityEngine.Object.Destroy(go);yield return null;
            }
            Require(report.openings[0].fingerprint==report.openings[2].fingerprint,"The original seed changed on a fresh launch");
            report.status="PASS";File.WriteAllText(Path.Combine(ScreenshotFolder,"OpeningTimes.json"),JsonUtility.ToJson(report,true));
        }
    }
}
#endif
