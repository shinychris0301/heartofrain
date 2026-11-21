#if UNITY_EDITOR
using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using HeartOfTheRain.M46;
namespace HeartOfTheRain.Verification {
 public static class Level25Probe435Verification {
  [Serializable] sealed class Candidate {public int seed,moves,beds,coins,lights,floor,color,hp,distance;}
  [Serializable] sealed class Report {public string status="PASS_LEVEL25_PROBE435",error="";public int tried;public Candidate best;}
  public static void Run(){var r=new Report();int exit=0;try{var l=JsonUtility.FromJson<LevelData>(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L025.json").text);for(int i=0;i<256;i++){var b=new BoardModel(l,(uint)(58225+i));var t=b.Swap(4,8,4,7);if(!t.accepted)throw new InvalidOperationException("Reference first gesture rejected");b.Validate();var s=b.Pieces.Values.FirstOrDefault(p=>p.family=="safe"&&p.IsAnchor);var c=new Candidate{seed=58225+i,moves=b.Moves,beds=b.Goals["violet"],coins=b.Goals["coin"],lights=b.Goals["rainlight"],floor=b.Goals["floor"],color=s==null?-1:s.color,hp=s==null?0:s.hp};c.distance=Math.Abs(c.beds-35)*3+(c.color==4?Math.Abs(c.hp-20):c.color==5?c.hp+20:50)+Math.Abs(c.coins-8)*20+Math.Abs(c.lights-8)*20+Math.Abs(c.floor-72)*2;r.tried++;if(r.best==null||c.distance<r.best.distance)r.best=c;}}catch(Exception e){r.status="FAIL_LEVEL25_PROBE435";r.error=e.ToString();exit=1;}File.WriteAllText(Environment.GetEnvironmentVariable("HOTR_REVIEW435_PROBE"),JsonUtility.ToJson(r,true));EditorApplication.Exit(exit);}
 }
}
#endif
