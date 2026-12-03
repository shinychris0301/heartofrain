#if UNITY_EDITOR
using System;
using System.IO;
using System.Text.RegularExpressions;
using HeartOfTheRain.App.Celebrations;
using HeartOfTheRain.App.FirstStart;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Journey;
using HeartOfTheRain.App.Launch;
using HeartOfTheRain.App.Launch.Editor;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.Settings;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class GoldenHeartNarrativeReview
    {
        [Serializable] sealed class Report
        {
            public string status,unity,scope="Native Unity asset, scene, layout and localized story checks; no Android or player playthrough claim.";
            public int checks;
            public string[] errors;
        }

        static void Check(bool condition,string message,ref int count)
        {
            count++;
            if(!condition)throw new InvalidOperationException(message);
        }

        static void CheckAudio(AudioClip clip,string name,AudioClipLoadType loadType,ref int checks)
        {
            Check(clip&&clip.name==name&&clip.length>0,"Audio binding "+name,ref checks);
            var importer=AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip)) as AudioImporter;
            Check(importer!=null&&importer.defaultSampleSettings.loadType==loadType,"Audio import "+name,ref checks);
        }

        public static void Run()
        {
            string output=Environment.GetEnvironmentVariable("HOTR_GOLDEN_HEART_REPORT")??"../Verification/Evidence/GoldenHeart/NativeReview.json";
            int checks=0,previousLocale=GameLocale.Current;
            string error=null;
            try
            {
                Check(PlayerSettings.productName=="Золотое сердце: Легенда Мурома","Player display name",ref checks);
                var loading=AssetDatabase.LoadAssetAtPath<Texture2D>(LaunchSetup.LoadingPath);
                Check(loading&&loading.width==941&&loading.height==1672,"Approved loading artwork and dimensions",ref checks);
                var loadingImporter=AssetImporter.GetAtPath(LaunchSetup.LoadingPath) as TextureImporter;
                var loadingAndroid=loadingImporter?.GetPlatformTextureSettings("Android");
                Check(loadingAndroid!=null&&loadingAndroid.overridden&&
                    loadingAndroid.format==TextureImporterFormat.RGB24&&
                    loadingAndroid.textureCompression==TextureImporterCompression.Uncompressed&&
                    !loadingAndroid.crunchedCompression&&!loadingImporter.mipmapEnabled&&
                    loadingAndroid.maxTextureSize>=Math.Max(loading.width,loading.height),
                    "Loading artwork Android import preserves the full-resolution opaque painting",ref checks);
                if(EditorUserBuildSettings.activeBuildTarget==BuildTarget.Android)
                    Check(loading.format==TextureFormat.RGB24,"Loading artwork Android texture format",ref checks);
                var home=AssetDatabase.LoadAssetAtPath<HomePageAssets>("Assets/HeartOfTheRain/App/Home/HomePageAssets.asset");
                var journey=AssetDatabase.LoadAssetAtPath<JourneyAssets>("Assets/HeartOfTheRain/App/Journey/JourneyAssets.asset");
                var first=AssetDatabase.LoadAssetAtPath<FirstStartAssets>("Assets/HeartOfTheRain/App/FirstStart/FirstStartAssets.asset");
                Check(home&&journey&&first,"Page assets",ref checks);
                var homeChapterOne=AssetDatabase.LoadAssetAtPath<Sprite>(
                    "Assets/HeartOfTheRain/App/Home/Art/HomeChapter01_Portrait.png");
                Check(homeChapterOne&&home.chapterBackground==homeChapterOne&&homeChapterOne.texture.width==720&&homeChapterOne.texture.height==1600,
                    "Chapter 1 Home-only portrait art",ref checks);
                var homeImporter=AssetImporter.GetAtPath(
                    "Assets/HeartOfTheRain/App/Home/Art/HomeChapter01_Portrait.png") as TextureImporter;
                var homeAndroid=homeImporter?.GetPlatformTextureSettings("Android");
                Check(homeAndroid!=null&&homeAndroid.overridden&&
                    homeAndroid.format==TextureImporterFormat.ASTC_4x4,
                    "Home portrait Android import remains compressed at full resolution",ref checks);
                var chapterTwo=journey.Find("Chapter02_GoldenHeart");
                Check(chapterTwo&&home.chapterTwoBackground==chapterTwo&&chapterTwo.texture.width==720&&chapterTwo.texture.height==1280,
                    "Chapter 2 Home/Journey art",ref checks);
                var canal=Resources.Load<Sprite>("GoldenHeart/ChapterIllustrations/Chapter003");
                Check(canal&&home.chapterThreeBackground==canal&&canal.texture.width==941&&canal.texture.height==1672,
                    "Chapter 3 Home and Journey use the full-size canal painting",ref checks);
                var canalImporter=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(canal));
                var canalAndroid=canalImporter.GetPlatformTextureSettings("Android");
                Check(canalAndroid.overridden&&canalAndroid.maxTextureSize>=canal.texture.height&&
                    canalAndroid.format==TextureImporterFormat.RGB24&&!canalImporter.mipmapEnabled,
                    "Android preserves the canal painting at full size without block compression",ref checks);
                var settings=AssetDatabase.LoadAssetAtPath<GameplaySettingsAssets>(
                    "Assets/HeartOfTheRain/App/Settings/GameplaySettingsAssets.asset");
                var victory=Resources.Load<M68CelebrationAssets>("M68_RuntimeAssets");
                Check(settings&&victory,"Gameplay audio and celebration assets",ref checks);
                CheckAudio(settings.MenuMusic,"Home_Music",AudioClipLoadType.Streaming,ref checks);
                CheckAudio(settings.reviewMusic,"Gameplay_Music",AudioClipLoadType.Streaming,ref checks);
                CheckAudio(victory.sound,"Level_Complete",AudioClipLoadType.DecompressOnLoad,ref checks);
                var chapterOne=home.Find("Chapter01_GoldenHeart");
                Check(chapterOne&&chapterOne.texture.width==720&&chapterOne.texture.height==1280&&
                    first.Find("Chapter01_GoldenHeart")==chapterOne&&journey.Find("Chapter01_GoldenHeart")==chapterOne&&
                    first.Find("Chapter01_GoldenHeart")!=home.chapterBackground&&
                    first.Find("Chapter02_GoldenHeart")==home.chapterTwoBackground,
                    "First-run and Journey retain their approved chapter art",ref checks);
                var catalog=JsonUtility.FromJson<JourneyCatalog>(journey.catalog.text);
                Check(catalog.chapters.Length==100,"Story chapter count preserved",ref checks);
                for(int chapter=1;chapter<=100;chapter++)
                {
                    var entry=catalog.chapters[chapter-1];
                    Check(entry.number==chapter&&entry.sourcePage==5+2*(chapter-1),"PDF chapter/page mapping "+chapter,ref checks);
                    Check(!string.IsNullOrWhiteSpace(entry.title)&&!string.IsNullOrWhiteSpace(entry.opening)&&!string.IsNullOrWhiteSpace(entry.ending),"Missing manuscript story "+chapter,ref checks);
                    Check(!string.IsNullOrWhiteSpace(entry.russianTitle)&&!string.IsNullOrWhiteSpace(entry.russianOpening)&&
                        !string.IsNullOrWhiteSpace(entry.russianEnding)&&Regex.IsMatch(entry.russianOpening+entry.russianEnding,@"[\u0400-\u04FF]"),
                        "Missing Russian manuscript story "+chapter,ref checks);
                    Check(!Regex.IsMatch(entry.opening+entry.ending,@"Ivan|Ancient Moscow|[\uAC00-\uD7A3]"),"Old story or Korean extraction in chapter "+chapter,ref checks);
                }
                Check(catalog.chapters[0].art=="Chapter01_GoldenHeart"&&catalog.chapters[1].art=="Chapter02_GoldenHeart","Story art identifiers",ref checks);
                foreach(int locale in new[]{0,1,2,3,4})
                {
                    GameLocale.Select(locale);
                    for(int chapter=1;chapter<=100;chapter++)
                    {
                        var source=catalog.chapters[chapter-1];
                        string title=StoryLocale.Title(source),opening=StoryLocale.Opening(source),ending=StoryLocale.Ending(source);
                        Check(!string.IsNullOrWhiteSpace(title)&&!string.IsNullOrWhiteSpace(opening)&&!string.IsNullOrWhiteSpace(ending),"Missing localized chapter "+chapter+" locale "+locale,ref checks);
                        Check(!opening.Contains("Ivan")&&!opening.Contains("Moscow")&&!ending.Contains("Ivan")&&!ending.Contains("Moscow"),"Legacy story leaked in chapter "+chapter+" locale "+locale,ref checks);
                        if(locale==4)Check(title==source.russianTitle&&opening==source.russianOpening&&ending==source.russianEnding,
                            "Russian text follows the approved manuscript for Chapter "+chapter,ref checks);
                        else if(locale==0||chapter>3)Check(title==source.title&&opening==source.opening&&ending==source.ending,
                            "English source is selected for Chapter "+chapter+" locale "+locale,ref checks);
                        else if(chapter==3)Check(title!=source.title&&opening!=source.opening&&ending!=source.ending,
                            "Chapter 3 has a localized title and both story beats in locale "+locale,ref checks);
                    }
                }
                var scene=EditorSceneManager.OpenScene(LaunchPage.ScenePath);
                var launch=UnityEngine.Object.FindFirstObjectByType<LaunchPage>();
                var logoEnglish=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/HeartOfTheRain/App/Launch/Art/GoldenHeart_Logo.png");
                var logoRussian=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/HeartOfTheRain/App/Launch/Art/GoldenHeart_Logo_RU.png");
                Check(scene.IsValid()&&launch&&launch.keyArt==loading&&launch.logoRussian==logoRussian,"Launch scene artwork and active Russian logo",ref checks);
                Check(logoEnglish&&logoRussian&&logoEnglish.width==1280&&logoEnglish.height==640&&logoRussian.width==1280&&logoRussian.height==640,"Localized logo dimensions",ref checks);
                foreach(var size in new[]{new Vector2(360,640),new Vector2(390,844)})
                {
                    var frame=LaunchLayout.Build(size.x,size.y,new Rect(0,24,size.x,size.y-48));
                    Check(frame.logo.yMin>frame.track.yMax,"Launch logo/loading geometry "+size,ref checks);
                    Check(frame.logo.xMin>=0&&frame.logo.xMax<=size.x,"Launch logo safe width "+size,ref checks);
                }
            }
            catch(Exception e){error=e.ToString();}
            finally
            {
                GameLocale.Select(previousLocale);
                var report=new Report{status=error==null?"PASS":"FAIL",unity=Application.unityVersion,checks=checks,errors=error==null?Array.Empty<string>():new[]{error}};
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
                File.WriteAllText(output,JsonUtility.ToJson(report,true));
                Debug.Log("Golden Heart narrative review "+report.status+" checks="+checks+(error==null?"":" error="+error));
                EditorApplication.Exit(error==null?0:1);
            }
        }
    }
}
#endif
