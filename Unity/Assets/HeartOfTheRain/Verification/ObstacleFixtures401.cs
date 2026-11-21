#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using HeartOfTheRain.M46;
namespace HeartOfTheRain.Verification {
    // Small controlled inputs isolate the observed rule from authored refills.
    public static class ObstacleFixtures401 {
        public static LevelData Laser(bool enabled=true,int powerX=1,int powerY=3,bool ordinaryGem=false){
            var cells=new List<Cell>();var tiles=new List<GemCell>();
            for(int y=0;y<10;y++)for(int x=0;x<9;x++){
                cells.Add(new Cell(x,y));if(x==4&&(y==2||y==3))continue;
                if(!ordinaryGem&&x==powerX&&y==powerY)continue;
                tiles.Add(new GemCell{x=x,y=y,color=(x+2*y)%4});
            }
            // The existing 42 mask generator supports a full 9x10 board. This
            // fixture is not the authored Level 42 or a campaign replacement.
            return new LevelData{id="Review401_Laser",name="Laser rule fixture",globalLevel=42,columns=9,rows=10,movesProposal=20,tileSeed=401,
                activeCells=cells.ToArray(),spawnPoints=new[]{new Cell(0,9),new Cell(1,9),new Cell(2,9),new Cell(3,9),new Cell(4,9),new Cell(5,9),new Cell(6,9),new Cell(7,9),new Cell(8,9)},
                deliveryExits=new Cell[0],coveredFloorCells=new Cell[0],activeColors=new[]{0,1,2,3},initialTiles=tiles.ToArray(),
                initialPowerUps=ordinaryGem?new OpeningPowerCell[0]:new[]{new OpeningPowerCell{x=powerX,y=powerY,kind=4}},
                obstacles=new[]{new ObstacleCell{x=4,y=2,family="laser",hp=3}},goals=new[]{new Goal{family="laser",count=1}},
                laserPowerBarriers=enabled,refillBelowFixedObstacles=true};
        }
    }
}
#endif
