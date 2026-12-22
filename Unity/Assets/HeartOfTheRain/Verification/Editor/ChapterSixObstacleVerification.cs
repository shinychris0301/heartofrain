#if UNITY_EDITOR
using System;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class ChapterSixObstacleVerification
    {
        public static void Run()
        {
            CheckMummyStages();
            CheckMummyMatchGroup();
            CheckSourceMummyInteractions();
            CheckOrbRocketRefill();
            CheckConcealedMummy();
            CheckRefillSupply();
            CheckCabinetColors();
            CheckCabinetCornerGravity();
            CheckReelAcrossGap();
            Debug.Log("CHAPTER6_OBSTACLES_OK mummy adjacent contacts, falling and release, foliage, finite supply, repeated cabinet colors, cabinet corner gravity, cross-gap reel and checkpoint restoration.");
        }

        static LevelData Fixture(params ObstacleCell[] obstacles)
        {
            var cells = (from y in Enumerable.Range(0, 5) from x in Enumerable.Range(0, 5) select new Cell(x,y)).ToArray();
            var level = new LevelData { id="C06_L261", globalLevel=261, chapterSixVersion=1, chapterTwoReferenceVersion=1,
                columns=5, rows=5, tileSeed=57123, tilePaletteVersion=1, activeColors=new[] { 1,2,4,5 }, movesProposal=30,
                obstacles=obstacles, activeCells=cells, initialPowerUps=new[] { new OpeningPowerCell { x=4, y=4, kind=5 } },
                spawnPoints=Enumerable.Range(0,5).Select(x=>new Cell(x,4)).ToArray() };
            level.initialTiles=cells.Where(c=>c.x!=4 || c.y!=4)
                .Where(c=>!obstacles.Any(o=>c.x>=o.x && c.y>=o.y &&
                    c.x<o.x+(o.family=="cabinet"?2:1) && c.y<o.y+(o.family=="cabinet"?2:1)))
                .Select(c=>new GemCell { x=c.x, y=c.y, color=level.activeColors[(c.x+2*c.y)%4] }).ToArray();
            return level;
        }

        static BoardModel Restore(BoardModel board)
        {
            string original=JsonUtility.ToJson(board.Checkpoint());
            var saved=JsonUtility.FromJson<BoardCheckpoint>(original);
            var restored=BoardModel.FromCheckpoint(board.Level,saved);
            Require(saved.version==14 && JsonUtility.ToJson(restored.Checkpoint())==original,"Chapter 6 save round trip.");
            return restored;
        }

        static void CheckMummyStages()
        {
            var level=Fixture(new ObstacleCell { family="mummy", x=2, y=1, hp=3 });
            level.goals=new[] { new Goal { family="mummy", count=1 } };
            var board=Restore(new BoardModel(level));
            int id=board.At(2,1).id;
            var tools=new BoosterInventory { hammer=4 };
            var gravity=board.UseBooster(BoosterKind.Hammer,2,0,tools);
            Require(gravity.accepted && gravity.steps.SelectMany(s=>s.motion).Any(m=>m.id==id && m.fromY==1 && m.toY==0),
                "The case must fall intact when its support is removed.");
            Require(board.At(2,0).hp==3,"Gravity must retain all case stages.");
            for (int hp=3; hp>0; hp--)
            {
                var result=board.UseBooster(BoosterKind.Hammer,2,0,tools);
                var hit=result.steps.SelectMany(s=>s.damage).Single(d=>d.id==id);
                var collected=result.steps.SelectMany(s=>s.collections).Where(c=>c.family=="mummy").ToArray();
                Require(result.accepted && hit.beforeHP==hp && hit.afterHP==hp-1,"One stage per case contact.");
                Require(collected.Length==(hp==1?1:0) && board.Goals["mummy"]==(hp==1?0:1),"Only the freed actor counts.");
                if (hp==1)
                {
                    var release=result.steps.Single(s=>s.collections.Contains(collected[0]));
                    var view=new BoardPresentation();
                    float arrival=collected[0].arrival;
                    Require(arrival>collected[0].launch && board.Status=="Won","Timed release and settlement.");
                    Require(view.DisplayGoals(release,release.before,arrival-.001f).Single().count==1 &&
                        view.DisplayGoals(release,release.before,arrival+.001f).Single().count==0,
                        "The HUD credits the sprout once, on arrival.");
                }
                board=Restore(board);
            }

            var match=Fixture(new ObstacleCell { family="mummy", x=2, y=0, hp=3 });
            match.goals=level.goals;
            board=new BoardModel(match);
            var step=AdjacentMatch(board,1,1,2);
            Require(step.damage.Count(d=>d.family=="mummy" && d.beforeHP==3 && d.afterHP==2)==1,
                "A neighboring line takes one stage.");
        }

        static void CheckMummyMatchGroup()
        {
            // Level 272, 16 moves left: a yellow square joined to a line touches a supported case on two sides.
            var level=Fixture(new ObstacleCell { family="mummy", x=2, y=0, hp=3 });
            level.goals=new[] { new Goal { family="mummy", count=1 } };
            var board=new BoardModel(level);
            var target=board.At(2,0);
            target.hp=2;
            foreach (var cell in new[] {new Cell(0,2),new Cell(1,1),new Cell(2,1),new Cell(0,0),new Cell(1,0)})
                board.At(cell.x,cell.y).color=4;
            board.At(0,1).color=2;
            var turn=board.Swap(0,2,0,1);
            Require(turn.accepted,"The two-sided match must be legal.");
            var step=turn.steps.First(s=>s.kind=="match");
            var hit=step.damage.Single(d=>d.id==target.id);
            Require(hit.beforeHP==2 && hit.afterHP==1 && step.collections.All(c=>c.family!="mummy"),
                "Two adjacent cells in the same match unwrap one layer.");
        }

        static BoardModel SourceBoard(int number)
        {
            var file=UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/HeartOfTheRain/M47/Data/Levels/C06_L{number}.json");
            return new BoardModel(JsonUtility.FromJson<LevelData>(file.text));
        }

        internal static void PlaceSourcePowers261(BoardModel board)
        {
            Require(board.InjectReviewPower(5,8,7) && board.InjectReviewPower(6,8,4) && board.InjectReviewPower(1,5,21),
                "Recreate the source player's Orb, horizontal Rocket and Bomb.");
        }

        public static void CheckOrbRocketRefill()
        {
            var level=SourceBoard(261).Level;
            foreach (int seed in new[] {level.tileSeed}.Concat(level.retryOpeningSeeds))
            foreach (bool reversed in new[] {false,true})
            {
                var board=new BoardModel(level,(uint)seed);
                PlaceSourcePowers261(board);
                int from=reversed?6:5,to=reversed?5:6;
                var restored=Restore(board);
                var incoming=board.At(from,9).id;
                var rocket=board.At(6,8).id;
                var turn=board.Swap(from,8,to,8);
                var resumed=restored.Swap(from,8,to,8);
                Require(turn.accepted && resumed.accepted && board.Moves==level.movesProposal-1 &&
                    JsonUtility.ToJson(board.Checkpoint())==JsonUtility.ToJson(restored.Checkpoint()) &&
                    JsonUtility.ToJson(turn)==JsonUtility.ToJson(resumed),"A restored Orb combo must give the same one-move resolution.");
                var merge=turn.steps.Single(s=>s.kind=="orbRocketMerge");
                var phase=turn.steps.First(s=>s.kind=="power");
                var firstFall=turn.steps.First(s=>s.kind=="gravity");
                Require(merge.powerSourceSnapshot.x==to && phase.powerPlan.originX==to &&
                    turn.steps.IndexOf(firstFall)<turn.steps.IndexOf(phase) &&
                    firstFall.motion.Any(m=>m.id==incoming && m.toX==from && m.toY==8) &&
                    turn.steps.SelectMany(s=>s.removed).Count(r=>r.piece.id==rocket)==1 &&
                    phase.powerPlan.powers.All(p=>p.begin>0),"One Rocket is consumed and the source lane refills before conversion.");
                if (!reversed && seed==level.retryOpeningSeeds[0])
                {
                    var match=turn.steps.First(s=>s.kind=="match");
                    var orb=match.created.Single(p=>p.x==5 && p.y==9 && p.power==7);
                    Require(match.before.pieces.Count(p=>p.y==9 && p.x>=3 && p.x<=7 && p.color==5)==5 &&
                        phase.before.pieces.Any(p=>p.id==orb.id && p.power==7) &&
                        turn.steps.Any(s=>s.powerPlan?.kind==7 && s.removed.Any(r=>r.piece.id==orb.id && r.cause=="source")),
                        "A matching top refill forms the five-blue Orb before conversion and the subsequent strike activates it.");
                }
                int releases=turn.steps.SelectMany(s=>s.collections).Where(c=>c.family=="mummy").Sum(c=>c.amount);
                Require(board.Goals["mummy"]==40-releases && releases==turn.steps.SelectMany(s=>s.damage)
                    .Count(d=>d.family=="mummy" && d.afterHP==0),"Each released case is credited once.");
                Restore(board);
                Debug.Log($"ORB_ROCKET_REFILL_OK seed={seed} reversed={reversed} color={phase.powerPlan.targetColor} releases={releases}");
            }
            var convertible=new BoardModel(level);
            PlaceSourcePowers261(convertible);
            var falling=convertible.At(5,9);
            falling.color=2;
            var firstPower=convertible.Swap(5,8,6,8).steps.First(s=>s.kind=="power");
            Require(firstPower.powerPlan.targetColor==2 && firstPower.powerPlan.powers.Any(p=>p.x==5 && p.y==8 && p.begin>0) &&
                firstPower.removed.Any(r=>r.piece.id==falling.id && r.cause=="convert"),
                "The old partner cell belongs to the arrived gem and can be converted normally.");
            var vertical=new BoardModel(level);
            int above=vertical.At(6,10).id;
            Require(vertical.InjectReviewPower(6,9,4) && vertical.InjectReviewPower(6,8,7),"Vertical pair setup.");
            var downward=vertical.Swap(6,9,6,8);
            var verticalFall=downward.steps.First(s=>s.kind=="gravity");
            var verticalLaunch=downward.steps.First(s=>s.kind=="power");
            Require(downward.accepted && verticalLaunch.powerPlan.originX==6 && verticalLaunch.powerPlan.originY==8 &&
                verticalFall.motion.Any(m=>m.id==above && m.toY==9) && downward.steps.IndexOf(verticalFall)<downward.steps.IndexOf(verticalLaunch),
                "A downward Rocket-to-Orb swipe also leaves the launch at the destination and admits the tile above.");
            var legacy=Fixture(new ObstacleCell { family="crate",x=2,y=0,hp=3 });
            legacy.chapterSixVersion=0;
            legacy.chapterTwoReferenceVersion=0;
            legacy.globalLevel=1;
            legacy.id="legacy-combo-control";
            legacy.goals=new[] { new Goal { family="crate",count=1 } };
            var control=new BoardModel(legacy);
            Require(control.InjectReviewPower(1,1,7) && control.InjectReviewPower(2,1,4),"Legacy Rocket pair setup.");
            var action=control.Swap(1,1,2,1);
            Require(action.accepted && action.steps[1].kind=="power" && action.steps[1].powerPlan.kind==8 &&
                action.steps.All(s=>s.kind!="orbRocketMerge"),"Earlier levels retain their original combo timing.");
        }

        static void CheckSourceMummyInteractions()
        {
            var board=SourceBoard(264);
            int fallingId=board.At(3,7).id;
            var turn=board.Swap(3,5,3,4);
            Require(turn.accepted,"The first recorded level 264 swipe must be legal.");
            var hits=turn.steps.First(s=>s.kind=="match").damage.Where(d=>d.family=="mummy").ToArray();
            Require(hits.All(d=>d.beforeHP==3 && d.afterHP==2) && hits.Select(d=>10*d.x+d.y).OrderBy(k=>k)
                .SequenceEqual(new[] {22,23,24,31,42}),"Exactly the five original cases must receive the first match.");
            var fall=turn.steps.First(s=>s.kind=="gravity");
            Require(fall.motion.Any(m=>m.id==fallingId && m.fromY==7 && m.toX==3 && m.toY==4) &&
                fall.after.pieces.Single(p=>p.id==fallingId).hp==3,"The higher case falls intact by three rows.");

            board=SourceBoard(291);
            Require(board.InjectReviewPower(5,8,21),"Recreate the source player's opening Bomb.");
            turn=board.Swap(5,8,5,7);
            Require(turn.accepted,"The level 291 opening Bomb swipe must be legal.");
            fall=turn.steps.First(s=>s.kind=="gravity");
            var entries=fall.after.pieces.Where(p=>p.family=="mummy").ToArray();
            Require(entries.Length==5 && entries.All(p=>p.x==3 && p.hp==3 && fall.motion.Any(m=>m.spawned &&
                m.id==p.id && m.fromX==3 && m.fromY>=board.Level.rows)) && fall.after.goals.Single(g=>g.family=="egg").count==23,
                "The five direct Bomb vacancies refill first in the source egg column.");
            int waveIndex=turn.steps.FindIndex(s=>s.kind=="reelDischarge");
            Require(waveIndex>turn.steps.IndexOf(fall),"Both horizontal reels reach the new cases after their fall.");
            var wave=turn.steps[waveIndex];
            var unwrapped=wave.damage.Where(d=>d.family=="mummy").ToArray();
            Require(unwrapped.All(d=>d.x==3 && d.beforeHP==3 && d.afterHP==2 && entries.Any(p=>p.id==d.id)) &&
                unwrapped.Select(d=>d.y).OrderBy(y=>y).SequenceEqual(new[] {8,9}) &&
                wave.collections.All(c=>c.family!="mummy"),"The two source sweeps each unwrap one fresh case.");
            var refill=turn.steps.Skip(waveIndex+1).First(s=>s.kind=="gravity");
            Require(refill.motion.Count(m=>m.spawned && refill.after.pieces.Any(p=>p.id==m.id && p.family=="mummy" &&
                p.hp==3 && m.fromY>=board.Level.rows && m.fromX==m.toX))==6 &&
                Enumerable.Range(0,9).Select(x=>refill.after.pieces.Count(p=>p.family=="mummy" && p.x==x))
                    .SequenceEqual(new[] {2,2,2,5,0,0,0,0,0}) && refill.after.goals.Single(g=>g.family=="egg").count==17 &&
                refill.after.goals.Single(g=>g.family=="mummy").count==36,
                "The two sweeps open six more egg slots without changing the sprout quota.");

            board=SourceBoard(261);
            PlaceSourcePowers261(board);
            turn=board.Swap(5,8,6,8);
            var powers=turn.steps.Where(s=>s.kind=="power").ToArray();
            var releases=powers.SelectMany(s=>s.damage).Where(d=>d.family=="mummy").GroupBy(d=>d.id)
                .Where(group=>group.Any(d=>d.afterHP==0)).ToArray();
            Require(turn.accepted && releases.Length>0 && releases.All(group=>group.Select(d=>d.afterHP)
                .SequenceEqual(new[] {2,1,0}) && group.Select(d=>d.activation).Distinct().Count()==3) &&
                powers.SelectMany(s=>s.collections).Where(c=>c.family=="mummy").Sum(c=>c.amount)==releases.Length,
                "Independent power contacts in one player move can release the same target exactly once.");
            Debug.Log($"CHAPTER6_SPROUT_SOURCE_OK level264 contacts={hits.Length} fall=3; level291 entries={entries.Length}+6 reelHits={unwrapped.Length}; level261 independent power releases={releases.Length}.");
        }

        static BoardStep AdjacentMatch(BoardModel board, int x, int y, int color)
        {
            board.At(x,y).color=color;
            board.At(x+1,y).color=color;
            board.At(x+2,y).color=color==4?2:4;
            board.At(x+2,y+1).color=color;
            var result=board.Swap(x+2,y+1,x+2,y);
            Require(result.accepted,"Fixture swap must resolve a match.");
            return result.steps.First(s=>s.kind=="match");
        }

        static void CheckConcealedMummy()
        {
            var level=Fixture(new ObstacleCell { family="violet", x=2, y=1, hp=1 });
            level.concealedMummyCells=new[] { new Cell(2,1) };
            level.goals=new[] { new Goal { family="violet", count=1 }, new Goal { family="mummy", count=1 } };
            var board=Restore(new BoardModel(level));
            var result=board.UseBooster(BoosterKind.Hammer,2,1,new BoosterInventory());
            var reveal=result.steps.First(s=>s.created.Any(p=>p.family=="mummy"));
            Require(reveal.created.Single(p=>p.family=="mummy").hp==3 &&
                reveal.damage.All(d=>d.family!="mummy") && board.Goals["mummy"]==1,"Foliage absorbs the revealing contact.");
            Restore(board);
        }

        static void CheckRefillSupply()
        {
            var level=Fixture();
            level.mummyReserveByColumn=new[] { 0,0,2,0,0 };
            level.goals=new[] { new Goal { family="mummy", count=2 } };
            var board=new BoardModel(level);
            var result=board.UseBooster(BoosterKind.Hammer,2,0,new BoosterInventory());
            Require(result.accepted && result.steps.Any(s=>s.motion.Any(m=>m.spawned && m.toX==2 &&
                s.after.pieces.Any(p=>p.id==m.id && p.family=="mummy" && p.hp==3))),"Column refill issues an intact case.");
            Require(board.Goals["mummy"]==2,"Issuing a case must preserve the collection quota.");
            var restored=Restore(board);
            var original=board.UseBooster(BoosterKind.Hammer,2,0,new BoosterInventory());
            var replay=restored.UseBooster(BoosterKind.Hammer,2,0,new BoosterInventory());
            Require(original.accepted && replay.accepted && board.Checkpoint().mummyReserveByColumn[2]==0 &&
                JsonUtility.ToJson(board.Checkpoint())==JsonUtility.ToJson(restored.Checkpoint()),
                "Restoring a partially consumed supply must reproduce the next refill and random state.");
            var bad=board.Checkpoint();
            bad.mummyReserveByColumn[2]=3;
            bool rejected=false;
            try { BoardModel.FromCheckpoint(level,bad); } catch (InvalidOperationException) { rejected=true; }
            Require(rejected,"A restored column must never exceed its initial supply.");
        }

        static void CheckCabinetColors()
        {
            var level=Fixture(new ObstacleCell { family="cabinet", x=0, y=0, hp=5, lampColors=new[] { 5,5,5,5 } });
            level.cabinetColorVersion=1;
            level.goals=new[] { new Goal { family="rainlight", count=4 } };
            var board=new BoardModel(level);
            board.UseBooster(BoosterKind.Hammer,0,0,new BoosterInventory());
            Require(board.At(0,0).hp==4 && board.Goals["rainlight"]==4,"Opening the cabinet only reveals its lights.");
            var wrongColor=Restore(board);
            var miss=AdjacentMatch(wrongColor,0,2,2);
            Require(miss.damage.All(d=>d.family!="cabinet"),"A neighboring wrong-color match leaves all four lights.");
            var right=AdjacentMatch(board,0,2,5);
            var lamp=right.collections.Single(c=>c.family=="rainlight");
            Require(lamp.color==5 && right.damage.Single(d=>d.family=="cabinet").afterHP==3,
                "A matching color removes one of four identical lights.");
            Restore(board);
        }

        static void CheckReelAcrossGap()
        {
            var source=UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C06_L296.json");
            var level=JsonUtility.FromJson<LevelData>(source.text);
            var board=new BoardModel(level);
            var reel=board.Pieces.Values.Single(p=>p.family=="blossomreel" && p.IsAnchor && p.x==3);
            var stock=new BoosterInventory();
            BoardStep discharge=null;
            for (int i=0; i<2 && discharge==null; i++)
            {
                var result=board.UseBooster(BoosterKind.Hammer,reel.x,reel.y,stock);
                discharge=result.steps.FirstOrDefault(s=>s.petalChanges?.Any(p=>p.sourceId==reel.id && p.swept)==true);
            }
            Require(discharge!=null,"The shortened level 296 reel must discharge.");
            var path=discharge.petalChanges.Where(p=>p.sourceId==reel.id && p.swept).ToArray();
            Require(path.Length==9 && path.All(p=>p.placed && p.x==3) &&
                path.Select(p=>p.y).SequenceEqual(new[] {10,9,8,5,4,3,2,1,0}),"A discharge crosses two absent rows and plants nine cells.");
            Require(Math.Abs(path[3].time-path[2].time-3*.045f)<.001f,"The flight through the gap must take three cell intervals.");
            var hit=discharge.damage.Single(d=>d.id==reel.id && d.afterHP==0);
            var renderer=new BoardPresentation { columns=level.columns,rows=level.rows };
            renderer.Add(discharge,0);
            var head=renderer.Sample(discharge,discharge.before,hit.time+.13f+3.5f*.045f,0)
                .Single(d=>d.pieceId==reel.id && d.order==49 && d.key=="blossomreelTip");
            Require(head.x==reel.x && head.y>5 && head.y<8,"The released head must be visible while crossing the gap.");
            Restore(board);
        }

        static void CheckCabinetCornerGravity()
        {
            var source=UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C06_L266.json");
            var board=new BoardModel(JsonUtility.FromJson<LevelData>(source.text));
            int lowerGreen=board.At(2,5).id, upperGreen=board.At(1,7).id;
            var result=board.Swap(0,3,1,3);
            Require(result.accepted,"The source's first level 266 swap must be legal.");
            var motion=result.steps.SelectMany(s=>s.motion).ToArray();
            Require(motion.Any(m=>m.id==lowerGreen && m.fromX==2 && m.fromY==5 && m.toX==1 && m.toY==4) &&
                motion.Any(m=>m.id==upperGreen && m.fromX==1 && m.fromY==7 && m.toX==2 && m.toY==6),
                "The first two green pieces must slide through the recorded cabinet corners.");
            Require(board.Active.All(key=>board.Pieces.ContainsKey(key)),"The cabinet maze must refill after its opening swap.");
        }

        static void Require(bool value, string message)
        {
            if (!value) throw new InvalidOperationException(message);
        }
    }
}
#endif
