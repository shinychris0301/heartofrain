#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.OnlineIdentity;
using HeartOfTheRain.App.OnlineSocial;
using HeartOfTheRain.App.RuStore;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class TeamsSummary471HttpVerification {
        [Serializable] sealed class Connection {
            public string runId, origin; public int pid; public long clock;
            public bool actualBackend, replayEnabled, providersEnabled, productionEnabled;
        }
        [Serializable] sealed class Report {
            public string status="RUNNING", utc, unity;
            public string scope="Actual Unity signed managed guests and authenticated social HTTP against a disposable owned loopback backend/SQLite. Explicit fixed clock; no gameplay, Android/device, hosted service, provider or production acceptance.";
            public int checks, cases, managedGuests, signedRequests, socialRequests, walletReads;
            public bool actualHttp=true, ordinaryProfilesPreserved, serverReviewPreserved, settingsPreserved, languagePreferencePreserved;
            public List<int> signedStatuses=new List<int>(), socialStatuses=new List<int>();
            public List<string> passed=new List<string>(), errors=new List<string>();
        }
        static Report report; static Connection connection; static string output, vaultRoot, profiles, server, settings;
        static bool finished, hadLanguage; static int language; static double deadline; static AsyncOperation waiting;
        static readonly Stack<IEnumerator> stack=new Stack<IEnumerator>();
        static readonly Queue<IEnumerator> dispatched=new Queue<IEnumerator>();
        static readonly List<IDisposable> cleanup=new List<IDisposable>();
        static readonly List<SocialBackendClient82> clients=new List<SocialBackendClient82>();
        static readonly List<IdentityHttpTransport82> transports=new List<IdentityHttpTransport82>();

        static string Id()=>Guid.NewGuid().ToString("N");
        static void Check(bool valid,string label) { report.checks++; if(!valid)throw new InvalidOperationException(label); }
        static void Passed(string label) { report.cases++; report.passed.Add(label); }
        static void Dispatch(IEnumerator value)=>dispatched.Enqueue(value);
        static string Digest(string path)=>!Directory.Exists(path)?"Absent":IdentityProtocol82.Sha(string.Join("\n",Directory.GetFiles(path,"*",SearchOption.AllDirectories).OrderBy(p=>p,StringComparer.Ordinal).Select(p=>p.Substring(path.Length)+":"+IdentityProtocol82.Sha(File.ReadAllBytes(p)))));
        static IEnumerator Call<T>(Action<Action<SocialReply82<T>>> invoke,Action<T> assert) where T:class {
            SocialReply82<T> reply=null; invoke(value=>reply=value); while(reply==null)yield return null;
            Check(reply.Succeeded,"Typed social HTTP response succeeds"); assert?.Invoke(reply.value);
        }
        static ManagedIdentitySession82 Manager(EditorEphemeralIdentity82 vault,string path) {
            var transport=new IdentityHttpTransport82(connection.origin,Dispatch,true); transports.Add(transport); cleanup.Add(transport);
            var manager=new ManagedIdentitySession82(vault.CreateKey(),vault.CreateStore(path),transport); cleanup.Add(manager); return manager;
        }
        static SocialBackendClient82 Client(ManagedIdentitySession82 owner,EditorEphemeralIdentity82 vault,string path) {
            var store=vault.CreateStore(path); cleanup.Add(store);
            var client=new SocialBackendClient82(connection.origin,()=>owner.HasAccess?new SocialAccess82(owner.View.playerId,owner.AccessToken):null,Dispatch,store,true,true);
            clients.Add(client); cleanup.Add(client); return client;
        }
        static IEnumerator Guest(ManagedIdentitySession82 owner) {
            IdentityReply82<IdentityView82> reply=null; owner.CreateGuest(Id(),value=>reply=value); while(reply==null)yield return null;
            Check(reply.Succeeded&&owner.HasAccess&&owner.View.hasSession,"Managed guest enrollment uses actual signed device challenge"); report.managedGuests++;
        }
        static IEnumerator Wallet(ManagedIdentitySession82 owner,Action<RuStoreServerWallet> assert) {
            var client=new RuStoreBackendClient(connection.origin,owner.AccessToken,owner.View.playerId,true,true,Dispatch); cleanup.Add(client);
            PayReply<RuStoreServerWallet> reply=null; client.GetWallet(value=>reply=value); while(reply==null)yield return null;
            report.walletReads++; Check(reply.Succeeded&&!reply.value.localProfileMutated&&!reply.value.normalUnityProfileIntegrated,"Wallet read is authoritative and isolated from the ordinary local profile"); assert(reply.value);
        }
        static IEnumerator Flow() {
            var owners=new ManagedIdentitySession82[3]; var social=new SocialBackendClient82[3];
            for(int n=0;n<owners.Length;n++) {
                var vault=new EditorEphemeralIdentity82(); cleanup.Add(vault);
                owners[n]=Manager(vault,Path.Combine(vaultRoot,"identity_"+n+".sealed")); yield return Guest(owners[n]);
                social[n]=Client(owners[n],vault,Path.Combine(vaultRoot,"social_"+n+".sealed")); int i=n;
                yield return Call<SocialMutation82>(done=>social[i].UpdateProfile(Id(),"Summary fixture "+i,true,done),null);
            }
            string owner=owners[0].View.playerId, helper=owners[1].View.playerId, team=null, request=null;
            yield return Call<SocialMutation82>(done=>social[0].CreateTeam(Id(),"Rain Summary471","Disposable native HTTP verification","drop",done),row=>team=row.teamId);
            yield return Call<SocialMutation82>(done=>social[1].JoinTeam(Id(),team,done),row=>Check(row.state=="Joined","Second managed guest joins actual team"));
            yield return Call<SocialTeams82>(done=>social[2].GetTeams("",8,"Rain Summary471",true,done),row=>Check(row.teams.Length==1&&row.teams[0].teamId==team&&row.teams[0].memberCount<row.teams[0].capacity,"Available-only directory executes the actual bounded search query"));
            yield return Call<SocialTeamSummary471>(done=>social[0].GetTeamSummary471(team,done),row=> {
                Check(row.isMember&&row.memberCount==2&&row.members.Length==2&&row.weeklyHelps==0,"New member summary starts at zero durable helps");
                Check(row.scoreAvailable&&row.score==0&&row.members.All(p=>p.scoreAvailable&&p.score==0),"New verified accounts expose zero without client score import");
                Check(row.serverUtc==connection.clock&&row.weekStartsAt<=row.serverUtc&&row.serverUtc<row.weekEndsAt&&row.weekEndsAt-row.weekStartsAt==604800,"Actual fixed service time identifies one UTC week");
            });
            yield return Call<SocialWeeklyTeamRanks>(done=>social[0].GetWeeklyTeamRanks("global",0,8,done),row=> {
                Check(row.hasTeam&&!row.hasSelfEntry&&string.IsNullOrEmpty(row.selfEntry?.teamId)&&row.entries.All(entry=>entry.teamId!=team),"A member of an inactive-scoring team has no weekly rank before a help is committed");
                Check(row.scope=="global"&&row.regionCode==""&&row.scoreSource==SocialWeeklyTeamRanks.ScoreSource&&row.tiesShareRank&&!row.rewardGranted,"Actual weekly endpoint identifies authoritative help scores without rewards");
                var starts=DateTimeOffset.FromUnixTimeSeconds(row.weekStartsAt);
                Check(row.serverUtc==connection.clock&&row.weekStartsAt<=row.serverUtc&&row.serverUtc<row.weekEndsAt&&row.weekEndsAt-row.weekStartsAt==604800&&starts.DayOfWeek==DayOfWeek.Monday&&starts.TimeOfDay==TimeSpan.Zero,"Weekly rankings use the service's Monday-to-Monday UTC window");
            });
            Passed("Actual signed guests and initial team summary contract");

            yield return Call<SocialMutation82>(done=>social[0].RequestTeamLives110(Id(),team,done),row=>request=row.requestId);
            string helpCommand=Id(); string firstHelp=null;
            yield return Call<SocialMutation82>(done=>social[1].HelpTeamLife110(helpCommand,team,request,done),row=>firstHelp=JsonUtility.ToJson(row));
            yield return Call<SocialMutation82>(done=>social[1].HelpTeamLife110(helpCommand,team,request,done),row=>Check(firstHelp==JsonUtility.ToJson(row),"Exact help retry returns same durable receipt"));
            yield return Call<SocialTeamSummary471>(done=>social[0].GetTeamSummary471(team,done),row=> {
                Check(row.weeklyHelps==1&&row.members.Single(p=>p.playerId==helper).weeklyHelps==1&&row.members.Single(p=>p.playerId==owner).weeklyHelps==0,"One donation counts once in team and donor totals");
            });
            yield return Call<SocialTeamSummary471>(done=>social[2].GetTeamSummary471(team,done),row=>Check(!row.isMember&&(row.members==null||row.members.Length==0)&&row.weeklyHelps==1,"Outsider sees public aggregate without private roster"));
            yield return Call<SocialWeeklyTeamRanks>(done=>social[2].GetWeeklyTeamRanks("global",0,8,done),row=> {
                var entry=row.entries.Single(value=>value.teamId==team);
                Check(entry.name=="Rain Summary471"&&entry.badgeId=="drop"&&entry.score==1&&entry.memberCount==2&&entry.rank==1,"An outsider sees the positive weekly score exactly once after a retried donation");
                Check(!row.hasTeam&&!row.hasSelfEntry&&string.IsNullOrEmpty(row.selfEntry?.teamId),"An outsider receives no private team pin");
            });
            yield return Call<SocialWeeklyTeamRanks>(done=>social[1].GetWeeklyTeamRanks("global",0,8,done),row=> {
                var entry=row.entries.Single(value=>value.teamId==team);
                Check(row.hasTeam&&row.hasSelfEntry&&row.selfEntry?.teamId==team&&row.selfEntry.score==entry.score&&row.selfEntry.rank==entry.rank,"Member pin matches the authoritative weekly row");
            });
            Passed("Real donation, immutable retry and member/outsider summary privacy");

            yield return Call<SocialMutation82>(done=>social[0].Block(Id(),helper,done),null);
            yield return Call<SocialTeamSummary471>(done=>social[0].GetTeamSummary471(team,done),row=>Check(row.memberCount==2&&row.members.Length==1&&row.members[0].playerId==owner&&row.weeklyHelps==0,"Blocking hides donor row and contribution from viewer"));
            yield return Call<SocialWeeklyTeamRanks>(done=>social[0].GetWeeklyTeamRanks("global",0,8,done),row=>Check(row.hasTeam&&!row.hasSelfEntry&&row.entries.All(entry=>entry.teamId!=team),"A blocked helper does not contribute to the viewer's weekly team rank"));
            yield return Call<SocialMutation82>(done=>social[0].Unblock(Id(),helper,done),null);
            yield return Call<SocialMutation82>(done=>social[1].UpdateProfile(Id(),"Summary fixture 1",false,done),null);
            yield return Call<SocialTeamSummary471>(done=>social[0].GetTeamSummary471(team,done),row=> {
                Check(row.weeklyHelps==1&&!row.members.Single(p=>p.playerId==helper).scoreAvailable&&row.scoreAvailable,"Ranking opt-out preserves real helps and withholds private score");
            });
            yield return Call<SocialWeeklyTeamRanks>(done=>social[0].GetWeeklyTeamRanks("global",0,8,done),row=>Check(row.hasTeam&&row.hasSelfEntry&&row.selfEntry?.score==1,"A member's personal score opt-out preserves the visible team's committed help"));
            yield return Call<SocialMutation82>(done=>social[0].UpdateProfile(Id(),"Summary fixture 0",false,done),null);
            yield return Call<SocialTeamSummary471>(done=>social[0].GetTeamSummary471(team,done),row=>Check(!row.scoreAvailable&&row.score==0&&row.weeklyHelps==1,"Captain opt-out hides team score without erasing help activity"));
            yield return Call<SocialWeeklyTeamRanks>(done=>social[2].GetWeeklyTeamRanks("global",0,8,done),row=>Check(!row.hasTeam&&!row.hasSelfEntry&&row.entries.All(entry=>entry.teamId!=team),"A leader's opt-out hides weekly standings from outsiders"));
            yield return Call<SocialWeeklyTeamRanks>(done=>social[1].GetWeeklyTeamRanks("global",0,8,done),row=>Check(row.hasTeam&&!row.hasSelfEntry&&row.entries.All(entry=>entry.teamId!=team),"Leader opt-out preserves membership but removes the weekly self pin"));
            Passed("Actual blocking and independent score consent preserve activity privacy");

            string kick=Id(); string kickReceipt=null;
            yield return Call<SocialMutation82>(done=>social[0].ManageMember("kick",kick,team,helper,done),row=>kickReceipt=JsonUtility.ToJson(row));
            yield return Call<SocialMutation82>(done=>social[0].ManageMember("kick",kick,team,helper,done),row=>Check(kickReceipt==JsonUtility.ToJson(row),"Exact kick retry keeps one durable removal receipt"));
            yield return Call<SocialTeamSummary471>(done=>social[0].GetTeamSummary471(team,done),row=>Check(row.memberCount==1&&row.weeklyHelps==0&&row.members.Length==1,"Removed member no longer contributes to current roster totals"));
            yield return Call<SocialRemovedTeamMembers471>(done=>social[0].GetRemovedTeamMembers471(team,"",8,done),row=>Check(row.members.Length==1&&row.members[0].playerId==helper&&!row.hasMore,"Owner sees removed member through actual typed endpoint"));
            SocialReply82<SocialRemovedTeamMembers471> denied=null;
            social[2].GetRemovedTeamMembers471(team,"",8,reply=>denied=reply); while(denied==null)yield return null;
            Check(!denied.Succeeded&&!denied.unknown&&denied.error=="SocialHttp403","Outsider cannot read removal records over HTTP");
            SocialReply82<SocialMutation82> rejoin=null;
            social[1].JoinTeam(Id(),team,reply=>rejoin=reply); while(rejoin==null)yield return null;
            Check(!rejoin.Succeeded&&!rejoin.unknown&&social[1].PendingCommand==null,"Removed member cannot rejoin before owner unban; final refusal clears outbox");
            yield return Call<SocialMutation82>(done=>social[0].ManageMember("unban",Id(),team,helper,done),row=>Check(row.action=="unban","Actual owner lifts the existing rejoin restriction"));
            yield return Call<SocialRemovedTeamMembers471>(done=>social[0].GetRemovedTeamMembers471(team,"",8,done),row=>Check(row.members.Length==0,"Unbanned player leaves removal list"));
            yield return Call<SocialMutation82>(done=>social[1].JoinTeam(Id(),team,done),row=>Check(row.state=="Joined","Unbanned member rejoins through actual service"));
            yield return Call<SocialTeamSummary471>(done=>social[0].GetTeamSummary471(team,done),row=>Check(row.memberCount==2&&row.weeklyHelps==1,"Rejoined current member retains this week's single existing donation"));
            Passed("Actual owner kick, durable retry, private removed roster and explicit unban/rejoin");

            yield return Call<SocialMutation82>(done=>social[0].UpdateProfile(Id(),"Summary fixture 0",true,done),null);
            long revision=-1; int coins=0,lives=0;
            yield return Wallet(owners[0],row=> {revision=row.revision;coins=row.coins;lives=row.lives;});
            for(int n=0;n<3;n++) {
                yield return Call<SocialTeamSummary471>(done=>social[0].GetTeamSummary471(team,done),null);
                yield return Call<SocialWeeklyTeamRanks>(done=>social[0].GetWeeklyTeamRanks("global",0,8,done),row=>Check(row.hasSelfEntry&&row.selfEntry?.score==1&&!row.rewardGranted,"Repeated weekly HTTP reads retain the same help result without granting a reward"));
            }
            yield return Wallet(owners[0],row=>Check(row.revision==revision&&row.coins==coins&&row.lives==lives,"Repeated summary and weekly ranking HTTP reads cannot mutate wallet or grant rewards"));
            Passed("Read-only team summary and weekly ranking cannot grant wallet rewards");
        }
        public static void Run() {
            output=Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_TEAM_SUMMARY471_HTTP_OUT")??throw new InvalidOperationException("Explicit summary HTTP output required"));
            string temporary=Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_REVIEW115_HTTP_PRIVATE")??throw new InvalidOperationException("Explicit owned loopback fixture required"));
            string privateRoot=Path.GetFullPath("../.verification-cache/Review115/RankHTTP")+Path.DirectorySeparatorChar;
            if(!temporary.StartsWith(privateRoot,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Owned ignored fixture path required");
            report=new Report{unity=Application.unityVersion}; connection=JsonUtility.FromJson<Connection>(File.ReadAllText(Path.Combine(temporary,"connection.json")));
            var uri=new Uri(connection.origin);
            Check(uri.Scheme=="http"&&uri.Host=="127.0.0.1"&&uri.Port>0&&connection.actualBackend&&!connection.replayEnabled&&!connection.providersEnabled&&!connection.productionEnabled,"Only disposable actual loopback backend accepted");
            Check(Regex.IsMatch(connection.runId??"","\\A[a-f0-9]{32}\\z"),"Fresh owned fixture identifier required");
            vaultRoot=Path.GetFullPath("../.verification-cache/Launch82/TeamsSummary471/"+connection.runId);
            if(!vaultRoot.StartsWith("E:\\",StringComparison.OrdinalIgnoreCase)||Directory.Exists(vaultRoot))throw new InvalidOperationException("Fresh E drive vault required");
            Directory.CreateDirectory(vaultRoot); profiles=Digest(Path.Combine(Application.persistentDataPath,"Profiles")); server=Digest(Path.Combine(Application.persistentDataPath,"ServerReview")); settings=Digest("ProjectSettings");
            hadLanguage=PlayerPrefs.HasKey(GameLocale.PreferenceKey); language=PlayerPrefs.GetInt(GameLocale.PreferenceKey,-1);
            deadline=EditorApplication.timeSinceStartup+180; stack.Push(Flow()); EditorApplication.update+=Tick;
        }
        static void Tick() {
            try {
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Bounded summary HTTP suite timed out");
                if(waiting!=null) {if(!waiting.isDone)return;waiting=null;}
                if(stack.Count==0) {Finish();return;}
                var top=stack.Peek(); if(!top.MoveNext()) {stack.Pop();(top as IDisposable)?.Dispose();}
                else if(top.Current is IEnumerator child)stack.Push(child); else if(top.Current is AsyncOperation operation)waiting=operation;
                while(dispatched.Count>0)stack.Push(dispatched.Dequeue());
            } catch(Exception error) {report.errors.Add(error.GetType().Name+": "+error.Message);Finish();}
        }
        static void Finish() {
            if(finished)return;finished=true;EditorApplication.update-=Tick;
            while(stack.Count>0)(stack.Pop()as IDisposable)?.Dispose(); while(dispatched.Count>0)(dispatched.Dequeue()as IDisposable)?.Dispose();
            foreach(var client in clients) {report.socialRequests+=client.VerificationRequests;report.socialStatuses.AddRange(client.VerificationStatuses);}
            foreach(var transport in transports) {report.signedRequests+=transport.VerificationRequestCount;report.signedStatuses.AddRange(transport.VerificationStatuses);}
            for(int i=cleanup.Count-1;i>=0;i--)try {cleanup[i].Dispose();}catch(Exception) {report.errors.Add("Owned HTTP cleanup failed");}
            try {
                report.ordinaryProfilesPreserved=profiles==Digest(Path.Combine(Application.persistentDataPath,"Profiles")); report.serverReviewPreserved=server==Digest(Path.Combine(Application.persistentDataPath,"ServerReview"));
                report.settingsPreserved=settings==Digest("ProjectSettings"); report.languagePreferencePreserved=hadLanguage==PlayerPrefs.HasKey(GameLocale.PreferenceKey)&&language==PlayerPrefs.GetInt(GameLocale.PreferenceKey,-1);
                Check(report.ordinaryProfilesPreserved&&report.serverReviewPreserved&&report.settingsPreserved&&report.languagePreferencePreserved,"Ordinary profile, account, settings and locale are unchanged");
            }catch(Exception) {report.errors.Add("Preservation audit failed");}
            report.utc=DateTime.UtcNow.ToString("o");report.status=report.errors.Count==0?"PASS_NATIVE_TEAMS_SUMMARY471_HTTP":"FAIL_NATIVE_TEAMS_SUMMARY471_HTTP";
            Directory.CreateDirectory(Path.Combine(output,"Native"));File.WriteAllText(Path.Combine(output,"Native","TeamsSummary471_HTTP.json"),JsonUtility.ToJson(report,true),new UTF8Encoding(false));
            EditorApplication.Exit(report.errors.Count==0?0:1);
        }
    }
}
#endif
