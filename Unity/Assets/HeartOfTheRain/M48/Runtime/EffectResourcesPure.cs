using System;
using System.Collections.Generic;
using System.Linq;
using HeartOfTheRain.M46;
namespace HeartOfTheRain.M48 {
    // Describes dependencies before playback. Tests compare this with the actual sampled draws.
    public sealed class EffectResources {
        public readonly HashSet<int> powers=new HashSet<int>();
        // Board powers and the lane tools' Rocket clips use authored M48 atlas pages.
        public readonly HashSet<int> originalPowers=new HashSet<int>();
        public readonly HashSet<string> bodies=new HashSet<string>(),obstacleFamilies=new HashSet<string>();
        public static IEnumerable<int> BoosterEffectAtlases(BoosterKind kind){yield return 0;yield return 1;yield return 12;yield return 20;if(kind==BoosterKind.Atlas)yield return 21;}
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
                    if(p.family=="power"){n.powers.Add(powerAtlas(p.power));n.originalPowers.Add(powerAtlas(p.power));}else n.bodies.Add(bodyKey(p));
                    if(p.family=="crystal")n.obstacleFamilies.Add("crystal");
                }
                if(s.removed.Any(r=>r.piece.family=="gem")){n.powers.UnionWith(new[]{2,3,4,12});}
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
                // Most refills contain no jar. Check the few jar occupants first,
                // instead of scanning the entire snapshot for every moving gem.
                if(s.kind=="deliver"||s.before.pieces.Any(p=>p.family=="pail"&&s.motion.Any(m=>m.id==p.id)))n.obstacleFamilies.Add("pail");
                if(s.powerPlan!=null){foreach(var e in s.powerPlan.effects??new ReviewFx[0]){n.powers.Add(e.atlas);n.originalPowers.Add(e.atlas);}foreach(var p in s.powerPlan.powers??new ReviewPower[0]){n.powers.Add(p.atlas);n.originalPowers.Add(p.atlas);}if((s.powerPlan.beams?.Length??0)>0){n.powers.Add(20);n.originalPowers.Add(20);}}
                if(s.booster!=null){
                    var kind=s.booster.kind;
                    n.powers.UnionWith(BoosterEffectAtlases(kind));
                    n.bodies.Add("booster"+kind);
                    if(kind==BoosterKind.Axe||kind==BoosterKind.Ram){
                        n.originalPowers.Add(BoosterTimeline.RocketWakeAtlas);
                        n.originalPowers.Add(BoosterTimeline.RocketSparkAtlas);
                    }
                }
            }return n;
        }
    }
}
