#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        [Serializable] sealed class CrossingWitness
        {
            public uint seed;
            public int level,accepted,settled,sourceRemovals,orbId,shellStopsAtX;
            public string status,terminalFingerprint;
        }

        static IEnumerator PlayReportedPlayerAttempt(GameplayScreen game,GameplayHUD hud,string witnessPath)
        {
            var replay=JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(witnessPath));
            bool crossingLevel=replay.level==282;
            Require(crossingLevel?replay.actions.Length==24:replay.level==269&&replay.actions.Length==25,"Invalid recorded player attempt");
            var row=new CrossingWitness{level=replay.level,seed=unchecked((uint)replay.seed)};
            game.Load(row.level-1,row.seed);game.ReviewInputBlocked=false;game.DeferTerminalPresentation=true;
            do{yield return null;}while(game.Busy||!game.InitializationComplete);
            var camera=ArtField<Camera>(game,"view");
            var root=ArtField<Transform>(game,"root");var board=game.Model;
            Vector2 Point(int x,int y)=>camera.WorldToScreenPoint(root.TransformPoint(new Vector3(
                x-(board.Level.columns-1)*.5f,y-(board.Level.rows-1)*.5f)));
            void Accepted(TurnResult turn)
            {
                row.accepted++;
                if(!crossingLevel||row.accepted!=13)return;
                var orb=turn.steps.Single(s=>s.kind=="orbRocketMerge").powerSourceSnapshot;
                var power=turn.steps.First(s=>s.kind=="power");
                var crossing=turn.steps.TakeWhile(s=>s!=power).Select(s=>s.turtleRoll)
                    .First(t=>t!=null&&t.row==orb.y&&t.toX+t.direction==orb.x);
                row.orbId=orb.id;row.shellStopsAtX=crossing.toX;
                row.sourceRemovals=turn.steps.SelectMany(s=>s.removed).Count(r=>r.piece.id==orb.id&&r.cause=="source");
                Require(orb.x==4&&orb.y==7&&crossing.toX==5&&row.sourceRemovals==1&&power.powerPlan.kind==8,
                    "The visible player's Orb/Rocket did not resolve once after the Turtle stopped");
            }
            void Settled(string status){row.settled++;}
            game.ModelTurnAccepted+=Accepted;game.TurnSettled+=Settled;
            try
            {
                foreach(var move in replay.actions)
                {
                    captureDeadline=EditorApplication.timeSinceStartup+100;
                    int number=board.Turn+1;
                    if(number==1&&!crossingLevel)
                    {
                        var opening=CapturePlate($"Witness{row.level}-Opening.png");
                        while(opening.MoveNext())yield return opening.Current;
                    }
                    if(number==13&&crossingLevel)
                    {
                        var before=CapturePlate("Witness282-Before.png");
                        while(before.MoveNext())yield return before.Current;
                    }
                    Require(CampaignReplayRules.Fingerprint(board)==move.before,$"Witness differs before gesture {number}");
                    game.playbackSpeed=number==13&&crossingLevel?1:48;
                    var from=Point(move.ax,move.ay);var to=move.kind=="tap"?from:Point(move.bx,move.by);
                    game.ReviewInputBlocked=false;
                    ResumeEditorPause(game,hud);
                    Require(game.VerificationPlayerGesture(from,to),$"Recorded gesture {number} was rejected");
                    game.ReviewInputBlocked=true;
                    bool photographed=false;
                    do
                    {
                        yield return null;
                        ResumeEditorPause(game,hud);
                        if(number==13 && crossingLevel && !photographed && game.VerificationPlaybackKind=="orbRocketMerge")
                        {
                            var merge=CapturePlate("Witness282-Merge.png");
                            while(merge.MoveNext())yield return merge.Current;
                            photographed=true;
                        }
                    }while(game.Busy);
                    board.Validate();
                    Require(CampaignReplayRules.Fingerprint(board)==move.after&&row.accepted==number&&row.settled==number,
                        $"Witness or settlement mismatch after gesture {number}");
                    if(number==13&&crossingLevel)
                    {
                        Require(photographed,"Missing normal-speed Orb/Rocket merge pose");
                        var after=CapturePlate("Witness282-After.png");
                        while(after.MoveNext())yield return after.Current;
                    }
                }
                row.terminalFingerprint=CampaignReplayRules.Fingerprint(board);row.status=board.Status;
                Require(row.terminalFingerprint==(crossingLevel?"e2b61846a6895ea6":"30c32fc7b32d4523")&&row.status==replay.expectedStatus,"Witness terminal state mismatch");
                if(!crossingLevel)
                {
                    var completed=CapturePlate($"Witness{row.level}-Terminal.png");
                    while(completed.MoveNext())yield return completed.Current;
                }
                game.DeferTerminalPresentation=false;
                while(!hud.IsBlocking)yield return null;
                var terminal=CapturePlate($"Witness{row.level}-Result.png");
                while(terminal.MoveNext())yield return terminal.Current;
                File.WriteAllText(Path.Combine(ScreenshotFolder,$"Witness{row.level}.json"),JsonUtility.ToJson(row,true));
                Debug.Log($"LIVE_PLAYER_WITNESS{row.level}_OK {row.accepted} gestures {row.status} {row.terminalFingerprint}");
            }
            finally
            {
                hud.Close(false);game.ReviewInputBlocked=true;
                game.ModelTurnAccepted-=Accepted;game.TurnSettled-=Settled;
            }
        }
    }
}
#endif
