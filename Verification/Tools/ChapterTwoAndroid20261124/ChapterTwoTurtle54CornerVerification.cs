#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    // Separate targeted verification entry. The failed full GPU cohort and
    // its exact three helper sources remain immutable.
    public static partial class ChapterTwoTurtle54VisualVerification {
        [Serializable] public sealed class CornerSample {
            public float age,clearance,xA,yA,xB,yB;public int actorId,otherId;public string otherFamily;
        }
        [Serializable] public sealed class CornerResult {
            public string status="RUNNING",error="",scope="Actual Unity GPU; retained Level54 retry267271 action3 only. Model/raw path unchanged; compiled elbow and all incoming-body clearances.";
            public int checks,samples,bodyPairSamples,gpuFrames;public float oldFailureAge=1.5333337783813477f;
            public float elbowStart,elbowTurn,elbowEnd,gem230Start,gem230Arrival;
            public CornerSample minimum;public TurnResult rawTurn;public BoardStep compiledPhase;public List<Track> tracks;
        }
        static CornerResult cornerResult;
        static void CornerNeed(bool ok,string message){cornerResult.checks++;if(!ok)throw new InvalidOperationException(message);}
        static void CornerBodies(BoardPresentation view,BoardStep phase,float age,Dictionary<int,string> families){
            var all=view.Sample(phase,phase.before,age,0);var turtles=all.Where(IsTurtle).ToArray();CornerNeed(turtles.Select(d=>d.pieceId).Distinct().Count()==turtles.Length,"One Turtle owns duplicate target bodies.");
            foreach(var actor in turtles){
                var others=all.Where(d=>d.alpha>.1f&&d.pieceId>0&&d.pieceId!=actor.pieceId&&families.ContainsKey(d.pieceId)&&
                    (families[d.pieceId]=="millcart"?IsTurtle(d):families[d.pieceId]=="gem"?d.bank=="body"&&d.key.StartsWith("tile",StringComparison.Ordinal):families[d.pieceId]=="power"));
                foreach(var other in others){float clearance=Math.Max(Math.Abs(actor.x-other.x),Math.Abs(actor.y-other.y));var sample=new CornerSample{age=age,clearance=clearance,actorId=actor.pieceId,otherId=other.pieceId,otherFamily=families[other.pieceId],xA=actor.x,yA=actor.y,xB=other.x,yB=other.y};
                    if(cornerResult.minimum==null||clearance<cornerResult.minimum.clearance)cornerResult.minimum=sample;cornerResult.bodyPairSamples++;
                    if(clearance<.60f-.00001f){File.WriteAllText(Path.Combine(Output,"CornerFailure.json"),JsonUtility.ToJson(cornerResult,true));Render(view,phase,age,0,"","CornerBodyOverlap");}
                    CornerNeed(clearance>=.60f-.00001f,"Actual Turtle/incoming-body overlap: "+actor.pieceId+"/"+other.pieceId+" at"+age+" clearance"+clearance);
                }
            }cornerResult.samples++;
        }
        public static void RunCornerRepro(){
            string priorOutput=Environment.GetEnvironmentVariable("HOTR_TURTLE54_VISUAL_OUTPUT");
            Environment.SetEnvironmentVariable("HOTR_TURTLE54_VISUAL_OUTPUT",Environment.GetEnvironmentVariable("HOTR_TURTLE54_CORNER_OUTPUT")??Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level54Review/Visual/CornerFixTarget"));
            cornerResult=new CornerResult();report=new Report();Directory.CreateDirectory(Output);Directory.CreateDirectory(Path.Combine(Output,"GPU"));int code=1;
            try{
                CornerNeed(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null,"Actual graphics device required.");context="CornerTarget";seed=267271;action=3;
                var level=Definition();var route=Routes().Single(r=>r.seed==seed);var board=new BoardModel(level,(uint)seed);TurnResult turn=null;
                for(int i=0;i<=3;i++)CornerNeed(CampaignReplayRules.Apply(board,route.actions[i],out turn,out string error),error);
                string checkpoint=JsonUtility.ToJson(board.Checkpoint());var rawDiagonals=turn.steps.SelectMany(s=>s.motion).Where(m=>m.id==76&&m.fromX==0&&m.fromY==7&&m.toX==1&&m.toY==6).ToArray();
                CornerNeed(rawDiagonals.Length==1&&(rawDiagonals[0].path==null||rawDiagonals[0].path.Count==0),"Raw Turtle76 must retain its original single model diagonal.");
                var phases=BoardPlayback.Build(turn.steps,level);var owners=phases.SelectMany(p=>Tracks(p).Where(t=>t.step.kind=="gravity").SelectMany(t=>t.step.motion.Where(m=>m.id==76&&m.fromX==0&&m.fromY==7&&m.toX==1&&m.toY==6).Select(m=>new{phase=p,track=t,motion=m}))).ToArray();
                CornerNeed(owners.Length==1,"Target needs one exact compiled gravity owner.");var owner=owners.Single();var motion=owner.motion;
                CornerNeed(motion.path!=null&&motion.path.Count==2,"Target must use exactly the approved two ordinary legs.");var horizontal=motion.path[0];var vertical=motion.path[1];
                CornerNeed(horizontal.fromX==0&&horizontal.fromY==7&&horizontal.toX==1&&horizontal.toY==7&&vertical.fromX==1&&vertical.fromY==7&&vertical.toX==1&&vertical.toY==6&&vertical.delay>=horizontal.delay+horizontal.seconds-.00001f,"Target elbow changed endpoints or teleported between legs.");
                var rolls=Tracks(owner.phase).Where(t=>t.step.turtleRoll!=null&&(t.step.turtleRoll.actorId==69||t.step.turtleRoll.actorId==76)).ToArray();
                CornerNeed(rolls.Length==2&&rolls.All(t=>t.step.turtleRoll.sourceId=="turn_4_power_1"&&t.step.turtleRoll.fromX==7&&t.step.turtleRoll.toX==0),"Original shared power-source/two raw rolls changed.");
                var gem=Tracks(owner.phase).Where(t=>t.step.kind=="gravity").SelectMany(t=>t.step.motion.Where(m=>m.id==230).Select(m=>new{track=t,motion=m})).Single();
                CornerNeed(gem.motion.spawned&&gem.motion.toX==1&&gem.motion.toY==7,"Original top-born follower230 identity/destination changed.");
                cornerResult.rawTurn=turn;cornerResult.compiledPhase=owner.phase;cornerResult.tracks=Tracks(owner.phase).ToList();
                cornerResult.elbowStart=owner.track.start+horizontal.delay;cornerResult.elbowTurn=owner.track.start+vertical.delay;cornerResult.elbowEnd=owner.track.start+vertical.delay+vertical.seconds;
                cornerResult.gem230Start=gem.track.start+gem.motion.delay;cornerResult.gem230Arrival=gem.track.start+gem.motion.delay+gem.motion.seconds;
                assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");bank=new M46AtlasBank(assets,true);bank.ConfigureChapterTwoReference(true);bank.ConfigureTurtle51(true);
                root=new GameObject("Level54 corner target");camera=new GameObject("Corner camera").AddComponent<Camera>();camera.transform.SetParent(root.transform,false);camera.orthographic=true;camera.orthographicSize=5.3f;camera.transform.localPosition=new Vector3(3.5f,4.5f,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.cullingMask=1<<30;
                target=new RenderTexture(800,1000,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;material=new Material(Shader.Find("Sprites/Default"));cabinetMaterial=new Material(Resources.Load<Shader>("HOTR_Cabinet431/Light"));
                var view=View();view.Add(owner.phase,0);var families=new Dictionary<int,string>();foreach(var t in Tracks(owner.phase)){foreach(var p in t.step.before.pieces.Concat(t.step.after.pieces))families[p.id]=p.family;foreach(var r in t.step.removed)families[r.piece.id]=r.piece.family;}
                float begin=Math.Max(0,cornerResult.elbowStart-.0001f),end=Math.Max(owner.phase.duration,cornerResult.gem230Arrival)+.1f;
                for(float time=begin;time<=end;time+=.001f)CornerBodies(view,owner.phase,time,families);
                var samples=new[]{Tuple.Create("BeforeElbow",begin),Tuple.Create("OldFailureAge",cornerResult.oldFailureAge),Tuple.Create("HorizontalMiddle",cornerResult.elbowStart+(cornerResult.elbowTurn-cornerResult.elbowStart)*.5f),Tuple.Create("ElbowTurn",cornerResult.elbowTurn),Tuple.Create("VerticalMiddle",cornerResult.elbowTurn+(cornerResult.elbowEnd-cornerResult.elbowTurn)*.5f),Tuple.Create("AfterElbow",cornerResult.elbowEnd+.0001f),Tuple.Create("Follower230Arrival",cornerResult.gem230Arrival+.0001f)};
                foreach(var sample in samples){CornerBodies(view,owner.phase,sample.Item2,families);Render(view,owner.phase,sample.Item2,0,"turn_4_power_1",sample.Item1);}
                CornerNeed(checkpoint==JsonUtility.ToJson(board.Checkpoint())&&CampaignReplayRules.Fingerprint(board)==route.actions[3].after,"Rendering/compiler changed model, endpoint, costs or RNG.");cornerResult.status="PASS_LEVEL54_CORNER_REPRO";code=0;
            }catch(Exception e){cornerResult.status="FAIL_LEVEL54_CORNER_REPRO";cornerResult.error=e.ToString();Debug.LogException(e);}
            finally{if(root)UnityEngine.Object.DestroyImmediate(root);if(target){target.Release();UnityEngine.Object.DestroyImmediate(target);}if(material)UnityEngine.Object.DestroyImmediate(material);if(cabinetMaterial)UnityEngine.Object.DestroyImmediate(cabinetMaterial);bank?.Dispose();rendered.Clear();cornerResult.gpuFrames=report.gpuFrames;File.WriteAllText(Path.Combine(Output,"Verification.json"),JsonUtility.ToJson(cornerResult,true));Debug.Log(cornerResult.status+" checks="+cornerResult.checks+" dense="+cornerResult.samples);Environment.SetEnvironmentVariable("HOTR_TURTLE54_VISUAL_OUTPUT",priorOutput);}
            if(Application.isBatchMode)EditorApplication.Exit(code);
        }
    }
}
#endif
