using System.Collections.Generic;
using System.Linq;
using BlackHoleGame.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BlackHoleGame.Tests
{
    public sealed class ObstacleTests
    {
        private ObstacleShape shape;

        [SetUp]
        public void SetUp()
        {
            shape = new GameObject("Shape").AddComponent<ObstacleShape>();
            shape.size = new Vector2(2f, 2f);
            shape.cellsX = shape.cellsY = 8;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(shape.gameObject);

        [Test]
        public void Prefab_IsSliced([Values("Wall", "Bar", "Triangle", "Bracket", "Ball")] string prefabName)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/{prefabName}.prefab");
            IReadOnlyList<Fragment> fragments = prefab.GetComponentInChildren<FragmentedObstacle>().Fragments;

            Assert.IsNotEmpty(fragments);
            foreach (Fragment fragment in fragments) Assert.IsNotNull(fragment.GetComponent<MeshFilter>().sharedMesh, fragment.name);
            Assert.IsTrue(fragments.Any(fragment => fragment.IsExposed), "the hole has nothing to start with");
        }

        [Test]
        public void Wall_IsCutIntoAllCells()
        {
            Assert.AreEqual(64, GridSlicer.Slice(shape).Count);
        }

        [Test]
        public void Wall_SharesMeshesOfEqualCells()
        {
            // Corners, sides and the middle.
            Assert.AreEqual(9, GridSlicer.Slice(shape).Select(piece => piece.Mesh).Distinct().Count());
        }

        [Test]
        public void Bracket_IsEmptyInside()
        {
            shape.shape = ObstacleShape.Kind.Bracket;
            shape.bracketThickness = 2;

            // Everything except the opening: 4 cells wide, 6 cells high.
            Assert.AreEqual(64 - 24, GridSlicer.Slice(shape).Count);
        }

        [Test]
        public void Ball_PiecesStayInsideTheBall()
        {
            shape.shape = ObstacleShape.Kind.Ball;
            shape.depth = 2f;
            List<SlicedPiece> pieces = BallSlicer.Slice(shape);

            Assert.IsNotEmpty(pieces);
            foreach (SlicedPiece piece in pieces)
            {
                foreach (Vector3 vertex in piece.Mesh.vertices) Assert.LessOrEqual((vertex + piece.LocalPosition).magnitude, 1.01f);
            }
        }
    }
}
