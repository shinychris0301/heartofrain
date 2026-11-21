#if UNITY_EDITOR
using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using HeartOfTheRain.M46;
namespace HeartOfTheRain.Verification {
 public static class Level26Probe437Verification {
  [Serializable] sealed class Candidate {public int seed,moves,crates,emeralds,floor,sections,distance;}
  [Serializable] sealed class Report {public string status="PASS_LEVEL26_PROBE437",error="";public int tried;public Candidate best;}
  public static void Run(){var r=new Report();int exit=0;try{var l=JsonUtility.FromJson<LevelData>(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L026.json").text);for(int i=0;i<128;i++){var b=new BoardModel(l,(uint)(58226+i));var t=b.Tap(4,10);if(!t.accepted)throw new InvalidOperationException("Center Rocket rejected");b.Validate();var c=new Candidate{seed=58226+i,moves=b.Moves,crates=b.Goals["crate"],emeralds=b.Goals["emerald"],floor=b.Goals["floor"],sections=b.Pieces.Values.Where(p=>p.family=="emerald"&&p.IsAnchor).Sum(p=>p.hp)};c.distance=Math.Abs(c.crates-6)*20+Math.Abs(c.emeralds-6)*100+Math.Abs(c.floor-97)*10+Math.Abs(c.sections-52)*3;r.tried++;if(r.best==null||c.distance<r.best.distance)r.best=c;}}catch(Exception e){r.status="FAIL_LEVEL26_PROBE437";r.error=e.ToString();exit=1;}File.WriteAllText(Environment.GetEnvironmentVariable("HOTR_REVIEW437_PROBE"),JsonUtility.ToJson(r,true));EditorApplication.Exit(exit);}
 }
}
#endif
