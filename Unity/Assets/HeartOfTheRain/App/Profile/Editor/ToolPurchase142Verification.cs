using System;
using UnityEditor;
using UnityEngine;
using HeartOfTheRain.App.Profile;

namespace HeartOfTheRain.Verification {
    public static class ToolPurchase142Verification {
        [MenuItem("Heart of the Rain/Verification/142 In-level tool purchase")]
        public static void Run(){
            var initial=PlayerProfile.New(new[]{5,5,3,2});initial.coins=1900;
            var repository=new MemoryProfileRepository(initial);
            var service=new ProfileService(repository);
            string attempt=Guid.NewGuid().ToString("N");
            service.Reserve(attempt,1,"tool-purchase-142",new[]{0,0,0,0},50,1);
            service.CommitStart(attempt);
            int[] prices={300,400,500,600};
            for(int tool=0;tool<4;tool++){
                string command=Guid.NewGuid().ToString("N");
                int beforeCoins=service.Read().coins,beforeTools=service.Read().tools[tool];
                var first=service.BuyTool(attempt,command,tool);
                if(first.coins!=prices[tool]||service.Read().coins!=beforeCoins-prices[tool]||service.Read().tools[tool]!=beforeTools+1)
                    throw new Exception("Tool purchase did not commit atomically: "+tool);
                var reopened=new ProfileService(repository);
                var repeated=reopened.BuyTool(attempt,command,tool);
                if(repeated.commandId!=first.commandId||reopened.Read().coins!=beforeCoins-prices[tool]||reopened.Read().tools[tool]!=beforeTools+1)
                    throw new Exception("Tool purchase replay credited twice: "+tool);
            }
            var before=service.Read();
            try{service.BuyTool(attempt,Guid.NewGuid().ToString("N"),0);throw new Exception("Insufficient coins accepted");}
            catch(InvalidOperationException error){if(error.Message!="Not enough coins")throw;}
            if(service.Read().coins!=before.coins||service.Read().tools[0]!=before.tools[0])throw new Exception("Failed purchase changed inventory");
            Debug.Log("PASS: four tool prices, durable idempotency, and insufficient-coins rollback");
        }
    }
}
