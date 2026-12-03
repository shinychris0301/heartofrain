#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class PlayerObstacleContacts
    {
        [Serializable] sealed class HitRecord
        {
            public string family, tool, reason, goalsBefore, goalsAfter;
            public int x, y, touchedId, ownerId, hpBefore, hpAfter, stockBefore, stockAfter, charges;
            public int movesBefore, movesAfter, turnBefore, turnAfter, contacts, damage, removed, floorEvents, rolls;
            public bool saveAllowed, accepted, unchangedCheckpoint, targetAffected;
        }

        [Serializable] sealed class Stage
        {
            public int level, activeCells;
            public string openingObstacles;
            public List<HitRecord> actions = new List<HitRecord>();
        }

        [Serializable] sealed class Report
        {
            public string unity, status, error;
            public List<Stage> stages = new List<Stage>();
        }

        static void Need(bool pass, string error)
        {
            if (!pass) throw new InvalidOperationException(error);
        }

        static string Goals(BoardModel board)
        {
            return string.Join(" ", board.Goals.OrderBy(g => g.Key).Select(g => g.Key + "=" + g.Value));
        }

        static HitRecord Probe(Stage stage, BoardModel original, int x, int y, BoosterKind kind, bool save = true)
        {
            var board = BoardModel.FromCheckpoint(original.Level, original.Checkpoint());
            string before = JsonUtility.ToJson(board.Checkpoint());
            var piece = board.At(x, y);
            int owner = piece == null ? 0 : piece.FootprintOwnerId == 0 ? piece.id : piece.FootprintOwnerId;
            var stock = new BoosterInventory();
            var action = new HitRecord { x=x, y=y, tool=kind.ToString(), saveAllowed=save, family=piece?.family ?? "empty",
                touchedId=piece?.id ?? 0, ownerId=owner, hpBefore=piece?.hp ?? 0,
                stockBefore=stock.Count(kind), goalsBefore=Goals(board), movesBefore=board.Moves, turnBefore=board.Turn };
            stage.actions.Add(action);
            var result = board.UseBooster(kind, x, y, stock, () => { action.charges++; return save; });
            var step = result.steps.FirstOrDefault(s => s.kind == "booster");
            action.accepted=result.accepted; action.reason=result.reason;
            action.contacts=step?.booster.contacts.Length ?? 0; action.damage=step?.damage.Count ?? 0;
            action.removed=step?.removed.Count ?? 0; action.floorEvents=step?.floorChanges.Count ?? 0;
            action.rolls=result.steps.Count(s => s.turtleRoll != null);
            action.targetAffected=step != null && (step.damage.Any(d => d.id == owner) || step.removed.Any(d => d.piece.id == owner)
                || step.floorChanges.Any(c => c.x == x && c.y == y) || action.rolls > 0);
            action.hpAfter=board.Pieces.Values.FirstOrDefault(p => p.id == owner)?.hp ?? 0;
            action.stockAfter=stock.Count(kind); action.goalsAfter=Goals(board); action.movesAfter=board.Moves; action.turnAfter=board.Turn;
            string settled=JsonUtility.ToJson(board.Checkpoint()); action.unchangedCheckpoint=before == settled;
            Need(action.movesBefore == board.Moves && action.turnBefore == board.Turn, "Tool advanced a move");
            Need(stock.Count(kind) == action.stockBefore - (result.accepted ? 1 : 0), "Wrong inventory decrement");
            Need(result.accepted ? save && action.charges == 1 : action.unchangedCheckpoint, "Rejected or accepted command transaction mismatch");
            return action;
        }

        static void Inspect(Stage stage, LevelData level, bool beforeFix)
        {
            var board = new BoardModel(level);
            board.Validate(); stage.activeCells=board.Active.Count;
            var obstacles=board.Pieces.Values.Where(p => p.IsAnchor && p.family != "gem" && p.family != "power");
            stage.openingObstacles=string.Join(" ", obstacles.GroupBy(p => p.family).OrderBy(g => g.Key).Select(g => g.Key + "=" + g.Count()));
            if (board.MillCartOpeningPending)
            {
                var body=obstacles.First();
                var denied=Probe(stage, board, body.x, body.y, BoosterKind.Hammer);
                Need(!denied.accepted && denied.charges == 0, "Guided swap was bypassed");
                var swap=level.millCartOpeningSwap;
                Need(board.Swap(swap[0].x, swap[0].y, swap[1].x, swap[1].y).accepted, "Guided swap failed");
            }
            foreach (var group in board.Pieces.Values.Where(p => p.family != "gem" && p.family != "power").GroupBy(p => p.family).OrderBy(g => g.Key))
            {
                // The most distant footprint alias exercises the same path as a player's edge tap.
                var target=group.OrderBy(p => p.IsAnchor).ThenBy(p => p.y).ThenBy(p => p.x).First();
                var hit=Probe(stage, board, target.x, target.y, BoosterKind.Hammer);
                if (target.family == "referencevault")
                    Need(beforeFix || (!hit.accepted && hit.charges == 0), "Closed colour lock charged the Hammer");
                if (target.family == "camera" && level.cameraBindingVersion == 1)
                    Need(!hit.accepted && hit.charges == 0, "Paid Hammer damaged or charged on a Camera");
                if (target.family == "ironseal" || target.family == "swordrack" || target.family == "syrupbottle")
                    Need(hit.targetAffected, "Tool missed the authored target " + target.family);
            }
            if (level.referenceVault?.phases?.Length > 0)
            {
                var v=level.referenceVault;
                for(int y=v.y; y<v.y+v.height; y++) for(int x=v.x; x<v.x+v.width; x++)
                {
                    var hit=Probe(stage,board,x,y,BoosterKind.Hammer);
                    Need(!hit.targetAffected && hit.hpAfter == hit.hpBefore, "Direct tool damaged colour lock");
                    Need(beforeFix || (!hit.accepted && hit.charges == 0), "Footprint alias charged the Hammer");
                }
                var line=Probe(stage,board,v.x,v.y,BoosterKind.Axe);
                Need(line.accepted && line.charges == 1 && line.removed+line.damage+line.floorEvents>0, "A mixed lock/target line was rejected");
            }
            if (level.globalLevel == 77 || level.globalLevel == 93)
            {
                var bare=board.Active.Except(board.Pieces.Keys).OrderBy(k=>k).ToArray();
                Need(bare.Length == 16, "Expected two exposed rows of soil");
                foreach(int key in bare)
                {
                    int x=key%level.columns, y=key/level.columns;
                    var hit=Probe(stage,board,x,y,BoosterKind.Hammer);
                    Need(beforeFix || (hit.accepted && hit.floorEvents == 1 && hit.targetAffected), "Hammer missed its soil target");
                }
                int row=bare[0]/level.columns;
                var ram=Probe(stage,board,0,row,BoosterKind.Ram);
                Need(beforeFix || (ram.accepted && ram.floorEvents == level.columns), "Ram missed exposed soil in its row");
                var axe=Probe(stage,board,0,row,BoosterKind.Axe);
                Need(beforeFix || (axe.accepted && axe.targetAffected), "Axe skipped exposed soil in its column");
                var failedSave=Probe(stage,board,0,row,BoosterKind.Hammer,false);
                Need(!failedSave.accepted && (beforeFix || failedSave.charges == 1), "Save failure spent the Hammer");
                var retry=BoardModel.FromCheckpoint(level,board.Checkpoint());
                retry.UseBooster(BoosterKind.Hammer,0,row,new BoosterInventory());
                if(retry.At(0,row)==null)
                {
                    var repeat=Probe(stage,retry,0,row,BoosterKind.Hammer);
                    Need(!repeat.accepted && repeat.charges==0, "Spent another Hammer on cleared empty ground");
                }
            }
        }

        public static void RunBefore() { Execute(true); }
        public static void Run() { Execute(false); }

        static void Execute(bool beforeFix)
        {
            var report=new Report {unity=Application.unityVersion};
            try
            {
                for(int n=51; n<=100; n++)
                {
                    string path=Path.Combine(Application.dataPath,$"HeartOfTheRain/M47/Data/Levels/C02_L{n:D3}.json");
                    var stage=new Stage {level=n}; report.stages.Add(stage);
                    Inspect(stage,JsonUtility.FromJson<LevelData>(File.ReadAllText(path)),beforeFix);
                }
                report.status="PASS";
            }
            catch(Exception error) {report.error=error.ToString(); report.status="FAIL"; Debug.LogException(error);}
            var output=Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_OUTPUT");
            File.WriteAllText(Path.Combine(output,beforeFix?"Before.json":"Contacts.json"),JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status=="PASS"?0:1);
        }
    }
}
#endif
