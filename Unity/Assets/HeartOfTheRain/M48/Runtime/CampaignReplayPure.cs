using System;using System.Linq;using System.Globalization;using HeartOfTheRain.M46;
namespace HeartOfTheRain.M48 {
 [Serializable] public class ReplayMove {public string kind,before,after;public int ax,ay,bx,by;}
 [Serializable] public class CampaignReplay {public int level,seed,budget;public string expectedStatus;public ReplayMove[] actions;}
 [Serializable] public class CampaignReplaySet {public string milestone,scope;public CampaignReplay[] runs;}
 public static class CampaignReplayRules {
  public static string Fingerprint(BoardModel b){
   var state=string.Join(";",b.Pieces.Values.OrderBy(p=>p.y).ThenBy(p=>p.x).Select(p=>$"{p.x},{p.y},{p.family},{p.color},{p.hp},{p.power}"))+"|"+string.Join(";",b.Goals.OrderBy(x=>x.Key).Select(x=>x.Key+":"+x.Value))+"|"+b.Moves+"|"+b.Status;
   if(b.Level.referenceEggReserve>0)state+="|eggReserve:"+b.RemainingEggReserve;
   if(b.RemainingGuardiansByColumn!=null)state+="|guardianReserve:"+string.Join(",",b.RemainingGuardiansByColumn);
   if(b.RemainingMummiesByColumn!=null)state+="|mummyReserve:"+string.Join(",",b.RemainingMummiesByColumn);
   if(b.RemainingPumpkinsByColumn!=null)state+="|pumpkinReserve:"+string.Join(",",b.RemainingPumpkinsByColumn);
   if(b.CoveredFloor.Count>0)state+="|floor:"+string.Join(",",b.CoveredFloor.OrderBy(k=>k));
   if(b.Level.cameraBindingVersion==1)state+="|camera:"+string.Join(",",b.Pieces.Values.Where(p=>p.CameraBindingOwnerId!=0).OrderBy(p=>p.id).Select(p=>$"{p.id}:{p.ownerId}"));
   if(b.Level.UsesChapterFourObstacles){state+="|petals:"+string.Join(",",b.Petals.OrderBy(k=>k));state+="|trellises:"+string.Join(",",b.Pieces.Values.Where(p=>p.family=="frosttrellis").OrderBy(p=>p.id).Select(p=>$"{p.id}:{p.lastTrellisHit}"));}
   if(b.Level.UsesChapterFiveObstacles)state+="|reservoir:"+string.Join(",",b.Pieces.Values.Where(p=>BoardModel.ReservoirFamily(p.family)).OrderBy(p=>p.id).Select(p=>$"{p.id}:{p.ownerId}"));
   if(b.Level.diamondKeys?.Length>0)state+="|keys:"+string.Join(",",b.RemainingDiamondKeys.OrderBy(k=>k));
   if(b.Level.spikeTrapCells?.Length>0)state+="|traps:"+string.Join(",",b.FlatTraps.OrderBy(k=>k));
   if(b.Level.UsesChapterNineObstacles)state+=b.WinterFingerprint();
   if(b.Level.IsChapterTen && b.Goals.TryGetValue("goldenegg",out int remainingEggs) && remainingEggs>0)state+="|coops:"+b.CoopPhase;
   ulong hash=14695981039346656037UL;unchecked{foreach(char c in state){hash^=c;hash*=1099511628211UL;}}return hash.ToString("x16",CultureInfo.InvariantCulture);
  }
  public static bool Apply(BoardModel board,ReplayMove move,out TurnResult result,out string error){
   result=null;error="";
   if(move==null||Fingerprint(board)!=move.before){error="Replay stopped: board differs before action.";return false;}
   if(move.kind!="tap"&&move.kind!="swap"){error="Replay stopped: unsupported action.";return false;}
   result=move.kind=="tap"?board.Tap(move.ax,move.ay):board.Swap(move.ax,move.ay,move.bx,move.by);
   if(!result.accepted){error="Replay stopped: action rejected — "+result.reason;return false;}
   if(Fingerprint(board)!=move.after){error="Replay stopped: board differs after action.";return false;}return true;
  }
 }
}
