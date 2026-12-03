using System;
using System.Collections.Generic;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEngine;

namespace HeartOfTheRain.M47 {
    // The bed is one joined region, not a grid of padded flower cut-outs.
    // Its visible cells come from the timed presentation, never the settled model.
    public sealed class ConnectedGrassBed413 : IDisposable {
        readonly struct BedPose {
            public readonly Color Color;
            public readonly bool Flowers;

            public BedPose(DrawSprite draw) {
                Color=new Color(draw.red,draw.green,draw.blue,draw.alpha);
                Flowers=draw.key=="flowerBed447";
            }

            public bool Matches(BedPose other)=>Flowers==other.Flowers&&Color.Equals(other.Color);
        }
        static readonly Vector2[] Quad={Vector2.zero,Vector2.right,Vector2.one,Vector2.up};readonly int columns,rows;readonly bool flowerStages447;
        readonly HashSet<int> active,cells=new HashSet<int>();
        Dictionary<int,BedPose> poses,uploadedPoses;
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>(),textureUV=new List<Vector2>();
        readonly List<Vector4> edges=new List<Vector4>(),corners=new List<Vector4>();
        readonly List<Color> colors=new List<Color>();
        readonly List<int> triangles=new List<int>();
        readonly List<int> flowerTriangles447=new List<int>();
        readonly GameObject node;readonly Mesh mesh;readonly Material material,flowerMaterial447;readonly Sprite icon;
        bool disposed,meshBuilt;
        public int VisibleCells=>cells.Count;
        public int FlowerCells447 {get;private set;}
        public Texture2D FlowerTexture447=>flowerMaterial447?flowerMaterial447.mainTexture as Texture2D:null;
        public Mesh Mesh=>mesh;
        public Sprite Icon=>icon;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public int VerificationMeshUploads {get;private set;}
#endif
        public static bool EnabledFor(LevelData level)=>level!=null&&(
            level.chapterTwoReferenceVersion==1&&level.UsesReferenceCampaign&&level.obstacles.Any(piece=>piece.family=="violet")||
            level.FloorRevealedByEmerald||level.globalLevel==43&&level.eggBedTransportVersion455==1||
            level.globalLevel==37&&level.emeraldVisualVersion449==1||level.globalLevel>=7&&level.globalLevel<=9||
            level.globalLevel==14&&level.emeraldSleeveLayers==2||level.globalLevel==18||
            StartsWithFlowers(level)||level.globalLevel==27&&level.ghostReleaseLimitPerTurn==-1||
            level.globalLevel==20||(level.globalLevel==23||level.globalLevel==25)&&level.cabinetColorVersion==1);
        public static bool StartsWithFlowers(LevelData level)=>level.flowerGrassBeds||level.globalLevel==35&&level.guardianSealVersion442==1;
        internal static Sprite CreateGoalIcon(LevelData level){
            bool flowers=StartsWithFlowers(level)&&!level.obstacles.Any(piece=>piece.family=="violet"&&piece.hp==1);
            var texture=Resources.Load<Texture2D>(flowers?"HOTR_Flowers447/Flowers":"HOTR_Grass413/Icon");
            if(!texture)throw new InvalidOperationException("Grass-bed objective icon missing");
            var rect=flowers?new Rect(texture.width*.25f,texture.height*.25f,texture.width*.5f,texture.height*.5f):
                new Rect(0,0,texture.width,texture.height);
            var sprite=Sprite.Create(texture,rect,new Vector2(.5f,.5f),rect.width,0,SpriteMeshType.FullRect);
            sprite.name=flowers?"Flowers then grass objective":"Grass-green bed objective";
            return sprite;
        }
        public ConnectedGrassBed413(LevelData level,Transform parent){
            if(!EnabledFor(level)||!parent)throw new ArgumentException("Reviewed bed level and parent required");
            columns=level.columns;rows=level.rows;flowerStages447=StartsWithFlowers(level);active=new HashSet<int>(level.activeCells.Select(c=>c.y*columns+c.x));
            poses=new Dictionary<int,BedPose>(active.Count);
            uploadedPoses=new Dictionary<int,BedPose>(active.Count);
            var texture=Resources.Load<Texture2D>("HOTR_Grass413/Bed");var shader=Resources.Load<Shader>("HOTR_Grass413/ConnectedGrass413");
            if(!texture||!shader)throw new InvalidOperationException("Grass-bed artwork/shader missing");
            material=new Material(shader){name="Connected grass-green bed",hideFlags=HideFlags.HideAndDontSave};material.mainTexture=texture;
            icon=CreateGoalIcon(level);
            if(flowerStages447){
                var flowers=Resources.Load<Texture2D>("HOTR_Flowers447/Flowers");
                if(!flowers)throw new InvalidOperationException("Flower-bed artwork missing");
                flowerMaterial447=new Material(shader){name="Joined violet flowers above grass",hideFlags=HideFlags.HideAndDontSave};flowerMaterial447.mainTexture=flowers;
            }
            mesh=new Mesh{name="Joined grass-bed cells",hideFlags=HideFlags.HideAndDontSave};mesh.MarkDynamic();
            node=new GameObject("Connected grass bed 413");node.transform.SetParent(parent,false);node.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=node.AddComponent<MeshRenderer>();renderer.sharedMaterials=flowerStages447?new[]{material,flowerMaterial447}:new[]{material};renderer.sortingOrder=10;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
        }
        bool Has(int x,int y)=>x>=0&&x<columns&&y>=0&&y<rows&&cells.Contains(y*columns+x);
        bool PosesChanged(){
            if(!meshBuilt||poses.Count!=uploadedPoses.Count)return true;
            foreach(var pose in poses)
                if(!uploadedPoses.TryGetValue(pose.Key,out var previous)||!pose.Value.Matches(previous))return true;
            return false;
        }
        public void SetPoses(IEnumerable<DrawSprite> draws){
            if(disposed)throw new ObjectDisposedException(nameof(ConnectedGrassBed413));
            cells.Clear();poses.Clear();FlowerCells447=0;
            foreach(var d in draws){
                if(d.bank!="body"||(d.key!="violet_1"&&!(flowerStages447&&d.key=="flowerBed447"))||d.order!=10||!(d.alpha>0))continue;
                int x=Mathf.RoundToInt(d.x),y=Mathf.RoundToInt(d.y),key=y*columns+x;
                if(x<0||x>=columns||y<0||y>=rows||!active.Contains(key)||Mathf.Abs(d.x-x)>.001f||Mathf.Abs(d.y-y)>.001f)
                    throw new InvalidOperationException("Bed pose outside its cell");
                cells.Add(key);
                var pose=new BedPose(d);
                poses[key]=pose;
                if(pose.Flowers)FlowerCells447++;
            }
            // The presentation reuses and mutates DrawSprite objects. Compare
            // captured values so tint pulses and stage changes are still visible.
            if(!PosesChanged())return;
            vertices.Clear();uv.Clear();textureUV.Clear();edges.Clear();corners.Clear();colors.Clear();triangles.Clear();flowerTriangles447.Clear();
            foreach(int key in cells){int x=key%columns,y=key/columns;bool n=Has(x,y+1),e=Has(x+1,y),s=Has(x,y-1),w=Has(x-1,y);
                var edge=new Vector4(n?0:1,e?0:1,s?0:1,w?0:1);var corner=new Vector4(n&&e&&!Has(x+1,y+1)?1:0,e&&s&&!Has(x+1,y-1)?1:0,s&&w&&!Has(x-1,y-1)?1:0,w&&n&&!Has(x-1,y+1)?1:0);
                float cx=x-(columns-1)*.5f,cy=y-(rows-1)*.5f;int first=vertices.Count;var pose=poses[key];
                foreach(var p in Quad){vertices.Add(new Vector3(cx+p.x-.5f,cy+p.y-.5f));uv.Add(p);textureUV.Add(new Vector2((x+p.x)*.5f,(y+p.y)*.5f));edges.Add(edge);corners.Add(corner);colors.Add(pose.Color);}
                var indices=pose.Flowers?flowerTriangles447:triangles;indices.Add(first);indices.Add(first+1);indices.Add(first+2);indices.Add(first);indices.Add(first+2);indices.Add(first+3);
            }
            mesh.Clear();mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetUVs(1,edges);mesh.SetUVs(2,corners);mesh.SetUVs(3,textureUV);mesh.SetColors(colors);mesh.subMeshCount=flowerStages447?2:1;mesh.SetTriangles(triangles,0,false);if(flowerStages447)mesh.SetTriangles(flowerTriangles447,1,false);mesh.bounds=new Bounds(Vector3.zero,new Vector3(columns,rows,1));
            var spare=uploadedPoses;
            uploadedPoses=poses;
            poses=spare;
            meshBuilt=true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            VerificationMeshUploads++;
#endif
        }
        static void Destroy(UnityEngine.Object value){if(!value)return;if(Application.isPlaying)UnityEngine.Object.Destroy(value);else UnityEngine.Object.DestroyImmediate(value);}
        public void Dispose(){if(disposed)return;disposed=true;Destroy(node);Destroy(mesh);Destroy(material);Destroy(flowerMaterial447);Destroy(icon);}
    }
}
