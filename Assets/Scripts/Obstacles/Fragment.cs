using UnityEngine;

namespace BlackHoleGame
{
    // One piece of an obstacle. Neighbours and the edge flag are filled in by the slicer in the editor.
    public sealed class Fragment : MonoBehaviour
    {
        // The same bits are read in Neon.shader.
        private const uint LeftFlag = 1u << 24;
        private const uint RightFlag = 1u << 25;
        private const uint BottomFlag = 1u << 26;
        private const uint TopFlag = 1u << 27;
        private const uint TornFlag = 1u << 28;
        private const uint PieceFlag = 1u << 29;

        [SerializeField] private MeshRenderer view;
        [SerializeField, Min(0.1f)] private float mass = 1f;
        [SerializeField] private Fragment[] neighbours;
        [SerializeField] private bool onEdge;

        private Vector2 place;
        // What the shader needs to know about this piece, see PackPlace.
        private uint look;

        public float Mass => mass;
        public float Radius { get; private set; }
        public bool IsTorn { get; private set; }

        // Only pieces with a free side can break off, so the hole eats the obstacle from its edge.
        public bool IsExposed
        {
            get
            {
                if (onEdge) return true;
                foreach (Fragment neighbour in neighbours)
                {
                    if (neighbour.IsTorn) return true;
                }
                return false;
            }
        }

        public void Setup(MeshRenderer meshRenderer, float pieceMass)
        {
            view = meshRenderer;
            mass = pieceMass;
        }

        public void SetNeighbours(Fragment[] pieces, bool isOnEdge)
        {
            neighbours = pieces;
            onEdge = isOnEdge;
        }

        private void Awake()
        {
            Vector3 size = view.localBounds.extents;
            Radius = (size.x + size.y) * 0.5f;
            place = transform.localPosition;
            look = PackPlace(place);
            view.SetShaderUserValue(look);
        }

        public Vector2 ClosestPoint(Vector2 point)
        {
            Bounds bounds = view.localBounds;
            Vector3 local = transform.InverseTransformPoint(point);
            local.x = Mathf.Clamp(local.x, bounds.min.x, bounds.max.x);
            local.y = Mathf.Clamp(local.y, bounds.min.y, bounds.max.y);
            return transform.TransformPoint(local);
        }

        // Hidden until the obstacle breaks, before that the whole mesh is drawn instead.
        public void SetVisible(bool visible) => view.enabled = visible;

        public void TearOff(Transform newParent)
        {
            IsTorn = true;
            look |= TornFlag;
            view.SetShaderUserValue(look);
            foreach (Fragment neighbour in neighbours) neighbour.OpenSide(place - neighbour.place);

            transform.SetParent(newParent, true);
        }

        // The shader draws a bright line along the sides where the neighbour is gone.
        private void OpenSide(Vector2 direction)
        {
            float x = Mathf.Abs(direction.x);
            float y = Mathf.Abs(direction.y);
            if (x > y * 1.5f) look |= direction.x < 0f ? LeftFlag : RightFlag;
            else if (y > x * 1.5f) look |= direction.y < 0f ? BottomFlag : TopFlag;
            view.SetShaderUserValue(look);
        }

        // Pieces share meshes, so the shader needs the place of the piece to continue the pattern of the obstacle:
        // 12 bits for X, 12 bits for Y, then the flags.
        private static uint PackPlace(Vector2 position)
        {
            uint x = (uint)Mathf.RoundToInt((position.x + 8f) * 256f);
            uint y = (uint)Mathf.RoundToInt((position.y + 8f) * 256f);
            return x | (y << 12) | PieceFlag;
        }
    }
}
