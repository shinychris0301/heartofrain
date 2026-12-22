#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Celebrations;
using HeartOfTheRain.App.FirstStart;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        [Serializable] sealed class IntegratedClear
        {
            public int level,movesAvailable,movesLeft,turns,coinsGranted,starsGranted;
            public long seed;
            public string definition,openingFingerprint,finalFingerprint,guide;
            public List<string> cards=new List<string>();
        }
        [Serializable] sealed class IntegratedCampaign
        {
            public string status="Running",unity=Application.unityVersion;
            public int completed,coins,stars;
            public bool frontierAt100;
            public List<IntegratedClear> levels=new List<IntegratedClear>();
        }
        [Serializable] sealed class FullCheckpoint{public IntegratedCampaign report;public PlayerProfile profile;}
        [Serializable] sealed class ProfileEnvelope{public string payload;}

        static void TraceIntegrated(int level,string operation){
            File.WriteAllText(Path.Combine(ScreenshotFolder,"Progress.txt"),$"Level {level}, {operation} at {DateTime.UtcNow:O}");
        }
        static void AdvanceChapterChest(HomePage home,PlayerProfileHost host){
            if(host.PendingChapterChest==0)return;
            if(!home.RewardPresentationForeground){
                home.SendMessage("OnApplicationPause",false);home.SendMessage("OnApplicationFocus",true);
            }
            var proceed=home.transform.Find("Chapter reward")?.GetComponentsInChildren<Button>()
                .FirstOrDefault(button=>button.GetComponent<HomeControlLabel>()?.action=="continue");
            if(proceed&&proceed.interactable)ClickVisible(proceed);
        }

        static IEnumerator WaitIntegrated(int level,string name,Func<bool> condition){
            if(condition())yield break;
            TraceIntegrated(level,name);
            double start=EditorApplication.timeSinceStartup;
            bool captured=false;
            while(!condition()){
                double elapsed=EditorApplication.timeSinceStartup-start;
                if(elapsed>15&&!captured){ScreenCapture.CaptureScreenshot(Path.Combine(ScreenshotFolder,$"L{level:D3}-Wait-{name}.png"));captured=true;}
                Require(elapsed<65,$"Level {level} stalled during {name}");
                yield return null;
            }
        }

        static void TraceReturn(int level,HomePage home,HomeLevelFlow flow){
            var g=screen;var win=home.GetComponent<VictoryCelebrationPlayer>();
            string state=$"home={home.PresentationInteractable} playing={flow.Playing} focus={Application.isFocused} victoryVisible={(win&&win.IsVisible)}";
            if(win)state+=" victoryFocused="+Member<bool>(win,"focused")+" suspended="+Member<bool>(win,"suspended");
            if(g){var presentation=Member<BoardPresentation>(g,"presentation");float time=Member<float>(g,"clock");
                state+=$" active={g.gameObject.activeInHierarchy} busy={g.Busy} clock={time} pendingFlights={presentation.GoalFlightsPending(time)} deferred={g.DeferTerminalPresentation}";
                state+=" pause="+Member<bool>(g,"pause")+" resultShown="+Member<bool>(g,"resultShown");}
            File.AppendAllText(Path.Combine(ScreenshotFolder,$"L{level:D3}-Return.txt"),DateTime.UtcNow.ToString("O")+" "+state+"\n");
        }

        [InitializeOnLoadMethod] static void ResumeIntegratedCampaign(){
            if(SessionState.GetBool(CaptureKey,false)&&Environment.GetEnvironmentVariable("HOTR_FULL_CAMPAIGN")=="361")
                capture=FlattenReview(FullCampaign());
        }
        public static void RunIntegratedCampaign(){capture=FlattenReview(FullCampaign());CaptureOpenings();}

        static IEnumerator AdvanceRequiredLesson(){
            var g=screen;var b=g.Model;var hud=g.GetComponent<GameplayHUD>();
            if(g.EarlyMatchActive){
                var from=Member<Cell>(g,"lessonFrom");var to=Member<Cell>(g,"lessonTo");
                Gesture(g,"PlayerSwap",from.x,from.y,to.x,to.y);
                while(g.Busy)yield return null;
                if(g.EarlyMatchActive){
                    var seeker=Member<Cell>(g,"lessonFrom");
                    Require(b.At(seeker.x,seeker.y)?.power==11,"The marked Seeker has not landed at its input target");
                    Gesture(g,"PlayerTap",seeker.x,seeker.y);
                    while(g.Busy)yield return null;
                }
            }
            if(!(b.OpeningHammerPending||b.GuidedOpeningAxePending||b.GuidedOpeningRamPending||b.OpeningAtlasPending))yield break;
            int index=b.OpeningHammerPending?0:b.GuidedOpeningAxePending?1:b.GuidedOpeningRamPending?2:3;
            int before=b.Moves,owned=g.SharedToolInventory.Count((BoosterKind)index);
            var button=Member<Button[]>(hud,"boosterButtons")[index];
            ClickVisible(button);yield return null;
            if(index==3)ClickVisible(hud.GetComponentsInChildren<Button>().Single(v=>v.name=="Confirm free shuffle"));
            else{
                ClickVisible(button);yield return null;
                int x=index==0?b.Level.freeOpeningHammerX:index==1?b.Level.freeOpeningAxeColumn:b.Level.columns/2;
                int y=index==0?b.Level.freeOpeningHammerY:index==2?b.Level.freeOpeningRamRow:b.Level.rows/2;
                Gesture(g,"PlayerTap",x,y);
            }
            while(g.Busy)yield return null;
            Require(b.Moves==before&&g.SharedToolInventory.Count((BoosterKind)index)==owned,"A tutorial spent a move or owned tool");
        }

        static IEnumerator FullCampaign(){
            Application.runInBackground=true;
            void Transient(Scene scene,LoadSceneMode mode){
                var entry=UnityEngine.Object.FindFirstObjectByType<FirstStartPage>();if(entry)entry.reviewAlways=true;
            }
            SceneManager.sceneLoaded+=Transient;
            EditorSceneManager.LoadSceneInPlayMode("Assets/HeartOfTheRain/App/FirstStart/Scenes/M65_First_Start.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            SceneManager.sceneLoaded-=Transient;
            var intro=UnityEngine.Object.FindFirstObjectByType<FirstStartPage>();
            while(!intro.Initialized)yield return null;
            intro.Request("skip");intro.Request("skip");
            var home=intro.GetComponent<HomePage>();var host=home.GetComponent<PlayerProfileHost>();
            var flow=home.GetComponent<HomeLevelFlow>();var preview=home.GetComponent<PreLevelModal>();
            Require(host.IsTransient&&host.Service.Read().completed==0,"A fresh isolated Home profile is required");
            var report=new IntegratedCampaign();
            string reportFile=Path.Combine(ScreenshotFolder,"FullCampaign.json");
            string checkpointFile=Path.Combine(ScreenshotFolder,"NativeCheckpoint.json");
            var legacy=Environment.GetEnvironmentVariable("HOTR_INTEGRATED_LEGACY_PROFILE");
            string snapshot=null;
            if(File.Exists(checkpointFile)){
                var checkpoint=JsonUtility.FromJson<FullCheckpoint>(File.ReadAllText(checkpointFile));
                Require(checkpoint.profile.completed==checkpoint.report.completed&&checkpoint.report.levels.Count==checkpoint.report.completed,"Interrupted campaign checkpoint");
                report=checkpoint.report;snapshot=JsonUtility.ToJson(checkpoint.profile);
            }else if(!string.IsNullOrEmpty(legacy)){
                snapshot=JsonUtility.FromJson<ProfileEnvelope>(File.ReadAllText(legacy)).payload;
                var earlier=JsonUtility.FromJson<IntegratedCampaign>(File.ReadAllText(Environment.GetEnvironmentVariable("HOTR_INTEGRATED_PREVIOUS_RUN")));
                var old=JsonUtility.FromJson<PlayerProfile>(snapshot);
                Require(old.completed==50&&old.currentLevel==50&&old.attempts.Count(a=>a.state=="Won")==50&&earlier.completed>=50,"Expected the previous release's completed chapter and first-chapter play receipts");
                report.levels=earlier.levels.Take(50).ToList();report.completed=old.completed;report.coins=old.coins;report.stars=old.stars;
            }
            if(snapshot!=null){
                host.Service.Change(p=>{
                    // Keep the new transient repository's identity while restoring the gameplay journal.
                    string player=p.playerId;long revision=p.revision;
                    JsonUtility.FromJsonOverwrite(snapshot,p);p.playerId=player;p.revision=revision;return true;
                });
                host.Refresh();
                while(host.PendingChapterChest>0){
                    AdvanceChapterChest(home,host);
                    yield return null;
                }
            }
            for(int n=report.completed+1;n<=CampaignProgression.MaxSupportedLevel;n++){
                captureDeadline=EditorApplication.timeSinceStartup+420;
                yield return WaitIntegrated(n,"Home",()=>!home.RewardRevealPlaying&&home.PresentationInteractable);
                var before=host.Service.Read();
                Require(before.completed==n-1&&home.State.currentLevel==n,"Unexpected Home frontier at "+n);
                TraceIntegrated(n,"launch");
                flow.Open(n);
                Require(preview.IsVisible,"Missing pre-level "+n);
                preview.Requested("play");
                var row=new IntegratedClear{level=n};
                yield return AwaitLaunch(row.cards);
                var b=screen.Model;var data=b.Level;
                var started=host.Service.Read().attempts.Last();
                Require(started.level==n&&started.state=="Started"&&data.globalLevel==n,"Connected launch "+n);
                row.seed=started.seed;row.definition=started.config;row.openingFingerprint=CampaignReplayRules.Fingerprint(b);
                File.WriteAllText(Path.Combine(ScreenshotFolder,"LastStarted.json"),JsonUtility.ToJson(started));
                row.movesAvailable=b.Moves;row.guide=Guide(screen);
                TraceIntegrated(n,"opening");
                yield return CapturePlate($"L{n:D3}-Opening.png");
                TraceIntegrated(n,"tutorial");
                yield return AdvanceRequiredLesson();
                screen.playbackSpeed=30;
                TraceIntegrated(n,"finding moves for seed "+row.seed);
                var planning=BoardModel.FromCheckpoint(data,b.Checkpoint());
                var route=ChapterTwoReferenceSolver.FindDeviceClear(planning,16000,1,8)??
                          ChapterTwoReferenceSolver.FindDeviceClear(planning,60000,4,16)??
                          ChapterTwoReferenceSolver.FindDeviceClear(planning,180000,12,32);
                Require(route!=null,"No clear for level "+n+" seed "+row.seed);
                var model=BoardModel.FromCheckpoint(data,b.Checkpoint());
                int actionIndex=0;
                foreach(var move in route){
                    // Observe the final collections and the Home transition on the normal player clock.
                    if(++actionIndex==route.Length)screen.playbackSpeed=1;
                    TraceIntegrated(n,"turn "+model.Turn+" of "+route.Length);
                    var check=move.kind=="tap"?model.Tap(move.ax,move.ay):model.Swap(move.ax,move.ay,move.bx,move.by);
                    Require(check.accepted,"Invalid planned input");
                    if(move.kind=="tap")Gesture(screen,"PlayerTap",move.ax,move.ay);
                    else Gesture(screen,"PlayerSwap",move.ax,move.ay,move.bx,move.by);
                    Require(CampaignReplayRules.Fingerprint(b)==CampaignReplayRules.Fingerprint(model),"Rendered input diverged at "+n+" turn "+model.Turn);
                    yield return WaitIntegrated(n,"Turn"+model.Turn,()=>!screen||!screen.gameObject.activeInHierarchy||!screen.Busy);
                }
                Require(b.Status=="Won"&&b.Goals.Values.All(count=>count==0),"Uncleared objectives on "+n);
                row.movesLeft=b.Moves;row.turns=b.Turn;row.finalFingerprint=CampaignReplayRules.Fingerprint(b);
                yield return WaitIntegrated(n,"Settlement",()=>host.Service.Read().completed==n);
                var after=host.Service.Read();var receipt=after.attempts.Last();
                Require(receipt.id==started.id&&receipt.state=="Won"&&receipt.firstClear&&after.coins==before.coins+receipt.awardedCoins&&
                        after.stars==before.stars+receipt.awardedStars,"First-clear settlement on "+n);
                row.coinsGranted=receipt.awardedCoins;row.starsGranted=receipt.awardedStars;
                TraceIntegrated(n,"celebration");
                double returnStart=EditorApplication.timeSinceStartup;
                double nextTrace=returnStart+8;
                while(!home.PresentationInteractable||flow.Playing||host.PendingChapterChest>0){
                    var chapter=home.GetComponent<ChapterCelebrationPlayer>();
                    if(chapter&&chapter.IsVisible)chapter.Finish();
                    AdvanceChapterChest(home,host);
                    if(EditorApplication.timeSinceStartup>=nextTrace){
                        TraceReturn(n,home,flow);nextTrace=EditorApplication.timeSinceStartup+6;
                        var victory=home.GetComponent<VictoryCelebrationPlayer>();
                        if(victory&&victory.IsVisible&&(!Member<bool>(victory,"focused")||Member<bool>(victory,"suspended"))){
                            // Android receives these callbacks when the player returns to the foreground.
                            victory.SendMessage("OnApplicationFocus",true);victory.SendMessage("OnApplicationPause",false);
                        }
                    }
                    if(EditorApplication.timeSinceStartup-returnStart>45){yield return CapturePlate($"L{n:D3}-ReturnWait.png");throw new InvalidOperationException("Home return stalled on level "+n);}
                    yield return null;
                }
                var homeProfile=host.Service.Read();
                if(n%50==0){
                    var chest=homeProfile.rewards.Single(r=>r.key=="chapter-completion/"+(n/50));
                    Require(chest.chapterChestSeen&&homeProfile.coins==after.coins+1000&&
                            homeProfile.tools.SequenceEqual(after.tools.Select(v=>v+3))&&
                            homeProfile.starting.SequenceEqual(after.starting.Select(v=>v+3)),
                            "The completed chapter must finish and grant exactly one chest at Home on level "+n);
                }
                report.levels.Add(row);report.completed=homeProfile.completed;report.coins=homeProfile.coins;report.stars=homeProfile.stars;
                File.WriteAllText(reportFile,JsonUtility.ToJson(report,true));
                File.WriteAllText(checkpointFile+".new",JsonUtility.ToJson(new FullCheckpoint{report=report,profile=homeProfile}));
                if(File.Exists(checkpointFile))File.Replace(checkpointFile+".new",checkpointFile,null);else File.Move(checkpointFile+".new",checkpointFile);
                Debug.Log("Integrated full app cleared "+n);
            }
            var frontier=home.GetComponent<CampaignFrontierNotice>();
            yield return WaitIntegrated(100,"Frontier",()=>frontier.IsVisible);
            yield return CapturePlate("CompletedCampaign.png");
            frontier.Hide();flow.Open(101);
            Require(frontier.IsVisible&&!preview.IsVisible,"The completed campaign must reopen its frontier");
            report.frontierAt100=true;report.status="PASS";File.WriteAllText(reportFile,JsonUtility.ToJson(report,true));
        }
    }
}
#endif
