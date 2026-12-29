using UnityEngine;

namespace BlackHoleGame.Editor
{
    // What a slicer returns for every fragment.
    public struct SlicedPiece
    {
        public Vector3 LocalPosition;
        public Mesh Mesh;
        public float Volume; // 1 is a full cell, used for the mass
    }
}
