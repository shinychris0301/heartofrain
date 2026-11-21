#if HOTR_INTERNAL_LEVEL_PREVIEW264
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.App.Launch;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    // Compiled only in the isolated Review264 Android preview scene.
    public sealed class CandidateDeviceHarness264 : MonoBehaviour {
        public GameplayUIAssets uiAssets;
        public TextAsset floorCandidate;
        public TextAsset violetCandidate;

        [Serializable] sealed class Action {
            public bool tap;
            public int ax,ay,bx,by;
            public override string ToString()=>tap?"tap "+ax+"/"+ay:"swap "+ax+"/"+ay+" to "+bx+"/"+by;
        }
        [Serializable] sealed class Turn {
            public string action,status;
            public int moves,remaining,empty;
            public bool accepted;
        }
        [Serializable] sealed class Trial {
            public string level,status,error;
            public int openingMoves,openingRemaining,actions,remaining,emptyCells;
            public bool objectiveRendered,winningPath,referenceSequenceAccepted;
            public List<Turn> turns=new List<Turn>();
        }
        [Serializable] sealed class Report {
            public string status="INCOMPLETE",error="",scope="Isolated Android GameplayScreen candidate preview. No production catalog or player-profile changes.";
            public string device,unityVersion;
            public int errors,exceptions;
            public Trial floor,violet;
        }

        static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static readonly MethodInfo PlayerSwap=typeof(GameplayScreen).GetMethod("PlayerSwap",Private);
        static readonly MethodInfo PlayerTap=typeof(GameplayScreen).GetMethod("PlayerTap",Private);
        static readonly Action[] FloorOpening={
            new Action{ax=4,ay=4,bx=4,by=3},new Action{ax=4,ay=4,bx=4,by=3},
            new Action{tap=true,ax=4,ay=3},new Action{ax=2,ay=7,bx=3,by=7},
            new Action{ax=1,ay=3,bx=2,by=3},new Action{tap=true,ax=1,ay=2}
        };
        static readonly Action[] VioletOpening={
            new Action{ax=5,ay=2,bx=5,by=1},new Action{ax=2,ay=2,bx=2,by=1},
            new Action{ax=6,ay=1,bx=7,by=1},new Action{ax=7,ay=2,bx=8,by=2},
            new Action{ax=4,ay=3,bx=5,by=3}
        };
        Report report;
        GameplayScreen game;
        readonly System.Random random=new System.Random(264);
        void OnEnable(){Application.logMessageReceived+=OnLog;}
        void OnDisable(){Application.logMessageReceived-=OnLog;}
        void OnLog(string message,string stack,LogType type){
            if(report==null)return;
            if(type==LogType.Exception)report.exceptions++;
            else if(type==LogType.Error||type==LogType.Assert)report.errors++;
        }
        IEnumerator Start(){
            report=new Report{device=SystemInfo.deviceModel,unityVersion=Application.unityVersion};
            try {
                Need(uiAssets&&floorCandidate&&violetCandidate,"Candidate assets are missing");
                Need(PlayerSwap!=null&&PlayerTap!=null,"Player command methods are missing");
            }catch(Exception e){Finish(e.ToString());yield break;}
            yield return RunOne("floor",floorCandidate,4,"floor",76,FloorOpening,true);
            if(!string.IsNullOrEmpty(report.error)){Finish(report.error);yield break;}
            yield return RunOne("violet",violetCandidate,7,"violet",63,VioletOpening,false);
            Finish(report.error);
        }
        IEnumerator RunOne(string name,TextAsset source,int levelNumber,string goal,int openingGoal,Action[] recorded,bool fullOpening){
            var trial=new Trial{level=name,status="INCOMPLETE",referenceSequenceAccepted=true};
            if(name=="floor")report.floor=trial;else report.violet=trial;
            try {
                var level=JsonUtility.FromJson<LevelData>(source.text);
                var node=new GameObject("Review264 "+name+" gameplay");
                game=node.AddComponent<GameplayScreen>();
                game.enabled=false;
                game.uiAssets=uiAssets;game.initialLevel=levelNumber;
                game.VerificationLevelOverride=level;
                game.showLevelIntro=false;game.HintsEnabled=false;game.DeferTerminalPresentation=true;
                game.enabled=true;
            }catch(Exception e){report.error=name+": "+e;yield break;}
            yield return WaitReady(90);
            if(!string.IsNullOrEmpty(report.error))yield break;
            if(name=="floor"){
                // The production activity keeps its native icon curtain until the
                // loading screen reports a drawn frame. This isolated scene has no
                // loading screen, so hand it off after the gameplay camera draws.
                yield return new WaitForEndOfFrame();
                StartupMilestones99.SubmitLogoFrame();
            }
            yield return new WaitForSecondsRealtime(5f);
            try {
                var model=game.Model;
                trial.openingMoves=model.Moves;trial.openingRemaining=model.Goals[goal];
                Need(model.Level.columns==9&&model.Level.rows==(name=="floor"?9:10),"Board geometry changed");
                Need(model.Moves==30&&model.Goals[goal]==openingGoal,"Opening moves or objective changed");
                Need(model.Active.Count==model.Pieces.Count,"Opening board has empty cells");
                trial.objectiveRendered=game.GetComponent<GameplayHUD>()!=null;
                Need(trial.objectiveRendered,"Gameplay HUD is absent");
                Capture(name+"_opening.png");
            }catch(Exception e){report.error=name+": "+e;yield break;}
            for(int i=0;i<recorded.Length;i++){
                bool expectedAccepted=fullOpening||i<4;
                yield return DoAction(trial,goal,recorded[i],expectedAccepted,90);
                if(!string.IsNullOrEmpty(report.error))yield break;
                if(i==0||i==recorded.Length-1)Capture(name+"_turn"+(i+1)+".png");
            }
            if(name=="floor"){
                if(trial.turns.Count<6||trial.turns[5].moves!=24||trial.turns[5].remaining!=41)
                    report.error="floor: recorded six-action result changed unexpectedly";
            }else if(trial.turns.Count<5||trial.turns[3].moves!=26||trial.turns[3].remaining!=53||trial.turns[4].accepted)
                report.error="violet: recorded fifth-action divergence changed unexpectedly";
            if(!string.IsNullOrEmpty(report.error))yield break;
            int budget=30;
            while(game.Model.Status=="Playing"&&budget-->0){
                Action selected=null;
                try {selected=BestAction(game.Model,goal);Need(selected!=null,"No safe ordinary action");}
                catch(Exception e){report.error=name+": "+e;yield break;}
                yield return DoAction(trial,goal,selected,true,90);
                if(!string.IsNullOrEmpty(report.error))yield break;
            }
            trial.actions=trial.turns.Count(t=>t.accepted);
            trial.remaining=game.Model.Goals[goal];
            trial.emptyCells=game.Model.Active.Count-game.Model.Pieces.Count;
            trial.winningPath=game.Model.Status=="Won";
            trial.status=game.Model.Status;
            if(!trial.winningPath||trial.remaining!=0||trial.emptyCells!=0)
                report.error=name+": Android playthrough did not settle as a complete win";
            Capture(name+"_terminal.png");
            Debug.Log("HOTR264 "+name+" "+trial.status+" actions="+trial.actions+" remaining="+trial.remaining);
            Destroy(game.gameObject);game=null;
            yield return null;
        }
        IEnumerator WaitReady(float timeout){
            float end=Time.realtimeSinceStartup+timeout;
            while(game!=null&&(game.Model==null||game.Busy||game.Model.Status=="Playing"&&!game.CanAct)
                  &&Time.realtimeSinceStartup<end)yield return null;
            if(game==null||game.Model==null||game.Busy||game.Model.Status=="Playing"&&!game.CanAct)
                report.error="Gameplay presentation did not become ready";
        }
        IEnumerator DoAction(Trial trial,string goal,Action action,bool expectedAccepted,float timeout){
            var model=game.Model;
            int before=model.Moves;
            try {
                if(action.tap)PlayerTap.Invoke(game,new object[]{action.ax,action.ay});
                else PlayerSwap.Invoke(game,new object[]{action.ax,action.ay,action.bx,action.by});
            }catch(Exception e){report.error=trial.level+": command threw: "+e;yield break;}
            yield return WaitReady(timeout);
            if(!string.IsNullOrEmpty(report.error))yield break;
            model=game.Model;
            bool accepted=model.Moves==before-1;
            trial.turns.Add(new Turn{action=action.ToString(),accepted=accepted,moves=model.Moves,
                remaining=model.Goals[goal],empty=model.Active.Count-model.Pieces.Count,status=model.Status});
            trial.referenceSequenceAccepted&=accepted;
            if(accepted!=expectedAccepted)report.error=trial.level+": recorded action acceptance changed: "+action;
            else if(model.Status=="Engine fault"||model.Status=="Resolution limit"||model.Status=="No legal moves"||model.Active.Count!=model.Pieces.Count)
                report.error=trial.level+": settled model fault or empty board";
            Debug.Log("HOTR264 "+trial.level+" "+action+" accepted="+accepted+" moves="+model.Moves+" "+goal+"="+model.Goals[goal]);
        }
        Action BestAction(BoardModel model,string goal){
            var actions=model.Pieces.Values.Where(p=>p.family=="power").OrderBy(p=>p.id)
                .Select(p=>new Action{tap=true,ax=p.x,ay=p.y}).ToList();
            actions.AddRange(model.LegalSwaps().Select(p=>new Action{ax=p[0].x,ay=p[0].y,bx=p[1].x,by=p[1].y}));
            var selected=(Action)null;double best=double.NegativeInfinity;
            var checkpoint=model.Checkpoint();
            foreach(var action in actions.OrderBy(_=>random.Next()).Take(20)){
                var projected=BoardModel.FromCheckpoint(model.Level,checkpoint);
                var turn=action.tap?projected.Tap(action.ax,action.ay):projected.Swap(action.ax,action.ay,action.bx,action.by);
                if(!turn.accepted||projected.Status=="Engine fault"||projected.Status=="Resolution limit"||projected.Status=="No legal moves")continue;
                double score=(model.Goals[goal]-projected.Goals[goal])*100+
                    projected.Pieces.Values.Count(p=>p.family=="power")*8+random.NextDouble();
                if(projected.Status=="Won")score+=100000;
                if(score>best){best=score;selected=action;}
            }
            return selected;
        }
        void Capture(string file){
            // On Android, Unity resolves a relative screenshot name inside
            // persistentDataPath. An absolute path is prefixed twice.
            ScreenCapture.CaptureScreenshot("Review264_"+file);
        }
        static void Need(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
        void Finish(string error){
            report.error=error??"";
            report.status=report.error.Length>0||report.errors>0||report.exceptions>0?"FAIL_ANDROID_RUNTIME":"TECHNICAL_PASS_REFERENCE_GAPS";
            string path=Path.Combine(Application.persistentDataPath,"Review264_DeviceChecks.json");
            File.WriteAllText(path,JsonUtility.ToJson(report,true));
            Debug.Log("HOTR264 REPORT "+report.status+" error="+report.error+" logs="+report.errors+"/"+report.exceptions);
        }
    }
}
#endif
