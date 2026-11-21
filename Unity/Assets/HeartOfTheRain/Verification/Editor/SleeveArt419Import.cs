#if UNITY_EDITOR
using System;using UnityEditor;using UnityEngine;
namespace HeartOfTheRain.Verification {
 public static class SleeveArt419Import {
  public static void Configure(){One("Sleeve",4096);One("Shard",512);}
  static void One(string name,int maximum){string path="Assets/HeartOfTheRain/Gameplay/Art/Review419/Resources/HOTR_Sleeve419/"+name+".png";var i=AssetImporter.GetAtPath(path) as TextureImporter;if(!i)throw new InvalidOperationException("Casing texture importer missing: "+name);if(i.textureType==TextureImporterType.Default&&i.maxTextureSize==maximum&&i.textureCompression==TextureImporterCompression.Uncompressed&&!i.mipmapEnabled&&i.alphaIsTransparency&&!i.isReadable&&i.npotScale==TextureImporterNPOTScale.None&&i.wrapMode==TextureWrapMode.Clamp&&i.filterMode==FilterMode.Bilinear)return;i.textureType=TextureImporterType.Default;i.maxTextureSize=maximum;i.textureCompression=TextureImporterCompression.Uncompressed;i.mipmapEnabled=false;i.alphaSource=TextureImporterAlphaSource.FromInput;i.alphaIsTransparency=true;i.isReadable=false;i.wrapMode=TextureWrapMode.Clamp;i.filterMode=FilterMode.Bilinear;i.npotScale=TextureImporterNPOTScale.None;i.SaveAndReimport();}
 }
}
#endif