using System;
using System.Collections.Generic;
using System.Linq;

namespace HeartOfTheRain.App.OnlineSocial {
    [Serializable] public sealed class SocialTeamMemberSummary471 {
        public string playerId,displayName; public bool isOwner,scoreAvailable; public int score; public long weeklyHelps;
    }
    [Serializable] public sealed class SocialTeamSummary471 {
        public string teamId,name,description,ownerId,badgeId,scoreSource,accessType,membershipVersion,leaveRestrictionReason;
        public int memberCount,capacity,score,requiredLevel; public bool isMember,scoreAvailable,leaveClosesTeam;
        public long serverUtc,weekStartsAt,weekEndsAt,weeklyHelps; public SocialTeamMemberSummary471[] members;
    }
    public sealed partial class SocialBackendClient82 {
        public void GetTeamSummary471(string target,Action<SocialReply82<SocialTeamSummary471>> done) {
            if(!Input(done,()=>Segment(target)))return;
            Send("GET","/v1/teams/"+target+"/summary",null,json=>Read<SocialTeamSummary471>(json,row=>{
                Need(Team(row)==target);bool member=Flag(row,"isMember");
                Need(Text(row,"scoreSource",64)=="server_verified_opted_in_team_completed_levels");
                long score=Number(row,"score",0,5000);Need(Flag(row,"scoreAvailable")||score==0);
                Need(Text(row,"accessType",16)=="Open"&&Number(row,"requiredLevel",0,0)==0);
                long start=Number(row,"weekStartsAt",1,253402300799L-604800),end=Number(row,"weekEndsAt",start+604800,start+604800);
                Number(row,"serverUtc",start,end-1);Number(row,"weeklyHelps",0,int.MaxValue);
                var monday=DateTimeOffset.FromUnixTimeSeconds(start);Need(monday.DayOfWeek==DayOfWeek.Monday&&monday.TimeOfDay==TimeSpan.Zero);
                if(!member){Need(!row.ContainsKey("members")&&!row.ContainsKey("membershipVersion")&&!row.ContainsKey("leaveClosesTeam")&&!row.ContainsKey("leaveRestrictionReason"));return;}
                Need(Id(Text(row,"membershipVersion",32)));Flag(row,"leaveClosesTeam");
                Need(new[]{"","transfer_ownership_first"}.Contains(Text(row,"leaveRestrictionReason",64,true)));
                long count=Number(row,"memberCount",1,100),totalHelps=0,totalScore=0;var seen=new HashSet<string>(StringComparer.Ordinal);
                foreach(var item in Array(row,"members",(int)count)){
                    var value=Obj(item);string id=Text(value,"playerId",32);Need(Id(id)&&seen.Add(id));Name(Text(value,"displayName",512));
                    Need(Flag(value,"isOwner")== (id==Text(row,"ownerId",32)));
                    long points=Number(value,"score",0,50);Need(Flag(value,"scoreAvailable")||points==0);totalScore+=points;totalHelps+=Number(value,"weeklyHelps",0,int.MaxValue);
                }
                Need(totalHelps==Number(row,"weeklyHelps",0,int.MaxValue));if(Flag(row,"scoreAvailable"))Need(totalScore==score);
            }),done);
        }
    }
    public sealed partial class SocialPageSession82 {
        internal static bool SummaryMatches471(SocialTeam82 team,SocialTeamSummary471 summary)=>team!=null&&summary!=null&&team.teamId==summary.teamId&&team.ownerId==summary.ownerId&&team.isMember==summary.isMember&&team.memberCount==summary.memberCount&&(!team.isMember||team.membershipVersion==summary.membershipVersion);
        void ClearPrivateTeam471() {
            foreach(var target in new[]{SocialPane82.TeamChat,SocialPane82.TeamLives110,SocialPane82.TeamTail110,SocialPane82.RemovedTeamMembers471}){views.Remove(target);states.Remove(target);}
            newTeamMessages110=false;messageViewportAtLatest=false;ClearMail111();ClearInvites112();
        }
        void AcceptCanonicalTeam471(SocialTeam82 team){if(!team.isMember){ClearPrivateTeam471();var summary=PresentationSnapshot<SocialTeamSummary471>(SocialPane82.TeamSummary471);if(summary?.isMember==true){views.Remove(SocialPane82.TeamSummary471);states.Remove(SocialPane82.TeamSummary471);}}if(team.ownerId!=PlayerId){views.Remove(SocialPane82.RemovedTeamMembers471);states.Remove(SocialPane82.RemovedTeamMembers471);}}
        public bool RefreshTeamSummary471() {
            if(teamId==null||Busy||!ActiveOwner())return false;
            views.Remove(SocialPane82.TeamSummary471);states.Remove(SocialPane82.TeamSummary471);
            return Read<SocialTeamSummary471>(SocialPane82.TeamSummary471,done=>client.GetTeamSummary471(teamId,done),summary=>{
                var canonical=PresentationSnapshot<SocialTeam82>(SocialPane82.TeamInfo);
                if(!SummaryMatches471(canonical,summary)){ClearPrivateTeam471();views.Remove(SocialPane82.TeamInfo);states.Remove(SocialPane82.TeamInfo);}
                else if(!summary.isMember)ClearPrivateTeam471();
            });
        }
    }
}
