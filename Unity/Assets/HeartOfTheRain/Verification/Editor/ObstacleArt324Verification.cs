#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class ObstacleArt324Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_OBSTACLE_ART324",error="";
            public bool bodiesBound,goalIconBound,resourcesLoad,crateStages,crateBurst,oldCrateAbsent,crateFragments,massCrateDebris,ghostBurst,emeraldShatter,violetPetals,safeUnlock,prefetched;
        }
        static void Need(bool condition,string message) {
            if(!condition)throw new InvalidOperationException(message);
        }
        static BoardSnapshot Snapshot(Piece piece) => new BoardSnapshot {
            pieces=piece==null?Array.Empty<Piece>():new[]{piece},goals=Array.Empty<Goal>()
        };
        static BoardPresentation View(M46Assets assets) {
            var view=new BoardPresentation{columns=9,rows=9};
            var crate=assets.debrisProfiles.First(p=>p.family=="crate");
            view.profiles.Add("crate",JsonUtility.FromJson<DebrisProfile>(crate.metadata.text));
            view.PrepareDebrisGeometry();
            return view;
        }
        static BoardStep CrateStep(int beforeHp,int afterHp) {
            var piece=new Piece{id=324,x=4,y=4,family="crate",hp=beforeHp};
            var step=new BoardStep{kind="match",duration=.8f,before=Snapshot(piece),
                after=Snapshot(afterHp>0?new Piece{id=324,x=4,y=4,family="crate",hp=afterHp}:null)};
            step.damage.Add(new Damage{id=324,x=4,y=4,family="crate",beforeHP=beforeHp,afterHP=afterHp,time=0});
            if(afterHp==0)step.removed.Add(new Removed{piece=piece.Copy(),time=0,cause="obstacle"});
            return step;
        }
        public static void Run() {
            var report=new Report();var output=Environment.GetEnvironmentVariable("HOTR_REVIEW324_OUTPUT");
            try {
                Need(!string.IsNullOrEmpty(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: report required");
                var assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");
                Need(assets!=null,"Active board asset missing");
                var names=new[]{"Crate_HP3","Crate_HP2","Crate_HP1","Crate_Burst","GhostBox_Burst","Emerald_Shatter","Amethyst_Shatter","GhostBox_Intact","Violet_Petals"};
                var fragments=new[]{"Crate_Fragment_Corner","Crate_Fragment_Emblem"};
                var keys=new[]{"crate_3","crate_2","crate_1","crateBurst324","ghostBoxBurst324","emeraldShatter324","amethystShatter324","ghostbox_1","violetPetals324"};
                report.bodiesBound=keys.Select((key,i)=>assets.bodies.Any(b=>b.key==key&&b.resource=="HOTR_Obstacles324/"+names[i])).All(v=>v);
                Need(report.bodiesBound,"Active board does not bind the new obstacle art");
                var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
                report.goalIconBound=ui!=null&&new[]{1,2,3}.All(hp=>
                    ui.Get("crate_"+hp)==AssetDatabase.LoadAssetAtPath<Sprite>(
                        "Assets/HeartOfTheRain/Gameplay/Art/Review324/Resources/HOTR_Obstacles324/Crate_HP"+hp+".png"));
                Need(report.goalIconBound,"HUD crate goal icon still shows the retired design");
                report.resourcesLoad=names.Concat(fragments).All(name=>Resources.Load<Texture2D>("HOTR_Obstacles324/"+name)!=null);
                Need(report.resourcesLoad,"Obstacle texture missing from Resources");
                var final=CrateStep(1,0);
                using(var bank=new M46AtlasBank(assets)) {
                    var mixed=Snapshot(new Piece{id=1,x=4,y=4,family="crate",hp=3});
                    var common=bank.CommonResources(mixed);
                    var required=bank.RequiredResources(new[]{final});
                    var emeraldCommon=bank.CommonResources(Snapshot(new Piece{id=2,x=5,y=5,family="emerald",hp=2,color=3}));
                    var violetCommon=bank.CommonResources(Snapshot(new Piece{id=3,x=3,y=3,family="violet",hp=2}));
                    report.prefetched=common.Contains("HOTR_Obstacles324/Crate_Burst")&&
                        required.Contains("HOTR_Obstacles324/Crate_Burst")&&
                        emeraldCommon.Contains("HOTR_Obstacles324/Emerald_Shatter")&&
                        emeraldCommon.Contains("HOTR_Obstacles324/Amethyst_Shatter")&&
                        violetCommon.Contains("HOTR_Obstacles324/Violet_Petals");
                    Need(report.prefetched,"Final crate burst is not prepared before playback");
                    report.crateFragments=fragments.All(name=>required.Contains("HOTR_Obstacles324/"+name))&&
                        !required.Any(path=>path.Contains("Fragments/Obstacles/Crate/"));
                    Need(report.crateFragments,"Final crate still preloads the retired wood fragments");
                }
                var split=CrateStep(3,2);var view=View(assets);view.Add(split,0);
                bool two=view.Sample(split,split.before,.15f,0).Any(d=>d.bank=="body"&&d.key=="crate_2");
                var nearlyBroken=CrateStep(2,1);view=View(assets);view.Add(nearlyBroken,0);
                bool one=view.Sample(nearlyBroken,nearlyBroken.before,.15f,0).Any(d=>d.bank=="body"&&d.key=="crate_1");
                report.crateStages=two&&one;Need(report.crateStages,"Crate damage does not advance through distinct art");
                view=View(assets);view.Add(final,0);
                var impact=view.Sample(final,final.before,.12f,0);
                var tail=view.Sample(final,final.before,.34f,0);
                report.crateBurst=impact.Any(d=>d.bank=="body"&&d.key=="crateBurst324"&&d.alpha>0)&&
                    tail.Any(d=>d.bank=="body"&&d.key=="crateBurst324"&&d.alpha>0)&&
                    !tail.Any(d=>d.bank=="body"&&d.key=="crate_1");
                report.oldCrateAbsent=!impact.Any(d=>d.bank=="animation"&&d.key=="Obstacle_Crate_Break");
                Need(report.crateBurst&&report.oldCrateAbsent,"Final crate still flashes old art or has no lingering break effect");
                var row=Enumerable.Range(0,9).Select(x=>new Piece{id=400+x,x=x,y=4,family="crate",hp=1}).ToArray();
                var rowHit=new BoardStep{kind="booster",duration=.9f,
                    before=new BoardSnapshot{pieces=row,goals=Array.Empty<Goal>()},after=Snapshot(null)};
                foreach(var crate in row)rowHit.damage.Add(new Damage{id=crate.id,x=crate.x,y=crate.y,family="crate",beforeHP=1,afterHP=0,time=0});
                view=View(assets);view.Add(rowHit,0);
                int fragmentsDrawn=view.Sample(rowHit,rowHit.before,.36f,0).Count(d=>d.bank=="obstacle"&&d.key.StartsWith("crate/Wood_Tumble_",StringComparison.Ordinal));
                report.massCrateDebris=fragmentsDrawn>0&&fragmentsDrawn<=27;
                Need(report.massCrateDebris,"Row-wide crate impact still floods the board with debris");
                var box=new Piece{id=325,x=5,y=5,family="ghostbox",hp=1};
                var release=new BoardStep{kind="power",duration=1.25f,before=Snapshot(box),after=Snapshot(null)};
                release.removed.Add(new Removed{piece=box.Copy(),time=.72f,cause="ghost_release"});
                view=new BoardPresentation{columns=9,rows=9};view.Add(release,0);
                var burst=view.Sample(release,release.before,.90f,0);
                var done=view.Sample(release,release.before,1.32f,0);
                report.ghostBurst=burst.Any(d=>d.bank=="body"&&d.key=="ghostBoxBurst324"&&d.alpha>0)&&
                    !done.Any(d=>d.bank=="body"&&d.key=="ghostBoxBurst324");
                Need(report.ghostBurst,"Spirit Box release burst is missing or persists after release");
                var jewel=new Piece{id=326,x=4,y=4,family="emerald",hp=2,color=3};
                var chip=new BoardStep{kind="power",duration=.8f,before=Snapshot(jewel),after=Snapshot(null)};
                chip.damage.Add(new Damage{id=326,x=4,y=4,family="emerald",beforeHP=2,afterHP=1,time=0});
                view=new BoardPresentation{columns=9,rows=9};view.Add(chip,0);
                report.emeraldShatter=view.Sample(chip,chip.before,.16f,0).Any(d=>d.bank=="body"&&d.key=="amethystShatter324"&&d.alpha>0)&&
                    !view.Sample(chip,chip.before,.60f,0).Any(d=>d.bank=="body"&&d.key=="amethystShatter324");
                Need(report.emeraldShatter,"Amethyst segment has no timed shatter");
                var flower=new Piece{id=328,x=2,y=2,family="violet",hp=2};
                var petalHit=new BoardStep{kind="match",duration=.8f,before=Snapshot(flower),
                    after=Snapshot(new Piece{id=328,x=2,y=2,family="violet",hp=1})};
                petalHit.damage.Add(new Damage{id=328,x=2,y=2,family="violet",beforeHP=2,afterHP=1,time=0});
                view=new BoardPresentation{columns=9,rows=9};view.Add(petalHit,0);
                report.violetPetals=view.Sample(petalHit,petalHit.before,.12f,0).Any(d=>d.bank=="body"&&d.key=="violetPetals324"&&d.alpha>0)&&
                    !view.Sample(petalHit,petalHit.before,.50f,0).Any(d=>d.bank=="body"&&d.key=="violetPetals324");
                Need(report.violetPetals,"Violet bellflower has no finite petal burst");
                var safe=new Piece{id=327,x=1,y=1,family="safe",hp=1,safeWidth=7};
                var opened=new BoardStep{kind="power",duration=.9f,before=Snapshot(safe),after=Snapshot(null)};
                opened.removed.Add(new Removed{piece=safe.Copy(),time=0,cause="safe_open"});
                view=new BoardPresentation{columns=9,rows=9};view.Add(opened,0);
                report.safeUnlock=view.Sample(opened,opened.before,.14f,0).Any(d=>d.bank=="body"&&d.key=="collectionGlint"&&d.order==42&&d.alpha>0)&&
                    !view.Sample(opened,opened.before,.60f,0).Any(d=>d.bank=="body"&&d.key=="collectionGlint"&&d.order==42);
                Need(report.safeUnlock,"Safe and vault have no timed unlock feedback");
                report.status="PASS_OBSTACLE_ART324";
            } catch(Exception error) {report.error=error.ToString();Debug.LogError(error);}
            finally {
                if(!string.IsNullOrEmpty(output)){
                    Directory.CreateDirectory(Path.GetDirectoryName(output));
                    File.WriteAllText(output,JsonUtility.ToJson(report,true)+"\n");
                }
                if(Application.isBatchMode)EditorApplication.Exit(report.status=="PASS_OBSTACLE_ART324"?0:1);
            }
        }
    }
}
#endif
