using System;
using System.Collections.Generic;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEngine;

namespace HeartOfTheRain.M47 {
    // Presentation only. Shared edges are full-width faces; bevels belong only
    // to the region's exposed boundary, including the corners of holes.
    public sealed class ConnectedSoil443 : IDisposable {
        public const float CornerRadius=.06f,RevealSeconds=.22f;
        public static readonly Color FaceTop=new Color32(220,143,73,255),FaceBottom=new Color32(166,96,44,255),Rim=new Color32(244,181,100,255),Edge=new Color32(120,63,29,255);
        static readonly Vector2[] CornerPositions={Vector2.one,Vector2.right,Vector2.zero,Vector2.up};
        readonly int columns,rows;
        readonly HashSet<int> active,covered=new HashSet<int>();
        readonly Dictionary<int,float> reveals=new Dictionary<int,float>();
        readonly List<int> keys=new List<int>(),expired=new List<int>(),triangles=new List<int>();
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<Vector4> edges=new List<Vector4>(),corners=new List<Vector4>();
        readonly List<Color> colors=new List<Color>();
        readonly GameObject node;readonly Mesh mesh;readonly Material material;bool initialized,disposed;
        public int ActiveCellCount=>covered.Count;
        public int RevealingCellCount=>reveals.Count;
        public Mesh Mesh=>mesh;
        public static bool EnabledFor(LevelData level)=>level!=null&&level.soilMode&&level.soilClearVersion443==1;
        public ConnectedSoil443(LevelData level,Transform parent){
            if(!EnabledFor(level)||parent==null)throw new ArgumentException("Connected floor requires a floor level and board parent");
            columns=level.columns;rows=level.rows;active=new HashSet<int>(level.activeCells.Select(c=>c.y*columns+c.x));
            var shader=Resources.Load<Shader>("HOTR_Soil443/ConnectedSoil443");if(!shader)throw new InvalidOperationException("Connected-soil shader missing");
            material=new Material(shader){name="Connected garden soil",hideFlags=HideFlags.HideAndDontSave};material.SetColor("_FaceTop",FaceTop);material.SetColor("_FaceBottom",FaceBottom);material.SetColor("_Rim",Rim);material.SetColor("_Edge",Edge);material.SetFloat("_Rows",rows);material.SetTexture("_SoilTex",Resources.Load<Texture2D>("HOTR_Soil443/Soil_Surface_R2"));
            mesh=new Mesh{name="Joined soil cells",hideFlags=HideFlags.HideAndDontSave};mesh.MarkDynamic();
            node=new GameObject("Connected soil region");node.transform.SetParent(parent,false);node.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=node.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.sortingOrder=2;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
        }
        bool Has(int x,int y)=>x>=0&&x<columns&&y>=0&&y<rows&&covered.Contains(y*columns+x);
        public void SetCoverage(IEnumerable<int> cells,float clock){
            if(disposed)throw new ObjectDisposedException(nameof(ConnectedSoil443));
            expired.Clear();foreach(int key in cells){if(!active.Contains(key))throw new ArgumentException("Floor coverage outside the active mask");expired.Add(key);}
            if(covered.SetEquals(expired))return;
            var next=new HashSet<int>(expired);foreach(int key in covered)if(!next.Contains(key))reveals.Remove(key);
            if(initialized)foreach(int key in next)if(!covered.Contains(key))reveals[key]=clock;
            covered.Clear();covered.UnionWith(next);initialized=true;keys.Clear();keys.AddRange(covered);keys.Sort();Build(clock);
        }
        void Build(float clock){
            vertices.Clear();uv.Clear();edges.Clear();corners.Clear();colors.Clear();triangles.Clear();
            foreach(int key in keys){int x=key%columns,y=key/columns;bool n=Has(x,y+1),e=Has(x+1,y),s=Has(x,y-1),w=Has(x-1,y);
                var boundary=new Vector4(n?0:1,e?0:1,s?0:1,w?0:1);
                var concave=new Vector4(n&&e&&!Has(x+1,y+1)?1:0,e&&s&&!Has(x+1,y-1)?1:0,s&&w&&!Has(x-1,y-1)?1:0,w&&n&&!Has(x-1,y+1)?1:0);
                float cx=x-(columns-1)*.5f,cy=y-(rows-1)*.5f;int first=vertices.Count;
                vertices.Add(new Vector3(cx-.5f,cy-.5f));vertices.Add(new Vector3(cx+.5f,cy-.5f));vertices.Add(new Vector3(cx+.5f,cy+.5f));vertices.Add(new Vector3(cx-.5f,cy+.5f));
                uv.Add(Vector2.zero);uv.Add(Vector2.right);uv.Add(Vector2.one);uv.Add(Vector2.up);
                var color=new Color(1,1,1,Glow(key,clock));for(int i=0;i<4;i++){edges.Add(boundary);corners.Add(concave);colors.Add(color);}
                triangles.Add(first);triangles.Add(first+1);triangles.Add(first+2);triangles.Add(first);triangles.Add(first+2);triangles.Add(first+3);
            }
            mesh.Clear();mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetUVs(1,edges);mesh.SetUVs(2,corners);mesh.SetColors(colors);mesh.SetTriangles(triangles,0,false);mesh.bounds=new Bounds(Vector3.zero,new Vector3(columns,rows,1));
        }
        float Glow(int key,float clock){float start;return reveals.TryGetValue(key,out start)?1-Mathf.SmoothStep(0,1,Mathf.Clamp01((clock-start)/RevealSeconds)):0;}
        public void Tick(float clock){if(reveals.Count==0)return;expired.Clear();foreach(var pair in reveals)if(clock-pair.Value>=RevealSeconds)expired.Add(pair.Key);foreach(int key in expired)reveals.Remove(key);for(int i=0;i<keys.Count;i++){var c=new Color(1,1,1,Glow(keys[i],clock));for(int j=0;j<4;j++)colors[i*4+j]=c;}mesh.SetColors(colors);}
        static void Pick(ref Vector3 hit,float distance,Vector2 normal){if(distance<hit.x)hit=new Vector3(distance,normal.x,normal.y);}
        static void Round(ref Vector3 hit,Vector2 delta){if(delta.x>0&&delta.y>0){float length=delta.magnitude;Pick(ref hit,CornerRadius-length,-delta/Mathf.Max(length,.00001f));}}
        // Same analytic contour as the shader, useful for topology/edge tests.
        public static Vector3 Contour(Vector2 p,Vector4 boundary,Vector4 concave){
            var hit=new Vector3(1,0,0);if(boundary.x>.5f)Pick(ref hit,1-p.y,Vector2.down);if(boundary.y>.5f)Pick(ref hit,1-p.x,Vector2.left);if(boundary.z>.5f)Pick(ref hit,p.y,Vector2.up);if(boundary.w>.5f)Pick(ref hit,p.x,Vector2.right);
            float r=CornerRadius;if(boundary.x*boundary.y>.5f)Round(ref hit,p-new Vector2(1-r,1-r));
            if(boundary.y*boundary.z>.5f){var q=new Vector2(p.x-(1-r),r-p.y);if(q.x>0&&q.y>0){float d=q.magnitude;Pick(ref hit,r-d,new Vector2(-q.x,q.y)/Mathf.Max(d,.00001f));}}
            if(boundary.z*boundary.w>.5f){var q=new Vector2(r-p.x,r-p.y);if(q.x>0&&q.y>0){float d=q.magnitude;Pick(ref hit,r-d,q/Mathf.Max(d,.00001f));}}
            if(boundary.w*boundary.x>.5f){var q=new Vector2(r-p.x,p.y-(1-r));if(q.x>0&&q.y>0){float d=q.magnitude;Pick(ref hit,r-d,new Vector2(q.x,-q.y)/Mathf.Max(d,.00001f));}}
            for(int i=0;i<4;i++)if(concave[i]>.5f){var q=p-CornerPositions[i];float d=q.magnitude;Pick(ref hit,d,q/Mathf.Max(d,.00001f));}return hit;
        }
        static void Destroy(UnityEngine.Object value){if(!value)return;if(Application.isPlaying)UnityEngine.Object.Destroy(value);else UnityEngine.Object.DestroyImmediate(value);}
        public void Dispose(){if(disposed)return;disposed=true;Destroy(node);Destroy(mesh);Destroy(material);covered.Clear();reveals.Clear();}
    }
}
