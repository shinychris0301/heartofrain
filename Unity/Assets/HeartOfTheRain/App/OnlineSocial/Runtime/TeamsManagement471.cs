using System;
using System.Linq;

namespace HeartOfTheRain.App.OnlineSocial {
    [Serializable] public sealed class SocialRemovedTeamMember471 {public string playerId,displayName;}
    [Serializable] public sealed class SocialRemovedTeamMembers471 {public string teamId,nextCursor;public bool hasMore;public SocialRemovedTeamMember471[] members;}
    public sealed partial class SocialBackendClient82 {
        public void GetRemovedTeamMembers471(string team,string after,int limit,Action<SocialReply82<SocialRemovedTeamMembers471>> done) {
            if(!Input(done,()=>{Segment(team);Cursor(after);Need(limit>=1&&limit<=100);}))return;
            Send("GET","/v1/teams/"+team+"/removed-members?after="+Uri.EscapeDataString(after)+"&limit="+limit,null,json=>Read<SocialRemovedTeamMembers471>(json,row=>{
                Need(Text(row,"teamId",32)==team);bool more=Flag(row,"hasMore");var entries=Array(row,"members",limit);string previous=after;
                foreach(var item in entries){var value=Obj(item);string id=Text(value,"playerId",32);Need(Id(id)&&id!=player&&string.CompareOrdinal(id,previous)>0);Name(Text(value,"displayName",512));previous=id;}
                Need(Text(row,"nextCursor",32,true)==previous&&(!more||entries.Count>0));
            }),done);
        }
    }
    public sealed partial class SocialPageSession82 {
        public bool RefreshRemovedTeamMembers471(string after="") {
            var team=Snapshot<SocialTeam82>(SocialPane82.TeamInfo);
            return team!=null&&team.isMember&&team.ownerId==PlayerId&&team.teamId==teamId&&Read<SocialRemovedTeamMembers471>(SocialPane82.RemovedTeamMembers471,done=>client.GetRemovedTeamMembers471(teamId,after,PageSize,done));
        }
        public bool ManageTeamMember471(string action,string command,string target) {
            var team=Snapshot<SocialTeam82>(SocialPane82.TeamInfo);
            if(team==null||!team.isMember||team.ownerId!=PlayerId||team.teamId!=teamId||Status(SocialPane82.TeamInfo).state!=SocialViewState82.Ready||target==PlayerId)return false;
            bool valid=action=="kick"?team.members?.Any(member=>member.playerId==target)==true:action=="unban"&&Status(SocialPane82.RemovedTeamMembers471).state==SocialViewState82.Ready&&Snapshot<SocialRemovedTeamMembers471>(SocialPane82.RemovedTeamMembers471)?.members?.Any(member=>member.playerId==target)==true;
            return valid&&Mutate(SocialPane82.TeamInfo,done=>client.ManageMember(action,command,teamId,target,done),receipt=>Invalidate(SocialPane82.TeamInfo));
        }
    }
    public sealed partial class OnlineTeamsPage82 {
        bool removedOpen471;string removedAfter471="",managementTeam471="",managementVersion471="",managementTarget471="";
        SocialTeam82 OwnedTeam471() {
            var team=session?.Snapshot<SocialTeam82>(SocialPane82.TeamInfo);
            return team!=null&&team.isMember&&team.ownerId==session.PlayerId&&team.teamId==session.SelectedTeamId&&session.Status(SocialPane82.TeamInfo).state==SocialViewState82.Ready?team:null;
        }
        void ResetManagement471(){removedOpen471=false;removedAfter471=managementTeam471=managementVersion471=managementTarget471="";}
        void PumpRemovedMembers471() {
            if(!removedOpen471||modal.Length>0||session==null||session.Busy||refreshing||session.PendingCommand!=null||tab!=1&&!inspectDetails)return;
            if(session.Status(SocialPane82.RemovedTeamMembers471).state==SocialViewState82.NotLoaded&&OwnedTeam471()!=null)session.RefreshRemovedTeamMembers471(removedAfter471);
        }
        void FillManagement471(OnlineTeamsView82 view) {
            bool owner=view.team?.isMember==true&&view.team.ownerId==view.selfId;
            view.removedOpen471=owner&&removedOpen471;view.removedHasBack471=removedAfter471.Length>0;
            var list=owner?session?.PresentationSnapshot<SocialRemovedTeamMembers471>(SocialPane82.RemovedTeamMembers471):null;
            view.removed471=list?.teamId==view.team?.teamId?list:null;
            var status=session?.Status(SocialPane82.RemovedTeamMembers471);view.removedReady471=status?.state==SocialViewState82.Ready;
            view.removedStatus471=status==null||status.state==SocialViewState82.Ready||status.state==SocialViewState82.NotLoaded?"":OnlineTeamsText82.Status(status);
        }
        bool RequestManagement471(string action) {
            bool confirm=modal=="kick471"||modal=="unban471";
            if(confirm&&action=="cancel"){modal="";Reflow(ScrollPosition,true);return true;}
            if(confirm&&action=="confirm"){
                var team=OwnedTeam471();
                if(session?.Busy!=false||refreshing||session.PendingCommand!=null)return true;
                if(team==null||team.teamId!=managementTeam471||team.membershipVersion!=managementVersion471){modal="";localNotice=HeartOfTheRain.App.TeamsAccess.TeamsAccessText109.T("membership_changed471");needsRefresh=true;Reflow(ScrollPosition,true);return true;}
                string operation=modal=="kick471"?"kick":"unban";modal="";summaryPollAt471=0;removedAfter471="";
                Write(()=>session.ManageTeamMember471(operation,Guid.NewGuid().ToString("N"),managementTarget471),SocialPane82.TeamInfo);return true;
            }
            bool kick=action.StartsWith("kick471:",StringComparison.Ordinal),unban=action.StartsWith("unban471:",StringComparison.Ordinal);
            if(action=="removed-close471"){removedOpen471=false;Reflow(ScrollPosition,true);return true;}
            if(!kick&&!unban&&action!="removed-open471"&&action!="removed-more471"&&action!="removed-first471")return false;
            if(modal.Length>0||session?.Busy!=false||refreshing||session.PendingCommand!=null)return true;
            var owned=OwnedTeam471();if(owned==null)return true;
            if(action=="removed-open471"||action=="removed-more471"||action=="removed-first471"){
                if(action=="removed-more471"){var old=session.Snapshot<SocialRemovedTeamMembers471>(SocialPane82.RemovedTeamMembers471);if(old?.teamId!=owned.teamId||!old.hasMore)return true;removedAfter471=old.nextCursor;}else removedAfter471="";
                removedOpen471=true;session.RefreshRemovedTeamMembers471(removedAfter471);Reflow(ScrollPosition,true);return true;
            }
            string target=action.Substring(kick?8:9),name;
            if(target==session.PlayerId)return true;
            if(kick){var member=owned.members?.FirstOrDefault(value=>value.playerId==target);if(member==null)return true;name=member.displayName;}
            else{var list=session.Snapshot<SocialRemovedTeamMembers471>(SocialPane82.RemovedTeamMembers471);var member=list?.teamId==owned.teamId?list.members?.FirstOrDefault(value=>value.playerId==target):null;if(member==null||session.Status(SocialPane82.RemovedTeamMembers471).state!=SocialViewState82.Ready)return true;name=member.displayName;}
            managementTeam471=owned.teamId;managementVersion471=owned.membershipVersion;managementTarget471=target;confirmationName=name;modal=kick?"kick471":"unban471";Reflow(ScrollPosition,true);return true;
        }
    }
}
