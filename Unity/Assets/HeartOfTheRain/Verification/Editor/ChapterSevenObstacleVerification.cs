#if UNITY_EDITOR
using System;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class ChapterSevenObstacleVerification
    {
        public static void Run()
        {
            GuardianContacts();
            IndependentCases();
            Debug.Log("CHAPTER7_OBSTACLES_OK crown, ordinary and direct contacts, fall, finite supply, soil, Petals, independent key footprints and checkpoint.");
        }

        static LevelData Fixture(params ObstacleCell[] obstacles)
        {
            var cells = (from y in Enumerable.Range(0,5) from x in Enumerable.Range(0,7) select new Cell(x,y)).ToArray();
            int[] colors = {1,2,4,5};
            return new LevelData { id="C07_L305", globalLevel=305, chapterSevenVersion=1, chapterTwoReferenceVersion=1,
                columns=7, rows=5, activeCells=cells, activeColors=colors, tileSeed=57123, tilePaletteVersion=1, movesProposal=30,
                obstacles=obstacles, initialPowerUps=new[] { new OpeningPowerCell { x=6,y=4,kind=4 } },
                spawnPoints=Enumerable.Range(0,7).Select(x=>new Cell(x,4)).ToArray(),
                initialTiles=cells.Where(c => !(c.x==6 && c.y==4) && !obstacles.Any(o => Contains(o,c)))
                    .Select(c=>new GemCell { x=c.x,y=c.y,color=colors[(c.x+2*c.y)%4] }).ToArray() };
        }

        static bool Contains(ObstacleCell obstacle,Cell cell)
        {
            int size = obstacle.family == "diamondcase" ? 3 : 1;
            return cell.x >= obstacle.x && cell.x < obstacle.x+size && cell.y >= obstacle.y && cell.y < obstacle.y+size;
        }

        static BoardModel Restore(BoardModel board)
        {
            var copy = JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(board.Checkpoint()));
            var restored = BoardModel.FromCheckpoint(board.Level,copy);
            Require(copy.version==15 && JsonUtility.ToJson(restored.Checkpoint())==JsonUtility.ToJson(copy),"Lost Chapter 7 checkpoint state.");
            return restored;
        }

        static BoardStep AdjacentMatch(BoardModel board)
        {
            board.At(1,1).color=4;
            board.At(2,1).color=4;
            board.At(3,1).color=2;
            board.At(3,2).color=4;
            return board.Swap(3,2,3,1).steps.First(s=>s.kind=="match");
        }

        static void GuardianContacts()
        {
            var guardian = new ObstacleCell { family="crownlion",hp=2,x=2,y=0 };
            var level = Fixture(guardian);
            level.goals = new[] { new Goal { family="crownlion",count=1 } };
            var board = Restore(new BoardModel(level));
            Require(AdjacentMatch(board).damage.All(d=>d.family!="crownlion"),"An ordinary match removed a crown.");
            board = new BoardModel(level);
            Require(board.InjectReviewPower(0,0,4),"Horizontal Rocket setup.");
            var turn = board.Tap(0,0);
            var power = turn.steps.First(s=>s.kind=="power");
            Require(power.damage.Count(d=>d.family=="crownlion" && d.beforeHP==2 && d.afterHP==1)==1 &&
                power.collections.All(c=>c.family!="crownlion"),"A Rocket must spend exactly one crown.");
            guardian.hp=1;
            board = Restore(new BoardModel(level));
            Require(AdjacentMatch(board).collections.Count(c=>c.family=="crownlion")==1 && board.Status=="Won",
                "The exposed Guardian did not collect from its adjacent match.");

            guardian.hp=2;
            guardian.y=1;
            level=Fixture(guardian);
            level.guardianReserveByColumn=new[] {0,0,1,0,0,0,0};
            level.goals=new[] { new Goal { family="crownlion",count=2 } };
            board=new BoardModel(level);
            int id=board.At(2,1).id;
            var tool=board.UseBooster(BoosterKind.Hammer,2,0,new BoosterInventory());
            Require(tool.accepted && tool.steps.SelectMany(s=>s.motion).Any(m=>m.id==id && m.fromY==1 && m.toY==0) &&
                board.Checkpoint().guardianReserveByColumn.Sum()==0 && board.Goals["crownlion"]==2,
                "Guardian gravity and finite refill must preserve the collection quota.");
            Restore(board);
        }

        static void IndependentCases()
        {
            var level=Fixture(new ObstacleCell { family="diamondcase",x=0,y=0,hp=1 },
                new ObstacleCell { family="diamondcase",x=4,y=0,hp=1 });
            level.diamondKeys=new[] {
                new DiamondKeyCell { x=1,y=4,caseX=0,caseY=0,cells=new[] {new Cell(0,4),new Cell(1,4)} },
                new DiamondKeyCell { x=4,y=4,caseX=4,caseY=0,cells=new[] {new Cell(3,4),new Cell(4,4)} }
            };
            level.soilMode=true;
            level.soilClearVersion443=1;
            level.coveredFloorCells=level.activeCells.Where(c=>c.y!=4 || c.x!=0 && c.x!=1 && c.x!=4).ToArray();
            level.petalCells=new[] { new Cell(3,4) };
            level.goals=new[] { new Goal { family="diamondcase",count=2 },new Goal { family="floor",count=3 },
                new Goal { family="petal",count=1 } };
            var stock=new BoosterInventory { hammer=8 };
            var board=Restore(new BoardModel(level));
            int left=board.At(0,0).id,right=board.At(4,0).id;
            Require(!board.UseBooster(BoosterKind.Hammer,2,2,stock).accepted && stock.hammer==8,
                "Striking the locked case must not spend a tool.");
            var partial=board.UseBooster(BoosterKind.Hammer,1,4,stock);
            var hit=partial.steps.First(s=>s.kind=="booster");
            Require(hit.after.diamondKeyCells.Length==2 && hit.damage.All(d=>d.family!="diamondkey"),
                "Showing the connector alone must leave the dial unchanged.");
            board=Restore(board);
            var opened=board.UseBooster(BoosterKind.Hammer,0,4,stock);
            var reveal=opened.steps.First(s=>s.damage.Any(d=>d.family=="diamondkey" && d.id==left));
            Require(reveal.damage.Any(d=>d.family=="diamondcase" && d.id==left && d.afterHP==0) &&
                reveal.after.pieces.All(p=>p.ownerId!=left) && reveal.after.pieces.Count(p=>p.ownerId==right)==9 &&
                reveal.after.diamondKeyCells.Length==1 && reveal.collections.Count(c=>c.family=="diamondcase")==1,
                "The last uncovered part must collect exactly one jewel and release its nine cells.");
            board=Restore(board);
            var malformed=board.Checkpoint();
            malformed.board.diamondKeyCells=Array.Empty<Cell>();
            bool rejected=false;
            try { BoardModel.FromCheckpoint(level,malformed); }
            catch(InvalidOperationException) { rejected=true; }
            Require(rejected,"A missing unspent Rain Key was accepted on restore.");
            var soil=board.UseBooster(BoosterKind.Hammer,4,4,stock);
            Require(soil.accepted && board.Goals["floor"]==0 && board.Goals["diamondcase"]==1 &&
                board.Goals["petal"]==1,"A Petal on the opposite end must still conceal the key.");
            var final=board.UseBooster(BoosterKind.Hammer,3,4,stock);
            Require(final.accepted && board.Status=="Won" && board.Goals["diamondcase"]==0 &&
                board.Snapshot().diamondKeyCells.Length==0,"Last key did not settle the board.");
            Restore(board);
        }

        static void Require(bool ok,string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }
    }
}
#endif
