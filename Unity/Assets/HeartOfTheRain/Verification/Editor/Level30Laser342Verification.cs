#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class Level30Laser342Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL30_LASER",error="",scope="Unity Editor obstacle model and sprite bindings; Level 30 is not integrated.";
            public int checks,startingHp,afterFirstHit,afterSecondHit,remainingGoals,remainingPieces;
        }
        static void Need(bool okay,string message,Report r){r.checks++;if(!okay)throw new InvalidOperationException(message);}
        static readonly MethodInfo Hit=typeof(BoardModel).GetMethod("Hit",BindingFlags.Instance|BindingFlags.NonPublic);
        static void Contact(BoardModel board,bool direct,string id,BoardStep step){
            Hit.Invoke(board,new object[]{board.At(4,3),step,.1f,id,direct,0});
        }
        public static void Run(){
            string output=Environment.GetEnvironmentVariable("HOTR_REVIEW342_LASER_OUTPUT");var report=new Report();
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",report);
                Need(Hit!=null,"Gameplay obstacle contact missing",report);
                var level=new LevelData{
                    id="C01_L030",globalLevel=30,columns=9,rows=9,movesProposal=30,tileSeed=30,
                    activeCells=(from y in Enumerable.Range(0,9) from x in Enumerable.Range(0,9) select new Cell(x,y)).ToArray(),
                    spawnPoints=new[]{new Cell(4,8)},initialTiles=new GemCell[0],initialPowerUps=new OpeningPowerCell[0],
                    obstacles=new[]{new ObstacleCell{x=4,y=3,family="laser",hp=3}},
                    goals=new[]{new Goal{family="laser",count=1}}
                };
                var board=new BoardModel(level,342u);report.startingHp=board.At(4,3).hp;
                Need(board.At(4,4).ownerId==board.At(4,3).id&&board.Pieces.Count==2&&board.Goals["laser"]==1,"Two-cell Laser footprint or goal differs",report);
                Contact(board,false,"nearby_match",new BoardStep());
                Need(board.At(4,3).hp==3&&board.Goals["laser"]==1,"Nearby match damaged power-only Laser",report);
                var first=new BoardStep();Contact(board,true,"power_one",first);report.afterFirstHit=board.At(4,3).hp;
                Need(first.damage.Count==1&&first.damage[0].afterHP==2&&board.At(4,4).hp==2&&board.Goals["laser"]==1,"First power hit did not create HP2 stage",report);
                var saved=board.Checkpoint();var restored=BoardModel.FromCheckpoint(level,saved);
                Need(JsonUtility.ToJson(restored.Checkpoint())==JsonUtility.ToJson(saved),"Damaged Laser checkpoint did not restore",report);
                var second=new BoardStep();Contact(restored,true,"power_two",second);report.afterSecondHit=restored.At(4,3).hp;
                Need(second.damage.Count==1&&second.damage[0].afterHP==1&&restored.At(4,4).hp==1&&restored.Goals["laser"]==1,"Second power hit did not create HP1 stage",report);
                var third=new BoardStep();Contact(restored,true,"power_three",third);
                report.remainingGoals=restored.Goals["laser"];report.remainingPieces=restored.Pieces.Count;
                Need(third.damage.Count==1&&third.damage[0].afterHP==0&&third.removed.Count==1&&report.remainingPieces==0&&report.remainingGoals==0,"Third power hit did not clear Laser and goal",report);
                restored.Validate();
                foreach(int hp in new[]{1,2,3}){
                    var sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/HeartOfTheRain/Gameplay/Art/Review342/Resources/HOTR_Laser342/Laser_HP"+hp+".png");
                    Need(sprite!=null&&sprite.texture!=null&&sprite.rect.width>0&&sprite.rect.height>0,"Laser stage sprite missing: "+hp,report);
                }
                report.status="PASS_LEVEL30_LASER";
            }catch(Exception e){report.error=e.ToString();}
            if(!string.IsNullOrWhiteSpace(output)){
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                File.WriteAllText(output,JsonUtility.ToJson(report,true)+"\n");
            }
            if(report.status!="PASS_LEVEL30_LASER")throw new InvalidOperationException(report.error);
            Debug.Log(report.status+" checks="+report.checks);
        }
    }
}
#endif
