#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using HeartOfTheRain.M46;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoTurtle55Verification
    {
        [Serializable] sealed class ContractFile55 {public string path,sha256;public long bytes;}
        [Serializable] sealed class ContractReport55 {
            public string status="RUNNING",error="",unity,sourceManifestSHA256,definitionSHA256;
            public string scope="Actual canonical Unity replay and compiled-source ownership/window qualification of the separately passed current Level55 case packet. Model and worker reports are independent preserved stages; no combined passed-check count, Android or actual-renderer claim.";
            public int checks,cases;public List<ContractFile55> inputs=new List<ContractFile55>();public List<ContractFile55> outputs=new List<ContractFile55>();
        }
        static ContractFile55 ContractBinding55(string path){var absolute=Path.IsPathRooted(path)?path:Path.Combine(Project,path);return new ContractFile55{path=Path.GetFullPath(absolute).Substring(Project.Length+1).Replace('\\','/'),sha256=Hash(absolute),bytes=new FileInfo(absolute).Length};}
        public static void RunContracts(){
            var result=new ContractReport55{unity=Application.unityVersion,definitionSHA256=Hash(Draft(55)),sourceManifestSHA256=Hash(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/Level055DeviceReview/SourceManifest.json"))};int code=1;
            modelReport=new ModelReport{unity=result.unity,definitionSHA256=result.definitionSHA256};
            string[] inputs={"CurrentReplays.json","Coverage.json","ComponentScenarios.json","VaultCoverage.json","ItemOwnershipCoverage.json","Verification.json"};
            try{
                Check(Application.unityVersion=="2022.3.62f3","Canonical Unity2022 required.");
                Check(result.sourceManifestSHA256=="9277c9af5b8ce31fb76b2c37ca8e2b67f97d7735723885c25cf471db486f3993","Contracts require the exact current93-input production cohort.");
                foreach(string name in inputs)result.inputs.Add(ContractBinding55(Path.Combine(NativeOutput,name)));
                var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(55)));coverage=JsonUtility.FromJson<Cases>(File.ReadAllText(Path.Combine(NativeOutput,"Coverage.json")));components=JsonUtility.FromJson<Cases>(File.ReadAllText(Path.Combine(NativeOutput,"ComponentScenarios.json")));
                vaultFacts=JsonUtility.FromJson<VaultBundle>(File.ReadAllText(Path.Combine(NativeOutput,"VaultCoverage.json")));vaultNoHits.Clear();vaultNoHits.AddRange(vaultFacts.noHits);
                Check(coverage.definitionSHA256==result.definitionSHA256&&components.definitionSHA256==result.definitionSHA256&&vaultFacts.definitionSHA256==result.definitionSHA256,"Passed inputs do not bind the current55 definition.");
                var cases=coverage.cases.Concat(components.cases).ToArray();result.cases=cases.Length;Check(cases.Length==13&&cases.Select(c=>c.name).Distinct().Count()==13,"Require the actual three-natural plus ten-component case packet.");
                ExportMotionCoverage(level,cases);ExportVaultWindows(level,cases);
                foreach(var binding in result.inputs){var current=ContractBinding55(binding.path);Check(current.sha256==binding.sha256&&current.bytes==binding.bytes,"Contract qualification changed a passed input: "+binding.path);}
                foreach(string name in new[]{"MotionAudit.json","MotionCoverage.json","EggCoverage.json","VaultRenderWindows.json"})result.outputs.Add(ContractBinding55(Path.Combine(NativeOutput,name)));
                result.status="PASS_LEVEL55_DATED_MOTION_AND_VAULT_OBSERVATION_CONTRACTS";code=0;Debug.Log(result.status+" checks="+modelReport.checks);
            }catch(Exception error){result.status="FAIL_LEVEL55_DATED_MOTION_AND_VAULT_OBSERVATION_CONTRACTS";result.error=error.ToString();Debug.LogException(error);}
            result.checks=modelReport.checks;File.WriteAllText(Path.Combine(NativeOutput,"ContractVerification.json"),JsonUtility.ToJson(result,true));EditorApplication.Exit(code);
        }
    }
}
#endif
