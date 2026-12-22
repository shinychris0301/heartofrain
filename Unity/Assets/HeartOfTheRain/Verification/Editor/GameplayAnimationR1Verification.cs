#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class GameplayAnimationR1Verification {
        [Serializable] sealed class Report {public string status,error;public int checks,legacyPowerClips,legacyObstacleClips,newSprites;}
        public static void Run(){
            var report=new Report();M46AtlasBank bank=null;
            string output=Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_ANIMATION_R1_OUTPUT")??"../Verification/Evidence/GameplayAnimationR1");
            Directory.CreateDirectory(output);
            void Check(bool ok,string why){report.checks++;if(!ok)throw new Exception(why);}
            try{
                var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
                Check(ui!=null&&ui.boards!=null,"Live M48 asset");var assets=ui.boards;bank=new M46AtlasBank(assets);
                var bodies=assets.bodies.ToDictionary(b=>b.key);
                foreach(var body in bodies.Values)Check(body.resource!=null&&(body.resource.StartsWith("HOTR_GameplayR2/",StringComparison.Ordinal)||body.resource.StartsWith("HOTR_AnimationR1/",StringComparison.Ordinal)),"Unexpected gameplay body binding: "+body.key);
                foreach(var key in new[]{"cabinet_1","cabinet_2","cabinet_3","cabinet_4","cabinet_5","crystalBase","crystalMiddle","crystalTop","crystalBaseDamaged","crystalMiddleDamaged","crystalTopDamaged","waterSpirit","collectionGlint"}){
                    Check(bodies.ContainsKey(key),"Replacement body missing: "+key);
                    Check(Resources.Load<Texture2D>(bodies[key].resource)!=null,"Replacement body resource missing: "+key);
                }
                for(int atlas=0;atlas<assets.powerManifests.Length;atlas++){
                    var manifest=JsonUtility.FromJson<HeartOfTheRain.M05.SpriteManifest>(assets.powerManifests[atlas].text);
                    foreach(var clip in manifest.clips){
                        GameplayVisualR1.Spec spec;
                        Check(GameplayVisualR1.TryResolve(new DrawSprite{bank="power",atlas=atlas,key=clip.name},out spec),"Old power visual exposed: "+atlas+"/"+clip.name);
                        Check(spec.bodyKey==null||bodies.ContainsKey(spec.bodyKey),"Replacement power body missing: "+atlas+"/"+clip.name);
                        if(spec.resource!=null){
                            Check(Resources.Load<Texture2D>(spec.resource)!=null,"Replacement power effect missing: "+spec.resource);
                            Check(Math.Abs(spec.canvasCells-GameplayVisualR1.CanvasCellsForPath(spec.resource))<.0001f,"Prewarm/live effect size differs: "+atlas+"/"+clip.name);
                        }
                        if(spec.clip!=null){
                            string framePath=GameplayVisualR1.FramePath(spec.clip,4);
                            Check(Resources.Load<Texture2D>(framePath)!=null,"Replacement power clip missing: "+spec.clip);
                            Check(Math.Abs(spec.canvasCells-GameplayVisualR1.CanvasCellsForPath(framePath))<.0001f,"Prewarm/live power frame size differs: "+spec.clip);
                        }
                        report.legacyPowerClips++;
                    }
                }
                foreach(var old in assets.obstacleClips){
                    GameplayVisualR1.Spec spec;
                    Check(GameplayVisualR1.TryResolve(new DrawSprite{bank="obstacle",key=old.key},out spec),"Old obstacle visual exposed: "+old.key);
                    Check(spec.bodyKey==null||bodies.ContainsKey(spec.bodyKey),"Replacement obstacle body missing: "+old.key);
                    if(spec.resource!=null){
                        Check(Resources.Load<Texture2D>(spec.resource)!=null,"Replacement debris missing: "+spec.resource);
                        Check(Math.Abs(spec.canvasCells-GameplayVisualR1.CanvasCellsForPath(spec.resource))<.0001f,"Prewarm/live obstacle size differs: "+old.key);
                    }
                    if(spec.clip!=null){
                        string framePath=GameplayVisualR1.FramePath(spec.clip,4);
                        Check(Resources.Load<Texture2D>(framePath)!=null,"Replacement obstacle clip missing: "+spec.clip);
                        Check(Math.Abs(spec.canvasCells-GameplayVisualR1.CanvasCellsForPath(framePath))<.0001f,"Prewarm/live obstacle frame size differs: "+spec.clip);
                    }
                    report.legacyObstacleClips++;
                }
                string art="Assets/HeartOfTheRain/Gameplay/Art/AnimationR1/Resources/HOTR_AnimationR1/";
                foreach(var guid in AssetDatabase.FindAssets("t:Texture2D",new[]{art})){
                    string path=AssetDatabase.GUIDToAssetPath(guid);
                    if(!path.EndsWith(".png",StringComparison.OrdinalIgnoreCase))continue;
                    var importer=AssetImporter.GetAtPath(path) as TextureImporter;
                    Check(importer!=null&&importer.mipmapEnabled&&importer.npotScale==TextureImporterNPOTScale.None,"Animation import filtering: "+path);
                    report.newSprites++;
                }
                Check(report.newSprites==406,"Animation package sprite count");
                foreach(var sample in new[]{
                    new DrawSprite{bank="power",atlas=6,key="Detonate",age=.20f,visualDuration=.40f},
                    new DrawSprite{bank="power",atlas=9,key="Flight",age=.10f,visualDuration=.25f},
                    new DrawSprite{bank="power",atlas=19,key="OR_Channel",age=.25f,visualDuration=.50f},
                    new DrawSprite{bank="power",atlas=29,key="RS_Flight",age=.40f,visualDuration=.80f},
                    new DrawSprite{bank="power",atlas=40,key="GS_Flight",age=.40f,visualDuration=.80f},
                    new DrawSprite{bank="power",atlas=41,key="GS_Duplicate",age=.20f,visualDuration=.40f},
                    new DrawSprite{bank="obstacle",key="cabinet/Cabinet_Open",age=.20f},
                    new DrawSprite{bank="obstacle",key="crate/Wood_Tumble_0",age=.20f},
                    new DrawSprite{bank="animation",key="Tile_Heart_Break",age=.20f,visualDuration=.50f},
                }){
                    var sprite=bank.Get(sample);
                    Check(sprite!=null&&sprite.texture!=null,"Replacement sprite resolves: "+sample.bank+"/"+sample.key);
                    Check(!sprite.texture.name.StartsWith("M48Textures",StringComparison.Ordinal),"Retired atlas displayed: "+sample.key);
                }
                Check(bank.CachedEffectSpritesSnapshot().Any(s=>s.name.StartsWith("HOTR_AnimationR1/",StringComparison.Ordinal)),"New effect sprites excluded from native mesh preparation");
                var one=new Piece{id=1,x=2,y=3,family="gem",color=2};
                var snapshot=new BoardSnapshot{pieces=new[]{one},goals=Array.Empty<Goal>()};
                var step=new BoardStep{kind="match",before=snapshot,after=snapshot};
                step.removed.Add(new Removed{piece=one,cause="match"});
                var tileView=new BoardPresentation{columns=9,rows=9};tileView.Add(step,0);
                var earlyTile=tileView.Sample(step,snapshot,.1f,0).Single(d=>d.bank=="animation"&&d.key=="Tile_Heart_Break");
                var lateTile=tileView.Sample(step,snapshot,.54f,0).Single(d=>d.bank=="animation"&&d.key=="Tile_Heart_Break");
                Check(lateTile.y<earlyTile.y-.4f&&lateTile.sx<earlyTile.sx&&lateTile.alpha>0&&lateTile.alpha<1,"Tile debris compacts, descends and fades into the refill");
                Check(!tileView.Sample(step,snapshot,.63f,0).Any(d=>d.bank=="animation"&&d.key=="Tile_Heart_Break"),"Tile fragments finish after the bounded effect tail");
                var empty=new BoardSnapshot{pieces=Array.Empty<Piece>(),goals=Array.Empty<Goal>()};
                var hit=new BoardStep{kind="power",before=empty,after=empty};hit.damage.Add(new Damage{id=2,x=2,y=3,family="crate",beforeHP=2,afterHP=1});
                var clear=new BoardStep{kind="power",before=empty,after=empty};clear.damage.Add(new Damage{id=3,x=2,y=3,family="crate",beforeHP=1,afterHP=0});
                foreach(var pair in new[]{new {step=hit,cutoff=.26f},new {step=clear,cutoff=.24f}}){
                    var view=new BoardPresentation{columns=9,rows=9};
                    foreach(var profile in assets.debrisProfiles)view.profiles[profile.family]=JsonUtility.FromJson<DebrisProfile>(profile.metadata.text);
                    view.Add(pair.step,0);
                    Check(view.Sample(pair.step,empty,pair.cutoff-.02f,0).Any(d=>d.order==32&&d.alpha>0),"Obstacle accent visible during impact");
                    Check(!view.Sample(pair.step,empty,pair.cutoff+.02f,0).Any(d=>d.order==32),"Obstacle accent gone after its bounded impact window");
                    var fragments=view.Sample(pair.step,empty,.35f,0).Where(d=>d.order==43).ToArray();
                    Check(fragments.Length>0,"Obstacle fragments remain in motion after accent clears");
                }
                var paths=new HeartOfTheRain.M47.CommandResourcePreparation(assets).Build(new[]{step}).All;
                for(int frame=0;frame<10;frame++)Check(paths.Contains(GameplayVisualR1.FramePath("Tile_Heart_Break",frame)),"Live command prefetch includes tile break frame "+frame);
                Check(!paths.Any(p=>p.StartsWith("M48Textures/",StringComparison.Ordinal)),"Live command prefetch still loads retired atlas pages");
                Check(!bank.CommonResources(snapshot).Any(p=>p.StartsWith("M48Textures/",StringComparison.Ordinal)),"Board preparation still loads retired atlas pages");
                Check(!bank.RequiredResources(new[]{step}).Any(p=>p.StartsWith("M48Textures/",StringComparison.Ordinal)),"Playback prefetch still loads retired atlas pages");
                report.status="PASS";
            }catch(Exception ex){report.status="FAIL";report.error=ex.ToString();Debug.LogException(ex);}
            finally{bank?.Dispose();File.WriteAllText(Path.Combine(output,"UnityCheck.json"),JsonUtility.ToJson(report,true));EditorApplication.Exit(report.status=="PASS"?0:1);}
        }

        [Serializable] sealed class MatchFeedbackReport {
            public string status, error;
            public int checks, naturalRecipes, regularColors, overlappingRefills;
        }

        public static void RunMatchFeedback(){
            var report=new MatchFeedbackReport();
            string output=Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_MATCH_FEEDBACK_OUTPUT")??"../Verification/Evidence/GameplayFlow20261206");
            Directory.CreateDirectory(output);
            void Check(bool ok,string why){report.checks++;if(!ok)throw new InvalidOperationException(why);}
            try{
                var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
                Check(ui&&ui.boards,"Live M48 asset");
                using(var bank=new M46AtlasBank(ui.boards)){
                    foreach(int kind in new[]{4,5,21,7,11,16}){
                        int recipe=kind==16?11:kind;
                        var level=M70R2Fixtures.Match(recipe);
                        var board=new BoardModel(level);
                        if(kind==16){
                            var resume=board.Checkpoint();
                            resume.seekerBirthCount=1;
                            board=BoardModel.FromCheckpoint(level,resume);
                        }
                        var source=M70R2Fixtures.From(recipe);
                        var turn=board.Swap(source.x,source.y,4,4);
                        var match=turn.steps.First(s=>s.kind=="match");
                        var power=match.created.Single(p=>p.family=="power");
                        Check(turn.accepted&&power.power==kind&&power.x==4&&power.y==4,"Recipe and anchor: "+kind);
                        string model=JsonUtility.ToJson(board.Checkpoint());
                        string rawTurn=JsonUtility.ToJson(turn);
                        var step=BoardPlayback.Build(turn.steps,board.Level).First(s=>s.created.Any(p=>p.id==power.id));
                        var view=new BoardPresentation{columns=board.Level.columns,rows=board.Level.rows};
                        view.Add(step,0);
                        float contact=match.removed.Where(r=>r.cause=="match").Min(r=>r.time);
                        int atlas=BoardPresentation.PowerAtlas(kind);
                        var before=view.Sample(step,step.before,contact-.001f,0);
                        Check(before.Single(d=>d.pieceId==power.id).bank=="body"&&!before.Any(d=>d.key=="StarCreate"),"Anchor tile stays until match contact: "+kind);
                        var atBirth=view.Sample(step,step.before,contact+.001f,0);
                        Check(atBirth.Single(d=>d.pieceId==power.id).key==BoardPresentation.CreationClip(atlas)&&atBirth.Any(d=>d.key=="StarCreate"),"Birth pose and star start together: "+kind);
                        var early=view.Sample(step,step.before,contact+.10f,0).Single(d=>d.pieceId==power.id);
                        var sprite=bank.Get(early);
                        var idle=bank.Get(new DrawSprite{bank="originalPower",atlas=atlas,key=BoardPresentation.Idle(atlas)});
                        Check(early.bank=="originalPower"&&early.atlas==atlas&&sprite&&idle&&sprite.texture==idle.texture,"Birth uses the approved gameplay atlas: "+kind);
                        Check(sprite.rect.width>=idle.rect.width*.5f&&sprite.rect.height>=idle.rect.height*.5f,"A recognizable birth silhouette is present within 100 ms: "+kind);
                        var starTail=view.Sample(step,step.before,contact+.29f,0);
                        var pos=starTail.Single(d=>d.pieceId==power.id);
                        var star=starTail.Single(d=>d.key=="StarCreate");
                        Check(star.alpha>0&&star.alpha<1&&star.x==pos.x&&star.y==pos.y,"The star fades while following the newborn: "+kind);
                        float birthWindow=kind==11||kind==16?.18f:.36f;
                        float stable=contact+birthWindow+.02f;
                        var settle=view.Sample(null,step.after,stable,0).Single(d=>d.pieceId==power.id);
                        Check(settle.key==BoardPresentation.Idle(atlas)&&Math.Abs(settle.age-.02f)<.001f,"Continuous idle handoff: "+kind);
                        Check(Enumerable.Range(1,30).Any(i=>{
                            float age=contact+i*.01f;
                            if(!step.motion.Any(m=>TileFall.Moving(m,age)))return false;
                            return view.Sample(step,step.before,age,0).Any(d=>d.bank=="animation"&&d.order==40&&d.alpha>0);
                        }),"Ordinary falling and debris overlap: "+kind);
                        Check(model==JsonUtility.ToJson(board.Checkpoint())&&rawTurn==JsonUtility.ToJson(turn),"Visual feedback leaves the solve and durable checkpoint intact: "+kind);
                        report.naturalRecipes++;
                        report.overlappingRefills++;
                    }
                    var starter=new Piece{id=1,x=2,y=3,family="power",power=4};
                    var ready=new BoardSnapshot{pieces=new[]{starter},goals=Array.Empty<Goal>()};
                    var startingView=new BoardPresentation();
                    startingView.RegisterPowerCreation(starter,0);
                    var startingPose=startingView.Sample(null,ready,.30f,0).Single(d=>d.pieceId==starter.id);
                    Check(startingPose.key=="Create"&&Math.Abs(startingPose.age-.30f)<.001f,"Direct starter retains its authored formation clock");
                    foreach(var (color,key) in new[]{(1,"Tile_Leaf_Break"),(2,"Tile_Heart_Break"),(4,"Tile_Sun_Break"),(5,"Tile_WaterDrop_Break")}){
                        var piece=new Piece{id=1,x=2,y=3,family="gem",color=color};
                        var before=new BoardSnapshot{pieces=new[]{piece},goals=Array.Empty<Goal>()};
                        var after=new BoardSnapshot{pieces=Array.Empty<Piece>(),goals=Array.Empty<Goal>()};
                        var step=new BoardStep{kind="match",before=before,after=after};
                        const float contact=.05f;
                        step.removed.Add(new Removed{piece=piece,cause="match",time=contact});
                        var view=new BoardPresentation{columns=9,rows=9};
                        view.Add(step,0);
                        Check(!view.Sample(step,before,contact-.001f,0).Any(d=>d.key==key),"No debris before tile contact: "+color);
                        var first=view.Sample(step,before,contact+.01f,0).Single(d=>d.key==key);
                        var last=view.Sample(null,after,contact+.54f,0).Single(d=>d.key==key);
                        var firstSprite=bank.Get(first);
                        var lastSprite=bank.Get(last);
                        Check(firstSprite&&lastSprite&&firstSprite.texture!=lastSprite.texture,"Original authored debris frames advance: "+color);
                        Check(last.y<first.y-.4f&&last.sx<first.sx&&last.alpha<first.alpha&&last.alpha>0,"Debris separates, falls and fades: "+color);
                        Check(!view.Sample(null,after,contact+.63f,0).Any(d=>d.key==key),"Bounded tile debris tail: "+color);
                        report.regularColors++;
                    }
                }
                report.status="PASS";
            }catch(Exception error){report.status="FAIL";report.error=error.ToString();Debug.LogException(error);}
            File.WriteAllText(Path.Combine(output,"NativeMatchFeedback.json"),JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status=="PASS"?0:1);
        }
    }
}
#endif
