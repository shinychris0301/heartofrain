#if UNITY_EDITOR
using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEditor;using UnityEngine;using HeartOfTheRain.M46;
namespace HeartOfTheRain.Verification {
 public static class SpiritRefill439Diagnostic {
  [Serializable] class Row {public bool internalRefill;public string status;public int pieces,moves,spirits,beds,topMoved,topDestroyed,spawned,internalSpawns,slides;}
  [Serializable] class Report {public string status="DIAGNOSTIC439",error;public List<Row> rows=new List<Row>();}
  public static void Run(){var r=new Report();int code=0;try{foreach(bool allow in new[]{true,false}){var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels439/C01_L027");var source=prior?prior:AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L027.json");var l=JsonUtility.FromJson<LevelData>(source.text);l.refillBelowFixedObstacles=allow;var b=new BoardModel(l);var top=b.Pieces.Values.Where(p=>p.family=="gem"&&p.y>=8).Select(p=>p.id).ToHashSet();var turn=b.Swap(5,1,6,1);var motions=turn.steps.SelectMany(s=>s.motion).ToArray();r.rows.Add(new Row{internalRefill=allow,status=b.Status,pieces=b.Pieces.Count,moves=b.Moves,spirits=b.Goals["ghost"],beds=b.Goals["violet"],topMoved=motions.Where(m=>top.Contains(m.id)).Select(m=>m.id).Distinct().Count(),topDestroyed=turn.steps.SelectMany(s=>s.removed).Count(p=>top.Contains(p.piece.id)),spawned=motions.Count(m=>m.spawned),internalSpawns=motions.Count(m=>m.spawned&&m.fromY<l.rows),slides=motions.Count(m=>m.fromX!=m.toX)});}}catch(Exception e){r.error=e.ToString();code=1;}File.WriteAllText(Environment.GetEnvironmentVariable("HOTR_REFILL439_DIAGNOSTIC"),JsonUtility.ToJson(r,true));EditorApplication.Exit(code);}
 }
}
#endif
