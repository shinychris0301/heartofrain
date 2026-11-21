using System.Collections.Generic;
using HeartOfTheRain.M46;
using UnityEngine;
namespace HeartOfTheRain.M47 {
 // A real hole in the opaque casing exposes the separately rendered green
 // crystal. A shared painted sprite retains native endcaps and bevel depth.
 public static class EmeraldSleeveGeometry419 {
  public static Rect Pixels=>new Rect(24,198,2123,329);
  public const float PixelsPerCell=329f/.94f,LeftCapPixels=300,RightCapPixels=80;
  public static void Fill(Mesh mesh,DrawSprite d,int columns,int rows){
   var vertices=new List<Vector3>();var colors=new List<Color32>();var indices=new List<int>();var uv=new List<Vector2>();float w=d.sx*.5f,h=d.sy*.5f;
   float sin=Mathf.Sin(d.angle*Mathf.Deg2Rad),cos=Mathf.Cos(d.angle*Mathf.Deg2Rad);
   void Polygon(params Vector2[] points){int first=vertices.Count;foreach(var p in points){vertices.Add(new Vector3(d.x-(columns-1)*.5f+cos*p.x-sin*p.y,d.y-(rows-1)*.5f+sin*p.x+cos*p.y,0));colors.Add(new Color32(255,255,255,255));uv.Add(new Vector2(h-p.y,(p.x+w)/d.sx));}for(int i=1;i<points.Length-1;i++){indices.Add(first);indices.Add(first+i);indices.Add(first+i+1);}}
   if(d.atlas>=2)Polygon(new Vector2(-w,-h),new Vector2(w,-h),new Vector2(w,h),new Vector2(-w,h));
   else{const int count=23;for(int i=0;i<count;i++){float a=-h+i*d.sy/count,b=-h+(i+1)*d.sy/count;float ca=.024f*Mathf.Sin(i*2.7f),cb=.024f*Mathf.Sin((i+1)*2.7f),gap=.075f+.015f*Mathf.Sin(i*1.6f);float ga=gap*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.20f,.55f,h-a)),gb=gap*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.20f,.55f,h-b));
    Polygon(new Vector2(-w,a),new Vector2(ca-ga,a),new Vector2(cb-gb,b),new Vector2(-w,b));
    Polygon(new Vector2(ca+ga,a),new Vector2(w,a),new Vector2(w,b),new Vector2(cb+gb,b));
   }}
   mesh.Clear();mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();
  }
 }
}
