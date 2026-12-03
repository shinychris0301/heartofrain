#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using HeartOfTheRain.M46;
using UnityEngine;
namespace HeartOfTheRain.Verification {
    // Actual renderer utility, independent of the Android probe and model state.
    // Driver owns native case/source/date/HP/window qualification and pixels.
    public static class ChapterTwoLevel56MeshProof {
        static readonly Regex Pillar=new Regex(@"^ID([0-9]+)/(emeraldRod417|emeraldBase417|emeraldSleeve419)$");
        static bool Near(float a,float b)=>Math.Abs(a-b)<.001f;
        static MeshRenderer[] Renderers(GameObject root)=>root.GetComponentsInChildren<MeshRenderer>(true);
        static void Material(MeshRenderer r,string shader,string texture,int order,Action<bool,string> need) {
            need(r&&r.enabled&&r.sharedMaterial&&r.sharedMaterial.shader==Resources.Load<Shader>(shader)&&r.sharedMaterial.mainTexture==Resources.Load<Texture2D>(texture)&&r.sortingOrder==order,"Actual approved shader/texture/order binding differs: "+r.name);
        }
        static void IdentityNode(MeshRenderer r,Action<bool,string> need)=>need(r.transform.localPosition.sqrMagnitude<.000001f&&Vector3.Distance(r.transform.localScale,Vector3.one)<.001f&&Quaternion.Angle(r.transform.localRotation,Quaternion.identity)<.001f,"Actual joined mesh acquired an unexpected node transform.");
        public static void Check(GameObject root,LevelData level,IEnumerable<DrawSprite> draws,Action<bool,string> need) {
            need(root&&level!=null&&level.globalLevel==56,"Actual56 mesh root/definition required.");var list=draws.ToArray();var renderers=Renderers(root);var pillars=renderers.Where(r=>Pillar.IsMatch(r.name)).ToArray();
            need(pillars.Length>0&&pillars.Select(r=>r.name).Distinct().Count()==pillars.Length,"Unique actual ID-specific pillar mesh slots required.");
            foreach(var renderer in pillars) {
                var match=Pillar.Match(renderer.name);int id=int.Parse(match.Groups[1].Value);string key=match.Groups[2].Value;
                var owned=list.Where(d=>d.bank=="body"&&d.pieceId==id&&d.key==key&&d.alpha>0).ToArray();need(owned.Length<=1&&renderer.gameObject.activeSelf==(owned.Length==1),"Actual pillar slot visibility must match its exact ID-owned current draw, including retirement.");if(owned.Length==0)continue;IdentityNode(renderer,need);var d=owned.Single();var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
                need(mesh&&mesh.vertexCount>0&&d.sx>0&&d.sy>0,"Actual pillar mesh/positive dimensions required.");
                string shader=key=="emeraldSleeve419"?"HOTR_Sleeve419/Casing":"HOTR_Emerald417/Crystal",texture=key=="emeraldSleeve419"?"HOTR_Sleeve419/Sleeve":key=="emeraldRod417"?"HOTR_Emerald417/Rod":"HOTR_Emerald417/Atlas";Material(renderer,shader,texture,key=="emeraldRod417"?10:key=="emeraldSleeve419"?12:13,need);
                var v=mesh.vertices;Vector3 min=v.Aggregate(new Vector3(float.PositiveInfinity,float.PositiveInfinity),Vector3.Min),max=v.Aggregate(new Vector3(float.NegativeInfinity,float.NegativeInfinity),Vector3.Max),center=(min+max)*.5f;
                float sin=Math.Abs(Mathf.Sin(d.angle*Mathf.Deg2Rad)),cos=Math.Abs(Mathf.Cos(d.angle*Mathf.Deg2Rad)),width=cos*d.sx+sin*d.sy,height=sin*d.sx+cos*d.sy;
                need(Near(center.x,d.x-(level.columns-1)*.5f)&&Near(center.y,d.y-(level.rows-1)*.5f)&&Near(max.x-min.x,width)&&Near(max.y-min.y,height),"Actual ID-owned pillar GPU bounds differ from current dated body pose.");
                var colors=mesh.colors;need(colors.Length==mesh.vertexCount,"Actual pillar colors are missing.");
                if(key=="emeraldSleeve419"){
                    need(mesh.vertexCount==(d.atlas>=2?4:23*8)&&colors.All(c=>Near(c.r,1)&&Near(c.g,1)&&Near(c.b,1)&&Near(c.a,1)),"Actual closed/cracked sleeve geometry or native opaque casing mesh colors differ.");
                    var initial=level.obstacles.Single(o=>o.family=="emerald"&&o.x==Mathf.RoundToInt(d.x));need(Near(renderer.sharedMaterial.GetFloat("_Length"),initial.hp-.35f),"Actual per-length purple casing material is not owned by the authored pillar.");
                }else{
                    need(mesh.vertexCount==4&&mesh.triangles.SequenceEqual(new[]{0,1,2,0,2,3})&&colors.All(c=>Near(c.r,d.red)&&Near(c.g,d.green)&&Near(c.b,d.blue)&&Near(c.a,d.alpha)),"Actual rod/base quad triangles/tint/alpha differ from current owned body.");
                    var uv=mesh.uv;need(uv.Length==4,"Actual rod/base UVs missing.");if(key=="emeraldRod417")need(Near(uv[0].x,523f/1145)&&Near(uv[2].x,622f/1145)&&Near(uv[2].y,1334f/1374)&&Near(uv[0].y,1334f/1374-d.sy/d.sx*99/1374),"Actual rod bitmap was stretched or its moving-tip UV anchoring changed.");
                    else need(Near(uv[0].x,80f/1312)&&Near(uv[2].x,605f/1312)&&Near(uv[0].y,123f/1199)&&Near(uv[2].y,431f/1199),"Actual grinding-base atlas crop differs.");
                }
            }
            foreach(var d in list.Where(d=>d.bank=="body"&&(d.key=="emeraldRod417"||d.key=="emeraldBase417"||d.key=="emeraldSleeve419")&&d.alpha>0))need(pillars.Count(r=>r.name=="ID"+d.pieceId+"/"+d.key)==1,"Current pillar draw has no unique actual GPU slot.");
            var beds=renderers.Where(r=>r.name=="Connected grass bed 413").ToArray();need(beds.Length==1,"One actual joined flower/grass renderer required.");var bed=beds.Single();IdentityNode(bed,need);var materials=bed.sharedMaterials;var bm=bed.GetComponent<MeshFilter>().sharedMesh;
            need(bed.enabled&&bed.sortingOrder==10&&materials.Length==2&&materials.All(m=>m&&m.shader==Resources.Load<Shader>("HOTR_Grass413/ConnectedGrass413"))&&materials[0].mainTexture==Resources.Load<Texture2D>("HOTR_Grass413/Bed")&&materials[1].mainTexture==Resources.Load<Texture2D>("HOTR_Flowers447/Flowers")&&bm&&bm.subMeshCount==2,"Actual bed materials/submesh ownership differ.");
            var expected=new Dictionary<int,DrawSprite>();foreach(var d in list.Where(d=>d.bank=="body"&&d.order==10&&d.alpha>0&&(d.key=="violet_1"||d.key=="flowerBed447")))expected[Mathf.RoundToInt(d.y)*level.columns+Mathf.RoundToInt(d.x)]=d;
            var vertices=bm.vertices;var rgba=bm.colors;need(vertices.Length==expected.Count*4&&rgba.Length==vertices.Length,"Actual joined-bed quad count differs from visible dated cells.");var seen=new HashSet<int>();
            for(int i=0;i<vertices.Length;i+=4){var center=(vertices[i]+vertices[i+1]+vertices[i+2]+vertices[i+3])*.25f;float x=center.x+(level.columns-1)*.5f,y=center.y+(level.rows-1)*.5f;int key=Mathf.RoundToInt(y)*level.columns+Mathf.RoundToInt(x);need(Near(x,Mathf.Round(x))&&Near(y,Mathf.Round(y))&&seen.Add(key)&&expected.ContainsKey(key),"Actual bed quad has wrong/duplicate cell geometry.");var d=expected[key];int sub=d.key=="flowerBed447"?1:0;need(bm.GetTriangles(sub).Where(n=>n>=i&&n<i+4).SequenceEqual(new[]{i,i+1,i+2,i,i+2,i+3})&&!bm.GetTriangles(1-sub).Any(n=>n>=i&&n<i+4)&&rgba.Skip(i).Take(4).All(c=>Near(c.r,d.red)&&Near(c.g,d.green)&&Near(c.b,d.blue)&&Near(c.a,d.alpha)),"Actual bed target-cell texture submesh/tint/alpha differs from its current draw.");}
            need(seen.SetEquals(expected.Keys),"Actual bed omitted a current visible cell.");
        }
        public static void CheckFloor(GameObject root,LevelData level,Cell[] expected,Action<bool,string> need) {
            need(root&&level!=null&&expected!=null,"Exact actual floor root/complete expected cells required.");var candidates=Renderers(root).Where(r=>r.name=="Connected floor region").ToArray();need(candidates.Length==1,"One actual connected bluefloor renderer required.");var renderer=candidates.Single();IdentityNode(renderer,need);var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
            need(renderer.enabled&&renderer.sortingOrder==2&&renderer.sharedMaterial&&renderer.sharedMaterial.shader==Resources.Load<Shader>("HOTR_Floor407/ConnectedFloor407")&&mesh,"Actual blue Rainwater407 GPU/material/order missing.");
            var top=renderer.sharedMaterial.GetColor("_FaceTop");var bottom=renderer.sharedMaterial.GetColor("_FaceBottom");need(Near(top.r,28/255f)&&Near(top.g,146/255f)&&Near(top.b,235/255f)&&Near(bottom.r,33/255f)&&Near(bottom.g,155/255f)&&Near(bottom.b,243/255f),"Approved blue Rainwater floor palette changed.");
            var keys=new HashSet<int>(expected.Select(c=>c.y*level.columns+c.x));need(keys.Count==expected.Length&&mesh.vertexCount==expected.Length*4&&mesh.triangles.Length==expected.Length*6,"Actual complete floor region has extra/missing/duplicate quads.");var actual=new HashSet<int>();var v=mesh.vertices;
            for(int i=0;i<v.Length;i+=4){var center=(v[i]+v[i+1]+v[i+2]+v[i+3])*.25f;float x=center.x+(level.columns-1)*.5f,y=center.y+(level.rows-1)*.5f;int key=Mathf.RoundToInt(y)*level.columns+Mathf.RoundToInt(x);need(Near(x,Mathf.Round(x))&&Near(y,Mathf.Round(y))&&actual.Add(key),"Actual floor quad cell center/uniqueness differs.");}
            need(actual.SetEquals(keys),"Actual GPU floor mesh cell set differs from the complete source-bound expected region.");
            // Vertex alpha is reveal highlight intensity, not floor opacity.
        }
    }
}
#endif
