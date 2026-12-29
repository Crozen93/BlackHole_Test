using UnityEngine;

namespace BlackHoleGame
{
    // All settings of the hole in one asset, so the feel of the game is tuned without touching the code.
    // The zones from the outside in: outer (pieces break off one by one), disc (break off at once), inner (gone).
    [CreateAssetMenu(menuName = "Black Hole Game/Hole Config", fileName = "HoleConfig")]
    public sealed class HoleConfig : ScriptableObject
    {
        [Header("Control")]
        [SerializeField, Min(0.1f)] private float dragSensitivity = 1.3f;
        [SerializeField, Min(1f)] private float followSharpness = 45f;
        [SerializeField, Min(0f)] private float screenMargin = 0.6f;

        [Header("Zones")]
        [Tooltip("Pieces start to break off inside this radius")]
        [SerializeField, Min(0.1f)] private float outerRadius = 1.6f;
        [Tooltip("The visible disc. Everything it passes over breaks off at once")]
        [SerializeField, Min(0.1f)] private float discRadius = 0.7f;
        [Tooltip("Pieces that get here are gone")]
        [SerializeField, Min(0.05f)] private float innerRadius = 0.3f;
        [Tooltip("How often pieces break off in the outer zone, per second near the disc")]
        [SerializeField, Min(0f)] private float tearRate = 12f;

        [Header("Flight")]
        [SerializeField, Min(0f)] private float pull = 12f;
        [Tooltip("The pull grows by this factor every second: a piece starts slowly, then falls faster and faster")]
        [SerializeField, Min(0f)] private float pullGrowth = 16f;
        [SerializeField] private float swirl = 10f;
        [SerializeField, Min(0f)] private float damping = 8f;
        [SerializeField, Min(1f)] private float maxSpeed = 22f;
        [Tooltip("Part of the hole speed a piece gets when the disc hits it")]
        [SerializeField, Range(0f, 1f)] private float inheritedSpeed = 0.4f;
        [SerializeField] private float spinSpeed = 240f;
        [SerializeField, Range(0f, 1f)] private float minScale = 0.15f;
        [Tooltip("How much a piece is stretched along its path near the disc")]
        [SerializeField, Min(0f)] private float stretch = 1.2f;

        public float DragSensitivity => dragSensitivity;
        public float FollowSharpness => followSharpness;
        public float ScreenMargin => screenMargin;
        public float OuterRadius => outerRadius;
        public float DiscRadius => discRadius;
        public float InnerRadius => innerRadius;
        public float TearRate => tearRate;
        public float Pull => pull;
        public float PullGrowth => pullGrowth;
        public float Swirl => swirl;
        public float Damping => damping;
        public float MaxSpeed => maxSpeed;
        public float InheritedSpeed => inheritedSpeed;
        public float SpinSpeed => spinSpeed;
        public float MinScale => minScale;
        public float Stretch => stretch;

        // The zones must stay inside each other.
        private void OnValidate()
        {
            discRadius = Mathf.Min(discRadius, outerRadius);
            innerRadius = Mathf.Min(innerRadius, discRadius);
        }
    }
}
