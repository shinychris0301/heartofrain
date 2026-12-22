using System;
using System.Linq;
using UnityEngine;
using HeartOfTheRain.M46;

namespace HeartOfTheRain.App.Profile {
    [Serializable] public sealed class LegacyLevelGraphics117 {
        public int level,width,height;public string config,surface,mask,surfaceSHA256,maskSHA256;
    }
    [Serializable] sealed class LegacyGraphicsManifest117 {public LegacyLevelGraphics117[] entries;}
    // An attempt is bound to the exact source JSON hash, not board dimensions.
    // Retained versions are read-only and never silently replace unknown hashes.
    public static class VersionedLevel117 {
        public static bool MatchesNumber(LevelData level,int number)=>
            level!=null&&number>=1&&number<=CampaignProgression.MaxSupportedLevel&&level.globalLevel==number&&
            level.id==($"C{(number-1)/CampaignProgression.LevelsPerChapter+1:D2}_L")+number.ToString("D3");

        static TextAsset PalettePredecessor402(int number,string config){var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels402/C01_L"+number.ToString("D3"));return prior&&ProfileJson.Hash(prior.text)==config?prior:null;}
        static TextAsset RefillPredecessor(int number,string config){
            string path=number switch {
                138 => "HOTR_LegacyLevels400/C03_L138",
                146 => "HOTR_LegacyLevels401/C03_L146",
                _ => null
            };
            if(path==null)return null;
            var prior=Resources.Load<TextAsset>(path);
            return prior&&ProfileJson.Hash(prior.text)==config?prior:null;
        }

        static TextAsset ChapterEightPredecessor(int number, string config)
        {
            if (number < 351 || number > 400) return null;
            string levelId = $"C08_L{number:D3}";
            TextAsset match = null;
            foreach (var folder in new[] { "HOTR_LegacyLevelsChapterEightLayouts",
                "HOTR_LegacyLevelsChapterEightCounts", "HOTR_LegacyLevelsChapterEight" })
            {
                var previous = Resources.Load<TextAsset>($"{folder}/{levelId}");
                if (!previous || ProfileJson.Hash(previous.text) != config) continue;
                if (match && match.text != previous.text)
                    throw new InvalidOperationException("Saved board configuration is ambiguous");
                match = previous;
            }
            return match;
        }

        static LevelData CompatibleRefill(TextAsset current,LevelData prior){
            if(!current)return null;
            var updated=JsonUtility.FromJson<LevelData>(current.text);
            var entrances=updated.spawnPoints;
            updated.spawnPoints=prior.spawnPoints;
            bool compatible=JsonUtility.ToJson(updated)==JsonUtility.ToJson(prior);
            updated.spawnPoints=entrances;
            return compatible?updated:null;
        }
        static TextAsset FloorPredecessor409(int number,string config){
            if(number==50){
                foreach(var folder in new[]{"HOTR_LegacyLevels469","HOTR_LegacyLevels468","HOTR_LegacyLevels467"}){
                    var saved=Resources.Load<TextAsset>(folder+"/C01_L050");
                    if(saved&&ProfileJson.Hash(saved.text)==config)return saved;
                }
                return null;
            }
            if(number==49){
                foreach(var folder in new[]{"HOTR_LegacyLevels466","HOTR_LegacyLevels465","HOTR_LegacyLevels464"}){
                    var saved=Resources.Load<TextAsset>(folder+"/C01_L049");
                    if(saved&&ProfileJson.Hash(saved.text)==config)return saved;
                }
                return null;
            }
            if(number==48){
                var saved=Resources.Load<TextAsset>("HOTR_LegacyLevels463/C01_L048");
                return saved&&ProfileJson.Hash(saved.text)==config?saved:null;
            }
            if(number==47){
                foreach(var folder in new[]{"HOTR_LegacyLevels484","HOTR_LegacyLevels481","HOTR_LegacyLevels480","HOTR_LegacyLevels479","HOTR_LegacyLevels478","HOTR_LegacyLevels462","HOTR_LegacyLevels461","HOTR_LegacyLevels460"}){
                    var saved=Resources.Load<TextAsset>(folder+"/C01_L047");
                    if(saved&&ProfileJson.Hash(saved.text)==config)return saved;
                }
                return null;
            }
            if(number==45){foreach(var name in new[]{"HOTR_LegacyLevels458/C01_L045","HOTR_LegacyLevels457/C01_L045"}){var saved=Resources.Load<TextAsset>(name);if(saved&&ProfileJson.Hash(saved.text)==config)return saved;}return null;}if(number==27){foreach(var name in new[]{"HOTR_LegacyLevels439/C01_L027","HOTR_LegacyLevels438/C01_L027"}){var saved=Resources.Load<TextAsset>(name);if(saved&&ProfileJson.Hash(saved.text)==config)return saved;}return null;}string path=number==4?"HOTR_LegacyLevels409/C01_L004":number==5?"HOTR_LegacyLevels410/C01_L005":number==6?"HOTR_LegacyLevels411/C01_L006":number==8?"HOTR_LegacyLevels414/C01_L008":number==9?"HOTR_LegacyLevels415/C01_L009":number==10?"HOTR_LegacyLevels416/C01_L010":number==11?"HOTR_LegacyLevels417/C01_L011":number==12?"HOTR_LegacyLevels418/C01_L012":number==13?"HOTR_LegacyLevels419/C01_L013":number==14?"HOTR_LegacyLevels421/C01_L014":number==15?"HOTR_LegacyLevels422/C01_L015":number==16?"HOTR_LegacyLevels423/C01_L016":number==17?"HOTR_LegacyLevels424/C01_L017":number==18?"HOTR_LegacyLevels427/C01_L018":number==19?"HOTR_LegacyLevels428/C01_L019":number==20?"HOTR_LegacyLevels430/C01_L020":number==21?"HOTR_LegacyLevels431/C01_L021":number==22?"HOTR_LegacyLevels432/C01_L022":number==23?"HOTR_LegacyLevels433/C01_L023":number==24?"HOTR_LegacyLevels434/C01_L024":number==25?"HOTR_LegacyLevels435/C01_L025":number==26?"HOTR_LegacyLevels437/C01_L026":number==27?"HOTR_LegacyLevels438/C01_L027":number==28?"HOTR_LegacyLevels440/C01_L028":number==29?"HOTR_LegacyLevels441/C01_L029":number==30?"HOTR_LegacyLevels442/C01_L030":number==31?"HOTR_LegacyLevels443/C01_L031":number==32?"HOTR_LegacyLevels444/C01_L032":number==33?"HOTR_LegacyLevels445/C01_L033":number==34?"HOTR_LegacyLevels446/C01_L034":number==35?"HOTR_LegacyLevels447/C01_L035":number==36?"HOTR_LegacyLevels448/C01_L036":number==37?"HOTR_LegacyLevels449/C01_L037":number==38?"HOTR_LegacyLevels450/C01_L038":number==39?"HOTR_LegacyLevels451/C01_L039":number==40?"HOTR_LegacyLevels452/C01_L040":number==41?"HOTR_LegacyLevels453/C01_L041":number==42?"HOTR_LegacyLevels454/C01_L042":number==43?"HOTR_LegacyLevels455/C01_L043":number==44?"HOTR_LegacyLevels456/C01_L044":number==46?"HOTR_LegacyLevels459/C01_L046":null;if(path==null)return null;var prior=Resources.Load<TextAsset>(path);return prior&&ProfileJson.Hash(prior.text)==config?prior:null;}
        static bool SamePaletteGeometry402(TextAsset current,TextAsset prior){
            var a=JsonUtility.FromJson<LevelData>(current.text);var b=JsonUtility.FromJson<LevelData>(prior.text);
            if(a.globalLevel==12&&b.globalLevel==12){a.refillBelowFixedObstacles=b.refillBelowFixedObstacles=false;a.freeOpeningHammer=b.freeOpeningHammer=false;a.freeOpeningHammerX=b.freeOpeningHammerX=a.freeOpeningHammerY=b.freeOpeningHammerY=0;foreach(var o in a.obstacles)if(o.family=="crate")o.hp=0;foreach(var o in b.obstacles)if(o.family=="crate")o.hp=0;}
            if(a.globalLevel==13&&b.globalLevel==13){a.emeraldSleeveLayers=b.emeraldSleeveLayers=0;a.refillBelowFixedObstacles=b.refillBelowFixedObstacles=false;}
            if(a.globalLevel==14&&b.globalLevel==14){a.tileSeed=b.tileSeed=0;a.emeraldSleeveLayers=b.emeraldSleeveLayers=0;a.refillBelowFixedObstacles=b.refillBelowFixedObstacles=false;foreach(var o in a.obstacles)if(o.family=="emerald"&&o.x==0){o.y=0;o.reverse=false;}foreach(var o in b.obstacles)if(o.family=="emerald"&&o.x==0){o.y=0;o.reverse=false;}}
            if(a.globalLevel==15&&b.globalLevel==15){a.crateMatchContactVersion=b.crateMatchContactVersion=0;a.safeLockVersion=b.safeLockVersion=0;a.tileSeed=b.tileSeed=0;a.anchoredCrates=b.anchoredCrates=false;a.refillBelowFixedObstacles=b.refillBelowFixedObstacles=false;foreach(var o in a.obstacles){if(o.family=="crate")o.hp=1;if(o.family=="safe")o.color=2;}foreach(var o in b.obstacles){if(o.family=="crate")o.hp=1;if(o.family=="safe")o.color=2;}}
            if(a.globalLevel==16&&b.globalLevel==16)a.ghostReleaseLimitPerTurn=b.ghostReleaseLimitPerTurn=0;
            if(a.globalLevel==45&&b.globalLevel==45){a.floorTransportVersion=b.floorTransportVersion=0;a.guardianSealVersion442=b.guardianSealVersion442=0;a.guardianRayDirection452=b.guardianRayDirection452=0;a.laserPowerBarriers=b.laserPowerBarriers=false;a.fallingEggs=b.fallingEggs=false;a.refillBelowFixedObstacles=b.refillBelowFixedObstacles=false;foreach(var l in new[]{a,b}){var tiles=new System.Collections.Generic.List<GemCell>(l.initialTiles);foreach(var p in l.initialPowerUps??Array.Empty<OpeningPowerCell>())tiles.Add(new GemCell{x=p.x,y=p.y});l.initialTiles=tiles.Where(t=>t.x!=0||t.y>1).OrderBy(t=>t.y).ThenBy(t=>t.x).ToArray();l.initialPowerUps=Array.Empty<OpeningPowerCell>();}}
            if(a.globalLevel==b.globalLevel && (a.globalLevel==46 || a.globalLevel==47))
                return a.columns==b.columns && a.rows==b.rows &&
                    a.activeCells.Select(c=>c.y*a.columns+c.x).OrderBy(k=>k)
                    .SequenceEqual(b.activeCells.Select(c=>c.y*b.columns+c.x).OrderBy(k=>k));
            if(a.globalLevel==44&&b.globalLevel==44){a.cabinetColorVersion=b.cabinetColorVersion=0;a.cabinetHitLimitPerTurn=b.cabinetHitLimitPerTurn=0;a.fallingEggs=b.fallingEggs=false;a.refillBelowFixedObstacles=b.refillBelowFixedObstacles=false;foreach(var l in new[]{a,b}){var tiles=new System.Collections.Generic.List<GemCell>(l.initialTiles);foreach(var p in l.initialPowerUps??Array.Empty<OpeningPowerCell>())tiles.Add(new GemCell{x=p.x,y=p.y});l.initialTiles=tiles.OrderBy(t=>t.y).ThenBy(t=>t.x).ToArray();l.initialPowerUps=Array.Empty<OpeningPowerCell>();}}
            if(a.globalLevel==43&&b.globalLevel==43){a.eggBedTransportVersion455=b.eggBedTransportVersion455=0;a.fallingEggs=b.fallingEggs=false;a.refillBelowFixedObstacles=b.refillBelowFixedObstacles=false;}
            if(a.globalLevel==42&&b.globalLevel==42){a.fallingEggs=b.fallingEggs=false;a.anchoredCrates=b.anchoredCrates=false;a.refillBelowFixedObstacles=b.refillBelowFixedObstacles=false;foreach(var l in new[]{a,b}){foreach(var o in l.obstacles)if(o.family=="crate")o.hp=1;var tiles=new System.Collections.Generic.List<GemCell>(l.initialTiles);foreach(var p in l.initialPowerUps??Array.Empty<OpeningPowerCell>())tiles.Add(new GemCell{x=p.x,y=p.y});l.initialTiles=tiles.OrderBy(t=>t.y).ThenBy(t=>t.x).ToArray();l.initialPowerUps=Array.Empty<OpeningPowerCell>();}}
            if(a.globalLevel==41&&b.globalLevel==41){a.fallingEggs=b.fallingEggs=false;a.refillBelowFixedObstacles=b.refillBelowFixedObstacles=false;}
            if(a.globalLevel==40&&b.globalLevel==40)return a.columns==b.columns&&a.rows==b.rows&&a.activeCells.Select(c=>c.y*a.columns+c.x).OrderBy(k=>k).SequenceEqual(b.activeCells.Select(c=>c.y*b.columns+c.x).OrderBy(k=>k));
            if(a.globalLevel==39&&b.globalLevel==39)return a.columns==b.columns&&a.rows==b.rows&&a.activeCells.Select(c=>c.y*a.columns+c.x).OrderBy(k=>k).SequenceEqual(b.activeCells.Select(c=>c.y*b.columns+c.x).OrderBy(k=>k)); // Only the board mask is shared; actor layouts/rules recover from the exact predecessor.
            if(a.globalLevel==38&&b.globalLevel==38){a.cabinetColorVersion=b.cabinetColorVersion=0;a.cabinetHitLimitPerTurn=b.cabinetHitLimitPerTurn=0;a.floorTransportVersion=b.floorTransportVersion=0;a.anchoredCrates=b.anchoredCrates=false;a.refillBelowFixedObstacles=b.refillBelowFixedObstacles=false;foreach(var l in new[]{a,b}){var tiles=new System.Collections.Generic.List<GemCell>(l.initialTiles);foreach(var power in l.initialPowerUps??Array.Empty<OpeningPowerCell>())tiles.Add(new GemCell{x=power.x,y=power.y});l.initialTiles=tiles.OrderBy(t=>t.y).ThenBy(t=>t.x).ToArray();l.initialPowerUps=Array.Empty<OpeningPowerCell>();}}
            if(a.globalLevel==37&&b.globalLevel==37){a.emeraldVisualVersion449=b.emeraldVisualVersion449=0;a.refillBelowFixedObstacles=b.refillBelowFixedObstacles=false;foreach(var l in new[]{a,b}){var tiles=new System.Collections.Generic.List<GemCell>(l.initialTiles);foreach(var power in l.initialPowerUps??Array.Empty<OpeningPowerCell>())tiles.Add(new GemCell{x=power.x,y=power.y});l.initialTiles=tiles.OrderBy(t=>t.y).ThenBy(t=>t.x).ToArray();l.initialPowerUps=Array.Empty<OpeningPowerCell>();}}
            if(a.globalLevel==36&&b.globalLevel==36){a.cabinetColorVersion=b.cabinetColorVersion=0;a.cabinetHitLimitPerTurn=b.cabinetHitLimitPerTurn=0;a.ghostReleaseLimitPerTurn=b.ghostReleaseLimitPerTurn=0;a.floorTransportVersion=b.floorTransportVersion=0;a.refillBelowFixedObstacles=b.refillBelowFixedObstacles=false;a.introductionTitle=b.introductionTitle=a.introductionInstruction=b.introductionInstruction=null;foreach(var l in new[]{a,b}){var tiles=new System.Collections.Generic.List<GemCell>(l.initialTiles);foreach(var power in l.initialPowerUps??Array.Empty<OpeningPowerCell>())tiles.Add(new GemCell{x=power.x,y=power.y});l.initialTiles=tiles.OrderBy(t=>t.y).ThenBy(t=>t.x).ToArray();l.initialPowerUps=Array.Empty<OpeningPowerCell>();}}
            if(a.globalLevel==35&&b.globalLevel==35){a.guardianSealVersion442=b.guardianSealVersion442=0;a.laserPowerBarriers=b.laserPowerBarriers=false;foreach(var l in new[]{a,b}){var tiles=new System.Collections.Generic.List<GemCell>(l.initialTiles);foreach(var power in l.initialPowerUps??Array.Empty<OpeningPowerCell>())tiles.Add(new GemCell{x=power.x,y=power.y});l.initialTiles=tiles.OrderBy(t=>t.y).ThenBy(t=>t.x).ToArray();l.initialPowerUps=Array.Empty<OpeningPowerCell>();}}
            if(a.globalLevel==34&&b.globalLevel==34){a.cabinetColorVersion=b.cabinetColorVersion=0;a.refillBelowFixedObstacles=b.refillBelowFixedObstacles=false;}
            if(a.globalLevel==33&&b.globalLevel==33){a.ghostReleaseLimitPerTurn=b.ghostReleaseLimitPerTurn=0;a.refillBelowFixedObstacles=b.refillBelowFixedObstacles=false;}
            if(a.globalLevel==32&&b.globalLevel==32){a.emeraldSleeveLayers=b.emeraldSleeveLayers=0;a.emeraldBarVersion444=b.emeraldBarVersion444=0;foreach(var l in new[]{a,b})foreach(var o in l.obstacles){o.x=o.y==5?0:8;o.reverse=o.y==4;}}
            if((a.globalLevel==31&&b.globalLevel==31)||(a.globalLevel==32&&b.globalLevel==32)||(a.globalLevel==33&&b.globalLevel==33)||(a.globalLevel==34&&b.globalLevel==34)){a.soilClearVersion443=b.soilClearVersion443=0;foreach(var l in new[]{a,b}){var tiles=new System.Collections.Generic.List<GemCell>(l.initialTiles);foreach(var power in l.initialPowerUps??Array.Empty<OpeningPowerCell>())tiles.Add(new GemCell{x=power.x,y=power.y});l.initialTiles=tiles.OrderBy(t=>t.y).ThenBy(t=>t.x).ToArray();l.initialPowerUps=Array.Empty<OpeningPowerCell>();}}
            if(a.globalLevel==30&&b.globalLevel==30){a.cabinetColorVersion=b.cabinetColorVersion=0;a.laserPowerBarriers=b.laserPowerBarriers=false;a.guidedLaserOpening442=b.guidedLaserOpening442=false;a.guardianSealVersion442=b.guardianSealVersion442=0;a.introductionTitle=b.introductionTitle=null;a.introductionInstruction=b.introductionInstruction=null;foreach(var l in new[]{a,b}){var tiles=new System.Collections.Generic.List<GemCell>(l.initialTiles);foreach(var power in l.initialPowerUps??Array.Empty<OpeningPowerCell>())tiles.Add(new GemCell{x=power.x,y=power.y});l.initialTiles=tiles.OrderBy(t=>t.y).ThenBy(t=>t.x).ToArray();l.initialPowerUps=Array.Empty<OpeningPowerCell>();}}
            if(a.globalLevel==29&&b.globalLevel==29){foreach(var l in new[]{a,b})if(l.freeOpeningAtlas){foreach(var o in l.obstacles)if(o.x>=5)o.x--;foreach(var t in l.initialTiles)if(t.x==6&&t.y>=6&&t.y<10||t.x==4&&t.y<6)t.x=8;}a.cabinetColorVersion=b.cabinetColorVersion=0;a.freeOpeningAtlas=b.freeOpeningAtlas=false;foreach(var l in new[]{a,b}){var tiles=new System.Collections.Generic.List<GemCell>(l.initialTiles);foreach(var power in l.initialPowerUps??Array.Empty<OpeningPowerCell>())tiles.Add(new GemCell{x=power.x,y=power.y});l.initialTiles=tiles.OrderBy(t=>t.y).ThenBy(t=>t.x).ToArray();l.initialPowerUps=Array.Empty<OpeningPowerCell>();}}
            if(a.globalLevel==28&&b.globalLevel==28){a.refillBelowFixedObstacles=b.refillBelowFixedObstacles=false;foreach(var l in new[]{a,b}){var tiles=new System.Collections.Generic.List<GemCell>(l.initialTiles);foreach(var power in l.initialPowerUps??Array.Empty<OpeningPowerCell>())tiles.Add(new GemCell{x=power.x,y=power.y});l.initialTiles=tiles.OrderBy(t=>t.y).ThenBy(t=>t.x).ToArray();l.initialPowerUps=Array.Empty<OpeningPowerCell>();}foreach(var list in new[]{a.obstacles,b.obstacles})foreach(var o in list){if(o.family=="emerald"&&o.reverse){o.x-=o.hp-1;o.reverse=false;}if(o.family=="crate")o.hp=1;}}
            if(a.globalLevel==26&&b.globalLevel==26)a.tileSeed=b.tileSeed=0;
            if(a.globalLevel==27&&b.globalLevel==27){a.tileSeed=b.tileSeed=0;a.movesProposal=b.movesProposal=0;a.ghostReleaseLimitPerTurn=b.ghostReleaseLimitPerTurn=0;a.spiritRefillVersion=b.spiritRefillVersion=0;a.refillBelowFixedObstacles=b.refillBelowFixedObstacles=false;}
            if(a.globalLevel==25&&b.globalLevel==25){a.tileSeed=b.tileSeed=0;a.safeLockVersion=b.safeLockVersion=0;a.cabinetColorVersion=b.cabinetColorVersion=0;foreach(var o in a.obstacles)if(o.family=="safe")o.color=4;foreach(var o in b.obstacles)if(o.family=="safe")o.color=4;}
            if(a.globalLevel==24&&b.globalLevel==24){a.tileSeed=b.tileSeed=0;a.cabinetColorVersion=b.cabinetColorVersion=0;a.cabinetHitLimitPerTurn=b.cabinetHitLimitPerTurn=0;a.ghostReleaseLimitPerTurn=b.ghostReleaseLimitPerTurn=0;}
            if(a.globalLevel==23&&b.globalLevel==23){a.tileSeed=b.tileSeed=0;a.freeOpeningAxe=b.freeOpeningAxe=false;a.cabinetColorVersion=b.cabinetColorVersion=0;a.cabinetHitLimitPerTurn=b.cabinetHitLimitPerTurn=0;}
            if(a.globalLevel==22&&b.globalLevel==22){a.tileSeed=b.tileSeed=0;a.guidedOpeningAxe=b.guidedOpeningAxe=false;a.cabinetColorVersion=b.cabinetColorVersion=0;a.cabinetHitLimitPerTurn=b.cabinetHitLimitPerTurn=0;}
            if(a.globalLevel==21&&b.globalLevel==21){a.tileSeed=b.tileSeed=0;a.cabinetColorVersion=b.cabinetColorVersion=0;a.cabinetHitLimitPerTurn=b.cabinetHitLimitPerTurn=0;}
            if(a.globalLevel==20&&b.globalLevel==20){a.tileSeed=b.tileSeed=0;a.safeRevealContactVersion=b.safeRevealContactVersion=0;}
            if(a.globalLevel==19&&b.globalLevel==19){a.tileSeed=b.tileSeed=0;a.emeraldSleeveLayers=b.emeraldSleeveLayers=0;a.ghostReleaseLimitPerTurn=b.ghostReleaseLimitPerTurn=0;}
            if(a.globalLevel==18&&b.globalLevel==18){a.tileSeed=b.tileSeed=0;a.ghostReleaseLimitPerTurn=b.ghostReleaseLimitPerTurn=0;}
            if(a.globalLevel==17&&b.globalLevel==17){a.tileSeed=b.tileSeed=0;a.guidedOpeningRam=b.guidedOpeningRam=false;a.ghostReleaseLimitPerTurn=b.ghostReleaseLimitPerTurn=0;foreach(var o in a.obstacles)if(o.family=="crate")o.hp=1;foreach(var o in b.obstacles)if(o.family=="crate")o.hp=1;}
            a.tilePaletteVersion=b.tilePaletteVersion=0;a.activeColors=b.activeColors=null;
            a.floorTransportVersion=b.floorTransportVersion=0; // rule revision does not change geometry
            foreach(var p in a.initialTiles)p.color=0;foreach(var p in b.initialTiles)p.color=0;
            return JsonUtility.ToJson(a)==JsonUtility.ToJson(b);
        }
        public static void ValidateGraphics(LegacyLevelGraphics117 graphics,int number,string config){
            if(graphics==null||graphics.level!=number||graphics.config!=config||graphics.width<1||graphics.height<1||
               string.IsNullOrEmpty(graphics.surface)||string.IsNullOrEmpty(graphics.mask)||graphics.surface==graphics.mask||
               !graphics.surface.StartsWith("M48Textures/",StringComparison.Ordinal)||!graphics.mask.StartsWith("M48Textures/",StringComparison.Ordinal))
                throw new InvalidOperationException("Saved board graphics are unavailable");
            var surface=Resources.Load<Texture2D>(graphics.surface);var mask=Resources.Load<Texture2D>(graphics.mask);
            if(!surface||!mask||surface.width!=graphics.width||surface.height!=graphics.height||mask.width!=graphics.width||mask.height!=graphics.height)
                throw new InvalidOperationException("Saved board graphics do not match");
        }
        // A null result uses the active graphics. A historical JSON uses only
        // the matching original pair; a missing binding never silently falls back.
        public static LegacyLevelGraphics117 ResolveGraphics(M46Assets assets,int number,string config){
            if(!assets||assets.levels==null||number<1||number>assets.levels.Length||string.IsNullOrEmpty(config))throw new InvalidOperationException("Saved board configuration is unavailable");
            var current=assets.levels[number-1];if(current&&ProfileJson.Hash(current.text)==config)return null;
            // Chapter 8 generates both graphics from the saved level's playable cells.
            if (ChapterEightPredecessor(number, config)) return null;
            var refillPrior=RefillPredecessor(number,config);
            if(refillPrior){
                if(CompatibleRefill(current,JsonUtility.FromJson<LevelData>(refillPrior.text))==null)
                    throw new InvalidOperationException("Saved refill board geometry changed");
                return null;
            }
            var floorPrior=FloorPredecessor409(number,config);
            if(floorPrior){
                // Archived Level45 definitions generate their own floor surface and mask
                // from their exact resolved geometry; they do not reuse the current PNG.
                if(number==45){var saved=JsonUtility.FromJson<LevelData>(floorPrior.text);if(saved.columns==9&&saved.rows==11&&saved.activeCells.Length==85&&saved.goals.Any(g=>g.family=="floor"&&g.count==81))return null;}
                // These saves generate their own floor surface and mask.
                if(number>=47&&number<=50)return null;
                if(!SamePaletteGeometry402(current,floorPrior))throw new InvalidOperationException("Saved floor board geometry changed");return null;}
            var palettePrior=PalettePredecessor402(number,config);
            if(palettePrior){if(!SamePaletteGeometry402(current,palettePrior))throw new InvalidOperationException("Saved palette board geometry changed");return null;}
            var original=Resources.Load<TextAsset>("HOTR_LegacyLevels117/C01_L"+number.ToString("D3"));
            if(number==3&&(!original||ProfileJson.Hash(original.text)!=config)){
                // The pre-reference diamond opening may own an unfinished attempt.
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels251/C01_L003");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels251/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==2&&(!original||ProfileJson.Hash(original.text)!=config)){
                // Review 245's 9x9 Level 2 may still own a saved attempt.
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels249/C01_L002");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels249/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==1&&(!original||ProfileJson.Hash(original.text)!=config)){
                // The unpublished opening-balance preview can have a saved
                // attempt. Retain its exact JSON and its unchanged 9x9 art.
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels245/C01_L001");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels245/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if((number==4||number==7)&&(!original||ProfileJson.Hash(original.text)!=config)){
                // The pre-integration campaign boards may own saved or server-bound attempts.
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels265/C01_L"+number.ToString("D3"));
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels265/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=2)throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[number==4?0:1];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==5&&(!original||ProfileJson.Hash(original.text)!=config)){
                // The 9x9 moss board can still own a saved or server-bound attempt.
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels267/C01_L005");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels267/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==6&&(!original||ProfileJson.Hash(original.text)!=config)){
                // The previous 9x9 crate-and-moss board may own a saved attempt.
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels268/C01_L006");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels268/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==8&&(!original||ProfileJson.Hash(original.text)!=config)){
                // The prior 9x9 crate/stone board may own an unfinished attempt.
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels277/C01_L008");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels277/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==9&&(!original||ProfileJson.Hash(original.text)!=config)){
                // The prior 9x9 moss/stone board may own an unfinished attempt.
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels278/C01_L009");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels278/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==10&&(!original||ProfileJson.Hash(original.text)!=config)){
                // The pre-Safe 9x9 board may own an unfinished attempt.
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels280/C01_L010");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels280/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==11&&(!original||ProfileJson.Hash(original.text)!=config)){
                // The prior 9x11 crate/pail board may own an unfinished attempt.
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels281/C01_L011");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels281/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==12&&(!original||ProfileJson.Hash(original.text)!=config)){
                // The former 9x11 crate/pail board can own an unfinished attempt.
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels282/C01_L012");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels282/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==13&&(!original||ProfileJson.Hash(original.text)!=config)){
                // Keep the former crate/stone/pail board for unfinished attempts.
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels283/C01_L013");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels283/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==14&&(!original||ProfileJson.Hash(original.text)!=config)){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels292/C01_L014");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels292/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==15&&(!original||ProfileJson.Hash(original.text)!=config)){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels321/C01_L015");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels321/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==17&&(!original||ProfileJson.Hash(original.text)!=config)){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels323/C01_L017");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels323/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==21&&(!original||ProfileJson.Hash(original.text)!=config)){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels330/C01_L021");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels330/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==22&&(!original||ProfileJson.Hash(original.text)!=config)){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels331/C01_L022");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels331/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==23&&(!original||ProfileJson.Hash(original.text)!=config)){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels333/C01_L023");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels333/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==24&&(!original||ProfileJson.Hash(original.text)!=config)){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels334/C01_L024");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels334/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==25&&(!original||ProfileJson.Hash(original.text)!=config)){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels335/C01_L025");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels335/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==26&&(!original||ProfileJson.Hash(original.text)!=config)){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels337/C01_L026");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels337/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==27&&(!original||ProfileJson.Hash(original.text)!=config)){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels338/C01_L027");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels338/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==28&&(!original||ProfileJson.Hash(original.text)!=config)){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels340/C01_L028");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels340/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==29&&(!original||ProfileJson.Hash(original.text)!=config)){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels341/C01_L029");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels341/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==30&&(!original||ProfileJson.Hash(original.text)!=config)){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels342/C01_L030");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels342/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==41&&(!original||ProfileJson.Hash(original.text)!=config)){
                // Preserve the 9x9 draft board and its own mask for attempts
                // started before the reference-informed egg opening.
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels356/C01_L041");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels356/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==42&&(!original||ProfileJson.Hash(original.text)!=config)){
                // Preserve the former 9x9 draft and its 606x606 mask for
                // attempts started before the egg/crate bank opening.
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels358/C01_L042");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels358/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==43&&(!original||ProfileJson.Hash(original.text)!=config)){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels359/C01_L043");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels359/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==44&&(!original||ProfileJson.Hash(original.text)!=config)){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels360/C01_L044");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels360/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==45&&(!original||ProfileJson.Hash(original.text)!=config)){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels361/C01_L045");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels361/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==46&&(!original||ProfileJson.Hash(original.text)!=config)){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels362/C01_L046");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels362/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==47&&(!original||ProfileJson.Hash(original.text)!=config)){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels363/C01_L047");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels363/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==48&&(!original||ProfileJson.Hash(original.text)!=config)){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels364/C01_L048");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels364/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==49&&(!original||ProfileJson.Hash(original.text)!=config)){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels365/C01_L049");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels365/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(number==50&&(!original||ProfileJson.Hash(original.text)!=config)){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels368/C01_L050");
                if(prior&&ProfileJson.Hash(prior.text)==config){
                    var manifestText=Resources.Load<TextAsset>("HOTR_LegacyLevels368/Graphics");
                    var priorManifest=manifestText?JsonUtility.FromJson<LegacyGraphicsManifest117>(manifestText.text):null;
                    if(priorManifest==null||priorManifest.entries==null||priorManifest.entries.Length!=1)
                        throw new InvalidOperationException("Saved board graphics are unavailable");
                    var priorGraphics=priorManifest.entries[0];ValidateGraphics(priorGraphics,number,config);return priorGraphics;
                }
            }
            if(!original||ProfileJson.Hash(original.text)!=config)throw new InvalidOperationException("Saved board configuration is unavailable");
            var text=Resources.Load<TextAsset>("HOTR_LegacyLevels117/Graphics");
            var manifest=text?JsonUtility.FromJson<LegacyGraphicsManifest117>(text.text):null;
            if(manifest==null||manifest.entries==null||manifest.entries.Length!=50)throw new InvalidOperationException("Saved board graphics are unavailable");
            var graphics=manifest.entries[number-1];ValidateGraphics(graphics,number,config);return graphics;
        }
        // Local Continue may apply the refill fix while keeping the checkpoint
        // and its original attempt receipt. Server attempts remain hash-pinned.
        public static LevelData ResolveLocalContinue(M46Assets assets,int number,string config){
            var saved=Resolve(assets,number,config);
            return RefillPredecessor(number,config)
                ?CompatibleRefill(assets.levels[number-1],saved)??saved
                :saved;
        }

        public static LevelData Resolve(M46Assets assets,int number,string config){
            if(!assets||assets.levels==null||number<1||number>assets.levels.Length||string.IsNullOrEmpty(config))
                throw new InvalidOperationException("Saved board configuration is unavailable");
            var current=assets.levels[number-1];
            TextAsset selected=current&&ProfileJson.Hash(current.text)==config?current:null;
            if (!selected) selected = ChapterEightPredecessor(number, config);
            if(!selected)selected=RefillPredecessor(number,config);
            if(!selected)selected=FloorPredecessor409(number,config);
            if(!selected)selected=PalettePredecessor402(number,config);
            if(!selected){
                var legacy=Resources.Load<TextAsset>("HOTR_LegacyLevels117/C01_L"+number.ToString("D3"));
                if(legacy&&ProfileJson.Hash(legacy.text)==config)selected=legacy;
            }
            if(!selected&&number==1){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels245/C01_L001");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==2){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels249/C01_L002");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==3){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels251/C01_L003");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&(number==4||number==7)){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels265/C01_L"+number.ToString("D3"));
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==5){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels267/C01_L005");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==6){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels268/C01_L006");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==8){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels277/C01_L008");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==9){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels278/C01_L009");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==10){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels280/C01_L010");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==11){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels281/C01_L011");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==12){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels282/C01_L012");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==13){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels283/C01_L013");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==14){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels292/C01_L014");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==15){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels321/C01_L015");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==17){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels323/C01_L017");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==21){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels330/C01_L021");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==22){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels331/C01_L022");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==23){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels333/C01_L023");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==24){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels334/C01_L024");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==25){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels335/C01_L025");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==26){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels337/C01_L026");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==27){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels338/C01_L027");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==28){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels340/C01_L028");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==29){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels341/C01_L029");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==30){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels342/C01_L030");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==41){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels356/C01_L041");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==42){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels358/C01_L042");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==43){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels359/C01_L043");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==44){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels360/C01_L044");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==45){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels361/C01_L045");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==46){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels362/C01_L046");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==47){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels363/C01_L047");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==48){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels364/C01_L048");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==49){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels365/C01_L049");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected&&number==50){
                var prior=Resources.Load<TextAsset>("HOTR_LegacyLevels368/C01_L050");
                if(prior&&ProfileJson.Hash(prior.text)==config)selected=prior;
            }
            if(!selected)throw new InvalidOperationException("Saved board configuration is unavailable");
            var level=JsonUtility.FromJson<LevelData>(selected.text);
            if(!MatchesNumber(level,number))
                throw new InvalidOperationException("Saved board configuration is invalid");
            return level;
        }
    }
}
