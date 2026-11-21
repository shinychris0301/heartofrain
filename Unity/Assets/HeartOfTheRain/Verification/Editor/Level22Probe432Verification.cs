#if UNITY_EDITOR
using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using HeartOfTheRain.M46;
namespace HeartOfTheRain.Verification {
 public static class Level22Probe432Verification {
  [Serializable] sealed class Row {public int seed,moves,crates,lights,closed,firstCrates,firstLights;public bool colorsPreserved,accepted,firstAccepted;}
  [Serializable] sealed class Report {public string status="RUNNING",error="";public int trials;public List<Row> rows=new List<Row>();}
  public static void Run(){var report=new Report();int exit=1;try{var assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");var level=JsonUtility.FromJson<LevelData>(assets.levels[21].text);for(uint seed=58222;seed<58350;seed++){var board=new BoardModel(level,seed);board.ValidateCampaignOpening();bool colors=level.initialTiles.All(t=>board.At(t.x,t.y)?.color==t.color);var free=board.UseFreeOpeningAxe();board.Validate();var row=new Row{seed=(int)seed,moves=board.Moves,crates=board.Goals["crate"],lights=board.Goals["rainlight"],closed=board.Pieces.Values.Count(p=>p.family=="cabinet"&&p.IsAnchor&&p.hp==5),colorsPreserved=colors,accepted=free.accepted};row.firstAccepted=board.Swap(4,7,4,6).accepted;row.firstCrates=board.Goals["crate"];row.firstLights=board.Goals["rainlight"];report.rows.Add(row);report.trials++;}report.status="PASS_LEVEL22_PROBE432";exit=0;}catch(Exception e){report.status="FAIL_LEVEL22_PROBE432";report.error=e.ToString();}var output=Environment.GetEnvironmentVariable("HOTR_REVIEW432_NATIVE_OUTPUT");Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"SeedProbe.json"),JsonUtility.ToJson(report,true));EditorApplication.Exit(exit);}
 }
}
#endif
