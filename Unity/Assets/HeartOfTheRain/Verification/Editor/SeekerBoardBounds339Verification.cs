#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class SeekerBoardBounds339Verification {
        [Serializable] sealed class Report {public string status="FAIL_SEEKER_BOUNDS339",error="";public int checks,flightSamples,trailSamples;public bool fallingDebrisClipped;}
        public static void Run(){
            var report=new Report();
            void Check(bool okay,string message){report.checks++;if(!okay)throw new InvalidOperationException(message);}
            try{
                var plan=ReviewPlan.Build(9,11,11,new Vector2Int(4,10),false,5,new Vector2Int(0,0));
                Check(plan.flight!=null&&plan.flight.targetX==0&&plan.flight.targetY==0,"Rain Seeker target changed");
                var empty=new BoardSnapshot{pieces=Array.Empty<Piece>(),goals=Array.Empty<Goal>()};
                var step=new BoardStep{kind="power",before=empty,after=empty,powerPlan=plan};
                var view=new BoardPresentation{columns=9,rows=11};view.Add(step,0);
                foreach(var effect in plan.effects.Where(e=>e.clip!=null&&
                    (e.clip.StartsWith("RS_",StringComparison.Ordinal)||e.clip.StartsWith("GS_",StringComparison.Ordinal)))){
                    float t=effect.start+effect.duration*.5f;
                    var draws=view.Sample(null,empty,t,0).Where(d=>d.bank=="originalPower"&&d.key==effect.clip).ToArray();
                    Check(draws.Length>0,"Rain Seeker phase not sampled: "+effect.clip);
                    foreach(var draw in draws){
                        Check(draw.masked,"Rain Seeker visual lacks board mask: "+effect.clip);
                        if(effect.flightMotion>0)Check(draw.x>=0&&draw.x<=8&&draw.y>=0&&draw.y<=10,
                            "Rain Seeker flight center exceeds board: "+effect.clip);
                        if(effect.flightMotion>0)report.flightSamples++;if(effect.clip=="RS_Trail")report.trailSamples++;
                    }
                }
                Check(report.flightSamples>=4&&report.trailSamples>8,"Flight and trail phases missing");
                var fallback=new ReviewPlan{columns=9,rows=11,kind=11,
                    effects=new[]{new ReviewFx{atlas=29,clip="RS_Flight",x=4,y=10.49f,start=0,duration=.3f,scale=1.61f,order=50}}};
                var fallbackView=new BoardPresentation{columns=9,rows=11};
                fallbackView.Add(new BoardStep{kind="power",before=empty,after=empty,powerPlan=fallback},0);
                var fallbackBody=fallbackView.Sample(null,empty,.15f,0).Single(d=>d.key=="RS_Flight");
                Check(fallbackBody.masked&&fallbackBody.y<=10,"Unassigned Rain Seeker escapes the top row");
                var gem=new Piece{id=1,x=4,y=0,family="gem",color=2};
                var before=new BoardSnapshot{pieces=new[]{gem},goals=Array.Empty<Goal>()};
                var breakStep=new BoardStep{kind="match",before=before,after=empty,duration=.16f};
                breakStep.removed.Add(new Removed{piece=gem,time=0,cause="match"});
                var breaks=new BoardPresentation{columns=9,rows=11};breaks.Add(breakStep,0);
                var debris=breaks.Sample(null,empty,.6f,0).Single(d=>d.key=="Tile_Heart_Break");
                Check(debris.y<0&&debris.masked,"Falling bottom-row tile debris must be clipped by active-cell mask");
                var ghost=new Piece{id=2,x=0,y=10,family="ghostbox",hp=1};
                var ghostStep=new BoardStep{kind="power",before=new BoardSnapshot{pieces=new[]{ghost},goals=Array.Empty<Goal>()},after=empty,duration=.2f};
                ghostStep.removed.Add(new Removed{piece=ghost,time=0,cause="ghost_release"});
                var ghostView=new BoardPresentation{columns=9,rows=11};ghostView.Add(ghostStep,0);
                Check(ghostView.Sample(null,empty,.1f,0).Any(d=>d.key=="ghostbox_open"&&d.order==42&&d.masked),
                    "Top-row Spirit Box release must remain inside the board");
                Check(!ghostView.Sample(null,empty,.1f,0).Any(d=>d.key=="ghostBoxBurst325"||d.key=="ghostBoxBurst324"),
                    "Retired spirit-burst artwork must not return");
                Check(!ghostView.Sample(null,empty,1,0).Any(d=>d.key=="ghostbox_open"&&d.order==42),
                    "Top-row retirement effect expires");
                report.fallingDebrisClipped=true;
                report.status="PASS_SEEKER_BOUNDS339";
            }catch(Exception e){report.error=e.ToString();}
            string path=Environment.GetEnvironmentVariable("HOTR_REVIEW339_OUTPUT");
            if(string.IsNullOrWhiteSpace(path)||!Path.GetFullPath(path).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase)){
                Debug.LogError("E: verification output required");EditorApplication.Exit(1);return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(path,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status=="PASS_SEEKER_BOUNDS339"?0:1);
        }
    }
}
#endif
