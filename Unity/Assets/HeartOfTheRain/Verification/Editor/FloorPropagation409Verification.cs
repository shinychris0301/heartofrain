#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.App.Profile;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class FloorPropagation409Verification {
        [Serializable] sealed class Move {public string kind;public int ax,ay,bx,by;}
        [Serializable] sealed class Route {public Move[] path;}
        [Serializable] sealed class Case {public string name;public int covered,powerPhases,timedChanges;}
        [Serializable] sealed class Report {public string status="RUNNING",error="";public List<string> checks=new List<string>();public List<Case> cases=new List<Case>();public List<Move> clearRoute=new List<Move>();public int movesLeft;}
        static Report report;static LevelData original;
        static void Need(bool yes,string why){if(!yes)throw new InvalidOperationException(why);report.checks.Add(why);}
        static int K(int x,int y)=>y*9+x;
        static LevelData Fixture(params Cell[] seeds){var l=JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(original));l.coveredFloorCells=seeds;l.goals=new[]{new Goal{family="floor",count=l.activeCells.Length-seeds.Length}};return l;}
        static HashSet<int> Covered(BoardSnapshot s)=>new HashSet<int>(s.coveredFloorCells.Select(c=>K(c.x,c.y)));
        static HashSet<int> Line(int start,int end,int fixedValue,bool vertical)=>new HashSet<int>(Enumerable.Range(start,end-start+1).Select(i=>vertical?K(fixedValue,i):K(i,fixedValue)));
        static void ValidateTurn(BoardModel board,TurnResult turn,string name){
            Need(turn.accepted,name+" accepted");board.Validate();
            foreach(var s in turn.steps){Need(Covered(s.before).IsSubsetOf(Covered(s.after))&&s.after.goals.Single(g=>g.family=="floor").count==77-s.after.coveredFloorCells.Length,name+" phase keeps exact floor state");Need(s.floorChanges.All(c=>board.Inside(c.x,c.y)&&c.time>=0&&!float.IsNaN(c.time)),name+" timed floor stays inside mask");}
            var playback=BoardPlayback.Build(turn.steps,board.Level);var view=new BoardPresentation{columns=9,rows=9};
            foreach(var s in playback){var before=Covered(s.before);foreach(float age in new[]{0f,.05f,.25f,.5f,1f,2f,4f}){
                    var keys=new HashSet<int>(before);foreach(var c in s.floorChanges)if(c.time<=age+.00001f)keys.Add(K(c.x,c.y));int expected=77-keys.Count;Need(view.DisplayGoalsLive(s,s.before,age).Single(g=>g.family=="floor").count==expected,name+" HUD and timed coverage agree");
                }}
            var copy=BoardModel.FromCheckpoint(board.Level,board.Checkpoint());Need(JsonUtility.ToJson(copy.Checkpoint())==JsonUtility.ToJson(board.Checkpoint()),name+" saves exactly once");
        }
        static void Shot(string name,int x,int y,bool vertical,Cell[] seeds,HashSet<int> expected){
            var b=new BoardModel(Fixture(seeds),759);Need(b.InjectReviewPower(x,y,vertical?5:4),name+" fixture power");var turn=b.Tap(x,y);ValidateTurn(b,turn,name);var power=turn.steps.First(s=>s.kind=="power");Need(Covered(power.after).SetEquals(expected),name+" paints only the traversed remainder of each ray");
            report.cases.Add(new Case{name=name,covered=power.after.coveredFloorCells.Length,powerPhases=turn.steps.Count(s=>s.kind=="power"),timedChanges=power.floorChanges.Count});
        }
        public static void Run(){
            string output=Environment.GetEnvironmentVariable("HOTR_REVIEW409_OUTPUT");if(string.IsNullOrEmpty(output))throw new InvalidOperationException("E: output required");Directory.CreateDirectory(output);report=new Report();int exit=1;
            try{
                original=JsonUtility.FromJson<LevelData>(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L004.json").text);
                Need(original.floorTransportVersion==1,"Active Level 4 opts into transported coverage");
                Shot("Right pickup",1,4,false,new[]{new Cell(4,4)},Line(4,8,4,false));
                Shot("Left pickup",7,4,false,new[]{new Cell(4,4)},Line(0,4,4,false));
                Shot("Up pickup",4,1,true,new[]{new Cell(4,4)},Line(4,8,4,true));
                Shot("Down pickup",4,7,true,new[]{new Cell(4,4)},Line(0,4,4,true));
                var two=Line(0,2,4,false);two.UnionWith(Line(6,8,4,false));Shot("Independent opposite rays",4,4,false,new[]{new Cell(2,4),new Cell(6,4)},two);
                Shot("Covered origin",4,4,false,new[]{new Cell(4,4)},Line(0,8,4,false));
                Shot("Missed patch",1,4,false,new[]{new Cell(4,5)},new HashSet<int>{K(4,5)});
                Shot("Clipped corner row",1,0,false,new[]{new Cell(4,0)},Line(4,7,0,false));
                foreach(bool after in new[]{false,true}){
                    int bx=after?6:3;var b=new BoardModel(Fixture(new Cell(4,4)),759);b.InjectReviewPower(1,4,4);b.InjectReviewPower(bx,4,21);var turn=b.Tap(1,4);ValidateTurn(b,turn,"Chained bomb "+after);var powers=turn.steps.Where(s=>s.kind=="power").ToArray();Need(powers.Length==2,"Both chained powers resolve");var covered=Covered(powers.Last().after);Need(after?covered.Contains(K(6,6)):!covered.Contains(K(3,6)),"Child inherits coverage only when the painting front reaches its trigger");
                }
                {
                    var b=new BoardModel(Fixture(new Cell(4,4)),759);b.InjectReviewPower(4,4,4);var turn=b.Swap(4,4,5,4);ValidateTurn(b,turn,"Moved covered rocket");Need(Covered(turn.steps.First(s=>s.kind=="power").after).IsSupersetOf(Line(0,8,4,false)),"Swapped rocket keeps its covered source");
                }
                {
                    var l=Fixture(new Cell(4,4));l.initialTiles.Single(c=>c.x==4&&c.y==4).color=1;var b=new BoardModel(l,759);b.InjectReviewPower(1,1,7);b.InjectReviewPower(2,1,4);var turn=b.Swap(1,1,2,1);ValidateTurn(b,turn,"Orb rocket payloads");Need(turn.steps.First(s=>s.kind=="power").floorChanges.Count>0,"Converted rockets inherit floor beneath their own launch cells");
                }
                {
                    var seed=Fixture(new Cell(4,4));var probe=new BoardModel(seed,759);probe.InjectReviewPower(1,1,11);probe.InjectReviewPower(2,1,4);var probeTurn=probe.Swap(1,1,2,1);var targetPlan=probeTurn.steps.First(s=>s.powerPlan!=null).powerPlan;var target=targetPlan.flight??targetPlan.flights.First();
                    var b=new BoardModel(Fixture(new Cell(target.targetX,target.targetY)),759);b.InjectReviewPower(1,1,11);b.InjectReviewPower(2,1,4);var turn=b.Swap(1,1,2,1);ValidateTurn(b,turn,"Seeker rocket landing");Need(turn.steps.First(s=>s.kind=="power").floorChanges.Count>0,"Landing on covered floor seeds the seeker rocket payload");
                }
                foreach(int kind in new[]{11,16}){
                    var b=new BoardModel(Fixture(new Cell(1,2)),759);b.InjectReviewPower(1,1,kind);var turn=b.Tap(1,1);ValidateTurn(b,turn,"Seeker launch pickup "+kind);var power=turn.steps.First(s=>s.kind=="power");var flights=power.powerPlan.flight!=null?new[]{power.powerPlan.flight}:power.powerPlan.flights;
                    Need(flights.Length>0&&flights.All(f=>Covered(power.after).Contains(K(f.targetX,f.targetY))),"Launch contact carries floor to seeker targets "+kind);Need(!Covered(power.after).Contains(K(3,3)),"A flying seeker does not paint untouched cells underneath "+kind);
                }
                {
                    var l=Fixture(new Cell(4,4));var b=new BoardModel(l,759);b.InjectReviewPower(1,1,7);b.InjectReviewPower(2,1,21);int color=b.Pieces.Values.Where(p=>p.family=="gem").GroupBy(p=>p.color).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key).First().Key;b.At(4,4).color=color;var turn=b.Swap(1,1,2,1);ValidateTurn(b,turn,"Orb bomb payloads");var power=turn.steps.First(s=>s.kind=="power");Need(power.powerPlan.tiles.Any(t=>t.x==4&&t.y==4&&t.convertedAt>=0),"Covered seed is actually converted to a bomb");Need(power.floorChanges.Count>=8,"Converted bombs inherit floor under their own detonation point");
                }
                {
                    var l=Fixture(new Cell(4,4));l.initialTiles=l.initialTiles.Where(t=>t.x!=1||t.y!=4).ToArray();l.initialPowerUps=new[]{new OpeningPowerCell{x=1,y=4,kind=4}};var b=new BoardModel(l,759);Need(b.Pieces.Count==77&&b.At(1,4).family=="power","Device pickup fixture has one occupant per active cell");ValidateTurn(b,b.Tap(1,4),"Authored fixture rocket");
                }
                {
                    var plan=new ReviewPlan{originX=1,originY=1,beams=new[]{new ReviewBeam{start=1.5f,travel=.2f,targetX=6,targetY=6}},tiles=new[]{new ReviewTile{x=6,y=6,hit=2}},effects=new ReviewFx[0]};var wave=new FloorWave409(new BoardStep{powerPlan=plan},new Contact[0],9,9,new HashSet<int>(original.activeCells.Select(c=>K(c.x,c.y))),K(1,1),-1,false);
                    Need(wave.Evaluate(k=>k==K(1,1)?1.4f:float.PositiveInfinity).ContainsKey(K(6,6)),"Orb emits a covered beam when floor arrives before emission");Need(wave.Evaluate(k=>k==K(1,1)?1.6f:float.PositiveInfinity).Count==0,"A departed clean beam cannot pick up later floor behind it");
                }
                {
                    var l=Fixture(new Cell(4,5));l.soilMode=true;l.floorTransportVersion=0;var b=new BoardModel(l,759);b.InjectReviewPower(1,4,4);var turn=b.Tap(1,4);ValidateTurn(b,turn,"Soil remains contact-cleared");Need(Covered(turn.steps.First(s=>s.kind=="power").after).IsSupersetOf(Line(0,8,4,false)),"Soil clears touched cells without requiring a covered source");
                }
                {
                    var legacy=Resources.Load<TextAsset>("HOTR_LegacyLevels409/C01_L004");Need(legacy,"Prior exact Level 4 JSON is retained");var assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");var prior=VersionedLevel117.Resolve(assets,4,ProfileJson.Hash(legacy.text));Need(prior.floorTransportVersion==0&&VersionedLevel117.ResolveGraphics(assets,4,ProfileJson.Hash(legacy.text))==null,"Older saved floor attempts retain their rule version and geometry");var b=new BoardModel(prior,759);b.InjectReviewPower(1,4,4);var turn=b.Tap(1,4);Need(Covered(turn.steps.First(s=>s.kind=="power").after).SetEquals(new[]{K(4,4)}),"Legacy definition preserves source-only propagation");
                }
                {
                    var plan=new ReviewPlan{effects=new[]{new ReviewFx{atlas=9,clip="Flight",x=1,y=4,vx=14,start=1,duration=1}}};var step=new BoardStep{powerPlan=plan};var wave=new FloorWave409(step,new Contact[0],9,9,new HashSet<int>(original.activeCells.Select(c=>K(c.x,c.y))),K(1,4),-1,false);
                    Need(wave.Evaluate(k=>k==K(4,4)?2:float.PositiveInfinity).Count==0,"Future paint cannot activate an earlier projectile");Need(wave.Evaluate(k=>k==K(4,4)?1.1f:float.PositiveInfinity).Count==4,"Already-arrived paint activates the passing ray");
                }
                var model=new BoardModel(original,759);var first=model.Swap(4,4,4,3);Need(first.accepted&&model.Moves==29&&model.Goals["floor"]==73,"Reference first gesture remains 29/73");
                model=new BoardModel(original,759);var old=JsonUtility.FromJson<Route>(File.ReadAllText(Path.Combine(output,"PriorRoute.json")));foreach(var move in old.path){if(model.Status!="Playing")break;var turn=move.kind=="tap"?model.Tap(move.ax,move.ay):model.Swap(move.ax,move.ay,move.bx,move.by);ValidateTurn(model,turn,"Live Level 4 action "+(report.clearRoute.Count+1));report.clearRoute.Add(move);}Need(model.Status=="Won"&&model.CoveredFloor.Count==77,"Default-seed Level 4 clears with updated transport");report.movesLeft=model.Moves;
                File.WriteAllText(Path.Combine(output,"CheckedRoute.json"),JsonUtility.ToJson(new Route{path=report.clearRoute.ToArray()},true));report.status="PASS_FLOOR_TRANSPORT409_NATIVE";exit=0;
            }catch(Exception e){report.status="FAIL_FLOOR_TRANSPORT409_NATIVE";report.error=e.ToString();}
            File.WriteAllText(Path.Combine(output,"NativeChecks.json"),JsonUtility.ToJson(report,true));Debug.Log(report.status+" "+report.error);EditorApplication.Exit(exit);
        }
    }
}
#endif
