using System.Collections.Generic;
using UnityEngine;

namespace BlackHoleGame.Editor
{
    // Cuts a ball into uneven pieces: a Voronoi diagram with one random point in every cell of the grid.
    public static class BallSlicer
    {
        private const int Rings = 3; // rows of vertices from the middle of a piece to its outline
        private const int EdgeSegments = 2;
        private const float Jitter = 0.9f; // 0 - regular grid
        private const float SmallestVolume = 0.15f;

        public static List<SlicedPiece> Slice(ObstacleShape shape)
        {
            Vector2[,] seeds = GetSeeds(shape);
            List<SlicedPiece> pieces = new List<SlicedPiece>();
            for (int y = 0; y < shape.cellsY; y++)
            {
                for (int x = 0; x < shape.cellsX; x++)
                {
                    List<Vector2> cell = GetCell(seeds, x, y, shape.size * 0.5f);
                    if (cell.Count < 3 || !TryBuildPiece(shape, cell, out SlicedPiece piece)) continue;

                    piece.Mesh.name = $"Piece_{x}_{y}";
                    pieces.Add(piece);
                }
            }
            return pieces;
        }

        private static Vector2[,] GetSeeds(ObstacleShape shape)
        {
            System.Random random = new System.Random(shape.seed);
            Vector2 cell = new Vector2(shape.size.x / shape.cellsX, shape.size.y / shape.cellsY);
            Vector2[,] seeds = new Vector2[shape.cellsX, shape.cellsY];
            for (int y = 0; y < shape.cellsY; y++)
            {
                for (int x = 0; x < shape.cellsX; x++)
                {
                    float shiftX = ((float)random.NextDouble() - 0.5f) * Jitter;
                    float shiftY = ((float)random.NextDouble() - 0.5f) * Jitter;
                    seeds[x, y] = Vector2.Scale(new Vector2(x + 0.5f + shiftX, y + 0.5f + shiftY), cell) - shape.size * 0.5f;
                }
            }
            return seeds;
        }

        // Starts with the whole square and cuts off everything that is closer to another point.
        private static List<Vector2> GetCell(Vector2[,] seeds, int cellX, int cellY, Vector2 half)
        {
            Vector2 seed = seeds[cellX, cellY];
            List<Vector2> cell = new List<Vector2>
            {
                new Vector2(-half.x, -half.y), new Vector2(half.x, -half.y), new Vector2(half.x, half.y), new Vector2(-half.x, half.y)
            };

            for (int y = Mathf.Max(0, cellY - 2); y <= Mathf.Min(seeds.GetLength(1) - 1, cellY + 2); y++)
            {
                for (int x = Mathf.Max(0, cellX - 2); x <= Mathf.Min(seeds.GetLength(0) - 1, cellX + 2); x++)
                {
                    if (x == cellX && y == cellY) continue;

                    Vector2 other = seeds[x, y];
                    cell = Clip(cell, (seed + other) * 0.5f, other - seed);
                }
            }
            return cell;
        }

        // Keeps the part that lies behind the line.
        private static List<Vector2> Clip(List<Vector2> corners, Vector2 linePoint, Vector2 lineNormal)
        {
            List<Vector2> result = new List<Vector2>();
            for (int i = 0; i < corners.Count; i++)
            {
                Vector2 a = corners[i];
                Vector2 b = corners[(i + 1) % corners.Count];
                float distanceA = Vector2.Dot(a - linePoint, lineNormal);
                float distanceB = Vector2.Dot(b - linePoint, lineNormal);

                if (distanceA <= 0f) result.Add(a);
                if (distanceA < 0f != distanceB < 0f) result.Add(Vector2.Lerp(a, b, distanceA / (distanceA - distanceB)));
            }
            return result;
        }

        private static bool TryBuildPiece(ObstacleShape shape, List<Vector2> cell, out SlicedPiece piece)
        {
            piece = default;
            float radius = shape.size.x * 0.5f;
            Vector2 pivot = GetMiddle(cell);
            Vector2[] points = GetPoints(cell, pivot, radius, out bool touchesBall);
            if (!touchesBall) return false;

            MeshData data = new MeshData();
            int count = cell.Count * EdgeSegments;
            int[] front = new int[points.Length];
            int[] back = new int[points.Length];
            float thickness = 0f;
            for (int i = 0; i < points.Length; i++)
            {
                float z = Mathf.Sqrt(Mathf.Max(radius * radius - points[i].sqrMagnitude, 0.0001f));
                Vector2 local = points[i] - pivot;
                front[i] = data.AddVertex(new Vector3(local.x, local.y, -z), new Vector3(points[i].x, points[i].y, -z), shape.frontColor);
                back[i] = data.AddVertex(new Vector3(local.x, local.y, z), new Vector3(points[i].x, points[i].y, z), shape.sideColor);
                thickness += z * 2f;
            }

            AddSurface(data, front, count, Vector3.back);
            AddSurface(data, back, count, Vector3.forward);
            AddWalls(data, front, back, count, shape.cutColor);

            piece.LocalPosition = pivot;
            piece.Mesh = data.CreateMesh();
            piece.Volume = Mathf.Max(SmallestVolume, thickness / (points.Length * shape.depth));
            return true;
        }

        // The middle point and then the rings. Points outside the ball are moved to its edge.
        private static Vector2[] GetPoints(List<Vector2> cell, Vector2 middle, float radius, out bool touchesBall)
        {
            int count = cell.Count * EdgeSegments;
            Vector2[] points = new Vector2[1 + Rings * count];
            points[0] = middle;
            for (int i = 0; i < count; i++)
            {
                Vector2 a = cell[i / EdgeSegments];
                Vector2 b = cell[(i / EdgeSegments + 1) % cell.Count];
                Vector2 onOutline = Vector2.Lerp(a, b, (float)(i % EdgeSegments) / EdgeSegments);
                for (int ring = 1; ring <= Rings; ring++)
                {
                    points[GetIndex(ring, i, count)] = Vector2.Lerp(middle, onOutline, (float)ring / Rings);
                }
            }

            touchesBall = false;
            for (int i = 0; i < points.Length; i++)
            {
                if (points[i].magnitude < radius) touchesBall = true;
                else points[i] = points[i].normalized * (radius * 0.999f);
            }
            return points;
        }

        private static int GetIndex(int ring, int i, int count) => ring == 0 ? 0 : 1 + (ring - 1) * count + i % count;

        private static void AddSurface(MeshData data, int[] vertices, int count, Vector3 facing)
        {
            for (int ring = 0; ring < Rings; ring++)
            {
                for (int i = 0; i < count; i++)
                {
                    int a = vertices[GetIndex(ring, i, count)];
                    int b = vertices[GetIndex(ring + 1, i, count)];
                    int c = vertices[GetIndex(ring + 1, i + 1, count)];
                    int d = vertices[GetIndex(ring, i + 1, count)];
                    data.AddTriangle(a, b, c, facing);
                    if (ring > 0) data.AddTriangle(a, c, d, facing);
                }
            }
        }

        // Flat sides of the piece, they are visible after the neighbours are gone.
        private static void AddWalls(MeshData data, int[] front, int[] back, int count, Color color)
        {
            for (int i = 0; i < count; i++)
            {
                int current = GetIndex(Rings, i, count);
                int next = GetIndex(Rings, i + 1, count);
                Vector3 a = data.GetPosition(front[current]);
                Vector3 b = data.GetPosition(front[next]);
                Vector3 side = b - a;
                Vector3 normal = new Vector3(side.y, -side.x, 0f).normalized;
                if (Vector3.Dot(normal, a + b) < 0f) normal = -normal;

                int frontA = data.AddVertex(a, normal, color);
                int frontB = data.AddVertex(b, normal, color);
                int backB = data.AddVertex(data.GetPosition(back[next]), normal, color);
                int backA = data.AddVertex(data.GetPosition(back[current]), normal, color);
                data.AddTriangle(frontA, frontB, backB, normal);
                data.AddTriangle(frontA, backB, backA, normal);
            }
        }

        private static Vector2 GetMiddle(List<Vector2> corners)
        {
            Vector2 sum = Vector2.zero;
            foreach (Vector2 corner in corners) sum += corner;
            return sum / corners.Count;
        }

        private sealed class MeshData
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector3> normals = new List<Vector3>();
            private readonly List<Color> colors = new List<Color>();
            private readonly List<int> triangles = new List<int>();

            public Vector3 GetPosition(int index) => vertices[index];

            public int AddVertex(Vector3 position, Vector3 normal, Color color)
            {
                vertices.Add(position);
                normals.Add(normal.normalized);
                colors.Add(color.linear);
                return vertices.Count - 1;
            }

            // Picks the order of the vertices so that the triangle is visible from the given side.
            public void AddTriangle(int a, int b, int c, Vector3 facing)
            {
                Vector3 cross = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                if (cross.sqrMagnitude < 1e-12f) return;

                bool isFlipped = Vector3.Dot(cross, facing) < 0f;
                triangles.Add(a);
                triangles.Add(isFlipped ? c : b);
                triangles.Add(isFlipped ? b : c);
            }

            public Mesh CreateMesh()
            {
                Mesh mesh = new Mesh();
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
