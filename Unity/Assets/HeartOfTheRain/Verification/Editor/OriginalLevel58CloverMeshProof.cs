#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEngine;
namespace HeartOfTheRain.Verification {
    // Actual renderer utility, independent of the Android probe and model state.
    // Driver owns native case/source/date/HP/window qualification and pixels.
    public static class OriginalLevel58CloverMeshProof {
        static bool Near(float a,float b)=>Math.Abs(a-b)<.001f;
        static MeshRenderer[] Renderers(GameObject root)=>root.GetComponentsInChildren<MeshRenderer>(true);
        static void Material(MeshRenderer r,string shader,string texture,int order,Action<bool,string> need) {
            need(r&&r.enabled&&r.sharedMaterial&&r.sharedMaterial.shader==Resources.Load<Shader>(shader)&&r.sharedMaterial.mainTexture==Resources.Load<Texture2D>(texture)&&r.sortingOrder==order,"Actual approved shader/texture/order binding differs: "+r.name);
        }
        static void IdentityNode(MeshRenderer r,Action<bool,string> need)=>need(r.transform.localPosition.sqrMagnitude<.000001f&&Vector3.Distance(r.transform.localScale,Vector3.one)<.001f&&Quaternion.Angle(r.transform.localRotation,Quaternion.identity)<.001f,"Actual joined mesh acquired an unexpected node transform.");
        public static void Check(GameObject root,LevelData level,IEnumerable<DrawSprite> draws,Action<bool,string> need) {
            need(root&&level!=null&&level.globalLevel==58,"Actual58 mesh root/definition required.");var list=draws.ToArray();var renderers=Renderers(root);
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
