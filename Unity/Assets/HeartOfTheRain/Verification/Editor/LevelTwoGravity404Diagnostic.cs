#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;
namespace HeartOfTheRain.Verification {
    public static class LevelTwoGravity404Diagnostic {
        [Serializable] sealed class Phase{public string kind;public int crateHits,crateRemovals,crateFalls,remainingCrates;public int[] createdPowers;}
        [Serializable] sealed class Sample{public string mode,error="";public bool accepted;public int crates,moves;public int[] powers;public List<Phase> phases=new List<Phase>();public Cell[] remainingCrateCells;}
        [Serializable] sealed class Report{public string status="DIAGNOSTIC",scope="Native in-memory comparison at the same Level 2 opening and seed. The alternate policies are not authored, installed or promoted to the campaign; a coinciding endpoint does not prove reference equivalence.";public List<Sample> samples=new List<Sample>();public bool sourceUntouched;}
        public static void Run(){
            string output=Environment.GetEnvironmentVariable("HOTR_REVIEW404_GRAVITY_OUTPUT");if(string.IsNullOrEmpty(output))throw new InvalidOperationException("Explicit output required");
            string path="Assets/HeartOfTheRain/M47/Data/Levels/C01_L002.json",raw=File.ReadAllText(path);var report=new Report();
            foreach(int mode in new[]{0,1,2}){
                var row=new Sample{mode=mode==0?"active falling crates":mode==1?"in-memory anchored crates":"in-memory anchored crates and sealed-segment refill"};report.samples.Add(row);
                try{
                    var level=JsonUtility.FromJson<LevelData>(raw);level.anchoredCrates=mode>0;level.refillBelowFixedObstacles=mode==2;
                    var model=new BoardModel(level,(uint)level.tileSeed);var result=model.Swap(3,4,3,3);row.accepted=result.accepted;
                    foreach(var step in result.steps){var ids=new HashSet<int>(step.before.pieces.Where(p=>p.family=="crate").Select(p=>p.id));row.phases.Add(new Phase{kind=step.kind,crateHits=step.damage.Count(d=>d.family=="crate"),crateRemovals=step.removed.Count(r=>r.piece.family=="crate"),crateFalls=step.motion.Count(m=>ids.Contains(m.id)),remainingCrates=step.after.goals.Single(g=>g.family=="crate").count,createdPowers=step.created.Where(p=>p.family=="power").Select(p=>p.power).ToArray()});}
                    model.Validate();row.moves=model.Moves;row.crates=model.Goals["crate"];row.powers=model.Pieces.Values.Where(p=>p.family=="power").Select(p=>p.power).ToArray();row.remainingCrateCells=model.Pieces.Values.Where(p=>p.family=="crate").Select(p=>new Cell(p.x,p.y)).OrderBy(p=>p.x).ThenBy(p=>p.y).ToArray();
                }catch(Exception e){row.error=e.Message;}
            }
            report.sourceUntouched=raw==File.ReadAllText(path);Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllText(output,JsonUtility.ToJson(report,true));EditorApplication.Exit(report.sourceUntouched?0:1);
        }
    }
}
#endif
