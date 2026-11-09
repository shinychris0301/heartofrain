#if UNITY_EDITOR
using System;
using System.IO;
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
                Check(LocalRewardedPolicy143.Status(service.Read(),day).available,"InitiallyReady");
                string first=Guid.NewGuid().ToString("N");
                Check(LocalRewardedPolicy143.Claim(service,first,day),"FirstGrant");
                Check(service.Read().coins==profile.coins+400,"FirstWalletCommit");
                Check(!LocalRewardedPolicy143.Claim(service,first,day.AddHours(1)),"SameCallbackNeverCreditsTwice");
                Check(service.Read().coins==profile.coins+400,"DuplicateWalletStable");
                var ready=LocalRewardedPolicy143.Status(service.Read(),day);
                Check(ready.available&&ready.dailyLimit==0&&ready.cooldownSeconds==0,"NoDailyLimitOrCooldown");
                for(int index=0;index<5;index++)
                    Check(LocalRewardedPolicy143.Claim(service,Guid.NewGuid().ToString("N"),day),"ImmediateDistinctGrant"+index);
                Check(service.Read().coins==profile.coins+2400,"SixCompletedVideosCreditSixTimes");
                Check(LocalRewardedPolicy143.Status(service.Read(),day).available,"ReadyAfterSixSameSecondClaims");
                var card=new AdCardState85{present=true,installed=true,ready=true,idle=true,status=ready,now=ready.serverUtc};
                Check(AdShopView85.Build(card).action=="ad:watch","WatchAvailableAfterClaims");
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                File.WriteAllText(output,"{\"status\":\"PASS\",\"checks\":"+checks+"}");
                EditorApplication.Exit(0);
            }catch(Exception error){
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                File.WriteAllText(output,"{\"status\":\"FAIL\",\"checks\":"+checks+",\"error\":\""+error.GetType().Name+"\"}");
                EditorApplication.Exit(1);
            }
        }
    }
}
#endif
