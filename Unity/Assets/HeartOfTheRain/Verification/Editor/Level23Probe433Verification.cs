#if UNITY_EDITOR
using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using HeartOfTheRain.M46;
namespace HeartOfTheRain.Verification {
 public static class Level23Probe433Verification {
  [Serializable] sealed class Row {public int seed,legal,firstBeds,firstLights,firstFloor,firstVacant,toolBeds,toolLights,toolFloor,toolVacant;public bool colorsPreserved,firstAccepted,toolAccepted;}
  [Serializable] sealed class Report {public string status="RUNNING",error="";public int trials;public List<Row> rows=new List<Row>();}
  public static void Run(){var r=new Report();int exit=1;try{var a=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");var l=JsonUtility.FromJson<LevelData>(a.levels[22].text);for(uint seed=58223;seed<58351;seed++){var b=new BoardModel(l,seed);b.ValidateCampaignOpening();var row=new Row{seed=(int)seed,legal=b.LegalSwaps().Count,colorsPreserved=l.initialTiles.All(t=>b.At(t.x,t.y).color==t.color)};row.firstAccepted=b.Swap(0,7,0,6).accepted;row.firstBeds=b.Goals["violet"];row.firstLights=b.Goals["rainlight"];row.firstFloor=b.Goals["floor"];row.firstVacant=b.Active.Count-b.Pieces.Count;b=new BoardModel(l,seed);var stock=new BoosterInventory();row.toolAccepted=b.UseBooster(BoosterKind.Axe,2,5,stock).accepted;row.toolBeds=b.Goals["violet"];row.toolLights=b.Goals["rainlight"];row.toolFloor=b.Goals["floor"];row.toolVacant=b.Active.Count-b.Pieces.Count;r.rows.Add(row);r.trials++;}r.status="PASS_LEVEL23_PROBE433";exit=0;}catch(Exception e){r.status="FAIL_LEVEL23_PROBE433";r.error=e.ToString();}var output=Environment.GetEnvironmentVariable("HOTR_REVIEW433_NATIVE_OUTPUT");Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"SeedProbe.json"),JsonUtility.ToJson(r,true));EditorApplication.Exit(exit);}
 }
}
#endif
