#if HOTR_INTERNAL_LEVEL_PREVIEW264
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public sealed class Level50DeviceHarness368:MonoBehaviour {
        public GameplayUIAssets uiAssets;
        [Serializable] sealed class Turn {public string action,status;public int moves,eggs,coins,bulbs,floor,vacant,safeColor,safeHP;public bool accepted;}
        [Serializable] sealed class Report {
            public string status="INCOMPLETE",error="",scope="Isolated Level 50 Android GameplayScreen route; not a signed release or human-balance claim.";
            public string device,unityVersion;
            public int openingMoves,openingEggs,openingCoins,openingBulbs,openingFloor,openingVacant,acceptedActions;
            public int terminalMoves,terminalEggs,terminalCoins,terminalBulbs,terminalFloor,terminalVacant,errors,exceptions;
            public bool sawGreen,sawBlue,sawSafeOpen,sawCoinsAfterOpen,sawCabinetAfterOpen;
            public List<Turn> turns=new List<Turn>();
        }
        struct Move {public string kind;public int ax,ay,bx,by;public override string ToString()=>kind+" "+ax+"/"+ay+(kind=="swap"?" to "+bx+"/"+by:"");}
        static readonly MethodInfo PlayerSwap=typeof(GameplayScreen).GetMethod("PlayerSwap",BindingFlags.Instance|BindingFlags.NonPublic);
        static readonly MethodInfo PlayerTap=typeof(GameplayScreen).GetMethod("PlayerTap",BindingFlags.Instance|BindingFlags.NonPublic);
        static readonly Move[] CheckedPath={
            /* REVIEW368_PATH */
        };
        GameplayScreen game;Report report;
        void OnEnable(){Application.logMessageReceived+=OnLog;}
        void OnDisable(){Application.logMessageReceived-=OnLog;}
        void OnLog(string m,string s,LogType t){if(report==null)return;if(t==LogType.Exception)report.exceptions++;if(t==LogType.Error||t==LogType.Assert)report.errors++;}
        static void Need(bool okay,string message){if(!okay)throw new InvalidOperationException(message);}
        void Shot(string name){ScreenCapture.CaptureScreenshot("Review368_"+name+".png");}
        IEnumerator Start(){
            report=new Report{device=SystemInfo.deviceModel,unityVersion=Application.unityVersion};
            try{
                Need(uiAssets&&uiAssets.boards&&uiAssets.boards.levels.Length==50,"Campaign bank missing");
                Need(PlayerSwap!=null&&PlayerTap!=null&&CheckedPath.Length==39,"Gameplay commands or checked path missing");
                var level=JsonUtility.FromJson<LevelData>(uiAssets.boards.levels[49].text);
                Need(level.globalLevel==50&&level.columns==9&&level.rows==11&&level.activeCells.Length==83&&
                    level.movesProposal==44&&level.initialPowerUps.Length==4&&
                    level.obstacles.Count(o=>o.family=="egg"&&o.hp==1)==55&&
                    level.obstacles.Count(o=>o.family=="safe"&&o.safeWidth==4&&o.safeCoinCount==12)==1,
                    "Level 50 candidate not in isolated clone");
                Need(uiAssets.Get("egg_1")!=null&&uiAssets.Get("safeLocked")!=null,"Egg or Safe sprite is unbound");
                var node=new GameObject("Review368 Level 50 gameplay");game=node.AddComponent<GameplayScreen>();game.enabled=false;
                game.uiAssets=uiAssets;game.initialLevel=50;game.showLevelIntro=false;game.HintsEnabled=false;
                game.DeferTerminalPresentation=true;game.ReviewInputBlocked=true;game.enabled=true;
            }catch(Exception e){Finish(e.ToString());yield break;}
            yield return WaitReady(90,false);if(report.error.Length>0){Finish(report.error);yield break;}
            try{
                var b=game.Model;report.openingMoves=b.Moves;report.openingEggs=b.Goals["egg"];
                report.openingCoins=b.Goals["coin"];report.openingBulbs=b.Goals["rainlight"];
                report.openingFloor=b.Goals["floor"];report.openingVacant=b.Active.Count-b.Pieces.Count;
                Need(report.openingMoves==44&&report.openingEggs==55&&report.openingCoins==12&&
                    report.openingBulbs==4&&report.openingFloor==79&&report.openingVacant==0,
                    "Android opening differs from candidate");
                Shot("opening");game.ReviewInputBlocked=false;
            }catch(Exception e){Finish(e.ToString());yield break;}
            foreach(var move in CheckedPath){
                yield return DoAction(move,90);if(report.error.Length>0){Finish(report.error);yield break;}
            }
            var end=game.Model;report.acceptedActions=report.turns.Count(t=>t.accepted);
            report.terminalMoves=end.Moves;report.terminalEggs=end.Goals["egg"];
            report.terminalCoins=end.Goals["coin"];report.terminalBulbs=end.Goals["rainlight"];
            report.terminalFloor=end.Goals["floor"];report.terminalVacant=end.Active.Count-end.Pieces.Count;
            Shot("terminal");
            Finish(end.Status=="Won"&&report.acceptedActions==39&&report.terminalMoves==5&&
                report.terminalEggs==0&&report.terminalCoins==0&&report.terminalBulbs==0&&
                report.terminalFloor==0&&report.terminalVacant==0&&report.sawGreen&&report.sawBlue&&
                report.sawSafeOpen&&report.sawCoinsAfterOpen&&report.sawCabinetAfterOpen?
                "":"Level 50 did not clear all goals and Safe phases on Android GameplayScreen");
        }
        IEnumerator WaitReady(float seconds,bool requireCanAct=true){float until=Time.realtimeSinceStartup+seconds;
            while(game!=null&&(game.Model==null||game.Busy||!game.InitializationComplete||
                requireCanAct&&game.Model.Status=="Playing"&&!game.CanAct)&&Time.realtimeSinceStartup<until)yield return null;
            if(game==null||game.Model==null||game.Busy||!game.InitializationComplete||
                requireCanAct&&game.Model.Status=="Playing"&&!game.CanAct)report.error="Gameplay did not become ready";
        }
        IEnumerator DoAction(Move move,float seconds){int before=game.Model.Moves;
            try{if(move.kind=="tap")PlayerTap.Invoke(game,new object[]{move.ax,move.ay});
                else PlayerSwap.Invoke(game,new object[]{move.ax,move.ay,move.bx,move.by});}
            catch(Exception e){report.error="Player command threw: "+e;yield break;}
            yield return WaitReady(seconds);if(report.error.Length>0)yield break;
            var b=game.Model;var safe=b.Pieces.Values.FirstOrDefault(p=>p.family=="safe"&&p.IsAnchor);
            var turn=new Turn{action=move.ToString(),accepted=b.Moves==before-1,status=b.Status,
                moves=b.Moves,eggs=b.Goals["egg"],coins=b.Goals["coin"],bulbs=b.Goals["rainlight"],
                floor=b.Goals["floor"],vacant=b.Active.Count-b.Pieces.Count,
                safeColor=safe==null?-1:safe.color,safeHP=safe==null?0:safe.hp};
            report.turns.Add(turn);report.sawGreen|=safe!=null&&safe.color==1;
            report.sawBlue|=safe!=null&&safe.color==4;
            report.sawSafeOpen|=safe==null;
            report.sawCoinsAfterOpen|=b.Pieces.Values.Any(p=>p.family=="coin");
            report.sawCabinetAfterOpen|=b.Pieces.Values.Any(p=>p.family=="cabinet");
            if(!turn.accepted||turn.vacant>0||b.Status=="Engine fault"||b.Status=="Resolution limit"||b.Status=="No legal moves")
                report.error="Unexpected board after "+move+": "+b.Status;
        }
        void Finish(string error){report.error=error??"";
            report.status=report.error.Length==0&&report.errors==0&&report.exceptions==0?"PASS_LEVEL50_ANDROID":"FAIL_LEVEL50_ANDROID";
            File.WriteAllText(Path.Combine(Application.persistentDataPath,"Review368_DeviceChecks.json"),JsonUtility.ToJson(report,true)+"\n");
            Debug.Log("HOTR368 REPORT "+report.status+" "+report.error);
        }
    }
}
#endif
