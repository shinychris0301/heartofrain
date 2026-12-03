using HeartOfTheRain.App.Profile;

namespace HeartOfTheRain.App.OnlineSocial {
    public sealed partial class OnlineTeamsPage82 {
        SocialPageSession82 summaryOwner471;string summaryTeam471,summaryCanonicalChecked471;double summaryPollAt471;
        bool DeviceProgress471 { get {var profile=home?home.GetComponent<PlayerProfileHost>():null;return profile&&profile.LocalEconomyMode;} }
        void PumpTeamSummary471() {
            if(session==null||modal.Length>0||refreshing||session.Busy||session.PendingCommand!=null||accessCreate||giftsOpen110||ownedMailOpen111||tab!=1&&!inspectDetails)return;
            if(summaryOwner471!=session||summaryTeam471!=session.SelectedTeamId){summaryOwner471=session;summaryTeam471=session.SelectedTeamId;summaryPollAt471=0;summaryCanonicalChecked471=null;}
            var latest=session.Status(SocialPane82.TeamSummary471).state==SocialViewState82.Ready?session.PresentationSnapshot<SocialTeamSummary471>(SocialPane82.TeamSummary471):null;
            var canonical=session.PresentationSnapshot<SocialTeam82>(SocialPane82.TeamInfo);
            string observed=latest==null?null:latest.serverUtc+"|"+latest.ownerId+"|"+latest.memberCount+"|"+latest.isMember+"|"+latest.membershipVersion;
            if(latest!=null&&latest.teamId==session.SelectedTeamId&&observed!=summaryCanonicalChecked471&&!SocialPageSession82.SummaryMatches471(canonical,latest)){
                summaryCanonicalChecked471=observed;summaryPollAt471=AuthorizationNow+30;session.RefreshTeam();return;
            }
            if(AuthorizationNow<summaryPollAt471)return;
            var team=canonical;
            if(team==null||session.Status(SocialPane82.TeamInfo).state!=SocialViewState82.Ready)return;
            if(summaryOwner471!=session||summaryTeam471!=team.teamId){summaryOwner471=session;summaryTeam471=team.teamId;summaryPollAt471=0;}
            if(AuthorizationNow<summaryPollAt471)return;
            summaryPollAt471=AuthorizationNow+30;session.RefreshTeamSummary471();
        }
        SocialTeamSummary471 TeamSummary471(SocialTeam82 team) {
            if(team==null||session==null||session.Status(SocialPane82.TeamSummary471).state!=SocialViewState82.Ready)return null;
            var summary=session.PresentationSnapshot<SocialTeamSummary471>(SocialPane82.TeamSummary471);
            // An old roster or a response for a previously inspected team must
            // never provide another membership's private contribution counters.
            if(!SocialPageSession82.SummaryMatches471(team,summary))return null;
            return summary;
        }
    }
}
