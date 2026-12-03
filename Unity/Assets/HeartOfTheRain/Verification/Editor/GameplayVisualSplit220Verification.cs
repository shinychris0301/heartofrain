#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.PreLevel;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    // Proves the user's split: updated Hammer/Axe/Ram/Atlas, original board powers.
    public static class GameplayVisualSplit220Verification {
        [Serializable] sealed class Report {public string status="FAIL",error;public int checks,powerClips,boosterEffects,powerKinds,distinctPowerEffects,boosterSamples;}
        public static void Run(){
            var report=new Report();M46AtlasBank bank=null;
            string output=Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_VISUAL220_OUTPUT")??"../Verification/Evidence/GameplayVisual220");
            Directory.CreateDirectory(output);
            void Check(bool ok,string why){report.checks++;if(!ok)throw new InvalidOperationException(why);}
            try{
                var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
                Check(ui!=null&&ui.boards!=null,"Live gameplay asset");var assets=ui.boards;bank=new M46AtlasBank(assets);
                var empty=new BoardSnapshot{pieces=Array.Empty<Piece>(),goals=Array.Empty<Goal>()};
                var obstacleWave=new BoardStep{before=empty,after=empty};
                foreach(string family in new[]{"crate","egg","emerald","ghostbox"})
                    obstacleWave.damage.Add(new Damage{family=family,beforeHP=1,afterHP=0});
                obstacleWave.removed.Add(new Removed{cause="ghost_release",piece=new Piece{family="ghostbox"}});
                obstacleWave.removed.Add(new Removed{cause="safe_open",piece=new Piece{family="safe"}});
                var preparedWave=new CommandResourcePreparation(assets).Detach().Build(new[]{obstacleWave}).Phase(0);
                var directWave=bank.RequiredResources(new[]{obstacleWave});
                foreach(string key in new[]{"crateBurst325","eggCracked","eggShell401_1","emeraldShatter324","amethystShatter324","ghostbox_open","ghostBoxBurst325","collectionGlint"}){
                    string path=assets.bodies.Single(body=>body.key==key).resource;
                    Check(preparedWave.Contains(path)&&directWave.Contains(path)&&Resources.Load<Texture2D>(path),"Obstacle effect is resolved before playback: "+key);
                }
                var pre=AssetDatabase.LoadAssetAtPath<PreLevelAssets>("Assets/HeartOfTheRain/App/PreLevel/PreLevelAssets.asset");
                Check(pre!=null,"Starting-power icon asset");
                string[] startingNames={"Rocket","Bomb","RainbowOrb","GoldenSeeker"};
                for(int i=0;i<startingNames.Length;i++){
                    var icon=pre.Find(startingNames[i]);
                    Check(icon!=null&&AssetDatabase.GetAssetPath(icon).EndsWith("/PreLevel/Art/"+startingNames[i]+".png",StringComparison.Ordinal),"Original starting-power icon: "+startingNames[i]);
                    var frame=new HomeFrame();RewardIconLayout.StartingBooster(frame,"power",i,0,0,48);
                    Check(frame.elements.Single().asset==startingNames[i],"Shared Shop/inventory/pre-level icon key: "+startingNames[i]);
                }
                var toolNames=new[]{"Booster_MasonsHammer","Booster_WoodcuttersAxe","Booster_ChannelRam","Booster_DariasAtlas"};
                for(int i=0;i<toolNames.Length;i++){
                    var kind=(BoosterKind)i;string key="booster"+kind,path="HOTR_GameplayR2/Boosters/"+toolNames[i];
                    bool sweep=kind==BoosterKind.Axe||kind==BoosterKind.Ram;
                    Check(assets.bodies.Single(b=>b.key==key).resource==path,"Updated tool body: "+kind);
                    Check(Resources.Load<Texture2D>(path)!=null,"Updated tool texture: "+kind);
                    var hud=ui.sprites.Single(s=>s.id==key).sprite;
                    Check(hud!=null&&AssetDatabase.GetAssetPath(hud).Contains("RevisionR2"),"Updated tool HUD icon: "+kind);
                    var piece=new Piece{id=1,x=2,y=2,family="gem",color=0};
                    var snapshot=new BoardSnapshot{pieces=new[]{piece},goals=Array.Empty<Goal>()};
                    var plan=new BoosterPlan{kind=kind,x=2,y=2,columns=9,rows=9,duration=3,
                        contacts=kind==BoosterKind.Atlas?Array.Empty<Contact>():new[]{new Contact{x=2,y=2,time=.8f}}};
                    var step=new BoardStep{kind="booster",before=snapshot,after=snapshot,booster=plan};
                    var effects=new List<DrawSprite>();BoosterTimeline.Effects(effects,step,.82f);
                    Check(effects.Any(d=>d.bank=="power"),"Updated tool effect bank: "+kind);
                    foreach(var draw in effects.Where(d=>d.bank=="power")){
                        var sprite=bank.Get(draw);
                        Check(sprite!=null&&sprite.texture!=null&&!sprite.texture.name.StartsWith("M48Textures",StringComparison.Ordinal),"Updated tool effect sprite: "+kind+"/"+draw.key);
                        report.boosterEffects++;
                    }
                    var command=new CommandResourcePreparation(assets).Build(new[]{step}).All;
                    var playback=bank.RequiredResources(new[]{step});
                    Check(command.SetEquals(playback),"Tool command/playback resources: "+kind);
                    Check(command.Contains(path),"Updated tool body prefetched: "+kind);
                    var rocketPages=sweep?new[]{assets.powerResources[1],assets.powerResources[12]}:Array.Empty<string>();
                    Check(new HashSet<string>(rocketPages).SetEquals(command.Where(p=>p.StartsWith("M48Textures/",StringComparison.Ordinal))),
                        "Only the lane tools preload the Rocket wake and spark pages: "+kind);

                    var level=JsonUtility.FromJson<LevelData>(assets.levels[1].text);
                    var board=new BoardModel(level);
                    var cell=board.Pieces.Values.Where(p=>p.family=="gem")
                        .OrderBy(p=>Math.Abs(p.x-level.columns/2)+Math.Abs(p.y-level.rows/2)).First();
                    var stock=new BoosterInventory();
                    var turn=board.UseBooster(kind,cell.x,cell.y,stock);
                    Check(turn.accepted&&stock.Count(kind)==2,"Live booster applies once: "+kind+" / "+turn.reason);
                    var applied=turn.steps.Single(s=>s.booster!=null);
                    var view=new BoardPresentation{columns=level.columns,rows=level.rows};
                    view.Add(applied,0);
                    if(sweep)foreach(var contact in applied.booster.contacts){
                        var before=new List<DrawSprite>();
                        var impact=new List<DrawSprite>();
                        var sparks=new List<DrawSprite>();
                        BoosterTimeline.Effects(before,applied,contact.time-.001f);
                        BoosterTimeline.Effects(impact,applied,contact.time+.001f);
                        BoosterTimeline.Effects(sparks,applied,contact.time+.075f);
                        bool HitStar(DrawSprite d)=>d.key=="StarHit1"&&d.x==contact.x&&d.y==contact.y&&d.alpha>0;
                        bool RocketSpark(DrawSprite d)=>d.bank=="originalPower"&&d.key=="StarTrail"&&d.x==contact.x&&d.y==contact.y;
                        Check(!before.Any(HitStar),"Sweep glint waits for its own tile contact: "+kind);
                        var glint=impact.SingleOrDefault(HitStar);
                        Check(glint!=null&&bank.Get(glint)?.texture.name=="TileStar","Sweep contact uses the shared tile star: "+kind);
                        var spark=sparks.SingleOrDefault(RocketSpark);
                        Check(!before.Any(RocketSpark)&&!impact.Any(RocketSpark)&&spark!=null&&
                            bank.Get(spark)?.texture==Resources.Load<Texture2D>(assets.powerResources[12]),
                            "Sweep releases the original Rocket sparks after each contact: "+kind);
                    }
                    bool drawsTool=false,drawsImpact=false,drawsTrail=false;
                    string trail=kind==BoosterKind.Atlas?"OR_Orbit":kind==BoosterKind.Hammer?"Contact":"Jet";
                    for(int frame=0;frame<=Mathf.CeilToInt((applied.duration+.5f)*60);frame++){
                        float time=frame/60f;
                        var draws=view.SampleLive(applied,applied.before,time,0);
                        Check(!draws.Any(d=>d.bank=="power"&&(d.key=="OR_Target"||d.key=="OR_Packet")),"No golden marker on booster tiles: "+kind);
                        if(sweep){
                            Check(!draws.Any(d=>d.bank=="power"&&(d.key=="Flash"||d.key=="Contact"||d.key=="Jet"||d.key=="OR_Link")),
                                "Lane tools draw neither R1 plumes nor curved beams: "+kind);
                            var wake=draws.SingleOrDefault(d=>d.bank=="originalPower"&&d.key=="Jet"&&d.alpha>0);
                            if(wake!=null){
                                float distance=(time-.64f)/.065f;
                                bool follows=kind==BoosterKind.Axe?wake.angle==270&&wake.x==cell.x&&wake.y>level.rows-1-distance:
                                    wake.angle==0&&wake.y==cell.y&&wake.x<distance;
                                Check(time>.64f&&follows&&bank.Get(wake)?.texture==Resources.Load<Texture2D>(assets.powerResources[1]),
                                    "Original Rocket wake stays behind the tool along its own lane: "+kind);
                            }
                        }
                        drawsTool|=draws.Any(d=>d.bank=="body"&&d.key==key&&d.alpha>.1f);
                        drawsImpact|=draws.Any(d=>d.key=="Shockwave"&&d.alpha>.1f);
                        drawsTrail|=draws.Any(d=>d.key==trail&&d.alpha>.1f);
                        report.boosterSamples++;
                    }
                    Check(drawsTool&&drawsImpact&&drawsTrail,"Tool body and visible effects survive: "+kind);
                    var flash=bank.Get(new DrawSprite{bank="power",atlas=5,key="Shockwave",age=.16f});
                    Check(flash!=null&&flash.texture.name=="ObstacleFlash"&&command.Contains("HOTR_AnimationR1/Effects/ObstacleFlash"),"Booster impact uses the radial flash: "+kind);
                    if(kind==BoosterKind.Hammer&&SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null){
                        CaptureBooster(ui,bank,level,view.Sample(applied,applied.before,.29f,0),Path.Combine(output,"HammerWindup.png"));
                        CaptureBooster(ui,bank,level,view.Sample(applied,applied.before,applied.booster.contacts[0].time+.065f,0),Path.Combine(output,"HammerImpact.png"));
                    }
                }
                var ids=new[]{4,5,7,11,16,21};
                foreach(int kind in ids){
                    int atlas=BoardPresentation.PowerAtlas(kind);string page=assets.powerResources[atlas];
                    Check(Resources.Load<Texture2D>(page)!=null,"Original power page exists: "+kind);
                    var piece=new Piece{id=101,x=2,y=2,family="power",power=kind};
                    var snapshot=new BoardSnapshot{pieces=new[]{piece},goals=Array.Empty<Goal>()};
                    var view=new BoardPresentation{columns=9,rows=9};
                    var idle=view.Sample(null,snapshot,0,0).Single(d=>d.pieceId==101);
                    Check(idle.bank=="originalPower"&&idle.atlas==atlas,"Original idle draw: "+kind);
                    Check(bank.Get(idle).texture==Resources.Load<Texture2D>(page),"Original idle texture: "+kind);
                    Check(bank.CommonResources(snapshot).Contains(page),"Initial board prefetch: "+kind);
                    var step=new BoardStep{kind="power",before=snapshot,after=snapshot};
                    step.created.Add(piece);
                    var command=new CommandResourcePreparation(assets).Build(new[]{step}).All;
                    var playback=bank.RequiredResources(new[]{step});
                    Check(command.SetEquals(playback)&&command.Contains(page),"Original creation prefetch: "+kind);
                    Check(!command.Any(p=>p.Contains("/Frames/Power_")),"No R1 power frames: "+kind);
                    // Exercise actual M46 activation plans, not only manifest lookups.
                    var model=new BoardModel(JsonUtility.FromJson<LevelData>(assets.levels[0].text));
                    var target=model.Pieces.Values.First(p=>p.family=="gem");
                    model.InjectReviewPower(target.x,target.y,kind);
                    var turn=model.Tap(target.x,target.y);
                    Check(turn.accepted,"Power activation accepted: "+kind);
                    var phases=BoardPlayback.Build(turn.steps,model.Level);
                    if(kind==4||kind==5){
                        var rocketTracks=phases.Where(s=>s.playbackTracks!=null).SelectMany(s=>s.playbackTracks)
                            .Where(t=>t.step.powerPlan!=null&&t.step.powerPlan.kind==kind).ToArray();
                        Check(rocketTracks.Length>0&&rocketTracks.All(t=>t.leadIn<=.72f),"Rocket anticipation survives playback: "+kind);
                    }
                    var prepared=new CommandResourcePreparation(assets).Build(phases).All;
                    var method=typeof(BoardPresentation).GetMethod("PowerEffects",BindingFlags.NonPublic|BindingFlags.Instance);
                    int sampled=0;
                    var powered=phases.SelectMany(s=>s.playbackTracks==null?new[]{s}:new[]{s}.Concat(s.playbackTracks.Select(t=>t.step))).Where(s=>s.powerPlan!=null);
                    foreach(var phase in powered)foreach(float age in new[]{.08f,.22f,.45f,.75f,1.2f}
                        .Concat((phase.powerPlan.effects??Array.Empty<ReviewFx>()).Select(e=>e.start+.01f))
                        .Concat((phase.powerPlan.powers??Array.Empty<ReviewPower>()).Select(p=>p.begin+.01f))
                        .Concat((phase.powerPlan.beams??Array.Empty<ReviewBeam>()).Select(b=>b.start+.01f))){
                        var draws=new List<DrawSprite>();
                        method.Invoke(view,new object[]{draws,new TimedStep{step=phase},age,age});
                        foreach(var draw in draws){
                            Check(draw.bank=="originalPower","Activation uses original bank: "+kind+"/"+draw.key);
                            Check(prepared.Contains(assets.powerResources[draw.atlas]),"Activation page prefetched: "+kind+"/"+draw.key);
                            var shown=bank.Get(draw);
                            Check(shown==null||shown.texture==Resources.Load<Texture2D>(assets.powerResources[draw.atlas]),"Activation uses original texture: "+kind+"/"+draw.key);
                            sampled++;
                        }
                    }
                    Check(sampled>0,"Activation produced effects: "+kind);
                }
                // Review every approved power and combination, including both
                // Rocket orientations. This catches a missing atlas clip even
                // when that combination is rare in ordinary device play.
                var manifests=assets.powerManifests.Select(m=>JsonUtility.FromJson<HeartOfTheRain.M05.SpriteManifest>(m.text)).ToArray();
                var seenEffects=new HashSet<string>(StringComparer.Ordinal);
                for(int kind=0;kind<=21;kind++){
                    var plan=ReviewPlan.Build(9,9,kind,new Vector2Int(4,4),false);
                    Check(plan.effects!=null&&plan.effects.Length>0,"Power plan has a visible effect: "+kind);
                    if(kind==4||kind==5){
                        var flights=plan.effects.Where(e=>e.clip=="Flight").ToArray();
                        Check(flights.Length==2&&flights.All(e=>e.duration>=.3f),"Rocket flight remains readable: "+kind);
                        Check(plan.effects.Count(e=>e.clip=="StarTrail")>=9,"Rocket leaves a full-lane trail: "+kind);
                    }
                    foreach(var effect in plan.effects){
                        string effectId=effect.atlas+"/"+effect.clip;
                        if(!seenEffects.Add(effectId))continue;
                        Check(effect.atlas>=0&&effect.atlas<manifests.Length&&manifests[effect.atlas].clips.Any(c=>c.name==effect.clip),"Authored effect exists: "+kind+"/"+effectId);
                        var draw=new DrawSprite{bank="originalPower",atlas=effect.atlas,key=effect.clip,age=.001f};
                        var sprite=bank.Get(draw);
                        Check(sprite!=null&&sprite.texture==Resources.Load<Texture2D>(assets.powerResources[effect.atlas]),"Authored effect resolves to original art: "+effectId);
                        report.distinctPowerEffects++;
                    }
                    report.powerKinds++;
                }
                BoardModel shapedBoard=null;Piece shapedGem=null;
                foreach(var levelAsset in assets.levels){
                    var candidate=new BoardModel(JsonUtility.FromJson<LevelData>(levelAsset.text));
                    int candidateWidth=candidate.Level.columns;
                    var gem=candidate.Pieces.Values.FirstOrDefault(p=>p.family=="gem"&&
                        Enumerable.Range(0,candidateWidth).Any(x=>!candidate.Active.Contains(p.y*candidateWidth+x)));
                    if(gem==null)continue;
                    shapedBoard=candidate;shapedGem=gem;break;
                }
                Check(shapedBoard!=null&&shapedGem!=null,"Live campaign provides a gem on an incomplete board row");
                int width=shapedBoard.Level.columns;
                shapedBoard.InjectReviewPower(shapedGem.x,shapedGem.y,4);
                var shapedTurn=shapedBoard.Tap(shapedGem.x,shapedGem.y);
                Check(shapedTurn.accepted,"Rocket activates on a shaped board");
                var shapedFx=shapedTurn.steps.Where(s=>s.powerPlan!=null).SelectMany(s=>s.powerPlan.effects).ToArray();
                Check(shapedFx.Any(e=>e.clip=="StarTrail")&&shapedFx.Where(e=>e.clip=="StarTrail")
                    .All(e=>shapedBoard.Active.Contains((int)Math.Round(e.y)*width+(int)Math.Round(e.x))),
                    "Rocket sparks remain inside authored cells");
                for(int atlas=0;atlas<assets.powerManifests.Length;atlas++){
                    var manifest=JsonUtility.FromJson<HeartOfTheRain.M05.SpriteManifest>(assets.powerManifests[atlas].text);
                    foreach(var clip in manifest.clips){
                        var draw=new DrawSprite{bank="originalPower",atlas=atlas,key=clip.name,age=0};
                        GameplayVisualR1.Spec ignored;
                        Check(!GameplayVisualR1.TryResolve(draw,out ignored),"Original power bypasses R1: "+atlas+"/"+clip.name);
                        var sprite=bank.Get(draw);
                        Check(sprite==null||sprite.texture==Resources.Load<Texture2D>(assets.powerResources[atlas]),"Original clip texture: "+atlas+"/"+clip.name);
                        report.powerClips++;
                    }
                }
                report.status="PASS";
            }catch(Exception ex){report.error=ex.ToString();Debug.LogException(ex);}
            finally{bank?.Dispose();File.WriteAllText(Path.Combine(output,"UnityCheck.json"),JsonUtility.ToJson(report,true));EditorApplication.Exit(report.status=="PASS"?0:1);}
        }

        static void CaptureBooster(GameplayUIAssets ui,M46AtlasBank bank,LevelData level,List<DrawSprite> draws,string path){
            var root=new GameObject("Booster effect camera");
            var target=new RenderTexture(640,640,24);
            var pixels=new Texture2D(640,640,TextureFormat.RGBA32,false);
            var previous=RenderTexture.active;
            try{
                var camera=root.AddComponent<Camera>();
                var center=new Vector3((level.columns-1)*.5f,(level.rows-1)*.5f,0);
                camera.transform.position=center+Vector3.back*10;
                camera.orthographic=true;
                camera.orthographicSize=Mathf.Max(level.columns,level.rows)*.56f;
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=new Color(.035f,.05f,.07f);
                camera.targetTexture=target;
                var surface=new GameObject("Level 2 surface").AddComponent<SpriteRenderer>();
                surface.transform.SetParent(root.transform,true);
                surface.transform.position=center;
                surface.sprite=bank.BoardSurface(1);
                var mask=new GameObject("Level 2 mask").AddComponent<SpriteMask>();
                mask.transform.SetParent(surface.transform,false);
                mask.sprite=bank.BoardMask(1);
                mask.isCustomRangeActive=true;
                mask.backSortingOrder=5;
                mask.frontSortingOrder=60;
                foreach(var draw in draws){
                    var sprite=bank.Get(draw);
                    if(!sprite||draw.alpha<=0)continue;
                    var renderer=new GameObject(draw.key).AddComponent<SpriteRenderer>();
                    renderer.transform.SetParent(root.transform,true);
                    renderer.transform.SetPositionAndRotation(new Vector3(draw.x,draw.y,0),Quaternion.Euler(0,0,draw.angle));
                    renderer.transform.localScale=new Vector3(draw.sx,draw.sy,1);
                    renderer.sprite=sprite;
                    renderer.sortingOrder=draw.order;
                    renderer.color=new Color(draw.red,draw.green,draw.blue,draw.alpha);
                    if(draw.masked)renderer.maskInteraction=SpriteMaskInteraction.VisibleInsideMask;
                    else renderer.sharedMaterial=ui.boards.effectsMaterial;
                }
                camera.Render();RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,640,640),0,0);pixels.Apply();
                File.WriteAllBytes(path,pixels.EncodeToPNG());
            }finally{
                RenderTexture.active=previous;
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(pixels);
                UnityEngine.Object.DestroyImmediate(target);
            }
        }
    }
}
#endif
