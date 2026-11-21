#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;
namespace HeartOfTheRain.Verification {
    public static class FloorReference409Audit {
        [Serializable] sealed class Move {public string kind;public int ax,ay,bx,by;}
        [Serializable] sealed class Moves {public Move[] path;}
        [Serializable] sealed class Row {public int action,moves,remaining,referenceRemaining;public bool accepted;public string reason;public string[] board;}
        [Serializable] sealed class Audit {public string scope="Compare recorded reference inputs and six observed goal totals with current Level 4. Divergent refills are reported, never forced to reproduce one tape.";public List<Row> rows=new List<Row>();public int firstBoardColorMismatches,secondBoardColorMismatches;}
        static readonly string[] First={".RBRGYYG.","GYRGYBGYB","GBYBYGRBR","BGBBGRYRY","BGGRYRYGB","YRYYBYRBY","GGBYRBBYB","GBYRBYYRY",".BBYYRGR."};
        static readonly string[] Second={".RBRGYYG.","GYRGGYGYB","GBBRYBRBR","BGRGYGYRY","BGYBGRYGB","YRGRPRRBY","GGBYRBBYB","GBYRBYYRY",".BBYYRGR."};
        static string[] Rows(BoardModel model)=>Enumerable.Range(0,9).Select(r=>new string(Enumerable.Range(0,9).Select(x=>{var p=model.At(x,8-r);return p==null?'.':p.family=="power"?'P':p.color==1?'G':p.color==2?'R':p.color==4?'Y':p.color==5?'B':'?';}).ToArray())).ToArray();
        static int Difference(string[] a,string[] b)=>Enumerable.Range(0,9).Sum(r=>Enumerable.Range(0,9).Count(x=>a[r][x]!=b[r][x]));
        public static void Run(){string output=Environment.GetEnvironmentVariable("HOTR_REVIEW409_OUTPUT");var l=JsonUtility.FromJson<LevelData>(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L004.json").text);var model=new BoardModel(l,759);var moves=JsonUtility.FromJson<Moves>(File.ReadAllText(Path.Combine(output,"ReferenceMoves.json")));var audit=new Audit();int[] expected={73,69,60,56,50,40};foreach(var m in moves.path){var result=m.kind=="tap"?model.Tap(m.ax,m.ay):model.Swap(m.ax,m.ay,m.bx,m.by);var row=new Row{action=audit.rows.Count+1,moves=model.Moves,remaining=model.Goals["floor"],referenceRemaining=audit.rows.Count<6?expected[audit.rows.Count]:-1,accepted=result.accepted,reason=result.reason,board=Rows(model)};audit.rows.Add(row);if(row.action==1)audit.firstBoardColorMismatches=Difference(row.board,First);if(row.action==2)audit.secondBoardColorMismatches=Difference(row.board,Second);if(!result.accepted)break;}File.WriteAllText(Path.Combine(output,"ReferenceAudit.json"),JsonUtility.ToJson(audit,true));EditorApplication.Exit(0);}
    }
}
#endif
