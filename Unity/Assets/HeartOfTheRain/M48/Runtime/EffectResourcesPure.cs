using System;
using System.Collections.Generic;
using System.Linq;
using HeartOfTheRain.M46;
namespace HeartOfTheRain.M48 {
    // Describes dependencies before playback. Tests compare this with the actual sampled draws.
    public sealed class EffectResources {
        public readonly HashSet<int> powers=new HashSet<int>();
        // The restored power animations use the authored M48 atlas pages.
        public readonly HashSet<int> originalPowers=new HashSet<int>();
        public readonly HashSet<string> bodies=new HashSet<string>(),obstacleFamilies=new HashSet<string>();
        public static EffectResources ForSteps(IEnumerable<BoardStep> steps)
            =>ForSteps(steps,BoardPresentation.BodyKey,BoardPresentation.PowerAtlas);
        // Detached callers supply worker-owned pure resolvers rather than
        // mutating BoardPresentation's main-thread key caches.
        public static EffectResources ForSteps(IEnumerable<BoardStep> steps,Func<Piece,string> bodyKey,Func<int,int> powerAtlas){
            if(bodyKey==null)throw new ArgumentNullException(nameof(bodyKey));
            if(powerAtlas==null)throw new ArgumentNullException(nameof(powerAtlas));
            var n=new EffectResources();
            foreach(var s in steps){
                foreach(var p in s.before.pieces.Concat(s.after.pieces)){
                    if(p.family=="power"){
                        int atlas=powerAtlas(p.power);n.powers.Add(atlas);n.originalPowers.Add(atlas);
                        var refresh=GameplayRefreshArt.IdleBody(atlas);
                        if(refresh!=null)n.bodies.Add(refresh);
                    }else n.bodies.Add(bodyKey(p));
                    if(p.family=="crystal")n.obstacleFamilies.Add("crystal");
                }
                if(s.removed.Any(r=>r.piece.family=="gem"))n.powers.UnionWith(new[]{2,3,4,12});
                if(s.created.Count>0)n.powers.Add(12);
                if(s.created.Any(p=>p.family=="power"))n.originalPowers.Add(12);
                foreach(var d in s.damage){
                    n.obstacleFamilies.Add(d.family);
                    if(d.family=="pod"||d.family=="cabinet")for(int hp=Math.Max(1,d.afterHP);hp<=d.beforeHP;hp++)n.bodies.Add(d.family+"_"+hp);
                    if(d.family=="crate"&&d.beforeHP==1)n.bodies.Add("crateBurst325");
                    if(d.family=="emerald"){n.bodies.Add("emeraldShatter324");n.bodies.Add("amethystShatter324");}
                    if(d.family=="ghostbox")n.bodies.Add("ghostbox_open");
                }
                if(s.damage.Any(d=>d.family=="egg")){
                    n.bodies.Add("eggCracked");n.bodies.Add("collectionGlint");
                    n.bodies.UnionWith(BoardPresentation.EggShellKeys);
                }
                if(s.removed.Any(r=>r.cause=="ghost_release"))n.bodies.Add("ghostBoxBurst325");
                if(s.removed.Any(r=>r.cause=="safe_open"))n.bodies.Add("collectionGlint");
                if(s.collections.Count>0){n.bodies.Add("collectionGlint");foreach(var c in s.collections)n.bodies.Add(c.family=="ghost"?"ghostSpirit325":c.family=="pod"?"waterSpirit":"rainlight");}
                if(s.laserInterceptions.Count>0)n.bodies.Add("collectionGlint");
                if(s.kind=="grow")n.obstacleFamilies.Add("moss");
                if(s.kind=="orbRocketMerge")n.originalPowers.Add(22);
                // Most refills contain no jar. Check the few jar occupants first,
                // instead of scanning the entire snapshot for every moving gem.
                if(s.kind=="deliver"||s.before.pieces.Any(p=>p.family=="pail"&&s.motion.Any(m=>m.id==p.id)))n.obstacleFamilies.Add("pail");
                if(s.powerPlan!=null){
                    foreach(var e in s.powerPlan.effects??Array.Empty<ReviewFx>()){
                        n.powers.Add(e.atlas);n.originalPowers.Add(e.atlas);
                        var key=GameplayRefreshArt.IdleBody(e.atlas);if(key!=null)n.bodies.Add(key);
                    }
                    foreach(var p in s.powerPlan.powers??Array.Empty<ReviewPower>()){n.powers.Add(p.atlas);n.originalPowers.Add(p.atlas);}
                    if((s.powerPlan.beams?.Length??0)>0){n.powers.Add(20);n.originalPowers.Add(20);}
                }
                if(s.booster!=null){
                    var kind=s.booster.kind;
                    n.bodies.Add("booster"+kind);
                    n.bodies.UnionWith(new[]{GameplayRefreshArt.LightBeam,GameplayRefreshArt.LightRing,GameplayRefreshArt.SoftLight,GameplayRefreshArt.Spark});
                    if(kind==BoosterKind.Atlas)n.bodies.Add(BoosterTimeline.AtlasPages);
                    if(kind==BoosterKind.Axe||kind==BoosterKind.Ram)n.bodies.Add(BoosterTimeline.Selection);
                }
            }return n;
        }
    }
}
