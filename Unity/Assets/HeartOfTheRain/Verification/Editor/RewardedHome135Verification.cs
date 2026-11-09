#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Localization;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class RewardedHome135Verification
    {
        static void Need(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        static HomeElement Find(HomeFrame frame,string id)=>frame.elements.Single(e=>e.id==id);
        static void Within(HomeFrame frame,string child,string parent)
        {
            var a=Find(frame,child);var b=Find(frame,parent);
            Need(a.x>=-.01f&&a.y>=-.01f&&a.x+a.width<=b.width+.01f&&a.y+a.height<=b.height+.01f,child+" escapes "+parent);
        }
        static void Parity(HomeFrame frame,string reward,string sibling,bool ready)
        {
            var icon=Find(frame,reward+"-icon");var front=Find(frame,reward+"-front");
            var title=Find(frame,reward+"-title");var status=Find(frame,reward+"-status");
            var art=Find(frame,sibling+"-art");var otherTitle=Find(frame,sibling+"-title");var otherStatus=Find(frame,sibling+"-status");
            foreach(var part in new[]{"icon","front","title","status"})Within(frame,reward+"-"+part,reward);
            Need(icon.asset=="Rewarded_Video_Icon"&&icon.preserveAspect,"Reward uses its existing circular icon");
            Need(front.asset==(ready?"R4_Daily":"R4_Team")&&Math.Abs(front.bottomFill-.39f)<.001f,"Reward uses the matching green/blue sibling ribbon and plate");
            Need(Math.Abs(front.x-art.x)<.01f&&Math.Abs(front.y-art.y)<.01f&&Math.Abs(front.width-art.width)<.01f&&Math.Abs(front.height-art.height)<.01f,"Reward lower art matches sibling dimensions");
            Need(Math.Abs(title.x-otherTitle.x)<.01f&&Math.Abs(title.y-otherTitle.y)<.01f&&Math.Abs(title.width-otherTitle.width)<.01f&&Math.Abs(title.height-otherTitle.height)<.01f&&title.fontSize==otherTitle.fontSize,"Reward title uses sibling text geometry");
            Need(Math.Abs(status.x-otherStatus.x)<.01f&&Math.Abs(status.y-otherStatus.y)<.01f&&Math.Abs(status.width-otherStatus.width)<.01f&&Math.Abs(status.height-otherStatus.height)<.01f,"Reward status uses sibling plate geometry");
            float center=Find(frame,reward).width/2;
            foreach(var part in new[]{icon,front,title,status})Need(Math.Abs(part.x+part.width/2-center)<.01f,"Reward visuals have different horizontal centers: "+part.id);
        }
        public static void Run()
        {
            string output=Path.GetFullPath("../Verification/Evidence/Review148");Directory.CreateDirectory(output);
            string result="FAIL";string detail="";
            try
            {
                var assets=AssetDatabase.LoadAssetAtPath<HomePageAssets>("Assets/HeartOfTheRain/App/Home/HomePageAssets.asset");
                Need(assets!=null&&assets.Find("Rewarded_Video_Icon")!=null&&assets.Find("R4_Daily")!=null&&assets.Find("R4_Team")!=null,"Home video or sibling assets are unbound");
                var icon=assets.Find("Rewarded_Video_Icon");Need(icon.texture.width==512&&icon.texture.height==512,"Rewarded icon resolution changed");
                var importer=AssetImporter.GetAtPath("Assets/HeartOfTheRain/App/Home/Art/Rewarded_Video_Icon.png") as TextureImporter;
                Need(importer!=null&&importer.textureType==TextureImporterType.Sprite&&importer.spriteImportMode==SpriteImportMode.Single,"Rewarded icon is not a single Sprite");
                int old=GameLocale.Current;try
                {
                    GameLocale.Select(4);
                    foreach(var size in new[]{new Vector2Int(320,480),new Vector2Int(360,640),new Vector2Int(390,844),new Vector2Int(412,915),new Vector2Int(347,780)})
                    {
                        foreach(var ready in new[]{true,false})
                        {
                            var state=new HomeState{rewardedVisible=true,rewardedEligible=ready,rewardedStatus=ready?"●":"…"};
                            var frame=HomeLayoutEngine.Build(size.x,size.y,state);
                            if(frame.compact)
                                Need(frame.elements.Any(e=>e.id=="events"),"Compact layout has no event drawer entry: "+size);
                            else
                            {
                                var video=Find(frame,"video");var team=Find(frame,"team");var progress=Find(frame,"progress");
                                Need(video.action=="video"&&video.y>=team.y+team.height-.01f,"Video is not below Team Quest: "+size);
                                Need(video.x>=0&&video.x+video.width<=frame.width&&video.y+video.height<=progress.y,"Video overlaps level controls: "+size);
                                Parity(frame,"video",ready?"daily":"team",ready);
                                Need(Find(frame,"video-title").text=="Видео","Russian Video label is missing");
                            }
                            var drawer=HomeLayoutEngine.Build(size.x,size.y,state,true);
                            var drawerVideo=Find(drawer,"drawer-video");var drawerTeam=Find(drawer,"drawer-team");
                            Need(drawerVideo.action=="video"&&drawerVideo.y>=drawerTeam.y+drawerTeam.height-.01f,"Drawer video is not below Team Quest: "+size);
                            Need(drawerVideo.y+drawerVideo.height<=Find(drawer,"drawer-panel").y+Find(drawer,"drawer-panel").height+.01f,"Drawer video is clipped: "+size);
                            Parity(drawer,"drawer-video",ready?"drawer-daily":"drawer-team",ready);
                        }
                        var hidden=HomeLayoutEngine.Build(size.x,size.y,new HomeState());
                        Need(!hidden.elements.Any(e=>e.id=="video"||e.id=="drawer-video"),"Disabled shortcut remains visible");
                    }
                    GameLocale.Select(0);
                    var english=HomeLayoutEngine.Build(390,844,new HomeState{rewardedVisible=true,rewardedEligible=true,rewardedStatus="Ready"},true);
                    Need(Find(english,"drawer-video-title").text=="Video","English Video label is missing");
                }
                finally{GameLocale.Select(old);}
                result="PASS";detail="Native Unity import and shared reward/sibling geometry at 320, 360, 390, 412 and short-screen widths; Russian/English labels and green/blue states. No ad grant or device assertion.";
            }
            catch(Exception ex){detail=ex.ToString();Debug.LogException(ex);}
            File.WriteAllText(Path.Combine(output,"Check.txt"),"status="+result+"\nunity="+Application.unityVersion+"\n"+detail+"\n");
            if(result!="PASS")EditorApplication.Exit(1);
        }
    }
}
#endif
