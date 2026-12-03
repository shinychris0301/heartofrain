#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        [Serializable] sealed class StartingAudit
        {
            public string unity, mode;
            public int selections, blockedAtPreview, boardRejected, brokenGuides;
            public List<StartingRow> levels = new List<StartingRow>();
        }
        [Serializable] sealed class StartingRow
        {
            public int level, openingGems, blocked, rejected, broken;
            public List<string> errors = new List<string>();
        }
        static readonly int[] StockKinds = {4,21,7,16};

        [Serializable] sealed class CameraBefore {public string[] genericFirstHint,afterTnt,optionalSecondSwaps;public bool ordinaryTntAccepted; }
        static string CameraPower(Piece p)=>$"{p.power} at {p.x},{p.y} warning={p.CameraTargeted} lock={p.CameraBound}";
        static void RecordCameraBefore(PreLevelAssets assets,string output)
        {
            var level=JsonUtility.FromJson<LevelData>(assets.gameplay.boards.levels[69].text);
            var board=new BoardModel(level);
            var generic=board.LegalSwaps()[0];
            var report=new CameraBefore{genericFirstHint=generic.Select(c=>$"{c.x},{c.y}").ToArray()};
            var first=board.Swap(2,7,3,7);
            report.ordinaryTntAccepted=first.accepted;
            report.afterTnt=board.Pieces.Values.Where(p=>p.family=="power").Select(CameraPower).ToArray();
            var choices=new List<string>();
            foreach(var pair in board.LegalSwaps())
            {
                var next=BoardModel.FromCheckpoint(level,board.Checkpoint());
                next.Swap(pair[0].x,pair[0].y,pair[1].x,pair[1].y);
                var seeker=next.Pieces.Values.FirstOrDefault(p=>p.CameraTargeted&&p.power==11);
                var locked=next.Pieces.Values.FirstOrDefault(p=>p.CameraBound&&p.power==21);
                if(seeker==null||locked==null)continue;
                var tap=next.Tap(seeker.x,seeker.y);
                bool released=tap.steps.SelectMany(s=>s.damage).Any(d=>d.family=="cameraBinding"&&d.id==locked.id&&d.beforeCoverHP==1&&d.afterCoverHP==0);
                choices.Add($"({pair[0].x},{pair[0].y}) -> ({pair[1].x},{pair[1].y}), seeker {seeker.x},{seeker.y}, release {released}");
            }
            report.optionalSecondSwaps=choices.ToArray();
            File.WriteAllText(Path.Combine(output,"CameraReferenceMoves.json"),JsonUtility.ToJson(report,true));
        }

        public static void AuditPlayerStartingPowers()
        {
            var assets = AssetDatabase.LoadAssetAtPath<PreLevelAssets>(PreLevelAsset);
            var report = new StartingAudit { unity = Application.unityVersion, mode = Environment.GetEnvironmentVariable("HOTR_START_TEST_MODE") };
            foreach (int number in Enumerable.Range(51,50))
            {
                var level = JsonUtility.FromJson<LevelData>(assets.gameplay.boards.levels[number-1].text);
                var row = new StartingRow { level = number, openingGems = level.initialTiles.Length };
                report.levels.Add(row);
                var seeds = report.mode=="Before"?new[]{level.tileSeed}:new[]{level.tileSeed}.Concat(level.retryOpeningSeeds);
                foreach(int seed in seeds)
                for (int mask = 0; mask < 16; mask++)
                {
                    report.selections++;
                    var session = new PreLevelSession(new[]{1,1,1,1});
                    var open=typeof(PreLevelSession).GetMethod("Open");
                    if(open.GetParameters().Length==8)
                        open.Invoke(session,new object[]{number,5,null,0,0,"",false,level});
                    else
                    {
                        // The pre-fix HomeLevelFlow supplied the authored data after Open.
                        open.Invoke(session,new object[]{number,5,null,0,0,"",false});
                        typeof(PreLevelViewData).GetField("definition",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(session.View,level);
                    }
                    var model = new BoardModel(level,(uint)seed);
                    var allowed = true;
                    for (int i=0;i<4;i++) if ((mask & (1<<i))!=0) allowed &= session.Toggle(i);
                    if (report.mode!="Before")
                        Require(allowed==(mask==0||(number!=52&&number!=69&&number!=73&&number!=89)),"Unexpected availability on level "+number);
                    if (!allowed) {row.blocked++;report.blockedAtPreview++;Require(session.TryBegin(out var plain)&&plain.powerKinds.Length==0,"A blocked selection polluted the ticket.");continue;}
                    Require(session.TryBegin(out var ticket),"The preview failed to issue a launch ticket.");
                    Require(ticket.powerKinds.SequenceEqual(StockKinds.Where((kind,i)=>(mask & (1<<i))!=0)),"The preview changed a selection.");
                    try
                    {
                        if(!model.TryPlaceStartingPowers(ticket.powerKinds,out var error))
                        { row.rejected++;report.boardRejected++; row.errors.Add(mask+" "+error);continue; }
                        if (!model.MillCartOpeningPending) continue;
                        var a=level.millCartOpeningSwap[0];var b=level.millCartOpeningSwap[1];
                        bool gems=model.At(a.x,a.y).family=="gem" && model.At(b.x,b.y).family=="gem";
                        var turn=model.Swap(a.x,a.y,b.x,b.y);
                        if (!gems || !turn.accepted || !turn.steps.Any(step=>step.kind=="match") || !turn.steps.Any(step=>step.kind=="cartTravel"))
                        {row.broken++;report.brokenGuides++;row.errors.Add(mask+" guide ordinary="+gems+" accepted="+turn.accepted+" phases="+string.Join(",",turn.steps.Select(s=>s.kind))); }
                    }
                    catch(Exception ex){row.rejected++;report.boardRejected++;row.errors.Add(mask+" "+ex.Message);}
                }
            }
            var output=Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_CAPTURE_OUTPUT");
            RecordCameraBefore(assets,output);
            File.WriteAllText(Path.Combine(output,report.mode+".json"),JsonUtility.ToJson(report,true));
            if(report.mode!="Before") Require(report.boardRejected==0 && report.brokenGuides==0,"A legal preview selection broke the opening.");
        }
    }
}
#endif

