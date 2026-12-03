#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoTurtle53Verification
    {
        [Serializable] sealed class ItemTargetRow {public int actorId,itemId,targetId;public float originalRollTime,detachedPowerTime;public int originalBefore,originalAfter,powerBefore,powerAfter;}
        [Serializable] sealed class ItemTargetRepair {public string status="RUNNING",error="",scope="Verification-only metadata repair. Fresh actual native controlled53 replay qualifies original shell HP3-to2 clock separately from later detached power HP2-to1. Runtime/model/data and existing visual proofs are unchanged.";public int checks;public string beforeBundleSHA256,afterBundleSHA256;public List<ItemTargetRow> items=new List<ItemTargetRow>();}
        public static void RunItemTargetContractRepair()
        {
            string output=Path.Combine(ReviewRoot,"ItemTargetContractRepair");Directory.CreateDirectory(output);var report=new ItemTargetRepair();int code=1;
            void Need(bool value,string why){report.checks++;if(!value)throw new InvalidOperationException(why);}
            try{
                string bundlePath=Path.Combine(NativeOutput,"ComponentScenarios.json");report.beforeBundleSHA256=Hash(bundlePath);var original=JsonUtility.FromJson<Cases>(File.ReadAllText(bundlePath));var oldCase=original.cases.Single(c=>c.name=="ThreeItemsHP3Stages");
                Need(report.beforeBundleSHA256=="90b11384ab9ecc88a25c5ee1e9c8f59329c6bbf5b15f8417451e75f180a87c42"&&oldCase.itemExpectations.Count==3,"Repair must start from exact qualified old component bundle.");
                modelReport=new ModelReport();components=new Cases{definitionSHA256=Hash(Draft(53))};var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(53)));HP3ItemStages(level);report.checks+=modelReport.checks;var updated=components.cases.Single();
                Need(updated.definitionSHA256==oldCase.definitionSHA256&&updated.route.actions[0].before==oldCase.route.actions[0].before&&updated.route.actions[0].after==oldCase.route.actions[0].after,"Repair changed component definition, opening or settled result.");
                var expected=JsonUtility.FromJson<Case>(JsonUtility.ToJson(oldCase));var raw=JsonUtility.FromJson<TurnResult>(File.ReadAllText(Path.Combine(NativeOutput,"ComponentTurns/ThreeItemsHP3Stages.json")));File.WriteAllText(Path.Combine(output,"AfterRawTurn.json"),JsonUtility.ToJson(raw,true));
                foreach(var item in updated.itemExpectations){
                    var previous=expected.itemExpectations.Single(e=>e.actorId==item.actorId&&e.itemId==item.itemId);Need(previous.downstreamHitLocalTime==-1,"Unexpected old field value.");var roll=raw.steps.Single(s=>s.turtleRoll?.actorId==item.actorId&&s.turtleRoll.sourceId==item.rollSourceId);var hit=roll.damage.Single(d=>d.id==item.downstreamTargetId);var source=raw.steps.Single(s=>s.powerActivationId==item.triggerSourceId&&s.powerSourceSnapshot?.id==item.itemId);var later=source.damage.Single(d=>d.id==item.downstreamTargetId);
                    Need(hit.beforeHP==3&&hit.afterHP==2&&Math.Abs(hit.time-.54f)<.000002f&&item.downstreamHitLocalTime==hit.time,"Exported time must be the original shell's exact HP3-to2 hit.");Need(later.beforeHP==2&&later.afterHP==1&&later.time>hit.time&&item.downstreamHitLocalTime!=later.time,"Later detached-power HP2-to1 contact cannot replace the original shell clock.");
                    Need(roll.after.pieces.Any(p=>p.id==hit.id&&p.hp==2&&p.x==1&&p.y==item.row)&&roll.turtleRoll.toX==2&&roll.removed.All(p=>p.piece.id!=hit.id),"Original survivor must retain its identity, HP and position and brake the shell.");
                    previous.downstreamHitLocalTime=hit.time;report.items.Add(new ItemTargetRow{actorId=item.actorId,itemId=item.itemId,targetId=hit.id,originalRollTime=hit.time,detachedPowerTime=later.time,originalBefore=hit.beforeHP,originalAfter=hit.afterHP,powerBefore=later.beforeHP,powerAfter=later.afterHP});
                }
                Need(JsonUtility.ToJson(expected)==JsonUtility.ToJson(updated),"Regeneration changed a component field beyond its three target-clock values.");original.cases[original.cases.IndexOf(oldCase)]=updated;File.WriteAllText(bundlePath,JsonUtility.ToJson(original,true));report.afterBundleSHA256=Hash(bundlePath);report.status="PASS_LEVEL53_ITEM_TARGET_CONTRACT_REPAIR";code=0;Debug.Log(report.status+" checks="+report.checks);
            }catch(Exception e){report.status="FAIL_LEVEL53_ITEM_TARGET_CONTRACT_REPAIR";report.error=e.ToString();Debug.LogException(e);}
            File.WriteAllText(Path.Combine(output,"Verification.json"),JsonUtility.ToJson(report,true));EditorApplication.Exit(code);
        }
    }
}
#endif
