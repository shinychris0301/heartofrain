#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
using ItemCase=HeartOfTheRain.Verification.ChapterTwoTurtlePowerItems51Verification.ItemCase;
using Expected=HeartOfTheRain.Verification.ChapterTwoTurtlePowerItems51Verification.Expectation;

namespace HeartOfTheRain.Verification
{
    // Staged outside Assets. Real native model, compiler, sampler and isolated
    // GPU rendering. This does not replace GameplayScreen or Android evidence.
    public static class ChapterTwoTurtleItemContactWindow51Verification
    {
        [Serializable] sealed class Bundle { public int version,level; public ItemCase[] cases; }
        [Serializable] sealed class Witness {
            public string fixture,sourceId,rollSourceId,mode,key,png;
            public int itemId,direction;public bool alreadyQueued;
            public float requested,fromAge,toAge,rawRollAge,contact,sourceAge,x,y,angle,holdAt,holdFor;
            public int actorPixels,sourcePixels;
        }
        [Serializable] sealed class Report {
            public string status="RUNNING",error="",unity,inputSHA256,productionSHA256;
            public string scope="Level51 only. Frozen labelled item-component inputs, real native model/compiler, recorded post-quarter-turn stall, actual sampler/bank and isolated GPU frames. No GameplayScreen, Android, natural-route, audio-device or owner-approval claim.";
            public int checks,cases,contacts,normalControls,pngs,gpuReadbacks,finiteFrames;
            public List<Witness> witnesses=new List<Witness>();
        }
        sealed class Track { public BoardStep step;public float start,leadIn,holdAt,holdFor; }
        sealed class Binding { public Expected expected;public BoardStep phase;public Track roll,source;public float prefix; }
        static readonly string[] Selected={"OneCell_Item_Left","OneCell_Item_Right","Item_4_Row4_Left_Endpoint","Item_4_Row4_Right_Endpoint","Item_4_Row4_Left","Item_4_Row4_Right","Queued_4_Left","Queued_4_Right","Multiple_4_5_21_Left"};
        static Report report;static M46AtlasBank bank;static GameObject root;static Camera camera;
        static RenderTexture target;static Material material;
        static readonly List<GameObject> objects=new List<GameObject>();
        static string Project=>Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
        static string Input=>Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/ItemContacts/PowerItemScenarios.json");
        static string Output=>Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_TURTLE51_CONTACT_WINDOW_OUTPUT")??Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/ContactWindow"));
        static void Need(bool value,string message){report.checks++;if(!value)throw new InvalidOperationException(message);}
        static string Hash(string value){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-","").ToLowerInvariant();}
        static string FileHash(string path){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant();}
        static IEnumerable<Track> Tracks(BoardStep step,float start=0,float leadIn=0,float holdAt=0,float holdFor=0){
            yield return new Track{step=step,start=start,leadIn=leadIn,holdAt=holdAt,holdFor=holdFor};
            foreach(var child in step.playbackTracks??new List<PlaybackTrack>())
                foreach(var nested in Tracks(child.step,start+BoardPlayback.ClockTime(child.start,leadIn,holdAt,holdFor),child.leadIn,child.holdAt,child.holdFor))yield return nested;
        }
        static PlaybackTrack Clock(Track track)=>new PlaybackTrack{step=track.step,start=track.start,leadIn=track.leadIn,holdAt=track.holdAt,holdFor=track.holdFor};
        static string Signature(IEnumerable<BoardStep> steps){
            var result=new StringBuilder();foreach(var phase in steps)foreach(var track in Tracks(phase)){
                result.Append(JsonUtility.ToJson(track.step));
                foreach(float value in new[]{track.start,track.leadIn,track.holdAt,track.holdFor})result.Append(value.ToString("R",System.Globalization.CultureInfo.InvariantCulture));
            }return Hash(result.ToString());
        }
        static BoardPresentation View(BoardStep phase){var view=new BoardPresentation{columns=9,rows=9,left=-.5f,right=8.5f,bottom=-.5f,ReferenceChapterTwo=true,TurtleRoll51=true};view.Add(phase,0);return view;}
        static DrawSprite Actor(List<DrawSprite> draws,int id){var found=draws.Where(d=>d.bank=="body"&&d.pieceId==id&&d.key!=null&&d.key.StartsWith("turtle_")&&d.alpha>.1f).ToArray();Need(found.Length==1,"Exact actor lost or duplicated its body.");return found.Single();}
        static List<DrawSprite> Sources(List<DrawSprite> draws,Expected e)=>draws.Where(d=>d.bank=="originalPower"&&d.pieceId==0&&d.atlas==BoardPresentation.PowerAtlas(e.itemKind)&&Math.Abs(d.x-e.itemX)<.15f&&Math.Abs(d.y-e.itemY)<.30f&&d.alpha>.1f).ToList();
        static BoardStep WithoutContacts(BoardStep source){
            var copy=new BoardStep{kind=source.kind,duration=source.duration,powerActivationId=source.powerActivationId,turtleRoll=source.turtleRoll,motion=source.motion};
            if(source.playbackTracks!=null)copy.playbackTracks=source.playbackTracks.Select(t=>new PlaybackTrack{step=WithoutContacts(t.step),start=t.start,leadIn=t.leadIn,holdAt=t.holdAt,holdFor=t.holdFor}).ToList();
            return copy;
        }
        static Binding Bind(List<BoardStep> queue,Expected e){
            Binding result=null;float prefix=0;int owners=0;
            foreach(var phase in queue){var tracks=Tracks(phase).ToArray();var rolls=tracks.Where(t=>t.step.kind=="cartTravel"&&t.step.turtleRoll?.actorId==e.actorId&&t.step.turtleRoll.sourceId==e.rollSourceId&&t.step.turtleRoll.fromX==e.fromX&&t.step.turtleRoll.toX==e.toX).ToArray();
                if(rolls.Length>0){Need(rolls.Length==1,"An item needs one original roll track.");var sources=tracks.Where(t=>t.step.kind=="power"&&t.step.powerActivationId==e.triggerSourceId&&t.step.powerSourceSnapshot?.id==e.itemId).ToArray();Need(sources.Length==1,"The detached item source must share its compiled roll owner.");result=new Binding{expected=e,phase=phase,roll=rolls[0],source=sources[0],prefix=prefix};owners++;}prefix+=phase.duration;
            }
            Need(owners==1&&result!=null,"Expected contact has no unique compiled owner.");
            Need(e.clockConvention=="whole_turn","Fixture clocks must use the whole-turn convention.");
            if(e.alreadyQueued||e.sourceLeadIn>0){
                Need(Math.Abs(result.prefix+result.roll.start-e.rollTrackStart)<.0002f&&Math.Abs(result.prefix+result.source.start-e.powerTrackStart)<.0002f,"Qualified whole-turn source/roll clocks changed.");
                Need(Math.Abs(result.source.leadIn-e.sourceLeadIn)<.0002f&&Math.Abs(result.source.holdAt-e.sourceHoldAt)<.0002f&&Math.Abs(result.source.holdFor-e.sourceHoldFor)<.0002f,"Qualified source clocks changed.");
            }
            float crossing=result.roll.start+e.contactLocalTime;
            Need(e.alreadyQueued?result.source.leadIn==0&&result.source.start<=crossing+.0002f:result.source.leadIn>0&&Math.Abs(result.source.start-crossing)<.0002f,"A newly struck power must enter its launch sequence at the crossing. An already queued power retains its earlier full windup.");
            return result;
        }
        static Color32[] ReadPixels(){
            camera.Render();report.gpuReadbacks++;var previous=RenderTexture.active;var pixels=new Texture2D(900,900,TextureFormat.RGBA32,false);
            try{RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,900,900),0,0);pixels.Apply();return pixels.GetPixels32();}
            finally{RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(pixels);}
        }
        static int Difference(Color32[] a,Color32[] b){int count=0;for(int i=0;i<a.Length;i++)if(Math.Abs(a[i].r-b[i].r)+Math.Abs(a[i].g-b[i].g)+Math.Abs(a[i].b-b[i].b)+Math.Abs(a[i].a-b[i].a)>6)count++;return count;}
        static void Photograph(List<DrawSprite> draws,DrawSprite actor,List<DrawSprite> sources,Witness witness){
            foreach(var item in objects)UnityEngine.Object.DestroyImmediate(item);objects.Clear();
            SpriteRenderer actorRenderer=null;var sourceRenderers=new List<SpriteRenderer>();
            foreach(var draw in draws){if(draw.alpha<=0)continue;var sprite=bank.Get(draw);if(!sprite)continue;
                var go=new GameObject(draw.key??draw.bank);objects.Add(go);go.layer=30;go.transform.SetParent(root.transform,false);go.transform.position=new Vector3(draw.x,draw.y,0);go.transform.localScale=new Vector3(draw.sx,draw.sy,1);go.transform.rotation=Quaternion.Euler(0,0,draw.angle);
                var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sharedMaterial=material;sr.color=new Color(draw.red,draw.green,draw.blue,draw.alpha);sr.sortingOrder=draw.order;
                if(ReferenceEquals(draw,actor))actorRenderer=sr;if(sources.Contains(draw))sourceRenderers.Add(sr);
            }
            Need(actorRenderer&&actorRenderer.sprite&&actorRenderer.sprite.texture==bank.Get(actor).texture&&sourceRenderers.Count>0,"The actual GPU scene lacks the sampled shell/source bindings.");
            var full=ReadPixels();Need(full.Count(p=>p.a>32)>500,"Actual contact GPU scene is empty.");
            var image=new Texture2D(900,900,TextureFormat.RGBA32,false);try{image.SetPixels32(full);image.Apply();File.WriteAllBytes(Path.Combine(Output,witness.png),image.EncodeToPNG());report.pngs++;}finally{UnityEngine.Object.DestroyImmediate(image);}
            actorRenderer.enabled=false;witness.actorPixels=Difference(full,ReadPixels());actorRenderer.enabled=true;
            foreach(var sr in sourceRenderers)sr.enabled=false;witness.sourcePixels=Difference(full,ReadPixels());foreach(var sr in sourceRenderers)sr.enabled=true;
            Need(witness.actorPixels>=4,"Source art completely occluded the actual shell at its protected contact frame.");
            Need(witness.sourcePixels>=4,"Detached source artwork contributed no visible pixels at the protected contact frame.");
        }
        static bool ContactVisible(Binding binding,BoardPresentation view,float age,out List<DrawSprite> draws,out DrawSprite actor,out List<DrawSprite> sources){
            var e=binding.expected;draws=view.Sample(binding.phase,binding.phase.before,age,0);actor=Actor(draws,e.actorId);sources=Sources(draws,e);
            float crossing=binding.roll.start+e.contactLocalTime;
            bool continued=e.toX==e.itemX?Math.Abs(actor.x-e.itemX)<.04f:e.direction*(actor.x-e.itemX)>.04f;
            return age>=crossing&&age<crossing+.0401f&&actor.key=="turtle_shell"&&Math.Abs(actor.x-e.itemX)<.35f&&Math.Abs(actor.y-e.row)<.005f&&continued&&sources.Count>0;
        }
        static void Record(string name,string mode,Binding binding,BoardPresentation view,float age,float fromAge,float requested){
            bool visible=ContactVisible(binding,view,age,out var draws,out var actor,out var sources);var e=binding.expected;
            Need(visible,"Protected item crossing must show its exact shell endpoint/continuation and original detached startup before emergence: "+name+"/"+e.itemId);
            var row=new Witness{fixture=name,mode=mode,itemId=e.itemId,direction=e.direction,alreadyQueued=e.alreadyQueued,sourceId=e.triggerSourceId,rollSourceId=e.rollSourceId,requested=requested,fromAge=fromAge,toAge=age,rawRollAge=age-binding.roll.start,contact=binding.roll.start+e.contactLocalTime,sourceAge=BoardPlayback.TrackAge(Clock(binding.source),age),holdAt=binding.source.holdAt,holdFor=binding.source.holdFor,key=actor.key,x=actor.x,y=actor.y,angle=actor.angle,png=name+"_Item"+e.itemId+"_"+mode+".png"};report.witnesses.Add(row);
            Need(age<binding.roll.start+binding.roll.step.turtleRoll.unrollStart+.28f*.18f,"Contact sample came after the closed-shell emergence window.");Photograph(draws,actor,sources,row);
        }
        static void RecordedStall(string name,Binding binding){
            var view=View(binding.phase);var e=binding.expected;var roll=binding.roll.step.turtleRoll;var motion=binding.roll.step.motion.Single(m=>m.id==e.actorId);
            Need(Math.Abs(roll.toX-roll.fromX)==1&&Math.Abs(e.contactLocalTime-.30f)<.0001f,"Recorded failure must retain the actual one-cell endpoint case.");
            float quarter=binding.roll.start+roll.rollStart+motion.seconds*.25f;var quarterPose=Actor(view.Sample(binding.phase,binding.phase.before,quarter,0),e.actorId);
            Need(quarterPose.key=="turtle_shell"&&Math.Abs(Mathf.DeltaAngle(0,quarterPose.angle))>8,"The quarter rotation must already have had a visible sampler frame.");
            float age=binding.roll.start+.191903844f;var before=Actor(view.Sample(binding.phase,binding.phase.before,age,0),e.actorId);
            Need(before.key=="turtle_shell"&&Math.Abs(Mathf.DeltaAngle(0,before.angle))>8&&Math.Abs(before.x-e.itemX)>.35f,"The recorded pre-stall sample must precede item contact after rotation.");
            var control=WithoutContacts(binding.phase);
            foreach(float request in new[]{.3333333f,.4f}){
                float oldAdvance=BoardPlayback.VisibleAdvance(control,request,age);float oldAge=age+oldAdvance;
                Need(oldAge>binding.roll.start+e.contactLocalTime+.04f,"Contact-empty control must reproduce the missing crossing window.");
                Need(Actor(view.Sample(binding.phase,binding.phase.before,oldAge,0),e.actorId).key!="turtle_shell","Recorded control unexpectedly retained the closed endpoint shell.");
                float advance=BoardPlayback.VisibleAdvance(binding.phase,request,age);
                Need(advance>0&&advance<oldAdvance-.01f&&advance<=request,"The real item guard failed to preserve the skipped contact window.");
                Record(name,request<.35f?"Recorded333ms":"Forced400ms",binding,view,age+advance,age,request);
            }
        }
        static void NormalControls(BoardStep phase){
            var control=WithoutContacts(phase);
            foreach(float dt in new[]{1f/60,1f/30})for(float age=0;age<phase.duration;age+=dt){
                float current=BoardPlayback.VisibleAdvance(phase,dt,age),old=BoardPlayback.VisibleAdvance(control,dt,age);
                Need(Math.Abs(current-old)<.00001f,"A16/33ms frame changed solely because item metadata was present.");report.normalControls++;
            }
        }
        static void FiniteContacts(string name,BoardStep phase,List<Binding> bindings){
            var view=View(phase);var seen=new HashSet<int>();float age=0,debt=0;int frames=0;
            while(age<phase.duration&&frames++<12000){
                foreach(var binding in bindings)if(!seen.Contains(binding.expected.itemId)&&ContactVisible(binding,view,age,out var draws,out var actor,out var sources)){
                    seen.Add(binding.expected.itemId);Record(name,"Continuous400ms",binding,view,age,age,0);report.contacts++;
                }
                float paid=Math.Min(debt,.2f);debt-=paid;float requested=.4f+paid;
                float advance=BoardPlayback.VisibleAdvance(phase,requested,age);Need(advance>0&&advance<=requested+.0001f,"Contact protection stalled or advanced beyond requested time.");
                debt=Math.Min(.5f,debt+requested-advance);age=Math.Min(phase.duration,age+advance);
            }
            report.finiteFrames+=frames;Need(frames<12000&&seen.Count==bindings.Count,"Every exact item contact must remain visible under repeated400ms stalls, without looping.");
        }
        static void Case(ItemCase fixture){
            var level=JsonUtility.FromJson<LevelData>(fixture.definitionJson);Need(fixture.component&&level.globalLevel==51&&level.turtleRollVersion==1&&fixture.route.actions.Length==1,"Only the frozen labelled Level51 one-command components belong here.");
            var board=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(fixture.initialCheckpointJson));Need(CampaignReplayRules.Apply(board,fixture.route.actions[0],out var turn,out string error),error);
            string state=JsonUtility.ToJson(board.Checkpoint()),raw=Signature(turn.steps);var queue=BoardPlayback.Build(turn.steps,level);string compiled=Signature(queue);
            var bindings=fixture.itemExpectations.Select(e=>Bind(queue,e)).ToList();Need(bindings.Count>0,"No actual item expectation exists.");
            foreach(var group in bindings.GroupBy(b=>b.phase)){
                NormalControls(group.Key);FiniteContacts(fixture.name,group.Key,group.ToList());
            }
            if(fixture.caseType=="one_cell")RecordedStall(fixture.name,bindings.Single());
            Need(Signature(turn.steps)==raw&&Signature(queue)==compiled&&JsonUtility.ToJson(board.Checkpoint())==state,"Frame protection/sampling changed raw metadata, model identities/RNG or compiled source/hold clocks.");
            Need(board.Status==fixture.route.expectedStatus,"The unchanged model command finished in an unexpected status.");report.cases++;
        }
        public static void Run(){
            report=new Report{unity=Application.unityVersion};Directory.CreateDirectory(Output);
            try{
                Need(Path.GetPathRoot(Output).Equals(@"E:\",StringComparison.OrdinalIgnoreCase),"Evidence must remain on E:.");
                Need(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null,"Real graphics are required for this native contact regression.");
                report.inputSHA256=FileHash(Input);report.productionSHA256=FileHash(Path.Combine(Application.dataPath,"HeartOfTheRain/M46/Runtime/TurtlePresentation51.cs"));
                var bundle=JsonUtility.FromJson<Bundle>(File.ReadAllText(Input));Need(bundle.version==1&&bundle.level==51,"Frozen item bundle is missing.");
                var assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");Need(assets,"Live board sprite assets are missing.");bank=new M46AtlasBank(assets,true);bank.ConfigureChapterTwoReference(true);bank.ConfigureTurtle51(true);
                root=new GameObject("Level51 semantic item-contact native GPU regression");var cameraObject=new GameObject("Camera");cameraObject.transform.SetParent(root.transform,false);camera=cameraObject.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=4.8f;camera.transform.position=new Vector3(4,4,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.cullingMask=1<<30;
                target=new RenderTexture(900,900,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;var shader=Shader.Find("Sprites/Default");Need(shader&&shader.isSupported,"Actual sprite shader is unavailable.");material=new Material(shader);
                foreach(string name in Selected){var fixture=bundle.cases.Single(c=>c.name==name);Case(fixture);}
                var legacy=new BoardStep{kind="cartTravel",duration=1};Need(BoardPlayback.VisibleAdvance(legacy,.4f,.191903844f)==.4f,"Legacy metadata-free cart playback changed.");
                Need(report.cases==9&&report.contacts==11,"The targeted endpoint/intermediate/queued/multiple contact matrix is incomplete.");report.status="PASS_LEVEL51_ITEM_CONTACT_WINDOW";Debug.Log(report.status+" checks="+report.checks+" cases="+report.cases+" contacts="+report.contacts+" pngs="+report.pngs);
            }catch(Exception error){report.status="FAIL_LEVEL51_ITEM_CONTACT_WINDOW";report.error=error.ToString();Debug.LogException(error);}
            finally{if(root)UnityEngine.Object.DestroyImmediate(root);objects.Clear();if(material)UnityEngine.Object.DestroyImmediate(material);if(target){target.Release();UnityEngine.Object.DestroyImmediate(target);}bank?.Dispose();}
            File.WriteAllText(Path.Combine(Output,"Verification.json"),JsonUtility.ToJson(report,true));if(Application.isBatchMode)EditorApplication.Exit(report.status.StartsWith("PASS_")?0:1);
        }
    }
}
#endif
