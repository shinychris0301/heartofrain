#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace HeartOfTheRain.Verification {
    public static class PreLevelGoalArt318Verification {
        [Serializable] sealed class GoalResult {
            public int level,count;
            public string family,variant,sprite;
        }

        [Serializable] sealed class Report {
            public string status="FAIL",error="";
            public int levels,goals,archivedGoals;
            public List<GoalResult> artwork=new List<GoalResult>();
        }

        [Serializable] sealed class AudioReport {
            public string status="FAIL_NATIVE_PRELEVEL_AUDIO",error="";
            public int soundCues;
        }

        public static void RunAudio(){
            string path=Environment.GetEnvironmentVariable("HOTR_PRELEVEL_AUDIO_OUTPUT");
            if(string.IsNullOrWhiteSpace(path)||!Path.GetFullPath(path).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase)){
                Debug.LogError("An E: audio report path is required");EditorApplication.Exit(1);return;
            }
            var report=new AudioReport();
            try{
                var art=AssetDatabase.LoadAssetAtPath<PreLevelAssets>("Assets/HeartOfTheRain/App/PreLevel/PreLevelAssets.asset");
                if(!art||!art.startGameplaySound||!art.boosterSelectSound||art.startGameplaySound==art.boosterSelectSound)
                    throw new InvalidOperationException("Distinct supplied cues are required for Play and booster selection");
                foreach(var clip in new[]{art.startGameplaySound,art.boosterSelectSound}){
                    if(clip.samples<=0||clip.length<=0||clip.length>.5f||clip.channels!=1||clip.frequency!=48000)
                        throw new InvalidOperationException("The preview cue did not import as a short mono 48 kHz clip: "+clip.name);
                    var samples=new float[clip.samples];
                    if(!clip.GetData(samples,0)||!samples.Any(sample=>Mathf.Abs(sample)>.01f))
                        throw new InvalidOperationException("The cue did not import with audible PCM data: "+clip.name);
                    report.soundCues++;
                }
                report.status="PASS_NATIVE_PRELEVEL_AUDIO";
            }catch(Exception e){report.error=e.ToString();}
            Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(path,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.error.Length==0?0:1);
        }

        static readonly HashSet<int> GrassLevels=new HashSet<int>{7,8,9,14,18,20,23,25,27,37,43,48};
        static readonly HashSet<int> SoilLevels=new HashSet<int>{31,32,33,34,39,40,47};
        static readonly HashSet<int> RainwaterLevels=new HashSet<int>{4,5,6,9,13,15,20,23,25,26,28,36,38,45,48,49,50};
        static readonly HashSet<int> CrystalLevels=new HashSet<int>{11,12,13,14,15,19,26,28,32,37,39,46,48};
        static readonly HashSet<int> SealLevels=new HashSet<int>{30,35,40,45};

        static string ExpectedVariant(LevelData data,string family){
            int level=data.globalLevel;
            if(level>HeartOfTheRain.App.Profile.CampaignProgression.LevelsPerChapter){
                switch(family){
                    case "floor":return data.soilMode?"soil":"rainwater";
                    case "violet":return data.flowerGrassBeds&&data.obstacles.All(o=>o.family!="violet"||o.hp>1)?"flowers":"grass";
                    case "emerald":return "emerald chip";
                    case "ironseal":return "Knight";
                    case "laser" when data.guardianSealVersion442==1:return "Guardian Seal";
                    case "millcart" when data.UsesTurtleRoll:return "Turtle";
                    case "millcart" when data.chapterTwoReferenceVersion==1:return "armadillo";
                    default:return "base";
                }
            }
            switch(family){
                case "violet" when GrassLevels.Contains(level): return "grass";
                case "violet" when level==35: return "flowers";
                case "floor" when SoilLevels.Contains(level): return "soil";
                case "floor" when RainwaterLevels.Contains(level): return "rainwater";
                case "emerald" when CrystalLevels.Contains(level): return "emerald chip";
                case "laser" when SealLevels.Contains(level): return "Guardian Seal";
                default: return "base";
            }
        }

        static bool WholeTexture(Sprite sprite,string resource){
            var texture=Resources.Load<Texture2D>(resource);
            return texture&&sprite.texture==texture&&sprite.rect==new Rect(0,0,texture.width,texture.height);
        }

        static bool Matches(Sprite sprite,string variant,Sprite fallback){
            if(!sprite||!sprite.texture||sprite.rect.width<=0||sprite.rect.height<=0) return false;
            switch(variant){
                case "grass": return WholeTexture(sprite,"HOTR_Grass413/Icon");
                case "flowers":
                    var flowers=Resources.Load<Texture2D>("HOTR_Flowers447/Flowers");
                    return flowers&&sprite.texture==flowers&&sprite.rect==new Rect(flowers.width*.25f,
                        flowers.height*.25f,flowers.width*.5f,flowers.height*.5f);
                case "soil": return sprite==Resources.Load<Sprite>("HOTR_Soil443/Soil_Icon_R2");
                case "legacy soil": return sprite==Resources.Load<Sprite>("HOTR_Soil343/Soil_Cell");
                case "rainwater": return sprite.texture.name=="Connected floor icon"&&
                    sprite.rect==new Rect(0,0,256,256);
                case "emerald chip": return sprite.texture==Resources.Load<Texture2D>("HOTR_Emerald417/Atlas")&&
                    sprite.rect==new Rect(785,104,379,369);
                case "Guardian Seal": return sprite==Resources.Load<Sprite>("HOTR_Guardian442/Guardian_HP3");
                case "Knight": return sprite==Resources.Load<Sprite>("HOTR_ChapterTwoObstacles/Knight");
                case "Turtle": return sprite==Resources.Load<Sprite>("HOTR_Turtle51/Turtle_Idle");
                case "armadillo":return sprite==Resources.Load<Sprite>("HOTR_ChapterTwoObstacles/Armadillo");
                default: return variant=="base"&&sprite==fallback;
            }
        }

        static Sprite CheckSprite(PreLevelAssets art,LevelData data,string family,string variant,List<Object> owned){
            var sprite=art.GoalSprite(data,family,owned);
            if(data.chapterTwoReferenceVersion==1){
                string resource=null;
                switch(family){
                    case "camera":resource="Camera";break;
                    case "pumpkin":resource="Pumpkin_Intact";break;
                    case "sword":resource="Sword";break;
                    case "syrupbottle":resource="SyrupBottle";break;
                }
                if(resource!=null&&(!sprite||sprite!=Resources.Load<Sprite>("HOTR_ChapterTwoObstacles/"+resource)))
                    throw new InvalidOperationException($"Level {data.globalLevel} must display the {resource} obstacle artwork");
            }
            if(!Matches(sprite,variant,art.gameplay.Get(GameplayHUD.GoalSprite(family))))
                throw new InvalidOperationException($"Level {data.globalLevel} {family}: expected {variant}, got {(sprite?sprite.name:"no sprite")}");
            return sprite;
        }

        static void CheckArchived(M46Assets bank,PreLevelAssets art,Report report,List<Object> owned){
            var olderBeds=JsonUtility.FromJson<LevelData>(bank.levels[26].text);
            olderBeds.ghostReleaseLimitPerTurn=0;
            CheckSprite(art,olderBeds,"violet","base",owned);

            var olderSeal=JsonUtility.FromJson<LevelData>(bank.levels[34].text);
            olderSeal.guardianSealVersion442=0;
            CheckSprite(art,olderSeal,"violet","base",owned);
            CheckSprite(art,olderSeal,"laser","base",owned);

            var olderSoil=JsonUtility.FromJson<LevelData>(bank.levels[30].text);
            olderSoil.soilClearVersion443=0;
            CheckSprite(art,olderSoil,"floor","legacy soil",owned);
            report.archivedGoals=4;
        }

        public static void Run(){
            var report=new Report();
            var owned=new List<Object>();
            string path=Environment.GetEnvironmentVariable("HOTR_REVIEW318_GOALS_OUTPUT");
            try{
                if(string.IsNullOrWhiteSpace(path)||!Path.GetFullPath(path).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("E: report path required");
                var bank=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");
                var art=AssetDatabase.LoadAssetAtPath<PreLevelAssets>("Assets/HeartOfTheRain/App/PreLevel/PreLevelAssets.asset");
                if(!bank||bank.levels?.Length!=HeartOfTheRain.App.Profile.CampaignProgression.MaxSupportedLevel||!art||!art.gameplay||art.gameplay.boards!=bank)
                    throw new InvalidOperationException("Campaign or preview art missing");
                for(int level=1;level<=bank.levels.Length;level++){
                    var data=JsonUtility.FromJson<LevelData>(bank.levels[level-1].text);
                    if(data.globalLevel!=level||data.goals.Length<1||data.goals.Length>5)
                        throw new InvalidOperationException("The preview cannot display the authored goals on level "+level);
                    var view=new PreLevelViewData{level=level,goals=data.goals.Select(g=>
                        new PreLevelGoal{family=g.family,count=g.count}).ToArray()};
                    var frame=PreLevelLayout.Build(390,844,view);
                    if(frame.elements.Count(e=>e.id.StartsWith("target-",StringComparison.Ordinal)&&e.kind=="sprite")!=data.goals.Length)
                        throw new InvalidOperationException("Incorrect preview slot count on level "+level);
                    for(int index=0;index<view.goals.Length;index++){
                        var slot=frame.elements.Single(e=>e.id=="target-"+index);
                        var count=frame.elements.Single(e=>e.id=="target-count-"+index);
                        var goal=data.goals[index];
                        if(slot.asset!=GameplayHUD.GoalSprite(goal.family)||slot.width<=0||slot.height<=0||count.text!=goal.count.ToString())
                            throw new InvalidOperationException("Invalid goal slot or count on level "+level+": "+goal.family);
                        string variant=ExpectedVariant(data,goal.family);
                        var sprite=CheckSprite(art,data,goal.family,variant,owned);
                        report.artwork.Add(new GoalResult{level=level,count=goal.count,family=goal.family,variant=variant,sprite=sprite.name});
                        report.goals++;
                    }
                    report.levels++;
                }
                if(report.goals!=431||report.artwork.Count(x=>x.level<=50&&x.variant!="base")!=54)
                    throw new InvalidOperationException("Expected all 431 visible objectives and 54 customized first-chapter icons");
                CheckArchived(bank,art,report,owned);
                report.status="PASS_PRELEVEL_GOAL_ART318";
            }catch(Exception error){report.error=error.Message;}
            finally{
                foreach(var value in owned)if(value)Object.DestroyImmediate(value);
                if(!string.IsNullOrWhiteSpace(path)){
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    File.WriteAllText(path,JsonUtility.ToJson(report,true)+"\n");
                }
                Debug.Log("HOTR318 "+report.status+" "+report.error);
                EditorApplication.Exit(report.status=="PASS_PRELEVEL_GOAL_ART318"?0:1);
            }
        }
    }
}
#endif
