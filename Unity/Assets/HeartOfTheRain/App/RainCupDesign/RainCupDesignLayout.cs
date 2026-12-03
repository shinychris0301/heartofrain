using System;using System.Linq;using System.Collections.Generic;
using HeartOfTheRain.App.Home;
namespace HeartOfTheRain.App.Profile {
    public static class RainCupDesignLayout {
        const string Navy="#163A61",Muted="#708497",Cream="#FFF4D7";
        static string T(string k)=>RainCupDesignText.T(k);
        static void Add(HomeFrame f,string id,string parent,string kind,string value,float x,float y,float w,float h,int font=14,string color=Navy,bool sliced=false){var e=new HomeElement{id=id,parent=parent,kind=kind,x=x,y=y,width=w,height=h,fontSize=font,color=color,sliced=sliced,preserveAspect=!sliced};if(kind=="text")e.text=value;else if(kind=="sprite"){e.asset=value;e.color="#FFFFFF";}else e.action=value;f.elements.Add(e);}
        public static string Action(RainCupView v){
            var s=v.snapshot;
            if(v.error)return "retry";
            if(s==null||s.state=="Unavailable")return "close";
            if(s.state=="Finished")return "claim";
            if(s.state=="Claimed")return s.canJoin&&!v.received?"join":"close";
            if(s.canJoin)return "join";
            return s.state=="Active"&&s.completed<s.lastPlayableLevel?"play":"disabled";
        }
        public static HomeFrame Build(float width,float height,RainCupView v){
            var s=v.snapshot??new RainCupSnapshot();bool unavailable=s.state=="Unavailable",error=v.error||unavailable,locked=s.state=="Locked",active=s.state=="Active",finished=s.state=="Finished",claimed=s.state=="Claimed";
            float w=Math.Max(320,width),h=Math.Max(300,height);bool wide=w>=650&&h<=550;float pw=Math.Min(wide?720:440,w-24),pad=pw<=321?17:20,bw=pw-2*pad;bool small=pw<=321;float heroH=116,introH=wide?20:34;
            var rivals=s.run==null?new int[0]:RainCupModel.RivalScores(s.run,s.observedNow);var rows=new List<KeyValuePair<int,int>>();if(s.run!=null){rows.Add(new KeyValuePair<int,int>(-1,s.run.points));for(int i=0;i<rivals.Length;i++)rows.Add(new KeyValuePair<int,int>(i,rivals[i]));rows=rows.OrderByDescending(r=>r.Value).ThenBy(r=>r.Key).ToList();}
            int rank=s.run==null?0:active?RainCupModel.Rank(s.run.points,rivals):s.run.finalRank;int count=v.showPrizes?(s.rules?.rankRewards.Length??0):rows.Count;float rh=small?57:56,listH=count==0?267:count*rh+Math.Max(0,count-1)*5;
            float heroW=wide?bw*.4f-9:bw,listX=wide?heroW+18:0,listW=wide?bw-heroW-18:bw,listY=wide?introH:introH+heroH+12,bodyH=error?155:wide?introH+Math.Max(heroH,73+listH)+4:listY+73+listH+4;
            float footerH=wide?94:124,ph=Math.Min(67+bodyH+footerH+18,h-58),py=Math.Max(44,(h-ph)/2);var f=new HomeFrame{width=w,height=h};
            Add(f,"panel","","group","",(w-pw)/2,py,pw,ph);Add(f,"shell","panel","sprite","DG_Chrome",0,0,pw,ph,sliced:true);Add(f,"header","panel","group","",0,0,pw,67);
            string title=T("title");Add(f,"title","header","text",title,40,0,pw-80,57,title.Length>14?(small?22:24):small?27:30,Cream);Add(f,"close","header","group","close",pw-52,-32,46,46);Add(f,"close-art","close","sprite","DG_Close",-2.3f,-2.3f,50.6f,50.6f);
            Add(f,"viewport","panel","group","",pad,67,bw,ph-67-footerH-18);Add(f,"body","viewport","group","",0,0,bw,bodyH);
            Add(f,"intro","body","text",error?RainCupText.T(v.error?"Saved progress could not be confirmed. Please try again.":"Rain Cup is unavailable"):T("practice"),2,0,bw-4,error?145:introH,small?10:11,Muted);
            if(!error){
                Add(f,"hero","body","group","",0,introH,heroW,heroH);Add(f,"hero-well","hero","sprite","DG_Hero",0,0,heroW,heroH,sliced:true);float left=heroW*.43f,right=heroW-left-12;
                Add(f,"trophy","hero","sprite","RC_Trophy",4,5,left-4,heroH-10);
                if(active){Add(f,"hero-label","hero","text",T("score"),left,3,right,22,12,"#8A6B38");Add(f,"score-count","hero","text",s.run.points.ToString(),left,25,right,37,small?31:36);Add(f,"rank-summary","hero","text",RainCupDesignText.Rank(rank,rows.Count),left,62,right,20,11,"#4D7A3B");Add(f,"timer","hero","text",RainCupText.Timer(v.remaining),left,82,right,18,12,Muted);}
                else if(locked){int target=s.rules.unlockClears;Add(f,"hero-title","hero","text",RainCupText.T("Complete {0} levels to unlock").Replace("{0}",target.ToString()),left,2,right,43,small?16:18);Add(f,"score-count","hero","text",s.completed+" / "+target,left,44,right,29,small?25:30);Add(f,"progress-track","hero","sprite","WW_Track",left,77,right,16,sliced:true);float fillWidth=(right-6)*Math.Max(0,Math.Min(1,s.completed/(float)Math.Max(1,target)));Add(f,"progress-clip","hero","group","",left+3,80,fillWidth,10);Add(f,"fill","progress-clip","sprite","WW_Fill",0,0,Math.Max(12,fillWidth),10,sliced:true);Add(f,"hero-note","hero","text",RainCupDesignText.N("unlockNote",Math.Max(0,target-s.completed)),left,94,right,18,10,Muted);}
                else{string key=finished?"resultTitle":claimed?"collectedTitle":s.state=="Exhausted"?"All levels completed":"readyTitle";Add(f,"hero-title","hero","text",T(key).Replace("{rank}",rank.ToString()),left,9,right,48,small?17:20,claimed?"#4C7A3D":Navy);string note=finished?"resultNote":claimed?"collectedNote":"readyNote";Add(f,"hero-note","hero","text",T(note),left,62,right,40,11,Muted);}
                Add(f,"competition","body","group","",listX,listY,listW,73+listH);Add(f,"tabs-track","competition","sprite","RC_Track",0,0,listW,44,sliced:true);float tw=(listW-9)/2;
                for(int i=0;i<2;i++){bool selected=v.showPrizes==(i==1);string id=i==0?"standings":"rewards";Add(f,id,"competition","group",id,3+i*(tw+3),3,tw,38);if(selected)Add(f,id+"-art",id,"sprite","RC_Tab",0,0,tw,38,sliced:true);Add(f,id+"-label",id,"text",T(id),6,0,tw-12,38,small?13:15,selected?Cream:"#637D91");}
                Add(f,"list-heading","competition","text",v.showPrizes?T("prizeNote"):T("practiceNote"),5,48,listW-10,23,10,Muted);
                if(count==0){Add(f,"empty","competition","sprite","DG_Upcoming",0,73,listW,listH,sliced:true);Add(f,"empty-art","competition","sprite",locked?"WW_Lock":"RC_Rival",(listW-45)/2,135,45,45);Add(f,"empty-label","competition","text",T(locked?"emptyLocked":"emptyReady"),22,190,listW-44,100,14,Muted);}
                for(int i=0;i<count;i++){
                    int position=v.showPrizes?i+1:1+rows.Count(r=>r.Value>rows[i].Value);bool me=!v.showPrizes&&rows[i].Key==-1,mine=v.showPrizes&&(finished||claimed)&&position==rank;string id="row-"+i;
                    Add(f,id,"competition","group","",0,73+i*(rh+5),listW,rh);Add(f,id+"-card",id,"sprite",me||mine&&claimed?"DG_Collected":v.showPrizes&&position==1||mine?"DG_Today":"DG_Upcoming",0,0,listW,rh,sliced:true);
                    float inset=small?9:12,badge=small?30:35,avatar=small?37:42,gap=small?6:8;string medal=position==1?"RC_Gold":position==2?"RC_Silver":position==3?"RC_Bronze":null;if(medal!=null)Add(f,"medal-"+i,id,"sprite",medal,inset,(rh-42)/2,badge,42);Add(f,"rank-"+i,id,"text",position.ToString(),inset,medal==null?8:4,badge,37,medal==null?18:20);
                    float x=inset+badge+gap;
                    if(!v.showPrizes){Add(f,"avatar-"+i,id,me?"avatar":"sprite",me?"":"RC_Rival",x,(rh-avatar)/2,avatar,avatar);if(me)Add(f,"avatar-frame-"+i,id,"sprite","RC_Frame",x,(rh-avatar)/2,avatar,avatar);x+=avatar+gap;float score=small?42:48,nameW=listW-inset-score-gap-x;Add(f,"name-"+i,id,"text",me?(string.IsNullOrEmpty(v.playerName)?T("player"):v.playerName):string.Format(RainCupText.T("Simulated {0}"),rows[i].Key+1),x,7,nameW,me?26:rh-14,small?13:15,me?"#3D6C36":Navy);if(me)Add(f,"you-"+i,id,"text",T("you"),x,32,nameW,17,10,"#4B773E");Add(f,"points-"+i,id,"text",rows[i].Value.ToString(),listW-inset-score,5,score,29,small?20:22,me?"#437638":Navy);Add(f,"points-label-"+i,id,"text",T("points"),listW-inset-score,33,score,17,9,Muted);}
                    else{var rewards=WellworksDesignLayout.Rewards(s.rules.rankRewards[i]);float rw=listW-x-inset,cell=rw/Math.Max(1,rewards.Count);Add(f,"rewards-"+i,id,"group","",x,0,rw,rh);for(int j=0;j<rewards.Count;j++){var r=rewards[j];float icon=small?29:34,iw=r.Key=="DG_Rocket"?icon*39/34:icon,qw=r.Value>=100?36:25,total=iw+3+qw,rx=j*cell+(cell-total)/2;Add(f,"reward-item-"+i+"-"+j,"rewards-"+i,"group","",j*cell,0,cell,rh);Add(f,"reward-"+i+"-"+j,"reward-item-"+i+"-"+j,"sprite",r.Key,rx-j*cell,(rh-icon)/2,iw,icon);Add(f,"quantity-"+i+"-"+j,"reward-item-"+i+"-"+j,"text",(r.Key=="DG_Coin"?"":"×")+r.Value,rx-j*cell+iw+3,8,qw,rh-16,small?16:18);}if(mine&&claimed)Add(f,"collected-check-"+i,id,"sprite","DG_Check",listW-22,-4,17,17);}
                }
            }
            Add(f,"footer","panel","group","",pad,ph-footerH-18,bw,footerH);string action=Action(v),label=action=="retry"?RainCupText.T("Please try again"):action=="close"?T(error?"close":"done"):action=="join"?T("join"):action=="play"?T("play"):action=="claim"?T("claim"):T(locked?"locked":"All levels completed");float buttonW=wide?Math.Min(365,bw):bw-6;
            float buttonH=wide?50:58;Add(f,"primary","footer","group",action,(bw-buttonW)/2,wide?5:9,buttonW,buttonH);Add(f,"primary-art","primary","sprite","DG_Primary",0,0,buttonW,buttonH,sliced:true);Add(f,"primary-label","primary","text",label,15,0,buttonW-30,buttonH,wide?22:small?23:25,"#FFFFFF");
            Add(f,"status","footer","text",v.actionError?T("error"):v.received?T("claimedNotice"):T("rule"),4,wide?62:73,bw-8,wide?22:29,small?9:10,Muted);return f;
        }
    }
}
