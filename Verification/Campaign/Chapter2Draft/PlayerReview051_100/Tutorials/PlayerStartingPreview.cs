#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        [Serializable] sealed class PreviewResult
        {
            public string status,unity;
            public int views,blockedClicks,successfulClicks,normalLaunches;
        }
        [InitializeOnLoadMethod] static void ResumeStartingPreviews()
        {
            if(SessionState.GetBool(CaptureKey,false)&&Environment.GetEnvironmentVariable("HOTR_START_TEST_MODE")=="Previews")capture=StartingPreviews();
        }
        public static void CapturePlayerStartingPreview(){capture=StartingPreviews();CaptureOpenings();}
        static IEnumerator StartingPreviews()
        {
            var assets=AssetDatabase.LoadAssetAtPath<PreLevelAssets>(PreLevelAsset);
            var host=new GameObject("Stock preview controls");
            var home=host.AddComponent<HomePage>();
            home.enabled=false;
            var modal=host.AddComponent<PreLevelModal>();
            modal.home=home;
            modal.assets=assets;
            var events=host.AddComponent<EventSystem>();
            var report=new PreviewResult{unity=Application.unityVersion};
            while(Screen.width!=CaptureWidth||Screen.height!=CaptureHeight)yield return null;
            foreach(int number in new[]{51,52,69,73,89})
            foreach(bool retry in new[]{false,true})
            foreach(int locale in Enumerable.Range(0,GameLocale.Codes.Length))
            {
                var level=JsonUtility.FromJson<LevelData>(assets.gameplay.boards.levels[number-1].text);
                var session=new PreLevelSession(new[]{2,2,2,2});
                session.Open(number,5,level.goals.Select(g=>new PreLevelGoal{family=g.family,count=g.count}).ToArray(),0,0,retry:retry,definition:level);
                GameLocale.Select(locale);
                modal.Show(session.View);
                int clicks=0;
                PreLevelTicket issued=null;
                modal.Requested=action=>
                {
                    if(action.StartsWith("toggle:",StringComparison.Ordinal))
                    {
                        int index=int.Parse(action.Substring(7));
                        Require(session.Toggle(index),"Enabled control refused valid stock.");
                        clicks++;
                        modal.Show(session.View);
                    }
                    if(action=="play")Require(session.TryBegin(out issued),"The normal launch control refused its ticket.");
                };
                yield return null;
                Canvas.ForceUpdateCanvases();
                var header=modal.GetComponentsInChildren<Text>().Single(t=>t.name=="booster-label");
                Require(header.text==GameLocale.T(number==51?"Choose boosters":"Starting boosters unavailable")&&header.cachedTextGenerator.characterCountVisible>=header.text.Length,"Incorrect or clipped preview copy "+number+"/"+GameLocale.Codes[locale]);
                var pointer=new PointerEventData(events){button=PointerEventData.InputButton.Left};
                for(int i=0;i<4;i++)
                {
                    var control=modal.GetComponentsInChildren<Button>().Single(b=>b.name=="booster-"+i);
                    Require(control.IsInteractable()==(number==51),"Incorrect booster button state.");
                    control.OnPointerClick(pointer);
                    if(number==51)report.successfulClicks++;else report.blockedClicks++;
                }
                Require(clicks==(number==51?4:0),"Disabled selection reached the action handler.");
                var play=modal.GetComponentsInChildren<Button>().Single(b=>b.name=="play");
                Require(play.IsInteractable(),"Level launch was disabled.");
                play.OnPointerClick(pointer);
                Require(issued!=null&&issued.powerKinds.Length==clicks&&Enumerable.Range(0,4).All(i=>session.Count(i)==2),"Unexpected reservation or inventory change.");
                report.views++;report.normalLaunches++;
                modal.Hide();
            }
            report.status="PASS";
            File.WriteAllText(Path.Combine(ScreenshotFolder,"Previews.json"),JsonUtility.ToJson(report,true));
            UnityEngine.Object.Destroy(host);
        }
    }
}
#endif
