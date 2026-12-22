using System;using UnityEngine;using HeartOfTheRain.M46;
namespace HeartOfTheRain.M47 {
 [Serializable] public class UISpriteBinding {public string id;public Sprite sprite;}
 [Serializable] public class AudioBinding {public string id;public AudioClip clip;}
 [CreateAssetMenu(menuName="Heart of the Rain/Gameplay UI assets")]
 public sealed class GameplayUIAssets:ScriptableObject {
  public M46Assets boards;public UISpriteBinding[] sprites;public AudioBinding[] sounds;public Font regular,bold;public Shader bodyShader;
  public Shader boardSurfaceShader,headerChromeShader,footerControlsShader;
  public Shader backdropShader;
  public Material toolOfferCloseMaterial;
  public HeartOfTheRain.Branding.Fonts.OptionFFontRoles fontRoles;
  public Sprite Get(string key){if(CoopArt.Has(key))return CoopArt.Get(key);if(ChapterNineArtwork.Has(key))return ChapterNineArtwork.Get(key);if(StormBellArtwork.Has(key))return StormBellArtwork.Get(key);if(ChapterSevenArtwork.Has(key))return ChapterSevenArtwork.Get(key);if(LinenSproutArtwork.Has(key))return LinenSproutArtwork.Get(key);if(ChapterFourArtwork.Has(key))return ChapterFourArtwork.Get(key);if(ChapterFiveArtwork.Has(key))return ChapterFiveArtwork.Get(key);if(M46AtlasBank.ChapterThreeArt(key))return M46AtlasBank.ChapterThreeSprite(key);if(key=="cistern_2")return M46AtlasBank.CisternGoalSprite();if(key!=null&&(key=="millcart_1"||key=="ironseal_1"||key=="armadillo_1"||key=="knight_1"||key.StartsWith("turtle_",StringComparison.Ordinal)||key.StartsWith("pumpkin_",StringComparison.Ordinal)||key.StartsWith("sword",StringComparison.Ordinal)||key.StartsWith("camera_",StringComparison.Ordinal)||key.StartsWith("syrupbottle_",StringComparison.Ordinal)))return M46AtlasBank.ChapterTwoGoalSprite(key);var b=Array.Find(sprites,v=>v.id==key);return b==null?null:b.sprite;}
  public AudioClip Sound(string key){var b=Array.Find(sounds,v=>v.id==key);return b==null?null:b.clip;}
 }
}
