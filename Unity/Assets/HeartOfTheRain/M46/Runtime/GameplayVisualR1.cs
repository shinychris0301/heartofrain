using System;
using System.Collections.Generic;

namespace HeartOfTheRain.M46 {
    // Resolves every live legacy effect-bank lookup to approved R2/R1 artwork.
    // The board model, effect positions, timings and masks remain unchanged.
    public static class GameplayVisualR1 {
        internal const string Root="HOTR_AnimationR1/";
        public struct Spec {
            public string bodyKey,resource,clip;
            public float canvasCells;
            public bool loop;
            public static Spec Body(string key)=>new Spec{bodyKey=key};
            public static Spec Image(string path)=>new Spec{resource=Root+path,canvasCells=CanvasCellsForPath(Root+path)};
            public static Spec Frames(string name,float cells,bool repeat=false)=>new Spec{clip=name,canvasCells=cells,loop=repeat};
        }
        static readonly Dictionary<string,string[]> frames=new Dictionary<string,string[]>(StringComparer.Ordinal);
        static readonly Dictionary<string,Spec> obstacleSpecs=new Dictionary<string,Spec>(StringComparer.Ordinal);
        static readonly Dictionary<string,string[]> fragments=new Dictionary<string,string[]>(StringComparer.Ordinal);
        static string[] Paths(string clip){
            string[] paths;
            lock(frames){
                if(frames.TryGetValue(clip,out paths))return paths;
                paths=new string[10];for(int i=0;i<10;i++)paths[i]=Root+"Frames/"+clip+"/"+i.ToString("00");
                frames.Add(clip,paths);return paths;
            }
        }
        public static string FramePath(string clip,int index)=>Paths(clip)[Math.Max(0,Math.Min(9,index))];
        internal static void AddFrames(ISet<string> paths,string clip){foreach(var path in Paths(clip))paths.Add(path);}
        internal static void AddResource(ISet<string> paths,Spec spec){
            if(spec.clip!=null)AddFrames(paths,spec.clip);
            else if(spec.resource!=null)paths.Add(spec.resource);
        }
        public static float CanvasCellsForPath(string path){
            if(path.Contains("/Fragments/"))return .32f;
            if(path.EndsWith("/Effects/BombBurst",StringComparison.Ordinal))return 1.5f;
            if(path.EndsWith("/Effects/RocketPlume",StringComparison.Ordinal))return 1.4f;
            if(path.EndsWith("/Effects/TargetBeam",StringComparison.Ordinal)||path.EndsWith("/Effects/SeekerWake",StringComparison.Ordinal))return 1.35f;
            if(path.EndsWith("/Effects/TileStar",StringComparison.Ordinal))return 1.25f;
            if(path.Contains("/Effects/"))return 1.3f;
            if(path.Contains("/Frames/Tile_"))return 2f;
            if(path.Contains("/Frames/Obstacle_Cabinet_"))return 3f;
            if(path.Contains("/Frames/Obstacle_Pail_"))return 1.7f;
            if(path.Contains("/Frames/Obstacle_"))return 1.55f;
            if(path.Contains("/Frames/Power_RainSeeker_"))return 2.2f;
            if(path.Contains("/Frames/Power_GoldenSeeker_"))return 2.7f;
            if(path.Contains("/Frames/Power_BombRocket_"))return 2.4f;
            if(path.Contains("/Frames/Power_DoubleBomb_"))return 2.6f;
            if(path.Contains("/Frames/Power_Bomb_Detonate"))return 2.5f;
            if(path.Contains("/Frames/Power_Bomb_Idle"))return 1.75f;
            if(path.Contains("/Frames/Power_Rocket_V_")||path.Contains("/Frames/Power_Rocket_Idle"))return 1.75f;
            return 2f;
        }
        internal static string ObstacleBreakClip(string family){switch(family){
            case "crate":return "Obstacle_Crate_Break";
            case "moss":return "Obstacle_Moss_Break";
            case "stone":return "Obstacle_Stone_Break";
            case "case":return "Obstacle_Case_Break";
            case "gate":return "Obstacle_Gate_Break";
            case "crystal":return "Obstacle_Crystal_TopHit";
            case "pod":return "Obstacle_Pod_Release";
            case "cabinet":return "Obstacle_Cabinet_FinalClear";
            case "pail":return "Obstacle_Pail_Deliver";
            default:return null;
        }}
        internal static string TileBreakClip(int color){switch(color){
            case 0:return "Tile_Lantern_Break";case 1:return "Tile_Leaf_Break";
            case 2:return "Tile_Heart_Break";case 3:return "Tile_Amethyst_Break";
            case 4:return "Tile_Sun_Break";case 5:return "Tile_WaterDrop_Break";
            default:return null;
        }}
        static Spec Power(int atlas,string key){
            switch(atlas){
                case 6:
                    if(key=="Detonate")return Spec.Frames("Power_Bomb_Detonate",2.5f);
                    if(key=="Create")return Spec.Frames("Power_Bomb_Idle",1.75f);
                    return Spec.Body("powerIdle21");
                case 9:
                    if(key=="Flight")return Spec.Frames("Power_Rocket_H_Activate",2f);
                    return Spec.Body("powerIdle4");
                case 10:
                    if(key=="Flight")return Spec.Frames("Power_Rocket_V_Activate",1.75f);
                    if(key=="Create")return Spec.Frames("Power_Rocket_Idle",1.75f);
                    return Spec.Body("powerIdle5");
                case 7: case 15:
                    if(key.IndexOf("Merge",StringComparison.Ordinal)>=0)return Spec.Frames("Power_DoubleBomb_Merge",2.6f);
                    return Spec.Body("powerIdle21");
                case 8: case 13:
                    if(key.IndexOf("Merge",StringComparison.Ordinal)>=0)return Spec.Frames("Power_BombRocket_Merge",2.4f);
                    return Spec.Body("powerIdle21");
                case 17:return Spec.Body("powerIdle4");
                case 19:
                    if(key=="OR_Channel"||key=="OR_Release")return Spec.Frames("Power_RainbowOrb_Target",2f);
                    if(key=="OR_Charge")return Spec.Frames("Power_SuperOrb_Charge",2f);
                    return Spec.Body("powerIdle7");
                case 22: case 24:return Spec.Body("powerIdle7");
                case 26:
                    if(key=="DO_Charge"||key=="DO_Channel"||key=="DO_Release")return Spec.Frames("Power_SuperOrb_Charge",2f);
                    return Spec.Body("powerIdle7");
                case 29: case 31: case 32: case 34: case 36:
                    if(key.IndexOf("Flight",StringComparison.Ordinal)>=0||key=="RS_Dive"||key.EndsWith("Deploy",StringComparison.Ordinal))
                        return Spec.Frames("Power_RainSeeker_Flight",2.2f);
                    if(key=="RS_Shadow")return Spec.Image("Effects/SeekerWake");
                    return Spec.Body("powerIdle11");
                case 38:return Spec.Body("powerIdle7");
                case 40:
                    if(key=="GS_Shadow")return Spec.Image("Effects/SeekerWake");
                    // The supplied Golden flight frame contains two seekers;
                    // an individual projectile must remain one Golden seeker.
                    return Spec.Body("powerIdle16");
                case 41:
                    if(key=="GS_Duplicate")return Spec.Frames("Power_GoldenSeeker_DualFlight",2.7f);
                    return Spec.Image("Effects/TileStar");
                case 0: case 14: case 16: case 25: case 28:return Spec.Image("Effects/BombBurst");
                case 1: case 18: case 33:return Spec.Image("Effects/RocketPlume");
                case 20: case 23: case 39:return Spec.Image("Effects/TargetBeam");
                case 30: case 35: case 37:return Spec.Image("Effects/SeekerWake");
                case 5: case 11:return Spec.Image("Effects/ObstacleFlash");
                default:return Spec.Image("Effects/TileStar");
            }
        }
        static string FamilyTitle(string family){switch(family){
            case "crate":return "Crate";case "moss":return "Moss";case "stone":return "Stone";
            case "case":return "Case";case "gate":return "Gate";case "crystal":return "Crystal";
            case "pod":return "Pod";default:return null;
        }}
        internal static int FragmentCount(string family){switch(family){
            case "crate":case "stone":case "crystal":return 6;
            case "moss":return 7;case "case":return 5;case "gate":case "pod":return 8;case "laser":return 6;
            default:return 0;
        }}
        internal static string FragmentPath(string family,int index){
            int count=FragmentCount(family);if(count==0)return null;
            // The plain final crate sheds wood. Reinforcing straps shed metal
            // while the crate remains, so each hit matches the visible stage.
            if(family=="crate")return "HOTR_Obstacles325/Crate_Fragment";
            if(family=="laser")return "HOTR_Laser342/Laser_Fragment";
            string[] paths;
            lock(fragments){
                if(!fragments.TryGetValue(family,out paths)){
                    paths=new string[count];
                    for(int i=0;i<count;i++)paths[i]=Root+"Fragments/Obstacles/"+FamilyTitle(family)+"/part_"+(i+1).ToString("00");
                    fragments.Add(family,paths);
                }
            }
            return paths[index%count];
        }
        // The live command planner can run on a worker. This helper contains
        // only immutable snapshot data and guarded path caches; no Unity load.
        internal static void AddStepResources(ISet<string> needed,IEnumerable<BoardStep> steps){
            foreach(var step in steps){
                if(step.turtleRoll!=null&&step.turtleRoll.actorId>0){
                    needed.Add(M46AtlasBank.TurtleIdlePath);
                    needed.Add(M46AtlasBank.TurtleRetractPath);
                    needed.Add(M46AtlasBank.TurtleShellPath);
                }
                if(step.booster!=null)AddBoosterResources(needed,step.booster.kind);
                foreach(var removed in step.removed){
                    if(removed.piece.family=="gem"&&(removed.cause=="match"||removed.cause=="power")){
                        string clip=TileBreakClip(removed.piece.color);
                        if(clip!=null)AddFrames(needed,clip);
                    }
                    if(removed.cause=="delivery")AddFrames(needed,"Obstacle_Pail_Deliver");
                }
                foreach(var damage in step.damage){
                    // Crates use the matching wood burst body.
                    // Do not preload the retired clip whose first frame shows
                    // the previous crate design during the impact.
                    string clip=damage.family=="crate"?null:ObstacleBreakClip(damage.family);
                    if(clip!=null)AddFrames(needed,clip);
                    needed.Add(Root+"Effects/ObstacleFlash");
                    for(int i=0;i<FragmentCount(damage.family);i++){
                        string fragment=damage.family=="crate"&&damage.beforeHP>1
                            ?"HOTR_Obstacles325/Crate_StrapFragment":FragmentPath(damage.family,i);
                        if(fragment!=null)needed.Add(fragment);
                    }
                    if(damage.family=="cabinet")AddFrames(needed,"Obstacle_Cabinet_Open");
                }
                foreach(var collection in step.collections)if(collection.family=="rainlight")AddFrames(needed,"Obstacle_Rainlight_Collect");
            }
        }
        // These clips are emitted by BoosterTimeline. Board power-up clips are
        // intentionally excluded: their original atlas pages are prefetched separately.
        static readonly DrawSprite[] ToolEffectDraws={
            new DrawSprite{bank="power",atlas=0,key="Flash"},new DrawSprite{bank="power",atlas=0,key="Rays"},
            new DrawSprite{bank="power",atlas=1,key="Contact"},
            new DrawSprite{bank="power",atlas=12,key="StarBurst"},new DrawSprite{bank="power",atlas=12,key="StarHit1"},
            new DrawSprite{bank="power",atlas=12,key="StarTrail"},new DrawSprite{bank="power",atlas=12,key="StarCreate"},
            new DrawSprite{bank="power",atlas=12,key="StarHit2"},new DrawSprite{bank="power",atlas=5,key="Shockwave"},
            new DrawSprite{bank="power",atlas=20,key="OR_Link"},
        };
        static readonly DrawSprite[] AtlasEffectDraws={
            new DrawSprite{bank="power",atlas=21,key="OR_Orbit"},new DrawSprite{bank="power",atlas=21,key="OR_SpinStars"},
        };
        internal static void AddBoosterResources(ISet<string> needed,BoosterKind kind){
            foreach(var draw in ToolEffectDraws){Spec spec;if(TryResolve(draw,out spec))AddResource(needed,spec);}
            if(kind==BoosterKind.Atlas)foreach(var draw in AtlasEffectDraws){Spec spec;if(TryResolve(draw,out spec))AddResource(needed,spec);}
        }
        static Spec Obstacle(string key){
            int slash=key.IndexOf('/');if(slash<=0)return Spec.Image("Effects/ObstacleFlash");
            string family=key.Substring(0,slash),name=key.Substring(slash+1);
            if(family=="crate"&&name.StartsWith("Strap_Tumble_",StringComparison.Ordinal))
                return new Spec{resource="HOTR_Obstacles325/Crate_StrapFragment",canvasCells=.32f};
            if(name.IndexOf("Tumble_",StringComparison.Ordinal)>=0){
                int start=name.LastIndexOf('_')+1,index;
                if(int.TryParse(name.Substring(start),out index)){
                    string path=FragmentPath(family,index);
                    if(path!=null)return new Spec{resource=path,canvasCells=.32f};
                }
            }
            if(family=="crystal"&&name.StartsWith("Crystal_Pulse_",StringComparison.Ordinal))
                return Spec.Body(name.EndsWith("Base",StringComparison.Ordinal)?"crystalBase":name.EndsWith("Top",StringComparison.Ordinal)?"crystalTop":"crystalMiddle");
            if(family=="cabinet"){
                if(name=="Cabinet_Open")return Spec.Frames("Obstacle_Cabinet_Open",3f);
                if(name=="Cabinet_Clear")return Spec.Frames("Obstacle_Cabinet_FinalClear",3f);
            }
            if(family=="pail"){
                if(name=="Pail_Collect")return Spec.Frames("Obstacle_Pail_Deliver",1.7f);
                if(name=="Pail_Collection_FX")return Spec.Image("Effects/SeekerWake");
                if(name=="Pail_Landing_Splash"||name=="Pail_Impact")return Spec.Image("Effects/ObstacleFlash");
                return Spec.Body("pail_Full");
            }
            if(family=="moss"&&name=="Overgrowth_Grow")return Spec.Body("moss_1");
            if(family=="pod"&&name=="Spirit_Idle")return Spec.Body("waterSpirit");
            if(name.IndexOf("_Reject_",StringComparison.Ordinal)>=0){
                int hp;
                if(int.TryParse(name.Substring(name.LastIndexOf('_')+1),out hp))return Spec.Body(family+"_"+Math.Max(1,hp));
            }
            if(name.IndexOf("_Hit_",StringComparison.Ordinal)>=0||name.IndexOf("_Reject_",StringComparison.Ordinal)>=0){
                int hp;
                if(int.TryParse(name.Substring(name.LastIndexOf('_')+1),out hp)){
                    if(hp<=1){string clip=ObstacleBreakClip(family);if(clip!=null)return Spec.Frames(clip,family=="cabinet"?3f:1.55f);}
                    return Spec.Body(family+"_"+Math.Max(1,hp-1));
                }
            }
            return Spec.Image("Effects/ObstacleFlash");
        }
        public static bool TryResolve(DrawSprite draw,out Spec spec){
            if(draw.bank=="power"){spec=Power(draw.atlas,draw.key);return true;}
            if(draw.bank=="obstacle"){
                if(!obstacleSpecs.TryGetValue(draw.key,out spec)){
                    spec=Obstacle(draw.key);obstacleSpecs.Add(draw.key,spec);
                }
                return true;
            }
            if(draw.bank=="animation"){
                string name=draw.key;
                spec=Spec.Frames(name,name.StartsWith("Tile_",StringComparison.Ordinal)?2f:name.StartsWith("Obstacle_Cabinet_",StringComparison.Ordinal)?3f:name.StartsWith("Obstacle_Pail_",StringComparison.Ordinal)?1.7f:1.55f);
                return true;
            }
            spec=default(Spec);return false;
        }
        internal static string ResourceFor(DrawSprite draw,Spec spec){
            if(spec.clip==null)return spec.resource;
            float age=Math.Max(0,draw.age);
            int index=draw.visualDuration>0?(int)(age/draw.visualDuration*10):(int)(age*20);
            if(spec.loop)index%=10;
            return FramePath(spec.clip,index);
        }
    }
}
