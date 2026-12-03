#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        [Serializable] sealed class CleanBoard
        {
            public int level;
            public long seed;
            public string config, fingerprint, image, sha256;
        }
        [Serializable] sealed class CleanBoardReport
        {
            public string status, unity, graphics;
            public List<CleanBoard> levels = new List<CleanBoard>();
        }
        static string CleanHash(byte[] bytes)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }
        [InitializeOnLoadMethod]
        static void RestoreCleanBoardCapture()
        {
            if (SessionState.GetBool(CaptureKey,false) && Environment.GetEnvironmentVariable("HOTR_CLEAN_OPENINGS")=="362")
                capture=CleanBoardCapture();
        }
        public static void RunCleanBoardCapture(){capture=CleanBoardCapture();CaptureOpenings();}
        static IEnumerator CleanBoardCapture()
        {
            var assets=AssetDatabase.LoadAssetAtPath<PreLevelAssets>(PreLevelAsset);
            var levels=assets.gameplay.boards.levels;
            Require(levels.Length==100,"The Home catalog must contain 100 levels.");
            var game=new GameObject("Integrated campaign opening").AddComponent<GameplayScreen>();
            game.uiAssets=assets.gameplay;game.initialLevel=1;game.showLevelIntro=false;
            game.HintsEnabled=false;game.ReviewInputBlocked=true;
            while(Screen.width!=CaptureWidth || Screen.height!=CaptureHeight || !game.Ready)yield return null;
            var report=new CleanBoardReport{status="RUNNING",unity=Application.unityVersion,graphics=SystemInfo.graphicsDeviceType.ToString()};
            for(int i=0;i<levels.Length;i++)
            {
                captureDeadline=EditorApplication.timeSinceStartup+90;
                var data=JsonUtility.FromJson<LevelData>(levels[i].text);
                Require(data.globalLevel==i+1,"Home catalog order at "+(i+1));
                if(game.CurrentLevel!=data.globalLevel)game.Load(i,(uint)data.tileSeed);
                do{yield return null;}while(!game.InitializationComplete || game.Busy);
                Require(game.CurrentLevel==data.globalLevel && game.CurrentSeed==(uint)data.tileSeed && game.Model.Turn==0 &&
                    !game.GetComponent<GameplayHUD>().IsBlocking && string.IsNullOrEmpty(game.StartingPowerError),"Opening is blocked at "+data.globalLevel);
                string fingerprint=CampaignReplayRules.Fingerprint(game.Model);
                Require(fingerprint==CampaignReplayRules.Fingerprint(new BoardModel(data,(uint)data.tileSeed)),"Changed opening at "+data.globalLevel);
                string image=$"L{data.globalLevel:D3}.png";
                var plate=CapturePlate(image);
                while(plate.MoveNext())yield return null;
                report.levels.Add(new CleanBoard{level=data.globalLevel,seed=data.tileSeed,config=CleanHash(levels[i].bytes),
                    fingerprint=fingerprint,image=image,sha256=CleanHash(File.ReadAllBytes(Path.Combine(ScreenshotFolder,image)))});
                File.WriteAllText(Path.Combine(ScreenshotFolder,"Progress.txt"),data.globalLevel.ToString());
            }
            report.status="PASS";
            File.WriteAllText(Path.Combine(ScreenshotFolder,"CleanBoards.json"),JsonUtility.ToJson(report,true));
        }
    }
}
#endif
