#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.App.Profile;

namespace HeartOfTheRain.Verification {
    public static class VersionedLevel117Verification {
        [Serializable] sealed class Report {public string status,error="",scope="Editor model and temporary in-memory profile; no Android or hosted replay verification";public int checks,levels;}
        public static void Run(){
            var report=new Report();
            void Check(bool value,string message){report.checks++;if(!value)throw new Exception(message);}
            void Reject(Action action,string message){bool rejected=false;try{action();}catch(InvalidOperationException){rejected=true;}Check(rejected,message);}
            try{
                var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
                var fake=ScriptableObject.CreateInstance<M46Assets>();fake.levels=(TextAsset[])ui.boards.levels.Clone();
                for(int n=1;n<=50;n++){
                    var old=Resources.Load<TextAsset>("HOTR_LegacyLevels117/C01_L"+n.ToString("D3"));
                    Check(old!=null,"Archive exists L"+n);
                    string disk=File.ReadAllText("Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels117/C01_L"+n.ToString("D3")+".json");
                    Check(old.text==disk,"Unity text matches archived UTF8 text L"+n);
                    var current=fake.levels[n-1];var different=new TextAsset(current.text+"\n ");fake.levels[n-1]=different;
                    var legacy=VersionedLevel117.Resolve(fake,n,ProfileJson.Hash(old.text));var active=VersionedLevel117.Resolve(fake,n,ProfileJson.Hash(different.text));
                    Check(JsonUtility.ToJson(legacy)==JsonUtility.ToJson(JsonUtility.FromJson<LevelData>(old.text)),"Hash selects legacy L"+n);
                    Check(JsonUtility.ToJson(active)==JsonUtility.ToJson(JsonUtility.FromJson<LevelData>(different.text)),"Hash selects active L"+n);
                    var graphics=VersionedLevel117.ResolveGraphics(fake,n,ProfileJson.Hash(old.text));
                    Check(graphics!=null&&graphics.level==n&&graphics.config==ProfileJson.Hash(old.text),"Original graphics are bound to the exact old config L"+n);
                    string Sha(string resource){using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes("Assets/HeartOfTheRain/M48/Resources/"+resource+".png"))).Replace("-","").ToLowerInvariant();}
                    Check(Sha(graphics.surface)==graphics.surfaceSHA256&&Sha(graphics.mask)==graphics.maskSHA256,"Original graphics source bytes match manifest L"+n);
                    Check(VersionedLevel117.ResolveGraphics(fake,n,ProfileJson.Hash(different.text))==null,"Active hash selects active graphics L"+n);
                    Reject(()=>VersionedLevel117.Resolve(fake,n,new string('0',64)),"Unknown hash rejected L"+n);
                    Reject(()=>VersionedLevel117.ResolveGraphics(fake,n,new string('0',64)),"Unknown graphics version rejected L"+n);
                    fake.levels[n-1]=current;UnityEngine.Object.DestroyImmediate(different);report.levels++;
                }
                var prior245=Resources.Load<TextAsset>("HOTR_LegacyLevels245/C01_L001");
                Check(prior245!=null,"Previous opening-balance Level 1 is retained");
                string prior245Hash=ProfileJson.Hash(prior245.text);
                Check(prior245Hash!=ProfileJson.Hash(fake.levels[0].text),"Prior Level 1 differs from the active definition");
                var prior245Level=VersionedLevel117.Resolve(fake,1,prior245Hash);
                Check(prior245Level.globalLevel==1&&prior245Level.obstacles.Length==22&&prior245Level.movesProposal==30,"Prior Level 1 model binds by hash");
                var prior245Graphics=VersionedLevel117.ResolveGraphics(fake,1,prior245Hash);
                Check(prior245Graphics!=null&&prior245Graphics.config==prior245Hash&&prior245Graphics.width==606&&prior245Graphics.height==606,"Prior Level 1 graphics bind by hash");
                using(var sha=SHA256.Create()){
                    string HashFile(string resource)=>BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes("Assets/HeartOfTheRain/M48/Resources/"+resource+".png"))).Replace("-","").ToLowerInvariant();
                    Check(HashFile(prior245Graphics.surface)==prior245Graphics.surfaceSHA256&&HashFile(prior245Graphics.mask)==prior245Graphics.maskSHA256,"Prior Level 1 art matches the archived manifest");
                }
                var oldBoard=new BoardModel(prior245Level,36001u);var oldCheckpoint=oldBoard.Checkpoint();
                var oldRestored=BoardModel.FromCheckpoint(VersionedLevel117.Resolve(fake,1,prior245Hash),oldCheckpoint);
                Check(JsonUtility.ToJson(oldRestored.Checkpoint())==JsonUtility.ToJson(oldCheckpoint),"Prior Level 1 checkpoint restores without using the new board");
                var prior249=Resources.Load<TextAsset>("HOTR_LegacyLevels249/C01_L002");
                Check(prior249!=null,"Previous 9x9 Level 2 is retained");
                string prior249Hash=ProfileJson.Hash(prior249.text);
                Check(prior249Hash!=ProfileJson.Hash(fake.levels[1].text),"Prior Level 2 differs from the active definition");
                var prior249Level=VersionedLevel117.Resolve(fake,2,prior249Hash);
                Check(prior249Level.columns==9&&prior249Level.rows==9&&prior249Level.obstacles.Length==21,"Prior Level 2 model binds by hash");
                var prior249Graphics=VersionedLevel117.ResolveGraphics(fake,2,prior249Hash);
                Check(prior249Graphics!=null&&prior249Graphics.config==prior249Hash&&prior249Graphics.width==606&&prior249Graphics.height==606,"Prior Level 2 graphics bind by hash");
                var oldLevel2Checkpoint=new BoardModel(prior249Level,36002u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(VersionedLevel117.Resolve(fake,2,prior249Hash),oldLevel2Checkpoint).Checkpoint())==JsonUtility.ToJson(oldLevel2Checkpoint),"Prior Level 2 checkpoint restores exact board");
                var newLevel2=JsonUtility.FromJson<LevelData>(fake.levels[1].text);
                Check(newLevel2.columns==9&&newLevel2.rows==10&&newLevel2.obstacles.Length==69&&newLevel2.goals[0].count==69,"Active Level 2 has reviewed opening geometry");
                var prior251=Resources.Load<TextAsset>("HOTR_LegacyLevels251/C01_L003");
                Check(prior251!=null,"Previous diamond Level 3 is retained");
                string prior251Hash=ProfileJson.Hash(prior251.text);
                Check(prior251Hash!=ProfileJson.Hash(fake.levels[2].text),"Prior Level 3 differs from the active definition");
                var prior251Level=VersionedLevel117.Resolve(fake,3,prior251Hash);
                Check(prior251Level.columns==9&&prior251Level.rows==9&&prior251Level.activeCells.Length==69&&prior251Level.obstacles.Length==18,"Prior Level 3 model binds by hash");
                var prior251Graphics=VersionedLevel117.ResolveGraphics(fake,3,prior251Hash);
                Check(prior251Graphics!=null&&prior251Graphics.config==prior251Hash&&prior251Graphics.width==606&&prior251Graphics.height==606,"Prior Level 3 graphics bind by hash");
                var oldLevel3Checkpoint=new BoardModel(prior251Level,36003u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(VersionedLevel117.Resolve(fake,3,prior251Hash),oldLevel3Checkpoint).Checkpoint())==JsonUtility.ToJson(oldLevel3Checkpoint),"Prior Level 3 checkpoint restores exact board");
                var newLevel3=JsonUtility.FromJson<LevelData>(fake.levels[2].text);
                Check(newLevel3.columns==9&&newLevel3.rows==9&&newLevel3.activeCells.Length==81&&newLevel3.obstacles.Length==40&&newLevel3.movesProposal==30,"Active Level 3 has reviewed opening geometry");
                foreach(int changed in new[]{4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19}){
                    string archiveFolder=changed==16||changed==18||changed==19?"HOTR_LegacyLevels117":
                        changed==5?"HOTR_LegacyLevels267":changed==6?"HOTR_LegacyLevels268":changed==8?"HOTR_LegacyLevels277":changed==9?"HOTR_LegacyLevels278":changed==10?"HOTR_LegacyLevels280":changed==11?"HOTR_LegacyLevels281":changed==12?"HOTR_LegacyLevels282":changed==13?"HOTR_LegacyLevels283":changed==14?"HOTR_LegacyLevels292":changed==15?"HOTR_LegacyLevels321":changed==17?"HOTR_LegacyLevels323":"HOTR_LegacyLevels265";
                    var archived=Resources.Load<TextAsset>(archiveFolder+"/C01_L"+changed.ToString("D3"));
                    Check(archived!=null,"Pre-integration level retained L"+changed);
                    string priorHash=ProfileJson.Hash(archived.text);
                    Check(priorHash!=ProfileJson.Hash(fake.levels[changed-1].text),"Integrated level has a new hash L"+changed);
                    var priorLevel=VersionedLevel117.Resolve(fake,changed,priorHash);
                    var priorGraphics=VersionedLevel117.ResolveGraphics(fake,changed,priorHash);
                    Check(priorLevel.globalLevel==changed&&priorGraphics!=null&&priorGraphics.config==priorHash,"Prior level and artwork bind by hash L"+changed);
                    var priorCheckpoint=new BoardModel(priorLevel,(uint)(36000+changed)).Checkpoint();
                    Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(VersionedLevel117.Resolve(fake,changed,priorHash),priorCheckpoint).Checkpoint())==JsonUtility.ToJson(priorCheckpoint),"Prior checkpoint restores L"+changed);
                    var integrated=VersionedLevel117.Resolve(fake,changed,ProfileJson.Hash(fake.levels[changed-1].text));
                    Check(integrated.goals.Any(g=>g.family==(changed==16||changed==17||changed==18?"ghost":changed>=11?"emerald":changed==10?"coin":changed>=7?"violet":"floor"))&&VersionedLevel117.ResolveGraphics(fake,changed,ProfileJson.Hash(fake.levels[changed-1].text))==null,"Integrated board selects active art L"+changed);
                    if(changed==6)Check(integrated.columns==9&&integrated.rows==10&&integrated.anchoredCrates&&integrated.obstacles.Length==36,"Active Level 6 uses reviewed anchored-crate opening");
                    if(changed==8)Check(integrated.columns==9&&integrated.rows==10&&integrated.anchoredCrates&&integrated.obstacles.Length==60&&integrated.movesProposal==34,"Active Level 8 uses reviewed two-band opening");
                    if(changed==9)Check(integrated.columns==9&&integrated.rows==11&&integrated.activeCells.Length==87&&integrated.obstacles.Length==78&&integrated.movesProposal==26,"Active Level 9 uses reviewed violet/rain-seal opening");
                    if(changed==10)Check(integrated.columns==9&&integrated.rows==10&&integrated.activeCells.Length==86&&integrated.movesProposal==28&&integrated.obstacles.Count(o=>o.family=="safe")==1,"Active Level 10 uses reviewed Safe opening");
                    if(changed==11)Check(integrated.columns==9&&integrated.rows==10&&integrated.activeCells.Length==86&&integrated.movesProposal==30&&integrated.obstacles.Count(o=>o.family=="emerald")==5&&integrated.goals[0].count==5,"Active Level 11 uses reviewed five-column Emerald opening");
                    if(changed==12)Check(integrated.columns==9&&integrated.rows==10&&integrated.activeCells.Length==82&&integrated.movesProposal==30&&integrated.obstacles.Count(o=>o.family=="emerald"&&o.horizontal&&o.hp==7)==4&&integrated.obstacles.Count(o=>o.family=="crate")==26,"Active Level 12 uses observed four-bar and crate opening");
                    if(changed==13)Check(integrated.columns==9&&integrated.rows==11&&integrated.activeCells.Length==99&&integrated.movesProposal==39&&integrated.obstacles.Count(o=>o.family=="emerald"&&!o.horizontal&&o.hp==7)==4&&integrated.obstacles.Count(o=>o.family=="emerald"&&o.horizontal&&o.reverse&&o.hp==8)==4&&integrated.goals.Any(g=>g.family=="floor"&&g.count==95),"Active Level 13 uses reviewed two-orientation Emerald/floor opening");
                    if(changed==16)Check(integrated.columns==9&&integrated.rows==9&&integrated.activeCells.Length==79&&integrated.movesProposal==25&&integrated.obstacles.Count(o=>o.family=="ghostbox")==23&&integrated.goals.Any(g=>g.family=="ghost"&&g.count==55),"Active Level 16 uses reviewed Ghost Box opening");
                    if(changed==17)Check(integrated.columns==9&&integrated.rows==10&&integrated.activeCells.Length==90&&integrated.movesProposal==30&&integrated.freeOpeningRam&&integrated.freeOpeningRamRow==7&&integrated.obstacles.Count(o=>o.family=="crate")==29&&integrated.obstacles.Count(o=>o.family=="ghostbox")==25&&integrated.goals.Any(g=>g.family=="ghost"&&g.count==36),"Active Level 17 uses reviewed free Ram and Ghost Box opening");
                    if(changed==18)Check(integrated.columns==9&&integrated.rows==11&&integrated.activeCells.Length==75&&integrated.movesProposal==30&&integrated.obstacles.Count(o=>o.family=="violet")==45&&integrated.obstacles.Count(o=>o.family=="ghostbox")==20&&integrated.goals.Any(g=>g.family=="ghost"&&g.count==35),"Active Level 18 uses reviewed violet and Ghost Box opening");
                    if(changed==19)Check(integrated.columns==9&&integrated.rows==11&&integrated.activeCells.Length==95&&integrated.movesProposal==29&&integrated.obstacles.Count(o=>o.family=="ghostbox")==33&&integrated.obstacles.Count(o=>o.family=="emerald"&&!o.horizontal&&o.hp==7)==5&&integrated.goals.Any(g=>g.family=="ghost"&&g.count==30)&&integrated.goals.Any(g=>g.family=="emerald"&&g.count==5),"Active Level 19 uses reviewed Ghost Box and Emerald opening");
                    var integratedCheckpoint=new BoardModel(integrated,(uint)(36000+changed)).Checkpoint();
                    Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(integrated,integratedCheckpoint).Checkpoint())==JsonUtility.ToJson(integratedCheckpoint),"Integrated checkpoint restores L"+changed);
                    using(var archiveSha=SHA256.Create()){
                        string HashArt(string resource)=>BitConverter.ToString(archiveSha.ComputeHash(File.ReadAllBytes("Assets/HeartOfTheRain/M48/Resources/"+resource+".png"))).Replace("-","").ToLowerInvariant();
                        Check(HashArt(priorGraphics.surface)==priorGraphics.surfaceSHA256&&HashArt(priorGraphics.mask)==priorGraphics.maskSHA256,"Prior board art matches archived bytes L"+changed);
                    }
                }
                var prior21=Resources.Load<TextAsset>("HOTR_LegacyLevels330/C01_L021");
                Check(prior21!=null,"Pre-integration Level 21 retained");
                string prior21Hash=ProfileJson.Hash(prior21.text);
                Check(prior21Hash!=ProfileJson.Hash(fake.levels[20].text),"Integrated Level 21 has a new hash");
                var old21=VersionedLevel117.Resolve(fake,21,prior21Hash);
                var old21Art=VersionedLevel117.ResolveGraphics(fake,21,prior21Hash);
                Check(old21.globalLevel==21&&old21.columns==9&&old21.rows==9&&old21Art!=null&&
                    old21Art.config==prior21Hash&&old21Art.width==734&&old21Art.height==734,
                    "Saved Level 21 board and graphics bind to prior hash");
                var old21Checkpoint=new BoardModel(old21,36021u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(old21,old21Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(old21Checkpoint),"Prior Level 21 checkpoint restores exactly");
                var new21=VersionedLevel117.Resolve(fake,21,ProfileJson.Hash(fake.levels[20].text));
                Check(new21.columns==9&&new21.rows==9&&new21.movesProposal==27&&
                    new21.cabinetColorVersion==1&&new21.cabinetHitLimitPerTurn==0&&new21.obstacles.Count(o=>o.family=="cabinet"&&o.hp==5)==4&&
                    new21.goals.Any(g=>g.family=="rainlight"&&g.count==16)&&
                    VersionedLevel117.ResolveGraphics(fake,21,ProfileJson.Hash(fake.levels[20].text))==null,
                    "Active Level 21 uses reviewed cabinet board and current graphics");
                var prior431=Resources.Load<TextAsset>("HOTR_LegacyLevels431/C01_L021");
                Check(prior431!=null,"Previous fixed-order cabinet definition retained");
                string prior431Hash=ProfileJson.Hash(prior431.text);
                var saved431=VersionedLevel117.Resolve(fake,21,prior431Hash);
                Check(saved431.cabinetColorVersion==0&&saved431.cabinetHitLimitPerTurn==2&&
                    VersionedLevel117.ResolveGraphics(fake,21,prior431Hash)==null,
                    "Saved fixed-order cabinets keep their exact rules and unchanged geometry");
                var saved431Checkpoint=new BoardModel(saved431,36021u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(saved431,saved431Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(saved431Checkpoint),"Previous cabinet checkpoint restores exactly");
                var prior22=Resources.Load<TextAsset>("HOTR_LegacyLevels331/C01_L022");
                Check(prior22!=null,"Pre-integration Level 22 retained");
                string prior22Hash=ProfileJson.Hash(prior22.text);
                Check(prior22Hash!=ProfileJson.Hash(fake.levels[21].text),"Integrated Level 22 has a new hash");
                var old22=VersionedLevel117.Resolve(fake,22,prior22Hash);
                var old22Art=VersionedLevel117.ResolveGraphics(fake,22,prior22Hash);
                Check(old22.globalLevel==22&&old22.columns==9&&old22.rows==9&&old22.activeCells.Length==71&&
                    old22Art!=null&&old22Art.config==prior22Hash&&old22Art.width==734&&old22Art.height==734,
                    "Saved Level 22 board and graphics bind to prior hash");
                var old22Checkpoint=new BoardModel(old22,36022u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(old22,old22Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(old22Checkpoint),"Prior Level 22 checkpoint restores exactly");
                var new22=VersionedLevel117.Resolve(fake,22,ProfileJson.Hash(fake.levels[21].text));
                Check(new22.columns==9&&new22.rows==11&&new22.activeCells.Length==89&&
                    new22.movesProposal==27&&new22.freeOpeningAxe&&new22.freeOpeningAxeColumn==4&&new22.guidedOpeningAxe&&new22.cabinetColorVersion==1&&new22.cabinetHitLimitPerTurn==0&&
                    new22.obstacles.Count(o=>o.family=="crate")==53&&
                    new22.obstacles.Count(o=>o.family=="cabinet"&&o.hp==5)==4&&
                    new22.goals.Any(g=>g.family=="rainlight"&&g.count==16)&&
                    VersionedLevel117.ResolveGraphics(fake,22,ProfileJson.Hash(fake.levels[21].text))==null,
                    "Active Level 22 uses reviewed crate and cabinet board");
                var prior432=Resources.Load<TextAsset>("HOTR_LegacyLevels432/C01_L022");
                Check(prior432!=null,"Previous automatic-Axe cabinet definition retained");
                string prior432Hash=ProfileJson.Hash(prior432.text);
                var saved432=VersionedLevel117.Resolve(fake,22,prior432Hash);
                Check(!saved432.guidedOpeningAxe&&saved432.cabinetColorVersion==0&&saved432.cabinetHitLimitPerTurn==2&&
                    VersionedLevel117.ResolveGraphics(fake,22,prior432Hash)==null,
                    "Saved Level22 keeps exact prior free tool and cabinet semantics");
                var saved432Checkpoint=new BoardModel(saved432,58222u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(saved432,saved432Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(saved432Checkpoint),"Previous Level22 checkpoint restores exactly");
                var prior23=Resources.Load<TextAsset>("HOTR_LegacyLevels333/C01_L023");
                Check(prior23!=null,"Pre-integration Level 23 retained");
                string prior23Hash=ProfileJson.Hash(prior23.text);
                Check(prior23Hash!=ProfileJson.Hash(fake.levels[22].text),"Integrated Level 23 has a new hash");
                var old23=VersionedLevel117.Resolve(fake,23,prior23Hash);
                var old23Art=VersionedLevel117.ResolveGraphics(fake,23,prior23Hash);
                Check(old23.globalLevel==23&&old23.columns==9&&old23.rows==9&&old23.activeCells.Length==73&&
                    old23Art!=null&&old23Art.config==prior23Hash&&old23Art.width==734&&old23Art.height==734,
                    "Saved Level 23 board and graphics bind to prior hash");
                var old23Checkpoint=new BoardModel(old23,36023u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(old23,old23Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(old23Checkpoint),"Prior Level 23 checkpoint restores exactly");
                var new23=VersionedLevel117.Resolve(fake,23,ProfileJson.Hash(fake.levels[22].text));
                Check(new23.columns==9&&new23.rows==10&&new23.activeCells.Length==82&&
                    new23.movesProposal==34&&!new23.freeOpeningAxe&&new23.cabinetColorVersion==1&&new23.cabinetHitLimitPerTurn==0&&new23.floorTransportVersion==2&&
                    new23.obstacles.Count(o=>o.family=="violet")==40&&
                    new23.obstacles.Count(o=>o.family=="cabinet"&&o.hp==5)==6&&
                    new23.coveredFloorCells.Length==8&&
                    new23.goals.Any(g=>g.family=="floor"&&g.count==74)&&
                    VersionedLevel117.ResolveGraphics(fake,23,ProfileJson.Hash(fake.levels[22].text))==null,
                    "Active Level 23 uses reviewed violet, cabinet and floor board");
                var prior433=Resources.Load<TextAsset>("HOTR_LegacyLevels433/C01_L023");
                Check(prior433!=null,"Previous forced free-Axe Level23 retained");
                string prior433Hash=ProfileJson.Hash(prior433.text);
                var saved433=VersionedLevel117.Resolve(fake,23,prior433Hash);
                Check(saved433.freeOpeningAxe&&saved433.cabinetColorVersion==0&&saved433.cabinetHitLimitPerTurn==2&&saved433.floorTransportVersion==0&&
                    VersionedLevel117.ResolveGraphics(fake,23,prior433Hash)==null,"Previous Level23 keeps exact tool, cabinet and floor semantics");
                var saved433Checkpoint=new BoardModel(saved433,58223u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(saved433,saved433Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(saved433Checkpoint),"Previous Level23 checkpoint restores exactly");
                var prior24=Resources.Load<TextAsset>("HOTR_LegacyLevels334/C01_L024");
                Check(prior24!=null,"Pre-integration Level 24 retained");
                string prior24Hash=ProfileJson.Hash(prior24.text);
                Check(prior24Hash!=ProfileJson.Hash(fake.levels[23].text),"Integrated Level 24 has a new hash");
                var old24=VersionedLevel117.Resolve(fake,24,prior24Hash);
                var old24Art=VersionedLevel117.ResolveGraphics(fake,24,prior24Hash);
                Check(old24.globalLevel==24&&old24.columns==9&&old24.rows==9&&old24.activeCells.Length==69&&
                    old24Art!=null&&old24Art.config==prior24Hash&&old24Art.width==734&&old24Art.height==734,
                    "Saved Level 24 board and graphics bind to prior hash");
                var old24Checkpoint=new BoardModel(old24,36024u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(old24,old24Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(old24Checkpoint),"Prior Level 24 checkpoint restores exactly");
                var new24=VersionedLevel117.Resolve(fake,24,ProfileJson.Hash(fake.levels[23].text));
                Check(new24.columns==9&&new24.rows==10&&new24.activeCells.Length==82&&
                    new24.movesProposal==32&&new24.cabinetColorVersion==1&&new24.cabinetHitLimitPerTurn==0&&new24.ghostReleaseLimitPerTurn==-1&&
                    new24.obstacles.Count(o=>o.family=="ghostbox")==16&&
                    new24.obstacles.Count(o=>o.family=="cabinet"&&o.hp==5)==8&&
                    new24.goals.Any(g=>g.family=="ghost"&&g.count==40)&&
                    new24.goals.Any(g=>g.family=="rainlight"&&g.count==32)&&
                    VersionedLevel117.ResolveGraphics(fake,24,ProfileJson.Hash(fake.levels[23].text))==null,
                    "Active Level 24 uses reviewed Spirit Box and cabinet board");
                var prior434=Resources.Load<TextAsset>("HOTR_LegacyLevels434/C01_L024");
                Check(prior434!=null,"Previous fixed-order cabinet and capped Spirit Box Level24 retained");
                string prior434Hash=ProfileJson.Hash(prior434.text);
                var saved434=VersionedLevel117.Resolve(fake,24,prior434Hash);
                Check(saved434.cabinetColorVersion==0&&saved434.cabinetHitLimitPerTurn==2&&saved434.ghostReleaseLimitPerTurn==0&&
                    VersionedLevel117.ResolveGraphics(fake,24,prior434Hash)==null,"Previous Level24 keeps exact cabinet and spirit rules");
                var saved434Checkpoint=new BoardModel(saved434,58224u).Checkpoint();
                Check(saved434Checkpoint.version==1&&JsonUtility.ToJson(BoardModel.FromCheckpoint(saved434,saved434Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(saved434Checkpoint),"Previous Level24 checkpoint restores exactly");
                var prior25=Resources.Load<TextAsset>("HOTR_LegacyLevels335/C01_L025");
                Check(prior25!=null,"Pre-integration Level 25 retained");
                string prior25Hash=ProfileJson.Hash(prior25.text);
                Check(prior25Hash!=ProfileJson.Hash(fake.levels[24].text),"Integrated Level 25 has a new hash");
                var old25=VersionedLevel117.Resolve(fake,25,prior25Hash);
                var old25Art=VersionedLevel117.ResolveGraphics(fake,25,prior25Hash);
                Check(old25.globalLevel==25&&old25.columns==9&&old25.rows==9&&old25.activeCells.Length==75&&
                    old25Art!=null&&old25Art.config==prior25Hash&&old25Art.width==734&&old25Art.height==734,
                    "Saved Level 25 board and graphics bind to prior hash");
                var old25Checkpoint=new BoardModel(old25,36025u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(old25,old25Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(old25Checkpoint),"Prior Level 25 checkpoint restores exactly");
                var new25=VersionedLevel117.Resolve(fake,25,ProfileJson.Hash(fake.levels[24].text));
                Check(new25.columns==9&&new25.rows==11&&new25.activeCells.Length==80&&
                    new25.movesProposal==38&&new25.coveredFloorCells.Length==8&&new25.safeLockVersion==2&&new25.cabinetColorVersion==1&&new25.floorTransportVersion==2&&
                    new25.obstacles.Count(o=>o.family=="violet")==44&&
                    new25.obstacles.Count(o=>o.family=="safe"&&o.safeWidth==4&&o.hp==12&&o.safeCoinCount==8)==1&&
                    new25.goals.Any(g=>g.family=="coin"&&g.count==8)&&
                    new25.goals.Any(g=>g.family=="rainlight"&&g.count==8)&&
                    new25.goals.Any(g=>g.family=="floor"&&g.count==72)&&
                    VersionedLevel117.ResolveGraphics(fake,25,ProfileJson.Hash(fake.levels[24].text))==null,
                    "Active Level 25 uses reviewed small Safe, violet and floor board");
                var prior435=Resources.Load<TextAsset>("HOTR_LegacyLevels435/C01_L025");
                Check(prior435!=null,"Previous Level25 lock and payload cabinet rules retained");
                string prior435Hash=ProfileJson.Hash(prior435.text);
                var saved435=VersionedLevel117.Resolve(fake,25,prior435Hash);
                Check(saved435.safeLockVersion==0&&saved435.cabinetColorVersion==0&&saved435.floorTransportVersion==0&&
                    VersionedLevel117.ResolveGraphics(fake,25,prior435Hash)==null,"Previous Level25 keeps exact old lock, light and floor rules");
                var saved435Checkpoint=new BoardModel(saved435,58225u).Checkpoint();
                Check(saved435Checkpoint.version==3&&JsonUtility.ToJson(BoardModel.FromCheckpoint(saved435,saved435Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(saved435Checkpoint),"Previous Level25 checkpoint restores exactly");
                var prior26=Resources.Load<TextAsset>("HOTR_LegacyLevels337/C01_L026");
                Check(prior26!=null,"Pre-integration Level 26 retained");
                string prior26Hash=ProfileJson.Hash(prior26.text);
                Check(prior26Hash!=ProfileJson.Hash(fake.levels[25].text),"Integrated Level 26 has a new hash");
                var old26=VersionedLevel117.Resolve(fake,26,prior26Hash);
                var old26Art=VersionedLevel117.ResolveGraphics(fake,26,prior26Hash);
                Check(old26.globalLevel==26&&old26.columns==9&&old26.rows==9&&old26.activeCells.Length==73&&
                    old26Art!=null&&old26Art.config==prior26Hash&&old26Art.width==734&&old26Art.height==734,
                    "Saved Level 26 board and graphics bind to prior hash");
                var old26Checkpoint=new BoardModel(old26,36026u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(old26,old26Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(old26Checkpoint),"Prior Level 26 checkpoint restores exactly");
                var new26=VersionedLevel117.Resolve(fake,26,ProfileJson.Hash(fake.levels[25].text));
                Check(new26.columns==9&&new26.rows==11&&new26.activeCells.Length==99&&
                    new26.movesProposal==21&&new26.coveredFloorCells.Length==2&&new26.floorTransportVersion==2&&
                    new26.initialPowerUps.Length==6&&
                    new26.obstacles.Count(o=>o.family=="crate")==39&&
                    new26.obstacles.Count(o=>o.family=="emerald")==6&&
                    new26.goals.Any(g=>g.family=="floor"&&g.count==97)&&
                    VersionedLevel117.ResolveGraphics(fake,26,ProfileJson.Hash(fake.levels[25].text))==null,
                    "Active Level 26 uses reviewed Rocket, crate, Emerald and floor board");
                var prior437=Resources.Load<TextAsset>("HOTR_LegacyLevels437/C01_L026");
                Check(prior437!=null,"Previous Level26 floor and pillar presentation retained");
                string prior437Hash=ProfileJson.Hash(prior437.text);
                var saved437=VersionedLevel117.Resolve(fake,26,prior437Hash);
                Check(saved437.floorTransportVersion==0&&VersionedLevel117.ResolveGraphics(fake,26,prior437Hash)==null,"Previous Level26 rules bind by exact saved hash");
                var saved437Checkpoint=new BoardModel(saved437,58226u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(saved437,saved437Checkpoint).Checkpoint())==JsonUtility.ToJson(saved437Checkpoint),"Previous Level26 checkpoint restores exactly");
                var prior27=Resources.Load<TextAsset>("HOTR_LegacyLevels338/C01_L027");
                Check(prior27!=null,"Pre-integration Level 27 retained");
                string prior27Hash=ProfileJson.Hash(prior27.text);
                Check(prior27Hash!=ProfileJson.Hash(fake.levels[26].text),"Integrated Level 27 has a new hash");
                var old27=VersionedLevel117.Resolve(fake,27,prior27Hash);
                var old27Art=VersionedLevel117.ResolveGraphics(fake,27,prior27Hash);
                Check(old27.globalLevel==27&&old27.columns==9&&old27.rows==9&&old27.activeCells.Length==65&&
                    old27Art!=null&&old27Art.config==prior27Hash&&old27Art.width==734&&old27Art.height==734,
                    "Saved Level 27 board and graphics bind to prior hash");
                var old27Checkpoint=new BoardModel(old27,36027u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(old27,old27Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(old27Checkpoint),"Prior Level 27 checkpoint restores exactly");
                var new27=VersionedLevel117.Resolve(fake,27,ProfileJson.Hash(fake.levels[26].text));
                Check(new27.columns==9&&new27.rows==11&&new27.activeCells.Length==99&&
                    new27.movesProposal==16&&new27.ghostReleaseLimitPerTurn==-1&&
                    new27.obstacles.Count(o=>o.family=="ghostbox")==14&&
                    new27.obstacles.Count(o=>o.family=="violet")==54&&
                    new27.goals.Any(g=>g.family=="ghost"&&g.count==45)&&
                    new27.goals.Any(g=>g.family=="violet"&&g.count==54)&&
                    VersionedLevel117.ResolveGraphics(fake,27,ProfileJson.Hash(fake.levels[26].text))==null,
                    "Active Level 27 uses reviewed Spirit Box and violet board");
                var integrated27Checkpoint=new BoardModel(new27,36027u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(new27,integrated27Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(integrated27Checkpoint),"Integrated Level 27 checkpoint restores exactly");
                var prior438=Resources.Load<TextAsset>("HOTR_LegacyLevels438/C01_L027");
                Check(prior438!=null,"Previous21-move capped-spirit Level27 retained");
                string prior438Hash=ProfileJson.Hash(prior438.text);
                var saved438=VersionedLevel117.Resolve(fake,27,prior438Hash);
                Check(saved438.movesProposal==21&&saved438.ghostReleaseLimitPerTurn==0&&VersionedLevel117.ResolveGraphics(fake,27,prior438Hash)==null,"Previous Level27 rules and geometry resolve by exact saved hash");
                var saved438Checkpoint=new BoardModel(saved438,58227u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(saved438,saved438Checkpoint).Checkpoint())==JsonUtility.ToJson(saved438Checkpoint),"Previous Level27 checkpoint restores exactly");
                var prior439=Resources.Load<TextAsset>("HOTR_LegacyLevels439/C01_L027");
                Check(prior439!=null,"Previous internal-refill Level27 retained");
                var saved439=VersionedLevel117.Resolve(fake,27,ProfileJson.Hash(prior439.text));
                Check(saved439.movesProposal==16&&saved439.spiritRefillVersion==0&&saved439.refillBelowFixedObstacles&&VersionedLevel117.ResolveGraphics(fake,27,ProfileJson.Hash(prior439.text))==null,"Previous16-move refill and graphics bind by exact hash");
                var checkpoint439=new BoardModel(saved439,58315u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(saved439,checkpoint439).Checkpoint())==JsonUtility.ToJson(checkpoint439),"Previous refill checkpoint restores exactly");
                var prior28=Resources.Load<TextAsset>("HOTR_LegacyLevels340/C01_L028");
                Check(prior28!=null,"Pre-integration Level 28 retained");
                string prior28Hash=ProfileJson.Hash(prior28.text);
                Check(prior28Hash!=ProfileJson.Hash(fake.levels[27].text),"Integrated Level 28 has a new hash");
                var old28=VersionedLevel117.Resolve(fake,28,prior28Hash);
                var old28Art=VersionedLevel117.ResolveGraphics(fake,28,prior28Hash);
                Check(old28.globalLevel==28&&old28.columns==9&&old28.rows==9&&old28.activeCells.Length==61&&
                    old28Art!=null&&old28Art.config==prior28Hash&&old28Art.width==734&&old28Art.height==734,
                    "Saved Level 28 board and graphics bind to prior hash");
                var old28Checkpoint=new BoardModel(old28,36028u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(old28,old28Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(old28Checkpoint),"Prior Level 28 checkpoint restores exactly");
                var new28=VersionedLevel117.Resolve(fake,28,ProfileJson.Hash(fake.levels[27].text));
                Check(new28.columns==9&&new28.rows==10&&new28.activeCells.Length==70&&
                    new28.movesProposal==26&&new28.coveredFloorCells.Length==2&&new28.floorTransportVersion==2&&!new28.refillBelowFixedObstacles&&new28.obstacles.Where(o=>o.family=="emerald").All(o=>o.reverse)&&new28.obstacles.Where(o=>o.family=="crate").All(o=>o.hp==2)&&
                    new28.initialPowerUps.Length==0&&new28.initialTiles.Length==20&&
                    new28.obstacles.Count(o=>o.family=="crate")==10&&
                    new28.obstacles.Count(o=>o.family=="emerald"&&o.horizontal)==8&&
                    new28.goals.Any(g=>g.family=="floor"&&g.count==68)&&
                    VersionedLevel117.ResolveGraphics(fake,28,ProfileJson.Hash(fake.levels[27].text))==null,
                    "Active Level 28 uses reviewed Emerald, crate and floor board");
                var integrated28Checkpoint=new BoardModel(new28,36028u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(new28,integrated28Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(integrated28Checkpoint),"Integrated Level 28 checkpoint restores exactly");
                var prior440=Resources.Load<TextAsset>("HOTR_LegacyLevels440/C01_L028");
                Check(prior440!=null,"Previous left-grinder Level28 retained");
                var saved440=VersionedLevel117.Resolve(fake,28,ProfileJson.Hash(prior440.text));
                Check(saved440.floorTransportVersion==0&&saved440.refillBelowFixedObstacles&&saved440.obstacles.Where(o=>o.family=="emerald").All(o=>!o.reverse)&&VersionedLevel117.ResolveGraphics(fake,28,ProfileJson.Hash(prior440.text))==null,"Previous Level28 model and occupied-cell geometry recover by hash");
                var checkpoint440=new BoardModel(saved440,58228u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(saved440,checkpoint440).Checkpoint())==JsonUtility.ToJson(checkpoint440),"Previous Level28 checkpoint restores exactly");
                var prior29=Resources.Load<TextAsset>("HOTR_LegacyLevels341/C01_L029");
                Check(prior29!=null,"Pre-integration Level 29 retained");
                string prior29Hash=ProfileJson.Hash(prior29.text);
                Check(prior29Hash!=ProfileJson.Hash(fake.levels[28].text),"Integrated Level 29 has a new hash");
                var old29=VersionedLevel117.Resolve(fake,29,prior29Hash);
                var old29Art=VersionedLevel117.ResolveGraphics(fake,29,prior29Hash);
                Check(old29.globalLevel==29&&old29.columns==9&&old29.rows==9&&old29.activeCells.Length==73&&
                    old29Art!=null&&old29Art.config==prior29Hash&&old29Art.width==734&&old29Art.height==734,
                    "Saved Level 29 board and graphics bind to prior hash");
                var old29Checkpoint=new BoardModel(old29,36029u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(old29,old29Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(old29Checkpoint),"Prior Level 29 checkpoint restores exactly");
                var new29=VersionedLevel117.Resolve(fake,29,ProfileJson.Hash(fake.levels[28].text));
                Check(new29.columns==9&&new29.rows==11&&new29.activeCells.Length==95&&
                    new29.movesProposal==35&&new29.cabinetHitLimitPerTurn==0&&
                    new29.initialPowerUps.Length==0&&new29.initialTiles.Length==31&&new29.cabinetColorVersion==1&&new29.freeOpeningAtlas&&
                    new29.obstacles.Count(o=>o.family=="cabinet")==16&&
                    new29.goals.Any(g=>g.family=="rainlight"&&g.count==64)&&
                    VersionedLevel117.ResolveGraphics(fake,29,ProfileJson.Hash(fake.levels[28].text))==null,
                    "Active Level 29 uses reviewed cabinet and bulb board");
                var integrated29Checkpoint=new BoardModel(new29,36029u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(new29,integrated29Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(integrated29Checkpoint),"Integrated Level 29 checkpoint restores exactly");
                var prior441=Resources.Load<TextAsset>("HOTR_LegacyLevels441/C01_L029");
                Check(prior441!=null,"Previous five-power Level29 retained");
                var saved441=VersionedLevel117.Resolve(fake,29,ProfileJson.Hash(prior441.text));
                Check(!saved441.freeOpeningAtlas&&saved441.cabinetColorVersion==0&&saved441.initialPowerUps.Length==5&&VersionedLevel117.ResolveGraphics(fake,29,ProfileJson.Hash(prior441.text))==null,"Previous Level29 model and occupied-cell graphics recover by hash");
                var checkpoint441=new BoardModel(saved441,58229u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(saved441,checkpoint441).Checkpoint())==JsonUtility.ToJson(checkpoint441),"Previous Level29 checkpoint restores exactly");
                var prior30=Resources.Load<TextAsset>("HOTR_LegacyLevels342/C01_L030");
                Check(prior30!=null,"Pre-integration Level 30 retained");
                string prior30Hash=ProfileJson.Hash(prior30.text);
                Check(prior30Hash!=ProfileJson.Hash(fake.levels[29].text),"Integrated Level 30 has a new hash");
                var old30=VersionedLevel117.Resolve(fake,30,prior30Hash);
                var old30Art=VersionedLevel117.ResolveGraphics(fake,30,prior30Hash);
                Check(old30.globalLevel==30&&old30.columns==9&&old30.rows==9&&old30.activeCells.Length==72&&
                    old30Art!=null&&old30Art.config==prior30Hash&&old30Art.width==734&&old30Art.height==734,
                    "Saved Level 30 board and graphics bind to prior hash");
                var old30Checkpoint=new BoardModel(old30,36030u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(old30,old30Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(old30Checkpoint),"Prior Level 30 checkpoint restores exactly");
                var new30=VersionedLevel117.Resolve(fake,30,ProfileJson.Hash(fake.levels[29].text));
                Check(new30.columns==9&&new30.rows==10&&new30.activeCells.Length==86&&
                    new30.movesProposal==30&&new30.initialPowerUps.Length==0&&new30.initialTiles.Length==66&&new30.cabinetColorVersion==1&&new30.laserPowerBarriers&&new30.guidedLaserOpening442&&new30.guardianSealVersion442==1&&
                    new30.obstacles.Count(o=>o.family=="cabinet")==4&&
                    new30.obstacles.Count(o=>o.family=="laser"&&o.hp==3)==2&&
                    new30.goals.Any(g=>g.family=="rainlight"&&g.count==16)&&
                    new30.goals.Any(g=>g.family=="laser"&&g.count==2)&&
                    VersionedLevel117.ResolveGraphics(fake,30,ProfileJson.Hash(fake.levels[29].text))==null,
                    "Active Level 30 uses reviewed Laser and cabinet board");
                var integrated30Checkpoint=new BoardModel(new30,36030u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(new30,integrated30Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(integrated30Checkpoint),"Integrated Level 30 checkpoint restores exactly");
                var prior31=Resources.Load<TextAsset>("HOTR_LegacyLevels117/C01_L031");
                Check(prior31!=null,"Pre-integration Level 31 retained");
                string prior31Hash=ProfileJson.Hash(prior31.text);
                Check(prior31Hash!=ProfileJson.Hash(fake.levels[30].text),"Integrated Level 31 has a new hash");
                var old31=VersionedLevel117.Resolve(fake,31,prior31Hash);
                var old31Art=VersionedLevel117.ResolveGraphics(fake,31,prior31Hash);
                Check(old31.globalLevel==31&&old31.columns==9&&old31.rows==11&&old31.activeCells.Length==77&&
                    old31Art!=null&&old31Art.config==prior31Hash&&old31Art.width==606&&old31Art.height==734,
                    "Saved Level 31 board and graphics bind to prior hash");
                var old31Checkpoint=new BoardModel(old31,36031u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(old31,old31Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(old31Checkpoint),"Prior Level 31 checkpoint restores exactly");
                var new31=VersionedLevel117.Resolve(fake,31,ProfileJson.Hash(fake.levels[30].text));
                Check(new31.soilMode&&new31.columns==9&&new31.rows==9&&new31.activeCells.Length==69&&
                    new31.movesProposal==17&&new31.initialPowerUps.Length==0&&new31.initialTiles.Length==69&&new31.soilClearVersion443==1&&new31.coveredFloorCells.Length==24&&
                    new31.goals.Any(g=>g.family=="floor"&&g.count==45)&&
                    VersionedLevel117.ResolveGraphics(fake,31,ProfileJson.Hash(fake.levels[30].text))==null,
                    "Active Level 31 uses reviewed Soil board");
                var integrated31Checkpoint=new BoardModel(new31,36031u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(new31,integrated31Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(integrated31Checkpoint),"Integrated Level 31 checkpoint restores exactly");
                var prior32=Resources.Load<TextAsset>("HOTR_LegacyLevels117/C01_L032");
                Check(prior32!=null,"Pre-integration Level 32 retained");
                string prior32Hash=ProfileJson.Hash(prior32.text);
                Check(prior32Hash!=ProfileJson.Hash(fake.levels[31].text),"Integrated Level 32 has a new hash");
                var old32=VersionedLevel117.Resolve(fake,32,prior32Hash);
                var old32Art=VersionedLevel117.ResolveGraphics(fake,32,prior32Hash);
                Check(old32.globalLevel==32&&old32.columns==9&&old32.rows==11&&old32.activeCells.Length==77&&
                    old32Art!=null&&old32Art.config==prior32Hash&&old32Art.width==606&&old32Art.height==734,
                    "Saved Level 32 board and graphics bind to prior hash");
                var old32Checkpoint=new BoardModel(old32,36032u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(old32,old32Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(old32Checkpoint),"Prior Level 32 checkpoint restores exactly");
                var new32=VersionedLevel117.Resolve(fake,32,ProfileJson.Hash(fake.levels[31].text));
                Check(new32.soilMode&&new32.soilStartsBare&&new32.columns==9&&new32.rows==9&&
                    new32.activeCells.Length==81&&new32.movesProposal==18&&new32.initialPowerUps.Length==0&&new32.initialTiles.Length==27&&new32.soilClearVersion443==1&&new32.emeraldBarVersion444==1&&
                    new32.coveredFloorCells.Length==45&&new32.obstacles.Count(o=>o.family=="emerald"&&o.horizontal&&o.hp==9)==2&&
                    new32.goals.Any(g=>g.family=="emerald"&&g.count==2)&&new32.goals.Any(g=>g.family=="floor"&&g.count==36)&&
                    VersionedLevel117.ResolveGraphics(fake,32,ProfileJson.Hash(fake.levels[31].text))==null,
                    "Active Level 32 uses reviewed bare Soil and bar board");
                var integrated32Checkpoint=new BoardModel(new32,36032u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(new32,integrated32Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(integrated32Checkpoint),"Integrated Level 32 checkpoint restores exactly");
                var prior33=Resources.Load<TextAsset>("HOTR_LegacyLevels117/C01_L033");
                Check(prior33!=null,"Pre-integration Level 33 retained");
                string prior33Hash=ProfileJson.Hash(prior33.text);
                Check(prior33Hash!=ProfileJson.Hash(fake.levels[32].text),"Integrated Level 33 has a new hash");
                var old33=VersionedLevel117.Resolve(fake,33,prior33Hash);
                var old33Art=VersionedLevel117.ResolveGraphics(fake,33,prior33Hash);
                Check(old33.globalLevel==33&&old33.columns==9&&old33.rows==11&&old33.activeCells.Length==83&&
                    old33Art!=null&&old33Art.config==prior33Hash&&old33Art.width==606&&old33Art.height==734,
                    "Saved Level 33 board and graphics bind to prior hash");
                var old33Checkpoint=new BoardModel(old33,36033u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(old33,old33Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(old33Checkpoint),"Prior Level 33 checkpoint restores exactly");
                var new33=VersionedLevel117.Resolve(fake,33,ProfileJson.Hash(fake.levels[32].text));
                Check(new33.soilMode&&!new33.soilStartsBare&&new33.ghostReleaseLimitPerTurn==-1&&new33.soilClearVersion443==1&&!new33.refillBelowFixedObstacles&&
                    new33.columns==9&&new33.rows==10&&new33.activeCells.Length==90&&new33.movesProposal==20&&
                    new33.initialPowerUps.Length==0&&new33.initialTiles.Length==45&&new33.coveredFloorCells.Length==45&&
                    new33.obstacles.Count(o=>o.family=="ghostbox")==45&&
                    new33.goals.Any(g=>g.family=="ghost"&&g.count==100)&&
                    new33.goals.Any(g=>g.family=="floor"&&g.count==45)&&
                    VersionedLevel117.ResolveGraphics(fake,33,ProfileJson.Hash(fake.levels[32].text))==null,
                    "Active Level 33 uses reviewed Spirit Box and Soil board");
                var integrated33Checkpoint=new BoardModel(new33,36033u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(new33,integrated33Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(integrated33Checkpoint),"Integrated Level 33 checkpoint restores exactly");
                var prior34=Resources.Load<TextAsset>("HOTR_LegacyLevels117/C01_L034");
                Check(prior34!=null,"Pre-integration Level 34 retained");
                string prior34Hash=ProfileJson.Hash(prior34.text);
                Check(prior34Hash!=ProfileJson.Hash(fake.levels[33].text),"Integrated Level 34 has a new hash");
                var old34=VersionedLevel117.Resolve(fake,34,prior34Hash);
                var old34Art=VersionedLevel117.ResolveGraphics(fake,34,prior34Hash);
                Check(old34.globalLevel==34&&old34.columns==9&&old34.rows==11&&old34.activeCells.Length==83&&
                    old34Art!=null&&old34Art.config==prior34Hash&&old34Art.width==606&&old34Art.height==734,
                    "Saved Level 34 board and graphics bind to prior hash");
                var old34Checkpoint=new BoardModel(old34,36034u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(old34,old34Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(old34Checkpoint),"Prior Level 34 checkpoint restores exactly");
                var new34=VersionedLevel117.Resolve(fake,34,ProfileJson.Hash(fake.levels[33].text));
                Check(new34.soilMode&&!new34.soilStartsBare&&new34.anchoredCrates&&
                    new34.columns==9&&new34.rows==10&&new34.activeCells.Length==75&&new34.movesProposal==26&&
                    new34.initialPowerUps.Length==0&&new34.initialTiles.Length==27&&new34.cabinetColorVersion==1&&new34.soilClearVersion443==1&&!new34.refillBelowFixedObstacles&&new34.obstacles.Count(o=>o.family=="crate")==24&&
                    new34.obstacles.Count(o=>o.family=="cabinet")==6&&
                    new34.goals.Any(g=>g.family=="crate"&&g.count==24)&&
                    new34.goals.Any(g=>g.family=="rainlight"&&g.count==24)&&
                    new34.goals.Any(g=>g.family=="floor"&&g.count==24)&&
                    VersionedLevel117.ResolveGraphics(fake,34,ProfileJson.Hash(fake.levels[33].text))==null,
                    "Active Level 34 uses reviewed crate, cabinet and Soil board");
                var integrated34Checkpoint=new BoardModel(new34,36034u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(new34,integrated34Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(integrated34Checkpoint),"Integrated Level 34 checkpoint restores exactly");
                var prior35=Resources.Load<TextAsset>("HOTR_LegacyLevels117/C01_L035");
                Check(prior35!=null,"Pre-integration Level 35 retained");
                string prior35Hash=ProfileJson.Hash(prior35.text);
                Check(prior35Hash!=ProfileJson.Hash(fake.levels[34].text),"Integrated Level 35 has a new hash");
                var old35=VersionedLevel117.Resolve(fake,35,prior35Hash);
                var old35Art=VersionedLevel117.ResolveGraphics(fake,35,prior35Hash);
                Check(old35.globalLevel==35&&old35.columns==9&&old35.rows==11&&old35.activeCells.Length==92&&
                    old35Art!=null&&old35Art.config==prior35Hash&&old35Art.width==606&&old35Art.height==734,
                    "Saved Level 35 board and graphics bind to prior hash");
                var old35Checkpoint=new BoardModel(old35,36035u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(old35,old35Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(old35Checkpoint),"Prior Level 35 checkpoint restores exactly");
                var new35=VersionedLevel117.Resolve(fake,35,ProfileJson.Hash(fake.levels[34].text));
                Check(new35.columns==9&&new35.rows==10&&new35.activeCells.Length==84&&new35.movesProposal==18&&
                    new35.initialPowerUps.Length==0&&new35.initialTiles.Length==30&&new35.guardianSealVersion442==1&&new35.laserPowerBarriers&&new35.obstacles.Count(o=>o.family=="violet"&&o.hp==2)==50&&
                    new35.obstacles.Count(o=>o.family=="laser"&&o.hp==3)==2&&
                    new35.goals.Any(g=>g.family=="violet"&&g.count==50)&&
                    new35.goals.Any(g=>g.family=="laser"&&g.count==2)&&
                    VersionedLevel117.ResolveGraphics(fake,35,ProfileJson.Hash(fake.levels[34].text))==null,
                    "Active Level 35 uses reviewed two-hit violet and laser board");
                var integrated35Checkpoint=new BoardModel(new35,36035u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(new35,integrated35Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(integrated35Checkpoint),"Integrated Level 35 checkpoint restores exactly");
                var prior36=Resources.Load<TextAsset>("HOTR_LegacyLevels117/C01_L036");
                Check(prior36!=null,"Pre-integration Level 36 retained in original campaign archive");
                string prior36Hash=ProfileJson.Hash(prior36.text);
                Check(prior36Hash!=ProfileJson.Hash(fake.levels[35].text),"Integrated Level 36 has a new hash");
                var old36=VersionedLevel117.Resolve(fake,36,prior36Hash);
                var old36Art=VersionedLevel117.ResolveGraphics(fake,36,prior36Hash);
                Check(old36.globalLevel==36&&old36.columns==9&&old36.rows==11&&old36.activeCells.Length==93&&
                    old36Art!=null&&old36Art.config==prior36Hash&&old36Art.width==606&&old36Art.height==734,
                    "Saved Level 36 board and graphics bind to original hash");
                var old36Checkpoint=new BoardModel(old36,36036u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(old36,old36Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(old36Checkpoint),"Prior Level 36 checkpoint restores exactly");
                var new36=VersionedLevel117.Resolve(fake,36,ProfileJson.Hash(fake.levels[35].text));
                Check(new36.columns==9&&new36.rows==11&&new36.activeCells.Length==83&&new36.movesProposal==30&&
                    new36.initialPowerUps.Length==0&&new36.initialTiles.Length==20&&new36.cabinetColorVersion==1&&new36.floorTransportVersion==2&&new36.ghostReleaseLimitPerTurn==-1&&!new36.refillBelowFixedObstacles&&new36.coveredFloorCells.Length==4&&!new36.soilMode&&
                    new36.cabinetHitLimitPerTurn==0&&new36.obstacles.Count(o=>o.family=="ghostbox")==19&&
                    new36.obstacles.Count(o=>o.family=="cabinet"&&o.hp==5)==10&&
                    new36.goals.Any(g=>g.family=="ghost"&&g.count==24)&&
                    new36.goals.Any(g=>g.family=="rainlight"&&g.count==40)&&
                    new36.goals.Any(g=>g.family=="floor"&&g.count==79)&&
                    VersionedLevel117.ResolveGraphics(fake,36,ProfileJson.Hash(fake.levels[35].text))==null,
                    "Active Level 36 uses reviewed Spirit Box, cabinet and spreading-floor board");
                var integrated36Checkpoint=new BoardModel(new36,36036u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(new36,integrated36Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(integrated36Checkpoint),"Integrated Level 36 checkpoint restores exactly");
                var prior37=Resources.Load<TextAsset>("HOTR_LegacyLevels117/C01_L037");
                Check(prior37!=null,"Pre-integration Level 37 retained in original campaign archive");
                string prior37Hash=ProfileJson.Hash(prior37.text);
                Check(prior37Hash!=ProfileJson.Hash(fake.levels[36].text),"Integrated Level 37 has a new hash");
                var old37=VersionedLevel117.Resolve(fake,37,prior37Hash);
                var old37Art=VersionedLevel117.ResolveGraphics(fake,37,prior37Hash);
                Check(old37.globalLevel==37&&old37.columns==9&&old37.rows==11&&old37.activeCells.Length==85&&
                    old37Art!=null&&old37Art.config==prior37Hash&&old37Art.width==606&&old37Art.height==734,
                    "Saved Level 37 board and graphics bind to original hash");
                var old37Checkpoint=new BoardModel(old37,36037u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(old37,old37Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(old37Checkpoint),"Prior Level 37 checkpoint restores exactly");
                var new37=VersionedLevel117.Resolve(fake,37,ProfileJson.Hash(fake.levels[36].text));
                Check(new37.columns==9&&new37.rows==11&&new37.activeCells.Length==99&&new37.movesProposal==17&&
                    new37.initialPowerUps.Length==0&&new37.initialTiles.Length==11&&new37.emeraldVisualVersion449==1&&!new37.refillBelowFixedObstacles&&new37.obstacles.Count(o=>o.family=="violet"&&o.hp==1)==48&&
                    new37.obstacles.Count(o=>o.family=="emerald"&&o.hp==5)==5&&
                    new37.obstacles.Count(o=>o.family=="crate"&&o.hp==2)==15&&
                    new37.goals.Any(g=>g.family=="crate"&&g.count==15)&&
                    new37.goals.Any(g=>g.family=="emerald"&&g.count==5)&&
                    new37.goals.Any(g=>g.family=="violet"&&g.count==48)&&
                    VersionedLevel117.ResolveGraphics(fake,37,ProfileJson.Hash(fake.levels[36].text))==null,
                    "Active Level 37 uses reviewed Violet, Emerald and crate board");
                var integrated37Checkpoint=new BoardModel(new37,36037u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(new37,integrated37Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(integrated37Checkpoint),"Integrated Level 37 checkpoint restores exactly");
                var prior38=Resources.Load<TextAsset>("HOTR_LegacyLevels117/C01_L038");
                Check(prior38!=null,"Pre-integration Level 38 retained in original campaign archive");
                string prior38Hash=ProfileJson.Hash(prior38.text);
                Check(prior38Hash!=ProfileJson.Hash(fake.levels[37].text),"Integrated Level 38 has a new hash");
                var old38=VersionedLevel117.Resolve(fake,38,prior38Hash);
                var old38Art=VersionedLevel117.ResolveGraphics(fake,38,prior38Hash);
                Check(old38.globalLevel==38&&old38.columns==9&&old38.rows==11&&old38.activeCells.Length==85&&
                    old38Art!=null&&old38Art.config==prior38Hash&&old38Art.width==606&&old38Art.height==734,
                    "Saved Level 38 board and graphics bind to original hash");
                var old38Checkpoint=new BoardModel(old38,36038u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(old38,old38Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(old38Checkpoint),"Prior Level 38 checkpoint restores exactly");
                var new38=VersionedLevel117.Resolve(fake,38,ProfileJson.Hash(fake.levels[37].text));
                Check(new38.columns==9&&new38.rows==11&&new38.activeCells.Length==99&&new38.movesProposal==27&&
                    new38.initialPowerUps.Length==0&&new38.initialTiles.Length==35&&new38.cabinetColorVersion==1&&new38.floorTransportVersion==3&&new38.anchoredCrates&&!new38.refillBelowFixedObstacles&&new38.coveredFloorCells.Length==4&&!new38.soilMode&&
                    new38.obstacles.Count(o=>o.family=="crate")==40&&
                    new38.obstacles.Count(o=>o.family=="cabinet"&&o.hp==5)==5&&
                    new38.goals.Any(g=>g.family=="crate"&&g.count==40)&&
                    new38.goals.Any(g=>g.family=="rainlight"&&g.count==20)&&
                    new38.goals.Any(g=>g.family=="floor"&&g.count==95)&&
                    VersionedLevel117.ResolveGraphics(fake,38,ProfileJson.Hash(fake.levels[37].text))==null,
                    "Active Level 38 uses reviewed crate, cabinet and spreading-floor board");
                var integrated38Checkpoint=new BoardModel(new38,36038u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(new38,integrated38Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(integrated38Checkpoint),"Integrated Level 38 checkpoint restores exactly");
                var prior39=Resources.Load<TextAsset>("HOTR_LegacyLevels117/C01_L039");
                Check(prior39!=null,"Pre-integration Level 39 retained in original campaign archive");
                string prior39Hash=ProfileJson.Hash(prior39.text);
                Check(prior39Hash!=ProfileJson.Hash(fake.levels[38].text),"Integrated Level 39 has a new hash");
                var old39=VersionedLevel117.Resolve(fake,39,prior39Hash);
                var old39Art=VersionedLevel117.ResolveGraphics(fake,39,prior39Hash);
                Check(old39.globalLevel==39&&old39.columns==9&&old39.rows==11&&old39.activeCells.Length==85&&
                    old39Art!=null&&old39Art.config==prior39Hash&&old39Art.width==606&&old39Art.height==734,
                    "Saved Level 39 board and graphics bind to original hash");
                var old39Checkpoint=new BoardModel(old39,36039u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(old39,old39Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(old39Checkpoint),"Prior Level 39 checkpoint restores exactly");
                var new39=VersionedLevel117.Resolve(fake,39,ProfileJson.Hash(fake.levels[38].text));
                Check(new39.columns==9&&new39.rows==10&&new39.activeCells.Length==84&&new39.movesProposal==25&&
                    new39.initialPowerUps.Length==4&&new39.coveredFloorCells.Length==34&&new39.soilMode&&
                    new39.obstacles.Count(o=>o.family=="ghostbox")==30&&new39.emeraldBankVersion451==1&&new39.emeraldSleeveLayers==2&&new39.ghostReleaseLimitPerTurn==-1&&new39.soilClearVersion443==1&&!new39.refillBelowFixedObstacles&&
                    new39.obstacles.Count(o=>o.family=="emerald")==13&&
                    new39.goals.Any(g=>g.family=="emerald"&&g.count==13)&&
                    new39.goals.Any(g=>g.family=="ghost"&&g.count==42)&&
                    new39.goals.Any(g=>g.family=="floor"&&g.count==50)&&
                    VersionedLevel117.ResolveGraphics(fake,39,ProfileJson.Hash(fake.levels[38].text))==null,
                    "Active Level 39 uses reviewed Spirit Box, cased pillar and soil board");
                var integrated39Checkpoint=new BoardModel(new39,36039u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(new39,integrated39Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(integrated39Checkpoint),"Integrated Level 39 checkpoint restores exactly");
                var prior40=Resources.Load<TextAsset>("HOTR_LegacyLevels117/C01_L040");
                Check(prior40!=null,"Pre-integration Level 40 retained in original campaign archive");
                string prior40Hash=ProfileJson.Hash(prior40.text);
                Check(prior40Hash!=ProfileJson.Hash(fake.levels[39].text),"Integrated Level 40 has a new hash");
                var old40=VersionedLevel117.Resolve(fake,40,prior40Hash);
                var old40Art=VersionedLevel117.ResolveGraphics(fake,40,prior40Hash);
                Check(old40.globalLevel==40&&old40.columns==9&&old40.rows==11&&old40.activeCells.Length==89&&
                    old40Art!=null&&old40Art.config==prior40Hash&&old40Art.width==606&&old40Art.height==734,
                    "Saved Level 40 board and graphics bind to original hash");
                var old40Checkpoint=new BoardModel(old40,36040u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(old40,old40Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(old40Checkpoint),"Prior Level 40 checkpoint restores exactly");
                var new40=VersionedLevel117.Resolve(fake,40,ProfileJson.Hash(fake.levels[39].text));
                Check(new40.columns==9&&new40.rows==10&&new40.activeCells.Length==84&&new40.movesProposal==18&&
                    new40.initialPowerUps.Length==0&&new40.initialTiles.Length==52&&new40.guardianRayDirection452==1&&new40.guardianSealVersion442==1&&new40.laserPowerBarriers&&new40.anchoredCrates&&new40.soilClearVersion443==1&&!new40.refillBelowFixedObstacles&&new40.coveredFloorCells.Length==56&&new40.soilMode&&
                    new40.obstacles.Count(o=>o.family=="crate")==28&&
                    new40.obstacles.Count(o=>o.family=="laser")==2&&
                    new40.goals.Any(g=>g.family=="crate"&&g.count==28)&&
                    new40.goals.Any(g=>g.family=="laser"&&g.count==2)&&
                    new40.goals.Any(g=>g.family=="floor"&&g.count==28)&&
                    VersionedLevel117.ResolveGraphics(fake,40,ProfileJson.Hash(fake.levels[39].text))==null,
                    "Active Level 40 uses reviewed crate, laser and soil board");
                var integrated40Checkpoint=new BoardModel(new40,36040u).Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(new40,integrated40Checkpoint).Checkpoint())==
                    JsonUtility.ToJson(integrated40Checkpoint),"Integrated Level 40 checkpoint restores exactly");
                foreach(int revised in new[]{41,42,43,44,45,46,47,48,49,50}){
                    string folder=revised==41?"HOTR_LegacyLevels356":revised==42?"HOTR_LegacyLevels358":revised==43?"HOTR_LegacyLevels359":revised==44?"HOTR_LegacyLevels360":revised==45?"HOTR_LegacyLevels361":revised==46?"HOTR_LegacyLevels362":revised==47?"HOTR_LegacyLevels363":revised==48?"HOTR_LegacyLevels364":revised==49?"HOTR_LegacyLevels365":"HOTR_LegacyLevels368";
                    var prior=Resources.Load<TextAsset>(folder+"/C01_L"+revised.ToString("D3"));
                    Check(prior!=null,"Saved draft Level "+revised+" is retained");
                    string oldConfig=ProfileJson.Hash(prior.text);
                    Check(oldConfig!=ProfileJson.Hash(fake.levels[revised-1].text),"Revised Level "+revised+" has a new hash");
                    var old=VersionedLevel117.Resolve(fake,revised,oldConfig);
                    var oldArt=VersionedLevel117.ResolveGraphics(fake,revised,oldConfig);
                    Check(old.globalLevel==revised&&oldArt!=null&&oldArt.config==oldConfig&&
                        oldArt.width==606&&oldArt.height==606,"Saved Level "+revised+" board and graphics bind by hash");
                    var retainedCheckpoint=new BoardModel(old,(uint)(36000+revised)).Checkpoint();
                    Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(old,retainedCheckpoint).Checkpoint())==
                        JsonUtility.ToJson(retainedCheckpoint),"Saved Level "+revised+" checkpoint restores exactly");
                }
                var new41=VersionedLevel117.Resolve(fake,41,ProfileJson.Hash(fake.levels[40].text));
                Check(new41.columns==9&&new41.rows==9&&new41.activeCells.Length==81&&new41.movesProposal==18&&
                    new41.obstacles.Count(o=>o.family=="egg"&&o.hp==1)==63&&new41.initialTiles.Length==18&&new41.initialPowerUps.Length==0&&new41.fallingEggs&&!new41.refillBelowFixedObstacles&&
                    VersionedLevel117.ResolveGraphics(fake,41,ProfileJson.Hash(fake.levels[40].text))==null,
                    "Active Level 41 uses the revised egg bank");
                var new42=VersionedLevel117.Resolve(fake,42,ProfileJson.Hash(fake.levels[41].text));
                Check(new42.columns==9&&new42.rows==10&&new42.activeCells.Length==90&&new42.movesProposal==16&&
                    new42.initialPowerUps.Length==0&&new42.initialTiles.Length==10&&new42.fallingEggs&&new42.anchoredCrates&&!new42.refillBelowFixedObstacles&&new42.obstacles.Count(o=>o.family=="egg"&&o.hp==1)==40&&
                    new42.obstacles.Count(o=>o.family=="crate"&&o.hp==1)==40&&
                    VersionedLevel117.ResolveGraphics(fake,42,ProfileJson.Hash(fake.levels[41].text))==null,
                    "Active Level 42 uses the revised egg and crate banks");
                var new43=VersionedLevel117.Resolve(fake,43,ProfileJson.Hash(fake.levels[42].text));
                Check(new43.columns==9&&new43.rows==11&&new43.activeCells.Length==99&&new43.movesProposal==16&&
                    new43.initialPowerUps.Length==0&&new43.initialTiles.Length==27&&new43.fallingEggs&&new43.eggBedTransportVersion455==1&&!new43.refillBelowFixedObstacles&&new43.obstacles.Count(o=>o.family=="egg"&&o.hp==1)==36&&
                    new43.obstacles.Count(o=>o.family=="violet"&&o.hp==1)==36&&
                    VersionedLevel117.ResolveGraphics(fake,43,ProfileJson.Hash(fake.levels[42].text))==null,
                    "Active Level 43 uses the revised egg and violet bands");
                var new44=VersionedLevel117.Resolve(fake,44,ProfileJson.Hash(fake.levels[43].text));
                Check(new44.columns==9&&new44.rows==10&&new44.activeCells.Length==80&&new44.movesProposal==19&&
                    new44.initialPowerUps.Length==0&&new44.initialTiles.Length==8&&new44.fallingEggs&&new44.cabinetColorVersion==1&&new44.cabinetHitLimitPerTurn==0&&!new44.refillBelowFixedObstacles&&new44.obstacles.Count(o=>o.family=="egg"&&o.hp==1)==48&&
                    new44.obstacles.Count(o=>o.family=="cabinet"&&o.hp==5)==6&&
                    new44.goals.Any(g=>g.family=="egg"&&g.count==48)&&
                    new44.goals.Any(g=>g.family=="rainlight"&&g.count==24)&&
                    VersionedLevel117.ResolveGraphics(fake,44,ProfileJson.Hash(fake.levels[43].text))==null,
                    "Active Level 44 uses the revised egg and bulb cabinet banks");
                var new45=VersionedLevel117.Resolve(fake,45,ProfileJson.Hash(fake.levels[44].text));
                Check(new45.columns==8&&new45.rows==11&&new45.activeCells.Length==83&&new45.movesProposal==20&&
                    new45.initialPowerUps.Length==0&&new45.initialTiles.Length==14&&new45.coveredFloorCells.Length==2&&new45.fallingEggs&&new45.laserPowerBarriers&&new45.guardianSealVersion442==1&&new45.guardianRayDirection452==1&&new45.floorTransportVersion==3&&!new45.refillBelowFixedObstacles&&new45.obstacles.Count(o=>o.family=="egg"&&o.hp==1)==63&&
                    new45.obstacles.Count(o=>o.family=="laser"&&o.hp==3)==2&&
                    new45.goals.Any(g=>g.family=="egg"&&g.count==63)&&
                    new45.goals.Any(g=>g.family=="laser"&&g.count==2)&&
                    new45.goals.Any(g=>g.family=="floor"&&g.count==81)&&
                    VersionedLevel117.ResolveGraphics(fake,45,ProfileJson.Hash(fake.levels[44].text))==null,
                    "Active Level 45 uses the revised egg, laser and floor board");
                var new46=VersionedLevel117.Resolve(fake,46,ProfileJson.Hash(fake.levels[45].text));
                Check(new46.columns==9&&new46.rows==10&&new46.activeCells.Length==90&&new46.movesProposal==24&&
                    new46.initialPowerUps.Length==0&&new46.initialTiles.Length==34&&
                    new46.cabinetColorVersion==1&&new46.emeraldVisualVersion449==1&&!new46.refillBelowFixedObstacles&&new46.obstacles.Count(o=>o.family=="emerald"&&o.hp==10)==2&&
                    new46.obstacles.Count(o=>o.family=="cabinet"&&o.hp==5)==9&&
                    new46.goals.Any(g=>g.family=="emerald"&&g.count==2)&&
                    new46.goals.Any(g=>g.family=="rainlight"&&g.count==36)&&
                    VersionedLevel117.ResolveGraphics(fake,46,ProfileJson.Hash(fake.levels[45].text))==null,
                    "Active Level 46 uses the revised Emerald and lantern cabinet banks");
                var new47=VersionedLevel117.Resolve(fake,47,ProfileJson.Hash(fake.levels[46].text));
                Check(new47.columns==9&&new47.rows==10&&new47.activeCells.Length==86&&new47.movesProposal==24&&
                    new47.initialPowerUps.Length==0&&new47.initialTiles.Length==12&&
                    new47.soilMode&&new47.soilClearVersion443==1&&new47.floorTransportVersion==0&&
                    new47.ghostReleaseLimitPerTurn==-1&&!new47.refillBelowFixedObstacles&&
                    new47.obstacles.Count(o=>o.family=="crate"&&o.hp==2)==34&&
                    new47.obstacles.Count(o=>o.family=="ghostbox")==40&&
                    new47.goals.Any(g=>g.family=="crate"&&g.count==34)&&
                    new47.goals.Any(g=>g.family=="ghost"&&g.count==30)&&
                    new47.goals.Any(g=>g.family=="floor"&&g.count==40)&&
                    VersionedLevel117.ResolveGraphics(fake,47,ProfileJson.Hash(fake.levels[46].text))==null,
                    "Active Level 47 uses the revised Crate, Spirit and clearable Soil board");
                var new48=VersionedLevel117.Resolve(fake,48,ProfileJson.Hash(fake.levels[47].text));
                Check(new48.columns==9&&new48.rows==11&&new48.activeCells.Length==99&&new48.movesProposal==22&&
                    new48.initialPowerUps.Length==0&&new48.FloorRevealedByEmerald&&new48.floorTransportVersion==3&&!new48.refillBelowFixedObstacles&&
                    new48.obstacles.Count(o=>o.family=="violet")==56&&
                    new48.obstacles.Count(o=>o.family=="emerald"&&o.hp==11)==1&&
                    new48.goals.Any(g=>g.family=="violet"&&g.count==56)&&
                    new48.goals.Any(g=>g.family=="emerald"&&g.count==1)&&
                    new48.goals.Any(g=>g.family=="floor"&&g.count==89)&&
                    VersionedLevel117.ResolveGraphics(fake,48,ProfileJson.Hash(fake.levels[47].text))==null,
                    "Active Level 48 uses the revised Violet, Emerald and floor board");
                var new49=VersionedLevel117.Resolve(fake,49,ProfileJson.Hash(fake.levels[48].text));
                Check(new49.columns==9&&new49.rows==10&&new49.activeCells.Length==89&&new49.movesProposal==31&&
                    new49.initialTiles.Length==16&&new49.coveredFloorCells.Length==2&&new49.initialPowerUps.Length==0&&
                    new49.fallingEggs&&new49.floorTransportVersion==3&&!new49.refillBelowFixedObstacles&&
                    new49.obstacles.Count(o=>o.family=="crate"&&o.hp==2)==34&&
                    new49.obstacles.Count(o=>o.family=="egg"&&o.hp==1)==37&&
                    new49.goals.Any(g=>g.family=="crate"&&g.count==34)&&
                    new49.goals.Any(g=>g.family=="egg"&&g.count==37)&&
                    new49.goals.Any(g=>g.family=="floor"&&g.count==87)&&
                    VersionedLevel117.ResolveGraphics(fake,49,ProfileJson.Hash(fake.levels[48].text))==null,
                    "Active Level 49 uses the revised Crate, Egg and floor board");
                var new50=VersionedLevel117.Resolve(fake,50,ProfileJson.Hash(fake.levels[49].text));
                Check(new50.columns==9&&new50.rows==11&&new50.activeCells.Length==83&&new50.movesProposal==24&&
                    new50.tileSeed==467050&&new50.initialTiles.Length==12&&new50.initialPowerUps.Length==0&&
                    new50.fallingEggs&&!new50.refillBelowFixedObstacles&&new50.floorTransportVersion==3&&
                    new50.cabinetColorVersion==1&&new50.cabinetHitLimitPerTurn==0&&
                    new50.coveredFloorCells.Length==4&&new50.obstacles.Count(o=>o.family=="egg"&&o.hp==1)==55&&
                    new50.obstacles.Count(o=>o.family=="safe"&&o.safeWidth==4&&o.safeCoinCount==12)==1&&
                    new50.goals.Any(g=>g.family=="egg"&&g.count==55)&&
                    new50.goals.Any(g=>g.family=="coin"&&g.count==12)&&
                    new50.goals.Any(g=>g.family=="rainlight"&&g.count==4)&&
                    new50.goals.Any(g=>g.family=="floor"&&g.count==79)&&
                    VersionedLevel117.ResolveGraphics(fake,50,ProfileJson.Hash(fake.levels[49].text))==null,
                    "Active Level 50 uses the unassisted Egg, Safe, colored cabinet and timed floor finale");
                int number=50;var oldText=Resources.Load<TextAsset>("HOTR_LegacyLevels117/C01_L050");var oldLevel=JsonUtility.FromJson<LevelData>(oldText.text);
                var replacement=new TextAsset(fake.levels[number-1].text+"\n ");fake.levels[number-1]=replacement;
                string oldHash=ProfileJson.Hash(oldText.text);var binding=VersionedLevel117.ResolveGraphics(fake,number,oldHash);
                Reject(()=>VersionedLevel117.ValidateGraphics(new LegacyLevelGraphics117{level=number,config=oldHash,width=binding.width,height=binding.height,surface=binding.surface,mask="M48Textures/does-not-exist"},number,oldHash),"Missing legacy mask fails closed");
                Reject(()=>VersionedLevel117.ValidateGraphics(new LegacyLevelGraphics117{level=number,config=oldHash,width=binding.width+1,height=binding.height,surface=binding.surface,mask=binding.mask},number,oldHash),"Wrong graphics dimensions fail closed");
                Reject(()=>VersionedLevel117.ValidateGraphics(binding,number,new string('0',64)),"Graphics with a mismatched attempt hash fail closed");
                var bank=new M46AtlasBank(ui.boards);Check(bank.BoardSurface(number-1,binding.surface,binding.width,binding.height).texture==Resources.Load<Texture2D>(binding.surface)&&bank.BoardMask(number-1,binding.mask,binding.width,binding.height).texture==Resources.Load<Texture2D>(binding.mask),"Renderer binds the original surface and mask");bank.Dispose();
                var profileData=PlayerProfile.New(new[]{5,5,3,2});profileData.coins=1800;profileData.completed=49;profileData.currentLevel=50;var profile=new ProfileService(new MemoryProfileRepository(profileData));
                string id=Guid.NewGuid().ToString("N");profile.Reserve(id,number,ProfileJson.Hash(oldText.text),new int[4],50,1);profile.CommitStart(id);
                var board=new BoardModel(oldLevel,23018u);var checkpoint=board.Checkpoint();checkpoint.board.moves=0;checkpoint.board.status="Out of moves";
                var service=new DevelopmentContinueService(profile,new ContinueRules{enabled=true},()=>1000,n=>JsonUtility.FromJson<LevelData>(fake.levels[n-1].text),true,a=>VersionedLevel117.Resolve(fake,a.level,a.config));
                service.Capture(id,checkpoint);service.SetView(id,"shop");profile.RecoverInterrupted();
                var saved=service.Read(id);Check(saved.continuation.view=="shop"&&profile.Read().lives==5,"Legacy shop and life survive recovery");
                var restored=BoardModel.FromCheckpoint(VersionedLevel117.Resolve(fake,number,saved.config),JsonUtility.FromJson<BoardCheckpoint>(saved.continuation.checkpoint));
                Check(JsonUtility.ToJson(restored.Checkpoint())==JsonUtility.ToJson(checkpoint),"Legacy checkpoint restores exact geometry, RNG and pieces");
                string op=service.Prepare(id,service.Quote(id).id);var receipt=service.Purchase(id,op);var again=service.Purchase(id,op);
                Check(receipt.outcome=="Applied"&&again.operation==op&&profile.Read().coins==900&&profile.Read().lives==5,"Legacy purchase is applied once with no life debit");
                var paid=BoardModel.FromCheckpoint(oldLevel,JsonUtility.FromJson<BoardCheckpoint>(receipt.afterCheckpoint));Check(paid.Moves==5&&paid.Level.rows==oldLevel.rows&&paid.Level.columns==oldLevel.columns,"Paid checkpoint uses original layout");
                service.Acknowledge(id,op);profile.RecoverInterrupted();Check(service.Read(id).continuation.phase=="Purchased"&&profile.Read().coins==900,"Paid checkpoint remains recoverable once");
                Reject(()=>VersionedLevel117.Resolve(fake,0,ProfileJson.Hash(oldText.text)),"Out-of-range level rejected");
                UnityEngine.Object.DestroyImmediate(replacement);UnityEngine.Object.DestroyImmediate(fake);
            }catch(Exception e){report.error=e.ToString();}
            report.status=report.error==""?"PASS_VERSIONED_LEVEL117":"FAIL_VERSIONED_LEVEL117";
            string dir=Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_VERSIONED_LEVEL_OUTPUT")??"../Verification/Evidence/Review117/VersionedLevels");Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"VersionedLevels117.json"),JsonUtility.ToJson(report,true));EditorApplication.Exit(report.error==""?0:1);
        }
    }
}
#endif
