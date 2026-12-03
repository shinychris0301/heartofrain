#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
using Motion=HeartOfTheRain.M46.Motion;

namespace HeartOfTheRain.Verification
{
    // Staged outside Assets. Uses the real model, compiled playback, sampler and
    // clock limiter. Controlled GPU fixture; actual GameplayScreen is separate.
    public static class ChapterTwoTurtle51CompositeVerification
    {
        [Serializable] sealed class PoseFrame {public int seed,actionIndex;public string sourceId,name,key;public float age,x,y,angle;}
        [Serializable] sealed class ClockRow {public int seed,actionIndex,hz,stallMs,frames,activations,retractSamples,rotatedShellSamples,emergeSamples;}
        [Serializable] sealed class BirthWitness {public int seed,actionIndex,phase,id,color;public string sourceId,cause;public bool missingWithoutScopedCache;public float birth,alive,removed,x,y;}
        [Serializable] sealed class Report {
            public string status="RUNNING",error="";
            public string scope="Level51 only. Actual Unity model and GPU rendering of compiled composite playback; controlled15/30/60Hz and180/400ms stall-clock samples. No Android or human-balance claim. GameplayScreen evidence is captured separately.";
            public int checks,gpuFrames,oneCellActivations,bodyPulseChecks,ordinaryPowerOverlaps,preparedResourceCases,occupancySamples;
            public List<ClockRow> clocks=new List<ClockRow>();public List<PoseFrame> frames=new List<PoseFrame>();
            public List<BirthWitness> births=new List<BirthWitness>();
        }
        [Serializable] sealed class Track {public BoardStep step;public float start,leadIn;}
        [Serializable] sealed class CollisionWitness {public int seed,actionIndex;public float age;public DrawSprite actor,gem;public Motion motion;public BoardStep composite;public List<Track> tracks;public TurnResult raw;}
        sealed class RollCase {public BoardStep composite;public Track track;public TurtleRollActivation roll;public Motion motion;public float end;}
        sealed class Counts {public int retract,shell,rotated,emerge;}
        static Report report;
        static M46AtlasBank bank;
        static GameObject root;
        static Camera camera;
        static Material material;
        static M46Assets assets;
        static int caseSeed;
        static int caseAction;
        static TurnResult rawTurn;
        static RenderTexture target;
        static readonly List<GameObject> renderers=new List<GameObject>();
        static string Project=>Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
        static string Output=>Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerGravity/CompositeGPU");
        static string Replays=>Environment.GetEnvironmentVariable("HOTR_TURTLE51_REPLAYS")??Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerGravity/Native/CurrentReplays.json");
        static void Need(bool value,string detail){report.checks++;if(!value)throw new InvalidOperationException(detail);}
        static BoardPresentation View()=>new BoardPresentation{columns=9,rows=9,left=-.5f,right=8.5f,bottom=-.5f,ReferenceChapterTwo=true,TurtleRoll51=true};
        static bool Same(TurtleRollActivation a,TurtleRollActivation b)=>a!=null&&b!=null&&a.actorId==b.actorId&&a.sourceId==b.sourceId&&a.row==b.row&&a.direction==b.direction&&a.fromX==b.fromX&&a.toX==b.toX;
        static IEnumerable<Track> Tracks(BoardStep step,float start=0,float leadIn=0)
        {
            yield return new Track{step=step,start=start,leadIn=leadIn};
            foreach(var track in step.playbackTracks??new List<PlaybackTrack>())
                foreach(var child in Tracks(track.step,start+track.start-leadIn,track.leadIn))yield return child;
        }
        static DrawSprite[] ActorDraws(BoardPresentation view,BoardStep step,int id,float age)=>view.Sample(step,step.before,age,0)
            .Where(d=>d.pieceId==id&&d.bank=="body"&&(d.key.StartsWith("turtle_",StringComparison.Ordinal)||d.key=="millcart_1"||d.key=="armadillo_1")).ToArray();
        static DrawSprite Actor(BoardPresentation view,BoardStep step,int id,float age)
        {
            var body=ActorDraws(view,step,id,age);
            Need(body.Length==1,"Composite must render one owned Turtle body, never zero/overlapping duplicates.");
            Need(body[0].masked&&body[0].key.StartsWith("turtle_",StringComparison.Ordinal)&&Finite(body[0].x)&&Finite(body[0].y)&&Finite(body[0].angle),"Composite Turtle pose is invalid or selects superseded artwork.");
            return body[0];
        }
        static bool Finite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
        static BoardStep WithoutBodyContacts(BoardStep source,Dictionary<BoardStep,BoardStep> seen=null)
        {
            seen=seen??new Dictionary<BoardStep,BoardStep>();if(seen.TryGetValue(source,out var old))return old;
            var copy=new BoardStep{kind=source.kind,label=source.label,duration=source.duration,triggerTime=source.triggerTime,triggerOriginId=source.triggerOriginId,
                before=source.before,after=source.after,powerPlan=source.powerPlan,powerActivationId=source.powerActivationId,booster=source.booster,damage=source.damage,removed=source.removed,motion=source.motion,
                created=source.created,collections=source.collections,laserInterceptions=source.laserInterceptions,floorChanges=source.floorChanges,turtleRoll=source.turtleRoll,
                obstacleContacts=source.obstacleContacts.Where(c=>c.activation==null||!c.activation.StartsWith("turtle_trigger/",StringComparison.Ordinal)).ToList()};
            seen.Add(source,copy);
            if(source.playbackTracks!=null)copy.playbackTracks=source.playbackTracks.Select(t=>new PlaybackTrack{step=WithoutBodyContacts(t.step,seen),start=t.start,leadIn=t.leadIn}).ToList();
            return copy;
        }
        static void Render(BoardPresentation view,BoardStep step,int actor,float age,int action,string sourceId,string name,bool wholeScene=false,bool gemWitness=false)
        {
            name="Seed"+caseSeed+"_"+name;
            foreach(var item in renderers)UnityEngine.Object.DestroyImmediate(item);renderers.Clear();
            var actorPose=gemWitness?view.Sample(step,step.before,age,0).Single(d=>d.pieceId==actor&&d.bank=="body"):Actor(view,step,actor,age);
            var draws=wholeScene?view.Sample(step,step.before,age,0):new List<DrawSprite>{actorPose};
            foreach(var draw in draws){
                var sprite=bank.Get(draw);if(!sprite||draw.alpha<=0)continue;
                var go=new GameObject(draw.key);go.layer=30;go.transform.SetParent(root.transform,false);var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sharedMaterial=material;
                sr.color=new Color(draw.red,draw.green,draw.blue,draw.alpha);sr.sortingOrder=draw.order;
                go.transform.position=new Vector3(draw.x,draw.y,0);go.transform.localScale=new Vector3(draw.sx,draw.sy,1);go.transform.rotation=Quaternion.Euler(0,0,draw.angle);renderers.Add(go);
            }
            camera.Render();var previous=RenderTexture.active;var image=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);
            try{RenderTexture.active=target;image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();Need(image.GetPixels32().Count(p=>p.a>32)>120,"Actual composite GPU body is invisible.");File.WriteAllBytes(Path.Combine(Output,name+".png"),image.EncodeToPNG());}
            finally{RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(image);}
            report.gpuFrames++;report.frames.Add(new PoseFrame{seed=caseSeed,actionIndex=action,sourceId=sourceId,name=name,key=actorPose.key,age=age,x=actorPose.x,y=actorPose.y,angle=actorPose.angle});
        }
        static void CheckPulse(RollCase item,int action)
        {
            if(item.roll.sourceKind!="power")return;
            // Composite contacts intentionally duplicate their immutable raw
            // event data. Select the actual power source, not the outer copy.
            var source=Tracks(item.composite).Where(t=>t.step.kind=="power"&&t.step.powerPlan!=null&&t.step.obstacleContacts.Any(c=>c.activation=="turtle_trigger/"+item.roll.sourceId)).ToArray();
            Need(source.Length==1,"Direct-body pulse must match one exact raw sourceId.");
            var actor=source[0].step.before.pieces.Single(p=>p.id==item.roll.actorId);
            var contact=source[0].step.obstacleContacts.Single(c=>c.activation=="turtle_trigger/"+item.roll.sourceId&&c.x==actor.x&&c.y==actor.y);
            float age=source[0].start+contact.time-source[0].leadIn+.04f;
            var view=View();view.Add(item.composite,0);var pulse=Actor(view,item.composite,actor.id,age);
            var controlStep=WithoutBodyContacts(item.composite);var controlView=View();controlView.Add(controlStep,0);var control=Actor(controlView,controlStep,actor.id,age);
            Need(Math.Abs(pulse.x-actor.x)<.02f&&Math.Abs(pulse.y-actor.y)<.02f,"Scheduled body pulse must use the source snapshot position, not the outer composite's initial position.");
            Need(pulse.sx>control.sx+.01f&&pulse.sy<control.sy-.008f,"The source-clock body contact pulse is missing.");
            report.bodyPulseChecks++;
            Render(view,item.composite,actor.id,age,action,item.roll.sourceId,"Action"+action+"_Pulse_"+report.bodyPulseChecks);
        }
        static void CheckGeometry(RollCase item,int action)
        {
            var roll=item.roll;var step=item.composite;var view=View();view.Add(step,0);
            Need(item.track.leadIn==0&&item.track.step.kind=="cartTravel","A raw Turtle travel track must keep its own zero-lead-in clock.");
            Need(item.motion.fromY==roll.row&&item.motion.toY==roll.row,"Raw roll escaped its model row.");
            int distance=Math.Abs(roll.toX-roll.fromX);if(distance==1)report.oneCellActivations++;
            for(int i=0;i<=20;i++){
                float u=i/20f,age=item.track.start+roll.rollStart+item.motion.seconds*u;var d=Actor(view,step,roll.actorId,age);
                Need(d.key=="turtle_shell"&&(distance==0?Math.Abs(d.x-roll.fromX)<=.281f:Math.Abs(d.x-Mathf.Lerp(roll.fromX,roll.toX,u))<.015f)&&Math.Abs(d.y-roll.row)<.001f,"Nested shell pose lost its exact activation row, endpoints or constant-speed contacts.");
            }
            float rotated=item.track.start+roll.rollStart+item.motion.seconds/(4*Math.Max(1,distance));
            if(distance>0)Need(Math.Abs(Mathf.DeltaAngle(0,Actor(view,step,roll.actorId,rotated).angle))>70,"A one-quarter-cell shell sample must visibly rotate.");
            if(item.track.start>.0002f){var before=Actor(view,step,roll.actorId,item.track.start-.0001f);var after=Actor(view,step,roll.actorId,item.track.start+.0001f);Need(Math.Abs(before.x-after.x)<.005f&&Math.Abs(before.y-after.y)<.005f,"Dated fall/roll ownership snapped at a raw roll boundary.");}
            Render(view,step,roll.actorId,rotated,action,roll.sourceId,"Action"+action+"_Rotation_"+roll.sourceId.Replace('/','_'));
            CheckPulse(item,action);
        }
        static void CheckClock(BoardStep composite,List<RollCase> rolls,int action,int hz,int stallMs)
        {
            var view=View();view.Add(composite,0);var counts=rolls.ToDictionary(r=>r.roll.sourceId,r=>new Counts());
            var triggers=rolls.SelectMany(r=>new[]{r.track.start+r.roll.rollStart*.22f-.001f,r.track.start+r.roll.rollStart-.001f,r.track.start+r.roll.unrollStart+.18f*.28f-.001f}).OrderBy(t=>t).ToArray();
            int trigger=0,frames=0;float age=0,debt=0;DrawSprite prior=null;float priorAge=0;
            int actorId=rolls[0].roll.actorId;float retire=composite.removed.Where(r=>r.piece.id==actorId).Select(r=>r.time+(r.cause=="obstacle"?.24f:r.cause=="delivery"?0:.035f)).DefaultIfEmpty(float.PositiveInfinity).Min();
            var maxDebtField=typeof(GameplayScreen).GetField("MaxPlaybackDebt",BindingFlags.NonPublic|BindingFlags.Static);
            float maxDebt=maxDebtField==null?.5f:Convert.ToSingle(maxDebtField.GetRawConstantValue());
            while(age<composite.duration&&frames<10000){
                frames++;var bodies=ActorDraws(view,composite,actorId,age);Need(bodies.Length==(age<retire?1:0),"Composite lost/overlapped its owned Turtle body or retained it past the dated delivery retirement.");
                if(bodies.Length==1){
                    var d=bodies[0];
                    if(prior!=null){float elapsed=age-priorAge;Need(Math.Abs(d.x-prior.x)<=8.35f*elapsed+.31f,"Composite horizontally teleported the Turtle.");Need(Math.Abs(d.y-prior.y)<=28.1f*elapsed+.16f,"Composite vertically teleported the Turtle.");}
                    prior=d;priorAge=age;
                    foreach(var r in rolls){float local=age-r.track.start;var n=counts[r.roll.sourceId];
                        if(local>=0&&local<r.roll.rollStart&&d.key=="turtle_retract")n.retract++;
                        if(local>=r.roll.rollStart&&local<r.roll.unrollStart&&d.key=="turtle_shell"){n.shell++;if(Math.Abs(Mathf.DeltaAngle(0,d.angle))>8)n.rotated++;}
                        if(local>=r.roll.unrollStart&&age<r.end&&d.key=="turtle_retract")n.emerge++;
                    }
                }
                float dt=1f/hz;
                if(stallMs>0&&trigger<triggers.Length&&age+dt>=triggers[trigger]){dt=stallMs/1000f;trigger++;}
                float paid=Math.Min(debt,dt*.5f);debt-=paid;float requested=dt+paid;
                float allowed=BoardPlayback.VisibleAdvance(composite,requested,age);Need(allowed>0&&allowed<=requested+.0001f,"Visible clock must make finite forward progress.");
                debt=Math.Min(maxDebt,debt+requested-allowed);age=Math.Min(composite.duration,age+allowed);
            }
            Need(frames<10000,"Clock fixture stalled indefinitely.");
            var row=new ClockRow{seed=caseSeed,actionIndex=action,hz=hz,stallMs=stallMs,frames=frames,activations=rolls.Count};
            foreach(var r in rolls){var n=counts[r.roll.sourceId];Need(n.retract>0&&(r.roll.fromX==r.roll.toX?n.shell>0:n.rotated>0)&&n.emerge>0,"A short exact-source activation lost retract, shell/required rotation or emergence at "+hz+"Hz/stall"+stallMs+": "+r.roll.sourceId);row.retractSamples+=n.retract;row.rotatedShellSamples+=n.rotated;row.emergeSamples+=n.emerge;}
            report.clocks.Add(row);
        }
        static void CheckFallAndOverlap(BoardStep composite,List<RollCase> rolls,int action)
        {
            int actor=rolls[0].roll.actorId;float lastRoll=rolls.Max(r=>r.end);var view=View();view.Add(composite,0);
            Need(!composite.motion.Any(m=>m.id==actor),"A rolling actor must be owned by dated child gravity and raw roll tracks, with no duplicate outer route.");
            var falls=Tracks(composite).Where(t=>t.step.kind=="gravity").SelectMany(t=>t.step.motion.Where(m=>m.id==actor).Select(m=>new{track=t,move=m})).OrderBy(f=>f.track.start+f.move.delay).ToArray();
            int fallIndex=0;
            foreach(var fall in falls){
                var m=fall.move;Need(fall.track.start==0&&fall.track.leadIn==0,"Compiled child gravity must retain globally dated fall clocks.");
                float time=fall.track.start+m.delay+m.seconds*.5f;var d=Actor(view,composite,actor,time);TileFall.Position(m,time-fall.track.start,out float x,out float y);
                Need(d.key=="turtle_1"&&Math.Abs(d.angle)<.001f&&Math.Abs(d.x-x)<.01f&&Math.Abs(d.y-y)<.01f,"Nested raw rolls failed to yield to a dated upright intermediate/final fall.");
                float start=fall.track.start+m.delay;
                if(start>.0002f){var before=Actor(view,composite,actor,start-.0001f);var after=Actor(view,composite,actor,start+.0001f);Need(Math.Abs(before.x-m.fromX)<.005f&&Math.Abs(before.y-m.fromY)<.005f&&Math.Abs(before.x-after.x)<.005f&&Math.Abs(before.y-after.y)<.005f,"Roll-to-dated-fall ownership handoff snapped between cells.");}
                Render(view,composite,actor,time,action,"","Action"+action+"_UprightFall_"+(++fallIndex));
            }
            bool laterFall=falls.Any(f=>f.track.start+f.move.delay>=lastRoll-.001f);
            if(!laterFall&&!composite.removed.Any(r=>r.piece.id==actor)&&composite.duration>lastRoll+.005f){var last=rolls.OrderBy(r=>r.end).Last();var held=Actor(view,composite,actor,(lastRoll+composite.duration)*.5f);Need(Math.Abs(held.x-last.roll.toX)<.01f&&Math.Abs(held.y-last.roll.row)<.01f,"A no-final-fall composite snapped back to its initial actor cell.");}
            foreach(var move in composite.motion.Where(m=>m.id!=actor&&m.toY<m.fromY&&m.seconds>0)){
                var piece=composite.before.pieces.Concat(composite.after.pieces).Concat(composite.removed.Select(r=>r.piece)).FirstOrDefault(p=>p.id==move.id);if(piece?.family!="gem")continue;
                if(move.delay>.01f&&!move.spawned){var before=view.Sample(composite,composite.before,move.delay-.005f,0).FirstOrDefault(d=>d.pieceId==move.id&&d.bank=="body");if(before!=null)Need(Math.Abs(before.x-move.fromX)<.03f&&Math.Abs(before.y-move.fromY)<.03f,"An ordinary tile entered its reserved path before its compiled release.");}
                var times=move.path!=null&&move.path.Count>0?move.path.Select(l=>l.delay+l.seconds*.55f):new[]{move.delay+move.seconds*.55f};
                foreach(float time in times){
                    bool live=TileFall.Moving(move,time)&&Tracks(composite).Any(t=>t.step.powerPlan!=null&&(t.step.powerPlan.powers??Array.Empty<ReviewPower>()).Any(p=>time-t.start+t.leadIn>=p.begin&&time-t.start+t.leadIn<p.end));
                    if(!live)continue;
                    if(ActorDraws(view,composite,actor,time).Length!=1)continue;
                    var draw=view.Sample(composite,composite.before,time,0).FirstOrDefault(d=>d.pieceId==move.id&&d.bank=="body");if(draw==null)continue;
                    TileFall.Position(move,time,out float gx,out float gy);Need(Math.Abs(draw.x-gx)<.02f&&Math.Abs(draw.y-gy)<.02f,"Ordinary tile did not follow its released fall while an independent power remains active.");
                    report.ordinaryPowerOverlaps++;Render(view,composite,actor,time,action,"","Action"+action+"_OrdinaryFallPowerOverlap_"+report.ordinaryPowerOverlaps,true);return;
                }
            }
        }
        static void CheckRollOccupancy(BoardStep composite,List<RollCase> rolls)
        {
            var view=View();view.Add(composite,0);
            var gems=composite.before.pieces.Concat(composite.after.pieces).Concat(composite.removed.Select(r=>r.piece))
                .Where(p=>p.family=="gem").Select(p=>p.id).ToHashSet();
            foreach(var item in rolls){
                for(float age=item.track.start;age<item.end;age+=1f/240){
                    var draws=view.Sample(composite,composite.before,age,0);var actor=draws.Single(d=>d.pieceId==item.roll.actorId&&d.bank=="body");
                    foreach(var move in composite.motion.Where(m=>gems.Contains(m.id)&&TileFall.Moving(m,age))){
                        var gem=draws.FirstOrDefault(d=>d.pieceId==move.id&&d.bank=="body"&&d.alpha>.1f);if(gem==null)continue;
                        // A body intentionally touches its attack target around
                        // that target's raw roll contact. All other falling
                        // tiles must wait for the owned roll cell to vacate.
                        bool target=item.track.step.removed.Any(r=>r.piece.id==move.id&&Math.Abs(age-item.track.start-r.time)<.18f);
                        if(target)continue;
                        bool clear=Math.Abs(gem.x-actor.x)>=.60f||Math.Abs(gem.y-actor.y)>=.60f;
                        if(!clear){File.WriteAllText(Path.Combine(Output,"OccupancyFailure.json"),JsonUtility.ToJson(new CollisionWitness{seed=caseSeed,actionIndex=caseAction,age=age,actor=actor,gem=gem,motion=move,composite=composite,tracks=Tracks(composite).ToList(),raw=rawTurn},true));if(bank!=null&&camera)Render(view,composite,item.roll.actorId,age,caseAction,item.roll.sourceId,"OccupancyFailure",true);}
                        Need(clear,
                            "A new/surviving falling gem occupied the Turtle's owned raw-roll cell: "+item.roll.sourceId+" gem="+move.id+" age="+age);
                        report.occupancySamples++;
                    }
                }
            }
        }
        static void CheckIntermediateBirths(LevelData level,TurnResult turn,int action)
        {
            int phaseIndex=0;
            foreach(var phase in BoardPlayback.Build(turn.steps,level)){
                phaseIndex++;if(phase.kind!="powerFall")continue;
                var outer=new HashSet<int>(phase.before.pieces.Concat(phase.after.pieces).Select(p=>p.id));
                var view=View();view.Add(phase,0);
                foreach(var removed in phase.removed.Where(r=>r.piece.family=="gem"&&!outer.Contains(r.piece.id))){
                    var move=phase.motion.SingleOrDefault(m=>m.id==removed.piece.id);if(move==null||!move.spawned)continue;
                    var source=Tracks(phase).Where(t=>t.step.kind=="power"&&t.step.powerPlan!=null&&t.step.removed.Any(r=>r.piece.id==move.id)).ToArray();
                    if(source.Length==0)continue;
                    var birth=Tracks(phase).Where(t=>t.step.kind=="gravity").SelectMany(t=>t.step.motion.Where(m=>m.id==move.id&&m.spawned)).OrderBy(m=>m.delay).FirstOrDefault();
                    Need(birth!=null,"Intermediate born-and-removed gem lacks a dated gravity witness.");
                    if(move.delay>.001f)Need(!view.Sample(phase,phase.before,move.delay-.0001f,0).Any(d=>d.pieceId==move.id&&d.bank=="body"),"Motion-witnessed newborn appeared before its actual birth clock.");
                    var legs=move.path??new List<FallLeg>{new FallLeg{delay=move.delay,seconds=move.seconds}};
                    float alive=-1,gx=0,gy=0;
                    foreach(var leg in legs){foreach(float fraction in new[]{.25f,.5f,.75f,.9f,.99f}){
                        float time=leg.delay+leg.seconds*fraction;if(time>=removed.time-.001f||!TileFall.Moving(move,time))continue;
                        TileFall.Position(move,time,out float x,out float y);if(x<-.4f||x>8.4f||y<-.4f||y>8.4f)continue;alive=time;gx=x;gy=y;break;
                    }if(alive>=0)break;}
                    if(alive<0)continue;
                    var draw=view.Sample(phase,phase.before,alive,0).SingleOrDefault(d=>d.pieceId==move.id&&d.bank=="body");
                    Need(draw!=null&&draw.key=="tile"+removed.piece.color&&Math.Abs(draw.x-gx)<.02f&&Math.Abs(draw.y-gy)<.02f,"An intermediate newborn was missing/wrong during its visible fall before a later power consumed it: seed="+caseSeed+" action="+action+" id="+move.id);
                    Need(bank.Get(draw)!=null,"Actual intermediate newborn sprite is missing.");
                    var control=View();control.TurtleRoll51=false;control.Add(phase,0);
                    Need(!control.Sample(phase,phase.before,alive,0).Any(d=>d.pieceId==move.id&&d.bank=="body"),"Renderer opt-out control must reproduce the missing intermediate body; it is not an old-APK replay.");
                    float retired=removed.time+(removed.cause=="obstacle"?.24f:removed.cause=="delivery"?0:.035f)+.001f;
                    Need(!view.Sample(phase,phase.before,retired,0).Any(d=>d.pieceId==move.id&&d.bank=="body"),"Intermediate newborn remained visible after its later power contact retirement.");
                    var witness=new BirthWitness{seed=caseSeed,actionIndex=action,phase=phaseIndex,id=move.id,color=removed.piece.color,sourceId=source.Last().step.powerActivationId,cause=removed.cause,missingWithoutScopedCache=true,birth=move.delay,alive=alive,removed=removed.time,x=gx,y=gy};report.births.Add(witness);
                    if(report.births.Count<=3)Render(view,phase,move.id,alive,action,witness.sourceId,"Action"+action+"_BornFallThenPowerHit_Id"+move.id,true,true);
                }
            }
        }
        static void Case(LevelData level,TurnResult turn,int action)
        {
            caseAction=action;rawTurn=turn;
            var raw=turn.steps.Where(s=>s.turtleRoll!=null).ToArray();Need(raw.Length>0,"Authored target action must retain Turtle activations.");
            var playback=BoardPlayback.Build(turn.steps,level);CheckResources(playback);var cases=new List<RollCase>();
            foreach(var source in raw){
                var owners=playback.SelectMany(parent=>Tracks(parent).Where(t=>Same(t.step.turtleRoll,source.turtleRoll)).Select(t=>new{parent,track=t})).ToArray();
                Need(owners.Length==1&&owners[0].parent.kind=="powerFall","Each exact actor/source/endpoints activation must occur once inside its compiled composite.");
                var t=owners[0].track;var r=source.turtleRoll;var item=new RollCase{composite=owners[0].parent,track=t,roll=r,motion=t.step.motion.Single(m=>m.id==r.actorId),end=t.start+Math.Min(t.step.duration,r.unrollStart+.18f)};cases.Add(item);CheckGeometry(item,action);
            }
            foreach(var group in cases.GroupBy(c=>c.composite)){
                var list=group.OrderBy(c=>c.track.start).ToList();CheckFallAndOverlap(group.Key,list,action);CheckRollOccupancy(group.Key,list);
                foreach(int hz in new[]{15,30,60})foreach(int stall in new[]{0,180,400})CheckClock(group.Key,list,action,hz,stall);
            }
        }
        public static void RunOccupancyRepro()
        {
            report=new Report();Directory.CreateDirectory(Output);caseSeed=251056;caseAction=3;
            try{
                assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");bank=new M46AtlasBank(assets,true);bank.ConfigureChapterTwoReference(true);bank.ConfigureTurtle51(true);
                root=new GameObject("Turtle51 targeted occupancy GPU fixture");var go=new GameObject("Fixture camera");go.transform.SetParent(root.transform,false);camera=go.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=4.8f;camera.transform.position=new Vector3(4,4,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.cullingMask=1<<30;target=new RenderTexture(900,900,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;material=new Material(Shader.Find("Sprites/Default"));
                var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L051.json")));
                var route=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Replays)).runs.Single(r=>r.seed==caseSeed);var board=new BoardModel(level,(uint)caseSeed);
                for(int action=0;action<=caseAction;action++){Need(CampaignReplayRules.Apply(board,route.actions[action],out rawTurn,out string error),error);}
                foreach(var composite in BoardPlayback.Build(rawTurn.steps,level)){
                    var rolls=Tracks(composite).Where(t=>t.step.turtleRoll!=null).Select(t=>new RollCase{composite=composite,track=t,roll=t.step.turtleRoll,motion=t.step.motion.Single(m=>m.id==t.step.turtleRoll.actorId),end=t.start+Math.Min(t.step.duration,t.step.turtleRoll.unrollStart+.18f)}).ToList();
                    CheckRollOccupancy(composite,rolls);
                    var targetRoll=rolls.SingleOrDefault(r=>r.roll.sourceId=="turn_4_power_3");
                    if(targetRoll!=null){
                        var view=View();view.Add(composite,0);float[] times={2.0160196f,targetRoll.track.start+.35f};
                        for(int index=0;index<times.Length;index++){
                            float time=times[index];var actor=Actor(view,composite,targetRoll.roll.actorId,time);
                            var gem=view.Sample(composite,composite.before,time,0).SingleOrDefault(d=>d.pieceId==197&&d.bank=="body"&&d.alpha>.1f);
                            Need(gem==null||Math.Abs(gem.x-actor.x)>=.60f||Math.Abs(gem.y-actor.y)>=.60f,"After-fix Turtle still overlaps surviving gem197 at the old or corresponding new approach time.");
                            Render(view,composite,targetRoll.roll.actorId,time,caseAction,targetRoll.roll.sourceId,index==0?"OccupancyAfter_OldTime":"OccupancyAfter_NewApproach",true);
                        }
                    }
                }
                report.status="PASS_OCCUPANCY_REPRO";
            }catch(Exception error){report.status="FAIL_OCCUPANCY_REPRO";report.error=error.ToString();Debug.LogException(error);}
            if(root)UnityEngine.Object.DestroyImmediate(root);if(material)UnityEngine.Object.DestroyImmediate(material);if(target){target.Release();UnityEngine.Object.DestroyImmediate(target);}bank?.Dispose();
            File.WriteAllText(Path.Combine(Output,"OccupancyRepro.json"),JsonUtility.ToJson(report,true));if(Application.isBatchMode)EditorApplication.Exit(report.status.StartsWith("PASS_")?0:1);
        }
        static void CheckResources(List<BoardStep> playback)
        {
            string[] paths={"HOTR_Turtle51/Turtle_Idle","HOTR_Turtle51/Turtle_Retracting","HOTR_Turtle51/Turtle_Shell"};
            string[] keys={"turtle_1","turtle_retract","turtle_shell"};
            var plan=new CommandResourcePreparation(assets).Build(playback);
            Need(paths.All(p=>plan.All.Contains(p)),"Prepared command resource plan omitted a Turtle pose.");
            for(int index=0;index<playback.Count;index++)if(Tracks(playback[index]).Any(t=>t.step.turtleRoll?.actorId>0))
                Need(paths.All(p=>plan.Phase(index).Contains(p)),"Turtle composite phase must prewarm all three pose resources.");
            var cold=bank;if(report.preparedResourceCases==0)Need(!cold.Ready(paths),"First resource lookup must start with a cold bank, not rely on prior rendered poses.");
            Need(paths.All(p=>cold.RequiredResources(playback).Contains(p)),"Legacy bank resource enumeration omitted a Turtle pose.");
            for(int i=0;i<keys.Length;i++){
                var sprite=cold.Get(new DrawSprite{bank="body",key=keys[i]});var expected=Resources.Load<Sprite>(paths[i]);
                Need(sprite&&expected&&sprite.texture==expected.texture,"Cold bank.Get selected the wrong Turtle resource: "+keys[i]);
            }
            Need(cold.Ready(paths),"Cold pose lookup did not make all three resources resident in its bank.");report.preparedResourceCases++;
        }
        static void CheckNoFinalFallControl()
        {
            // Explicit presentation control: a completed raw roll can outlive
            // its body window through unrelated VFX and have no vertical fall.
            var actor=new Piece{id=951,family="millcart",hp=1,x=2,y=4};
            var before=new BoardSnapshot{pieces=new[]{actor},goals=Array.Empty<Goal>(),coveredFloorCells=Array.Empty<Cell>(),status="Playing"};
            var afterActor=actor.Copy();afterActor.x=3;
            var after=new BoardSnapshot{pieces=new[]{afterActor},goals=Array.Empty<Goal>(),coveredFloorCells=Array.Empty<Cell>(),status="Playing"};
            var raw=new BoardStep{kind="cartTravel",before=before,after=after,duration=.48f,
                turtleRoll=new TurtleRollActivation{actorId=actor.id,sourceId="verification_no_final_fall",sourceKind="match",row=4,direction=1,fromX=2,toX=3,rollStart=.18f,unrollStart=.30f}};
            raw.motion.Add(new Motion{id=actor.id,fromX=2,fromY=4,toX=3,toY=4,seconds=.12f});
            var composite=new BoardStep{kind="powerFall",before=before,after=after,duration=1.2f,playbackTracks=new List<PlaybackTrack>{new PlaybackTrack{step=raw,start=.1f,leadIn=0}}};
            CheckResources(new List<BoardStep>{composite});
            var view=View();view.Add(composite,0);var pose=Actor(view,composite,actor.id,.9f);
            Need(pose.key=="turtle_1"&&Math.Abs(pose.x-3)<.001f&&Math.Abs(pose.y-4)<.001f,"Completed no-fall Turtle snapped back to its outer snapshot.");
            Render(view,composite,actor.id,.9f,-1,raw.turtleRoll.sourceId,"Control_NoFinalFallEndpoint");
            var item=new RollCase{composite=composite,track=new Track{step=raw,start=.1f},roll=raw.turtleRoll,motion=raw.motion[0],end=.58f};
            foreach(int hz in new[]{15,30,60})foreach(int stall in new[]{0,180,400})CheckClock(composite,new List<RollCase>{item},-1,hz,stall);
        }
        public static void Run()
        {
            report=new Report();Directory.CreateDirectory(Output);
            try{
                var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L051.json")));Need(level.globalLevel==51&&level.turtleRollVersion==1,"Only current Turtle51 is accepted.");
                var routes=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Replays)).runs.OrderBy(r=>r.seed==level.tileSeed?0:1).ToArray();
                assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");bank=new M46AtlasBank(assets,true);bank.ConfigureChapterTwoReference(true);bank.ConfigureTurtle51(true);
                root=new GameObject("Turtle51 composite GPU fixture");var cameraObject=new GameObject("Fixture camera");cameraObject.transform.SetParent(root.transform,false);camera=cameraObject.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=4.8f;camera.transform.position=new Vector3(4,4,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.cullingMask=1<<30;target=new RenderTexture(900,900,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;material=new Material(Shader.Find("Sprites/Default"));
                CheckNoFinalFallControl();
                foreach(var route in routes){
                    Need(route.level==51,"Visual replay escaped Level51.");caseSeed=route.seed;var board=new BoardModel(level,(uint)route.seed);board.ValidateCampaignOpening();
                    for(int i=0;i<route.actions.Length;i++){Need(CampaignReplayRules.Apply(board,route.actions[i],out var turn,out var error),error);CheckIntermediateBirths(level,turn,i);if(turn.steps.Any(s=>s.turtleRoll!=null)){string checkpoint=JsonUtility.ToJson(board.Checkpoint());Case(level,turn,i);Need(checkpoint==JsonUtility.ToJson(board.Checkpoint()),"Visual/clock sampling changed the authoritative model or RNG.");}}
                    if(report.oneCellActivations>=1&&report.bodyPulseChecks>0&&report.ordinaryPowerOverlaps>0)break;
                }
                Need(report.oneCellActivations>=1&&report.bodyPulseChecks>0,"Fresh natural routes must include a short one-cell roll and a source-position direct pulse; old route indices are historical.");
                Need(report.births.Count>0,"Fresh route cohort did not expose a visible born/falling/later-power-hit body; a labelled component is still required.");
                Need(report.ordinaryPowerOverlaps>0,"No actual authored ordinary-fall/live-power overlap was sampled.");
                report.status="PASS_LEVEL51_COMPOSITE_NATIVE_VISUAL";Debug.Log(report.status+" checks="+report.checks+" frames="+report.gpuFrames+" clockProfiles="+report.clocks.Count);
            }catch(Exception error){report.status="FAIL_LEVEL51_COMPOSITE_NATIVE_VISUAL";report.error=error.ToString();Debug.LogException(error);}
            finally{if(root)UnityEngine.Object.DestroyImmediate(root);if(material)UnityEngine.Object.DestroyImmediate(material);if(target){target.Release();UnityEngine.Object.DestroyImmediate(target);}bank?.Dispose();renderers.Clear();}
            File.WriteAllText(Path.Combine(Output,"Verification.json"),JsonUtility.ToJson(report,true)+"\n");if(Application.isBatchMode)EditorApplication.Exit(report.status.StartsWith("PASS_",StringComparison.Ordinal)?0:1);
        }
    }
}
#endif
