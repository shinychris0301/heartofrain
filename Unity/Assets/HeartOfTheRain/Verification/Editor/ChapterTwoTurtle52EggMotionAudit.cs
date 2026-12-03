#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoTurtle52Verification
    {
        [Serializable] sealed class EggMotionWitness { public int actionIndex,rawStepIndex,id,fromX,fromY,toX,toY,hpBefore,hpAfter; }
        [Serializable] sealed class EggMotionCase { public string name;public bool component;public int seed,commands;public List<EggMotionWitness> falls=new List<EggMotionWitness>(); }
        [Serializable] sealed class EggMotionReport { public string status="RUNNING",error="",scope="Read-only actual native model replay scan. Zero means the qualified route has no existing-egg gravity motion, not that egg gravity is disabled. No runtime/data edits or Android claim.";public List<EggMotionCase> cases=new List<EggMotionCase>(); }
        [Serializable] sealed class EggScanComponent { public string name,definitionJson,initialCheckpointJson;public int seed;public CampaignReplay route; }
        [Serializable] sealed class EggScanBundle { public EggScanComponent[] cases; }
        [Serializable] sealed class EggCoverageCase { public string name;public bool component;public CampaignReplay route;public List<EggMotionWitness> eggExpectations; }
        [Serializable] sealed class EggCoverageBundle { public int version=1,level=52;public string definitionSHA256;public List<EggCoverageCase> cases=new List<EggCoverageCase>(); }
        public static void RunEggScan()
        {
            var result=new EggMotionReport();int code=1;
            var coverage=new EggCoverageBundle{definitionSHA256=Hash(Draft(52))};
            try {
                var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(52)));
                void Scan(string name,LevelData definition,CampaignReplay route,BoardCheckpoint checkpoint,bool component) {
                    var board=checkpoint==null?new BoardModel(definition,(uint)route.seed):BoardModel.FromCheckpoint(definition,checkpoint);
                    var row=new EggMotionCase{name=name,component=component,seed=route.seed,commands=route.actions.Length};result.cases.Add(row);
                    for(int action=0;action<route.actions.Length;action++) {
                        if(!CampaignReplayRules.Apply(board,route.actions[action],out var turn,out string error))throw new InvalidOperationException(error);
                        for(int stepIndex=0;stepIndex<turn.steps.Count;stepIndex++) {
                            var step=turn.steps[stepIndex];foreach(var m in step.motion.Where(m=>!m.spawned&&m.fromY>m.toY&&step.before.pieces.Any(p=>p.id==m.id&&p.family=="egg")))
                            {
                                var before=step.before.pieces.Single(p=>p.id==m.id);var after=step.after.pieces.Single(p=>p.id==m.id);
                                if(before.hp!=1||after.hp!=1||m.spawned)throw new InvalidOperationException("Existing-egg motion changed identity/HP or was a top birth.");
                                row.falls.Add(new EggMotionWitness{actionIndex=action,rawStepIndex=stepIndex,id=m.id,fromX=(int)m.fromX,fromY=(int)m.fromY,toX=(int)m.toX,toY=(int)m.toY,hpBefore=before.hp,hpAfter=after.hp});
                            }
                        }
                    }
                    if(!component)coverage.cases.Add(new EggCoverageCase{name=name,component=false,route=route,eggExpectations=row.falls});
                }
                var routes=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(ReviewRoot,"Native/CurrentReplays.json")));
                foreach(var route in routes.runs)Scan("Natural_"+route.seed,level,route,null,false);
                var components=JsonUtility.FromJson<EggScanBundle>(File.ReadAllText(Path.Combine(ReviewRoot,"Native/ComponentScenarios.json")));
                foreach(var c in components.cases)Scan(c.name,JsonUtility.FromJson<LevelData>(c.definitionJson),c.route,string.IsNullOrEmpty(c.initialCheckpointJson)?null:JsonUtility.FromJson<BoardCheckpoint>(c.initialCheckpointJson),true);
                result.status="PASS_LEVEL52_EXISTING_EGG_MOTION_SCAN";code=0;
            } catch(Exception e) {result.status="FAIL_LEVEL52_EXISTING_EGG_MOTION_SCAN";result.error=e.ToString();Debug.LogException(e);}
            File.WriteAllText(Path.Combine(ReviewRoot,"Native/EggMotionAudit.json"),JsonUtility.ToJson(result,true));if(code==0)File.WriteAllText(Path.Combine(ReviewRoot,"Native/EggCoverage.json"),JsonUtility.ToJson(coverage,true));Debug.Log(result.status);EditorApplication.Exit(code);
        }
    }
}
#endif
