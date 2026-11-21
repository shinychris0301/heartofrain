using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.App.Settings
{
    [AddComponentMenu("")]
    public sealed class GameplayExitGlyph : Image
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;

            // Door frame with its opening facing the arrow.
            Quad(mesh, rect, .76f, .16f, .87f, .84f);
            Quad(mesh, rect, .54f, .73f, .76f, .84f);
            Quad(mesh, rect, .54f, .16f, .76f, .27f);

            Quad(mesh, rect, .43f, .42f, .68f, .58f);
            int arrow = mesh.currentVertCount;
            Vertex(mesh, rect, .08f, .50f);
            Vertex(mesh, rect, .43f, .78f);
            Vertex(mesh, rect, .43f, .22f);
            mesh.AddTriangle(arrow, arrow + 1, arrow + 2);
        }

        void Quad(VertexHelper mesh, Rect rect, float left, float bottom, float right, float top)
        {
            int start = mesh.currentVertCount;
            Vertex(mesh, rect, left, bottom);
            Vertex(mesh, rect, left, top);
            Vertex(mesh, rect, right, top);
            Vertex(mesh, rect, right, bottom);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }

        void Vertex(VertexHelper mesh, Rect rect, float x, float y)
        {
            mesh.AddVert(new Vector3(rect.xMin + rect.width * x, rect.yMin + rect.height * y),
                color, Vector2.zero);
        }
    }
}
