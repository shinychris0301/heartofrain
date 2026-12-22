#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class TurtleOrb282Verification
    {
        public static void Run()
        {
            string output=Environment.GetEnvironmentVariable("HOTR_ORB282_OUTPUT");
            if (string.IsNullOrEmpty(output) || Environment.GetEnvironmentVariable("HOTR_FORWARD_GOAL_AWARE")!="1")
                throw new InvalidOperationException("Set the goal-aware policy and output directory for the level 282 replay.");
            Directory.CreateDirectory(output);
            const string attempt="bf58485f3ac546a8be11bf38378540e9";
            uint seed=ProfileService.AttemptSeed(attempt);
            Need(seed==3568756956,"Profile refill seed");
            var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C06_L282.json");
            var level=JsonUtility.FromJson<LevelData>(asset.text);
            var player=ChapterSixForwardPlayer.Play(level,unchecked((int)seed),1,502050678);
            Need(player.status=="Won" || player.status=="Out of moves",player.error);
            var replay=ChapterSixForwardPlayer.Replay(level,player);
            File.WriteAllText(Path.Combine(output,"Level282.json"),JsonUtility.ToJson(replay,true));
            File.WriteAllText(Path.Combine(output,"Level282-attempt.txt"),attempt);
            var board=new BoardModel(level,seed);
            for (int i=0;i<replay.actions.Length;i++)
            {
                Need(CampaignReplayRules.Apply(board,replay.actions[i],out var turn,out string error),error);
                if (i!=12) continue;
                var merging=turn.steps.Single(s=>s.kind=="orbRocketMerge");
                var orb=merging.powerSourceSnapshot;
                var swap=turn.steps.First();
                var power=turn.steps.First(s=>s.kind=="power");
                var crossing=turn.steps.TakeWhile(s=>s!=power).Select(s=>s.turtleRoll)
                    .First(t=>t!=null && t.row==orb.y && t.toX+t.direction==orb.x);
                Need(power.powerPlan.kind==8 && power.powerPlan.originX==orb.x && power.powerPlan.originY==orb.y &&
                    turn.steps.SelectMany(s=>s.removed).Count(r=>r.piece.id==orb.id && r.cause=="source")==1 &&
                    turn.steps.SelectMany(s=>s.turtlePowerContacts).All(c=>c.itemId!=orb.id) &&
                    board.Moves==swap.before.moves-1,"The shell must stop at the charging Orb and its combo must resolve once.");
                Debug.Log($"PLAYER282_TURTLE_ORB_OK turn=13 orb={orb.x},{orb.y} shell={crossing.fromX}->{crossing.toX} row={crossing.row} source={orb.id}.");
            }
            Debug.Log($"PLAYER282_REPLAY_OK status={player.status} turns={player.turns} fingerprint={player.terminalFingerprint}");
        }

        static void Need(bool condition,string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
#endif
