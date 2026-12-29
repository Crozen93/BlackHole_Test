using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlackHoleGame.Editor
{
    [CustomEditor(typeof(ObstacleShape))]
    public sealed class ObstacleShapeEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (GUILayout.Button("Slice")) ObstacleBaker.Bake((ObstacleShape)target);
        }
    }

    // Cuts the obstacle into fragments and builds one solid mesh out of them.
    public static class ObstacleBaker
    {
        private const string MeshFolder = "Assets/Meshes";

        public static void Bake(ObstacleShape shape)
        {
            Transform root = shape.transform;
            RemoveChild(root, "Fragments");
            RemoveChild(root, "Whole");

            List<SlicedPiece> pieces = SliceShape(shape);
            Fragment[] fragments = CreateFragments(shape, pieces);
            FindNeighbours(fragments);

            GameObject whole = new GameObject("Whole");
            whole.transform.SetParent(root, false);
            whole.AddComponent<MeshFilter>().sharedMesh = SaveMeshes(shape, pieces);

            if (!root.TryGetComponent(out FragmentedObstacle obstacle)) obstacle = root.gameObject.AddComponent<FragmentedObstacle>();
            obstacle.Setup(AddRenderer(whole, shape.material), fragments);

            EditorUtility.SetDirty(obstacle);
            EditorUtility.SetDirty(shape);
        }

        private static List<SlicedPiece> SliceShape(ObstacleShape shape)
        {
            if (shape.shape == ObstacleShape.Kind.Ball) return BallSlicer.Slice(shape);
            return GridSlicer.Slice(shape);
        }

        private static Fragment[] CreateFragments(ObstacleShape shape, List<SlicedPiece> pieces)
        {
            Transform parent = new GameObject("Fragments").transform;
            parent.SetParent(shape.transform, false);

            Fragment[] fragments = new Fragment[pieces.Count];
            for (int i = 0; i < pieces.Count; i++)
            {
                GameObject piece = new GameObject("F_" + i);
                piece.transform.SetParent(parent, false);
                piece.transform.localPosition = pieces[i].LocalPosition;
                piece.AddComponent<MeshFilter>().sharedMesh = pieces[i].Mesh;

                MeshRenderer view = AddRenderer(piece, shape.material);
                view.enabled = false;
                fragments[i] = piece.AddComponent<Fragment>();
                fragments[i].Setup(view, shape.massPerFragment * pieces[i].Volume);
            }
            return fragments;
        }

        private static MeshRenderer AddRenderer(GameObject target, Material material)
        {
            MeshRenderer view = target.AddComponent<MeshRenderer>();
            view.sharedMaterial = material;
            view.shadowCastingMode = ShadowCastingMode.Off;
            return view;
        }

        // Neighbours are pieces that touch each other. If some point right next to a piece
        // belongs to no other piece, the piece is on the edge.
        public static void FindNeighbours(Fragment[] fragments)
        {
            Rect[] rects = new Rect[fragments.Length];
            for (int i = 0; i < fragments.Length; i++)
            {
                Bounds bounds = fragments[i].GetComponent<MeshFilter>().sharedMesh.bounds;
                Vector2 corner = bounds.min + fragments[i].transform.localPosition;
                rects[i] = new Rect(corner, bounds.size);
            }

            for (int i = 0; i < fragments.Length; i++)
            {
                Rect wide = Grow(rects[i], 0.03f);
                List<Fragment> neighbours = new List<Fragment>();
                for (int k = 0; k < fragments.Length; k++)
                {
                    if (k != i && wide.Overlaps(rects[k])) neighbours.Add(fragments[k]);
                }
                fragments[i].SetNeighbours(neighbours.ToArray(), IsOnEdge(rects, i));
                EditorUtility.SetDirty(fragments[i]);
            }
        }

        private static bool IsOnEdge(Rect[] rects, int index)
        {
            Rect wide = Grow(rects[index], 0.06f);
            for (int x = 0; x <= 2; x++)
            {
                for (int y = 0; y <= 2; y++)
                {
                    if (x == 1 && y == 1) continue;

                    Vector2 point = wide.min + new Vector2(wide.width * x, wide.height * y) * 0.5f;
                    if (!System.Array.Exists(rects, rect => rect.Contains(point))) return true;
                }
            }
            return false;
        }

        private static Rect Grow(Rect rect, float margin)
        {
            return new Rect(rect.xMin - margin, rect.yMin - margin, rect.width + margin * 2f, rect.height + margin * 2f);
        }

        // The pieces are stored inside the same asset as the solid mesh.
        private static Mesh SaveMeshes(ObstacleShape shape, List<SlicedPiece> pieces)
        {
            CombineInstance[] parts = new CombineInstance[pieces.Count];
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i].mesh = pieces[i].Mesh;
                parts[i].transform = Matrix4x4.Translate(pieces[i].LocalPosition);
            }

            Mesh whole = new Mesh { name = shape.name + "_Whole", indexFormat = IndexFormat.UInt32 };
            whole.CombineMeshes(parts);

            string path = AssetDatabase.GetAssetPath(shape.bakedWholeMesh);
            if (string.IsNullOrEmpty(path)) path = AssetDatabase.GenerateUniqueAssetPath($"{MeshFolder}/{whole.name}.asset");
            else AssetDatabase.DeleteAsset(path);

            AssetDatabase.CreateAsset(whole, path);
            foreach (SlicedPiece piece in pieces)
            {
                // Equal cells share one mesh, so it can be there already.
                if (!AssetDatabase.Contains(piece.Mesh)) AssetDatabase.AddObjectToAsset(piece.Mesh, whole);
            }
            AssetDatabase.SaveAssets();
            shape.bakedWholeMesh = whole;
            return whole;
        }

        private static void RemoveChild(Transform root, string childName)
        {
            Transform child = root.Find(childName);
            if (child != null) Object.DestroyImmediate(child.gameObject);
        }
    }
}
