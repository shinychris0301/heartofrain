using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.App.Home
{
    // The props and panels share baked sprites. Use convex regions traced inside
    // the props to keep the animation off the medallion, rim and ribbons.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class HomeEventIconStencil : MaskableGraphic
    {
        internal static readonly Vector2[][] Gift =
        {
            Region(.176f, .310f, .463f, .345f, .487f, .585f, .201f, .585f),
            Region(.164f, .279f, .327f, .234f, .495f, .305f, .463f, .373f, .175f, .362f),
            Region(.298f, .161f, .367f, .127f, .418f, .150f, .479f, .226f, .411f, .256f, .310f, .228f),
            Region(.535f, .223f, .591f, .151f, .644f, .125f, .702f, .156f, .718f, .217f, .627f, .257f),
            Region(.473f, .200f, .537f, .203f, .558f, .282f, .497f, .318f, .448f, .268f)
        };

        internal static readonly Vector2[][] Wellworks =
        {
            Region(.332f, .295f, .451f, .156f, .670f, .093f, .732f, .172f, .741f, .228f, .398f, .393f),
            Region(.123f, .315f, .462f, .242f, .565f, .285f, .692f, .531f, .560f, .585f, .222f, .599f)
        };

        internal static readonly Vector2[][] Cup =
        {
            Region(.325f, .168f, .674f, .168f, .666f, .297f, .609f, .406f, .527f, .455f,
                .455f, .445f, .376f, .388f, .339f, .294f),
            Region(.173f, .425f, .207f, .391f, .237f, .471f, .235f, .547f, .191f, .503f),
            Region(.221f, .461f, .301f, .515f, .327f, .580f, .235f, .547f),
            Region(.827f, .425f, .793f, .391f, .763f, .471f, .765f, .547f, .809f, .503f),
            Region(.779f, .461f, .699f, .515f, .673f, .580f, .765f, .547f)
        };

        internal static readonly Vector2[][] Wheel =
        {
            Ellipse(new Vector2(.498f, .508f), new Vector2(.390f, .380f))
        };

        internal static readonly Vector2[][] Team =
        {
            Region(.204f, .301f, .414f, .244f, .494f, .508f, .428f, .588f, .260f, .566f),
            Region(.584f, .244f, .796f, .305f, .745f, .573f, .564f, .594f, .514f, .516f),
            Region(.456f, .407f, .507f, .393f, .569f, .565f, .541f, .591f, .490f, .528f)
        };

        Vector2[][] regions;
        Vector2 size, origin;

        internal void Configure(Vector2[][] outlines, Vector2 artSize, Vector2 clipCenter)
        {
            regions = outlines;
            size = artSize;
            origin = clipCenter;
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (regions == null) return;
            foreach (var region in regions)
            {
                int first = mesh.currentVertCount;
                foreach (var point in region)
                {
                    var offset = Vector2.Scale(size, new Vector2(point.x - origin.x, origin.y - point.y));
                    mesh.AddVert(offset, Color.white, Vector2.zero);
                }
                for (int i = 1; i < region.Length - 1; i++)
                    mesh.AddTriangle(first, first + i, first + i + 1);
            }
        }

        static Vector2[] Region(params float[] coordinates)
        {
            var points = new Vector2[coordinates.Length / 2];
            for (int i = 0; i < points.Length; i++)
                points[i] = new Vector2(coordinates[2 * i], coordinates[2 * i + 1]);
            return points;
        }

        static Vector2[] Ellipse(Vector2 center, Vector2 radius)
        {
            var points = new Vector2[32];
            for (int i = 0; i < points.Length; i++)
            {
                float angle = 2 * Mathf.PI * i / points.Length;
                points[i] = center + Vector2.Scale(radius, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
            }
            return points;
        }
    }
}
