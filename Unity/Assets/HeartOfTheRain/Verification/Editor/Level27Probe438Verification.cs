#if UNITY_EDITOR
using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using HeartOfTheRain.M46;
namespace HeartOfTheRain.Verification {
 public static class Level27Probe438Verification {
  [Serializable] sealed class Candidate {public int seed,moves,ghosts,violets,distance,rank,minNextRemaining=999;public bool immediateClear;}
  [Serializable] sealed class Report {public string status="PASS_LEVEL27_PROBE438",error="";public int tried,rejectedTwoMoveClears;public Candidate best;}
  static bool WonNext(BoardModel source,bool tap,int x,int y,int bx,int by,ref int remaining){var b=BoardModel.FromCheckpoint(source.Level,source.Checkpoint());var t=tap?b.Tap(x,y):b.Swap(x,y,bx,by);if(!t.accepted)return false;remaining=Math.Min(remaining,b.Goals["ghost"]+b.Goals["violet"]);return b.Status=="Won";}
  public static void Run(){var r=new Report();int exit=0;try{var l=JsonUtility.FromJson<LevelData>(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L027.json").text);for(int i=0;i<128;i++){var b=new BoardModel(l,(uint)(58227+i));var t=b.Swap(5,1,6,1);if(!t.accepted)throw new InvalidOperationException("Reference opening rejected");b.Validate();var c=new Candidate{seed=58227+i,moves=b.Moves,ghosts=b.Goals["ghost"],violets=b.Goals["violet"]};c.distance=Math.Abs(c.violets-43)+Math.Abs(c.ghosts-45)*10;foreach(var p in b.Pieces.Values.Where(p=>p.family=="power"))c.immediateClear|=WonNext(b,true,p.x,p.y,0,0,ref c.minNextRemaining);foreach(var pair in b.LegalSwaps())c.immediateClear|=WonNext(b,false,pair[0].x,pair[0].y,pair[1].x,pair[1].y,ref c.minNextRemaining);c.rank=c.distance*1000+(c.immediateClear?100000:0);r.tried++;if(c.immediateClear)r.rejectedTwoMoveClears++;if(r.best==null||c.rank<r.best.rank||c.rank==r.best.rank&&c.minNextRemaining>r.best.minNextRemaining)r.best=c;}}catch(Exception e){r.status="FAIL_LEVEL27_PROBE438";r.error=e.ToString();exit=1;}File.WriteAllText(Environment.GetEnvironmentVariable("HOTR_REVIEW438_PROBE"),JsonUtility.ToJson(r,true));EditorApplication.Exit(exit);}
 }
}
#endif
