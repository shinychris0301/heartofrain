#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class ObstacleArt325Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_OBSTACLE_ART325",error="";
            public bool artBound,hudBound,resourcesLoad,damageStages,crateBurst,crateFragments,ghostOpen,ghostFlight,ghostBurst,prefetched;
            public float intactCoverage,damagedCoverage,nearDestroyedCoverage;
            public float plainStrapCoverage,singleStrapCoverage,crossStrapCoverage;
        }
        static void Need(bool condition,string message) {if(!condition)throw new InvalidOperationException(message);}
        static BoardSnapshot Snapshot(params Piece[] pieces) => new BoardSnapshot {pieces=pieces,goals=Array.Empty<Goal>()};
        static BoardPresentation View(M46Assets assets) {
            var view=new BoardPresentation{columns=9,rows=9};
            var crate=assets.debrisProfiles.First(p=>p.family=="crate");
            view.profiles.Add("crate",JsonUtility.FromJson<DebrisProfile>(crate.metadata.text));
            view.PrepareDebrisGeometry();
            return view;
        }
        static BoardStep CrateStep(int before,int after) {
            var piece=new Piece{id=325,x=4,y=4,family="crate",hp=before};
            var step=new BoardStep{kind="match",duration=.8f,before=Snapshot(piece),
                after=after>0?Snapshot(new Piece{id=325,x=4,y=4,family="crate",hp=after}):Snapshot()};
            step.damage.Add(new Damage{id=325,x=4,y=4,family="crate",beforeHP=before,afterHP=after,time=0});
            if(after==0)step.removed.Add(new Removed{piece=piece.Copy(),time=0,cause="obstacle"});
            return step;
        }
        static float OpaqueCoverage(string name) {
            var path="Assets/HeartOfTheRain/Gameplay/Art/Review325/Resources/HOTR_Obstacles325/"+name+".png";
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try {
                Need(ImageConversion.LoadImage(texture,File.ReadAllBytes(path)),"Could not decode "+name);
                var pixels=texture.GetPixels32();int opaque=0;
                for(int i=0;i<pixels.Length;i++)if(pixels[i].a>=128)opaque++;
                return (float)opaque/pixels.Length;
            } finally {UnityEngine.Object.DestroyImmediate(texture);}
        }
        static float StrapCoverage(string name) {
            var path="Assets/HeartOfTheRain/Gameplay/Art/Review325/Resources/HOTR_Obstacles325/"+name+".png";
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try {
                Need(ImageConversion.LoadImage(texture,File.ReadAllBytes(path)),"Could not decode "+name);
                var pixels=texture.GetPixels32();int slate=0;
                foreach(var p in pixels)if(p.a>=128&&p.b>p.r*1.15f&&p.b>p.g*1.05f)slate++;
                return (float)slate/pixels.Length;
            } finally {UnityEngine.Object.DestroyImmediate(texture);}
        }
        public static void Run() {
            var report=new Report();var output=Environment.GetEnvironmentVariable("HOTR_REVIEW325_OUTPUT");
            try {
                Need(!string.IsNullOrEmpty(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: report required");
                var assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");
                Need(assets!=null,"Active board asset missing");
                var bindings=new[]{
                    new[]{"crate_3","Crate_HP3"},new[]{"crate_2","Crate_HP2"},new[]{"crate_1","Crate_HP1"},
                    new[]{"crateBurst325","Crate_Burst"},new[]{"ghostbox_1","GhostBox_Intact"},
                    new[]{"ghostbox_open","GhostBox_Burst"},new[]{"ghostBoxBurst325","GhostBox_Burst"},
                    new[]{"ghostSpirit325","GhostSpirit"}
                };
                report.artBound=bindings.All(pair=>assets.bodies.Any(b=>b.key==pair[0]&&b.resource=="HOTR_Obstacles325/"+pair[1]));
                Need(report.artBound,"Active obstacle sprites are not bound to Review325");
                var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
                report.hudBound=ui!=null&&new[]{1,2,3}.All(hp=>ui.Get("crate_"+hp)==AssetDatabase.LoadAssetAtPath<Sprite>(
                    "Assets/HeartOfTheRain/Gameplay/Art/Review325/Resources/HOTR_Obstacles325/Crate_HP"+hp+".png"));
                Need(report.hudBound,"HUD crate stages differ from board stages");
                report.resourcesLoad=bindings.Select(p=>p[1]).Concat(new[]{"Crate_Fragment","Crate_StrapFragment"}).Distinct()
                    .All(name=>Resources.Load<Texture2D>("HOTR_Obstacles325/"+name)!=null);
                Need(report.resourcesLoad,"A Review325 texture is missing from Resources");
                report.intactCoverage=OpaqueCoverage("Crate_HP3");
                report.damagedCoverage=OpaqueCoverage("Crate_HP2");
                report.nearDestroyedCoverage=OpaqueCoverage("Crate_HP1");
                report.crossStrapCoverage=StrapCoverage("Crate_HP3");
                report.singleStrapCoverage=StrapCoverage("Crate_HP2");
                report.plainStrapCoverage=StrapCoverage("Crate_HP1");
                // HP1 is a full wooden crate, not an empty shell. Each hit
                // removes a broad metal band, making HP3/2/1 distinct at cell size.
                report.damageStages=report.nearDestroyedCoverage>.6f&&
                    report.damagedCoverage>.6f&&report.intactCoverage>.6f&&
                    report.crossStrapCoverage>report.singleStrapCoverage+.08f&&
                    report.singleStrapCoverage>report.plainStrapCoverage+.08f;
                Need(report.damageStages,"Crate strap stages are not distinct or the plain crate is hollow");
                var final=CrateStep(1,0);
                var first=CrateStep(3,2);
                using(var bank=new M46AtlasBank(assets)) {
                    var common=bank.CommonResources(Snapshot(new Piece{id=1,x=4,y=4,family="crate",hp=3},
                        new Piece{id=2,x=5,y=5,family="ghostbox",hp=1}));
                    var required=bank.RequiredResources(new[]{final,first});
                    report.prefetched=common.Contains("HOTR_Obstacles325/Crate_Burst")&&
                        common.Contains("HOTR_Obstacles325/GhostSpirit")&&
                        common.Contains("HOTR_Obstacles325/GhostBox_Burst")&&
                        required.Contains("HOTR_Obstacles325/Crate_Burst");
                    Need(report.prefetched,"New art is not prefetched before playback");
                    report.crateFragments=required.Contains("HOTR_Obstacles325/Crate_Fragment")&&
                        required.Contains("HOTR_Obstacles325/Crate_StrapFragment")&&
                        !required.Any(p=>p.Contains("HOTR_Obstacles324/Crate_Fragment"));
                    Need(report.crateFragments,"Old crate fragments remain in active playback");
                }
                var stage2=CrateStep(3,2);var view=View(assets);view.Add(stage2,0);
                bool two=view.Sample(stage2,stage2.before,.15f,0).Any(d=>d.bank=="body"&&d.key=="crate_2");
                bool metalDebris=view.Sample(stage2,stage2.before,.36f,0).Any(d=>d.bank=="obstacle"&&d.key.StartsWith("crate/Strap_Tumble_",StringComparison.Ordinal));
                var stage1=CrateStep(2,1);view=View(assets);view.Add(stage1,0);
                bool one=view.Sample(stage1,stage1.before,.15f,0).Any(d=>d.bank=="body"&&d.key=="crate_1");
                Need(two&&one&&metalDebris,"Crate stage playback does not advance or shed its strap");
                view=View(assets);view.Add(final,0);
                var impact=view.Sample(final,final.before,.12f,0);
                var tail=view.Sample(final,final.before,.34f,0);
                report.crateBurst=impact.Any(d=>d.bank=="body"&&d.key=="crateBurst325"&&d.alpha>0)&&
                    tail.Any(d=>d.bank=="body"&&d.key=="crateBurst325"&&d.alpha>0)&&
                    !impact.Any(d=>d.bank=="animation"&&d.key=="Obstacle_Crate_Break");
                Need(report.crateBurst,"Old crate break frame or missing burst");
                var box=new Piece{id=326,x=5,y=5,family="ghostbox",hp=1};
                var hit=new BoardStep{kind="power",duration=.95f,before=Snapshot(box),after=Snapshot(box.Copy())};
                hit.damage.Add(new Damage{id=box.id,x=box.x,y=box.y,family="ghostbox",beforeHP=1,afterHP=1,time=0});
                hit.collections.Add(new GoalCollection{family="ghost",x=box.x,y=box.y,launch=.06f,arrival=.72f});
                view=View(assets);view.Add(hit,0);
                var rising=view.Sample(hit,hit.before,.22f,0).ToArray();
                report.ghostOpen=rising.Any(d=>d.bank=="body"&&d.key=="ghostbox_open")&&
                    view.Sample(hit,hit.before,.7f,0).Any(d=>d.bank=="body"&&d.key=="ghostbox_1");
                Need(report.ghostOpen,"Spirit Box does not open and close around a release");
                report.ghostFlight=rising.Any(d=>d.bank=="body"&&d.key=="ghostSpirit325"&&d.sx>.7f)&&
                    !rising.Any(d=>d.bank=="body"&&d.key=="waterSpirit");
                Need(report.ghostFlight,"Released ghost is still the small bottle sprite");
                hit.removed.Add(new Removed{piece=box.Copy(),time=.72f,cause="ghost_release"});
                view=View(assets);view.Add(hit,0);
                report.ghostBurst=view.Sample(hit,hit.before,.9f,0).Any(d=>d.bank=="body"&&d.key=="ghostBoxBurst325"&&d.alpha>0)&&
                    !view.Sample(hit,hit.before,1.32f,0).Any(d=>d.bank=="body"&&d.key=="ghostBoxBurst325");
                Need(report.ghostBurst,"Spirit Box break is missing or persists");
                report.status="PASS_OBSTACLE_ART325";
            } catch(Exception error) {report.error=error.ToString();Debug.LogError(error);}
            finally {
                if(!string.IsNullOrEmpty(output)) {Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllText(output,JsonUtility.ToJson(report,true)+"\n");}
                if(Application.isBatchMode)EditorApplication.Exit(report.status=="PASS_OBSTACLE_ART325"?0:1);
            }
        }
    }
}
#endif
