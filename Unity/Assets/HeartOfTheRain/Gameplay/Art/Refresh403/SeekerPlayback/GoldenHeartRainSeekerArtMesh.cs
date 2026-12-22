using System;
using System.Collections.Generic;

namespace GoldenHeart.Match3
{
    internal readonly struct RainSeekerArtVertex
    {
        public readonly float X, Y;
        public readonly int Side;
        public readonly bool Echo;
        private readonly float weight, jointX, jointY;

        public RainSeekerArtVertex(float x, float y, int side, bool echo, float weight, float jointX, float jointY)
        {
            X = x;
            Y = y;
            Side = side;
            Echo = echo;
            this.weight = weight;
            this.jointX = jointX;
            this.jointY = jointY;
        }

        public void Project(RainSeekerWingStroke stroke, out float x, out float y)
        {
            float dx = (X - jointX) * stroke.Span;
            float dy = jointY - Y;
            float turnedX = jointX + dx * stroke.Cos - dy * stroke.Sin;
            float turnedY = jointY - dx * stroke.Sin - dy * stroke.Cos;
            x = X + (turnedX - X) * weight;
            y = Y + (turnedY - Y) * weight;
        }
    }

    internal static class GoldenHeartRainSeekerArtMesh
    {
        public const int ArtSize = 512;

        // Left and right gold/blue seams sampled from the supplied 512 px illustration.
        // A small overlap behind the front shell keeps each hinge covered during the stroke.
        private static readonly (int Y, int Left, int Right)[] Seams =
        {
            (0, 168, 344), (48, 168, 344), (73, 172, 340), (93, 171, 341),
            (114, 166, 346), (134, 161, 351), (150, 157, 355), (165, 152, 361),
            (177, 156, 356), (184, 153, 358), (195, 147, 364), (207, 143, 370),
            (222, 136, 378), (236, 129, 384), (249, 122, 389), (262, 117, 394),
            (276, 113, 397), (289, 111, 400), (300, 109, 402), (309, 107, 404),
            (317, 105, 406), (330, 100, 412), (352, 0, 512), (512, 0, 512)
        };

        // Anchors along the edge of the approved Golden Seeker shell.
        private static readonly (int Y, int Left, int Right)[] GoldenSeams =
        {
            (0, 175, 337), (48, 175, 337), (70, 174, 339), (96, 174, 339),
            (120, 171, 343), (144, 160, 353), (160, 155, 359), (173, 156, 357),
            (182, 153, 360), (194, 146, 367), (208, 138, 375), (222, 132, 381),
            (236, 125, 388), (250, 119, 393), (265, 114, 399), (279, 110, 403),
            (292, 107, 406), (307, 105, 408), (319, 103, 410), (332, 101, 413),
            (354, 0, 512), (512, 0, 512)
        };

        public static readonly RainSeekerArtVertex[] Vertices;
        public static readonly int[] Triangles;
        public static readonly RainSeekerArtVertex[] GoldenVertices;
        public static readonly int[] GoldenTriangles;

        static GoldenHeartRainSeekerArtMesh()
        {
            (Vertices, Triangles) = Build(Seams, 135f, 377f, 239f);
            (GoldenVertices, GoldenTriangles) = Build(GoldenSeams, 130f, 383f, 246f);
        }

        private static (RainSeekerArtVertex[] Vertices, int[] Triangles) Build(
            (int Y, int Left, int Right)[] seams, float leftJoint, float rightJoint, float jointY)
        {
            var vertices = new List<RainSeekerArtVertex>();
            var triangles = new List<int>();
            AddStrip(vertices, triangles, seams, -1, true, leftJoint, jointY);
            AddStrip(vertices, triangles, seams, 1, true, rightJoint, jointY);
            AddStrip(vertices, triangles, seams, -1, false, leftJoint, jointY);
            AddStrip(vertices, triangles, seams, 1, false, rightJoint, jointY);
            AddStrip(vertices, triangles, seams, 0, false, 256f, jointY);
            return (vertices.ToArray(), triangles.ToArray());
        }

        private static void AddStrip(List<RainSeekerArtVertex> vertices, List<int> triangles,
            (int Y, int Left, int Right)[] seams, int side, bool echo, float jointX, float jointY)
        {
            int first = vertices.Count;
            int columns = side == 0 ? 2 : 5;
            for (int row = 0; row < seams.Length; row++)
            {
                var (y, left, right) = seams[row];
                int inner = side < 0 ? left : right;
                float firstX = side < 0 ? Math.Min(ArtSize, inner + 4) : side > 0 ? Math.Max(0, inner - 4) : left;
                float lastX = side < 0 ? 0f : side > 0 ? ArtSize : right;
                float tip = Math.Max(0f, Math.Abs(y - jointY) - 64f) / 91f;

                for (int column = 0; column < columns; column++)
                {
                    float x = firstX + (lastX - firstX) * (column / (float)(columns - 1));
                    float reach = Math.Max(0f, side * (x - inner)) / 84f;
                    // Pin the seam to the shell where the wing attaches. The outer feathers turn freely.
                    float weight = side == 0 ? 0f : Math.Min(1f, Math.Max(reach, tip));
                    weight = weight * weight * (3f - 2f * weight);
                    vertices.Add(new RainSeekerArtVertex(x, y, side, echo, weight, jointX, jointY));
                }
            }

            for (int row = 0; row + 1 < seams.Length; row++)
            for (int column = 0; column + 1 < columns; column++)
            {
                int corner = first + row * columns + column;
                triangles.Add(corner);
                triangles.Add(corner + columns);
                triangles.Add(corner + 1);
                triangles.Add(corner + 1);
                triangles.Add(corner + columns);
                triangles.Add(corner + columns + 1);
            }
        }
    }
}
