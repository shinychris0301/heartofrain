#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class TurtlePowerItemNaturalClocks51Verification {
        [Serializable] sealed class Event {
            public int seed,actionIndex,actorId,row,direction,fromX,toX,itemId,power,x,y;
            public string rollSourceId,powerActivationId;
            public bool alreadyQueued;
            public float contactLocalTime,rollStart,crossingGlobal,activationStart,activationLeadIn,sourceHoldAt,sourceHoldFor,delay;
        }
        [Serializable] sealed class Report {
            public string status="RUNNING",error="",scope="Actual Level51 native route commands and compiled item-contact clocks. No rendering/device claim.";
            public int checks,routes,actions;public List<Event> contacts=new List<Event>();
        }
        [Serializable] sealed class Track {public BoardStep step;public float start,leadIn,holdAt,holdFor;}
        [Serializable] sealed class Failure {public TurnResult raw;public List<Track> tracks;}
        static Report report;
        static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
        static string Output=>Path.Combine(Root,"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/NaturalClocks");
        static void Need(bool good,string why){report.checks++;if(!good)throw new InvalidOperationException(why);}
        static IEnumerable<Track> Tracks(BoardStep step,float start=0,float lead=0,float holdAt=0,float holdFor=0){
            yield return new Track{step=step,start=start,leadIn=lead,holdAt=holdAt,holdFor=holdFor};
            if(step.playbackTracks!=null)foreach(var track in step.playbackTracks)
                foreach(var child in Tracks(track.step,start+track.start-lead,track.leadIn,track.holdAt,track.holdFor))yield return child;
        }
        public static void Run(){
            Directory.CreateDirectory(Output);report=new Report();int exit=1;
            try{
                var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Root,"Verification/Campaign/Chapter2Draft/C02_L051.json")));
                Need(level.globalLevel==51&&level.turtleRollVersion==1,"Only revised Level51 is in scope.");
                var routes=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(Root,"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/Native/CurrentReplays.json")));
                foreach(var route in routes.runs){
                    Need(route.level==51,"Route escaped Level51.");var board=new BoardModel(level,(uint)route.seed);
                    for(int index=0;index<route.actions.Length;index++){
                        Need(CampaignReplayRules.Apply(board,route.actions[index],out var turn,out string error),error);report.actions++;
                        string state=JsonUtility.ToJson(board.Checkpoint());
                        var queue=BoardPlayback.Build(turn.steps,level);var flat=new List<Track>();float prefix=0;
                        foreach(var phase in queue){flat.AddRange(Tracks(phase,prefix));prefix+=phase.duration;}
                        try{
                            foreach(var roll in turn.steps.Where(step=>step.turtleRoll!=null))foreach(var contact in roll.turtlePowerContacts){
                                var source=turn.steps.Single(step=>step.powerActivationId==contact.powerActivationId);
                                var rollTrack=flat.Single(track=>ReferenceEquals(track.step,roll));
                                var sourceTrack=flat.Single(track=>track.step.powerActivationId==contact.powerActivationId);
                                var meta=roll.turtleRoll;
                                var fact=new Event{seed=route.seed,actionIndex=index,actorId=meta.actorId,row=meta.row,direction=meta.direction,fromX=meta.fromX,toX=meta.toX,
                                    itemId=contact.itemId,power=contact.power,x=contact.x,y=contact.y,rollSourceId=contact.rollSourceId,powerActivationId=contact.powerActivationId,
                                    alreadyQueued=contact.alreadyQueued,contactLocalTime=contact.time,rollStart=rollTrack.start,crossingGlobal=rollTrack.start+contact.time,
                                    activationStart=sourceTrack.start,activationLeadIn=sourceTrack.leadIn,sourceHoldAt=sourceTrack.holdAt,sourceHoldFor=sourceTrack.holdFor};
                                fact.delay=fact.activationStart-fact.crossingGlobal;report.contacts.Add(fact);
                                Need(source.powerSourceSnapshot?.id==contact.itemId&&source.powerSourceSnapshot.power==contact.power&&source.powerSourceSnapshot.x==contact.x&&source.powerSourceSnapshot.y==contact.y,
                                    "Natural item source snapshot changed identity or origin.");
                                Need(turn.steps.SelectMany(step=>step.removed).Count(removed=>removed.piece.id==contact.itemId)==1,
                                    "Natural item world body was removed more than once.");
                                Need(contact.alreadyQueued||Math.Abs(fact.delay)<.0002f&&fact.activationLeadIn==0,
                                    "Natural power startup shifted away from its Turtle crossing: seed="+route.seed+" action="+index+" item="+contact.itemId+" delay="+fact.delay);
                            }
                            Need(state==JsonUtility.ToJson(board.Checkpoint()),"Read-only item compilation mutated the model/RNG.");
                        }catch{
                            File.WriteAllText(Path.Combine(Output,"FailureContext.json"),JsonUtility.ToJson(new Failure{raw=turn,tracks=flat},true));throw;
                        }
                        board=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(state));
                    }
                    Need(board.Status=="Won"&&board.Goals.Values.All(count=>count==0),"Fresh route no longer clears all goals.");report.routes++;
                }
                report.status="PASS_LEVEL51_NATURAL_ITEM_CLOCKS";exit=0;Debug.Log(report.status+" contacts="+report.contacts.Count);
            }catch(Exception error){report.status="FAIL_LEVEL51_NATURAL_ITEM_CLOCKS";report.error=error.ToString();Debug.LogException(error);}
            File.WriteAllText(Path.Combine(Output,"Verification.json"),JsonUtility.ToJson(report,true));EditorApplication.Exit(exit);
        }
    }
}
#endif
