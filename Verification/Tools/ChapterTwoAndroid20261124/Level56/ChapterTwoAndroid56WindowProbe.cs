#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using HeartOfTheRain.App.Profile;
using UnityEngine;
namespace HeartOfTheRain.Verification {
    public sealed partial class ChapterTwoAndroid56Probe {
        public TextAsset checkedWindows;
        [Serializable] public sealed class StageWindow {
            public string fixture,family,clockConvention;public int seed,actionIndex,rootId,x,y,beforeHP,afterHP,beforeCoverHP,afterCoverHP,beforeColor,afterColor;
            public int[] damageIndices,floorIndices,sourceIndices,sourcePhaseIndices;public Cell[] beforeCoveredCells,afterCoveredCells;
            public int beforeCoveredCount,afterCoveredCount;public bool beforePreInputAllowed,requiredBefore,requiredAfter,beforeObservationIdle,afterObservationIdle;
            public int beforeObservationPhaseIndex,afterObservationPhaseIndex;public float beforeObservationPhasePrefix,beforeStart,beforeEnd,afterObservationPhasePrefix,afterClockAnchorPrefix,afterStart,afterEnd,queueEnd,transitionDoneGlobal;
        }
        [Serializable] public sealed class WindowPacket {
            public int version,level;public string definitionSHA256,sourceManifestSHA256,stageCoverageSHA256,coverageSHA256,componentScenariosSHA256;public string[] declaredCases;public StageWindow[] windows;
        }
        [Serializable] public sealed class WindowAudit {
            public string fixture,family,execution;public int seed,actionIndex,rootId,index,modelTurn,beforeFrame,afterFrame,beforeVertices,afterVertices;
            public float afterElapsed,beforeWindowStart,beforeWindowEnd,afterWindowStart,afterWindowEnd;
            public bool rawPassed,compiledPassed,beforeSeen,afterSeen,requiredBefore,requiredAfter;
            [NonSerialized] public StageWindow expected;
        }
        public sealed partial class Result {
            public string stageWindowsSHA256;public int uniqueNativeWindows,renderWindowsRequired,renderWindowsValidated,renderBeforeRequired,renderBeforeValidated,renderAfterRequired,renderAfterValidated,emeraldMeshSamples,bedMeshSamples,floorMeshSamples;
            public List<WindowAudit> stageWindows=new List<WindowAudit>();
        }
        WindowPacket windowPacket;readonly List<WindowAudit> actionWindowAudits=new List<WindowAudit>();int stagePhase=-1;bool finalStagePhaseSeen;float idleProofStarted;
        static readonly BindingFlags AnyField=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        static T Field<T>(object instance,string name)=>(T)instance.GetType().GetField(name,AnyField).GetValue(instance);
        static int[] CellKeys(IEnumerable<Cell> cells,int columns)=>cells.Select(c=>c.y*columns+c.x).Distinct().OrderBy(k=>k).ToArray();
        static bool SameCells56(IEnumerable<Cell> a,IEnumerable<Cell> b,int columns)=>CellKeys(a,columns).SequenceEqual(CellKeys(b,columns));
        List<DrawSprite> ActualDraws()=>Field<List<DrawSprite>>(Read<BoardPresentation>("presentation"),"drawBuffer");
        partial void InitializePhysicalContracts() {
            Need(checkedWindows,"Native-qualified56 StageRenderWindows required.");report.stageWindowsSHA256=ProfileJson.Hash(checkedWindows.text);windowPacket=JsonUtility.FromJson<WindowPacket>(checkedWindows.text);
            Need(windowPacket!=null&&windowPacket.version==1&&windowPacket.level==56&&windowPacket.definitionSHA256==report.definitionSHA256&&windowPacket.sourceManifestSHA256==stagePacket.sourceManifestSHA256&&windowPacket.stageCoverageSHA256==report.stageCoverageSHA256&&windowPacket.windows!=null&&windowPacket.declaredCases.OrderBy(n=>n).SequenceEqual(cases.cases.Select(c=>c.name).OrderBy(n=>n)),"Exact56 window/source/case epoch differs.");
            report.uniqueNativeWindows=windowPacket.windows.Length;InitializeMotionContracts();
        }
        partial void ResetPhysicalContracts(){report.stageWindows.Clear();report.renderWindowsRequired=report.renderWindowsValidated=report.renderBeforeRequired=report.renderBeforeValidated=report.renderAfterRequired=report.renderAfterValidated=report.emeraldMeshSamples=report.bedMeshSamples=report.floorMeshSamples=0;contractIdlePending=false;ResetMotionContracts();}
        partial void BeginPhysicalCase(Case c){BeginMotionCase(c);}
        partial void BeforePhysicalAction(CampaignReplay route,int action) {
            Need(!game.Busy,"Before-window proof must precede this action's actual input.");actionWindowAudits.Clear();stagePhase=-1;finalStagePhaseSeen=false;idleProofStarted=float.NaN;
            for(int index=0;index<windowPacket.windows.Length;index++){var w=windowPacket.windows[index];if(w.fixture!=contractFixture||w.seed!=contractSeed||w.actionIndex!=action)continue;
                Need(w.clockConvention=="whole_turn"&&w.beforePreInputAllowed&&w.beforeObservationPhaseIndex==0&&!w.beforeObservationIdle&&CloseClock(w.beforeObservationPhasePrefix,0)&&w.beforeStart<=0&&w.beforeEnd>0,"Actual same-action causal pre-input stage window required.");
                var audit=new WindowAudit{fixture=contractFixture,execution=contractExecution,seed=contractSeed,actionIndex=action,rootId=w.rootId,index=index,family=w.family,modelTurn=game.Model.Turn+1,requiredBefore=w.requiredBefore,requiredAfter=w.requiredAfter,expected=w,beforeWindowStart=w.beforeStart,beforeWindowEnd=w.beforeEnd,afterWindowStart=w.afterStart,afterWindowEnd=w.afterEnd};
                audit.beforeVertices=ActualWindow(w,false);audit.beforeSeen=true;audit.beforeFrame=Time.frameCount;report.stageWindows.Add(audit);actionWindowAudits.Add(audit);if(w.requiredBefore)report.renderBeforeRequired++;if(w.requiredAfter)report.renderAfterRequired++;if(w.requiredBefore||w.requiredAfter)report.renderWindowsRequired++;
            }
            Need(actionWindowAudits.Count(a=>a.family=="floor")==1,"Every accepted56 action needs one exact complete floor-region window, including no-change actions.");BeforeMotionAction(route,action);
        }
        public static void ValidateWindowRaw56(LevelData level,TurnResult turn,StageBundle facts,StageWindow w,Action<bool,string> check) {
            var initial=turn.steps.First().before;var final=turn.steps.Last().after;
            var sourceIds=Enumerable.Range(0,facts.sources.Length).Where(i=>{var s=facts.sources[i];return s.fixture==w.fixture&&s.seed==w.seed&&s.actionIndex==w.actionIndex;}).ToArray();
            check(w.damageIndices!=null&&w.floorIndices!=null&&w.sourceIndices!=null&&w.sourcePhaseIndices!=null,"Explicit56 window contributor arrays required.");
            if(w.family=="floor") {
                var expected=Enumerable.Range(0,facts.floorFacts.Length).Where(i=>sourceIds.Contains(facts.floorFacts[i].sourceIndex)).ToArray();check(w.rootId==0&&w.damageIndices.Length==0&&w.floorIndices.SequenceEqual(expected),"Floor aggregate cannot omit/reorder/borrow a declared contributor.");
                check(w.beforeCoveredCells!=null&&w.afterCoveredCells!=null&&w.beforeCoveredCount==w.beforeCoveredCells.Length&&w.afterCoveredCount==w.afterCoveredCells.Length&&SameCells56(initial.coveredFloorCells??Array.Empty<Cell>(),w.beforeCoveredCells,level.columns)&&SameCells56(final.coveredFloorCells??Array.Empty<Cell>(),w.afterCoveredCells,level.columns),"Floor physical window requires exact complete initial/final cell sets.");
                check(SameCells56(w.beforeCoveredCells.Concat(expected.Select(i=>new Cell(facts.floorFacts[i].x,facts.floorFacts[i].y))),w.afterCoveredCells,level.columns),"Final floor set must derive from initial cells plus all exact dated contributors.");
            } else {
                check(w.family=="emerald"||w.family=="violet","Unsupported56 render-window family.");var expected=Enumerable.Range(0,facts.damageFacts.Length).Where(i=>sourceIds.Contains(facts.damageFacts[i].sourceIndex)&&facts.damageFacts[i].rootId==w.rootId).ToArray();check(expected.Length>0&&w.damageIndices.SequenceEqual(expected)&&w.floorIndices.Length==0,"Root window cannot omit/reorder/borrow an ordered damage contributor.");
                var before=initial.pieces.SingleOrDefault(p=>p.id==w.rootId&&p.IsAnchor);var after=final.pieces.SingleOrDefault(p=>p.id==w.rootId&&p.IsAnchor);
                check(before!=null&&before.family==w.family&&before.x==w.x&&before.y==w.y&&before.hp==w.beforeHP&&before.coverHP==w.beforeCoverHP&&before.color==w.beforeColor,"Window BEFORE must be its own initial root state.");
                check(w.afterHP==0?after==null:after!=null&&after.family==w.family&&after.x==w.x&&after.y==w.y&&after.hp==w.afterHP&&after.coverHP==w.afterCoverHP&&after.color==w.afterColor,"Window AFTER must be its own final root state.");
                int hp=w.beforeHP,cover=w.beforeCoverHP;foreach(int i in expected){var d=facts.damageFacts[i];check(d.family==w.family&&d.beforeHP==hp&&d.beforeCoverHP==cover,"Cross-source aggregate stage chain differs.");hp=d.afterHP;cover=d.afterCoverHP;}check(hp==w.afterHP&&cover==w.afterCoverHP,"Aggregate final stage differs from its last ordered fact.");
            }
            var contributors=w.damageIndices.Select(i=>facts.damageFacts[i].sourceIndex).Concat(w.floorIndices.Select(i=>facts.floorFacts[i].sourceIndex)).Distinct().ToArray();check(w.sourceIndices.SequenceEqual(contributors)&&w.sourcePhaseIndices.SequenceEqual(contributors.Select(i=>facts.sources[i].phaseIndex).Distinct().OrderBy(i=>i)),"Window exact contributing source/phase identities differ.");
        }
        public static void ValidateWindowCompiled56(IList<BoardStep> queue,StageWindow w,Action<bool,string> check) {
            float total=queue.Sum(p=>p.duration),anchor=queue.Take(queue.Count-1).Sum(p=>p.duration);
            check(w.clockConvention=="whole_turn"&&w.requiredBefore&&w.requiredAfter&&w.beforePreInputAllowed&&w.beforeObservationPhaseIndex==0&&!w.beforeObservationIdle&&CloseClock(w.beforeObservationPhasePrefix,0)&&w.beforeStart<=0&&w.beforeEnd>0&&w.beforeEnd<queue[0].duration,"Positive native same-action BEFORE owner required.");
            check(w.afterObservationPhaseIndex==-1&&w.afterObservationIdle&&CloseClock(w.afterObservationPhasePrefix,total)&&CloseClock(w.queueEnd,total)&&CloseClock(w.afterClockAnchorPrefix,anchor)&&w.afterStart>=total&&w.afterStart>=w.transitionDoneGlobal&&w.afterEnd>w.afterStart,"AFTER must use exact same-action idle queue end/final-phase anchor after transitions.");
        }
        partial void AcceptedPhysical(TurnResult turn){foreach(var audit in actionWindowAudits){Need(audit.modelTurn==game.Model.Turn,"Window cannot borrow another model turn.");ValidateWindowRaw56(game.Model.Level,turn,stagePacket,audit.expected,Need);audit.rawPassed=true;}contractIdlePending=actionWindowAudits.Any(a=>a.requiredAfter&&!a.afterSeen);AcceptedMotion(turn);}
        partial void StepStartedPhysical(BoardStep step) {
            var queue=Read<List<BoardStep>>("queue");int phase=Read<int>("queueIndex")-1;Need(ReferenceEquals(queue,contractQueue)&&phase>=0&&phase<queue.Count&&ReferenceEquals(queue[phase],step),"Stage observation phase must be the actual owning prepared queue/current event.");stagePhase=phase;if(phase==contractPhases.Length-1&&ReferenceEquals(step,contractPhases.Last()))finalStagePhaseSeen=true;
            foreach(var audit in actionWindowAudits.Where(a=>!a.compiledPassed)){ValidateWindowCompiled56(queue,audit.expected,Need);audit.compiledPassed=true;}StepStartedMotion(step);
        }
        partial void ObservePhysical() {
            ObserveMotion();if(!automating||currentRawTurn==null||game.Busy)return;
            foreach(var audit in actionWindowAudits.Where(a=>a.requiredAfter&&!a.afterSeen)) {
                Need(preparedValidated&&audit.rawPassed&&audit.compiledPassed&&audit.beforeSeen&&finalStagePhaseSeen&&stagePhase==contractPhases.Length-1&&ReferenceEquals(contractQueue,Read<List<BoardStep>>("queue"))&&contractQueue.Count==0&&Read<int>("queueIndex")==0&&Read<BoardStep>("current")==null&&game.Model.Turn==audit.modelTurn&&game.CurrentSeed==(uint)audit.seed,"Required idle proof cannot borrow another case/action/queue or unobserved final phase.");
                if(float.IsNaN(idleProofStarted))idleProofStarted=Time.realtimeSinceStartup;Need(Time.realtimeSinceStartup-idleProofStarted<10,"Same-action native stage idle window timed out.");var w=audit.expected;float elapsed=game.VerificationPlaybackAge+w.afterClockAnchorPrefix;
                Need(elapsed<w.afterEnd,"Exact native same-action AFTER window expired before actual mesh observation.");if(elapsed<w.afterStart)continue;
                audit.afterVertices=ActualWindow(w,true);audit.afterSeen=true;audit.afterFrame=Time.frameCount;audit.afterElapsed=elapsed;
            }
            contractIdlePending=actionWindowAudits.Any(a=>a.requiredAfter&&!a.afterSeen)||MotionIdlePending();
        }
        partial void CheckPhysicalAction(){foreach(var a in actionWindowAudits){Need(a.rawPassed&&a.compiledPassed&&(!a.requiredBefore||a.beforeSeen)&&(!a.requiredAfter||a.afterSeen),"This specific stage window lacks raw/clock/actual mesh proof.");if(a.requiredBefore)report.renderBeforeValidated++;if(a.requiredAfter)report.renderAfterValidated++;if(a.requiredBefore||a.requiredAfter)report.renderWindowsValidated++;}CheckMotionAction();}
        partial void CheckPhysicalCompletion(){Need(report.renderWindowsRequired==report.uniqueNativeWindows&&report.stageWindows.Count==report.uniqueNativeWindows&&report.renderWindowsValidated==report.renderWindowsRequired&&report.renderBeforeValidated==report.renderBeforeRequired&&report.renderAfterValidated==report.renderAfterRequired,"Each native aggregate window must have exactly one actual before/after execution.");CheckMotionCompletion();}
        int ActualWindow(StageWindow w,bool after) {
            if(w.family=="floor")return ActualFloor(w,after);
            int hp=after?w.afterHP:w.beforeHP,cover=after?w.afterCoverHP:w.beforeCoverHP;var draws=ActualDraws().Where(d=>d.bank=="body"&&d.pieceId==w.rootId&&d.alpha>.001f).ToArray();
            if(w.family=="violet")return ActualBed(w,hp,draws);
            var visual=Read<EmeraldColumnVisual417>("emeraldVisual");Need(visual!=null,"Actual ID-bound emerald renderer missing.");var slots=Field<IDictionary>(visual,"slots");int total=0;
            foreach(string key in new[]{"emeraldRod417","emeraldBase417","emeraldSleeve419"}) {
                string name="ID"+w.rootId+"/"+key;Need(slots.Contains(name),"Actual pillar slot ID is missing.");var slot=slots[name];var node=Field<GameObject>(slot,"node");var mesh=Field<Mesh>(slot,"mesh");bool expected=hp>0&&(key!="emeraldSleeve419"||cover>0);var body=draws.Where(d=>d.key==key).ToArray();
                Need(node.activeSelf==expected&&body.Length==(expected?1:0),"Actual pillar world slot/draw disagrees with stage/retirement.");if(!expected)continue;var d=body.Single();var renderer=node.GetComponent<MeshRenderer>();Need(renderer&&renderer.enabled&&node.GetComponent<MeshFilter>().sharedMesh==mesh&&mesh&&mesh.vertexCount>0,"Actual pillar GPU mesh/renderer binding missing.");
                string shader=key=="emeraldSleeve419"?"HOTR_Sleeve419/Casing":"HOTR_Emerald417/Crystal",texture=key=="emeraldSleeve419"?"HOTR_Sleeve419/Sleeve":key=="emeraldRod417"?"HOTR_Emerald417/Rod":"HOTR_Emerald417/Atlas";
                Need(renderer.sharedMaterial&&renderer.sharedMaterial.shader&&renderer.sharedMaterial.shader.isSupported&&renderer.sharedMaterial.shader==Resources.Load<Shader>(shader)&&renderer.sharedMaterial.mainTexture==Resources.Load<Texture2D>(texture)&&renderer.sortingOrder==(key=="emeraldRod417"?10:key=="emeraldSleeve419"?12:13),"Approved pillar shader/texture/order differs.");
                var vertices=mesh.vertices;var min=vertices.Aggregate(new Vector3(float.PositiveInfinity,float.PositiveInfinity),Vector3.Min);var max=vertices.Aggregate(new Vector3(float.NegativeInfinity,float.NegativeInfinity),Vector3.Max);var center=(min+max)*.5f;float x=d.x-(game.Model.Level.columns-1)*.5f,y=d.y-(game.Model.Level.rows-1)*.5f;
                Need(Math.Abs(center.x-x)<.001f&&Math.Abs(center.y-y)<.001f&&Math.Abs(max.x-min.x-d.sx)<.001f&&Math.Abs(max.y-min.y-d.sy)<.001f&&Math.Abs(d.angle)<.001f&&Math.Abs(d.alpha-1)<.001f,"Actual pillar mesh geometry differs from its ID-owned stable body.");
                if(key=="emeraldRod417"){float length=hp-.37f;Need(CloseClock(d.x,w.x)&&CloseClock(d.y,w.y-.15f+length*.5f)&&CloseClock(d.sx,.82f)&&CloseClock(d.sy,length)&&mesh.vertexCount==4,"Stable actual rod does not have its precise final length/anchor.");var uv=mesh.uv;Need(Math.Abs(uv[0].x-523f/1145)<.0002f&&Math.Abs(uv[2].y-1334f/1374)<.0002f&&Math.Abs(uv[0].y-(1334f/1374-length/.82f*99/1374))<.0002f,"Rod UVs stretched or lost their full-height approved pattern.");}
                if(key=="emeraldBase417")Need(CloseClock(d.x,w.x)&&CloseClock(d.y,w.y-.19f)&&mesh.vertexCount==4,"Actual fixed grinding base shifted.");
                if(key=="emeraldSleeve419"){Need(d.atlas==cover&&mesh.vertexCount==(cover>=2?4:23*8),"Actual closed/cracked casing phase/geometry differs.");float initialHeight=game.Model.Level.obstacles.Single(o=>o.family=="emerald"&&o.x==w.x&&o.y==w.y).hp;Need(Math.Abs(renderer.sharedMaterial.GetFloat("_Length")-(initialHeight-.35f))<.0002f,"ID casing material lost its original authored length.");}
                Need(mesh.colors.All(c=>c.a>.999f),"Stable pillar mesh alpha is not opaque.");total+=mesh.vertexCount;report.emeraldMeshSamples++;
            }return total;
        }
        int ActualBed(StageWindow w,int hp,DrawSprite[] draws) {
            var bed=Read<ConnectedGrassBed413>("grassBed");Need(bed!=null,"Actual joined flower/grass renderer missing.");var mesh=bed.Mesh;var node=Field<GameObject>(bed,"node");var renderer=node.GetComponent<MeshRenderer>();var materials=renderer.sharedMaterials;
            Need(renderer&&renderer.enabled&&renderer.sortingOrder==10&&node.GetComponent<MeshFilter>().sharedMesh==mesh&&mesh.subMeshCount==2&&materials.Length==2&&materials.All(m=>m&&m.shader&&m.shader.isSupported&&m.shader==Resources.Load<Shader>("HOTR_Grass413/ConnectedGrass413"))&&materials[0].mainTexture==Resources.Load<Texture2D>("HOTR_Grass413/Bed")&&materials[1].mainTexture==Resources.Load<Texture2D>("HOTR_Flowers447/Flowers"),"Actual joined bed submeshes/shader/textures/order differ.");
            var vertices=mesh.vertices;var quads=new List<int>();for(int i=0;i<vertices.Length;i+=4){var center=(vertices[i]+vertices[i+1]+vertices[i+2]+vertices[i+3])*.25f;if(Math.Abs(center.x-(w.x-(game.Model.Level.columns-1)*.5f))<.001f&&Math.Abs(center.y-(w.y-(game.Model.Level.rows-1)*.5f))<.001f)quads.Add(i);}
            var owned=draws.Where(d=>d.key=="flowerBed447"||d.key=="violet_1").ToArray();Need(quads.Count==(hp>0?1:0)&&owned.Length==(hp>0?1:0),"Actual bed cell cannot substitute another root or survive retirement.");
            if(hp>0){var d=owned.Single();Need(d.key==(hp==2?"flowerBed447":"violet_1")&&CloseClock(d.x,w.x)&&CloseClock(d.y,w.y)&&Math.Abs(d.alpha-1)<.001f,"Actual stable flower/grass owned body differs.");int first=quads.Single(),sub=hp==2?1:0;var expected=new[]{first,first+1,first+2,first,first+2,first+3};Need(mesh.GetTriangles(sub).Where(i=>i>=first&&i<first+4).SequenceEqual(expected)&&!mesh.GetTriangles(1-sub).Any(i=>i>=first&&i<first+4)&&mesh.colors.Skip(first).Take(4).All(c=>c.a>.999f),"Actual target bed quad belongs to the wrong texture submesh or is translucent.");}
            report.bedMeshSamples++;return hp>0?4:0;
        }
        int ActualFloor(StageWindow w,bool after) {
            var expected=after?w.afterCoveredCells:w.beforeCoveredCells;var floor=Read<ConnectedFloorSurface407>("connectedFloor");Need(floor!=null,"Actual joined blue Rainwater407 renderer missing.");var mesh=floor.Mesh;var node=Field<GameObject>(floor,"node");var renderer=node.GetComponent<MeshRenderer>();var material=renderer.sharedMaterial;var covered=Field<HashSet<int>>(floor,"covered");
            Need(renderer&&renderer.enabled&&renderer.sortingOrder==2&&node.GetComponent<MeshFilter>().sharedMesh==mesh&&material&&material.shader&&material.shader.isSupported&&material.shader==Resources.Load<Shader>("HOTR_Floor407/ConnectedFloor407")&&covered.OrderBy(k=>k).SequenceEqual(CellKeys(expected,game.Model.Level.columns))&&floor.ActiveCellCount==expected.Length&&mesh.vertexCount==expected.Length*4,"Actual complete floor cell set/GPU mesh/shader/order differs.");
            var top=material.GetColor("_FaceTop");var bottom=material.GetColor("_FaceBottom");Need(Math.Abs(top.r-28/255f)<.002f&&Math.Abs(top.g-146/255f)<.002f&&Math.Abs(top.b-235/255f)<.002f&&Math.Abs(bottom.r-33/255f)<.002f&&Math.Abs(bottom.g-155/255f)<.002f&&Math.Abs(bottom.b-243/255f)<.002f,"Approved blue Rainwater floor palette changed.");
            var vertices=mesh.vertices;var cells=new List<int>();for(int i=0;i<vertices.Length;i+=4){var center=(vertices[i]+vertices[i+1]+vertices[i+2]+vertices[i+3])*.25f;float x=center.x+(game.Model.Level.columns-1)*.5f,y=center.y+(game.Model.Level.rows-1)*.5f;Need(Math.Abs(x-Mathf.Round(x))<.001f&&Math.Abs(y-Mathf.Round(y))<.001f,"Actual floor cell quad escaped its integer board cell.");cells.Add(Mathf.RoundToInt(y)*game.Model.Level.columns+Mathf.RoundToInt(x));}
            Need(cells.Distinct().Count()==cells.Count&&cells.OrderBy(k=>k).SequenceEqual(CellKeys(expected,game.Model.Level.columns))&&mesh.triangles.Length==expected.Length*6,"Actual floor vertices omit, duplicate or add covered cells.");
            // Floor alpha stores reveal glow, not opacity. A settled zero alpha is correct.
            if(after)Need(floor.RevealingCellCount==0&&mesh.colors.All(c=>Math.Abs(c.a)<.001f),"Final floor highlight did not settle within its native qualified window.");report.floorMeshSamples++;return mesh.vertexCount;
        }
        partial void InitializeMotionContracts();partial void ResetMotionContracts();partial void BeginMotionCase(Case c);partial void BeforeMotionAction(CampaignReplay route,int action);partial void AcceptedMotion(TurnResult turn);partial void StepStartedMotion(BoardStep step);partial void ObserveMotion();partial void CheckMotionAction();partial void CheckMotionCompletion();
        bool MotionIdlePending()=>false; // Explicitly disabled preparation until bounded native motion/birth fields are supplied.
    }
}
#endif
