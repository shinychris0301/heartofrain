#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.App.PreLevel;

namespace HeartOfTheRain.Verification
{
    public static class ObstacleIntroduction98Verification
    {
        [Serializable] sealed class Report
        {
            public string status="RUNNING",utc,error;
            public int checks,levels,descriptors,localeCases;
            public string scope="Native Unity Editor actual imported campaign/obstacle selection and font/art binding checks. No gameplay interaction, UI render, Android/device or persistence/attempt-settlement certification.";
        }
        static Report report;
        static void Check(bool value,string message){report.checks++;if(!value)throw new InvalidOperationException(message);}
        static string[] Families(ObstacleIntroductionCard[] cards)=>cards.Select(c=>c.Family).ToArray();

        public static int Verify()
        {
            report=new Report{utc=DateTime.UtcNow.ToString("o")};
            var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
            Check(ui&&ui.boards&&ui.regular&&ui.bold,"Actual live UI/board assets and approved fonts exist");
            var levels=ui.boards.levels.Select(a=>JsonUtility.FromJson<LevelData>(a.text)).ToArray();
            Check(levels.Length==50&&levels.Select(l=>l.globalLevel).OrderBy(n=>n).SequenceEqual(Enumerable.Range(1,50)),"Actual referenced campaign has fifty unique ordered level numbers");
            var all=ObstacleIntroductionRules.All;report.levels=levels.Length;report.descriptors=all.Length;
            Check(all.Length==20&&all.Select(c=>c.Family).Distinct().Count()==20,"Obstacle and floor families have unique descriptors");
            foreach(var card in all)
            {
                var appearances=levels.Where(l=>card.Family=="soil"?l.soilMode:card.Family=="floor"?!l.soilMode&&l.coveredFloorCells!=null&&l.coveredFloorCells.Length>0:l.obstacles.Any(o=>o.family==card.Family)).ToArray();
                // Keep descriptors for saved old attempts, although the
                // revised active campaign no longer introduces these families.
                if(appearances.Length==0)Check(card.Family=="case"||card.Family=="stone"||card.Family=="pail"||card.Family=="gate"||card.Family=="moss"||card.Family=="crystal"||card.Family=="pod"||(card.Family=="cistern"||card.Family=="millcart"||card.Family=="ironseal")&&card.FirstLevel>levels.Length,"Only legacy and Chapter 2 obstacle families may be absent from Chapter 1");
                else Check(card.FirstLevel==appearances.Min(l=>l.globalLevel),"Runtime index agrees with actual first appearance: "+card.Family+" configured="+card.FirstLevel+" actual="+appearances.Min(l=>l.globalLevel));
                var body=ui.boards.bodies.FirstOrDefault(b=>b.key==card.ArtKey);
                if(card.Family=="floor"){
                    var floor=Resources.Load<Sprite>("HOTR_GameplayR2/Obstacles/Obstacle_CoveredFloor_RainSeal_R1");
                    Check(floor&&floor.texture.width==64&&floor.texture.height==64,"Spreading-floor introduction uses the actual floor sprite");
                }else if(card.ArtKey=="guardian_3"||card.ArtKey=="cistern_2"||card.ArtKey=="millcart_1"||card.ArtKey=="ironseal_1"){using(var bank=new M46AtlasBank(ui.boards))Check(bank.Get(new DrawSprite{bank="body",key=card.ArtKey})!=null,"Introduction uses the custom body binding: "+card.Family);}else Check(body!=null&&(body.texture||!string.IsNullOrEmpty(body.resource)),"Existing approved board obstacle binding exists: "+card.Family);
                for(int locale=0;locale<5;locale++)
                {
                    string title=card.Title(locale),instruction=card.Instruction(locale);report.localeCases++;
                    Check(!string.IsNullOrWhiteSpace(title)&&title.Length<=80&&!title.Any(char.IsControl),"Bounded localized title: "+card.Family+"/"+locale);
                    Check(!string.IsNullOrWhiteSpace(instruction)&&instruction.Length<=180&&!instruction.Any(char.IsControl),"Bounded localized instruction: "+card.Family+"/"+locale);
                    Check(title.All(c=>char.IsWhiteSpace(c)||ui.bold.HasCharacter(c)),"Approved title font covers locale: "+card.Family+"/"+locale);
                    Check(instruction.All(c=>char.IsWhiteSpace(c)||ui.regular.HasCharacter(c)),"Approved body font covers locale: "+card.Family+"/"+locale);
                }
                Check(card.Title(-1)==card.Title(4)&&card.Instruction(5)==card.Instruction(4),"Invalid locale falls back to Russian: "+card.Family);
            }
            foreach(var level in levels)
            {
                string before=JsonUtility.ToJson(level);
                var expected=all.Where(c=>c.Family!="crate"&&c.Family!="moss"&&c.FirstLevel==level.globalLevel&&
                    (c.Family=="soil"?level.soilMode:c.Family=="floor"?!level.soilMode&&level.coveredFloorCells!=null&&level.coveredFloorCells.Length>0:level.obstacles.Any(o=>o.family==c.Family))).Select(c=>c.Family).ToArray();
                if((level.globalLevel==13||level.globalLevel==14)&&level.emeraldSleeveLayers==2)expected=expected.Concat(new[]{"emeraldSleeve"}).ToArray();
                if(level.globalLevel==15&&level.safeLockVersion==1)expected=expected.Concat(new[]{"safeVault"}).ToArray();
                Check(Families(ObstacleIntroductionRules.Plan(level,level.globalLevel-1,false,false)).SequenceEqual(expected),"Exact newcomer queue on actual level "+level.globalLevel);
                Check(Families(ObstacleIntroductionRules.Plan(level,levels,level.globalLevel-1,false,false)).SequenceEqual(expected),"Actual-data-derived first appearance agrees on level "+level.globalLevel);
                Check(Families(ObstacleIntroductionRules.Plan(level,levels.Reverse(),level.globalLevel-1,false,false)).SequenceEqual(expected),"Campaign enumeration order cannot change queue "+level.globalLevel);
                Check(ObstacleIntroductionRules.Plan(level,level.globalLevel,false,false).Length==0,"Completed level replay has no introduction "+level.globalLevel);
                Check(ObstacleIntroductionRules.Plan(level,level.globalLevel-1,true,false).Length==0,"Explicit retry has no introduction "+level.globalLevel);
                Check(ObstacleIntroductionRules.Plan(level,level.globalLevel-1,false,true).Length==0,"Previously started level has no repeated introduction "+level.globalLevel);
                Check(JsonUtility.ToJson(level)==before,"Selection never mutates actual level data "+level.globalLevel);
            }
            Check(ObstacleIntroductionRules.Plan(null,0,false,false).Length==0,"Missing current level does not block launch");
            foreach(int level in new[]{4,7,10})Check(ObstacleIntroductionRules.Plan(levels[level-1],level-1,false,false).Length==1,"First encounter is taught at level "+level);
            Check(ObstacleIntroductionRules.Plan(new LevelData{globalLevel=4,goals=new[]{new Goal{family="floor",count=20}}},3,false,false).Length==0,"A floor target without actual covered cells cannot invent a spreading-floor lesson");
            Check(ObstacleIntroductionRules.Plan(new LevelData{globalLevel=4,soilMode=true,coveredFloorCells=new[]{new Cell(0,0)}},3,false,false).Length==0,"Soil cannot be described as spreading floor");
            Check(ObstacleIntroductionRules.Plan(levels[6],null,0,false,false).Length==0,"Missing campaign cannot invent a data-derived introduction");
            Check(ObstacleIntroductionRules.Plan(new LevelData{globalLevel=7,obstacles=new[]{new ObstacleCell{family="crate"}}},0,false,false).Length==0,"Introduction requires actual obstacle occupancy, not scheduled level alone");
            Check(ObstacleIntroductionRules.Plan(new LevelData{globalLevel=36,goals=new[]{new Goal{family="rainlight",count=4}}},0,false,false).Length==0,"Goal-only family does not invent an absent cabinet");
              Check(ObstacleIntroductionRules.Plan(new LevelData{globalLevel=40,obstacles=new[]{new ObstacleCell{family="stone"},new ObstacleCell{family="stone"},new ObstacleCell{family="unknown"},null}},0,false,false).Length==1,"Duplicate cells and unknown families cannot duplicate or invent cards");
            var returned=ObstacleIntroductionRules.All;returned[0]=null;
            Check(ObstacleIntroductionRules.All[0]!=null,"Caller cannot replace registry entries through returned array");
            report.status="PASS_NATIVE_OBSTACLE_INTRODUCTION98_RULES";
            return report.checks;
        }

        public static void Run()
        {
            int exit=0;
            try{Verify();}
            catch(Exception error){exit=1;if(report==null)report=new Report();report.status="FAIL_NATIVE_OBSTACLE_INTRODUCTION98_RULES";report.error=error.Message;}
            string output=Environment.GetEnvironmentVariable("HOTR_REVIEW98_OUT")??"../Verification/Evidence/Review98/ObstacleIntroduction";
            Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"ObstacleIntroduction98.json"),JsonUtility.ToJson(report,true));
            Debug.Log(report.status+" checks="+report.checks);EditorApplication.Exit(exit);
        }
    }
}
#endif
