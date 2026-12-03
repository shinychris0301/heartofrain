#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using HeartOfTheRain.App.Leaderboard;
using HeartOfTheRain.App.OnlineIdentity;
using HeartOfTheRain.App.OnlineSocial;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace HeartOfTheRain.Verification {
 public static class FriendsAction115Verification {
  const string Self="11111111111111111111111111111111",Peer="22222222222222222222222222222222";
  [Serializable] sealed class Report {public string status="RUNNING",scope="Actual Unity page, session, protected-journal contract and native Button callbacks with fully scripted transport; no real HTTP or device.";public int checks,posts,requests;public List<string> errors=new List<string>();}
  sealed class Store:IProtectedSessionStore82 {byte[] data;public byte[] Read()=>data==null?null:(byte[])data.Clone();public void CompareExchange(string expected,byte[] next){if((data==null?"":IdentityProtocol82.Sha(data))!=expected)throw new InvalidOperationException("CAS conflict");data=(byte[])next.Clone();}public void Dispose(){data=null;}}
  static Report report;static void Check(bool ok,string message){report.checks++;if(!ok)throw new InvalidOperationException(message);}
  static string Digest(string path)=>!Directory.Exists(path)?"Absent":IdentityProtocol82.Sha(string.Join("\n",Directory.GetFiles(path,"*",SearchOption.AllDirectories).OrderBy(x=>x,StringComparer.Ordinal).Select(x=>x.Substring(path.Length)+":"+IdentityProtocol82.Sha(File.ReadAllBytes(x)))));
  public static void Run(){string profiles=Digest(Path.Combine(Application.persistentDataPath,"Profiles")),server=Digest(Path.Combine(Application.persistentDataPath,"ServerReview")),settings=Digest("ProjectSettings");string output=Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_REVIEW115_OUT")??throw new InvalidOperationException("Output required"));Directory.CreateDirectory(Path.Combine(output,"Native"));report=new Report();try{foreach(string mode in new[]{"unknown","add","accept","weekly"})Case(mode);}catch(Exception error){report.errors.Add(error.ToString());}finally{if(profiles!=Digest(Path.Combine(Application.persistentDataPath,"Profiles"))||server!=Digest(Path.Combine(Application.persistentDataPath,"ServerReview"))||settings!=Digest("ProjectSettings"))report.errors.Add("Ordinary data or settings changed");report.status=report.errors.Count==0?"PASS_NATIVE_FRIEND_ACTION115":"FAIL_NATIVE_FRIEND_ACTION115";File.WriteAllText(Path.Combine(output,"Native","FriendsAction115.json"),JsonUtility.ToJson(report,true),new UTF8Encoding(false));}EditorApplication.Exit(report.errors.Count==0?0:1);}
  static void Case(string mode){int startPosts=report.posts;string state=mode=="accept"?"Incoming":"None",requestId=new string('3',32);GameObject root=null;SocialBackendClient82 client=null;SocialPageSession82 session=null;var store=new Store();
   bool weekly=mode=="weekly",mismatchedRegion=true;int weeklyReads=0,regionReads=0;string weekTeam=new string('7',32);
   long monday=new DateTimeOffset(2026,11,23,0,0,0,TimeSpan.Zero).ToUnixTimeSeconds();try{
   Check(Application.unityVersion=="2022.3.62f3","Pinned Unity");EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var assets=AssetDatabase.LoadAssetAtPath<LeaderboardAssets>("Assets/HeartOfTheRain/App/Leaderboard/LeaderboardAssets.asset");Check(assets,"Leaderboard assets");var access=new SocialAccess82(Self,IdentityProtocol82.NewSecret());
   Action<IEnumerator> dispatch=null;dispatch=exchange=>{if(exchange.GetType().Name.StartsWith("<Exchange>",StringComparison.Ordinal)){
    var flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;string method=(string)exchange.GetType().GetField("method",flags).GetValue(exchange),path=(string)exchange.GetType().GetField("path",flags).GetValue(exchange);string json=null,error=null;bool unknown=false;report.requests++;
    if(method=="POST"){report.posts++;Check(path==(mode=="accept"?"/v1/friends/respond":"/v1/friends/request"),"Only explicit requested action may write");if(mode=="unknown"){error="SocialNetworkUnavailable";unknown=true;}else{state=mode=="accept"?"Friends":"Outgoing";json="{\"playerId\":\""+Peer+"\",\"requestId\":\""+requestId+"\",\"state\":\""+(mode=="accept"?"Accepted":"Pending")+"\"}";}}
    else if(path=="/v1/region"){regionReads++;json="{\"playerId\":\""+Self+"\",\"regionCode\":\""+(weekly?"RU":"")+"\",\"regionSource\":\"player_selected_country\",\"locationVerified\":false}";}
    else if(path=="/v1/players/"+Self)json="{\"playerId\":\""+Self+"\",\"displayName\":\"Self\",\"completedLevels\":1,\"leaderboardOptIn\":true}";
    else if(path.StartsWith("/v1/leaderboards-refresh/global?"))json="{\"scope\":\"global\",\"regionCode\":\"\",\"scoreSource\":\"server_verified_completed_levels\",\"tiesShareRank\":true,\"rewardGranted\":false,\"hasMore\":false,\"nextOffset\":0,\"entries\":[],\"hasSelfEntry\":false,\"selfEntry\":null}";
    else if(weekly&&path.StartsWith("/v1/leaderboards-refresh/regional?"))json="{\"scope\":\"regional\",\"regionCode\":\"RU\",\"scoreSource\":\"server_verified_completed_levels\",\"tiesShareRank\":true,\"rewardGranted\":false,\"hasMore\":false,\"nextOffset\":0,\"entries\":[],\"hasSelfEntry\":false,\"selfEntry\":null}";
    else if(weekly&&path.StartsWith("/v1/team-leaderboards-weekly/",StringComparison.Ordinal)){
     Check(path.StartsWith("/v1/team-leaderboards-weekly/regional?offset=0&",StringComparison.Ordinal),"Weekly link and Retry preserve the selected regional scope");
     weeklyReads++;
     json=$"{{\"scope\":\"regional\",\"regionCode\":\"{(mismatchedRegion?"US":"RU")}\",\"scoreSource\":\"{SocialWeeklyTeamRanks.ScoreSource}\",\"teamRegionSource\":\"current_leader_selected_country\",\"tiesShareRank\":true,\"rewardGranted\":false,\"hasMore\":false,\"nextOffset\":1,\"entries\":[{{\"teamId\":\"{weekTeam}\",\"name\":\"Weekly team\",\"badgeId\":\"drop\",\"score\":1,\"memberCount\":2,\"rank\":1}}],\"hasTeam\":false,\"hasSelfEntry\":false,\"selfEntry\":null,\"serverUtc\":{monday+3600},\"weekStartsAt\":{monday},\"weekEndsAt\":{monday+604800}}}";
    }
    else if(path.StartsWith("/v1/friends/search?"))json="{\"players\":[{\"playerId\":\""+Peer+"\",\"displayName\":\"Rain\",\"completedLevels\":1,\"leaderboardOptIn\":true}],\"relationships\":[{\"playerId\":\""+Peer+"\",\"state\":\""+state+"\""+((state=="Incoming"||state=="Outgoing")?",\"requestId\":\""+requestId+"\"":"")+"}],\"hasMore\":false,\"nextCursor\":\"\"}";
    else if(path.StartsWith("/v1/friends?"))json="{\"friends\":[],\"hasMore\":false,\"nextCursor\":\"\"}";
    else throw new InvalidOperationException("Unexpected scripted read "+path);
    var pending=typeof(SocialBackendClient82).GetField("active",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(client);Check(pending!=null,"Captured request owned");typeof(SocialBackendClient82).GetMethod("Complete",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(client,new object[]{pending,json,error,unknown});pending.GetType().GetMethod("Release",flags).Invoke(pending,null);(exchange as IDisposable)?.Dispose();return;
   }int steps=0;try{while(exchange.MoveNext()){Check(++steps<200,"Bounded scripted UI coroutine");if(exchange.Current is IEnumerator child)dispatch(child);else Check(exchange.Current==null,"No network or asynchronous wait");}}finally{(exchange as IDisposable)?.Dispose();}};
   client=new SocialBackendClient82("https://staging.hotr-native-fixture.net",()=>access,dispatch,store,true,false);session=new SocialPageSession82(client,null,()=>1);root=new GameObject("Ranking or search actions fixture");var page=root.AddComponent<OnlinePlayersPage82>();page.enabled=false;page.ConfigureForVerification(assets,session,dispatch);page.VerificationViewport(360,640);page.Show();page.VerificationPump();
   if(weekly){
    page.Request("scope-regional");page.VerificationPump();
    Check(session.Pane==SocialPane82.RegionalRanks115,"Player selected the regional leaderboard");
    page.ShowWeeklyTeamRanks();page.VerificationPump();
    string rowId="online-team-rank-"+weekTeam;
    Check(weeklyReads==1&&session.Pane==SocialPane82.RegionalWeeklyTeamRanks,"Weekly Teams link opens one regional request");
    Check(!page.VerificationFrame.content.elements.Any(element=>element.id.StartsWith(rowId,StringComparison.Ordinal)),"Mismatched country row is hidden");
    Check(page.VerificationNodes.TryGetValue("online-players-retry",out var retryNode),"Country mismatch exposes Retry");
    var retry=retryNode.GetComponent<Button>();Check(retry&&retry.interactable,"Actual Retry button is interactable");
    int readsBeforeRetry=regionReads;
    mismatchedRegion=false;retry.onClick.Invoke();page.VerificationPump();
    Check(weeklyReads==2&&regionReads==readsBeforeRetry+1,"Retry refetches both the region and weekly table once");
    Check(page.VerificationFrame.content.elements.Any(element=>element.id.StartsWith(rowId,StringComparison.Ordinal))&&
     !page.VerificationFrame.chrome.elements.Any(element=>element.action=="retry"),"Matching weekly row appears and clears the retry status");
    Check(report.posts==startPosts,"Weekly navigation and retry are read-only");
    return;
   }
   page.Request("primary-friends115");page.VerificationPump();Check(report.posts==startPosts,"Opening friends performs no mutation");
   Check(!page.VerificationNodes.ContainsKey("online-player-code-input"),"Default Friends does not crowd its approved summary with search");page.Request("friends-secondary118");Check(page.VerificationFrame.content.elements.Any(e=>e.action=="friends-show-requests118")&&page.VerificationFrame.content.elements.Any(e=>e.action=="friends-show-blocked118"),"Requests and Block remain accessible in secondary state");page.Request("friends-secondary-back118");Check(report.posts==startPosts,"Secondary navigation performs no mutation");
   var open=page.VerificationNodes["online-friends-add118"].GetComponent<Button>();Check(open&&open.interactable,"R3 Add opens a separate Find friends page");open.onClick.Invoke();Check(page.VerificationNodes.ContainsKey("online-player-code-input"),"Search field appears only in Find friends");var input=page.VerificationNodes["online-player-code-input"].GetComponent<InputField>();input.text="Rain";page.Request("find");page.VerificationPump();Check(report.posts==startPosts,"Search performs no mutation");string id="online-search-result115-"+Peer+(mode=="accept"?"-accept":"-add");Check(page.VerificationNodes.ContainsKey(id),"Expected explicit action visible "+mode);var button=page.VerificationNodes[id].GetComponent<Button>();Check(button&&button.interactable,"Actual action button enabled "+mode);button.onClick.Invoke();page.VerificationPump();page.VerificationPump();Check(report.posts==startPosts+1,"One click creates one write "+mode);if(mode=="unknown"){Check(session.PendingCommand!=null,"Unknown reply retains durable command");Check(page.VerificationFrame.chrome.elements.Any(x=>x.action=="check")&&page.VerificationFrame.chrome.elements.Any(x=>x.action=="forget"),"Unknown result offers check and explicit discard");Check(!page.VerificationFrame.content.elements.Any(x=>x.id=="online-search-result115-"+Peer+"-state"),"Unknown result does not falsely claim request sent");page.Request("search-add115:"+Peer);page.VerificationPump();Check(report.posts==startPosts+1,"Repeated action cannot duplicate unknown command");}else{Check(session.PendingCommand==null,"Confirmed action clears command "+mode);Check(page.VerificationFrame.content.elements.Any(x=>x.id=="online-search-result115-"+Peer+"-state"),"Confirmed action refreshes authoritative relationship "+mode);page.Request(mode=="accept"?"search-accept115:"+requestId:"search-add115:"+Peer);page.VerificationPump();Check(report.posts==startPosts+1,"Repeat tap cannot duplicate confirmed action "+mode);}

  }finally{if(root)UnityEngine.Object.DestroyImmediate(root);if(session!=null)session.Dispose();else if(client!=null)client.Dispose();store.Dispose();}}
 }
}
#endif
