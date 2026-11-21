#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using HeartOfTheRain.M46;
using HeartOfTheRain.App.PreLevel;
using UnityEngine;
using UnityEditor;
namespace HeartOfTheRain.Verification {
 public static class TutorialCoverage426Verification {
  [Serializable] sealed class Report {public string status,error="";public int checks,engineErrors;public bool allTutorialsCorrect;public List<TutorialCase426> levels=new List<TutorialCase426>();}
  static Report r;static void Need(bool ok,string why){r.checks++;if(!ok)throw new InvalidOperationException(why);}
  static string Output=>Environment.GetEnvironmentVariable("HOTR_REVIEW426_NATIVE_OUTPUT");
  static BoardModel New(int n){var path="Assets/HeartOfTheRain/M47/Data/Levels/C01_L"+n.ToString("000")+".json";var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(path));return new BoardModel(RegularTiles402.Upgrade(level),(uint)level.tileSeed);}
  public static void Run(){r=new Report{status="RUNNING"};Application.logMessageReceived+=(m,s,t)=>{if(t==LogType.Error||t==LogType.Exception||t==LogType.Assert)r.engineErrors++;};int exit=1;
   try{Directory.CreateDirectory(Output);foreach(int n in Enumerable.Range(1,16)){
    var b=New(n);b.Validate();Need(b.Level.columns==9&&b.Level.rows>=9&&b.Level.rows<=11,"Board dimensions");Need(b.Pieces.Values.Where(p=>p.family=="gem").All(p=>p.color==1||p.color==2||p.color==4||p.color==5),"Four colors only");
    var cards=ObstacleIntroductionRules.Plan(b.Level,n-1,false,false);var c=new TutorialCase426{level=n,seed=b.Level.tileSeed,kind="no-guided-opening-observed",introductions=cards.Select(v=>v.Family).ToArray(),referenceScope="Retained opening and accepted-action trace; absence in this trace does not prove absence in every reference version."};
    if(n==1){c.kind="guided-match";c.ax=5;c.ay=6;c.bx=5;c.by=5;}if(n==4){c.kind="guided-match";c.ax=4;c.ay=4;c.bx=4;c.by=3;}if(n==5){c.kind="guided-square";c.ax=4;c.ay=6;c.bx=4;c.by=5;}if(n==10){c.kind="guided-match";c.ax=2;c.ay=7;c.bx=3;c.by=7;}
    if(n==12){c.kind="free-hammer";c.ax=4;c.ay=9;int before=b.Moves;Need(!b.Tap(0,6).accepted&&b.OpeningHammerPending,"Wrong Hammer target blocked");Need(b.Tap(4,9).accepted&&!b.OpeningHammerPending&&b.Moves==before,"Free Hammer durable one-shot");Need(!b.UseFreeOpeningHammer(4,9).accepted,"Free Hammer cannot repeat");c.expectedMoves=before;}
    else if(c.ax>=0){var t=b.Swap(c.ax,c.ay,c.bx,c.by);Need(t.accepted,"Reference opening accepted at Level "+n);c.expectedMoves=b.Moves;Need(b.Moves==b.Level.movesProposal-1,"Exactly one opening move");if(n==5)Need(b.Pieces.Values.Any(p=>p.family=="power"&&p.power==11),"Square creates the approved Rain Seeker");
     bool found=false;foreach(var p in New(n).Pieces.Values.Where(p=>p.family=="gem").OrderBy(p=>p.y).ThenBy(p=>p.x)){foreach(var d in new[]{new Cell(1,0),new Cell(0,1)}){int x=p.x+d.x,y=p.y+d.y;if(p.x==c.ax&&p.y==c.ay&&x==c.bx&&y==c.by||x==c.ax&&y==c.ay&&p.x==c.bx&&p.y==c.by)continue;var other=New(n);if(other.Swap(p.x,p.y,x,y).accepted){c.wrongX=p.x;c.wrongY=p.y;c.wrongToX=x;c.wrongToY=y;found=true;break;}}if(found)break;}Need(found,"Legal alternative for wrong-guidance input test");}
    Need(ObstacleIntroductionRules.Plan(New(n).Level,n-1,true,false).Length==0,"Retry introduction suppression");Need(ObstacleIntroductionRules.Plan(New(n).Level,n-1,false,true).Length==0,"Already-started introduction suppression");Need(ObstacleIntroductionRules.Plan(New(n).Level,n,false,false).Length==0,"Completed introduction suppression");r.levels.Add(c);
   }
   var clock=new ObstacleIntroductionClock{MinimumVisibleSeconds=7};clock.Reset(0,true);clock.Sample(2,false);clock.Sample(30,false);Need(!clock.Finished,"Background time cannot finish intro");clock.Sample(31,true);clock.Sample(36.3,true);Need(clock.Finished,"Foreground time completes intro");Need(r.engineErrors==0,"No engine errors");r.status="PASS_AUDIT_BASELINE426";r.allTutorialsCorrect=false;File.WriteAllText(Path.Combine(Output,"TutorialCases426.json"),JsonUtility.ToJson(new TutorialCases426{levels=r.levels.ToArray()},true));exit=0;
   }catch(Exception e){r.status="FAIL_AUDIT_BASELINE426";r.error=e.ToString();}File.WriteAllText(Path.Combine(Output,"NativeChecks.json"),JsonUtility.ToJson(r,true));Debug.Log(r.status+" "+r.error);EditorApplication.Exit(exit);
  }
 }
}
#endif
