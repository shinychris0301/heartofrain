#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.App.Profile;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification {
    // Exercises the actual GameplayScreen renderer on a synthetic floor level.
    [InitializeOnLoad] public static class CoveredFloorGameplay255Verification {
        const string Key="HOTR.FloorGameplay255.Native";
        static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        [Serializable] sealed class Report {
            public string status="INCOMPLETE",error="";
            public string scope="Native Unity Editor Play Mode with requested or synthetic Level 4 floor asset and actual GameplayScreen; archived moss reload, no full reference-parity claim.";
            public int openingCovered,settledCovered,openingRemaining,settledRemaining,settledMoves;
            public bool objectiveUsesFloorIcon,liveMossLevelIntact,spreadRevealObserved,spreadSettledOpaque;
            public float sampledRevealAlpha;
        }
        static Report report;static GameplayScreen game;static bool launched,swapped,witnessed,legacyReloaded,done;static double deadline,settledAt;static string output;
        static CoveredFloorGameplay255Verification(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
        public static void Run(){SessionState.SetBool(Key,true);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EditorApplication.update-=Tick;EditorApplication.update+=Tick;EditorApplication.isPlaying=true;}
        static T Field<T>(object target,string name)=>(T)target.GetType().GetField(name,Private).GetValue(target);
        static void Check(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        static int VisibleFloor()=>Field<ConnectedFloorSurface407>(game,"connectedFloor")?.ActiveCellCount??Field<Dictionary<int,SpriteRenderer>>(game,"floorCells").Values.Count(cell=>cell.enabled);
        static int Remaining()=>game.Model.Goals["floor"];
        static void CaptureBoard(string filename){
            const int width=390,height=844;
            var camera=Field<Camera>(game,"view");var previous=camera.targetTexture;var size=camera.orthographicSize;
            var active=RenderTexture.active;var target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);
            Texture2D pixels=null;
            try{
                camera.orthographicSize=9.7f*height/(2f*width);camera.targetTexture=target;camera.Render();
                RenderTexture.active=target;pixels=new Texture2D(width,height,TextureFormat.RGBA32,false);
                pixels.ReadPixels(new Rect(0,0,width,height),0,0);pixels.Apply();
                File.WriteAllBytes(Path.Combine(output,filename),pixels.EncodeToPNG());
            }finally{
                camera.targetTexture=previous;camera.orthographicSize=size;RenderTexture.active=active;
                if(pixels)UnityEngine.Object.Destroy(pixels);target.Release();UnityEngine.Object.Destroy(target);
            }
        }
        static LevelData Fixture(){
            var candidatePath=Environment.GetEnvironmentVariable("HOTR_FLOOR255_CANDIDATE");
            if(!string.IsNullOrEmpty(candidatePath)){
                var source=AssetDatabase.LoadAssetAtPath<TextAsset>(candidatePath);
                Check(source!=null,"Requested floor candidate asset missing: "+candidatePath);
                return JsonUtility.FromJson<LevelData>(source.text);
            }
            var cells=new List<Cell>();var gems=new List<GemCell>();
            for(int y=0;y<9;y++)for(int x=0;x<9;x++){
                if((x==0||x==8)&&(y==0||y==8))continue;
                cells.Add(new Cell(x,y));gems.Add(new GemCell{x=x,y=y,color=(x+2*y)%6});
            }
            void Set(int x,int y,int color){gems.Single(g=>g.x==x&&g.y==y).color=color;}
            Set(4,5,3);Set(4,4,1);Set(4,3,2);Set(5,3,1);Set(6,3,1);Set(7,3,4);
            var spawns=Enumerable.Range(0,9).Select(x=>new Cell(x,cells.Where(c=>c.x==x).Max(c=>c.y))).ToArray();
            return new LevelData{id="VERIFY_FLOOR_GAMEPLAY_255",globalLevel=4,columns=9,rows=9,movesProposal=30,tileSeed=254,
                activeCells=cells.ToArray(),spawnPoints=spawns,initialTiles=gems.ToArray(),obstacles=Array.Empty<ObstacleCell>(),
                coveredFloorCells=new[]{new Cell(4,4)},goals=new[]{new Goal{family="floor",count=76}},
                activeColors=new[]{0,1,2,3,4,5}};
        }
        static void Tick(){try{
            if(done||!EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            if(!launched){
                launched=true;report=new Report();output=Environment.GetEnvironmentVariable("HOTR_FLOOR255_OUT");
                var requested=Environment.GetEnvironmentVariable("HOTR_FLOOR255_CANDIDATE");
                if(!string.IsNullOrEmpty(requested))
                    report.scope=requested.EndsWith("/C01_L004.json",StringComparison.Ordinal)
                        ?"Native Unity Editor Play Mode using active Level 4 JSON through the actual GameplayScreen; archived moss reload, no full reference-parity claim."
                        :"Native Unity Editor Play Mode using an isolated floor candidate through the actual GameplayScreen; no full reference-parity claim.";
                Check(!string.IsNullOrEmpty(output),"Explicit E: output required");Directory.CreateDirectory(output);
                deadline=EditorApplication.timeSinceStartup+90;
                var assets=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
                Check(assets!=null,"Gameplay assets missing");
                game=new GameObject("Isolated floor gameplay255").AddComponent<GameplayScreen>();
                game.uiAssets=assets;game.initialLevel=4;
                // The active asset must use the production load path. The
                // generic override mask is intended for different board shapes.
                game.VerificationLevelOverride=!string.IsNullOrEmpty(requested)&&requested.EndsWith("/C01_L004.json",StringComparison.Ordinal)?null:Fixture();
                game.showLevelIntro=false;game.HintsEnabled=false;game.DeferTerminalPresentation=true;game.VerificationSkipWarmup=true;
                return;
            }
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Floor gameplay readiness or playback timed out: busy="+game.Busy+" startup="+game.VerificationStartupPending+" status="+game.Model.Status+" phase="+game.VerificationPlaybackKind);
            if(swapped&&!witnessed&&game.VerificationStartupPending){
                var camera=Field<Camera>(game,"view");var old=camera.targetTexture;
                var target=new RenderTexture(32,32,16);
                try{
                    typeof(GameplayScreen).GetMethod("Render",Private).Invoke(game,null);
                    camera.targetTexture=target;camera.Render();witnessed=true;
                }
                finally{camera.targetTexture=old;target.Release();UnityEngine.Object.Destroy(target);}
            }
            if(swapped&&!report.spreadRevealObserved){
                var connected=Field<ConnectedFloorSurface407>(game,"connectedFloor");
                if(connected!=null&&connected.ActiveCellCount>=4&&connected.RevealingCellCount>0){
                    report.spreadRevealObserved=true;report.sampledRevealAlpha=1;CaptureBoard("FloorGameplay_Reveal_390x844.png");
                }
                var visible=Field<Dictionary<int,SpriteRenderer>>(game,"floorCells").Values.Where(cell=>cell.enabled).ToArray();
                if(visible.Length>=4){
                    float alpha=visible.Min(cell=>cell.color.a);
                    if(alpha>.3f&&alpha<.75f){report.spreadRevealObserved=true;report.sampledRevealAlpha=alpha;CaptureBoard("FloorGameplay_Reveal_390x844.png");}
                }
            }
            if(!game||!game.CanAct)return;
            if(legacyReloaded){
                var hud=game.GetComponent<GameplayHUD>();
                Check(Field<ConnectedFloorSurface407>(game,"connectedFloor")==null&&Field<CoveredFloorVisual255>(game,"floorVisual")==null&&Field<Dictionary<int,SpriteRenderer>>(game,"floorCells").Count==0,
                    "Floor renderers leaked into the live moss level");
                Check(Field<HashSet<int>>(game,"floorShownKeys").Count==0&&Field<Dictionary<int,float>>(game,"floorRevealAt").Count==0,
                    "Floor reveal state leaked into the live moss level");
                Check(!hud.CoveredFloorGoalIcon&&game.Model.Goals.ContainsKey("moss"),"Floor objective leaked into the live moss level");
                Finish(null);return;
            }
            if(!swapped){
                report.openingCovered=VisibleFloor();report.openingRemaining=Remaining();
                Check(report.openingCovered==1&&report.openingRemaining==76,"Opening model and rendered floor differ");
                var hud=game.GetComponent<GameplayHUD>();
                var icons=Field<List<GameObject>>(hud,"goalObjects");
                report.objectiveUsesFloorIcon=icons.Count==1&&icons[0].GetComponentsInChildren<Image>()
                    .Any(image=>image.sprite==Field<CoveredFloorVisual255>(game,"floorVisual").Tile);
                Check(report.objectiveUsesFloorIcon,"Objective icon is not the covered-floor artwork");
                CaptureBoard("FloorGameplay_Opening_390x844.png");
                typeof(GameplayScreen).GetMethod("PlayerSwap",Private).Invoke(game,new object[]{4,4,4,3});swapped=true;return;
            }
            report.settledCovered=VisibleFloor();report.settledRemaining=Remaining();report.settledMoves=game.Model.Moves;
            Check(report.settledCovered==4&&report.settledRemaining==73&&report.settledMoves==29,"First guided move did not render the observed 29/73 floor state");
            var counters=Field<List<Text>>(game.GetComponent<GameplayHUD>(),"goalCounters");
            Check(counters.Count==1&&counters[0].text=="73","Rendered objective counter did not reach 73");
            if(settledAt==0){settledAt=EditorApplication.timeSinceStartup;return;}
            if(EditorApplication.timeSinceStartup-settledAt<2)return;
            var region=Field<ConnectedFloorSurface407>(game,"connectedFloor");
            report.spreadSettledOpaque=region!=null?region.ActiveCellCount==4&&region.RevealingCellCount==0:Field<Dictionary<int,SpriteRenderer>>(game,"floorCells").Values.Where(cell=>cell.enabled).All(cell=>cell.color.a>.99f);
            Check(report.spreadRevealObserved&&report.spreadSettledOpaque,"Floor spread did not show a growth sheen and settle as solid joined faces");
            CaptureBoard("FloorGameplay_AfterGuidedTurn_390x844.png");
            var legacy=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels265/C01_L004.json");
            Check(legacy!=null,"Archived Level 4 asset missing");var level=JsonUtility.FromJson<LevelData>(legacy.text);
            report.liveMossLevelIntact=level.goals.Any(g=>g.family=="moss")&&!level.goals.Any(g=>g.family=="floor");
            Check(report.liveMossLevelIntact,"Archived Level 4 was changed");
            game.VerificationLevelOverride=null;game.RestoredLevelConfiguration=level;
            game.RestoredLevelGraphics=VersionedLevel117.ResolveGraphics(game.uiAssets.boards,4,ProfileJson.Hash(legacy.text));
            game.Load(3);legacyReloaded=true;
        }catch(Exception error){Finish(error.ToString());}}
        static void Finish(string error){
            if(done)return;done=true;if(report==null)report=new Report();report.error=error??"";
            report.status=error==null?"PASS_FLOOR_GAMEPLAY255":"FAIL_FLOOR_GAMEPLAY255";
            if(!string.IsNullOrEmpty(output)){
                Directory.CreateDirectory(output);
                File.WriteAllText(Path.Combine(output,"FloorGameplay_Checks.json"),JsonUtility.ToJson(report,true));
            }
            EditorApplication.update-=Tick;SessionState.EraseBool(Key);
            EditorApplication.isPlaying=false;
            EditorApplication.delayCall+=()=>EditorApplication.Exit(error==null?0:1);
        }
    }
}
#endif
