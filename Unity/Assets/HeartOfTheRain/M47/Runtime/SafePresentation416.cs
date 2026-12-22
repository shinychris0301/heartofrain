using System;
using System.Collections.Generic;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEngine;

namespace HeartOfTheRain.M47 {
    // Quotas are model state. This class only samples their actual contact times.
    public static class SafePresentation416 {
        public static bool ReferenceVault(LevelData level)=>level!=null&&level.chapterTwoReferenceVersion==1&&
            !(level.additionalReferenceVaults?.Length>0)&&
            level.referenceVault!=null&&level.referenceVault.width==5&&(level.referenceVault.height==5||level.referenceVault.height==6)&&
            level.obstacles.Any(piece=>piece.family=="referencevault");
        static bool FinaleDoors(LevelData level)=>level.FloorRevealedBySafe&&level.safeDoorVisual469==1&&
            level.obstacles.Count(o=>o.family=="safe")==1&&level.obstacles.Any(o=>o.family=="safe"&&o.safeWidth==4);
        public static bool EnabledFor(LevelData l)=>l!=null&&(ReferenceVault(l)||l.globalLevel==10&&l.obstacles.Any(o=>o.family=="safe"&&(o.safeWidth==0||o.safeWidth==5))||l.globalLevel==15&&l.safeLockVersion==1||l.globalLevel==20&&l.obstacles.Any(o=>o.family=="safe"&&o.safeWidth==9)||l.globalLevel==25&&l.safeLockVersion==2||FinaleDoors(l));
        public static Vector2 CounterCell(Piece safe)=>new Vector2(safe.x+(safe.safeWidth==4?1.5f:safe.safeWidth==9?4:safe.safeWidth==7?3:2),safe.y+(safe.safeWidth==4?1.5f:safe.safeWidth==9?2.5f:2));
        public static Piece Visible(BoardSnapshot idle,BoardStep step,float age,bool finaleLock=false){
            var source=(step==null?idle:step.before)?.pieces.FirstOrDefault(p=>(p.family=="safe"||p.family=="referencevault")&&p.IsAnchor);
            return VisibleAnchor(source,step,age,finaleLock);
        }
        public static Piece VisibleAnchor(Piece source,BoardStep step,float age,bool finaleLock=false){
            if(source==null||step==null||step.damage.Count==0)return source;
            if(source.family=="referencevault" || source.family==ChapterSevenArtwork.Case){
                Damage latest=null;
                foreach(var contact in step.damage)
                    if(contact.id==source.id && contact.family==source.family && contact.time<=age+.00001f &&
                        (latest==null || contact.time>=latest.time))latest=contact;
                if(latest==null)return source;
                if(latest.afterHP<=0)return null;
                var phase=source.Copy();phase.hp=latest.afterHP;phase.color=latest.afterColor;return phase;
            }
            var shown=source.Copy();
            foreach(var d in step.damage.Where(d=>d.family==shown.family&&d.id==shown.id&&d.time<=age+.00001f).OrderBy(d=>d.time)){
                if(d.afterHP>0)shown.hp=d.afterHP;
                else if(finaleLock){
                    if(!BoardModel.TryNextFinaleSafeLock(shown.color,out int nextColor,out int nextQuota))return null;
                    shown.color=nextColor;
                    shown.hp=nextQuota;
                }
                else if(shown.safeWidth==4&&(shown.color==5||shown.color==4)){shown.color=shown.color==5?4:1;shown.hp=shown.color==4?20:10;}
                else if(shown.safeWidth==9&&(shown.color==2||shown.color==4)){shown.color=shown.color==2?4:1;shown.hp=10;}
                else if(shown.color==2||shown.safeWidth==7&&shown.color==4){shown.color=shown.color==4?5:1;shown.hp=20;}
                else return null;
            }
            return shown;
        }
    }
    // One neutral texture; the frame stays fixed while the two door UV regions
    // fold aside in 2D. Actual model-created coins are revealed underneath.
    public sealed class SafeVisual416:IDisposable {
        public const float OpenSeconds=.56f;
        readonly GameObject root;readonly Mesh frame,left,right;readonly Material material;readonly Sprite preview;
        readonly int columns,rows;readonly Vector2 center;readonly bool wide,full,finaleLock;bool disposed;
        public Sprite Preview=>preview;
        public bool Opening{get;private set;}
        public float OpeningAge{get;private set;}=-1;
        public bool Visible=>root.activeSelf;
        public SafeVisual416(LevelData level,Transform parent){
            if(!SafePresentation416.EnabledFor(level)||!parent)throw new ArgumentException("Reviewed color-lock safe required");columns=level.columns;rows=level.rows;bool reference=SafePresentation416.ReferenceVault(level);var safe=level.obstacles.Single(o=>o.family==(reference?"referencevault":"safe"));wide=!reference&&safe.safeWidth>=7;full=reference?level.referenceVault.height==6:safe.safeWidth==9;center=reference?new Vector2(safe.x+(level.referenceVault.width-1)*.5f,safe.y+(level.referenceVault.height-1)*.5f):new Vector2(safe.x+(safe.safeWidth==4?1.5f:full?4:wide?3:2),safe.y+(safe.safeWidth==4?1.5f:full?2.5f:2));
            finaleLock=level.FloorRevealedBySafe;
            var texture=Resources.Load<Texture2D>("HOTR_Safe416/Safe");if(!texture)throw new InvalidOperationException("Safe416 artwork missing");material=new Material(Shader.Find("Sprites/Default")){name="Level 10 color-lock safe",mainTexture=texture,hideFlags=HideFlags.HideAndDontSave};preview=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),texture.width,0,SpriteMeshType.FullRect);preview.name="Two-lock treasure safe";
            root=new GameObject("Color-lock safe 416");root.transform.SetParent(parent,false);root.transform.localPosition=new Vector3(center.x-(columns-1)*.5f,center.y-(rows-1)*.5f);
            if(safe.safeWidth==4)root.transform.localScale=Vector3.one*.8f;frame=Part("Fixed safe frame",32);left=Part("Left safe door",31);right=Part("Right safe door",31);Draw(0,1);
        }
        Mesh Part(string name,int order){var node=new GameObject(name);node.transform.SetParent(root.transform,false);var mesh=new Mesh{name=name,hideFlags=HideFlags.HideAndDontSave};mesh.MarkDynamic();node.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=node.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.sortingOrder=order;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;return mesh;}
        static void Quad(List<Vector3> v,List<Vector2> uv,List<Color> colors,List<int> tris,Rect source,float width,float cx,float height,float cy,float alpha){int n=v.Count;v.Add(new Vector3(cx-width*.5f,cy-height*.5f,0));v.Add(new Vector3(cx+width*.5f,cy-height*.5f,0));v.Add(new Vector3(cx+width*.5f,cy+height*.5f,0));v.Add(new Vector3(cx-width*.5f,cy+height*.5f,0));uv.Add(new Vector2(source.xMin,source.yMin));uv.Add(new Vector2(source.xMax,source.yMin));uv.Add(new Vector2(source.xMax,source.yMax));uv.Add(new Vector2(source.xMin,source.yMax));for(int i=0;i<4;i++)colors.Add(new Color(1,1,1,alpha));tris.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
        static float DoorCoordinate(float uv, bool vertical, float extraPerSide)
        {
            float position = (uv - .5f) * 5;
            if (extraPerSide == 0) return position;
            float lowerFill = Mathf.InverseLerp(ReferenceVaultPanels.Edge(vertical, 1),
                ReferenceVaultPanels.Edge(vertical, 2), uv);
            float upperFill = Mathf.InverseLerp(ReferenceVaultPanels.Edge(vertical, 3),
                ReferenceVaultPanels.Edge(vertical, 4), uv);
            return position + extraPerSide * (lowerFill + upperFill - 1);
        }

        static List<float> Cuts(float min, float max, bool extend, bool vertical)
        {
            var cuts = new List<float> { min };
            if (extend)
                for (int i = 1; i < 5; i++)
                {
                    float edge = ReferenceVaultPanels.Edge(vertical, i);
                    if (edge > min && edge < max) cuts.Add(edge);
                }
            cuts.Add(max);
            return cuts;
        }

        void Build(Mesh mesh, IEnumerable<Rect> rects, float alpha, float openness, int side)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>();
            var colors = new List<Color>(); var triangles = new List<int>();
            float extraX = wide ? (full ? 2 : 1) : 0;
            float extraY = full ? .5f : 0;
            float fold = Mathf.Lerp(1, .08f, openness);
            float hinge = side * (wide ? (full ? 3.9f : 2.9f) : 1.824f);
            foreach (var rect in rects)
            {
                var xs = Cuts(rect.xMin, rect.xMax, wide, false);
                var ys = Cuts(rect.yMin, rect.yMax, full, true);
                for (int j = 0; j < ys.Count - 1; j++)
                    for (int i = 0; i < xs.Count - 1; i++)
                    {
                        var piece = Rect.MinMaxRect(xs[i], ys[j], xs[i + 1], ys[j + 1]);
                        float leftX = DoorCoordinate(piece.xMin, false, extraX);
                        float rightX = DoorCoordinate(piece.xMax, false, extraX);
                        if (side != 0)
                        {
                            leftX = hinge + (leftX - hinge) * fold;
                            rightX = hinge + (rightX - hinge) * fold;
                        }
                        float bottom = DoorCoordinate(piece.yMin, true, extraY);
                        float top = DoorCoordinate(piece.yMax, true, extraY);
                        Quad(v, uv, colors, triangles, piece, rightX - leftX, (leftX + rightX) * .5f,
                            top - bottom, (top + bottom) * .5f, alpha);
                    }
            }
            mesh.Clear();
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds();
        }
        float lastOpening=-1,lastAlpha=-1;
        void Draw(float opening,float alpha){if(Mathf.Approximately(lastOpening,opening)&&Mathf.Approximately(lastAlpha,alpha))return;lastOpening=opening;lastAlpha=alpha;float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(opening/.48f));Build(frame,new[]{new Rect(0,0,1,.12f),new Rect(0,.88f,1,.12f),new Rect(0,.12f,.12f,.76f),new Rect(.88f,.12f,.12f,.76f)},alpha,0,0);Build(left,new[]{new Rect(.12f,.12f,.38f,.76f)},alpha,t,-1);Build(right,new[]{new Rect(.5f,.12f,.38f,.76f)},alpha,t,1);}
        public void Sample(BoardSnapshot idle,BoardStep step,float age,float clock,IEnumerable<TimedStep> history){
            float latest=float.NegativeInfinity;foreach(var h in history)foreach(var removed in h.step.removed)if(removed.cause=="safe_open"){float contact=h.start+BoardPlayback.ClockTime(removed.time,h.leadIn,h.holdAt,h.holdFor,h.windup,h.DurationScale,h.WindupScale);if(clock>=contact&&contact>latest)latest=contact;}
            OpeningAge=clock-latest;Opening=OpeningAge>=0&&OpeningAge<OpenSeconds;bool locked=SafePresentation416.Visible(idle,step,age,finaleLock)!=null;root.SetActive(locked||Opening);if(!root.activeSelf)return;Draw(Opening?OpeningAge:0,Opening?1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.44f,OpenSeconds,OpeningAge)):1);
        }
        static void Destroy(UnityEngine.Object value){if(!value)return;if(Application.isPlaying)UnityEngine.Object.Destroy(value);else UnityEngine.Object.DestroyImmediate(value);}
        public void Dispose(){if(disposed)return;disposed=true;Destroy(root);Destroy(frame);Destroy(left);Destroy(right);Destroy(material);Destroy(preview);}
    }
}
