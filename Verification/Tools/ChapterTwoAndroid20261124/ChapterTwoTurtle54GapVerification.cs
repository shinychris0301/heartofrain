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
    // Focused evidence only; it never changes a definition or runtime switch.
    public static partial class ChapterTwoTurtle54VisualVerification {
        [Serializable] public sealed class GapVisibilitySample {
            public int id,visibleBodies;public string label,frame;public bool expectedVisible;
            public float spawnTop,phaseAge,globalAge,x,y;
        }
        [Serializable] public sealed class GapVisibilityReport {
            public string status="RUNNING",error="",scope,definitionSHA256,componentSHA256,boardPlaybackSHA256,turtlePlaybackSHA256;
            public int checks,gpuFrames;public TurnResult rawTurn;public List<Track> tracks;public BoardStep compiledPhase;
            public List<GapVisibilitySample> samples=new List<GapVisibilitySample>();
        }
        static void GapNeed(GapVisibilityReport r,bool ok,string message){r.checks++;if(!ok)throw new InvalidOperationException(message);}
        public static void RunGapBefore(){RunGapVisibility(false);}
        public static void RunGapAfter(){RunGapVisibility(true);}
        static void RunGapVisibility(bool after){
            string previous=Environment.GetEnvironmentVariable("HOTR_TURTLE54_VISUAL_OUTPUT");string output=Environment.GetEnvironmentVariable("HOTR_TURTLE54_GAP_OUTPUT")??Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level54Review/Visual",after?"GapEntryAfter":"GapEntryBefore");
            Environment.SetEnvironmentVariable("HOTR_TURTLE54_VISUAL_OUTPUT",output);Directory.CreateDirectory(Output);Directory.CreateDirectory(Path.Combine(Output,"GPU"));int code=1;
            var result=new GapVisibilityReport{scope=after?"Native Unity GPU AFTER: unchanged two top-born gem identities must appear in upper active entry and lower active destination. Not Android/GameplayScreen proof.":"Native Unity GPU BEFORE bug reproduction: wrong contiguous spawnTop hides the two true top births until they reach lower cells. Expected failure of the old visibility behavior; not a fixed-level pass."};report=new Report();
            try{
                GapNeed(result,SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null,"Actual graphics device required.");
                var c=JsonUtility.FromJson<Bundle>(File.ReadAllText(Path.Combine(Native,"ComponentScenarios.json"))).cases.Single(c=>c.name=="GapTopEntry");var level=JsonUtility.FromJson<LevelData>(c.definitionJson);
                result.definitionSHA256=HashFile(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L054.json"));result.componentSHA256=ProfileHash(c.definitionJson);result.boardPlaybackSHA256=HashFile(Path.Combine(Project,"Unity/Assets/HeartOfTheRain/M46/Runtime/BoardPlayback.cs"));result.turtlePlaybackSHA256=HashFile(Path.Combine(Project,"Unity/Assets/HeartOfTheRain/M46/Runtime/TurtlePowerPlayback51.cs"));
                var board=string.IsNullOrEmpty(c.initialCheckpointJson)?new BoardModel(level,(uint)c.seed):BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(c.initialCheckpointJson));
                context=after?"GapAfter":"GapBefore";seed=c.seed;action=0;GapNeed(result,c.route.actions.Length==1&&c.gapBirthExpectations.Length==2,"Exact two-entry controlled scene required.");
                GapNeed(result,CampaignReplayRules.Apply(board,c.route.actions[0],out var turn,out string error),error);string checkpoint=JsonUtility.ToJson(board.Checkpoint());var phases=BoardPlayback.Build(turn.steps,level);result.rawTurn=turn;
                assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");bank=new M46AtlasBank(assets,true);bank.ConfigureChapterTwoReference(true);bank.ConfigureTurtle51(true);
                root=new GameObject("Level54 gap entry visibility");camera=new GameObject("Gap camera").AddComponent<Camera>();camera.transform.SetParent(root.transform,false);camera.orthographic=true;camera.orthographicSize=5.3f;camera.transform.localPosition=new Vector3(3.5f,4.5f,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.cullingMask=1<<30;
                target=new RenderTexture(800,1000,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;material=new Material(Shader.Find("Sprites/Default"));cabinetMaterial=new Material(Resources.Load<Shader>("HOTR_Cabinet431/Light"));
                foreach(var e in c.gapBirthExpectations){
                    var raw=turn.steps[e.rawStepIndex];GapNeed(result,e.spawned&&e.family=="gem"&&e.fromX==7&&e.fromY>=10&&e.toX==7&&e.toY<=1&&raw.before.pieces.All(p=>p.id!=e.id)&&raw.motion.Any(m=>m.id==e.id&&m.spawned&&m.fromX==e.fromX&&m.fromY==e.fromY&&m.toX==e.toX&&m.toY==e.toY),"Raw top origin/birth identity/destination changed.");
                    var owner=FindFallOwner(phases,e,(ok,msg)=>GapNeed(result,ok,msg));var view=View();view.Add(owner.Item3,0);result.compiledPhase=owner.Item3;result.tracks=Tracks(owner.Item3).ToList();
                    int highest=level.activeCells.Where(p=>p.x==7).Max(p=>p.y);GapNeed(result,highest==9&&owner.Item2.clipSpawn&&owner.Item2.spawned&&owner.Item2.spawnTop==(after?highest:1),"Expected before/after spawn clipping policy not present.");
                    foreach(bool top in new[]{true,false}){
                        float wantedY=top?9.25f:e.toY+.35f,lo=e.motionStart,hi=e.motionEnd;
                        for(int i=0;i<45;i++){float mid=(lo+hi)*.5f;TileFall.Position(owner.Item2,BoardPlayback.TrackAge(Playback(owner.Item1),mid),out float bx,out float by);if(by>wantedY)lo=mid;else hi=mid;}
                        float whole=(lo+hi)*.5f,age=whole-e.phasePrefix;TileFall.Position(owner.Item2,BoardPlayback.TrackAge(Playback(owner.Item1),whole),out float x,out float y);var body=view.Sample(owner.Item3,owner.Item3.before,age,0).Where(d=>d.pieceId==e.id&&d.bank=="body"&&d.alpha>.1f).ToArray();bool expected=after||!top;
                        GapNeed(result,Math.Abs(x-7)<.001f&&Math.Abs(y-wantedY)<.001f&&body.Length==(expected?1:0),"Gap visibility differs from the exact source-origin/height expectation.");if(expected)GapNeed(result,body[0].key==BoardPresentation.BodyKey(new Piece{family="gem",color=e.color})&&Math.Abs(body[0].x-x)<.015f&&Math.Abs(body[0].y-y)<.015f&&bank.Get(body[0])!=null,"Visible top-born tile lost its exact color/pose/resource.");
                        string label="Gem"+e.id+"_"+(top?(after?"TopVisible":"TopMissing") : "LowerVisible");Render(view,owner.Item3,age,0,"",label);result.samples.Add(new GapVisibilitySample{id=e.id,spawnTop=owner.Item2.spawnTop,visibleBodies=body.Length,label=label,frame=context+"_Seed"+seed+"_A0_"+label+".png",expectedVisible=expected,phaseAge=age,globalAge=whole,x=x,y=y});
                    }
                }
                GapNeed(result,checkpoint==JsonUtility.ToJson(board.Checkpoint())&&CampaignReplayRules.Fingerprint(board)==c.route.actions[0].after,"Visibility/compiler altered the model/RNG or endpoint.");result.status=after?"PASS_LEVEL54_GAP_ENTRY_AFTER":"PASS_CAPTURED_LEVEL54_GAP_ENTRY_BEFORE_BUG";code=0;
            }catch(Exception e){result.status=after?"FAIL_LEVEL54_GAP_ENTRY_AFTER":"FAIL_LEVEL54_GAP_ENTRY_BEFORE_CAPTURE";result.error=e.ToString();Debug.LogException(e);}
            finally{if(root)UnityEngine.Object.DestroyImmediate(root);if(target){target.Release();UnityEngine.Object.DestroyImmediate(target);}if(material)UnityEngine.Object.DestroyImmediate(material);if(cabinetMaterial)UnityEngine.Object.DestroyImmediate(cabinetMaterial);bank?.Dispose();rendered.Clear();result.gpuFrames=report.gpuFrames;File.WriteAllText(Path.Combine(Output,"Verification.json"),JsonUtility.ToJson(result,true));Debug.Log(result.status+" checks="+result.checks);Environment.SetEnvironmentVariable("HOTR_TURTLE54_VISUAL_OUTPUT",previous);}
            if(Application.isBatchMode)EditorApplication.Exit(code);
        }
        static string ProfileHash(string text)=>HeartOfTheRain.App.Profile.ProfileJson.Hash(text);
    }
}
#endif
