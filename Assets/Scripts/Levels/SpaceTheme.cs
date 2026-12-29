using UnityEngine;

namespace BlackHoleGame
{
    // Colours of the sky for one level.
    [CreateAssetMenu(menuName = "Black Hole Game/Space Theme", fileName = "Theme")]
    public sealed class SpaceTheme : ScriptableObject
    {
        [Header("Background")]
        public Color deep = new Color(0.015f, 0.01f, 0.05f);
        public Color nebulaA = new Color(0.45f, 0.12f, 0.6f);
        public Color nebulaB = new Color(0.08f, 0.2f, 0.6f);
        [Range(0f, 2f)] public float nebulaIntensity = 0.9f;
        [Tooltip("Gives every theme its own shape of clouds")]
        public float nebulaSeed;
        public float scrollSpeed = 0.02f;

        [Header("Stars")]
        public Color starColorA = new Color(0.75f, 0.85f, 1f);
        public Color starColorB = new Color(1f, 0.9f, 0.75f);
        [Min(0.1f)] public float starSpeed = 1f;
    }
}
