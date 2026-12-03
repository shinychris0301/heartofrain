#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    // Staged outside Assets. Real sampler/bank/GPU component checks; a separate
    // GameplayScreen run is required for application-frame evidence.
    public static class ChapterTwoTurtlePowerItems51Gpu
    {
        [Serializable] sealed class Bundle {public int version,level;public ChapterTwoTurtlePowerItems51Verification.ItemCase[] cases;}
        [Serializable] sealed class Status {public string status;}
        [Serializable] sealed class Sample {public string fixture,sourceId,stage,key;public int itemId,kind;public bool alreadyQueued;public float time,phaseStart,phaseTime,crossing,sourceStart,sourceAge,holdAt,holdFor,actorX,actorY,angle;public int worldBodies,sourceBodies;}
        [Serializable] sealed class Report {public string status="RUNNING",error="",scope="Level51 labelled power-item components. Actual native model, compiled playback, sampler, sprite bank and isolated GPU frames. Initial component checkpoints are explicit fixture inputs. No natural-earned-power, GameplayScreen, Android, audio-device, owner approval or new combo-rule claim.";public int checks,cases,items,gpuFrames,heldSources;public List<Sample> samples=new List<Sample>();}
        [Serializable] sealed class ClockRow {public string fixture;public int hz,stallMs,retract,rotated,emerge,frames;}
        [Serializable] sealed class ClockReport {public List<ClockRow> cases=new List<ClockRow>();}
        sealed class Track {public BoardStep step;public float start,leadIn,holdAt,holdFor;}
        static Report report;static M46AtlasBank bank;static GameObject root;static Camera camera;static RenderTexture target;static Material material;
        static string filter;
        static ClockReport clocks;
        static float phasePrefix;
        static readonly List<GameObject> sprites=new List<GameObject>();
        static string Project=>Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
        static string Input=>Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/ItemContacts");
        static string Output=>Environment.GetEnvironmentVariable("HOTR_TURTLE_ITEM_GPU_OUTPUT")??Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/ItemGPU");
        static void Need(bool good,string detail){report.checks++;if(!good)throw new InvalidOperationException(detail);}
        static IEnumerable<Track> Tracks(BoardStep step,float start=0,float lead=0,float holdAt=0,float holdFor=0){yield return new Track{step=step,start=start,leadIn=lead,holdAt=holdAt,holdFor=holdFor};foreach(var t in step.playbackTracks??new List<PlaybackTrack>())foreach(var c in Tracks(t.step,start+BoardPlayback.ClockTime(t.start,lead,holdAt,holdFor),t.leadIn,t.holdAt,t.holdFor))yield return c;}
        static PlaybackTrack Playback(Track t)=>new PlaybackTrack{step=t.step,start=t.start,leadIn=t.leadIn,holdAt=t.holdAt,holdFor=t.holdFor};
        static BoardPresentation View()=>new BoardPresentation{columns=9,rows=9,left=-.5f,right=8.5f,bottom=-.5f,ReferenceChapterTwo=true,TurtleRoll51=true};
        static int Atlas(int kind)=>kind==4?9:kind==5?10:kind==21?6:kind==11?29:kind==16?40:19;
        static DrawSprite Actor(List<DrawSprite> draws,int id){var bodies=draws.Where(d=>d.pieceId==id&&d.bank=="body"&&d.key.StartsWith("turtle_")&&d.alpha>.1f).ToArray();Need(bodies.Length==1,"Power traversal lost or duplicated its owned Turtle body.");return bodies[0];}
        static DrawSprite[] SourceBodies(List<DrawSprite> draws,ChapterTwoTurtlePowerItems51Verification.Expectation e)=>draws.Where(d=>d.pieceId==0&&d.bank=="originalPower"&&d.atlas==Atlas(e.itemKind)&&Math.Abs(d.x-e.itemX)<.15f&&Math.Abs(d.y-e.itemY)<.30f&&d.alpha>.1f).ToArray();
        static void Render(BoardPresentation view,BoardStep phase,float time,string name)
        {
            foreach(var sprite in sprites)UnityEngine.Object.DestroyImmediate(sprite);sprites.Clear();
            foreach(var d in view.Sample(phase,phase.before,time,0)){
                if(d.alpha<=0)continue;var sprite=bank.Get(d);if(!sprite)continue;var go=new GameObject(d.key);go.layer=30;go.transform.SetParent(root.transform,false);go.transform.position=new Vector3(d.x,d.y,0);go.transform.localScale=new Vector3(d.sx,d.sy,1);go.transform.rotation=Quaternion.Euler(0,0,d.angle);
                var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sharedMaterial=material;sr.color=new Color(d.red,d.green,d.blue,d.alpha);sr.sortingOrder=d.order;sprites.Add(go);
            }
            camera.Render();var previous=RenderTexture.active;var pixels=new Texture2D(900,900,TextureFormat.RGBA32,false);
            try{RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,900,900),0,0);pixels.Apply();Need(pixels.GetPixels32().Count(p=>p.a>32)>500,"Actual item GPU scene is empty.");File.WriteAllBytes(Path.Combine(Output,name+".png"),pixels.EncodeToPNG());report.gpuFrames++;}
            finally{RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(pixels);}
        }
        static void Record(string name,string stage,BoardPresentation view,BoardStep phase,Track source,ChapterTwoTurtlePowerItems51Verification.Expectation e,float crossing,float time,bool requireWorld,bool requireNoWorld,bool requireSource,bool photograph)
        {
            var draws=view.Sample(phase,phase.before,time,0);var actor=Actor(draws,e.actorId);int world=draws.Count(d=>d.pieceId==e.itemId&&d.order<=10&&d.alpha>.1f);var sourceBodies=SourceBodies(draws,e);
            var row=new Sample{fixture=name,sourceId=e.triggerSourceId,stage=stage,itemId=e.itemId,kind=e.itemKind,alreadyQueued=e.alreadyQueued,time=phasePrefix+time,phaseStart=phasePrefix,phaseTime=time,crossing=phasePrefix+crossing,sourceStart=phasePrefix+source.start,sourceAge=BoardPlayback.TrackAge(Playback(source),time),holdAt=source.holdAt,holdFor=source.holdFor,actorX=actor.x,actorY=actor.y,angle=actor.angle,key=actor.key,worldBodies=world,sourceBodies=sourceBodies.Length};report.samples.Add(row);
            if(requireNoWorld&&world>0)Render(view,phase,time,name+"_Item"+e.itemId+"_DuplicateOwnershipFailure");
            if(requireWorld)Need(world==1,"Original power-item world body was missing/duplicated before its valid ownership handoff: "+name+"/"+e.itemId);
            if(requireNoWorld)Need(world==0,"Idle board item survived its valid source startup/crossing and duplicates the charging source: "+name+"/"+e.itemId+" time="+time+" crossing="+row.crossing+" startup="+source.start);
            if(requireSource)Need(sourceBodies.Length>0&&sourceBodies.All(d=>bank.Get(d)!=null),"Real standalone activation artwork did not launch from its original item cell: "+name+"/"+e.itemId);
            if(photograph)Render(view,phase,time,name+"_Item"+e.itemId+"_"+stage);
        }
        static float SourceVisualLocal(BoardStep source,ChapterTwoTurtlePowerItems51Verification.Expectation e)
        {
            int atlas=Atlas(e.itemKind);
            var starts=(source.powerPlan.powers??Array.Empty<ReviewPower>()).Where(p=>p.atlas==atlas&&p.x==e.itemX&&p.y==e.itemY).Select(p=>p.begin)
                .Concat((source.powerPlan.effects??Array.Empty<ReviewFx>()).Where(f=>f.atlas==atlas&&Math.Abs(f.x-e.itemX)<.15f&&Math.Abs(f.y-e.itemY)<.30f).Select(f=>f.start)).ToArray();
            Need(starts.Length>0,"Source plan has no existing activation artwork at its fixed origin.");return starts.Min()+.03f;
        }
        static void OneCellClock(string name,BoardPresentation view,BoardStep phase,Track roll,int actorId)
        {
            var r=roll.step.turtleRoll;Need(Math.Abs(r.toX-r.fromX)==1,"Explicit short clock target must really travel exactly one cell.");
            float end=roll.start+Math.Min(roll.step.duration,r.unrollStart+.18f);var motion=roll.step.motion.Single(m=>m.id==actorId);
            foreach(int hz in new[]{15,30,60})foreach(int stall in new[]{0,180,400}){
                var row=new ClockRow{fixture=name,hz=hz,stallMs=stall};float age=0,debt=0;int index=0;
                float[] triggers={roll.start+r.rollStart*.22f-.001f,roll.start+r.rollStart-.001f,roll.start+r.unrollStart+.18f*.28f-.001f};
                while(age<end&&row.frames<10000){row.frames++;var actor=Actor(view.Sample(phase,phase.before,age,0),actorId);float local=age-roll.start;
                    if(local>=0&&local<r.rollStart&&actor.key=="turtle_retract")row.retract++;
                    if(local>=r.rollStart&&local<r.unrollStart&&actor.key=="turtle_shell"&&Math.Abs(Mathf.DeltaAngle(0,actor.angle))>8)row.rotated++;
                    if(local>=r.unrollStart&&actor.key=="turtle_retract")row.emerge++;
                    float dt=1f/hz;if(stall>0&&index<triggers.Length&&age+dt>=triggers[index]){dt=stall/1000f;index++;}
                    float paid=Math.Min(debt,dt*.5f);debt-=paid;float requested=dt+paid,allowed=BoardPlayback.VisibleAdvance(phase,requested,age);Need(allowed>0&&allowed<=requested+.0001f,"Current short-roll visible clock failed to progress.");debt=Math.Min(.5f,debt+requested-allowed);age=Math.Min(end,age+allowed);
                }
                Need(row.frames<10000&&row.retract>0&&row.rotated>0&&row.emerge>0,"Current explicitly labelled one-cell component skipped retract/rotation/emergence at "+hz+"Hz/stall"+stall+".");clocks.cases.Add(row);
            }
            float quarter=roll.start+r.rollStart+motion.seconds*.25f;Render(view,phase,quarter,name+"_ExplicitQuarterCellRotation");
        }
        static void Case(ChapterTwoTurtlePowerItems51Verification.ItemCase input)
        {
            var level=JsonUtility.FromJson<LevelData>(input.definitionJson);Need(level.globalLevel==51&&level.turtleRollVersion==1&&input.component,"GPU fixture escaped revised Level51 component scope.");
            var initial=JsonUtility.FromJson<BoardCheckpoint>(input.initialCheckpointJson);var board=BoardModel.FromCheckpoint(level,initial);
            foreach(var move in input.route.actions){Need(CampaignReplayRules.Apply(board,move,out var turn,out string error),error);var playback=BoardPlayback.Build(turn.steps,level);
                foreach(var e in input.itemExpectations){
                    var owners=playback.SelectMany(parent=>Tracks(parent).Where(t=>t.step.kind=="power"&&t.step.powerActivationId==e.triggerSourceId).Select(t=>new{parent,source=t})).ToArray();Need(owners.Length==1,"Exact item activation must have one compiled owner.");
                    var phase=owners[0].parent;var source=owners[0].source;var roll=Tracks(phase).Single(t=>t.step.turtleRoll?.actorId==e.actorId&&t.step.turtleRoll.sourceId==e.rollSourceId&&t.step.turtleRoll.fromX==e.fromX&&t.step.turtleRoll.toX==e.toX);
                    phasePrefix=playback.TakeWhile(p=>!ReferenceEquals(p,phase)).Sum(p=>p.duration);
                    Need(e.clockConvention=="whole_turn","Fixture clocks must use the whole-turn convention.");
                    var meta=roll.step.turtleRoll;var motion=roll.step.motion.Single(m=>m.id==e.actorId);float crossing=roll.start+e.contactLocalTime;
                    Need(e.alreadyQueued?source.leadIn==0&&source.start<=crossing+.0002f:source.leadIn>0&&Math.Abs(source.start-crossing)<.0002f,"A newly struck power must enter its launch sequence at the crossing. An already queued power retains its earlier full windup.");
                    if(e.alreadyQueued||e.sourceLeadIn>0){
                        Need(Math.Abs(e.rollTrackStart-phasePrefix-roll.start)<.0002f&&Math.Abs(e.powerTrackStart-phasePrefix-source.start)<.0002f&&Math.Abs(e.sourceLeadIn-source.leadIn)<.0002f,"GPU item input must bind its qualified whole-turn clocks.");
                        Need(Math.Abs(source.holdAt-e.sourceHoldAt)<.0001f&&Math.Abs(source.holdFor-e.sourceHoldFor)<.0001f,"Qualified source hold metadata is absent or stale.");
                    }
                    var view=View();view.Add(phase,0);bool representative=input.name.Contains("Row4_Right")||input.name.Contains("Endpoint")&&e.itemKind==4||input.name.Contains("Queued_4_Left")||input.name.Contains("Multiple_4_5_21_Left")||input.name.Contains("Competing_PriorFall_4");
                    if(input.caseType=="one_cell"){representative=true;OneCellClock(input.name,view,phase,roll,e.actorId);}
                    var ownership=phase.removed.Where(r=>r.piece.id==e.itemId&&r.cause=="turtle_power").ToArray();Need(ownership.Length==1,"Compiled item world ownership must have one retirement.");
                    float retire=ownership[0].time,expectedRetire=e.alreadyQueued?Math.Min(crossing,source.start):crossing;
                    Need(Math.Abs(retire-expectedRetire)<.0002f,"Compiled visual retirement must equal crossing or its earlier valid queued startup, without changing the raw contact.");
                    if(retire>.003f)Record(input.name,"BeforeOwnershipHandoff",view,phase,source,e,crossing,retire-.002f,true,false,false,representative);
                    Record(input.name,"AfterOwnershipHandoff",view,phase,source,e,crossing,retire+.002f,false,true,false,representative);
                    if(input.name=="Queued_4_Left")Record(input.name,"SameBeforeFailureTime",view,phase,source,e,crossing,.642714262f,false,true,true,true);
                    float launch=BoardPlayback.TrackTime(Playback(source),Math.Max(source.leadIn+.012f,SourceVisualLocal(source.step,e)));
                    Record(input.name,"ActualSourceStartup",view,phase,source,e,crossing,launch,false,true,true,representative);
                    if(source.holdFor>0){
                        float held=source.start+Math.Max(0,source.holdAt-source.leadIn)+source.holdFor*.5f;
                        Need(Math.Abs(BoardPlayback.TrackAge(Playback(source),held)-source.holdAt)<.0001f,"Held-source age failed to remain at its qualified anticipation frame.");
                        Record(input.name,"HeldPlayback",view,phase,source,e,crossing,held,false,true,e.alreadyQueued,representative||report.heldSources<2);
                        foreach(var raw in source.step.removed){var merged=phase.removed.Single(r=>r.piece.id==raw.piece.id&&r.cause==raw.cause);float expected=BoardPlayback.TrackTime(Playback(source),raw.time);Need(Math.Abs(merged.time-expected)<.0002f,"A payload removal escaped the source hold mapping.");if(raw.time>source.holdAt)Need(merged.time>held,"Held source retired a target before its delayed payload.");}
                        foreach(var raw in source.step.damage){var merged=phase.damage.Single(d=>d.id==raw.id&&d.activation==raw.activation&&d.beforeHP==raw.beforeHP&&d.afterHP==raw.afterHP);float expected=BoardPlayback.TrackTime(Playback(source),raw.time);Need(Math.Abs(merged.time-expected)<.0002f,"A payload damage/contact escaped the source hold mapping.");if(raw.time>source.holdAt)Need(merged.time>held,"Held source damaged a target before its delayed payload.");}
                        foreach(var raw in source.step.obstacleContacts.Where(c=>c.activation!=null&&c.activation.StartsWith("turtle_trigger/"))){var merged=phase.obstacleContacts.Single(c=>c.x==raw.x&&c.y==raw.y&&c.activation==raw.activation);Need(Math.Abs(merged.time-BoardPlayback.TrackTime(Playback(source),raw.time))<.0002f&&merged.time>held,"Body pulse escaped a held source's future contact clock.");}
                        report.heldSources++;
                    }
                    // The current pass must remain continuous even while its
                    // consumed item's source has begun a different animation.
                    for(int index=0;index<=24;index++){
                        float u=index/24f,time=roll.start+meta.rollStart+motion.seconds*u;var actor=Actor(view.Sample(phase,phase.before,time,0),e.actorId);
                        Need(Math.Abs(actor.x-Mathf.Lerp(e.fromX,e.toX,u))<.015f&&Math.Abs(actor.y-e.row)<.005f&&actor.key=="turtle_shell","Power startup interrupted/teleported the existing constant-speed shell pass.");
                    }
                    if(Math.Abs(e.itemX-e.toX)>0){float after=Math.Min(roll.start+meta.unrollStart-.001f,crossing+.04f);var actor=Actor(view.Sample(phase,phase.before,after,0),e.actorId);Need(e.direction*(actor.x-e.itemX)>0,"The Turtle failed to continue beyond the power cell.");if(representative)Render(view,phase,after,input.name+"_Item"+e.itemId+"_ContinuedShell");}
                    else {var actor=Actor(view.Sample(phase,phase.before,crossing+.04f,0),e.actorId);Need(Math.Abs(actor.x-e.itemX)<.005f&&Math.Abs(actor.y-e.itemY)<.005f,"Endpoint source deleted or moved its Turtle occupant.");}
                    report.items++;
                }
            }
            Need(board.Status==input.route.expectedStatus,"GPU component finished in an unexpected native state.");report.cases++;
        }
        public static void Run()
        {
            report=new Report();clocks=new ClockReport();Directory.CreateDirectory(Output);
            try{
                Need(JsonUtility.FromJson<Status>(File.ReadAllText(Path.Combine(Input,"Verification.json"))).status.StartsWith("PASS_"),"Final native item qualification must pass before GPU proof.");
                var fixtures=JsonUtility.FromJson<Bundle>(File.ReadAllText(Path.Combine(Input,"PowerItemScenarios.json")));Need(fixtures.version==1&&fixtures.level==51&&fixtures.cases.Length>0,"Current component bundle missing.");
                var assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");bank=new M46AtlasBank(assets,true);bank.ConfigureChapterTwoReference(true);bank.ConfigureTurtle51(true);
                root=new GameObject("Power-item traversal GPU components");var go=new GameObject("Camera");go.transform.SetParent(root.transform,false);camera=go.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=4.8f;camera.transform.position=new Vector3(4,4,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.cullingMask=1<<30;target=new RenderTexture(900,900,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;material=new Material(Shader.Find("Sprites/Default"));
                foreach(var fixture in fixtures.cases.Where(c=>filter==null||c.name==filter))Case(fixture);Need(report.cases>0,"Requested current item component is missing.");report.status=filter==null?"PASS_LEVEL51_POWER_ITEM_GPU":"PASS_LEVEL51_POWER_ITEM_GPU_SELECTED_CASE";Debug.Log(report.status+" checks="+report.checks+" items="+report.items+" frames="+report.gpuFrames);
            }catch(Exception error){report.status="FAIL_LEVEL51_POWER_ITEM_GPU";report.error=error.ToString();Debug.LogException(error);}
            finally{if(root)UnityEngine.Object.DestroyImmediate(root);if(material)UnityEngine.Object.DestroyImmediate(material);if(target){target.Release();UnityEngine.Object.DestroyImmediate(target);}bank?.Dispose();}
            File.WriteAllText(Path.Combine(Output,"Verification.json"),JsonUtility.ToJson(report,true));File.WriteAllText(Path.Combine(Output,"OneCellClocks.json"),JsonUtility.ToJson(clocks,true));if(Application.isBatchMode)EditorApplication.Exit(report.status.StartsWith("PASS_")?0:1);
        }
        public static void RunQueued(){filter="Queued_4_Left";Run();}
    }
}
#endif
