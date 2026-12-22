#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using HeartOfTheRain.App.Profile;
using UnityEngine;
using UnityEditor;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        [Serializable] sealed class LiveRoute500
        {
            public int level,seed,budget,remaining;
            public string attempt,source;
            public ReplayMove[] actions;
        }
        static string Root500=>Environment.GetEnvironmentVariable("HOTR_PREFLIGHT500");
        static string Session500=>Path.Combine(Root500,"ScreenRun");
        [InitializeOnLoadMethod]
        static void Continue500()
        {
            if (!string.IsNullOrEmpty(Root500) && SessionState.GetBool(CaptureKey,false))
                capture=ScreenRun500();
        }
        public static void Run500()
        {
            Require(Path.GetFullPath(Root500).Equals(@"F:\HOTR_BuildTemp\Preflight500Release",StringComparison.OrdinalIgnoreCase),"Wrong output");
            Environment.SetEnvironmentVariable("HOTR_CHAPTER_TWO_CAPTURE_OUTPUT",Path.Combine(Session500,"Openings"));
            Directory.CreateDirectory(Path.Combine(Session500,"Receipts"));
            capture=ScreenRun500();
            CaptureOpenings();
        }
        static void Submit500(GameplayScreen screen,string name,params object[] input)
        {
            var fn=typeof(GameplayScreen).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic);
            Require(fn!=null,"Missing player input "+name);
            fn.Invoke(screen,input);
        }
        static ProfileService Repo500()=>new ProfileService(new FileProfileRepository(Path.Combine(Session500,"TestProfile"),
            ()=>PlayerProfile.New(new[]{3,3,3,3})));
        static void Chest500(ProfileService service,int n)
        {
            if(n<=0||n%50!=0)return;
            int chapter=n/50;
            var p=service.Read();
            if(p.pendingChapterOpening!=0){
                Require(p.pendingChapterOpening==chapter+1,"Pending chapter "+n);
                service.AcknowledgeChapterOpening(chapter+1);
            }
            if(ProfileService.NextChapterChest(service.Read())==chapter){
                var grant=service.OpenChapterChest(chapter);
                var paid=service.Read();
                Require(grant!=null&&grant.coins==1000,"Missing chest "+n);
                service.OpenChapterChest(chapter);
                Require(paid.coins==service.Read().coins && paid.starting.SequenceEqual(service.Read().starting) &&
                    paid.tools.SequenceEqual(service.Read().tools),"Duplicate payout "+n);
                service.AcknowledgeChapterChest(chapter);
            }
            Require(ProfileService.NextChapterChest(service.Read())==0 && service.OpenChapterChest(chapter)==null,"Unclosed chest "+n);
        }
        static IEnumerator ScreenRun500()
        {
            var assets=ChapterThreeAssets();
            Require(assets && assets.gameplay && assets.gameplay.boards.levels.Length==500,"Campaign binding");
            var service=Repo500();
            var prior=service.Read();
            Require(prior.attempts.Count(r=>r.state=="Won")==prior.completed,"Profile settlement count");
            for(int i=1;i<=prior.completed;i++){
                Require(prior.attempts.Count(r=>r.state=="Won"&&r.level==i)==1,"Previous win missing "+i);
                Require(File.Exists(Path.Combine(Session500,"Receipts",$"L{i:000}.json")),"Previous receipt missing "+i);
            }
            Chest500(service,prior.completed);
            Application.runInBackground=true;
            AudioListener.volume=0;
            var game=new GameObject("Preflight 500").AddComponent<GameplayScreen>();
            game.uiAssets=assets.gameplay;
            game.showLevelIntro=false;
            game.HintsEnabled=false;
            game.DeferTerminalPresentation=true;
            game.playbackSpeed=1f;
            // Keep the presentation queue, resource preparation and terminal events. Sample
            // multiple 50 ms playback ticks per rendered frame except on selected effects checks.
            var advance=(Action<float>)Delegate.CreateDelegate(typeof(Action<float>),game,
                typeof(GameplayScreen).GetMethod("AdvancePlayback",BindingFlags.NonPublic|BindingFlags.Instance));
            int accepted=0,stages=0,events=0,pairs=0;
            game.ModelTurnAccepted+=turn=>{accepted++;};
            game.StepStarted+=step=>{stages++;};
            game.TurnSettled+=s=>{events++;};
            int start=prior.completed+1;
            for(int n=start;n<=500;n++){
                captureDeadline=EditorApplication.timeSinceStartup+180;
                if(File.Exists(Path.Combine(Session500,"PauseAfterLevel"))){Debug.Log("P500_PAUSED "+(n-1));yield break;}
                string tape=Path.Combine(Root500,"Inputs500",$"Level{n:000}.json");
                if(!File.Exists(tape)) Debug.Log("P500_AWAIT "+n);
                while(!File.Exists(tape)){captureDeadline=EditorApplication.timeSinceStartup+180;yield return null;}
                var run=JsonUtility.FromJson<LiveRoute500>(File.ReadAllText(tape));
                var before=service.Read();
                Require(before.currentLevel==n&&before.completed==n-1&&run.level==n,"Progression mismatch "+n);
                var attempt=service.Reserve(run.attempt,n,ProfileJson.Hash(assets.gameplay.boards.levels[n-1].text),new int[4],assets.rewardCoins,assets.rewardStars);
                uint seed=ProfileService.AttemptSeed(run.attempt);
                Require(attempt.seed==seed && seed==unchecked((uint)run.seed),"Seed mismatch "+n);
                Require(service.CommitStart(run.attempt).state=="Started","Start failed "+n);
                int initialFrame=Time.frameCount;
                if(n==start){game.initialLevel=n;game.initialSeed=seed;}
                else game.Load(n-1,seed,"continue");
                Debug.Log($"P500_OPEN {n} {run.source}");
                yield return null;
                while(!game.Ready||!game.InitializationComplete||game.Busy||Screen.width!=CaptureWidth||Screen.height!=CaptureHeight)yield return null;
                game.BeginMatchLesson();
                Require(game.CurrentLevel==n && game.Model.Level.globalLevel==n&&game.Model.Moves==run.budget && game.CurrentSeed==seed,"Unexpected screen level "+n);
                yield return null;
                yield return null;
                ScreenCapture.CaptureScreenshot(Path.Combine(ScreenshotFolder,$"L{n:000}.png"));
                yield return null;
                yield return null;
                accepted=stages=events=pairs=0;
                int index=0,lessons=0;
                foreach(var m in run.actions){
                    string context=$"L{n} input {index+1} {m.kind} ";
                    captureDeadline=EditorApplication.timeSinceStartup+95;
                    while(!game.CanAct)yield return null;
                    var board=game.Model;
                    Require(board.Status=="Playing"&&CampaignReplayRules.Fingerprint(board)==m.before,context+"before");
                    if(game.EarlyMatchActive||board.LaserOpeningPending442||board.MillCartOpeningPending||board.LockerLessonRocket()!=null)lessons++;
                    if(m.kind=="swap"&&board.At(m.ax,m.ay)?.family=="power"&&board.At(m.bx,m.by)?.family=="power")pairs++;
                    if(m.kind=="tap")Submit500(game,"PlayerTap",m.ax,m.ay);
                    else if(m.kind=="swap")Submit500(game,"PlayerSwap",m.ax,m.ay,m.bx,m.by);
                    else{
                        int button=Array.IndexOf(new[]{"hammer","axe","ram","atlas"},m.kind);
                        Require(button>=0,context+"unknown tool");
                        lessons++;
                        game.SelectBooster(button);
                        yield return null;
                        yield return null;
                        Require(CampaignReplayRules.Fingerprint(board)==m.before,context+"changed during explanation");
                        ScreenCapture.CaptureScreenshot(Path.Combine(Session500,$"Guide{n:000}.png"));
                        yield return null;
                        if(button==3)Submit500(game,"PlayFreeOpeningAtlas441");
                        else{
                            game.SelectBooster(button);
                            yield return null;
                            Submit500(game,"PlayerTap",m.ax,m.ay);
                        }
                    }
                    index++;
                    Require(accepted==index&&CampaignReplayRules.Fingerprint(board)==m.after,context+"rejected or wrong result");
                    board.Validate();
                    yield return null;
                    bool atSpeed=(n==455 || n==451 || n==405 || n==351 || n==301 || n==201 || n==251 || n==151 || n==101 || n==51)
                        && index<=3;
                    int wallFrames=0;
                    while(game.Busy){
                        if(!atSpeed){
                            for(int t=0;t<42&&game.Busy&&!game.VerificationPreparing&&game.VerificationPlaybackKind!="idle";t++)
                                advance(.05f);
                        }else if(++wallFrames==20||wallFrames==48||wallFrames==78||wallFrames==112){
                            ScreenCapture.CaptureScreenshot(Path.Combine(Session500,$"Motion{n:000}-{index}-{wallFrames}.png"));
                        }
                        yield return null;
                    }
                    Require(game.Model==board&&CampaignReplayRules.Fingerprint(board)==m.after,context+"presentation changed state");
                }
                Require(game.Model.Status=="Won"&&game.Model.Moves==run.remaining&&game.Model.Turn+run.remaining==run.budget && events==accepted,
                    $"No settled win L{n}: {game.Model.Status}, {events}/{accepted}");
                var record=service.WinFromBoard(run.attempt,game.Model);
                Require(record.firstClear&&record.completedAfter==n&&record.state=="Won","No settlement "+n);
                var paid=service.Read();
                Require(paid.completed==n&&paid.currentLevel==CampaignProgression.NextPlayable(n)
                    &&paid.lives==before.lives&&paid.tools.SequenceEqual(before.tools)&&paid.starting.SequenceEqual(before.starting)
                    &&paid.coins==before.coins+assets.rewardCoins+game.Model.CollectedRewardCoins&&paid.stars==before.stars+assets.rewardStars,"Bad award "+n);
                service.WinFromBoard(run.attempt,game.Model);
                var restored=Repo500().Read();
                Require(restored.coins==paid.coins&&restored.stars==paid.stars&&restored.completed==n,"Duplicate reward or failed reload "+n);
                var row=new ScreenReceipt500{level=n,seed=seed,inputs=accepted,pairs=pairs,steps=stages,settled=events,guided=lessons,remaining=game.Model.Moves,
                    charged=game.Model.Turn,frames=Time.frameCount-initialFrame,status=game.Model.Status,completed=restored.completed,source=run.source,
                    coins=paid.coins,stars=paid.stars,terminal=CampaignReplayRules.Fingerprint(game.Model)};
                File.WriteAllText(Path.Combine(Session500,"Receipts",$"L{n:000}.json"),JsonUtility.ToJson(row,true));
                Debug.Log($"P500_WON {n} {accepted} inputs {pairs} pairs {row.frames} frames");
                Chest500(service,n);
                if(n%20==0){var unload=Resources.UnloadUnusedAssets();while(!unload.isDone)yield return null;GC.Collect();}
            }
            var last=Repo500().Read();
            Require(last.completed==500&&last.currentLevel==500&&last.rewards.Count(x=>x.chapterChestConfirmed)==10,"Final ledger");
            File.WriteAllText(Path.Combine(Session500,"Final.json"),JsonUtility.ToJson(new ScreenReceipt500{level=last.currentLevel,
                completed=last.completed,coins=last.coins,stars=last.stars,status="PASS"},true));
            Debug.Log("P500_ALL_CLEAR");
        }
        [Serializable] sealed class ScreenReceipt500
        {
            public int level,inputs,pairs,steps,settled,guided,remaining,charged,frames,completed,coins,stars;
            public long seed;
            public string status,source,terminal;
        }
    }
}
#endif
