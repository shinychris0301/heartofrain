using System;using System.Linq;using System.Collections.Generic;using HeartOfTheRain.M46;
namespace HeartOfTheRain.M47 {
 [Serializable] public class FeedbackCue {public string id,haptic;public float time,gain=1;}
 public static class FeedbackPlan {
  public static List<FeedbackCue> Build(BoardStep s)=>Build(s,null);
  static List<FeedbackCue> Build(BoardStep s,TurtlePayloadTiming timing){
   if(s.playbackTracks!=null){
    var combined=new List<FeedbackCue>();
    foreach(var track in s.playbackTracks){
     bool struck=track.turtleChain&&track.leadIn>0;
     var plan=track.step.powerPlan;
     var launch=BoardPlayback.HeldPowerLaunch(track.Shown,track.holdAt,track.holdFor,track.simultaneousRelease);
     foreach(var cue in Build(track.Shown,track.turtlePayload)){
      if(struck&&cue.time<track.leadIn&&(cue.id=="bomb_charge"||cue.id=="orb_spin"))continue;
      float time=BoardPlayback.TrackTime(track,cue.time);
      if(launch!=null&&(cue.id=="rocket_launch"||cue.id=="bomb_blast")&&Math.Abs(cue.time-launch.start)<.0001f)
       time=track.start+BoardPlayback.ClockTime(cue.time,track.leadIn,0,0,track.windup,
        BoardPlayback.PowerDurationScale(plan),BoardPlayback.ComboWindupScale(plan));
      combined.Add(new FeedbackCue{id=cue.id,haptic=cue.haptic,time=time,gain=cue.gain});
     }
    }
    foreach(var m in s.motion)foreach(float time in LocalCascadeContinuation.LandingContacts(m))
     if(!combined.Any(c=>c.id=="tile_land"&&Math.Abs(c.time-time)<.06f))
      combined.Add(new FeedbackCue{id="tile_land",time=time,gain=.5f});
    return combined.OrderBy(c=>c.time).ToList();
   }
   var list=new List<FeedbackCue>();var keys=new HashSet<string>();
   void Add(string id,float t,float gain=1,string haptic=null){t=Math.Max(0,Math.Min(s.duration,t));var key=id+"/"+(int)(t/.045f);if(keys.Add(key))list.Add(new FeedbackCue{id=id,time=t,gain=gain,haptic=haptic});}
   if(s.kind=="swap")Add("tile_swap",0,.75f);
   if(s.kind=="match")Add("tile_match",BoardPlayback.MatchContact(s),.8f);
   if(s.kind=="gravity")foreach(var m in s.motion)foreach(float time in LocalCascadeContinuation.LandingContacts(m))Add("tile_land",time,.5f);
   if(s.kind=="deliver")Add("jar_collect",.7f,1,"success");
   if(s.kind=="grow")Add("foliage_clear",.18f,.4f);
   if(s.kind=="shuffle")Add("atlas_shuffle",0,.6f);
   if(s.created.Any(p=>p.family=="power"))Add("power_create",s.kind=="match"?BoardPlayback.MatchContact(s):.18f,.8f);
   if(s.booster!=null){var b=s.booster;
    if(b.kind==BoosterKind.Hammer){Add("hammer_swing",.58f,.8f);Add("hammer_hit",.8f,1,"impact");}
    if(b.kind==BoosterKind.Axe){Add("axe_sweep",.46f,.9f);Add("seeker_hit",.64f,.55f,"impact");}
    if(b.kind==BoosterKind.Ram){Add("ram_charge",.15f,.65f);Add("ram_hit",.64f,1,"impact");}
    if(b.kind==BoosterKind.Atlas){Add("atlas_open",.12f,.8f);Add("atlas_shuffle",.78f,.9f);Add("ui_select",2.1f,.6f,"select");}
   }
   var p=s.powerPlan;if(p!=null){int k=p.kind;float t=p.primary;
    bool orb=k==7||k==8||k==9||k==10||k==15||k==20;
    if(k==7){
     Add("orb_spin",p.activation-.34f,.8f);
     var beams=p.beams??Array.Empty<ReviewBeam>();
     float Impact(ReviewBeam beam){
      var hit=p.TileAt(beam.targetX,beam.targetY).hit;
      return timing?.ContactTime(beam.targetX,beam.targetY,hit)??hit;
     }
     float lastImpact=beams.Length==0?t:beams.Max(Impact);
     foreach(var beam in beams){
      Add("orb_beam",beam.start,.32f);
      float impact=Impact(beam);
      if(lastImpact-impact>.03f)Add("orb_starlight",impact,.25f);
     }
     Add("orb_starlight",lastImpact,.75f,"impact");
    }
    else if(orb){Add("orb_spin",Math.Max(0,t-.9f),.8f);foreach(var b in p.beams??new ReviewBeam[0])Add("orb_beam",b.start,.32f);Add("orb_starlight",t,.75f,"impact");}
    else if(k==4||k==5||k==6)Add("rocket_launch",t,.9f,"impact");
    else if(k==21){Add("bomb_charge",Math.Max(0,t-.5f),.7f);Add("bomb_blast",t,1,"impact");}
    else if(k==2||k==3){Add("combo_merge",.5f,.7f);Add("combo_blast",t,1,"combo");}
    if(k==16||k>=17&&k<=20)Add("golden_split",Math.Max(0,p.launchTime-.25f),.7f);
    if(k==BoardModel.DoubleGoldenSeekerCombo){
     foreach(var effect in p.effects){
      if(effect.clip=="GS_Idle"&&effect.tween)Add("combo_merge",effect.start,.7f);
      if(effect.clip=="GS_TwinFlash")Add("golden_split",effect.start,.7f);
     }
    }
    var flights=new List<ReviewFlight>(p.flights??new ReviewFlight[0]);if(p.flight!=null&&!flights.Contains(p.flight))flights.Add(p.flight);
    foreach(var f in flights){
     Add("seeker_launch",f.start,.5f);
     float arrival=f.start+f.travel;
     if(timing!=null)arrival=timing.ContactTime(f.targetX,f.targetY,arrival);
     Add(f.payload==21?"bomb_blast":f.payload==4||f.payload==5?"rocket_launch":"seeker_hit",arrival,.65f,"impact");
    }
    foreach(var b in p.blasts??new ReviewBlast[0])if(b.affectsCells)Add("bomb_blast",b.start,.45f);
   }
   foreach(var d in s.damage){string id=d.afterHP>0?"obstacle_crack":(d.family=="crate"||d.family=="cabinet")?"wood_break":(d.family=="moss"||d.family=="pod")?"foliage_clear":(d.family=="stone"||d.family=="crystal")?"stone_break":"metal_break";Add(id,d.time,.5f);}
   foreach(var c in s.collections)Add("jar_collect",c.arrival,.6f);
   return list.OrderBy(c=>c.time).ToList();
  }
 }
}
