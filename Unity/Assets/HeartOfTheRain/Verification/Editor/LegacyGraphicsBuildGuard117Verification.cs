#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using HeartOfTheRain.App.Profile;
namespace HeartOfTheRain.Verification {
 public static class LegacyGraphicsBuildGuard117Verification {
  [Serializable] sealed class Manifest {public LegacyLevelGraphics117[] entries;}
  [Serializable] sealed class Report {public string status,error="",scope="Actual Editor build preprocessor and injected file-reader failures; no player build or device test.";public int checks;}
  public static void Run(){
   var r=new Report();void Check(bool value,string name){r.checks++;if(!value)throw new Exception(name);}
   void Reject(Func<string,byte[]> read,string name){bool refused=false;try{LegacyGraphicsBuildGuard117.Validate(read);}catch(BuildFailedException){refused=true;}Check(refused,name);}
   try{
    new LegacyGraphicsBuildGuard117().OnPreprocessBuild(null);Check(true,"Actual build preprocessor accepts the original assets");
    var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText("Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels117/Graphics.json"));var entry=manifest.entries[49];
    string[] paths={"Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels117/C01_L050.json","Assets/HeartOfTheRain/M48/Resources/"+entry.surface+".png","Assets/HeartOfTheRain/M48/Resources/"+entry.mask+".png"};
    foreach(string target in paths){Reject(path=>{var b=File.ReadAllBytes(path);if(path==target)b[b.Length/2]^=1;return b;},"Corrupt source fails closed: "+target);}
    Reject(path=>path==paths[2]?throw new FileNotFoundException():File.ReadAllBytes(path),"Missing mask fails closed");
    entry.config=new string('0',64);byte[] changed=Encoding.UTF8.GetBytes(JsonUtility.ToJson(manifest));
    Reject(path=>path.EndsWith("HOTR_LegacyLevels117/Graphics.json",StringComparison.Ordinal)?changed:File.ReadAllBytes(path),"Mismatched config binding fails closed");
    foreach(int level in new[]{16,18,19,31,32,33,34,35}){
     string target="Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels117/C01_L"+level.ToString("D3")+".json";
     Reject(path=>{var bytes=File.ReadAllBytes(path);if(path==target)bytes[bytes.Length/2]^=1;return bytes;},"Corrupt canonical legacy level fails closed L"+level);
    }
    foreach(var retained in new[]{new{folder="HOTR_LegacyLevels245",level=1},new{folder="HOTR_LegacyLevels249",level=2},new{folder="HOTR_LegacyLevels251",level=3},new{folder="HOTR_LegacyLevels265",level=4},new{folder="HOTR_LegacyLevels265",level=7},new{folder="HOTR_LegacyLevels267",level=5},new{folder="HOTR_LegacyLevels268",level=6},new{folder="HOTR_LegacyLevels277",level=8},new{folder="HOTR_LegacyLevels278",level=9},new{folder="HOTR_LegacyLevels280",level=10},new{folder="HOTR_LegacyLevels281",level=11},new{folder="HOTR_LegacyLevels282",level=12},new{folder="HOTR_LegacyLevels283",level=13},new{folder="HOTR_LegacyLevels292",level=14},new{folder="HOTR_LegacyLevels321",level=15},new{folder="HOTR_LegacyLevels323",level=17},new{folder="HOTR_LegacyLevels340",level=28},new{folder="HOTR_LegacyLevels341",level=29},new{folder="HOTR_LegacyLevels342",level=30}}){
     string target="Assets/HeartOfTheRain/Resources/"+retained.folder+"/C01_L"+retained.level.ToString("D3")+".json";
     Reject(path=>{var bytes=File.ReadAllBytes(path);if(path==target)bytes[bytes.Length/2]^=1;return bytes;},"Corrupt retained level fails closed: "+retained.folder);
     string manifestPath="Assets/HeartOfTheRain/Resources/"+retained.folder+"/Graphics.json";
     Reject(path=>path==manifestPath?throw new FileNotFoundException():File.ReadAllBytes(path),"Missing retained graphics manifest fails closed: "+retained.folder);
    }
    r.status="PASS_LEGACY_GRAPHICS_BUILD_GUARD117";
   }catch(Exception e){r.status="FAIL_LEGACY_GRAPHICS_BUILD_GUARD117";r.error=e.ToString();}
   string output=Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_GRAPHICS_GUARD117_OUTPUT")??"../Verification/Evidence/Review117/GraphicsGuard");Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"GraphicsGuard117.json"),JsonUtility.ToJson(r,true));EditorApplication.Exit(r.status=="PASS_LEGACY_GRAPHICS_BUILD_GUARD117"?0:1);
  }
 }
}
#endif
