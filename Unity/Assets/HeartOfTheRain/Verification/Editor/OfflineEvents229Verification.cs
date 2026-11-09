#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using HeartOfTheRain.App.Profile;

namespace HeartOfTheRain.Verification {
    public static class OfflineEvents229Verification {
        [Serializable] sealed class Report {
            public string status,unity;
            public int checks;
            public List<string> cases=new List<string>();
            public List<string> failures=new List<string>();
        }
        static Report report;
        static void Check(bool ok,string why){report.checks++;if(!ok)throw new InvalidOperationException(why);}
        static void Case(string name,Action action){try{action();report.cases.Add(name);}catch(Exception e){report.failures.Add(name+": "+e);}}
        static ProfileService FileService(string directory,Func<PlayerProfile> create){return new ProfileService(new FileProfileRepository(directory,create));}
        public static void Run(){
            report=new Report{unity=Application.unityVersion};
            string root=Path.GetFullPath("../.verification-cache/OfflineEvents229/"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try{
                Case("Fresh offline admission never replaces a known account",()=>{
                    Check(DirectEconomyMigration132.CanCreateOfflineFresh("IdentityNetworkUnavailable",false,false,false,false),"Fresh network failure should admit local play");
                    foreach(string error in new[]{"", "ServerWalletUnavailable", "IdentityProtectedReadUnavailable", "AccountSessionClosed"})
                        Check(!DirectEconomyMigration132.CanCreateOfflineFresh(error,false,false,false,false),"Unsafe error: "+error);
                    Check(!DirectEconomyMigration132.CanCreateOfflineFresh("IdentityNetworkUnavailable",true,false,false,false),"Bootstrap still running");
                    Check(!DirectEconomyMigration132.CanCreateOfflineFresh("IdentityNetworkUnavailable",false,true,false,false),"Blocked account");
                    Check(!DirectEconomyMigration132.CanCreateOfflineFresh("IdentityNetworkUnavailable",false,false,true,false),"Known identity");
                    Check(!DirectEconomyMigration132.CanCreateOfflineFresh("IdentityNetworkUnavailable",false,false,false,true),"Account transition");
                    string dir=Path.Combine(root,"fresh");var first=FileService(dir,()=>PlayerProfile.New(new[]{5,5,3,2})).Read();
                    var reopened=FileService(dir,()=>throw new InvalidOperationException("Existing offline profile reset")).Read();
                    Check(first.playerId==reopened.playerId&&first.coins==1250&&first.lives==5,"Offline genesis must persist unchanged");
                });
                Case("Daily Gift claims once offline and survives restart",()=>{
                    string dir=Path.Combine(root,"daily");var profile=FileService(Path.Combine(dir,"player"),()=>PlayerProfile.New(new[]{5,5,3,2}));
                    var saved=profile.Read();var schedule=JsonUtility.FromJson<GiftSchedule>(Resources.Load<TextAsset>("HOTR_DailyGift/Schedule").text);
                    var ledger=FileService(Path.Combine(dir,"ledger"),()=>new PlayerProfile{playerId=saved.playerId,coins=0,starting=new int[4],tools=new int[4]});
                    long day=21000;var gift=new DailyGiftService(profile,new DevelopmentGiftAuthority(new FileProfileRepository(Path.Combine(dir,"ledger"),()=>throw new InvalidOperationException("Ledger reset")),()=>day,schedule),schedule);
                    // Materialize the ledger with the same identity before the authority reads it.
                    ledger.Read();
                    var first=gift.Claim();Check(first!=null&&first.coins==schedule.days[0].coins,"Offline gift grant");
                    profile=FileService(Path.Combine(dir,"player"),()=>throw new InvalidOperationException("Profile reset"));
                    gift=new DailyGiftService(profile,new DevelopmentGiftAuthority(new FileProfileRepository(Path.Combine(dir,"ledger"),()=>throw new InvalidOperationException("Ledger reset")),()=>day,schedule),schedule);
                    Check(gift.Claim()==null&&profile.Read().coins==1250+first.coins&&profile.Read().rewards.Count==1,"Gift cannot double-credit after restart");
                });
                Case("Wellworks claims once offline and survives restart",()=>{
                    string dir=Path.Combine(root,"wellworks");var profile=FileService(dir,()=>{var p=PlayerProfile.New(new[]{5,5,3,2});p.completed=10;p.currentLevel=11;return p;});
                    var schedule=JsonUtility.FromJson<WellworksSchedule>(Resources.Load<TextAsset>("HOTR_Wellworks/Schedule").text);
                    Check(new WellworksService(profile,schedule,true).Claim(10)?.coins==100,"Offline milestone grant");
                    profile=FileService(dir,()=>throw new InvalidOperationException("Profile reset"));
                    Check(new WellworksService(profile,schedule,true).Claim(10)==null&&profile.Read().coins==1350&&profile.Read().rewards.Count==1,"Milestone cannot double-credit after restart");
                });
                Case("Rain Cup joins and claims offline with durable timer",()=>{
                    string dir=Path.Combine(root,"cup");var profile=FileService(dir,()=>{var p=PlayerProfile.New(new[]{5,5,3,2});p.completed=10;p.currentLevel=11;return p;});
                    var rules=JsonUtility.FromJson<RainCupRules>(Resources.Load<TextAsset>("HOTR_RainCup/Rules").text);
                    long now=1000;var cup=new DevelopmentRainCupService(profile,rules,()=>now);string id=Guid.NewGuid().ToString("N");
                    cup.Join(id);Check(cup.View().state=="Active"&&cup.Remaining(cup.View())==rules.durationSeconds,"Offline join/timer");
                    profile=FileService(dir,()=>throw new InvalidOperationException("Profile reset"));
                    cup=new DevelopmentRainCupService(profile,rules,()=>now);Check(cup.View().state=="Active","Offline run survives restart");
                    now+=rules.durationSeconds;Check(cup.Claim(id)!=null,"Offline finished grant");
                    cup=new DevelopmentRainCupService(FileService(dir,()=>throw new InvalidOperationException("Profile reset")),rules,()=>now);
                    Check(cup.Claim(id)==null&&cup.View().state=="Claimed"&&profile.Read().rewards.Count==1,"Cup cannot double-credit after restart");
                });
            }finally{Directory.Delete(root,true);}
            report.status=report.failures.Count==0?"PASS":"FAIL";
            string output=Path.GetFullPath("../Verification/Evidence/OfflineEvents229/NativeChecks.json");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.WriteAllText(output,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.failures.Count==0?0:1);
        }
    }
}
#endif
