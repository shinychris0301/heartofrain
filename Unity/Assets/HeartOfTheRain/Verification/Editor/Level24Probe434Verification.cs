#if UNITY_EDITOR
using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using HeartOfTheRain.M46;
namespace HeartOfTheRain.Verification {
 public static class Level24Probe434Verification {
  [Serializable] sealed class Row {public int seed,moves,ghosts,lights,closed;public bool accepted,colorsPreserved;}
  [Serializable] sealed class Report {public string status="RUNNING",error="";public int trials;public List<Row> rows=new List<Row>();}
  public static void Run(){var r=new Report();int exit=1;try{var assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");var l=JsonUtility.FromJson<LevelData>(assets.levels[23].text);for(uint seed=58224;seed<58352;seed++){var b=new BoardModel(l,seed);b.ValidateCampaignOpening();bool colors=l.initialTiles.All(t=>b.At(t.x,t.y)?.color==t.color);var turn=b.Swap(2,9,2,8);r.rows.Add(new Row{seed=(int)seed,accepted=turn.accepted,colorsPreserved=colors,moves=b.Moves,ghosts=b.Goals["ghost"],lights=b.Goals["rainlight"],closed=b.Pieces.Values.Count(p=>p.family=="cabinet"&&p.IsAnchor&&p.hp==5)});r.trials++;}r.status="PASS_LEVEL24_PROBE434";exit=0;}catch(Exception e){r.status="FAIL_LEVEL24_PROBE434";r.error=e.ToString();}var output=Environment.GetEnvironmentVariable("HOTR_REVIEW434_NATIVE_OUTPUT");Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"SeedProbe.json"),JsonUtility.ToJson(r,true));EditorApplication.Exit(exit);}
 }
}
#endif
