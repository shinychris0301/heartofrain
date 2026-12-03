#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HeartOfTheRain.Verification {
    public static class SeekerBoardBounds339Verification {
        [Serializable] sealed class Report {public string status="FAIL_SEEKER_BOUNDS339",error="";public int checks,flightSamples,trailSamples,edgePixels,gapPixels;public bool fallingDebrisClipped;}
        static BoardPresentation Register(ReviewPlan plan, BoardSnapshot empty){
            var view=new BoardPresentation{columns=plan.columns,rows=plan.rows};
            view.Add(new BoardStep{kind="power",before=empty,after=empty,powerPlan=plan},0);
            return view;
        }
        static DrawSprite Crossing(ReviewPlan plan, BoardSnapshot empty, Func<DrawSprite,bool> inRegion){
            var view=Register(plan,empty);
            var flight=plan.effects.First(e=>e.clip=="RS_Flight"&&e.flightMotion==1);
            for(int i=1;i<60;i++){
                float time=flight.start+flight.duration*i/60;
                var body=view.Sample(null,empty,time,0).Single(d=>d.key==flight.clip);
                if(inRegion(body))return body;
            }
            throw new InvalidOperationException("Rain Seeker did not cross the tested region");
        }
        static int VerifyPixels(GameplayUIAssets ui, LevelData level, DrawSprite draw, string output){
            const int width=420,height=560;
            var root=new GameObject("Seeker flight visibility");
            using var visual=new ActiveBoardVisual281(level);
            var bank=new M46AtlasBank(ui.boards);
            var camera=new GameObject("Flight plate camera").AddComponent<Camera>();
            var target=new RenderTexture(width,height,24);
            var frame=new Texture2D(width,height,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            Vector3 center=new Vector3((level.columns-1)*.5f,(level.rows-1)*.5f,0);
            var batch=new EffectMeshBatcher(root.transform,ui.boards.effectsMaterial,new Bounds(center,new Vector3(40,40,5)));
            SpriteRenderer Layer(string label,Sprite sprite,int order,Vector3 position){
                var go=new GameObject(label);go.transform.SetParent(root.transform,false);go.transform.localPosition=position;
                var renderer=go.AddComponent<SpriteRenderer>();renderer.sprite=sprite;renderer.sortingOrder=order;return renderer;
            }
            Color32[] Pixels(){camera.Render();RenderTexture.active=target;frame.ReadPixels(new Rect(0,0,width,height),0,0);frame.Apply();return frame.GetPixels32();}
            try{
                bank.BeginFrame();var sprite=bank.Get(draw);
                if(!sprite||draw.masked)throw new InvalidOperationException("Airborne art missing or masked");
                camera.enabled=false;camera.transform.SetParent(root.transform,false);camera.transform.localPosition=center-Vector3.forward*10;
                camera.orthographic=true;camera.orthographicSize=7.6f;camera.aspect=width/(float)height;camera.targetTexture=target;
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
                var background=Layer("Gameplay backdrop",ui.Get("Gameplay_Backdrop"),-100,center);
                float cover=Mathf.Max(15.2f/background.sprite.bounds.size.y,15.2f*camera.aspect/background.sprite.bounds.size.x);
                background.transform.localScale=new Vector3(cover,cover,1);
                Layer("Playable board",visual.Surface,0,center);
                var maskObject=new GameObject("Active-cell mask");maskObject.transform.SetParent(root.transform,false);maskObject.transform.localPosition=center;
                var mask=maskObject.AddComponent<SpriteMask>();mask.sprite=visual.Mask;mask.isCustomRangeActive=true;mask.frontSortingOrder=60;mask.backSortingOrder=5;
                var position=new Vector3(draw.x,draw.y,0);
                var hidden=Layer("Former clipped Rain Seeker",sprite,draw.order,position);
                hidden.transform.localScale=new Vector3(draw.sx,draw.sy,1);hidden.transform.localRotation=Quaternion.Euler(0,0,draw.angle);
                hidden.maskInteraction=SpriteMaskInteraction.VisibleInsideMask;
                var baseline=Pixels();hidden.enabled=false;
                batch.Begin();batch.Add(sprite,draw.order,position,draw.angle,draw.sx,draw.sy,new Color(draw.red,draw.green,draw.blue,draw.alpha));batch.End();
                var actual=Pixels();File.WriteAllBytes(output,frame.EncodeToPNG());
                int changed=0;
                for(int y=0;y<height;y++)for(int x=0;x<width;x++){
                    var pixel=camera.ScreenToWorldPoint(new Vector3(x+.5f,y+.5f,10));
                    if(level.activeCells.Any(cell=>Mathf.Abs(cell.x-pixel.x)<.52f&&Mathf.Abs(cell.y-pixel.y)<.52f))continue;
                    int i=y*width+x;var a=actual[i];var b=baseline[i];
                    if(Math.Abs(a.r-b.r)+Math.Abs(a.g-b.g)+Math.Abs(a.b-b.b)>25)changed++;
                }
                return changed;
            }finally{
                RenderTexture.active=previous;camera.targetTexture=null;target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(frame);
                batch.Dispose();Object.DestroyImmediate(root);bank.Dispose();
            }
        }
        public static void Run(){
            var report=new Report();
            void Check(bool okay,string message){report.checks++;if(!okay)throw new InvalidOperationException(message);}
            string path=Environment.GetEnvironmentVariable("HOTR_REVIEW339_OUTPUT");
            if(string.IsNullOrWhiteSpace(path)||!Path.GetFullPath(path).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase)){
                Debug.LogError("E: verification output required");EditorApplication.Exit(1);return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            try{
                var plan=ReviewPlan.Build(9,11,11,new Vector2Int(4,10),false,5,new Vector2Int(0,10));
                Check(plan.flight!=null&&plan.flight.targetX==0&&plan.flight.targetY==10,"Rain Seeker target changed");
                var empty=new BoardSnapshot{pieces=Array.Empty<Piece>(),goals=Array.Empty<Goal>()};
                var view=Register(plan,empty);
                foreach(var effect in plan.effects.Where(e=>e.clip!=null&&
                    (e.clip.StartsWith("RS_",StringComparison.Ordinal)||e.clip.StartsWith("GS_",StringComparison.Ordinal)))){
                    float t=effect.start+effect.duration*.5f;
                    var draws=view.Sample(null,empty,t,0).Where(d=>d.bank=="originalPower"&&d.key==effect.clip).ToArray();
                    Check(draws.Length>0,"Rain Seeker phase not sampled: "+effect.clip);
                    bool airborne=effect.flightMotion==1||effect.flightMotion==2||effect.clip=="RS_Trail"||effect.clip=="RS_Lift";
                    Check(draws.All(draw=>draw.masked!=airborne),"Rain Seeker phase has the wrong mask: "+effect.clip);
                    var authored=plan.EffectTransform(effect,t-effect.start);
                    Check(draws.Any(draw=>Mathf.Abs(draw.x-authored.x)<.001f&&Mathf.Abs(draw.y-authored.y)<.001f),"Authored flight pose changed: "+effect.clip);
                    if(effect.flightMotion>0)report.flightSamples++;if(effect.clip=="RS_Trail")report.trailSamples++;
                }
                Check(report.flightSamples>=4&&report.trailSamples>8,"Flight and trail phases missing");
                var fallback=new ReviewPlan{columns=9,rows=11,kind=11,
                    effects=new[]{new ReviewFx{atlas=29,clip="RS_Flight",x=4,y=10.49f,start=0,duration=.3f,scale=1.61f,order=50}}};
                var fallbackView=new BoardPresentation{columns=9,rows=11};
                fallbackView.Add(new BoardStep{kind="power",before=empty,after=empty,powerPlan=fallback},0);
                var fallbackBody=fallbackView.Sample(null,empty,.15f,0).Single(d=>d.key=="RS_Flight");
                Check(!fallbackBody.masked&&Mathf.Approximately(fallbackBody.y,10.49f),"Unassigned Rain Seeker must remain visible through its dissolve");
                var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
                Check(ui&&ui.boards,"Actual gameplay render assets");
                var level=new LevelData{columns=9,rows=11,activeCells=(from y in Enumerable.Range(0,11) from x in Enumerable.Range(0,9) select new Cell(x,y)).ToArray()};
                var edge=Crossing(plan,empty,draw=>draw.y>10.65f);
                report.edgePixels=VerifyPixels(ui,level,edge,Path.Combine(Path.GetDirectoryName(path),"RainSeekerPastBoardEdge.png"));
                Check(report.edgePixels>40,"The airborne sprite must produce pixels beyond the upper board edge");
                level.activeCells=level.activeCells.Where(cell=>cell.x<3||cell.x>5).ToArray();
                var across=ReviewPlan.Build(9,11,11,new Vector2Int(1,4),false,5,new Vector2Int(7,4));
                var gap=Crossing(across,empty,draw=>draw.x>3.5f&&draw.x<5);
                report.gapPixels=VerifyPixels(ui,level,gap,Path.Combine(Path.GetDirectoryName(path),"RainSeekerAcrossGap.png"));
                Check(report.gapPixels>40,"The airborne sprite must produce pixels in the gap between islands");
                var gem=new Piece{id=1,x=4,y=0,family="gem",color=2};
                var before=new BoardSnapshot{pieces=new[]{gem},goals=Array.Empty<Goal>()};
                var breakStep=new BoardStep{kind="match",before=before,after=empty,duration=.16f};
                breakStep.removed.Add(new Removed{piece=gem,time=0,cause="match"});
                var breaks=new BoardPresentation{columns=9,rows=11};breaks.Add(breakStep,0);
                var debris=breaks.Sample(null,empty,.6f,0).Single(d=>d.key=="Tile_Heart_Break");
                Check(debris.y<0&&debris.masked,"Falling bottom-row tile debris must be clipped by active-cell mask");
                var ghost=new Piece{id=2,x=0,y=10,family="ghostbox",hp=1};
                var ghostStep=new BoardStep{kind="power",before=new BoardSnapshot{pieces=new[]{ghost},goals=Array.Empty<Goal>()},after=empty,duration=.2f};
                ghostStep.removed.Add(new Removed{piece=ghost,time=0,cause="ghost_release"});
                var ghostView=new BoardPresentation{columns=9,rows=11};ghostView.Add(ghostStep,0);
                Check(ghostView.Sample(null,empty,.1f,0).Any(d=>d.key=="ghostbox_open"&&d.order==42&&d.masked),
                    "Top-row Spirit Box release must remain inside the board");
                Check(!ghostView.Sample(null,empty,.1f,0).Any(d=>d.key=="ghostBoxBurst325"||d.key=="ghostBoxBurst324"),
                    "Retired spirit-burst artwork must not return");
                Check(!ghostView.Sample(null,empty,1,0).Any(d=>d.key=="ghostbox_open"&&d.order==42),
                    "Top-row retirement effect expires");
                report.fallingDebrisClipped=true;
                report.status="PASS_SEEKER_BOUNDS339";
            }catch(Exception e){report.error=e.ToString();}
            File.WriteAllText(path,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status=="PASS_SEEKER_BOUNDS339"?0:1);
        }
    }
}
#endif
