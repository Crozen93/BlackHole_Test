using UnityEngine;

namespace BlackHoleGame
{
    // Settings for the slicer. Used only in the editor: change them and press "Slice" in the inspector.
    public sealed class ObstacleShape : MonoBehaviour
    {
        public enum Kind { Wall, Triangle, Bracket, Ball }

        public Kind shape;
        public Vector2 size = new Vector2(3f, 3f);
        [Min(0.05f)] public float depth = 1f;
        [Tooltip("One piece per cell")]
        [Min(1)] public int cellsX = 12;
        [Min(1)] public int cellsY = 12;
        [Min(0.01f)] public float massPerFragment = 1f;
        public Material material;

        [Tooltip("Bracket only, in cells")]
        [Min(1)] public int bracketThickness = 2;
        [Tooltip("Ball only, changes the shape of the pieces")]
        public int seed = 1;

        [Header("Colours. Alpha 0 - glows, 1 - lit by the light")]
        public Color frontColor = new Color(0.2f, 0.18f, 0.35f);
        public Color edgeColor = new Color(1f, 0.2f, 0.6f, 0f);
        public Color sideColor = new Color(0.08f, 0.06f, 0.18f);
        public Color cutColor = new Color(1f, 0.7f, 0.35f, 0.5f);

        [HideInInspector] public Mesh bakedWholeMesh;
    }
}
