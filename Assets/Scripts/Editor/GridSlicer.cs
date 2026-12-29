using System.Collections.Generic;
using UnityEngine;

namespace BlackHoleGame.Editor
{
    // Cuts flat obstacles (wall, triangle, bracket) into square cells along X and Y, keeping the full thickness.
    // Only the outline is bevelled, so the pieces lie flush and no seams are visible.
    public static class GridSlicer
    {
        private const float Bevel = 0.05f;
        private const float SmallestPiece = 0.05f; // part of a full cell

        private struct Cut
        {
            public Vector2 Point;
            public Vector2 Normal; // looks outside
        }

        public static List<SlicedPiece> Slice(ObstacleShape shape)
        {
            Vector2 cell = new Vector2(shape.size.x / shape.cellsX, shape.size.y / shape.cellsY);
            Cut[] cuts = GetCuts(shape);

            // Equal cells share one mesh. The key is a set of sides that lie on the outline.
            Dictionary<int, SlicedPiece> sharedPieces = new Dictionary<int, SlicedPiece>();
            List<SlicedPiece> pieces = new List<SlicedPiece>();

            for (int y = 0; y < shape.cellsY; y++)
            {
                for (int x = 0; x < shape.cellsX; x++)
                {
                    if (!HasCell(shape, x, y)) continue;

                    Vector2 center = Vector2.Scale(new Vector2(x + 0.5f, y + 0.5f), cell) - shape.size * 0.5f;
                    List<Vector2> corners = GetCorners(center, cell);
                    List<bool> outline = new List<bool>
                    {
                        !HasCell(shape, x - 1, y), !HasCell(shape, x, y + 1), !HasCell(shape, x + 1, y), !HasCell(shape, x, y - 1)
                    };

                    bool isWhole = true;
                    foreach (Cut cut in cuts) isWhole &= !Clip(corners, outline, cut);

                    float area = GetArea(corners) / (cell.x * cell.y);
                    if (area < SmallestPiece) continue;

                    Vector2 pivot = isWhole ? center : GetMiddle(corners);
                    int key = GetKey(outline);
                    SlicedPiece piece = default;
                    if (!isWhole || !sharedPieces.TryGetValue(key, out piece))
                    {
                        piece.Mesh = BuildMesh(shape, corners, outline, pivot);
                        piece.Volume = Mathf.Max(area, 0.3f);

                        piece.Mesh.name = isWhole ? "Cell_" + key : $"Part_{x}_{y}";
                        if (isWhole) sharedPieces.Add(key, piece);
                    }
                    piece.LocalPosition = pivot;
                    pieces.Add(piece);
                }
            }
            return pieces;
        }

        private static bool HasCell(ObstacleShape shape, int x, int y)
        {
            if (x < 0 || y < 0 || x >= shape.cellsX || y >= shape.cellsY) return false;
            if (shape.shape != ObstacleShape.Kind.Bracket) return true;

            // Open at the top.
            int thickness = shape.bracketThickness;
            return y < thickness || x < thickness || x >= shape.cellsX - thickness;
        }

        // The triangle has its base on the left and points to the right.
        private static Cut[] GetCuts(ObstacleShape shape)
        {
            if (shape.shape != ObstacleShape.Kind.Triangle) return new Cut[0];

            Vector2 tip = new Vector2(shape.size.x * 0.5f, 0f);
            Vector2 normal = new Vector2(shape.size.y * 0.5f, shape.size.x).normalized;
            return new[]
            {
                new Cut { Point = tip, Normal = normal },
                new Cut { Point = tip, Normal = new Vector2(normal.x, -normal.y) }
            };
        }

        // Clockwise from the bottom left corner, side i goes from corner i to the next one.
        private static List<Vector2> GetCorners(Vector2 center, Vector2 cell)
        {
            Vector2 half = cell * 0.5f;
            return new List<Vector2>
            {
                center + new Vector2(-half.x, -half.y), center + new Vector2(-half.x, half.y),
                center + new Vector2(half.x, half.y), center + new Vector2(half.x, -half.y)
            };
        }

        // Removes everything outside the cut. Returns true if something was removed.
        private static bool Clip(List<Vector2> corners, List<bool> outline, Cut cut)
        {
            List<Vector2> newCorners = new List<Vector2>();
            List<bool> newOutline = new List<bool>();
            for (int i = 0; i < corners.Count; i++)
            {
                Vector2 a = corners[i];
                Vector2 b = corners[(i + 1) % corners.Count];
                float distanceA = Vector2.Dot(a - cut.Point, cut.Normal);
                float distanceB = Vector2.Dot(b - cut.Point, cut.Normal);
                bool insideA = distanceA < 0.0001f;
                bool insideB = distanceB < 0.0001f;

                if (insideA)
                {
                    newCorners.Add(a);
                    newOutline.Add(outline[i]);
                }
                if (insideA == insideB) continue;

                newCorners.Add(Vector2.Lerp(a, b, distanceA / (distanceA - distanceB)));
                newOutline.Add(insideA || outline[i]);
            }
            if (newCorners.Count == corners.Count && !newCorners.Exists(corner => !corners.Contains(corner))) return false;

            corners.Clear();
            corners.AddRange(newCorners);
            outline.Clear();
            outline.AddRange(newOutline);
            return true;
        }

        private static Mesh BuildMesh(ObstacleShape shape, List<Vector2> corners, List<bool> outline, Vector2 pivot)
        {
            float front = -shape.depth * 0.5f;
            float back = shape.depth * 0.5f;
            int count = corners.Count;
            List<Vector3> vertices = new List<Vector3>();
            List<Color> colors = new List<Color>();
            List<int> triangles = new List<int>();

            Vector2[] inner = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                int previous = (i + count - 1) % count;
                inner[i] = MoveInside(corners, i, outline[previous] ? Bevel : 0f, outline[i] ? Bevel : 0f);
            }

            Vector3 At(Vector2 point, float z) => new Vector3(point.x - pivot.x, point.y - pivot.y, z);
            void AddFace(Color color, params Vector3[] points)
            {
                int start = vertices.Count;
                foreach (Vector3 point in points)
                {
                    vertices.Add(point);
                    colors.Add(color.linear);
                }
                for (int i = 2; i < points.Length; i++) triangles.AddRange(new[] { start, start + i - 1, start + i });
            }

            Vector3[] frontFace = new Vector3[count];
            Vector3[] backFace = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                frontFace[i] = At(inner[i], front);
                backFace[count - 1 - i] = At(corners[i], back);
            }
            AddFace(shape.frontColor, frontFace);
            AddFace(shape.sideColor, backFace);

            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                float edge = outline[i] ? front + Bevel : front;
                if (edge > front) AddFace(shape.edgeColor, At(inner[next], front), At(inner[i], front), At(corners[i], edge), At(corners[next], edge));

                // The outer sides have the colour of the wall, the cut ones show what is inside.
                Color color = outline[i] ? shape.sideColor : shape.cutColor;
                AddFace(color, At(corners[next], edge), At(corners[i], edge), At(corners[i], back), At(corners[next], back));
            }

            Mesh mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Shifts a corner so that both of its sides move inside by the given distances.
        private static Vector2 MoveInside(List<Vector2> corners, int index, float previousSide, float nextSide)
        {
            Vector2 corner = corners[index];
            Vector2 before = (corner - corners[(index + corners.Count - 1) % corners.Count]).normalized;
            Vector2 after = (corners[(index + 1) % corners.Count] - corner).normalized;
            float sin = after.x * before.y - after.y * before.x;
            if (sin < 0.05f) return corner;

            return corner + (after * previousSide - before * nextSide) / sin;
        }

        private static float GetArea(List<Vector2> corners)
        {
            float area = 0f;
            for (int i = 0; i < corners.Count; i++)
            {
                Vector2 a = corners[i];
                Vector2 b = corners[(i + 1) % corners.Count];
                area += b.x * a.y - a.x * b.y;
            }
            return area * 0.5f;
        }

        private static Vector2 GetMiddle(List<Vector2> corners)
        {
            Vector2 sum = Vector2.zero;
            foreach (Vector2 corner in corners) sum += corner;
            return sum / corners.Count;
        }

        private static int GetKey(List<bool> outline)
        {
            int key = 0;
            for (int i = 0; i < outline.Count; i++)
            {
                if (outline[i]) key |= 1 << i;
            }
            return key;
        }
    }
}
