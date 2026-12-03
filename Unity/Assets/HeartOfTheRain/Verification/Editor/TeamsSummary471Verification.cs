#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.OnlineIdentity;
using HeartOfTheRain.App.OnlineSocial;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.App.Teams;
using HeartOfTheRain.App.TeamsAccess;
using HeartOfTheRain.App.TeamsSocial;
using HeartOfTheRain.App.TeamsMail;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification {
 public static class TeamsSummary471Verification {
  const string Me="11111111111111111111111111111111",Peer="22222222222222222222222222222222",Team="33333333333333333333333333333333",Version="44444444444444444444444444444444";
  const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  [Serializable] sealed class Report {public string status,unity,scope="Actual Unity2022 strict client/session and UGUI with explicit synthetic service/DTO fixtures. No HTTP, device, hosted deployment or player rewards.";public int checks,cases,requests;public List<string> errors=new List<string>(),captures=new List<string>();}
  sealed class Store:IProtectedSessionStore82 {byte[] data;public byte[] Read()=>data;public void CompareExchange(string expected,byte[] next){data=next;}public void Dispose(){data=null;}}
  sealed class Fixture:IDisposable {
   public SocialBackendClient82 client;public SocialPageSession82 session;readonly Store store=new Store();public string json,error,path,lastBody;public bool unknown;public int posts;public long epoch=1;
   public Fixture(){var access=new SocialAccess82(Me,IdentityProtocol82.NewSecret());client=new SocialBackendClient82("https://staging.hotr-native-fixture.net",()=>access,Dispatch,store,true,false);session=new SocialPageSession82(client,null,()=>epoch);}
   public void Dispatch(IEnumerator exchange){
    Check(exchange.GetType().Name.StartsWith("<Exchange>",StringComparison.Ordinal),"Only actual HTTP boundary intercepted");
    Func<string,object> field=name=>exchange.GetType().GetField(name,Private|BindingFlags.Public).GetValue(exchange);
    path=(string)field("path");lastBody=(string)field("body");if((string)field("method")!="GET")posts++;
    var pending=typeof(SocialBackendClient82).GetField("active",Private).GetValue(client);Check(pending!=null,"Actual client owns request");
    typeof(SocialBackendClient82).GetMethod("Complete",Private).Invoke(client,new object[]{pending,json,error,unknown});
    pending.GetType().GetMethod("Release").Invoke(pending,null);(exchange as IDisposable)?.Dispose();report.requests++;
   }
   public void Dispose(){session.Dispose();client.Dispose();store.Dispose();}
  }
  static Report report;static string output;static void Check(bool value,string reason){report.checks++;if(!value)throw new InvalidOperationException(reason);}
  static string Digest(string root)=>!Directory.Exists(root)?"Absent":IdentityProtocol82.Sha(string.Join("\n",Directory.GetFiles(root,"*",SearchOption.AllDirectories).OrderBy(p=>p,StringComparer.Ordinal).Select(p=>p.Substring(root.Length)+":"+IdentityProtocol82.Sha(File.ReadAllBytes(p)))));
  static SocialTeam82 TeamData()=>new SocialTeam82{teamId=Team,name="Rain Garden",description="Synthetic team for service and display checks.",ownerId=Peer,badgeId="drop",memberCount=2,capacity=50,isMember=true,membershipVersion=Version,leaveClosesTeam=false,leaveRestrictionReason="",members=new[]{new SocialTeamMember82{playerId=Peer,displayName="River",isOwner=true},new SocialTeamMember82{playerId=Me,displayName="Rain",isOwner=false}}};
  static SocialTeamSummary471 Summary()=>new SocialTeamSummary471{teamId=Team,name="Rain Garden",description="Synthetic team for service and display checks.",ownerId=Peer,badgeId="drop",memberCount=2,capacity=50,isMember=true,membershipVersion=Version,leaveClosesTeam=false,leaveRestrictionReason="",score=16,scoreAvailable=true,scoreSource="server_verified_opted_in_team_completed_levels",accessType="Open",requiredLevel=0,serverUtc=1795435200,weekStartsAt=1795392000,weekEndsAt=1795996800,weeklyHelps=7,members=new[]{new SocialTeamMemberSummary471{playerId=Peer,displayName="River",isOwner=true,score=9,scoreAvailable=true,weeklyHelps=5},new SocialTeamMemberSummary471{playerId=Me,displayName="Rain",isOwner=false,score=7,scoreAvailable=true,weeklyHelps=2}}};
  static void Protocol(){using(var f=new Fixture()){
   string good=JsonUtility.ToJson(Summary());
   Action<string,bool> parse=(wire,accepted)=>{f.json=wire;f.error=null;SocialReply82<SocialTeamSummary471> reply=null;f.client.GetTeamSummary471(Team,r=>reply=r);Check(reply!=null&&reply.Succeeded==accepted,"Summary parser expected "+accepted);Check(f.path=="/v1/teams/"+Team+"/summary","Summary route is bounded to selected team");report.cases++;};
   parse(good,true);parse(good.Replace(Team,new string('5',32)),false);parse(good.Replace("server_verified_opted_in_team_completed_levels","client_guess"),false);
   parse(good.Replace("\"weeklyHelps\":7","\"weeklyHelps\":-1"),false);parse(good.Replace("\"score\":16","\"score\":5001"),false);
   parse(good.Replace("\"weekEndsAt\":1795996800","\"weekEndsAt\":1795996801"),false);parse(good.Replace("\"serverUtc\":1795435200","\"serverUtc\":1795996800"),false);
   parse(good.Replace("\"isMember\":true","\"isMember\":false"),false);parse(good.Replace("\"accessType\":\"Open\"","\"accessType\":\"Closed\""),false);
   parse(good.Replace("\"scoreAvailable\":true","\"scoreAvailable\":false"),false);parse(good.Replace("\"playerId\":\""+Me+"\"","\"playerId\":\""+Peer+"\""),false);
   parse(good.Replace("\"weeklyHelps\":7","\"weeklyHelps\":8"),false);parse(good.Replace("\"score\":16","\"score\":17"),false);
   var privateScores=Summary();privateScores.score=0;privateScores.scoreAvailable=false;foreach(var member in privateScores.members){member.score=0;member.scoreAvailable=false;}parse(JsonUtility.ToJson(privateScores),true);
   f.json=JsonUtility.ToJson(TeamData());Check(f.session.SelectTeam(Team),"Select actual member team");f.json=good;Check(f.session.RefreshTeamSummary471()&&f.session.Snapshot<SocialTeamSummary471>(SocialPane82.TeamSummary471)?.weeklyHelps==7,"Summary passes real session cache");
   var pageRoot=new GameObject("Teams471 stale membership fixture");var page=pageRoot.AddComponent<OnlineTeamsPage82>();page.enabled=false;typeof(OnlineTeamsPage82).GetField("session",Private).SetValue(page,f.session);typeof(OnlineTeamsPage82).GetField("ownsSession",Private).SetValue(page,false);
   try{var current=TeamData();var projection=typeof(OnlineTeamsPage82).GetMethod("TeamSummary471",Private);Check(projection.Invoke(page,new object[]{current})!=null,"Matching membership may show summary");current.membershipVersion=new string('8',32);Check(projection.Invoke(page,new object[]{current})==null,"Stale membership cannot show private contribution counters");current=TeamData();current.ownerId=Me;Check(projection.Invoke(page,new object[]{current})==null,"Changed leadership cannot show old score projection");}finally{UnityEngine.Object.DestroyImmediate(pageRoot);}
   var copy=f.session.Snapshot<SocialTeamSummary471>(SocialPane82.TeamSummary471);copy.weeklyHelps=999;Check(f.session.Snapshot<SocialTeamSummary471>(SocialPane82.TeamSummary471).weeklyHelps==7,"Layout cannot mutate service cache through Snapshot");
   f.error="SocialHttp404";f.json=null;Check(f.session.RefreshTeamSummary471()&&f.session.Snapshot<SocialTeamSummary471>(SocialPane82.TeamSummary471)==null,"Unsupported backend summary clears counters");Check(f.session.Snapshot<SocialTeam82>(SocialPane82.TeamInfo)?.isMember==true,"Optional endpoint404 preserves authoritative old-backend roster");
   f.error=null;f.json=good;f.session.RefreshTeamSummary471();var other=TeamData();other.teamId=new string('5',32);f.json=JsonUtility.ToJson(other);f.session.SelectTeam(other.teamId);Check(f.session.Snapshot<SocialTeamSummary471>(SocialPane82.TeamSummary471)==null,"Selecting another team clears private summary");
   f.json=good;f.session.SelectTeam(Team);f.session.RefreshTeamSummary471();f.epoch++;Check(f.session.Snapshot<SocialTeamSummary471>(SocialPane82.TeamSummary471)==null,"Owner change clears private summary");Check(f.posts==0&&f.client.VerificationRequests==0,"Summary never sends writes or real network requests");
  }}
  static SocialTeam82 OwnedTeam(){var team=TeamData();team.ownerId=Me;foreach(var member in team.members)member.isOwner=member.playerId==Me;return team;}
  static string PublicSummaryWire()=>"{\"teamId\":\""+Team+"\",\"name\":\"Rain Garden\",\"description\":\"Public fixture\",\"ownerId\":\""+Peer+"\",\"badgeId\":\"drop\",\"memberCount\":2,\"capacity\":50,\"isMember\":false,\"score\":16,\"scoreAvailable\":true,\"scoreSource\":\"server_verified_opted_in_team_completed_levels\",\"accessType\":\"Open\",\"requiredLevel\":0,\"weeklyHelps\":7,\"serverUtc\":1795435200,\"weekStartsAt\":1795392000,\"weekEndsAt\":1795996800}";
  static void MembershipRefresh(){using(var f=new Fixture()){
   f.json=JsonUtility.ToJson(TeamData());f.session.SelectTeam(Team);var cache=(IDictionary<SocialPane82,object>)typeof(SocialPageSession82).GetField("views",Private).GetValue(f.session);
   Action seed=()=>{cache[SocialPane82.TeamChat]=new SocialMessages82{messages=new SocialMessage82[0]};cache[SocialPane82.TeamLives110]=new SocialLifeRequests110();cache[SocialPane82.TeamMail111]=new SocialMailList111();cache[SocialPane82.InviteFriends112]=new SocialInviteFriends112();cache[SocialPane82.RemovedTeamMembers471]=new SocialRemovedTeamMembers471();cache[SocialPane82.OwnedLives110]=new SocialOwnedLives110{requests=new SocialLifeRequest110[0]};};
   seed();var updated=Summary();updated.membershipVersion=new string('8',32);f.json=JsonUtility.ToJson(updated);f.session.RefreshTeamSummary471();Check(f.session.Snapshot<SocialTeam82>(SocialPane82.TeamInfo)==null&&f.session.Snapshot<SocialMessages82>(SocialPane82.TeamChat)==null,"New membership summary discards obsolete private roster/chat before presentation");Check(f.session.Snapshot<SocialOwnedLives110>(SocialPane82.OwnedLives110)!=null,"Membership change preserves banked owner entitlement");
   var root=new GameObject("Teams471 bounded canonical refresh fixture");var page=root.AddComponent<OnlineTeamsPage82>();page.enabled=false;typeof(OnlineTeamsPage82).GetField("session",Private).SetValue(page,f.session);typeof(OnlineTeamsPage82).GetField("ownsSession",Private).SetValue(page,false);typeof(OnlineTeamsPage82).GetField("tab",Private).SetValue(page,1);
   try{var canonical=TeamData();canonical.membershipVersion=updated.membershipVersion;f.json=JsonUtility.ToJson(canonical);int before=report.requests;var pump=typeof(OnlineTeamsPage82).GetMethod("PumpTeamSummary471",Private);pump.Invoke(page,null);pump.Invoke(page,null);Check(report.requests==before+1&&f.session.Snapshot<SocialTeam82>(SocialPane82.TeamInfo).membershipVersion==updated.membershipVersion,"New mismatch triggers one bounded canonical roster read");
    seed();f.json=PublicSummaryWire();f.session.RefreshTeamSummary471();Check(f.session.Snapshot<SocialTeam82>(SocialPane82.TeamInfo)==null&&f.session.Snapshot<SocialMessages82>(SocialPane82.TeamChat)==null&&f.session.Snapshot<SocialLifeRequests110>(SocialPane82.TeamLives110)==null&&f.session.Snapshot<SocialMailList111>(SocialPane82.TeamMail111)==null&&f.session.Snapshot<SocialInviteFriends112>(SocialPane82.InviteFriends112)==null&&f.session.Snapshot<SocialRemovedTeamMembers471>(SocialPane82.RemovedTeamMembers471)==null,"Confirmed nonmembership clears every former team-private pane");
    canonical.isMember=false;canonical.members=null;canonical.membershipVersion="";f.json=JsonUtility.ToJson(canonical);before=report.requests;pump.Invoke(page,null);pump.Invoke(page,null);Check(report.requests==before+1&&f.session.Snapshot<SocialTeam82>(SocialPane82.TeamInfo)?.isMember==false,"A different membership at the same server second still reconciles once");
   }finally{UnityEngine.Object.DestroyImmediate(root);}
  }}
  static void Management(TeamsAssets assets){using(var f=new Fixture()){
   var owner=OwnedTeam();f.json=JsonUtility.ToJson(owner);f.session.SelectTeam(Team);
   string removed="{\"teamId\":\""+Team+"\",\"members\":[{\"playerId\":\""+Peer+"\",\"displayName\":\"River\"}],\"nextCursor\":\""+Peer+"\",\"hasMore\":false}";
   f.json=removed;SocialReply82<SocialRemovedTeamMembers471> reply=null;f.client.GetRemovedTeamMembers471(Team,"",8,r=>reply=r);Check(reply?.Succeeded==true,"Owner removed list strictly decoded");
   f.json=removed.Replace("\"nextCursor\":\""+Peer+"\"","\"nextCursor\":\"\"");reply=null;f.client.GetRemovedTeamMembers471(Team,"",8,r=>reply=r);Check(reply!=null&&!reply.Succeeded,"Removed list rejects fabricated cursor");f.json=removed.Replace(Peer,Me);reply=null;f.client.GetRemovedTeamMembers471(Team,"",8,r=>reply=r);Check(reply!=null&&!reply.Succeeded,"Owner cannot appear as removed self");
   Check(!f.session.ManageTeamMember471("kick",Guid.NewGuid().ToString("N"),Me)&&!f.session.ManageTeamMember471("kick",Guid.NewGuid().ToString("N"),new string('9',32)),"Member management rejects self and absent member before dispatch");
   var root=new GameObject("Teams471 owner confirmation fixture");var page=root.AddComponent<OnlineTeamsPage82>();page.enabled=false;page.ConfigureViewForVerification(assets,new OnlineTeamsView82{connected=true,tab=1,selfId=Me,team=owner,detailsOpen=true});page.VerificationViewport(360,640);page.Show();page.ConfigureForVerification(assets,f.session,f.Dispatch);
   Func<string,bool> request=action=>(bool)typeof(OnlineTeamsPage82).GetMethod("RequestManagement471",Private).Invoke(page,new object[]{action});
   try{
    int posts=f.posts;Check(request("kick471:"+Peer)&&f.posts==posts,"Remove requires confirmation before any write");request("cancel");Check(f.posts==posts,"Cancel removal leaves membership unchanged");
    request("kick471:"+Peer);owner.membershipVersion=new string('8',32);f.json=JsonUtility.ToJson(owner);f.session.RefreshTeam();request("confirm");Check(f.posts==posts,"Changed membership invalidates removal confirmation");
    owner=OwnedTeam();f.json=JsonUtility.ToJson(owner);f.session.RefreshTeam();typeof(OnlineTeamsPage82).GetField("needsRefresh",Private).SetValue(page,false);request("kick471:"+Peer);
    f.json=null;f.error="SyntheticLostReply471";f.unknown=true;request("confirm");var pending=f.session.PendingCommand;Check(f.posts==posts+1&&pending?.operation=="team.kick","Uncertain remove retains exact durable command");string body=pending.body,command=pending.commandId;
    request("kick471:"+Peer);Check(f.posts==posts+1,"Pending remove cannot submit a second management write");
    f.error=null;f.unknown=false;f.json="{\"teamId\":\""+Team+"\",\"playerId\":\""+Peer+"\",\"action\":\"kick\"}";Check(f.session.ResumePending()&&f.session.PendingCommand==null,"Exact pending removal reconciles through existing journal");Check(f.lastBody==body&&body.Contains(command)&&f.posts==posts+2,"Retry sends the identical retained body and command identity");
    f.json=JsonUtility.ToJson(owner);f.session.RefreshTeam();f.json=removed;Check(f.session.RefreshRemovedTeamMembers471()&&f.session.Snapshot<SocialRemovedTeamMembers471>(SocialPane82.RemovedTeamMembers471).members.Length==1,"Owner sees removed member from service");
    f.json="{\"teamId\":\""+Team+"\",\"playerId\":\""+Peer+"\",\"action\":\"unban\"}";Check(f.session.ManageTeamMember471("unban",Guid.NewGuid().ToString("N"),Peer),"Owner explicitly allows rejoining through durable service");
    f.json=JsonUtility.ToJson(TeamData());f.session.RefreshTeam();posts=f.posts;Check(!f.session.RefreshRemovedTeamMembers471()&&!f.session.ManageTeamMember471("kick",Guid.NewGuid().ToString("N"),Peer)&&f.posts==posts,"Nonowner cannot read removed list or manage members");
   }finally{typeof(OnlineTeamsPage82).GetField("ownsSession",Private).SetValue(page,false);UnityEngine.Object.DestroyImmediate(root);}
  }}
  static void Capture(OnlineTeamsPage82 page,Vector2Int size,string name){
   var canvas=page.VerificationCanvas;canvas.renderMode=RenderMode.WorldSpace;canvas.GetComponent<CanvasScaler>().enabled=false;float scale=canvas.scaleFactor;var rect=(RectTransform)canvas.transform;rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;rect.localPosition=Vector3.zero;rect.localScale=Vector3.one;rect.sizeDelta=new Vector2(size.x/scale,size.y/scale);
   var cameraRoot=new GameObject("Teams471 native offscreen camera");var camera=cameraRoot.AddComponent<Camera>();camera.enabled=false;camera.orthographic=true;camera.orthographicSize=size.y/(2*scale);camera.aspect=size.x/(float)size.y;camera.transform.position=canvas.transform.position-new Vector3(0,0,10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.magenta;camera.nearClipPlane=.1f;camera.farClipPlane=100;
   var target=new RenderTexture(size.x,size.y,24);target.Create();var old=RenderTexture.active;var oldCamera=canvas.worldCamera;Texture2D pixels=null;
   try{canvas.worldCamera=camera;camera.targetTexture=target;Canvas.ForceUpdateCanvases();var background=page.VerificationNodes["online-teams-background"].GetComponent<RawImage>();PageBackdrop90.Fill(background,canvas);PageBackdrop90.MatchRankings(background);Canvas.ForceUpdateCanvases();camera.Render();camera.Render();RenderTexture.active=target;pixels=new Texture2D(size.x,size.y,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,size.x,size.y),0,0);pixels.Apply();var data=pixels.GetPixels32();Check(data.Any(p=>p.g>40&&p.r<230),"Actual GPU render contains approved colored UI");Check(data.All(p=>!(p.r>245&&p.g<10&&p.b>245)),"Capture viewport resize leaves no unpainted magenta pixels");File.WriteAllBytes(Path.Combine(output,name),pixels.EncodeToPNG());report.captures.Add(name);}
   finally{canvas.worldCamera=oldCamera;camera.targetTexture=null;RenderTexture.active=old;if(pixels)UnityEngine.Object.DestroyImmediate(pixels);target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(cameraRoot);}
  }
  static IEnumerable<HomeElement> All(OnlineTeamsFrame82 frame)=>frame.chrome.elements.Concat(frame.content.elements).Concat(frame.overlay.elements);
  static void WeeklyStandingsLayout(){
   var team=TeamData();
   var summary=Summary();
   summary.members[0].weeklyHelps=2;
   summary.members[1].weeklyHelps=5;
   var view=new OnlineTeamsView82{selfId=Me,connected=true,tab=1,team=team,detailsOpen=true,summary471=summary};
   var elements=TeamsAccessLayout109.Build(360,640,view).content.elements;
   string leader="online-member-"+Peer,member="online-member-"+Me;
   Check(elements.Single(e=>e.id==member+"-base").y<elements.Single(e=>e.id==leader+"-base").y,
       "Weekly roster sorts descending even when a member leads the contributions");
   Check(elements.Single(e=>e.id==leader+"-role").text.StartsWith(TeamsAccessText109.T("leader"),StringComparison.Ordinal),
       "Help order preserves the leadership label");
   var link=elements.Single(e=>e.id=="online-weekly-standings");
   Check(link.action=="weekly-standings"&&link.height>=48&&link.y+link.height<=elements.Single(e=>e.id=="online-stat-service-note").y,
       "Weekly standings action fits below the summary without overlapping its note");
   summary.members=summary.members.Where(item=>item.playerId==Me).ToArray();
   elements=TeamsAccessLayout109.Build(360,640,view).content.elements;
   Check(!elements.Any(e=>e.id==leader+"-base")&&elements.Any(e=>e.id==member+"-base"),
       "Sorted help roster remains limited to visible members");
   summary.membershipVersion=new string('8',32);
   elements=TeamsAccessLayout109.Build(360,640,view).content.elements;
   Check(elements.Single(e=>e.id=="online-stat-value-1").text=="—"&&elements.Single(e=>e.id==member+"-role").text==TeamsAccessText109.T("member"),
       "A mismatched summary does not show weekly contribution data");
   team.isMember=false;
   view.details=team;
   elements=TeamsAccessLayout109.Build(360,640,view).content.elements;
   Check(elements.Any(e=>e.action=="weekly-standings")&&!elements.Any(e=>e.id==member+"-base"||e.id==leader+"-base"),
       "Public team details can open standings without exposing private members");
  }
  static void Layouts(){var assets=AssetDatabase.LoadAssetAtPath<TeamsAssets>("Assets/HeartOfTheRain/App/Teams/TeamsAssets.asset");Check(assets,"Approved Teams assets exist");MembershipRefresh();Management(assets);var root=new GameObject("Teams471 synthetic DTO UGUI fixture");
   try{var page=root.AddComponent<OnlineTeamsPage82>();page.enabled=false;
    foreach(int locale in new[]{0,1,2,3,4})foreach(var size in new[]{new Vector2Int(360,640),new Vector2Int(390,844)})foreach(bool local in new[]{false,true}){
     GameLocale.Select(locale);var v=new OnlineTeamsView82{selfId=Me,connected=true,tab=1,team=TeamData(),detailsOpen=true,summary471=Summary(),deviceProgress471=local};page.ConfigureViewForVerification(assets,v);page.VerificationViewport(size.x,size.y);page.Show();
     var all=All(page.VerificationFrame).ToArray();Check(all.Single(e=>e.id=="online-stat-value-0").text==(local?"—":"16"),"Team score respects device progress boundary");Check(all.Single(e=>e.id=="online-stat-value-1").text=="7","Weekly help comes from service");Check(all.Single(e=>e.id=="online-member-"+Peer+"-role").text.Contains("5"),"Member contribution is factual");Check(all.Single(e=>e.id=="online-stat-service-note").text.Contains("UTC"),"Week note explicitly states UTC");
     foreach(string id in new[]{"online-stat-value-0","online-stat-value-1","online-member-"+Peer+"-role","online-member-"+Me+"-role","online-weekly-standings-label"}){var text=page.VerificationNodes[id].GetComponent<Text>();Check(text&&text.preferredWidth<=text.rectTransform.rect.width+1,"Localized summary text fits "+id);}
     if((locale==0||locale==4)&&!local){Capture(page,size,"TeamInfo_"+(locale==0?"en":"ru")+"_"+size.x+"_Top.png");var scroll=(ScrollRect)typeof(OnlineTeamsPage82).GetField("scroll",Private).GetValue(page);scroll.verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();Capture(page,size,"TeamInfo_"+(locale==0?"en":"ru")+"_"+size.x+"_Roster.png");}
     v.summary471=null;page.ConfigureViewForVerification(assets,v);Check(All(page.VerificationFrame).Single(e=>e.id=="online-stat-value-1").text=="—","Unavailable summary never invents zero helps");
     Check(!All(page.VerificationFrame).Any(e=>(e.action??"").StartsWith("kick471:",StringComparison.Ordinal)||e.action=="removed-open471"),"Ordinary member never sees owner management");
     v.team=OwnedTeam();v.removedOpen471=v.removedReady471=true;v.removed471=new SocialRemovedTeamMembers471{teamId=Team,members=new[]{new SocialRemovedTeamMember471{playerId=new string('9',32),displayName="Former member"}},nextCursor=new string('9',32)};page.ConfigureViewForVerification(assets,v);
     Check(All(page.VerificationFrame).Any(e=>e.action=="kick471:"+Peer)&&All(page.VerificationFrame).Any(e=>e.action=="unban471:"+new string('9',32)),"Owner can remove members and allow a removed player to return");
     if((locale==0||locale==4)&&size.x==390&&!local){var scroll=(ScrollRect)typeof(OnlineTeamsPage82).GetField("scroll",Private).GetValue(page);scroll.verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();Capture(page,size,"OwnerManagement_"+(locale==0?"en":"ru")+"_390.png");}
     v.modal="kick471";v.confirmationName="River";page.ConfigureViewForVerification(assets,v);Check(All(page.VerificationFrame).Any(e=>e.id=="management-policy471")&&All(page.VerificationFrame).Any(e=>e.id=="management-confirm471"),"Removal confirmation states rejoin policy");
     foreach(string id in new[]{"management-cancel471-label","management-confirm471-label"}){var text=page.VerificationNodes[id].GetComponent<Text>();Check(text&&text.preferredWidth<=text.rectTransform.rect.width+1,"Localized management confirmation fits "+id);}
     if((locale==0||locale==4)&&size.x==390&&!local)Capture(page,size,"RemoveConfirmation_"+(locale==0?"en":"ru")+"_390.png");page.Hide(false);report.cases++;
    }
    GameLocale.Select(0);WeeklyStandingsLayout();var life=new SocialLifeRequest110{requestId=new string('6',32),teamId=Team,playerId=Me,messageId=new string('7',32),displayName="Rain",state="Claimable",required=5,received=5,remaining=5,canCollect=true,createdAt=1795435200};
    foreach(bool local in new[]{false,true}){var v=new OnlineTeamsView82{selfId=Me,connected=true,tab=0,team=TeamData(),giftsOpen110=true,serviceReady110=true,deviceProgress471=local,font110=assets.leaderboard.journey.home.regularFont,ownedLives110=new SocialOwnedLives110{requests=new[]{life}}};var frame=TeamsSocialLayout110.Build(360,640,v);Check(All(frame).Any(e=>e.action=="claim-life:"+life.requestId)==!local,"Local wallet cannot expose a server-only claim");if(local)Check(All(frame).Any(e=>(e.text??"").Contains("this device")),"Local claim explains wallet boundary");
     v.giftsOpen110=false;v.life110=new SocialLifeRequests110{requests=new SocialLifeRequest110[0]};v.chat=new SocialMessages82{messages=new SocialMessage82[0]};frame=TeamsSocialLayout110.Build(360,640,v);Check(All(frame).Any(e=>e.action=="request-lives")==!local,"Only a usable server wallet can request new team lives");if(local)Check(frame.chrome.elements.Any(e=>e.id=="online-device-life-note471"),"Request control explains unavailable team lives before any request");
     var other=new SocialLifeRequest110{requestId=new string('8',32),messageId=new string('9',32),playerId=Peer,displayName="River",state="Open",required=5,canHelp=true};v.life110.requests=new[]{other};v.chat.messages=new[]{new SocialMessage82{messageId=other.messageId,authorId=Peer,text="",displayName="River"}};frame=TeamsSocialLayout110.Build(360,640,v);Check(All(frame).Any(e=>e.action=="help-life:"+other.requestId),"Device progress can still help an eligible teammate");
    }
    var home=root.AddComponent<HomePage>();home.enabled=false;var profile=root.AddComponent<PlayerProfileHost>();profile.enabled=false;typeof(PlayerProfileHost).GetField("<LocalEconomyMode>k__BackingField",Private).SetValue(profile,true);typeof(OnlineTeamsPage82).GetField("home",Private).SetValue(page,home);
    Check((bool)typeof(OnlineTeamsPage82).GetMethod("RequestChat110",Private).Invoke(page,new object[]{"claim-life:"+life.requestId}),"Direct invocation of old Collect action is guarded");Check((string)typeof(OnlineTeamsPage82).GetField("lifeError110",Private).GetValue(page)==TeamsSocialText110.T("device_claim_unavailable471"),"Guard reports truthful localized reason before any command is created");
    Check((bool)typeof(OnlineTeamsPage82).GetMethod("RequestChat110",Private).Invoke(page,new object[]{"request-lives"})&&(string)typeof(OnlineTeamsPage82).GetField("lifeError110",Private).GetValue(page)==TeamsSocialText110.T("device_request_unavailable471"),"Old Request lives action cannot create an unusable local-mode entitlement");
    foreach(string action in new[]{"mail-claim","mail-owned-claim:"+life.messageId}){Check((bool)typeof(OnlineTeamsPage82).GetMethod("RequestMail111",Private).Invoke(page,new object[]{action}),"Old mail claim action is guarded");Check((string)typeof(OnlineTeamsPage82).GetField("mailError111",Private).GetValue(page)==TeamsMailText111.T("device_claim_unavailable471"),"Mail claim guard explains device wallet boundary");}
    typeof(OnlineTeamsPage82).GetField("home",Private).SetValue(page,null);
    foreach(int language in Enumerable.Range(0,5))foreach(bool local in new[]{false,true}){GameLocale.Select(language);var mail=new SocialMailMessage111{messageId=life.messageId,teamId=Team,title="Synthetic reward",body="Synthetic mail fixture",rewardCoins=100,claimState="Available",claimBlockedReason="None",canClaim=true};var v=new OnlineTeamsView82{selfId=Me,team=TeamData(),connected=true,deviceProgress471=local,font110=assets.leaderboard.journey.home.regularFont,mailReady111=true,mailDetail111=mail,ownedMailReady111=true,ownedMail111=new SocialOwnedMail111{rewards=new[]{new SocialMailReward111{messageId=mail.messageId,rewardCoins=100,canClaim=true,claimState="Available"}}}};var frame=TeamsMailLayout111.BuildOwned(360,640,v);Check(All(frame).Any(e=>e.action=="mail-owned-claim:"+mail.messageId)==!local,"Saved reward claim follows visible wallet");if(local)Check(All(frame).Any(e=>e.id=="mail-owned-device-note471"),"Saved rewards show localized device explanation");frame=new OnlineTeamsFrame82{width=360,height=640};TeamsMailLayout111.Detail(frame,v);Check(All(frame).Any(e=>e.action=="mail-claim")==!local,"Mail detail claim follows visible wallet");if(local)Check(All(frame).Any(e=>e.id=="mail-detail-state"&&e.text.Contains(" ")),"Mail detail explains unavailable collection in localized text");}
   }finally{UnityEngine.Object.DestroyImmediate(root);}
  }
  public static void Run(){output=Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_REVIEW471_OUT")??throw new InvalidOperationException("Output required"));Directory.CreateDirectory(output);report=new Report{status="RUNNING",unity=Application.unityVersion};int locale=GameLocale.Current;bool had=PlayerPrefs.HasKey(GameLocale.PreferenceKey);int saved=PlayerPrefs.GetInt(GameLocale.PreferenceKey,int.MinValue);string profiles=Digest(Path.Combine(Application.persistentDataPath,"Profiles")),server=Digest(Path.Combine(Application.persistentDataPath,"ServerReview")),settings=Digest("ProjectSettings");try{Check(Application.unityVersion=="2022.3.62f3","Pinned editor");EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);Protocol();Layouts();}catch(Exception e){report.errors.Add(e.ToString());}finally{GameLocale.Select(locale);if(profiles!=Digest(Path.Combine(Application.persistentDataPath,"Profiles"))||server!=Digest(Path.Combine(Application.persistentDataPath,"ServerReview"))||settings!=Digest("ProjectSettings"))report.errors.Add("Ordinary profiles/settings changed");if(had!=PlayerPrefs.HasKey(GameLocale.PreferenceKey)||saved!=PlayerPrefs.GetInt(GameLocale.PreferenceKey,int.MinValue))report.errors.Add("Locale preference changed");report.status=report.errors.Count==0?"PASS_NATIVE_TEAMS_SUMMARY471":"FAIL_NATIVE_TEAMS_SUMMARY471";File.WriteAllText(Path.Combine(output,"TeamsSummary471.json"),JsonUtility.ToJson(report,true),new UTF8Encoding(false));}EditorApplication.Exit(report.errors.Count==0?0:1);}
 }
}
#endif
