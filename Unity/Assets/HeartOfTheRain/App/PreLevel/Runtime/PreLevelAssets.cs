using System;
using System.Collections.Generic;
using UnityEngine;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
namespace HeartOfTheRain.App.PreLevel
{
    [CreateAssetMenu(menuName="Heart of the Rain/App/Pre-level assets")]
    public sealed class PreLevelAssets:ScriptableObject
    {
        public HomePageAssets home;public GameplayUIAssets gameplay;
        public HomeSprite[] sprites;public Sprite retryLifeIcon;
        public AudioClip startGameplaySound, boosterSelectSound;
        [Tooltip("Review stock: Rocket, Bomb, Rainbow Orb, Golden Seeker. Connect production inventory before release.")]
        public int[] initialStock={5,5,3,2};
        [Tooltip("First-clear reward values shared with M66. Balances remain local review state until a production save service is connected.")]
        public int rewardCoins=50,rewardStars=1;
        public Sprite GoalSprite(LevelData level,string family,List<UnityEngine.Object> owned)
        {
            if(level!=null)
            {
                if (family == "millcart" && level.UsesTurtleRoll)
                    return M46AtlasBank.ChapterTwoGoalSprite("turtle_1");
                if (family == "millcart" && level.chapterTwoReferenceVersion == 1)
                    return M46AtlasBank.ChapterTwoGoalSprite("armadillo_1");
                if (family == "ironseal" && level.chapterTwoReferenceVersion == 1)
                    return M46AtlasBank.ChapterTwoGoalSprite("knight_1");
                if(family=="floor")return CoveredFloorVisual255.LoadTile(level,owned);
                if(family=="laser"&&level.guardianSealVersion442==1)return M46AtlasBank.GuardianGoalSprite();
                Sprite variant=null;
                if(family=="violet"&&ConnectedGrassBed413.EnabledFor(level))variant=ConnectedGrassBed413.CreateGoalIcon(level);
                if(family=="emerald"&&EmeraldColumnVisual417.UsesGoalIcon(level))variant=EmeraldColumnVisual417.CreateGoalIcon();
                if(variant){owned.Add(variant);return variant;}
            }
            string id=GameplayHUD.GoalSprite(family);
            var sprite=gameplay?gameplay.Get(id):null;
            return sprite?sprite:Find(id);
        }
        public Sprite Find(string key)
        {
            if(key=="LivesHeart"||key=="LivesClock"){var lives=HomeLivesAssets.Load();return !lives?null:key=="LivesHeart"?lives.heart:lives.clock;}
            if(key=="RetryLife")return retryLifeIcon;
            var own=sprites==null?null:Array.Find(sprites,s=>s.id==key);
            if(own!=null)return own.sprite;
            var shared=home==null||home.sprites==null?null:Array.Find(home.sprites,s=>s.id==key);
            if(shared!=null)return shared.sprite;
            return gameplay==null?null:gameplay.Get(key);
        }
    }
}
