#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEngine;
namespace HeartOfTheRain.Verification {
    public sealed partial class ChapterTwoAndroid56Probe {
        [Serializable] public sealed class SpawnColumnAudit {
            public int column,topY,count,gapTransits,bedTransits,firstGapTransitId,firstGapTransitRawStep;
            public float minFromY=float.MaxValue,maxFromY=float.MinValue;
        }
        [Serializable] public sealed class BedTransitAudit56 {public string fixture;public int seed,actionIndex,rawStepIndex,spawnId,bedId,x,y,hp;public float fromY,toY;public string scope="Raw source-bound unchanged Violet bed transit; this row alone is not a visible sprite/pixel claim.";}
        public sealed partial class Result {public List<SpawnColumnAudit> spawnColumns=new List<SpawnColumnAudit>();public List<BedTransitAudit56> bedTransits=new List<BedTransitAudit56>();}
        public static int ValidateRefillBirths56(LevelData level,TurnResult turn,Action<bool,string> check,List<SpawnColumnAudit> totals=null,List<BedTransitAudit56> transits=null) {
            var active=new HashSet<int>(level.activeCells.Select(c=>c.y*level.columns+c.x));int births=0;
            for(int rawIndex=0;rawIndex<turn.steps.Count;rawIndex++){var step=turn.steps[rawIndex];foreach(var spawn in step.motion.Where(m=>m.spawned)) {
                int x=Mathf.RoundToInt(spawn.fromX),toX=Mathf.RoundToInt(spawn.toX),toY=Mathf.RoundToInt(spawn.toY);
                check(Math.Abs(spawn.fromX-x)<.0001f&&Math.Abs(spawn.toX-toX)<.0001f&&Math.Abs(spawn.toY-toY)<.0001f&&x>=0&&x<level.columns&&x==toX,"Refill must retain its exact integer source/destination column.");
                var rows=level.activeCells.Where(c=>c.x==x).Select(c=>c.y).ToArray();check(rows.Length>0,"Refill column has no active entrance.");int top=rows.Max();
                check(spawn.fromY>=top+1&&Math.Abs(spawn.fromY-Mathf.RoundToInt(spawn.fromY))<.0001f&&level.spawnPoints.Any(c=>c.x==x&&c.y==top),"Refill must originate above the actual highest declared column entrance.");
                check(toY>=0&&toY<=top&&active.Contains(toY*level.columns+x)&&!active.Contains(Mathf.RoundToInt(spawn.fromY)*level.columns+x)&&!step.before.pieces.Any(p=>p.id==spawn.id||p.x==x&&p.y==spawn.fromY),"Refill needs a unique new identity outside active/occupied source cells and an active destination.");
                check(step.after.pieces.Count(p=>p.id==spawn.id&&p.x==toX&&p.y==toY)==1&&step.motion.Count(m=>m.spawned&&m.fromX==spawn.fromX&&m.fromY==spawn.fromY)==1,"Refill destination identity or source occupancy is ambiguous.");
                int bedCount=0;bool gap=false;for(int y=toY;y<=top;y++) {
                    // Internal empty-air transit is allowed; a held live footprint is not.
                    if(!active.Contains(y*level.columns+x)){gap=true;continue;}
                    foreach(var p in step.before.pieces.Where(p=>p.x==x&&p.y==y&&step.after.pieces.Any(a=>a.id==p.id&&a.x==p.x&&a.y==p.y)&&!step.motion.Any(m=>!m.spawned&&m.id==p.id))) {
                        var kept=step.after.pieces.Single(a=>a.id==p.id);
                        bool reviewedBed=level.globalLevel==56&&level.chapterTwoReferenceVersion==1&&level.flowerGrassBeds&&p.family=="violet"&&(p.hp==1||p.hp==2)&&kept.family==p.family&&kept.hp==p.hp&&kept.coverHP==p.coverHP&&kept.color==p.color&&kept.ownerId==p.ownerId;
                        check(reviewedBed,"Refill cannot cross any held body except the exact unchanged reviewed Violet transport bed.");bedCount++;
                        if(transits!=null)transits.Add(new BedTransitAudit56{rawStepIndex=rawIndex,spawnId=spawn.id,bedId=p.id,x=p.x,y=p.y,hp=p.hp,fromY=spawn.fromY,toY=spawn.toY});
                    }
                }
                if(totals!=null){var column=totals.SingleOrDefault(c=>c.column==x);if(column==null){column=new SpawnColumnAudit{column=x,topY=top};totals.Add(column);}check(column.topY==top,"Recorded source-column entrance changed.");column.count++;column.bedTransits+=bedCount;column.minFromY=Math.Min(column.minFromY,spawn.fromY);column.maxFromY=Math.Max(column.maxFromY,spawn.fromY);if(gap){column.gapTransits++;if(column.firstGapTransitId==0){column.firstGapTransitId=spawn.id;column.firstGapTransitRawStep=rawIndex;}}}births++;
            }}return births;
        }
    }
}
#endif
