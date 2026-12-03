#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Motion=HeartOfTheRain.M46.Motion;

namespace HeartOfTheRain.Verification
{
    // Staged verification only. The approved51 definition is a passive bank
    // entry needed by the existing draft factory; all commands target53.
    public static class ChapterTwoTurtle53VisualVerification
    {
        public const BindingFlags Hidden=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
        public static string Project=>Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
        public static string Output=>Environment.GetEnvironmentVariable("HOTR_TURTLE53_VISUAL_OUTPUT")??Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level53Review/Visual");
        public static string Native=>Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level53Review/Native");
        public static LevelData Definition()=>JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L053.json")));
        public static CampaignReplay[] Routes()=>JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(Native,"CurrentReplays.json"))).runs;
        [Serializable] public sealed class Component {public string name,definitionJson,initialCheckpointJson;public int seed;public CampaignReplay route;}
        [Serializable] public sealed class Bundle {public Component[] cases;}
        [Serializable] public sealed class Track {public BoardStep step;public float start,lead,holdAt,holdFor;}
        [Serializable] public sealed class Frame {public string name,sourceId,key,context;public int actorId,actionIndex,seed;public float age,x,y,angle;}
        [Serializable] public sealed class Clock {public string activation,context;public int seed,actionIndex,hz,stallMs,retract,rotation,emerge;}
        [Serializable] public sealed class SourceClock {public string context,sourceId;public int actorId,x,y,seed,actionIndex;public float contact,roll;}
        [Serializable] public sealed class OverlapPose {public int id;public string key;public float x,y,angle,sx,sy,alpha;}
        [Serializable] public sealed class OverlapFailure {public int seed,actionIndex;public string context;public float age;public OverlapPose a,b;public BoardStep compiledPhase;public List<Track> tracks;public TurnResult rawTurn;}
        [Serializable] public sealed class DeliveryFrame {public string name;public float age;public List<OverlapPose> bodies;}
        [Serializable] public sealed class DeliveryClearance {public int seed,actionIndex;public float oldFailureAge,actor91Removal,actor91Retired,actor92DiagonalStart,actor92DiagonalEnd,actor92Retired;public List<DeliveryFrame> frames=new List<DeliveryFrame>();public BoardStep compiledPhase;public List<Track> tracks;public TurnResult rawTurn;}
        [Serializable] public sealed class Report
        {
            public string status="RUNNING",error="",scope="Level53 only. Native Unity GPU sampler and separate real GameplayScreen proof; no Android or owner-approval claim.";
            public int checks,gpuFrames,rolls,pulses,actorPairSamples,sourceClockWitnesses,clears,screenFrames,actorFallSamples,noStrikeSamples;
            public List<Frame> frames=new List<Frame>();public List<Clock> clocks=new List<Clock>();public List<SourceClock> sources=new List<SourceClock>();
        }
        public static void Need(Report report,bool pass,string message){report.checks++;if(!pass)throw new InvalidOperationException(message);}
        public static string Key(TurtleRollActivation r)=>r.actorId+"/"+r.sourceId+"/"+r.row+"/"+r.fromX+"/"+r.toX;
        public static IEnumerable<Track> Tracks(BoardStep step,float start=0,float lead=0,float holdAt=0,float holdFor=0)
        {
            yield return new Track{step=step,start=start,lead=lead,holdAt=holdAt,holdFor=holdFor};
            foreach(var t in step.playbackTracks??new List<PlaybackTrack>())
                foreach(var c in Tracks(t.step,start+BoardPlayback.ClockTime(t.start,lead,holdAt,holdFor),t.leadIn,t.holdAt,t.holdFor))yield return c;
        }
        public static PlaybackTrack Playback(Track t)=>new PlaybackTrack{step=t.step,start=t.start,leadIn=t.lead,holdAt=t.holdAt,holdFor=t.holdFor};
        public static bool IsTurtle(DrawSprite d)=>d.bank=="body"&&d.alpha>.1f&&(d.key=="turtle_1"||d.key=="turtle_retract"||d.key=="turtle_shell");
        static BoardPresentation View()=>new BoardPresentation{columns=9,rows=11,left=-.5f,right=8.5f,bottom=-.5f,ReferenceChapterTwo=true,TurtleRoll51=true};
        static Report report;static M46AtlasBank bank;static M46Assets assets;static GameObject root;static Camera camera;static RenderTexture target;static Material material;
        static readonly List<GameObject> rendered=new List<GameObject>();static int seed,action;static string context;
        static TurnResult rawTurn;static bool overlapRepro;
        static DrawSprite Actor(BoardPresentation view,BoardStep phase,int id,float age)
        {
            var bodies=view.Sample(phase,phase.before,age,0).Where(d=>d.pieceId==id&&IsTurtle(d)).ToArray();
            Need(report,bodies.Length==1,"Missing/duplicate owned Turtle body: "+id+" age="+age);
            return bodies[0];
        }
        static void PairCheck(BoardPresentation view,BoardStep phase,float age)
        {
            var bodies=view.Sample(phase,phase.before,age,0).Where(IsTurtle).ToArray();
            Need(report,bodies.Select(d=>d.pieceId).Distinct().Count()==bodies.Length,"One actor owns multiple visible bodies.");
            for(int i=0;i<bodies.Length;i++)for(int j=i+1;j<bodies.Length;j++){
                bool clear=Math.Abs(bodies[i].x-bodies[j].x)>=.60f||Math.Abs(bodies[i].y-bodies[j].y)>=.60f;
                if(!clear){OverlapPose Copy(DrawSprite d)=>new OverlapPose{id=d.pieceId,key=d.key,x=d.x,y=d.y,angle=d.angle,sx=d.sx,sy=d.sy,alpha=d.alpha};
                    File.WriteAllText(Path.Combine(Output,"GPU","OverlapFailure.json"),JsonUtility.ToJson(new OverlapFailure{seed=seed,actionIndex=action,context=context,age=age,a=Copy(bodies[i]),b=Copy(bodies[j]),compiledPhase=phase,tracks=Tracks(phase).ToList(),rawTurn=rawTurn},true));
                    Render(view,phase,age,bodies[i].pieceId,"","OverlapFailure");
                }
                Need(report,clear,"Different Turtle actors overlap: seed="+seed+" action="+action+" age="+age+" ids="+bodies[i].pieceId+","+bodies[j].pieceId);report.actorPairSamples++;
            }
        }
        static void Render(BoardPresentation view,BoardStep phase,float age,int id,string source,string name)
        {
            foreach(var go in rendered)UnityEngine.Object.DestroyImmediate(go);rendered.Clear();
            var pose=id>0?Actor(view,phase,id,age):new DrawSprite{key="scene"};var row=new Frame{name=context+"_Seed"+seed+"_A"+action+"_"+name,context=context,seed=seed,actionIndex=action,actorId=id,sourceId=source,age=age,x=pose.x,y=pose.y,angle=pose.angle,key=pose.key};
            foreach(var d in view.Sample(phase,phase.before,age,0)){
                var sprite=bank.Get(d);if(!sprite||d.alpha<=0)continue;
                var go=new GameObject(d.key);go.layer=30;go.transform.SetParent(root.transform,false);var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sharedMaterial=material;sr.color=new Color(d.red,d.green,d.blue,d.alpha);sr.sortingOrder=d.order;
                go.transform.localPosition=new Vector3(d.x,d.y,0);go.transform.localScale=new Vector3(d.sx,d.sy,1);go.transform.localRotation=Quaternion.Euler(0,0,d.angle);rendered.Add(go);
            }
            camera.Render();var prior=RenderTexture.active;var image=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);
            try{RenderTexture.active=target;image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();Need(report,image.GetPixels32().Count(p=>p.a>32)>1000,"GPU frame is empty.");File.WriteAllBytes(Path.Combine(Output,"GPU",row.name+".png"),image.EncodeToPNG());}
            finally{RenderTexture.active=prior;UnityEngine.Object.DestroyImmediate(image);}
            report.gpuFrames++;report.frames.Add(row);
        }
        static void CheckDeliveryClearance(BoardStep phase)
        {
            if(seed!=253060||action!=4)return;
            var diagonals=Tracks(phase).Where(t=>t.step.kind=="gravity").SelectMany(t=>t.step.motion.Where(m=>m.id==92).SelectMany(m=>(m.path??new List<FallLeg>()).Where(l=>l.fromX==0&&l.fromY==1&&l.toX==1&&l.toY==0).Select(l=>new{t,m,l}))).ToArray();
            if(diagonals.Length==0)return;
            Need(report,diagonals.Length==1,"Delivery regression must own one exact actor92 diagonal.");var diagonal=diagonals[0];
            var removed91=phase.removed.Single(r=>r.piece.id==91&&r.cause=="obstacle");var removed92=phase.removed.Single(r=>r.piece.id==92&&r.cause=="obstacle");
            float Hold(Removed r)=>(float)typeof(BoardPlayback).GetMethod("RemovalBodyHold",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{r});
            float retired91=removed91.time+Hold(removed91),retired92=removed92.time+Hold(removed92);
            float begin=BoardPlayback.TrackTime(Playback(diagonal.t),diagonal.l.delay),end=BoardPlayback.TrackTime(Playback(diagonal.t),diagonal.l.delay+diagonal.l.seconds);
            Need(report,begin>=retired91-.0002f,"Actor92 diagonal begins before corner actor91's own visual retirement.");
            var result=new DeliveryClearance{seed=seed,actionIndex=action,oldFailureAge=4.7871027f,actor91Removal=removed91.time,actor91Retired=retired91,actor92DiagonalStart=begin,actor92DiagonalEnd=end,actor92Retired=retired92,compiledPhase=phase,tracks=Tracks(phase).ToList(),rawTurn=rawTurn};
            var view=View();view.Add(phase,0);
            bool Visible(int id,float age)=>view.Sample(phase,phase.before,age,0).Any(d=>d.pieceId==id&&IsTurtle(d));
            Need(report,Visible(91,retired91-.002f)&&!Visible(91,retired91+.002f),"Actor91 must disappear at its own authoritative removal+body-hold boundary.");
            Need(report,Visible(92,retired92-.002f)&&!Visible(92,retired92+.002f),"Actor92 must disappear at its own authoritative removal+body-hold boundary.");
            for(float age=Math.Min(result.oldFailureAge,retired91-.01f);age<=retired92+.01f;age+=.002f)PairCheck(view,phase,age);
            void Capture(float age,string name){PairCheck(view,phase,age);result.frames.Add(new DeliveryFrame{name=name,age=age,bodies=view.Sample(phase,phase.before,age,0).Where(IsTurtle).Select(d=>new OverlapPose{id=d.pieceId,key=d.key,x=d.x,y=d.y,angle=d.angle,sx=d.sx,sy=d.sy,alpha=d.alpha}).ToList()});Render(view,phase,age,0,"",name);}
            Capture(result.oldFailureAge,"DeliveryAfter_AtOriginalFailure");Capture(retired91-.002f,"DeliveryAfter_Before91Retirement");Capture(retired91+.002f,"DeliveryAfter_After91Retirement");Capture((begin+end)*.5f,"DeliveryAfter_92DiagonalMidpoint");Capture(retired92+.002f,"DeliveryAfter_After92Retirement");
            File.WriteAllText(Path.Combine(Output,"GPU","DeliveryClearance.json"),JsonUtility.ToJson(result,true));
        }
        static BoardStep WithoutContacts(BoardStep source)
        {
            var copy=JsonUtility.FromJson<BoardStep>(JsonUtility.ToJson(source));
            void Remove(BoardStep s){s.obstacleContacts.RemoveAll(c=>c.activation!=null&&c.activation.StartsWith("turtle_trigger/",StringComparison.Ordinal));foreach(var t in s.playbackTracks??new List<PlaybackTrack>())Remove(t.step);}
            Remove(copy);return copy;
        }
        static void CheckPulse(BoardStep phase,Track rollTrack)
        {
            var r=rollTrack.step.turtleRoll;if(r.sourceKind!="power")return;
            var candidates=Tracks(phase).Where(t=>t.step.kind=="power"&&t.step.powerPlan!=null).SelectMany(t=>t.step.obstacleContacts.Where(c=>c.activation=="turtle_trigger/"+r.sourceId).Select(c=>new{t,c,p=t.step.before.pieces.FirstOrDefault(p=>p.id==r.actorId)})).Where(v=>v.p!=null&&v.p.x==v.c.x&&v.p.y==v.c.y).ToArray();
            Need(report,candidates.Length==1,"Power body contact must resolve exact actor/source snapshot once: "+Key(r));
            var v=candidates[0];float time=BoardPlayback.TrackTime(Playback(v.t),v.c.time);
            Need(report,rollTrack.start>=time-.0002f,"Roll begins before its own actor contact.");
            report.sources.Add(new SourceClock{context=context,seed=seed,actionIndex=action,sourceId=r.sourceId,actorId=r.actorId,x=v.p.x,y=v.p.y,contact=time,roll=rollTrack.start});report.sourceClockWitnesses++;
            float age=time+.04f;var view=View();view.Add(phase,0);var d=Actor(view,phase,r.actorId,age);
            var noContact=WithoutContacts(phase);var control=View();control.Add(noContact,0);var baseline=Actor(control,noContact,r.actorId,age);
            Need(report,Math.Abs(d.x-v.p.x)<.02f&&Math.Abs(d.y-v.p.y)<.02f,"Pulse borrowed another actor's contact position.");
            Need(report,d.sx>baseline.sx+.01f&&d.sy<baseline.sy-.008f,"Exact-source body pulse is absent.");report.pulses++;
            Render(view,phase,age,r.actorId,r.sourceId,"Pulse_"+r.actorId+"_"+report.pulses);
        }
        static void CheckPhase(BoardStep phase)
        {
            var rolls=Tracks(phase).Where(t=>t.step.turtleRoll!=null).ToArray();if(rolls.Length==0)return;
            Need(report,rolls.Select(t=>Key(t.step.turtleRoll)).Distinct().Count()==rolls.Length,"Duplicate exact raw activation in compiled phase.");
            var view=View();view.Add(phase,0);
            foreach(var t in rolls){
                var r=t.step.turtleRoll;var m=t.step.motion.Single(q=>q.id==r.actorId);report.rolls++;
                Need(report,t.lead==0&&t.holdFor==0,"Raw roll must keep its own zero-lead/hold clock.");
                for(int i=0;i<=12;i++){
                    float u=i/12f,age=t.start+r.rollStart+m.seconds*u;var d=Actor(view,phase,r.actorId,age);
                    Need(report,d.key=="turtle_shell"&&Math.Abs(d.y-r.row)<.001f&&(r.fromX==r.toX?Math.Abs(d.x-r.fromX)<=.281f:Math.Abs(d.x-Mathf.Lerp(r.fromX,r.toX,u))<.015f),"Actor selected another actor's pose/endpoints.");
                    if(r.fromX==r.toX&&!t.step.damage.Any(hit=>hit.id!=r.actorId)){Need(report,Math.Abs(d.x-r.fromX)<.001f&&Math.Abs(d.angle)<.001f,"No-strike sibling/power-only blocker invented a roll lunge.");report.noStrikeSamples++;}
                    PairCheck(view,phase,age);
                }
                if(r.fromX!=r.toX){float age=t.start+r.rollStart+m.seconds/(4*Math.Abs(r.toX-r.fromX));var d=Actor(view,phase,r.actorId,age);Need(report,Math.Abs(Mathf.DeltaAngle(0,d.angle))>70,"Shell does not rotate.");if(report.gpuFrames<30)Render(view,phase,age,r.actorId,r.sourceId,"Rotate_"+r.actorId+"_"+report.rolls);}
                CheckPulse(phase,t);
            }
            foreach(int hz in new[]{15,30,60})foreach(int stall in new[]{0,180,400}){
                var counts=rolls.ToDictionary(t=>Key(t.step.turtleRoll),t=>new Clock{activation=Key(t.step.turtleRoll),context=context,seed=seed,actionIndex=action,hz=hz,stallMs=stall});
                float age=0,debt=0;int frames=0,trigger=0;var boundaries=rolls.SelectMany(t=>new[]{t.start+t.step.turtleRoll.rollStart*.22f-.001f,t.start+t.step.turtleRoll.rollStart-.001f,t.start+t.step.turtleRoll.unrollStart+.0504f-.001f}).OrderBy(x=>x).ToArray();
                while(age<phase.duration&&frames++<10000){
                    PairCheck(view,phase,age);
                    foreach(var t in rolls){var r=t.step.turtleRoll;float local=age-t.start;if(local<0||local>=Math.Min(t.step.duration,r.unrollStart+.18f))continue;var d=Actor(view,phase,r.actorId,age);var n=counts[Key(r)];if(local<r.rollStart&&d.key=="turtle_retract")n.retract++;if(local>=r.rollStart&&local<r.unrollStart&&d.key=="turtle_shell"&&(r.fromX==r.toX||Math.Abs(Mathf.DeltaAngle(0,d.angle))>8))n.rotation++;if(local>=r.unrollStart&&d.key=="turtle_retract")n.emerge++;}
                    float dt=1f/hz;if(stall>0&&trigger<boundaries.Length&&age+dt>=boundaries[trigger]){dt=stall/1000f;trigger++;}float paid=Math.Min(debt,dt*.5f);debt-=paid;float request=dt+paid,allowed=BoardPlayback.VisibleAdvance(phase,request,age);Need(report,allowed>0&&allowed<=request+.0001f,"Multi-actor clock stalled/advanced beyond requested time.");debt=Math.Min(.5f,debt+request-allowed);age=Math.Min(phase.duration,age+allowed);
                }
                Need(report,frames<10000,"Multi-actor clock failed to finish.");
                foreach(var c in counts.Values){Need(report,c.retract>0&&c.rotation>0&&c.emerge>0,"Multi-actor frame guard skipped a pose: "+c.activation+" "+hz+"Hz stall"+stall);report.clocks.Add(c);}
            }
            foreach(var gravity in Tracks(phase).Where(t=>t.step.kind=="gravity"))foreach(var motion in gravity.step.motion){
                if(!gravity.step.before.pieces.Any(p=>p.id==motion.id&&p.family=="millcart"))continue;
                var legs=motion.path??new List<FallLeg>{new FallLeg{delay=motion.delay,seconds=motion.seconds}};
                foreach(var leg in legs){float age=gravity.start+leg.delay+leg.seconds*.5f;if(!TileFall.Moving(motion,age-gravity.start))continue;
                    TileFall.Position(motion,age-gravity.start,out float x,out float y);var d=Actor(view,phase,motion.id,age);
                    Need(report,d.key=="turtle_1"&&Math.Abs(d.angle)<.001f&&Math.Abs(d.x-x)<.015f&&Math.Abs(d.y-y)<.015f,"Existing Turtle lost its own upright dated gravity path.");report.actorFallSamples++;
                    if(report.actorFallSamples<=8)Render(view,phase,age,motion.id,"","UprightFall_"+motion.id+"_"+report.actorFallSamples);
                }
            }
        }
        static void CheckTurn(LevelData level,TurnResult turn)
        {
            rawTurn=turn;
            var phases=BoardPlayback.Build(turn.steps,level);var paths=new[]{"HOTR_Turtle51/Turtle_Idle","HOTR_Turtle51/Turtle_Retracting","HOTR_Turtle51/Turtle_Shell"};
            if(turn.steps.Any(s=>s.turtleRoll!=null)){
                var resources=new CommandResourcePreparation(assets).Build(phases);
                Need(report,paths.All(p=>resources.All.Contains(p)),"Three-pose command preparation is incomplete.");
                Need(report,paths.All(p=>bank.RequiredResources(phases).Contains(p)),"Atlas prewarming omitted a Turtle pose.");
            }
            foreach(var phase in phases){CheckPhase(phase);CheckDeliveryClearance(phase);}
        }
        static void Route(LevelData level,CampaignReplay route,BoardCheckpoint checkpoint=null)
        {
            Need(report,level.globalLevel==53&&route.level==53,"Visual route escaped Level53.");seed=route.seed;var board=checkpoint==null?new BoardModel(level,(uint)seed):BoardModel.FromCheckpoint(level,checkpoint);
            for(action=0;action<route.actions.Length;action++){Need(report,CampaignReplayRules.Apply(board,route.actions[action],out var turn,out string error),error);string state=JsonUtility.ToJson(board.Checkpoint());if(!overlapRepro||action==4)CheckTurn(level,turn);Need(report,state==JsonUtility.ToJson(board.Checkpoint()),"Rendering changed model/RNG.");if(overlapRepro&&action==4)return;}
            Need(report,board.Status==route.expectedStatus,"Visual route final state differs.");if(context=="Natural"){Need(report,board.Status=="Won"&&board.Moves==18-route.actions.Length,"Natural18-move clear failed.");report.clears++;}
        }
        public static void RunGpu(){overlapRepro=false;RunCore();}
        public static void RunOverlapRepro(){if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("HOTR_TURTLE53_VISUAL_OUTPUT")))throw new InvalidOperationException("Separate fresh output override required for overlap reproduction.");overlapRepro=true;RunCore();}
        static void RunCore()
        {
            report=new Report();Directory.CreateDirectory(Path.Combine(Output,"GPU"));
            try{
                Need(report,SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null,"Actual GPU required.");var level=Definition();Need(report,level.globalLevel==53&&level.turtleRollVersion==1,"Current53 Turtle flag required.");
                assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");bank=new M46AtlasBank(assets,true);bank.ConfigureChapterTwoReference(true);bank.ConfigureTurtle51(true);
                root=new GameObject("Level53 independent GPU");camera=new GameObject("GPU camera").AddComponent<Camera>();camera.transform.SetParent(root.transform,false);camera.orthographic=true;camera.orthographicSize=5.8f;camera.transform.localPosition=new Vector3(4,5,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.cullingMask=1<<30;target=new RenderTexture(900,1100,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;material=new Material(Shader.Find("Sprites/Default"));
                foreach(var route in Routes().Where(r=>!overlapRepro||r.seed==253060)){context="Natural";Route(level,route);}
                if(!overlapRepro){var components=JsonUtility.FromJson<Bundle>(File.ReadAllText(Path.Combine(Native,"ComponentScenarios.json")));Need(report,components.cases.Length>0,"Independent multi-actor power component is required.");foreach(var c in components.cases){context=c.name;Route(JsonUtility.FromJson<LevelData>(c.definitionJson),c.route,string.IsNullOrEmpty(c.initialCheckpointJson)?null:JsonUtility.FromJson<BoardCheckpoint>(c.initialCheckpointJson));}Need(report,report.clears==3&&report.pulses>=3,"Three natural clears and independent body pulse witnesses are required.");}
                report.status=overlapRepro?"PASS_LEVEL53_TARGETED_OVERLAP_REPRO":"PASS_LEVEL53_MULTI_ACTOR_GPU";
            }catch(Exception e){report.status="FAIL_LEVEL53_MULTI_ACTOR_GPU";report.error=e.ToString();Debug.LogException(e);}
            finally{if(root)UnityEngine.Object.DestroyImmediate(root);if(target){target.Release();UnityEngine.Object.DestroyImmediate(target);}if(material)UnityEngine.Object.DestroyImmediate(material);bank?.Dispose();rendered.Clear();}
            File.WriteAllText(Path.Combine(Output,"GPU","Verification.json"),JsonUtility.ToJson(report,true));Debug.Log(report.status+" checks="+report.checks);if(Application.isBatchMode)EditorApplication.Exit(report.status.StartsWith("PASS_")?0:1);
        }
    }
}
#endif
