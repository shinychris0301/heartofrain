#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;

namespace HeartOfTheRain.Verification {
    public static class GameplayArtR2Verification {
        [Serializable] sealed class Report { public string status,error; public int checks; public string[] paths; }
        static readonly string[] TileNames={"Tile_Lantern","Tile_Leaf","Tile_Heart","Tile_Amethyst","Tile_Sun","Tile_WaterDrop"};
        static readonly int[] PowerAtlases={9,10,19,29,40,6};
        static readonly int[] PowerIds={4,5,7,11,16,21};
        public static void Run() {
            var report=new Report();M46AtlasBank bank=null;
            var output=Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_GAMEPLAY_R2_OUTPUT")??"../Verification/Evidence/GameplayArtR2");
            Directory.CreateDirectory(output);
            void Check(bool condition,string message){report.checks++;if(!condition)throw new Exception(message);}
            try {
                var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
                Check(ui!=null&&ui.boards!=null,"Live gameplay assets");
                bank=new M46AtlasBank(ui.boards);
                for(int i=0;i<TileNames.Length;i++){
                    var body=ui.boards.bodies.Single(b=>b.key=="tile"+i);
                    Check(body.resource=="HOTR_GameplayR2/Tiles/"+TileNames[i],"Tile color binding "+i);
                    Check(body.canvasCells>1f&&body.canvasCells<1.35f,"Tile scale remains bounded "+i);
                }
                foreach(var body in ui.boards.bodies.Where(b=>b.resource!=null&&b.resource.StartsWith("HOTR_GameplayR2/",StringComparison.Ordinal))){
                    var path="Assets/HeartOfTheRain/Gameplay/Art/RevisionR2/Resources/"+body.resource+".png";
                    var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    Check(texture!=null,"Imported texture "+body.key);
                    var importer=AssetImporter.GetAtPath(path) as TextureImporter;
                    Check(importer!=null&&importer.textureType==TextureImporterType.Sprite&&importer.mipmapEnabled&&importer.npotScale==TextureImporterNPOTScale.None,"Sprite import "+body.key);
                    Check(Resources.Load<Texture2D>(body.resource)!=null,"Resource loads "+body.key);
                    Check(bank.Get(new DrawSprite{bank="body",key=body.key})!=null,"Runtime sprite "+body.key);
                    if(body.key.StartsWith("tile",StringComparison.Ordinal)||body.key.StartsWith("powerIdle",StringComparison.Ordinal)||body.key.StartsWith("crate_",StringComparison.Ordinal)||body.key.StartsWith("moss_",StringComparison.Ordinal)||body.key.StartsWith("stone_",StringComparison.Ordinal)||body.key.StartsWith("pail_",StringComparison.Ordinal)||body.key.StartsWith("case_",StringComparison.Ordinal)||body.key.StartsWith("gate_",StringComparison.Ordinal)||body.key.StartsWith("pod_",StringComparison.Ordinal)){
                        var raw=new Texture2D(2,2,TextureFormat.RGBA32,false);
                        try{
                            Check(raw.LoadImage(File.ReadAllBytes(path)),"Read artwork "+body.key);
                            var pixels=raw.GetPixels32();float ex=0,ey=0;
                            for(int y=0;y<raw.height;y++)for(int x=0;x<raw.width;x++)if(pixels[y*raw.width+x].a>=32){
                                ex=Mathf.Max(ex,Mathf.Abs((x+.5f)/raw.width-body.pivotX)+.5f/raw.width);
                                ey=Mathf.Max(ey,Mathf.Abs((y+.5f)/raw.height-body.pivotY)+.5f/raw.height);
                            }
                            float displayScale=body.key=="powerIdle11"||body.key=="powerIdle16"?1.4f:1f;
                            float radius=Mathf.Max(ex,ey)*body.canvasCells*displayScale;
                            Check(radius>=.43f&&radius<=.48f,"Visible artwork fills but stays inside cell: "+body.key+" radius="+radius);
                        }finally{UnityEngine.Object.DestroyImmediate(raw);}
                    }
                }
                foreach(int i in Enumerable.Range(0,PowerIds.Length)){
                    var id=PowerIds[i];var atlas=PowerAtlases[i];var key="powerIdle"+id;
                    var resting=ui.boards.bodies.Single(b=>b.key==key);
                    var sprite=bank.Get(new DrawSprite{bank="originalPower",atlas=atlas,key=BoardPresentation.Idle(atlas)});
                    Check(sprite!=null&&sprite.texture==Resources.Load<Texture2D>(ui.boards.powerResources[atlas]),"Original resting power "+id);
                    Check(ui.boards.powerManifests[atlas]!=null,"Authored animation retained "+id);
                }
                report.paths=ui.boards.bodies.Where(b=>b.resource!=null&&b.resource.StartsWith("HOTR_GameplayR2/",StringComparison.Ordinal)).Select(b=>b.resource).ToArray();
                report.status="PASS";
            }catch(Exception e){report.status="FAIL";report.error=e.ToString();Debug.LogException(e);}
            finally {bank?.Dispose();File.WriteAllText(Path.Combine(output,"UnityCheck.json"),JsonUtility.ToJson(report,true));EditorApplication.Exit(report.status=="PASS"?0:1);}
        }
    }
}
#endif
