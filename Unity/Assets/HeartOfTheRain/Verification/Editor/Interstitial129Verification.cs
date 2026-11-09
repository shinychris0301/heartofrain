#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using HeartOfTheRain.App.Advertising;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    // Actual policy and host state in the Editor with a scripted provider. No SDK, ad or device.
    public static class Interstitial129Verification {
        [Serializable] sealed class Report {public string status="FAIL_NATIVE_INTERSTITIAL129",utc,unity,error;public int checks;public List<string> passed=new List<string>();}
        static Report report;
        static void Check(bool value,string name){if(!value)throw new InvalidOperationException(name);report.checks++;report.passed.Add(name);}
        sealed class Memory {
            public readonly Dictionary<string,int> values=new Dictionary<string,int>();
            public int Read(string key,int fallback){int value;return values.TryGetValue(key,out value)?value:fallback;}
            public void Write(string key,int value)=>values[key]=value;
        }
        sealed class Scripted:IInterstitialProvider129 {
            public int loads,shows,disposed;public bool installed=true,answerLoad=true,loadResult=true,throwOnShow;public Action<bool> pendingLoad;public Action pendingShown,pendingShow;
            public bool Installed=>installed;
            public void Load(Action<bool> done){loads++;if(answerLoad)done(loadResult);else pendingLoad=done;}
            public void Show(Action shown,Action done){shows++;if(throwOnShow)throw new InvalidOperationException();pendingShown=shown;pendingShow=done;}
            public void Dispose()=>disposed++;
        }
        static InterstitialAds129 Host(Memory memory,Scripted provider,GameObject owner){
            var host=owner.AddComponent<InterstitialAds129>();
            host.Configure(new InterstitialPolicy129(memory.Read,memory.Write),_=>provider);
            return host;
        }
        static void Policy(){
            var memory=new Memory();var policy=new InterstitialPolicy129(memory.Read,memory.Write);
            for(int level=1;level<=60;level++){bool expected=level%5==0;Check(policy.Due(level,level-1)==expected,"First clear: level "+level+(expected?" owes an ad":" owes none"));}
            Check(!policy.Due(5,10)&&!policy.Due(10,15),"Replaying a completed milestone level owes no ad");
            Check(!policy.Due(5,3),"A level ahead of the player's progress owes no ad");
            policy.Mark(5);Check(!policy.Due(5,4),"Level 5's ad shows once, even if the callback repeats");
            Check(policy.Due(10,9),"Showing Level 5's ad leaves Level 10's due");
            policy.Mark(10);Check(!policy.Due(10,9),"Level 10's ad shows once, even if the callback repeats");
            Check(policy.Due(15,14),"Level 15's ad follows");
            memory=new Memory();policy=new InterstitialPolicy129(memory.Read,memory.Write);
            Check(!policy.Due(18,17)&&!policy.Due(19,18),"An existing player between milestones owes nothing");
            Check(policy.Due(20,19),"An existing player gets the ad after the next milestone win");
            memory=new Memory();policy=new InterstitialPolicy129(memory.Read,memory.Write){AnyLevel=true};
            Check(policy.Due(3,2),"Test mode covers a level that is not a milestone");policy.Mark(3);Check(!policy.Due(4,3),"Test mode ends after one ad");
        }
        static void LevelCompletion(GameObject owner,int level){
            string name="Level "+level+": ";
            var memory=new Memory();var provider=new Scripted();var host=Host(memory,provider,owner);
            host.Prepare(level,level-1);Check(provider.loads==1&&host.Loaded&&provider.shows==0,name+"opening the pre-level preloads but does not show");
            host.Prepare(level,level-1);Check(provider.loads==1,name+"reopening does not load a second ad");
            int ended=0;host.ShowPreparedForLevel(level,level-1,()=>ended++);
            Check(provider.shows==1&&host.Showing&&ended==0,name+"the post-celebration handoff waits while the ad is open");
            Check(!memory.values.ContainsKey(InterstitialPolicy129.LastLevelKey),name+"loading alone does not mark an impression");
            provider.pendingShown();
            Check(memory.values[InterstitialPolicy129.LastLevelKey]==level,name+"the show event records the impression before the ad closes");
            provider.pendingShow();
            Check(ended==1&&!host.Showing&&provider.disposed==1,name+"closing the ad completes the Home handoff and releases the ad");
            provider.pendingShow();Check(ended==1,name+"a duplicate dismissal cannot repeat the Home reward reveal");
            UnityEngine.Object.DestroyImmediate(host);
            memory=new Memory();provider=new Scripted{loadResult=false};host=Host(memory,provider,owner);
            bool skipped=false;host.Prepare(level,level-1);host.ShowPreparedForLevel(level,level-1,()=>skipped=true);
            Check(skipped&&provider.shows==0&&!memory.values.ContainsKey(InterstitialPolicy129.LastLevelKey),name+"no ad available: the win finishes without a show or impression");
            UnityEngine.Object.DestroyImmediate(host);
        }
        static void Limits(GameObject owner){
            var memory=new Memory();var provider=new Scripted();var host=Host(memory,provider,owner);
            bool completed=false;host.ShowPreparedForLevel(5,4,()=>completed=true);Check(completed&&provider.loads==0&&provider.shows==0,"A missing preload does not start native loading after victory");
            UnityEngine.Object.DestroyImmediate(host);
            memory=new Memory();provider=new Scripted{installed=false};host=Host(memory,provider,owner);
            completed=false;host.Prepare(5,4);host.ShowPreparedForLevel(5,4,()=>completed=true);Check(completed&&provider.shows==0,"An unavailable SDK never shows or blocks");
            UnityEngine.Object.DestroyImmediate(host);
            memory=new Memory();provider=new Scripted();host=Host(memory,provider,owner);
            completed=false;host.Prepare(4,3);host.ShowPreparedForLevel(4,3,()=>completed=true);Check(completed&&provider.loads==0&&provider.shows==0,"A level that owes no ad neither loads nor shows");
            UnityEngine.Object.DestroyImmediate(host);
            memory=new Memory();provider=new Scripted();host=Host(memory,provider,owner);
            host.Prepare(5,4);host.Prepare(6,4);Check(provider.disposed==1&&!host.Loaded,"An ad loaded for a level the player left is released");
            UnityEngine.Object.DestroyImmediate(host);
            memory=new Memory();provider=new Scripted{answerLoad=false};host=Host(memory,provider,owner);
            completed=false;host.Prepare(5,4);host.ShowPreparedForLevel(5,4,()=>completed=true);
            Check(completed&&provider.shows==0&&provider.disposed==1&&!host.Loading,"A slow load cannot delay the Home handoff");
            provider.pendingLoad(true);Check(!host.Loaded,"An abandoned load's late answer is ignored");
            UnityEngine.Object.DestroyImmediate(host);
            memory=new Memory();provider=new Scripted{throwOnShow=true};host=Host(memory,provider,owner);
            completed=false;host.Prepare(5,4);host.ShowPreparedForLevel(5,4,()=>completed=true);
            Check(completed&&!host.Showing&&!memory.values.ContainsKey(InterstitialPolicy129.LastLevelKey),"A failing show cannot strand the Home handoff or consume its impression");
            UnityEngine.Object.DestroyImmediate(host);
            memory=new Memory();provider=new Scripted();host=Host(memory,provider,owner);
            completed=false;host.Prepare(5,4);host.ShowPreparedForLevel(5,4,()=>completed=true);provider.pendingShow();
            Check(completed&&!host.Showing&&!memory.values.ContainsKey(InterstitialPolicy129.LastLevelKey),"A native failed-to-show callback leaves the level's ad due");
            UnityEngine.Object.DestroyImmediate(host);
        }
        public static void Run(){
            report=new Report{utc=DateTime.UtcNow.ToString("o"),unity=Application.unityVersion};
            var owner=new GameObject("Interstitial129 verification");
            try{
                Policy();LevelCompletion(owner,5);LevelCompletion(owner,10);LevelCompletion(owner,15);Limits(owner);
                report.status="PASS_NATIVE_INTERSTITIAL129";
            }catch(Exception failure){report.error=failure.Message;}
            finally{UnityEngine.Object.DestroyImmediate(owner);}
            string output=Environment.GetEnvironmentVariable("HOTR_REVIEW128_OUT");
            if(!string.IsNullOrEmpty(output)){Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"Interstitial129.json"),JsonUtility.ToJson(report,true));}
            if(Application.isBatchMode)EditorApplication.Exit(report.status.StartsWith("PASS_",StringComparison.Ordinal)?0:1);
        }
    }
}
#endif
