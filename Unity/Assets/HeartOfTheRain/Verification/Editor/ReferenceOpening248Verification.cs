#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using HeartOfTheRain.M46;

namespace HeartOfTheRain.Verification {
    public static class ReferenceOpening248Verification {
        [Serializable] sealed class Report {
            public string status="INCOMPLETE",error="",scope="Native Unity model opening and one guided swap; no human difficulty or full reference parity";
            public int checks,beforeMoves,beforeCrates,afterMoves,afterCrates;
        }
        public static void Run() {
            var report=new Report();
            try {
                void Check(bool value,string message){report.checks++;if(!value)throw new InvalidOperationException(message);}
                var path="Assets/HeartOfTheRain/M47/Data/Levels/C01_L001.json";
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                Check(asset!=null,"Active Level 1 asset missing");
                var level=JsonUtility.FromJson<LevelData>(asset.text);
                Check(level!=null&&level.globalLevel==1&&level.columns==9&&level.rows==9&&level.movesProposal==30,"Opening dimensions or budget differ");
                Check(level.activeCells!=null&&level.activeCells.Length==81&&level.initialTiles!=null&&level.initialTiles.Length==36,"Opening cell coverage differs");
                Check(level.obstacles!=null&&level.obstacles.Length==45&&level.obstacles.All(o=>o.family=="crate"&&o.hp==1&&o.y>=0&&o.y<=4),"Lower crate field differs");
                Check(level.obstacles.Select(o=>o.x+9*o.y).Distinct().Count()==45,"Duplicate crate cell");
                Check(level.goals!=null&&level.goals.Length==1&&level.goals[0].family=="crate"&&level.goals[0].count==45,"Crate objective differs");
                var board=new BoardModel(level,(uint)level.tileSeed);board.ValidateCampaignOpening();
                report.beforeMoves=board.Moves;report.beforeCrates=board.Goals["crate"];
                var turn=board.Swap(5,6,5,5);Check(turn.accepted,"Observed first swap was rejected: "+turn.reason);
                board.Validate();report.afterMoves=board.Moves;report.afterCrates=board.Goals["crate"];
                Check(report.beforeMoves==30&&report.beforeCrates==45&&report.afterMoves==29&&report.afterCrates==42,"First contact counter differs from recorded reference");
            } catch(Exception error) {report.error=error.ToString();}
            report.status=report.error==""?"PASS_REFERENCE_OPENING248":"FAIL_REFERENCE_OPENING248";
            string output=Environment.GetEnvironmentVariable("HOTR_REFERENCE248_OUTPUT");
            if(string.IsNullOrEmpty(output))throw new InvalidOperationException("Explicit output required");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.WriteAllText(output,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.error==""?0:1);
        }
    }
}
#endif
