#if UNITY_EDITOR
using System;
using System.IO;
using System.Threading.Tasks;
using HeartOfTheRain.App.Advertising;
using HeartOfTheRain.App.Profile;
using UnityEditor;

namespace HeartOfTheRain.Verification {
    public static class LocalRewarded143Verification {
        static int checks;
        static void Check(bool value,string code){checks++;if(!value)throw new InvalidOperationException(code);}
        public static void Run(){
            string output=Environment.GetEnvironmentVariable("HOTR_LOCAL_AD143_OUTPUT");
            if(string.IsNullOrWhiteSpace(output))output=Path.GetFullPath("../Verification/Evidence/Review143/LocalAds.json");
            try{
                var profile=PlayerProfile.New(new[]{5,5,3,2});
                var service=new ProfileService(new MemoryProfileRepository(profile));
                var day=new DateTimeOffset(2026,11,2,12,0,0,TimeSpan.Zero);
                bool readAttempted=false;
                Check(RewardedShop85.ReadLocalStatus(false,()=>{readAttempted=true;return service.Read();},day)==null&&!readAttempted,"UnreadyShopDoesNotReadMigratingProfile");
                Check(RewardedShop85.ReadLocalStatus(true,()=>{throw new IOException("UnreadableProfile");},day)==null,"UnreadableShopProfileStaysUnavailable");
                Check(RewardedShop85.ReadLocalStatus(true,service.Read,day)?.available==true,"ReadyShopReadsLocalStatus");
                var unavailable=AdShopView85.Build(new AdCardState85{present=true,local=true,installed=true,ready=false});
                Check(unavailable.action=="ad:retry"&&unavailable.button==AdText85.T("retry"),"UnreadyLocalWalletOffersSafeRetry");
                Check(AdShopView85.Build(new AdCardState85{present=true,installed=true,ready=false}).action=="disabled","ServerModeDoesNotOfferInertRetry");
                var initial=LocalRewardedPolicy143.Status(service.Read(),day);
                Check(initial.available&&initial.rewardCoins==50,"InitiallyReadyWithFiftyCoins");
                string first=Guid.NewGuid().ToString("N");
                Check(LocalRewardedPolicy143.Claim(service,first,day),"FirstGrant");
                Check(service.Read().coins==profile.coins+50,"FirstWalletCommit");
                Check(!LocalRewardedPolicy143.Claim(service,first,day.AddHours(1)),"SameCallbackNeverCreditsTwice");
                Check(service.Read().coins==profile.coins+50,"DuplicateWalletStable");
                var ready=LocalRewardedPolicy143.Status(service.Read(),day);
                Check(ready.available&&ready.dailyLimit==0&&ready.cooldownSeconds==0,"NoDailyLimitOrCooldown");
                for(int index=0;index<5;index++)
                    Check(LocalRewardedPolicy143.Claim(service,Guid.NewGuid().ToString("N"),day),"ImmediateDistinctGrant"+index);
                Check(service.Read().coins==profile.coins+300,"SixCompletedVideosCreditSixTimes");
                Check(LocalRewardedPolicy143.Status(service.Read(),day).available,"ReadyAfterSixSameSecondClaims");
                var oldProfile=PlayerProfile.New(new[]{5,5,3,2});
                var existing=new ProfileService(new MemoryProfileRepository(oldProfile));
                string oldClaim=Guid.NewGuid().ToString("N");
                string oldKey="yandex-local:"+day.ToUnixTimeSeconds()+":"+oldClaim;
                Check(existing.Grant(oldKey,"yandex-local",new RewardGrant{coins=400}),"LegacyRewardFixture");
                Check(!LocalRewardedPolicy143.Claim(existing,oldClaim,day.AddDays(1)),"LegacyCompletionCannotCreditAgain");
                Check(LocalRewardedPolicy143.Claim(existing,Guid.NewGuid().ToString("N"),day.AddDays(1)),"FreshRewardAfterLegacyReceipt");
                var updated=existing.Read();
                Check(updated.coins==oldProfile.coins+450&&updated.rewards.Count==2&&updated.rewards[0].grant.coins==400&&updated.rewards[1].grant.coins==50,
                    "LegacyReceiptAndBalancePreserved");
                var card=new AdCardState85{present=true,installed=true,ready=true,idle=true,status=ready,now=ready.serverUtc};
                Check(AdShopView85.Build(card).action=="ad:watch","WatchAvailableAfterClaims");
                CheckNativeRewardRecovery(output,day);
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                File.WriteAllText(output,"{\"status\":\"PASS\",\"checks\":"+checks+"}");
                EditorApplication.Exit(0);
            }catch(Exception error){
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                File.WriteAllText(output,"{\"status\":\"FAIL\",\"checks\":"+checks+",\"error\":\""+error.GetType().Name+"\"}");
                EditorApplication.Exit(1);
            }
        }
        static void CheckNativeRewardRecovery(string output,DateTimeOffset day){
            string fixture=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output)),
                "NativeRewardRecovery",Guid.NewGuid().ToString("N"));
            string profilePath=Path.Combine(fixture,"profile");
            string inboxPath=Path.Combine(fixture,"inbox");
            var initial=PlayerProfile.New(new[]{5,5,3,2});
            var repository=new FileProfileRepository(profilePath,()=>initial);
            var service=new ProfileService(repository);
            var inbox=new LocalRewardedInbox(inboxPath);
            string owner=service.Read().playerId;
            var reward=inbox.PrepareCoins(owner,Guid.NewGuid().ToString("N"));
            Check(!inbox.RecoverCoins(service,owner,day),"PreparingAdDoesNotCreateEarnedReward");
            Task.Run(reward.Capture).GetAwaiter().GetResult();
            Task.Run(reward.Capture).GetAwaiter().GetResult();
            Check(service.Read().coins==initial.coins,"NativeCallbackOnlyRecordsEvidence");
            var other=PlayerProfile.New(new[]{5,5,3,2});
            var otherService=new ProfileService(new MemoryProfileRepository(other));
            Check(!inbox.RecoverCoins(otherService,other.playerId,day)&&otherService.Read().coins==other.coins,
                "NativeRewardCannotCrossProfiles");
            bool interrupted=false;
            repository.Checkpoint=stage=>{
                if(stage!="Committed"||interrupted)return;
                interrupted=true;
                throw new IOException("Injected shutdown after wallet commit");
            };
            try{inbox.RecoverCoins(service,owner,day);}catch(IOException){}
            Check(interrupted&&service.Read().coins==initial.coins+50,"WalletCommittedBeforeAcknowledgement");
            var reopened=new ProfileService(new FileProfileRepository(profilePath,()=>throw new IOException("Missing save")));
            var recovered=new LocalRewardedInbox(inboxPath);
            Check(!recovered.RecoverCoins(reopened,owner,day.AddDays(1))&&reopened.Read().rewards.Count==1&&
                reopened.Read().coins==initial.coins+50,"ReplayedReceiptOnColdLaunchNeverCreditsTwice");
            Check(Directory.GetFiles(Path.Combine(inboxPath,owner),"*.reward").Length==0,"DuplicateAcknowledgedAfterCommittedReward");
            var second=recovered.PrepareCoins(owner,Guid.NewGuid().ToString("N"));
            Task.Run(second.Capture).GetAwaiter().GetResult();
            Check(new LocalRewardedInbox(inboxPath).RecoverCoins(reopened,owner,day.AddDays(1))&&
                reopened.Read().coins==initial.coins+100&&reopened.Read().rewards.Count==2,
                "NativeCompletionSurvivesColdLaunchBeforeUnityCallback");
        }
    }
}
#endif
