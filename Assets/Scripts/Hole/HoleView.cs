using UnityEngine;

namespace BlackHoleGame
{
    // The look of the hole: size of the lens, the glow behind it and sparks for every absorbed piece.
    // Only reads BlackHole and has no effect on the game itself.
    public sealed class HoleView : MonoBehaviour
    {
        private static readonly int velocityId = Shader.PropertyToID("_Velocity");
        private static readonly int horizonId = Shader.PropertyToID("_Horizon");

        [SerializeField] private AbsorptionSystem absorption;
        [SerializeField] private BlackHole hole;
        [SerializeField] private Renderer lens;
        [Tooltip("Size of the black disc compared to the disc radius from the config")]
        [SerializeField] private float horizonSize = 0.75f;
        [Tooltip("How fast the glow behind the hole follows its movement")]
        [SerializeField] private float trailSharpness = 12f;

        [Header("Swallow")]
        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private int sparksPerPiece = 2;
        [SerializeField] private float punch = 0.03f;
        [SerializeField] private float maxPunch = 0.25f;
        [SerializeField] private float punchRecovery = 10f;

        private MaterialPropertyBlock block;
        private Vector2 trail;
        // Grows a little with every absorbed piece and then goes back to zero.
        private float extraScale;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            block.SetFloat(horizonId, hole.Config.DiscRadius * horizonSize / hole.Config.OuterRadius);
        }

        private void OnEnable() => absorption.FragmentAbsorbed += OnFragmentAbsorbed;

        private void OnDisable() => absorption.FragmentAbsorbed -= OnFragmentAbsorbed;

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            extraScale *= Mathf.Exp(-punchRecovery * dt);
            float size = hole.Config.OuterRadius * 2f * (1f + extraScale);
            lens.transform.localScale = new Vector3(size, size, 1f);

            Vector2 velocity = (hole.Position - hole.PreviousPosition) / dt;
            trail = Vector2.Lerp(trail, velocity, 1f - Mathf.Exp(-trailSharpness * dt));
            block.SetVector(velocityId, trail);
            lens.SetPropertyBlock(block);
        }

        private void OnFragmentAbsorbed()
        {
            extraScale = Mathf.Min(extraScale + punch, maxPunch);
            sparks.Emit(sparksPerPiece);
        }
    }
}
