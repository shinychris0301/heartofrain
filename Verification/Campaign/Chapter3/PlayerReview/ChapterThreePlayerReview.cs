#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    // The manual console and the live Android observation run share one small
    // headless Unity process. Neither starts another Android player.
    public static class ChapterThreePlayerReview
    {
        [Serializable] sealed class Request { public int level; public long seed; public string config, mode; }
        [Serializable] sealed class Gesture { public int turn,x,y,x2,y2; }
        [Serializable] sealed class ManualInput { public bool accepted; public Gesture input; }
        [Serializable] sealed class Journal { public ManualInput[] inputs; }
        [Serializable] sealed class Move
        {
            public string kind,decision;
            public int ax,ay,bx,by,moves;
            public int[] colors;
            public Goal[] goals;
            public string[] effects;
        }
        [Serializable] sealed class Result
        {
            public string status,error;public int level,columns,rows,budget;public long seed;
            public int[] openingColors;public Goal[] openingGoals;
            public List<Move> moves=new List<Move>();
        }
        static DateTime nextPoll;
        static int[] Colors(BoardModel b)
        {
            var colors=Enumerable.Repeat(-1,b.Level.columns*b.Level.rows).ToArray();
            foreach(var p in b.Pieces.Values)if(p.family=="gem" && !p.CameraBound)colors[p.y*b.Level.columns+p.x]=p.color;
            return colors;
        }
        static Goal[] Goals(BoardModel b)=>b.Goals.OrderBy(g=>g.Key).Select(g=>new Goal{family=g.Key,count=g.Value}).ToArray();
        static Result Observe(Request input)
        {
            if(input.level<101||input.level>150 || input.seed<=0 || input.seed>uint.MaxValue)throw new InvalidDataException("Wrong level or seed");
            string path=Path.Combine(Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_SOURCE"),
                $"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C03_L{input.level}.json");
            string text=File.ReadAllText(path);
            if(input.config!=ProfileJson.Hash(text))throw new InvalidDataException("Installed definition differs");
            var level=JsonUtility.FromJson<LevelData>(text);
            var b=new BoardModel(level,(uint)input.seed);
            var clear=input.mode=="clear"?ChapterTwoReferenceSolver.FindDeviceClear(new BoardModel(level,(uint)input.seed),40000,2,15):null;
            if(input.mode=="clear" && clear==null)throw new InvalidDataException("No clear found on this attempt seed");
            string journal=Path.Combine(Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_OUTPUT"),$"L{input.level}-input.json");
            var gestures=JsonUtility.FromJson<Journal>(File.ReadAllText(journal)).inputs.Where(i=>i.accepted).Select(i=>i.input).ToArray();
            var manual=input.mode=="player"?new BoardModel(level,(uint)level.tileSeed):null;
            var result=new Result{level=input.level,seed=input.seed,columns=level.columns,rows=level.rows,
                budget=b.Moves,openingColors=Colors(b),openingGoals=Goals(b)};
            while(b.Status=="Playing")
            {
                ReplayMove chosen=null;
                string decision=input.mode=="loss"?"Deliberate tutorial loss":"Visible-board play";
                if(clear!=null){chosen=clear[b.Turn];decision="Assisted finale replay";}
                if(manual!=null && b.Turn<gestures.Length &&
                    CampaignReplayRules.Fingerprint(b)==CampaignReplayRules.Fingerprint(manual))
                {
                    var g=gestures[b.Turn];
                    chosen=new ReplayMove{kind=g.x==g.x2&&g.y==g.y2?"tap":"swap",ax=g.x-1,ay=level.rows-g.y,
                        bx=g.x2-1,by=level.rows-g.y2};
                    var previous=chosen.kind=="tap"?manual.Tap(chosen.ax,chosen.ay):manual.Swap(chosen.ax,chosen.ay,chosen.bx,chosen.by);
                    if(!previous.accepted)throw new InvalidDataException("Manual journal no longer plays at "+g.turn);
                    decision="Personally selected on the same visible board";
                }
                else manual=null;
                if(chosen==null)chosen=VisibleBoardStudy.PickVisible(b,input.mode=="loss");
                if(input.level==134 && input.mode!="loss" && b.Turn==0)
                { chosen=new ReplayMove{kind="swap",ax=6,ay=6,bx=6,by=7}; decision="Reported level 134 gesture"; }
                if(input.level==134 && input.mode!="loss" && b.Turn==1 && b.At(6,6)?.power==21)
                { chosen=new ReplayMove{kind="tap",ax=6,ay=6,bx=6,by=6}; decision="Reported level 134 gesture"; }
                if(chosen==null)throw new InvalidOperationException("No player input at turn "+b.Turn);
                int before=b.Moves;
                var turn=chosen.kind=="tap"?b.Tap(chosen.ax,chosen.ay):b.Swap(chosen.ax,chosen.ay,chosen.bx,chosen.by);
                if(!turn.accepted || b.Moves!=before-1)throw new InvalidOperationException("Input rejected at "+b.Turn+" "+turn.reason);
                b.Validate();
                var evidence=turn.steps.SelectMany(s=>s.damage.Select(d=>d.family)).Distinct().OrderBy(x=>x).ToArray();
                result.moves.Add(new Move{kind=chosen.kind,decision=decision,ax=chosen.ax,ay=chosen.ay,bx=chosen.bx,by=chosen.by,
                    moves=b.Moves,colors=Colors(b),goals=Goals(b),effects=evidence});
            }
            result.status=b.Status;
            return result;
        }
        static void Poll(string directory)
        {
            if(DateTime.UtcNow<nextPoll)return;
            nextPoll=DateTime.UtcNow.AddMilliseconds(280);
            foreach(string path in Directory.GetFiles(directory,"*.observe"))
            {
                string output=Path.ChangeExtension(path,".result");
                if(File.Exists(output))continue;
                Result result;
                try{result=Observe(JsonUtility.FromJson<Request>(File.ReadAllText(path)));}
                catch(Exception error){result=new Result{status="Error",error=error.ToString()};}
                File.WriteAllText(output+".part",JsonUtility.ToJson(result));File.Move(output+".part",output);
            }
        }
        public static void Run()
        {
            ManualBoards.IdleReview=Poll;
            ManualBoards.Run();
        }
    }
}
#endif
