#if UNITY_EDITOR
using System;
using System.Linq;
using HeartOfTheRain.App.Localization;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.App.Home.Editor {
    public static class HomeChapterPanelReview185 {
        static readonly Vector2Int[] Sizes={new Vector2Int(360,640),new Vector2Int(390,844),new Vector2Int(900,1600),new Vector2Int(768,1024),new Vector2Int(844,390)};
        public static void Run() {
            int original=GameLocale.Current,checks=0;
            try {
                for(int locale=0;locale<GameLocale.Codes.Length;locale++) {
                    GameLocale.Select(locale);
                    foreach(var size in Sizes) {
                        foreach(bool drawer in new[]{false,true}) {
                            var state=new HomeState{currentLevel=18,completedLevelsInChapter=17,chapterTitle="The Village Well",dailyStatus="Ready",cupStatus="1/10",wellworksVisible=true,teamStatus="Ready",prizeWheelVisible=true,rewardedVisible=true,rewardedEligible=true,rewardedStatus="Ready"};
                            var frame=HomeLayoutEngine.Build(size.x,size.y,state,drawer);
                            Check(!frame.elements.Any(e=>e.id=="chapter"||e.id=="chapter-art"||e.id=="chapter-index"||e.id=="chapter-title"||e.parent=="chapter"||e.asset=="R4_Chapter"),
                                  "No Home chapter plaque "+size+" locale "+locale+" drawer "+drawer);checks++;
                            Check(!frame.elements.Any(e=>e.id=="wellworks"||e.id=="drawer-wellworks"),
                                  "Retired Wellworks stays absent for legacy Home states "+size);checks++;
                            foreach(string id in new[]{"header","start","progress","progress-count","dock-bg"}) {
                                Check(frame.elements.Count(e=>e.id==id)==1,"Home control retained: "+id+" "+size);checks++;
                            }
                            var progress=frame.elements.Single(e=>e.id=="progress-count");
                            Check(progress.text=="17 / 50","Chapter progress remains visible without plaque "+size);checks++;
                            var header=frame.elements.Single(e=>e.id=="header");
                            Check(header.width>0 && header.height>0 && header.x>=0 && header.y>=0 && header.x+header.width<=frame.width+.1f,
                                  "Header stays in bounds "+size);checks++;
                            if(frame.compact) {
                                var events=frame.elements.Single(e=>e.id=="events");
                                Check(events.y>=header.y+header.height && events.y+events.height<=frame.height,
                                      "Compact event access sits below header "+size);checks++;
                            } else {
                                foreach(string id in new[]{"cup","prize-wheel","team","video"}) {
                                    Check(frame.elements.Count(e=>e.id==id)==1,"Event retained: "+id+" "+size);checks++;
                                }
                            }
                        }
                    }
                }
            } finally {GameLocale.Select(original);}
            Debug.Log("HOME_CHAPTER_PANEL_REVIEW185_PASS: "+checks+" checks across five locales, five sizes and Home/drawer layouts.");
        }
        static void Check(bool condition,string message){if(!condition)throw new InvalidOperationException("HOME_CHAPTER_PANEL_REVIEW185_FAIL: "+message);}
    }
}
#endif
