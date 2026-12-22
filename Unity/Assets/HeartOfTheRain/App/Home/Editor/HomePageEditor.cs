#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace HeartOfTheRain.App.Home.Editor
{
    public static class HomePageEditor
    {
        private const string Root = "Assets/HeartOfTheRain/App/Home";
        private static readonly string[] NavigationSprites = { "Nav_Active", "R3_Dock", "R3_Journey", "R3_Leaderboard", "R3_Home", "R3_Teams", "R3_Shop" };
        [MenuItem("Heart of the Rain/App/M55/Open Home Review")]
        public static void OpenReview()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(Root + "/Scenes/M55_Home_Review.unity");
        }
        [MenuItem("Heart of the Rain/App/M55/Refresh Home Asset Bindings")]
        public static void RefreshBindings()
        {
            var asset = AssetDatabase.LoadAssetAtPath<HomePageAssets>(Root + "/HomePageAssets.asset");
            if (asset == null) { asset = ScriptableObject.CreateInstance<HomePageAssets>(); AssetDatabase.CreateAsset(asset,Root+"/HomePageAssets.asset"); }
            asset.layout = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Data/Home_Layout.json");
            asset.previewState = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Data/Home_Preview_State.json");
            asset.boldFont = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/HomeRounded-Black.ttf");
            asset.regularFont = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/HomeRounded-ExtraBold.ttf");
            asset.sprites = AssetDatabase.FindAssets("t:Sprite", new[]{Root+"/Art"}).Select(g => AssetDatabase.GUIDToAssetPath(g)).Distinct().Where(p=>System.IO.Path.GetFileName(p).StartsWith("R4_")||System.IO.Path.GetFileName(p).StartsWith("Chapter01_")||System.IO.Path.GetFileName(p)=="R3_Header.png"||NavigationSprites.Contains(System.IO.Path.GetFileNameWithoutExtension(p))).OrderBy(p=>p).Select(p => new HomeSprite { id=System.IO.Path.GetFileNameWithoutExtension(p), sprite=AssetDatabase.LoadAssetAtPath<Sprite>(p) }).ToArray();
            // Home needs a taller composition than the shared Journey/story image.
            asset.chapterBackground = AssetDatabase.LoadAssetAtPath<Sprite>(
                Root + "/Art/HomeChapter01_Portrait.png");
            asset.chapterTwoBackground = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/HeartOfTheRain/App/Journey/Art/Chapter02_GoldenHeart.png");
            asset.chapterThreeBackground = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/HeartOfTheRain/Resources/GoldenHeart/ChapterIllustrations/Chapter003.jpg");
            asset.chapterFourBackground = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/HeartOfTheRain/Resources/GoldenHeart/ChapterIllustrations/Chapter004.jpg");
            asset.chapterSixBackground = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/HeartOfTheRain/Resources/GoldenHeart/ChapterIllustrations/Chapter006.jpg");
            asset.chapterSevenBackground = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/HeartOfTheRain/Resources/GoldenHeart/ChapterIllustrations/Chapter007.jpg");
            asset.chapterEightBackground = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/HeartOfTheRain/Resources/GoldenHeart/ChapterIllustrations/Chapter008.jpg");
            asset.chapterNineBackground = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/HeartOfTheRain/Resources/GoldenHeart/ChapterIllustrations/Chapter009.jpg");
            asset.chapterTenBackground = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/HeartOfTheRain/Resources/GoldenHeart/ChapterIllustrations/Chapter010.jpg");
            asset.chapterElevenBackground = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/HeartOfTheRain/Resources/GoldenHeart/ChapterIllustrations/Chapter011.png");
            asset.chapterFiveBackground = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/HeartOfTheRain/Resources/GoldenHeart/ChapterIllustrations/Chapter005.jpg");
            EditorUtility.SetDirty(asset); AssetDatabase.SaveAssets();
            Selection.activeObject = asset;
        }
    }
}
#endif
