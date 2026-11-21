#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using HeartOfTheRain.App.Profile;
using UnityEditor;
using UnityEngine;
namespace HeartOfTheRain.Verification {
    public static class FourTiles402Verification {
        [Serializable] sealed class Proposal {public int level;public int[] palette,map;public GemCell[] tiles;public int changedTiles;public string sourceHash;}
        [Serializable] sealed class Trial {public uint seed;public string policy,status,error;public int actions,remainingGoals,remainingMoves;}
        [Serializable] sealed class PathTrial {public uint seed;public string status;public ReplayMove[] path;}
        [Serializable] sealed class Row {public int level,changedTiles;public string sourceHash,status="PASS",error="";public List<Trial> trials=new List<Trial>();}
        [Serializable] sealed class Report {public string status="FAIL_FOUR_TILES402",error="",scope="Native Unity imports and live production model; four regular tiles, saved-attempt migration and unchanged geometry/economy. Forward-only diagnostic players are not human balance certification.";public int checks,levels,trialFaults,profileMigrations;public List<Row> rows=new List<Row>();public List<Proposal> proposals=new List<Proposal>();}
        static Report report;
        static string Out=>Environment.GetEnvironmentVariable("HOTR_REVIEW402_OUTPUT")??"../Verification/Evidence/GoldenHeart/Review402";
        static void Need(bool yes,string why){report.checks++;if(!yes)throw new InvalidOperationException(why);}
        static bool Allowed(BoardSnapshot b)=>b.pieces.All(p=>p.family!="gem"||RegularTiles402.Contains(p.color));
        static void MergeRepair(){
            var cells=new List<Cell>();var tiles=new List<GemCell>();int[] colors={0,4,0,1,2,5,2,1};
            for(int y=0;y<3;y++)for(int x=0;x<3;x++){cells.Add(new Cell(x,y));if(x!=2||y!=2)tiles.Add(new GemCell{x=x,y=y,color=colors[tiles.Count]});}
            var level=new LevelData{id="Palette402Fixture",globalLevel=1,columns=3,rows=3,movesProposal=20,tileSeed=402,activeCells=cells.ToArray(),spawnPoints=new[]{new Cell(0,2),new Cell(1,2)},initialTiles=tiles.ToArray(),activeColors=new[]{0,1,2,3,4,5},obstacles=new[]{new ObstacleCell{x=2,y=2,family="crate",hp=1}},goals=new[]{new Goal{family="crate",count=1}}};
            var before=new BoardModel(level).Checkpoint();var migrated=BoardModel.FromGameplayCheckpoint402(level,before);migrated.ValidateCampaignOpening();Preserved(before,migrated.Checkpoint());
            Need(migrated.Pieces.Values.Where(p=>p.family=="gem").Select(p=>p.color).Distinct().Count()>1,"Merged legacy colors are repaired without free matches");
            var bad=JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(before));bad.board.pieces.First(p=>p.family=="gem").color=-5;bool rejected=false;
            try{BoardModel.FromGameplayCheckpoint402(level,bad);}catch(InvalidOperationException){rejected=true;}Need(rejected,"Invalid checkpoint colors are rejected before palette repair");
            level.tilePaletteVersion=2;rejected=false;try{RegularTiles402.Upgrade(level);}catch(ArgumentException){rejected=true;}Need(rejected,"Unknown palette versions are never silently downgraded");
            level.tilePaletteVersion=1;level.activeColors=new[]{1,1,4,5};var unique=RegularTiles402.Upgrade(level);Need(unique.activeColors.Distinct().Count()==4&&unique.activeColors.All(RegularTiles402.Contains),"Duplicate input palettes cannot bypass the four-type contract");
        }
        static void RefreshReplays(M46Assets assets,MethodInfo play){
            string path="Assets/HeartOfTheRain/M48/Resources/HOTR_Playtests/Campaign_Replays.json";var bytes=File.ReadAllBytes(path);var set=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(path));
            Directory.CreateDirectory(Path.Combine(Out,"Before"));string backup=Path.Combine(Out,"Before/Campaign_Replays.json");if(!File.Exists(backup))File.WriteAllBytes(backup,bytes);
            foreach(var run in set.runs){
                var level=JsonUtility.FromJson<LevelData>(assets.levels[run.level-1].text);var model=new BoardModel(level,(uint)run.seed);var moves=new List<ReplayMove>();bool accepted=true;
                foreach(var old in run.actions){if(model.Status!="Playing")break;var move=new ReplayMove{kind=old.kind,ax=old.ax,ay=old.ay,bx=old.bx,by=old.by,before=CampaignReplayRules.Fingerprint(model)};var result=move.kind=="tap"?model.Tap(move.ax,move.ay):model.Swap(move.ax,move.ay,move.bx,move.by);if(!result.accepted){accepted=false;break;}move.after=CampaignReplayRules.Fingerprint(model);moves.Add(move);}
                if(!accepted||model.Status!="Won"){
                    PathTrial win=null;for(int offset=0;offset<24&&win==null;offset++){
                        var result=play.Invoke(null,new object[]{level,(uint)(level.tileSeed+offset*7919),"visible"});var trial=JsonUtility.FromJson<PathTrial>(JsonUtility.ToJson(result));if(trial.status=="Won")win=trial;
                    }
                    Need(win!=null,"A legal four-tile QA clear exists for replay "+run.level);run.seed=(int)win.seed;model=new BoardModel(level,win.seed);moves.Clear();
                    foreach(var old in win.path){var move=new ReplayMove{kind=old.kind,ax=old.ax,ay=old.ay,bx=old.bx,by=old.by,before=CampaignReplayRules.Fingerprint(model)};var result=move.kind=="tap"?model.Tap(move.ax,move.ay):model.Swap(move.ax,move.ay,move.bx,move.by);Need(result.accepted,"Refreshed QA action accepted");move.after=CampaignReplayRules.Fingerprint(model);moves.Add(move);}
                }
                Need(model.Status=="Won"&&model.Goals.Values.All(n=>n==0),"Refreshed QA sequence genuinely clears its level");run.actions=moves.ToArray();run.budget=level.movesProposal;
            }
            var checkedRuns=CampaignValidation.Run(assets.levels.Select(t=>JsonUtility.FromJson<LevelData>(t.text)).ToArray(),set);Need(checkedRuns.errors.Count==0,"All retained QA replays verify against the four-tile campaign");
            set.scope="Four-tile policy402 legal model clears, not human difficulty approval or a player-facing replay feature.";set.milestone="Four regular tiles402";
            File.WriteAllText(path,JsonUtility.ToJson(set,true));File.WriteAllText(Path.Combine(Out,"ReplayChecks.json"),JsonUtility.ToJson(checkedRuns,true));
        }
        static void Preserved(BoardCheckpoint before,BoardCheckpoint after){
            Need(before.random==after.random&&before.nextId==after.nextId&&before.board.moves==after.board.moves&&before.board.turn==after.board.turn&&before.board.status==after.board.status,"Migration retains RNG, identities and progress");
            Need(JsonUtility.ToJson(new BoardSnapshot{goals=before.board.goals,coveredFloorCells=before.board.coveredFloorCells})==JsonUtility.ToJson(new BoardSnapshot{goals=after.board.goals,coveredFloorCells=after.board.coveredFloorCells}),"Migration retains all targets and floor state");
            var old=before.board.pieces.OrderBy(p=>p.id).ToArray();var fresh=after.board.pieces.OrderBy(p=>p.id).ToArray();
            Need(old.Length==fresh.Length&&old.Zip(fresh,(a,b)=>a.id==b.id&&a.x==b.x&&a.y==b.y&&a.family==b.family&&a.power==b.power&&a.hp==b.hp&&(a.family=="gem"||a.family=="power"||a.color==b.color)).All(v=>v),"Migration only changes regular colors, preserving obstacle stages and powers");
            Need(after.tilePaletteVersion==1&&Allowed(after.board),"Migrated checkpoint explicitly owns only four regular types");
        }
        static void Migrate(LevelData legacy){
            var model=new BoardModel(legacy);var before=model.Checkpoint();var raw=JsonUtility.ToJson(before);string levelRaw=JsonUtility.ToJson(legacy);
            var fresh=BoardModel.FromGameplayCheckpoint402(legacy,before);Preserved(before,fresh.Checkpoint());
            Need(raw==JsonUtility.ToJson(before)&&levelRaw==JsonUtility.ToJson(legacy),"Migration does not mutate saved input or retained definition");
            Need(CampaignReplayRules.Fingerprint(fresh)==CampaignReplayRules.Fingerprint(BoardModel.FromCheckpoint(legacy,fresh.Checkpoint())),"Migration is idempotent across a save/reload");report.profileMigrations++;
            if(!model.OpeningRamPending&&!model.OpeningAxePending&&model.Pieces.Values.Any(p=>p.family=="gem")){
                var target=model.Pieces.Values.First(p=>p.family=="gem");model.UseBooster(BoosterKind.Hammer,target.x,target.y,new BoosterInventory());
                before=model.Checkpoint();fresh=BoardModel.FromGameplayCheckpoint402(legacy,before);Preserved(before,fresh.Checkpoint());report.profileMigrations++;
            }
        }
        static void Work(bool prepare){
            report=new Report();int exit=1;Directory.CreateDirectory(Out);
            try{
                var assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");Need(assets!=null&&assets.levels.Length==50,"Actual fifty-level M48 binding");
                if(!prepare)Need(assets.bodies.Count(b=>b.key.StartsWith("tile",StringComparison.Ordinal))==4&&!assets.bodies.Any(b=>b.key=="tile0"||b.key=="tile3"),"Active visual catalog contains exactly the four approved tile bindings");
                var play=typeof(CampaignPlayerReview400).GetMethod("Play",BindingFlags.NonPublic|BindingFlags.Static);
                foreach(var asset in assets.levels){
                    var legacyText=Resources.Load<TextAsset>("HOTR_LegacyLevels402/C01_L"+JsonUtility.FromJson<LevelData>(asset.text).globalLevel.ToString("D3"));Need(legacyText!=null,"Predecessor retained before edits");
                    var legacy=JsonUtility.FromJson<LevelData>(legacyText.text);var current=JsonUtility.FromJson<LevelData>(asset.text);
                    var level=prepare?RegularTiles402.Upgrade(legacy):current;var board=new BoardModel(level);board.ValidateCampaignOpening();
                    Need(level.tilePaletteVersion==1&&level.activeColors.Length==4&&level.activeColors.All(RegularTiles402.Contains)&&Allowed(board.Snapshot()),"Only the approved four types appear in opening "+level.globalLevel);
                    var tiles=legacy.initialTiles.Select(p=>new GemCell{x=p.x,y=p.y,color=board.At(p.x,p.y).color}).ToArray();
                    var proposal=new Proposal{level=level.globalLevel,palette=level.activeColors,map=RegularTiles402.Mapping(legacy),tiles=tiles,sourceHash=ProfileJson.Hash(legacyText.text),changedTiles=tiles.Zip(legacy.initialTiles,(a,b)=>a.color==b.color?0:1).Sum()};
                    report.proposals.Add(proposal);report.levels++;
                    if(prepare)continue;
                    Need(current.initialTiles.Zip(tiles,(a,b)=>a.x==b.x&&a.y==b.y&&a.color==b.color).All(v=>v),"Authored opening matches its repaired four-tile model");
                    Migrate(legacy);
                    Need(VersionedLevel117.Resolve(assets,level.globalLevel,proposal.sourceHash).id==legacy.id,"Exact predecessor remains addressable");
                    Need(VersionedLevel117.ResolveGraphics(assets,level.globalLevel,proposal.sourceHash)==null,"Palette-only predecessor reuses verified unchanged geometry");
                    using(var bank=new M46AtlasBank(assets)){
                        var needed=bank.CommonResources(board.Snapshot(),level.activeColors);
                        Need(!needed.Contains("HOTR_GameplayR2/Tiles/Tile_Lantern")&&!needed.Contains("HOTR_GameplayR2/Tiles/Tile_Amethyst"),"Removed tile artwork is not warmed for gameplay");
                        var view=new BoardPresentation{columns=level.columns,rows=level.rows};
                        Need(!view.Sample(null,board.Snapshot(),0,0).Any(d=>d.key=="tile0"||d.key=="tile3"),"Removed tile bodies are never drawn");
                    }
                    var row=new Row{level=level.globalLevel,sourceHash=ProfileJson.Hash(asset.text),changedTiles=proposal.changedTiles};report.rows.Add(row);
                    foreach(int offset in new[]{0,7919,15838})foreach(string policy in new[]{"visible","random"}){
                        var result=play.Invoke(null,new object[]{level,(uint)(level.tileSeed+offset),policy});var trial=JsonUtility.FromJson<Trial>(JsonUtility.ToJson(result));row.trials.Add(trial);
                        if(trial.status=="FAULT"||!string.IsNullOrEmpty(trial.error))report.trialFaults++;
                        if(offset==0&&policy=="visible")File.WriteAllText(Path.Combine(Out,"L"+level.globalLevel.ToString("D3")+"_Route.json"),JsonUtility.ToJson(result,true));
                    }
                }
                if(!prepare){
                    MergeRepair();RefreshReplays(assets,play);
                    Need(report.trialFaults==0,"All 300 forward-only four-tile trials retain model invariants");
                    var legacy=JsonUtility.FromJson<LevelData>(Resources.Load<TextAsset>("HOTR_LegacyLevels402/C01_L041").text);var state=new BoardModel(legacy).Checkpoint();state.board.moves=0;state.board.status="Out of moves";
                    var resumed=BoardModel.FromGameplayCheckpoint402(legacy,state);resumed.ApplyContinue("review402_saved_continue",5);Need(resumed.Moves==5&&Allowed(resumed.Snapshot()),"Old exhausted board migrates and continues without losing targets");
                }
                report.status=prepare?"PASS_PALETTE402_PROPOSAL":"PASS_FOUR_TILES402";exit=0;
            }catch(Exception e){report.error=e.ToString();}
            File.WriteAllText(Path.Combine(Out,prepare?"PaletteProposal.json":"FourTileChecks.json"),JsonUtility.ToJson(report,true));Debug.Log(report.status+" "+report.error);EditorApplication.Exit(exit);
        }
        public static void Prepare()=>Work(true);
        public static void Run()=>Work(false);
        public static void Compatibility(){report=new Report();int exit=1;try{MergeRepair();report.status="PASS_FOUR_TILES402_EDGE_CASES";exit=0;}catch(Exception e){report.error=e.ToString();}Directory.CreateDirectory(Out);File.WriteAllText(Path.Combine(Out,"CompatibilityChecks.json"),JsonUtility.ToJson(report,true));EditorApplication.Exit(exit);}
    }
}
#endif
