using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace HeartOfTheRain.App.Home
{
    // R4_Progress is one painting. These contours follow the lid and front
    // rim in its 1644 x 310 source so the clasp and cabinet stay in place.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ChapterChestLid : MaskableGraphic
    {
        const float SourceWidth = 1644, SourceHeight = 310, ChestLeft = 1250;
        static readonly Vector2 FrameHighlight = new Vector2(-600,10);
        static readonly Vector2[] Outline = {
            new Vector2(52,135), new Vector2(54,117), new Vector2(61,95), new Vector2(74,76),
            new Vector2(91,62), new Vector2(108,55), new Vector2(121,55), new Vector2(134,62),
            new Vector2(157,65), new Vector2(174,61), new Vector2(193,62), new Vector2(200,68),
            new Vector2(236,70), new Vector2(253,63), new Vector2(269,62), new Vector2(283,67),
            new Vector2(294,84), new Vector2(300,105), new Vector2(302,131)
        };
        Sprite source;
        Vector4 uv;
        float opening;
        public override Texture mainTexture => source ? source.texture : base.mainTexture;

        public void Bind(Sprite sprite)
        {
            source = sprite;
            uv = DataUtility.GetOuterUV(sprite);
            raycastTarget = false;
            SetAllDirty();
        }
        public void Sample(float value)
        {
            if (Mathf.Approximately(opening,value)) return;
            opening = value;
            SetVerticesDirty();
        }
        static float Rim(float x) => x < 222 ? Mathf.Lerp(133,152,(x-46)/176) : Mathf.Lerp(152,130,(x-222)/81);
        Vector2 LidPoint(Vector2 p)
        {
            // The near edge lifts furthest. The leather and gold foreshorten
            // together as the lid tilts back behind the illuminated opening.
            return p + opening * new Vector2(5,-39 - (p.y-55)*.40f);
        }
        int Vertex(VertexHelper mesh, Vector2 position, Vector2 pixel, Color32 tint)
        {
            Rect r = rectTransform.rect;
            var point = new Vector3(r.xMin+r.width*(ChestLeft+position.x)/SourceWidth, r.yMax-r.height*position.y/SourceHeight);
            var tex = new Vector2(Mathf.LerpUnclamped(uv.x,uv.z,(ChestLeft+pixel.x)/SourceWidth),
                                  Mathf.LerpUnclamped(uv.w,uv.y,pixel.y/SourceHeight));
            int index = mesh.currentVertCount;
            mesh.AddVert(point,tint,tex);
            return index;
        }
        static void Quad(VertexHelper mesh, int first)
        {
            mesh.AddTriangle(first,first+1,first+2);
            mesh.AddTriangle(first,first+2,first+3);
        }
        void Face(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color32 color)
        {
            int first = Vertex(mesh,a,FrameHighlight,color);
            Vertex(mesh,b,FrameHighlight,color);Vertex(mesh,c,FrameHighlight,color);Vertex(mesh,d,FrameHighlight,color);
            Quad(mesh,first);
        }
        void Coin(VertexHelper mesh,float x,float y,float radius)
        {
            int center=Vertex(mesh,new Vector2(x,y),FrameHighlight,new Color32(255,236,130,255));
            for(int i=0;i<=12;i++){
                float angle=i*Mathf.PI/6;
                int edge=Vertex(mesh,new Vector2(x+radius*Mathf.Cos(angle),y+radius*.44f*Mathf.Sin(angle)),FrameHighlight,
                    i<=6 ? new Color32(239,146,32,255) : new Color32(255,223,103,255));
                if(i>0)mesh.AddTriangle(center,edge-1,edge);
            }
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if(!source||opening<=0)return;
            // Cover the baked lid with the adjacent blue enamel sampled at the
            // same height, leaving the gold border and the lower chest untouched.
            for(int i=1;i<Outline.Length;i++){
                var a=Outline[i-1];var b=Outline[i];
                var c=new Vector2(b.x,Rim(b.x)+1);var d=new Vector2(a.x,Rim(a.x)+1);
                int first=Vertex(mesh,a+Vector2.down*3,new Vector2(29,a.y-3),Color.white);
                Vertex(mesh,b+Vector2.down*3,new Vector2(29,b.y-3),Color.white);
                Vertex(mesh,c,new Vector2(29,c.y),Color.white);Vertex(mesh,d,new Vector2(29,d.y),Color.white);
                Quad(mesh,first);
            }
            var left=new Vector2(47,134);var front=new Vector2(222,152);
            var right=new Vector2(303,131);var back=new Vector2(125,111);
            Face(mesh,left,back,right,front,new Color32(232,164,54,255));
            Face(mesh,new Vector2(58,133),back+Vector2.down*3,new Vector2(288,131),new Vector2(221,146),new Color32(94,48,27,255));
            Coin(mesh,137,129,21);Coin(mesh,169,134,24);Coin(mesh,205,130,19);
            // The inner lip catches the light as the rounded outer panel opens.
            var hingeLeft=Vector2.Lerp(left,new Vector2(66,103),opening);
            var hingeFront=Vector2.Lerp(front,new Vector2(230,119),opening);
            var hingeRight=Vector2.Lerp(right,new Vector2(291,100),opening);
            var outerLeft=LidPoint(left);var outerFront=LidPoint(front);var outerRight=LidPoint(right);
            Face(mesh,outerLeft,outerFront,hingeFront,hingeLeft,new Color32(232,165,60,255));
            Face(mesh,outerFront,outerRight,hingeRight,hingeFront,new Color32(156,89,33,255));
            Face(mesh,Vector2.Lerp(outerLeft,hingeFront,.055f),Vector2.Lerp(outerFront,hingeLeft,.05f),
                Vector2.Lerp(hingeFront,outerLeft,.07f),Vector2.Lerp(hingeLeft,outerFront,.06f),
                new Color32(116,46,32,255));
            for(int i=1;i<Outline.Length;i++){
                var a=Outline[i-1];var b=Outline[i];
                var c=new Vector2(b.x,Rim(b.x));var d=new Vector2(a.x,Rim(a.x));
                int first=Vertex(mesh,LidPoint(a),a,Color.white);
                Vertex(mesh,LidPoint(b),b,Color.white);
                Vertex(mesh,LidPoint(c),c,Color.white);Vertex(mesh,LidPoint(d),d,Color.white);
                Quad(mesh,first);
            }
            // Preserve the tip of the emerald clasp in front of the contents.
            var tip=new Vector2(127,122);var l=new Vector2(104,140);var r=new Vector2(151,144);
            int gem=Vertex(mesh,tip,tip,Color.white);
            Vertex(mesh,l,l,Color.white);Vertex(mesh,r,r,Color.white);mesh.AddTriangle(gem,gem+1,gem+2);
        }
    }
}
