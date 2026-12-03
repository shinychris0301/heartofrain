#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using HeartOfTheRain.App.OnlineIdentity;
using HeartOfTheRain.App.OnlineSocial;
using UnityEditor;
using UnityEngine;
namespace HeartOfTheRain.Verification {
 public static class LeaderboardRefresh115ProtocolVerification {
  const string Me="11111111111111111111111111111111",Other="22222222222222222222222222222222";
  [Serializable] sealed class Report {public string status="RUNNING",scope="Actual Unity client strict decoder with intercepted scripted transport; no HTTP, device or provider.";public int checks,cases,requests;public List<string> errors=new List<string>();}
  sealed class Store:IProtectedSessionStore82 {byte[] data;public byte[] Read()=>data;public void CompareExchange(string expected,byte[] next){data=next;}public void Dispose(){data=null;}}
  static Report report;static void Check(bool b,string s){report.checks++;if(!b)throw new InvalidOperationException(s);}
  static void WeeklyTeams(SocialBackendClient82 client,Action<string> wire,string lifetime,string teamRow,string thirdTeam){
   long start=new DateTimeOffset(2026,11,23,0,0,0,TimeSpan.Zero).ToUnixTimeSeconds();
   long end=start+7*86400;
   string window=$"\"serverUtc\":{end-2},\"weekStartsAt\":{start},\"weekEndsAt\":{end}";
   string weekly=lifetime.Replace("server_verified_opted_in_team_completed_levels",SocialWeeklyTeamRanks.ScoreSource).Insert(1,window+",");
   string regional=weekly.Replace("\"global\"","\"regional\"").Replace("\"regionCode\":\"\"","\"regionCode\":\"RU\"");
   void Case(string payload,bool expected,string scope="global"){
    wire(payload);
    SocialReply82<SocialWeeklyTeamRanks> reply=null;
    client.GetWeeklyTeamRanks(scope,0,20,result=>reply=result);
    Check(reply!=null&&reply.Succeeded==expected,"Weekly team decoder acceptance");
    if(expected)Check(reply.value.weekStartsAt==start&&reply.value.weekEndsAt==end&&reply.value.serverUtc==end-2&&
     reply.value.scope==scope&&reply.value.entries!=null,"Exact week and inherited rank fields decode");
    report.cases++;
   }
   Case(weekly,true);
   Case(regional,true,"regional");
   Case(regional.Replace("\"RU\"","\"ru\""),false,"regional");
   Case(weekly.Replace(SocialWeeklyTeamRanks.ScoreSource,"client_reported"),false);
   Case(weekly.Replace($"\"serverUtc\":{end-2}",$"\"serverUtc\":{end}"),false);
   Case(weekly.Replace($"\"serverUtc\":{end-2}",$"\"serverUtc\":{start-1}"),false);
   Case(weekly.Replace($"\"weekEndsAt\":{end}",$"\"weekEndsAt\":{end-1}"),false);
   Case(weekly.Replace($"\"weekStartsAt\":{start}",$"\"weekStartsAt\":{start-86400}")
    .Replace($"\"weekEndsAt\":{end}",$"\"weekEndsAt\":{end-86400}")
    .Replace($"\"serverUtc\":{end-2}",$"\"serverUtc\":{end-86402}"),false);
   Case(weekly.Replace($",\"weekEndsAt\":{end}",""),false);
   Case(weekly.Replace("\"score\":4","\"score\":0"),false);
   Case(weekly.Replace("\"score\":4","\"score\":4.5"),false);
   Case(weekly.Replace("\"score\":4","\"score\":2147483648"),false);
   Case(weekly.Replace("\"rewardGranted\":false","\"rewardGranted\":true"),false);
   Case(weekly.Replace("\"hasTeam\":true","\"hasTeam\":false"),false);
   Case(weekly.Replace("["+teamRow+"]","[]").Replace("\"nextOffset\":1","\"nextOffset\":0")
    .Replace("\"hasSelfEntry\":true","\"hasSelfEntry\":false").Replace("\"selfEntry\":"+teamRow,"\"selfEntry\":null"),true);
   Case(weekly.Replace("\"selfEntry\":"+teamRow,"\"selfEntry\":"+teamRow.Replace("\"score\":4","\"score\":8")),false);
   string two=weekly.Replace("["+teamRow+"]","["+teamRow+","+thirdTeam+"]").Replace("\"nextOffset\":1","\"nextOffset\":2");
   Case(two,true);
   Case(two.Replace("\"score\":3","\"score\":4"),false);
   Case(two.Replace("\"score\":3,\"memberCount\":1,\"rank\":2","\"score\":4,\"memberCount\":1,\"rank\":1"),true);

   double clock=100;
   long owner=1;
   using(var session=new SocialPageSession82(client,currentOwnerGeneration:()=>owner,unscaledClock:()=>clock)){
    Check(session.WeeklyTeamRanksRemainingSeconds("global")==-1,"No deadline before a weekly snapshot");
    wire(weekly);
    Check(session.RefreshWeeklyTeamRanks("global")&&session.Status(SocialPane82.GlobalWeeklyTeamRanks).state==SocialViewState82.Ready,
     "Weekly standings populate their own pane");
    Check(session.Snapshot<SocialWeeklyTeamRanks>(SocialPane82.GlobalWeeklyTeamRanks)?.selfEntry?.name=="Team"&&
     session.Snapshot<SocialTeamRanksRefresh115>(SocialPane82.GlobalTeamRanks115)==null,"Weekly snapshot cannot replace lifetime rankings");
    Check(session.WeeklyTeamRanksRemainingSeconds("global")==2,"Deadline starts from authoritative response time");
    clock+=1.5;
    wire(regional);
    Check(session.RefreshWeeklyTeamRanks("regional")&&session.RankingStatus(SocialPane82.RegionalWeeklyTeamRanks).state==SocialViewState82.Ready&&
     session.Snapshot<SocialWeeklyTeamRanks>(SocialPane82.RegionalWeeklyTeamRanks)?.regionCode=="RU","Regional scope stays separate");
    clock+=.5;
    Check(session.WeeklyTeamRanksRemainingSeconds("global")==0&&session.WeeklyTeamRanksRemainingSeconds("regional")==1.5,
     "Elapsed time expires either week independently");
    owner++;
    Check(session.Snapshot<SocialWeeklyTeamRanks>(SocialPane82.RegionalWeeklyTeamRanks)==null&&
     session.WeeklyTeamRanksRemainingSeconds("global")==-1,"Owner generation clears weekly rows and deadline together");
   }
  }
  public static void Run(){var output=Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_REVIEW115_OUT")??throw new InvalidOperationException("Output required"));Directory.CreateDirectory(output);report=new Report();SocialBackendClient82 client=null;var store=new Store();string json=null;var access=new SocialAccess82(Me,IdentityProtocol82.NewSecret());try{
   Action<IEnumerator> intercept=exchange=>{Check(exchange.GetType().Name.StartsWith("<Exchange>",StringComparison.Ordinal),"Only captured network boundary intercepted");var flags=BindingFlags.NonPublic|BindingFlags.Instance;var pending=typeof(SocialBackendClient82).GetField("active",flags).GetValue(client);Check(pending!=null,"Real client owns pending request");typeof(SocialBackendClient82).GetMethod("Complete",flags).Invoke(client,new object[]{pending,json,null,false});pending.GetType().GetMethod("Release",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).Invoke(pending,null);(exchange as IDisposable)?.Dispose();report.requests++;};
   client=new SocialBackendClient82("https://staging.hotr-native-fixture.net",()=>access,intercept,store,true,false);
   string row="{\\\"playerId\\\":\\\""+Other+"\\\",\\\"displayName\\\":\\\"Peer\\\",\\\"score\\\":4,\\\"rank\\\":1}";row=row.Replace("\\\"","\"");
   string self="{\"playerId\":\""+Me+"\",\"displayName\":\"Self\",\"score\":0,\"rank\":9}";
   string good="{\"scope\":\"global\",\"regionCode\":\"\",\"scoreSource\":\"server_verified_completed_levels\",\"tiesShareRank\":true,\"rewardGranted\":false,\"hasMore\":false,\"nextOffset\":1,\"entries\":["+row+"],\"hasSelfEntry\":true,\"selfEntry\":"+self+"}";
   Action<string,bool> player=(wire,expected)=>{json=wire;SocialReply82<SocialRankRefresh115> reply=null;client.GetRanksRefresh115("global",0,20,x=>reply=x);Check(reply!=null&&reply.Succeeded==expected,"Player decoder acceptance");report.cases++;};
   player(good,true);player(good.Replace("\"hasSelfEntry\":true","\"hasSelfEntry\":false"),false);player(good.Replace("\"hasSelfEntry\":true,", ""),false);player(good.Replace(Me,Other),false);player(good.Replace("server_verified_completed_levels","client_guess"),false);player(good.Replace("\"nextOffset\":1","\"nextOffset\":2"),false);player(good.Replace("["+row+"]","["+row+","+row+"]").Replace("\"nextOffset\":1","\"nextOffset\":2"),false);
   string thirdId=new string('3',32),thirdPlayer="{\"playerId\":\""+thirdId+"\",\"displayName\":\"Third\",\"score\":3,\"rank\":2}";
   string twoPlayers=good.Replace("["+row+"]","["+row+","+thirdPlayer+"]").Replace("\"nextOffset\":1","\"nextOffset\":2");
   player(twoPlayers,true);player(twoPlayers.Replace("\"score\":3,\"rank\":2","\"score\":3,\"rank\":1"),false);player(twoPlayers.Replace("\"score\":3,\"rank\":2","\"score\":5,\"rank\":2"),false);
   player(twoPlayers.Replace("\"score\":3,\"rank\":2","\"score\":4,\"rank\":2"),false); // Equal scores cannot claim different ranks.
   player(twoPlayers.Replace("\"score\":3,\"rank\":2","\"score\":3,\"rank\":9"),false); // No skipped untied places within a page.
   player(twoPlayers.Replace("\"score\":3,\"rank\":2","\"score\":4,\"rank\":1"),true);
   string selfPage=good.Replace(row,self.Replace("\"rank\":9","\"rank\":1"));
   player(selfPage,false); // Page and pinned self row must describe the same snapshot.
   player(selfPage.Replace("\"rank\":9","\"rank\":1"),true);
   player(selfPage.Replace("\"rank\":9","\"rank\":1").Replace("\"hasSelfEntry\":true","\"hasSelfEntry\":false").Replace("\"selfEntry\":"+self.Replace("\"rank\":9","\"rank\":1"),"\"selfEntry\":null"),false);
   string teamrow="{\"teamId\":\""+Other+"\",\"name\":\"Team\",\"badgeId\":\"oak\",\"score\":4,\"memberCount\":2,\"rank\":1}";
   string team="{\"scope\":\"global\",\"regionCode\":\"\",\"scoreSource\":\"server_verified_opted_in_team_completed_levels\",\"teamRegionSource\":\"current_leader_selected_country\",\"tiesShareRank\":true,\"rewardGranted\":false,\"hasMore\":false,\"nextOffset\":1,\"entries\":["+teamrow+"],\"hasTeam\":true,\"hasSelfEntry\":true,\"selfEntry\":"+teamrow+"}";
   Action<string,bool> teams=(wire,expected)=>{json=wire;SocialReply82<SocialTeamRanksRefresh115> reply=null;client.GetTeamRanksRefresh115("global",0,20,x=>reply=x);Check(reply!=null&&reply.Succeeded==expected,"Team decoder acceptance");report.cases++;};
   teams(team,true);teams(team.Replace("\"hasTeam\":true","\"hasTeam\":false"),false);teams(team.Replace("\"badgeId\":\"oak\"","\"badgeId\":\"invented\""),false);teams(team.Replace("\"hasSelfEntry\":true","\"hasSelfEntry\":false"),false);teams(team.Replace("\"hasSelfEntry\":true","\"hasSelfEntry\":false").Replace("\"selfEntry\":"+teamrow,"\"selfEntry\":null"),true);
   string thirdTeam="{\"teamId\":\""+thirdId+"\",\"name\":\"Other team\",\"badgeId\":\"well\",\"score\":3,\"memberCount\":1,\"rank\":2}";
   string twoTeams=team.Replace("["+teamrow+"]","["+teamrow+","+thirdTeam+"]").Replace("\"nextOffset\":1","\"nextOffset\":2");
   teams(twoTeams,true);teams(twoTeams.Replace("\"score\":3,\"memberCount\":1,\"rank\":2","\"score\":3,\"memberCount\":1,\"rank\":1"),false);teams(twoTeams.Replace("\"score\":3,\"memberCount\":1,\"rank\":2","\"score\":5,\"memberCount\":1,\"rank\":2"),false);
   teams(twoTeams.Replace("\"score\":3,\"memberCount\":1,\"rank\":2","\"score\":4,\"memberCount\":1,\"rank\":2"),false);
   teams(twoTeams.Replace("\"score\":3,\"memberCount\":1,\"rank\":2","\"score\":3,\"memberCount\":1,\"rank\":9"),false);
   teams(twoTeams.Replace("\"score\":3,\"memberCount\":1,\"rank\":2","\"score\":4,\"memberCount\":1,\"rank\":1"),true);
   teams(team.Replace("\"selfEntry\":"+teamrow,"\"selfEntry\":"+teamrow.Replace("\"score\":4","\"score\":5")),false);
   string normalized;Check(!SocialBackendClient82.TryPlayerSearch115("A",out normalized),"A one-character query is rejected");Check(SocialBackendClient82.TryPlayerSearch115("Rain",out normalized),"Valid player search accepted");
   string search="{\"players\":[{\"playerId\":\""+Other+"\",\"displayName\":\"Rain\",\"completedLevels\":4,\"leaderboardOptIn\":true}],\"relationships\":[{\"playerId\":\""+Other+"\",\"state\":\"None\"}],\"hasMore\":true,\"nextCursor\":\""+new string('A',43)+"\"}";search=search.Replace("\\\"","\"");
   json=search;SocialReply82<SocialPlayerSearch115> result=null;client.GetPlayerSearch115("Rain","",1,x=>result=x);Check(result!=null&&result.Succeeded&&result.value.players.Length==1&&result.value.hasMore,"Valid search response uses cursor");report.cases++;
   json="{\"players\":[],\"relationships\":[],\"hasMore\":true,\"nextCursor\":\""+new string('A',43)+"\"}";result=null;client.GetPlayerSearch115("Rain","",1,x=>result=x);Check(result!=null&&result.Succeeded&&result.value.players.Length==0&&result.value.hasMore,"Sparse empty search pages can still continue");report.cases++;
   json=search.Replace("\"state\":\"None\"","\"state\":\"Forged\"");result=null;client.GetPlayerSearch115("Rain","",1,x=>result=x);Check(result!=null&&!result.Succeeded,"Unknown relationship is rejected");report.cases++;
   json=search.Replace("\"relationships\":[{\"playerId\":\""+Other+"\",\"state\":\"None\"}]","\"relationships\":[]");result=null;client.GetPlayerSearch115("Rain","",1,x=>result=x);Check(result!=null&&!result.Succeeded,"Missing matching relationship rejected");report.cases++;
   string third=new string('3',32),request=new string('4',32);json="{\"players\":[{\"playerId\":\""+Other+"\",\"displayName\":\"Rain\",\"completedLevels\":1,\"leaderboardOptIn\":true},{\"playerId\":\""+third+"\",\"displayName\":\"Cloud\",\"completedLevels\":1,\"leaderboardOptIn\":true}],\"relationships\":[{\"playerId\":\""+Other+"\",\"state\":\"Incoming\",\"requestId\":\""+request+"\"},{\"playerId\":\""+third+"\",\"state\":\"Incoming\",\"requestId\":\""+request+"\"}],\"hasMore\":false,\"nextCursor\":\"\"}";result=null;client.GetPlayerSearch115("Rain","",2,x=>result=x);Check(result!=null&&!result.Succeeded,"Duplicate request IDs across distinct results rejected");report.cases++;
   json=search.Replace("\"nextCursor\":\""+new string('A',43)+"\"","\"nextCursor\":\"bad!\"");result=null;client.GetPlayerSearch115("Rain","",1,x=>result=x);Check(result!=null&&!result.Succeeded,"Malformed opaque cursor rejected");report.cases++;
   WeeklyTeams(client,payload=>json=payload,team,teamrow,thirdTeam);
  }catch(Exception e){report.errors.Add(e.ToString());}finally{if(client!=null)client.Dispose();store.Dispose();report.status=report.errors.Count==0?"PASS_NATIVE_RANK115_PROTOCOL":"FAIL_NATIVE_RANK115_PROTOCOL";File.WriteAllText(Path.Combine(output,"Protocol115.json"),JsonUtility.ToJson(report,true),new UTF8Encoding(false));}EditorApplication.Exit(report.errors.Count==0?0:1);}
 }
}
#endif
