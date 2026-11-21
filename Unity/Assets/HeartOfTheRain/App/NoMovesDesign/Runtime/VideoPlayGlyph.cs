using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.NoMovesUI
{
    [AddComponentMenu("")]
    public sealed class VideoPlayGlyph : Image
    {
        public static RectTransform AddTo(Transform parent, Color color)
        {
            var icon = new GameObject("Video icon",typeof(RectTransform),typeof(VideoPlayGlyph))
                .GetComponent<VideoPlayGlyph>();
            icon.transform.SetParent(parent,false);
            icon.color = color;
            icon.raycastTarget = false;
            return icon.rectTransform;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            var ink = new Color(.035f,.17f,.31f,color.a);
            // Two overlapping rectangles give the filled clapper slightly cut corners.
            Quad(mesh,rect,.09f,.13f,.91f,.61f);
            Quad(mesh,rect,.13f,.09f,.87f,.64f);

            // Leave gaps between the raised clapper stripes so the silhouette reads at small sizes.
            Lid(mesh,rect,.09f,.25f);
            Lid(mesh,rect,.32f,.50f);
            Lid(mesh,rect,.57f,.75f);
            Lid(mesh,rect,.82f,.91f);

            int start = mesh.currentVertCount;
            Vertex(mesh,rect,.41f,.23f,ink);
            Vertex(mesh,rect,.41f,.50f,ink);
            Vertex(mesh,rect,.65f,.365f,ink);
            mesh.AddTriangle(start,start+1,start+2);
        }

        void Lid(VertexHelper mesh, Rect rect, float left, float right)
        {
            int start = mesh.currentVertCount;
            Vertex(mesh,rect,left,.59f+.18f*left,color);
            Vertex(mesh,rect,left-.035f,.76f+.18f*left,color);
            Vertex(mesh,rect,right-.035f,.76f+.18f*right,color);
            Vertex(mesh,rect,right,.59f+.18f*right,color);
            mesh.AddTriangle(start,start+1,start+2);
            mesh.AddTriangle(start,start+2,start+3);
        }

        void Quad(VertexHelper mesh, Rect rect, float left, float bottom, float right, float top)
        {
            int start = mesh.currentVertCount;
            Vertex(mesh,rect,left,bottom,color);
            Vertex(mesh,rect,left,top,color);
            Vertex(mesh,rect,right,top,color);
            Vertex(mesh,rect,right,bottom,color);
            mesh.AddTriangle(start,start+1,start+2);
            mesh.AddTriangle(start,start+2,start+3);
        }

        static void Vertex(VertexHelper mesh, Rect rect, float x, float y, Color tint)
        {
            mesh.AddVert(new Vector3(rect.xMin+rect.width*x,rect.yMin+rect.height*y),tint,Vector2.zero);
        }
    }
}
