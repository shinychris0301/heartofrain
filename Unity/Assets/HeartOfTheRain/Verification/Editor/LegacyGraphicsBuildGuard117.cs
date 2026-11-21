#if UNITY_EDITOR
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using HeartOfTheRain.App.Profile;
namespace HeartOfTheRain.Verification {
 // Protect historical checkpoint rendering before packaging; this reads only
 // source files at build time and does not add any player-frame readback.
 public sealed class LegacyGraphicsBuildGuard117:IPreprocessBuildWithReport {
  [Serializable] sealed class Manifest {public LegacyLevelGraphics117[] entries;}
  public int callbackOrder=>-18000;
  public void OnPreprocessBuild(BuildReport report)=>Validate(File.ReadAllBytes);
  public static void Validate(Func<string,byte[]> read){
   try{
    if(read==null)throw new InvalidOperationException("Missing reader");
    var manifest=JsonUtility.FromJson<Manifest>(Encoding.UTF8.GetString(read("Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels117/Graphics.json")));
    if(manifest==null||manifest.entries==null||manifest.entries.Length!=50)throw new InvalidOperationException("Legacy graphics manifest is invalid");
    string Hash(byte[] bytes){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
    for(int i=0;i<50;i++){
     int n=i+1;var e=manifest.entries[i];
     if(e==null||e.level!=n||e.width<1||e.height<1||e.surface==e.mask||!Regex.IsMatch(e.surface??"",@"\AM48Textures/[0-9a-f]{32}\z")||!Regex.IsMatch(e.mask??"",@"\AM48Textures/[0-9a-f]{32}\z"))throw new InvalidOperationException("Invalid original graphics binding L"+n);
     string level="Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels117/C01_L"+n.ToString("D3")+".json";
     string surface="Assets/HeartOfTheRain/M48/Resources/"+e.surface+".png",mask="Assets/HeartOfTheRain/M48/Resources/"+e.mask+".png";
     if(Hash(read(level))!=e.config||Hash(read(surface))!=e.surfaceSHA256||Hash(read(mask))!=e.maskSHA256)throw new InvalidOperationException("Legacy board source or graphics hash mismatch L"+n);
    }
    foreach(var retained in new[]{new{folder="HOTR_LegacyLevels245",level=1},new{folder="HOTR_LegacyLevels249",level=2},new{folder="HOTR_LegacyLevels251",level=3},new{folder="HOTR_LegacyLevels265",level=4},new{folder="HOTR_LegacyLevels265",level=7},new{folder="HOTR_LegacyLevels267",level=5},new{folder="HOTR_LegacyLevels268",level=6},new{folder="HOTR_LegacyLevels277",level=8},new{folder="HOTR_LegacyLevels278",level=9},new{folder="HOTR_LegacyLevels280",level=10},new{folder="HOTR_LegacyLevels281",level=11},new{folder="HOTR_LegacyLevels282",level=12},new{folder="HOTR_LegacyLevels283",level=13},new{folder="HOTR_LegacyLevels292",level=14},new{folder="HOTR_LegacyLevels321",level=15},new{folder="HOTR_LegacyLevels323",level=17},new{folder="HOTR_LegacyLevels340",level=28},new{folder="HOTR_LegacyLevels341",level=29},new{folder="HOTR_LegacyLevels342",level=30}}){
     string root="Assets/HeartOfTheRain/Resources/"+retained.folder+"/";
     var prior=JsonUtility.FromJson<Manifest>(Encoding.UTF8.GetString(read(root+"Graphics.json")));
     int expected=retained.folder=="HOTR_LegacyLevels265"?2:1;
     if(prior==null||prior.entries==null||prior.entries.Length!=expected)throw new InvalidOperationException("Retained graphics manifest is invalid: "+retained.folder);
     var e=prior.entries[retained.level==7?1:0];
     if(e==null||e.level!=retained.level||e.width!=((retained.level>=31&&retained.level<=35)?606:retained.level>=20?734:606)||e.height!=(retained.level>=11?734:606)||e.surface==e.mask||
        !Regex.IsMatch(e.surface??"",@"\AM48Textures/[0-9a-f]{32}\z")||!Regex.IsMatch(e.mask??"",@"\AM48Textures/[0-9a-f]{32}\z"))
         throw new InvalidOperationException("Retained graphics binding is invalid: "+retained.folder);
     if(Hash(read(root+"C01_L"+retained.level.ToString("D3")+".json"))!=e.config||
        Hash(read("Assets/HeartOfTheRain/M48/Resources/"+e.surface+".png"))!=e.surfaceSHA256||
        Hash(read("Assets/HeartOfTheRain/M48/Resources/"+e.mask+".png"))!=e.maskSHA256)
         throw new InvalidOperationException("Retained board source or graphics hash mismatch: "+retained.folder);
    }
    foreach(var retained in new[]{new{folder="HOTR_LegacyLevels356",level=41},new{folder="HOTR_LegacyLevels358",level=42},new{folder="HOTR_LegacyLevels359",level=43},new{folder="HOTR_LegacyLevels360",level=44},new{folder="HOTR_LegacyLevels361",level=45},new{folder="HOTR_LegacyLevels362",level=46},new{folder="HOTR_LegacyLevels363",level=47},new{folder="HOTR_LegacyLevels364",level=48},new{folder="HOTR_LegacyLevels365",level=49},new{folder="HOTR_LegacyLevels368",level=50}}){
     string root="Assets/HeartOfTheRain/Resources/"+retained.folder+"/";
     var prior=JsonUtility.FromJson<Manifest>(Encoding.UTF8.GetString(read(root+"Graphics.json")));
     if(prior==null||prior.entries==null||prior.entries.Length!=1)throw new InvalidOperationException("Retained graphics manifest is invalid: "+retained.folder);
     var e=prior.entries[0];
     if(e==null||e.level!=retained.level||e.width!=606||e.height!=606||e.surface==e.mask||
        !Regex.IsMatch(e.surface??"",@"\AM48Textures/Live293_C01_L0(41|42|43|44|45|46|47|48|49|50)_Surface\z")||
        !Regex.IsMatch(e.mask??"",@"\AM48Textures/Live293_C01_L0(41|42|43|44|45|46|47|48|49|50)_AlphaMask\z"))
         throw new InvalidOperationException("Retained graphics binding is invalid: "+retained.folder);
     if(Hash(read(root+"C01_L"+retained.level.ToString("D3")+".json"))!=e.config||
        Hash(read("Assets/HeartOfTheRain/M48/Resources/"+e.surface+".png"))!=e.surfaceSHA256||
        Hash(read("Assets/HeartOfTheRain/M48/Resources/"+e.mask+".png"))!=e.maskSHA256)
         throw new InvalidOperationException("Retained board source or graphics hash mismatch: "+retained.folder);
    }
   }catch(Exception e){throw new BuildFailedException("Legacy board graphics validation failed: "+e.Message);}
  }
 }
}
#endif
