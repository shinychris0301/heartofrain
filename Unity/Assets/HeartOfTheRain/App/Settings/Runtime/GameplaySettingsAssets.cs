using System;
using UnityEngine;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.PreLevel;
namespace HeartOfTheRain.App.Settings
{
    [CreateAssetMenu(menuName="Heart of the Rain/App/Gameplay settings assets")]
    public sealed class GameplaySettingsAssets:ScriptableObject
    {
        public PreLevelAssets approvedUI; public HomeSprite[] sprites;
        public Material exitButtonMaterial;
        public Material quickControlActive, quickControlMuted, quickControlExit;
        [Tooltip("Background music played during a level.")] public AudioClip reviewMusic;
        public AudioClip menuMusic;
        public AudioClip MenuMusic => menuMusic ? menuMusic : reviewMusic;
        public Sprite Find(string key){var own=Array.Find(sprites,s=>s.id==key);return own!=null?own.sprite:approvedUI.Find(key);}
    }
}
