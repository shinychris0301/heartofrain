#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class Campaign277Verification {
        public static void Run(){
            string output=Environment.GetEnvironmentVariable("HOTR_REVIEW277_CAMPAIGN_OUTPUT");
            CampaignValidationReport report=null;
            try{
                if(string.IsNullOrWhiteSpace(output)||!Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("E: report path required");
                var bank=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");
                var replay=Resources.Load<TextAsset>("HOTR_Playtests/Campaign_Replays");
                if(!bank||bank.levels?.Length!=HeartOfTheRain.App.Profile.CampaignProgression.MaxSupportedLevel||!replay)
                    throw new InvalidOperationException("Campaign bank or replay resource missing");
                var levels=bank.levels.Select(text=>JsonUtility.FromJson<LevelData>(text.text)).ToArray();
                report=M48ReviewMenu.ValidateImportedCampaign(levels,M48ReviewMenu.VerificationReplays(replay,levels));
            }catch(Exception error){
                report=new CampaignValidationReport();report.status="FAIL_CAMPAIGN_LOGIC";report.errors.Add(error.ToString());
            }finally{
                if(!string.IsNullOrWhiteSpace(output)){
                    Directory.CreateDirectory(Path.GetDirectoryName(output));
                    File.WriteAllText(output,JsonUtility.ToJson(report,true)+"\n");
                }
                Debug.Log("HOTR277 "+report.status+" " + string.Join("; ",report.errors));
                if(Application.isBatchMode)EditorApplication.Exit(report.status=="PASS_CAMPAIGN_LOGIC"?0:1);
            }
        }
    }
}
#endif
