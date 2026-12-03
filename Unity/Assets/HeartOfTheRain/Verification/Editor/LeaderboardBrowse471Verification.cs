#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Leaderboard;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.OnlineSocial;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification {
 public static class LeaderboardBrowse471Verification {
  [Serializable] sealed class Report {
   public string status="RUNNING",unity,scope="Unity Editor: real UGUI rendering of explicit scripted server snapshots; no device, live service or ranking migration claim.";
   public int checks;public List<string> errors=new List<string>(),captures=new List<string>();
  }
  static Report report;static string output;
  static void Check(bool ok,string why){report.checks++;if(!ok)throw new InvalidOperationException(why);}
  static string Id(int n)=>n.ToString("x32");
  static IEnumerable<HomeElement> All(OnlineTeamsFrame82 f)=>f.chrome.elements.Concat(f.content.elements).Concat(f.overlay.elements);
  static OnlinePlayersView82 View(bool teams=false)=>new OnlinePlayersView82 {
   connected=true,localProgress=true,selfId=Id(8),ownProfileLoaded=true,ownOptIn=false,teamRanking=teams,
   privacyMenuOpen118=true,regionCode="RU",offset=0,
   ranks115=new SocialRankRefresh115 {scope="global",entries=new[]{
    new SocialRank82{playerId=Id(1),displayName="Rain",score=8,rank=1},
    new SocialRank82{playerId=Id(2),displayName="River",score=8,rank=1},
    new SocialRank82{playerId=Id(3),displayName="Spring",score=0,rank=3}},nextOffset=3,hasMore=true,
    hasSelfEntry=true,selfEntry=new SocialRank82{playerId=Id(8),displayName="Self",score=0,rank=3}},
   teamRanks115=new SocialTeamRanksRefresh115 {scope="global",entries=new[]{
    new SocialTeamRankRefresh115{teamId=Id(1),name="Rain Team",badgeId="drop",score=8,memberCount=3,rank=1},
    new SocialTeamRankRefresh115{teamId=Id(2),name="River Team",badgeId="well",score=8,memberCount=2,rank=1},
    new SocialTeamRankRefresh115{teamId=Id(3),name="Spring Team",badgeId="oak",score=0,memberCount=1,rank=3}},
    nextOffset=3,hasMore=true,hasTeam=true,hasSelfEntry=true,
    selfEntry=new SocialTeamRankRefresh115{teamId=Id(8),name="Own Team",badgeId="well",score=0,memberCount=1,rank=3}}
  };
  static void Policy() {
   foreach(bool team in new[]{false,true}) {
    var v=View(team);string prefix=team?"online-team-rank-":"online-rank-";
    foreach(var size in new[]{new Vector2Int(320,480),new Vector2Int(320,568),new Vector2Int(393,852)}) {
     var f=OnlinePlayersLayout82.Build(size.x,size.y,v);var all=All(f).ToArray();
     Check(all.Any(e=>e.id=="online-device-ranking-note"),"Device progress exclusion is visible");
     Check(all.Any(e=>e.id==prefix+Id(1))&&all.Any(e=>e.id==prefix+Id(2)),"Real positive server standings can be browsed");
     Check(!all.Any(e=>e.id.StartsWith(prefix+Id(3),StringComparison.Ordinal)),"Zero clear placeholders are not presented as local competition");
     Check(all.Where(e=>e.id==prefix+Id(1)+"-rank"||e.id==prefix+Id(2)+"-rank").All(e=>e.text=="1"),"Shared server rank retained");
     Check(!all.Any(e=>e.id=="online-pin-base"||e.action=="consent"||e.action=="privacy-open118"),"No implied local self ranking or ineffective consent");
     Check(!all.Any(e=>e.action=="more-ranks"),"The known zero-score tail does not offer endless empty pages");
     Check(f.viewportHeight>0&&f.viewportY+f.viewportHeight<=size.y-MainNavigationLayout.ReservedHeight(size.x,size.y)+1,"Viewport remains above dock");
    }
    v=View(team);v.ranks115.entries[2].score=1;v.teamRanks115.entries[2].score=1;
    var page=OnlinePlayersLayout82.Build(393,852,v);
    Check(All(page).Any(e=>e.action=="more-ranks"),"A positive server page retains original pagination");
    v.offset=3;v.ranks115.nextOffset=v.teamRanks115.nextOffset=6;
    v.ranks115.entries=new[]{new SocialRank82{playerId=Id(4),displayName="Tail",score=0,rank=4},new SocialRank82{playerId=Id(5),displayName="Tail 2",score=0,rank=4},new SocialRank82{playerId=Id(6),displayName="Tail 3",score=0,rank=4}};
    v.teamRanks115.entries=new[]{new SocialTeamRankRefresh115{teamId=Id(4),name="Tail",badgeId="drop",score=0,rank=4},new SocialTeamRankRefresh115{teamId=Id(5),name="Tail 2",badgeId="well",score=0,rank=4},new SocialTeamRankRefresh115{teamId=Id(6),name="Tail 3",badgeId="oak",score=0,rank=4}};
    page=OnlinePlayersLayout82.Build(393,852,v);
    Check(All(page).Any(e=>e.id=="online-ranks-empty")&&All(page).Any(e=>e.action=="ranks-first115"),"Zero-only later page has an honest empty state and return");
    Check(!All(page).Any(e=>e.action=="more-ranks"),"Zero-only page stops at server ordering tail");
    v=View(team);v.regional=true;v.regionCode="DE";
    page=OnlinePlayersLayout82.Build(393,852,v);
    Check(!All(page).Any(e=>e.id.StartsWith(prefix,StringComparison.Ordinal)),"Old global data cannot leak into selected region");
    v=View(team);v.localProgress=false;
    page=OnlinePlayersLayout82.Build(393,852,v);
    Check(All(page).Any(e=>e.id==prefix+Id(3)),"Server economy preserves existing zero score semantics");
    Check(All(page).Any(e=>e.id=="online-pin-base")&&!All(page).Any(e=>e.id=="online-device-ranking-note"),"Server economy retains trusted self pin");
   }
   var friend=new SocialProfile82{playerId=Id(4),displayName="Friend",completedLevels=8};
   var local=View();local.tab=1;local.friends=new SocialFriends82{friends=new[]{friend}};
   var server=View();server.localProgress=false;server.tab=1;server.friends=local.friends;
   foreach(var v in new[]{local,server,local,server}){
    var frame=OnlinePlayersLayout82.Build(393,852,v);
    Check(All(frame).Any(e=>e.id=="online-friend-"+Id(4)+"-level")==!v.localProgress,"Scoring mode belongs to each view, with no cross-page static state");
   }
   local.friendsRank115=true;local.friendsRanks115=new SocialLeaderboard82{scope="friends",entries=new[]{new SocialRank82{playerId=Id(4),displayName="Friend",score=0,rank=1}},nextOffset=1,hasMore=true};
   foreach(var size in new[]{new Vector2Int(320,480),new Vector2Int(393,852)}) {
    var frame=OnlinePlayersLayout82.Build(size.x,size.y,local);var all=All(frame).ToArray();
    Check(all.Any(e=>e.id=="online-device-ranking-note")&&all.Any(e=>e.id=="online-friends-ranks-empty115"),"Friends rankings explain device progress and empty verified activity");
    Check(!all.Any(e=>e.id.StartsWith("online-rank-",StringComparison.Ordinal)||e.action=="friends-rank-more115"),"Friends rankings cannot expose zero-score places through a secondary route");
    local.friendsRanks115.entries[0].score=8;frame=OnlinePlayersLayout82.Build(size.x,size.y,local);all=All(frame).ToArray();
    Check(all.Any(e=>e.id=="online-rank-"+Id(4))&&all.Any(e=>e.action=="friends-rank-more115"),"Friends rankings preserve positive server rows and original paging");
    local.friendsRanks115.entries[0].score=0;
   }
   foreach(var size in new[]{new Vector2Int(320,480),new Vector2Int(393,852)}) {
    var opted=View();opted.ownOptIn=true;var all=All(OnlinePlayersLayout82.Build(size.x,size.y,opted)).ToArray();
    Check(all.Any(e=>e.action=="consent"&&e.label==OnlinePlayersText82.T("HideRanking")),"Previously opted-in accounts can hide their server entry in device mode");
    Check(!all.Any(e=>e.id=="online-pin-base"),"Privacy opt-out does not imply a local personal rank");
    opted.ownProfileLoaded=false;all=All(OnlinePlayersLayout82.Build(size.x,size.y,opted)).ToArray();
    Check(!all.Any(e=>e.action=="consent"),"Unconfirmed profile cannot opt into a device-progress ranking");
   }
  }
  static OnlinePlayersView82 WeeklyView() {
   var view=View(true);
   long monday=new DateTimeOffset(2026,11,23,0,0,0,TimeSpan.Zero).ToUnixTimeSeconds();
   view.weeklyTeamRanks=true;
   view.teamRanks115=new SocialWeeklyTeamRanks {
    scope="global",weekStartsAt=monday,serverUtc=monday+3600,weekEndsAt=monday+604800,
    entries=view.teamRanks115.entries.Take(2).ToArray(),nextOffset=2,hasMore=true,
    hasTeam=true,hasSelfEntry=true,
    selfEntry=new SocialTeamRankRefresh115{teamId=Id(8),name="Own Team",badgeId="well",score=4,memberCount=2,rank=4}
   };
   return view;
  }
  static void WeeklyPolicy() {
   foreach(var size in new[]{new Vector2Int(320,480),new Vector2Int(320,568),new Vector2Int(393,852)}) {
    var v=WeeklyView();var layout=OnlinePlayersLayout82.Build(size.x,size.y,v);var all=All(layout).ToArray();
    Check(all.Any(e=>e.action=="rank-weekly-helps")&&all.Any(e=>e.action=="rank-lifetime-teams"),"Both team metrics remain accessible");
    Check(all.Any(e=>e.id=="weekly-team-ranking-note")&&all.Any(e=>e.id=="weekly-team-ranking-reset"),"Weekly standings identify their metric and reset");
    Check(!all.Any(e=>e.id=="online-device-ranking-note"),"Life assists use server data independently of device progress");
    Check(all.Any(e=>e.id=="online-team-rank-"+Id(1))&&all.Any(e=>e.id=="online-team-rank-"+Id(2))&&all.Any(e=>e.action=="more-ranks"),"Weekly standings retain rows and pagination");
    var first=all.Single(e=>e.id=="online-team-rank-"+Id(1)+"-base");var second=all.Single(e=>e.id=="online-team-rank-"+Id(2)+"-base");
    Check(first.width==second.width&&first.height==second.height&&second.y>=first.y+first.height,"Tied teams use equivalent rows");
    Check(first.y+first.height<=layout.viewportHeight,"First weekly rank row is visible above the dock");
    if(size.y>=568)Check(all.Any(e=>e.id=="online-pin-base"),"A verified weekly team rank is pinned in device mode");
    v.regional=true;
    all=All(OnlinePlayersLayout82.Build(size.x,size.y,v)).ToArray();
    Check(!all.Any(e=>e.id=="online-team-rank-"+Id(1)||e.id=="online-pin-base"),"A global snapshot cannot populate regional standings");
    v.regional=false;v.teamRanks115=View(true).teamRanks115;
    all=All(OnlinePlayersLayout82.Build(size.x,size.y,v)).ToArray();
    Check(!all.Any(e=>e.id=="online-team-rank-"+Id(1)||e.id=="online-pin-base"),"A lifetime snapshot cannot populate weekly standings");
    v=WeeklyView();v.teamRanks115.entries=Array.Empty<SocialTeamRankRefresh115>();
    v.teamRanks115.hasMore=v.teamRanks115.hasSelfEntry=false;v.teamRanks115.selfEntry=null;v.teamRanks115.nextOffset=0;
    all=All(OnlinePlayersLayout82.Build(size.x,size.y,v)).ToArray();
    Check(all.Any(e=>e.id=="online-ranks-empty"&&e.text==OnlinePlayersText82.T("EmptyWeeklyHelps"))&&!all.Any(e=>e.id=="online-pin-base"||e.action=="more-ranks"),"An unranked team receives a weekly empty state without a pin");
   }
  }
  static void Capture(OnlineSocialSurface82 surface,int width,int height,string name) {
   var go=new GameObject("Scripted standings Editor capture");var camera=go.AddComponent<Camera>();camera.enabled=false;camera.orthographic=true;camera.orthographicSize=height/2f;camera.aspect=width/(float)height;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;camera.nearClipPlane=.1f;camera.farClipPlane=100;
   var target=new RenderTexture(width,height,24);var previous=RenderTexture.active;Texture2D png=null;
   try {
    target.Create();surface.canvas.renderMode=RenderMode.WorldSpace;surface.canvas.GetComponent<CanvasScaler>().enabled=false;
    var rect=(RectTransform)surface.canvas.transform;rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;rect.localPosition=Vector3.zero;rect.localScale=Vector3.one;rect.sizeDelta=new Vector2(width,height);
    camera.transform.position=surface.canvas.transform.position-new Vector3(0,0,10);surface.canvas.worldCamera=camera;camera.targetTexture=target;Canvas.ForceUpdateCanvases();PageBackdrop90.Fill(surface.nodes["online-players-background"].GetComponent<MaskableGraphic>(),surface.canvas);Canvas.ForceUpdateCanvases();camera.Render();camera.Render();RenderTexture.active=target;
    png=new Texture2D(width,height,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,width,height),0,0);png.Apply();
    Check(png.GetPixels32().Count(p=>p.r+p.g+p.b>40)>width*height/3,"Rendered pixels are present");File.WriteAllBytes(Path.Combine(output,name+".png"),png.EncodeToPNG());report.captures.Add(name+".png");
   } finally {
    surface.canvas.renderMode=RenderMode.ScreenSpaceOverlay;surface.canvas.GetComponent<CanvasScaler>().enabled=true;surface.canvas.worldCamera=null;camera.targetTexture=null;RenderTexture.active=previous;if(png)UnityEngine.Object.DestroyImmediate(png);target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(go);
   }
  }
  static void Render() {
   var art=AssetDatabase.LoadAssetAtPath<LeaderboardAssets>("Assets/HeartOfTheRain/App/Leaderboard/LeaderboardAssets.asset");Check(art&&art.journey&&art.journey.home,"Approved ranking assets load");
   var go=new GameObject("Ranking browse component fixture");
   try {
    var surface=new OnlineSocialSurface82(go.transform,art.Find,art.journey.home.regularFont,art.journey.home.boldFont,_=>{},_=>"",(_,__)=>{},art.journey.home.fontRoles);
    foreach(int locale in Enumerable.Range(0,5))foreach(var size in new[]{new Vector2Int(320,568),new Vector2Int(393,852)})foreach(bool team in new[]{false,true}) {
     GameLocale.Select(locale);var v=View(team);var f=OnlinePlayersLayout82.Build(size.x,size.y,v);
     surface.Apply(f.width,f.height,1,new Rect(0,0,size.x,size.y),size.y,f.viewportY,f.viewportHeight,f.chrome,f.content,f.overlay,false,true,false,1,f.artScale,f.r3SliceScale118,true);Canvas.ForceUpdateCanvases();
     var e=f.content.elements.Single(x=>x.id=="online-device-ranking-note");var text=surface.nodes[e.id].GetComponent<Text>();
     Check(text&&text.preferredWidth<=e.width+1&&text.preferredHeight<=e.height+1,"Complete localized device-progress notice fits "+locale+" "+size);
     float first=f.content.elements.Where(x=>x.id.StartsWith(team?"online-team-rank-":"online-rank-",StringComparison.Ordinal)&&x.id.EndsWith("-base",StringComparison.Ordinal)).Min(x=>x.y);
     Check(first>=e.y+e.height,"Standings clear the explanation");
     if((locale==0||locale==4)&&size.x==393)Capture(surface,size.x,size.y,(team?"Teams":"Players")+"_Browse_"+(locale==0?"en":"ru")+"_"+size.x+"x"+size.y);
    }
    foreach(int locale in Enumerable.Range(0,5))foreach(var size in new[]{new Vector2Int(320,568),new Vector2Int(393,852)}) {
     GameLocale.Select(locale);var f=OnlinePlayersLayout82.Build(size.x,size.y,WeeklyView());
     surface.Apply(f.width,f.height,1,new Rect(0,0,size.x,size.y),size.y,f.viewportY,f.viewportHeight,f.chrome,f.content,f.overlay,false,true,false,1,f.artScale,f.r3SliceScale118,true);Canvas.ForceUpdateCanvases();
     foreach(string id in new[]{"team-ranking-period-clears-label","team-ranking-period-helps-label","weekly-team-ranking-note","weekly-team-ranking-reset"}) {
      var e=f.content.elements.Single(x=>x.id==id);var caption=surface.nodes[id].GetComponent<Text>();
      Check(caption&&caption.preferredWidth<=e.width+1&&caption.preferredHeight<=e.height+1,"Complete weekly caption fits "+id+" "+locale+" "+size);
     }
     if(locale==0&&size.x==393||locale==4&&size.x==320)Capture(surface,size.x,size.y,"Weekly_Teams_"+(locale==0?"en":"ru")+"_"+size.x+"x"+size.y);
    }
    GameLocale.Select(0);var empty=View();foreach(var row in empty.ranks115.entries)row.score=0;var frame=OnlinePlayersLayout82.Build(393,852,empty);surface.Apply(frame.width,frame.height,1,new Rect(0,0,393,852),852,frame.viewportY,frame.viewportHeight,frame.chrome,frame.content,frame.overlay,false,true,false,1,frame.artScale,frame.r3SliceScale118,true);Capture(surface,393,852,"Players_NoVerifiedClears_en_393x852");
   }finally{UnityEngine.Object.DestroyImmediate(go);}
  }
  public static void Run() {
   output=Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_TEAMS_RANKING471_OUT")??throw new InvalidOperationException("Set HOTR_TEAMS_RANKING471_OUT"));Directory.CreateDirectory(output);report=new Report{unity=Application.unityVersion};
   int locale=GameLocale.Current;bool had=PlayerPrefs.HasKey(GameLocale.PreferenceKey);int pref=PlayerPrefs.GetInt(GameLocale.PreferenceKey,int.MinValue);
   try{Policy();WeeklyPolicy();Render();}catch(Exception e){report.errors.Add(e.ToString());}finally{GameLocale.Select(locale);if(had!=PlayerPrefs.HasKey(GameLocale.PreferenceKey)||pref!=PlayerPrefs.GetInt(GameLocale.PreferenceKey,int.MinValue))report.errors.Add("Locale preference changed");report.status=report.errors.Count==0?"PASS_NATIVE_RANKING_BROWSE471":"FAIL_NATIVE_RANKING_BROWSE471";File.WriteAllText(Path.Combine(output,"LeaderboardBrowse471.json"),JsonUtility.ToJson(report,true),new UTF8Encoding(false));}
   EditorApplication.Exit(report.errors.Count==0?0:1);
  }
 }
}
#endif
