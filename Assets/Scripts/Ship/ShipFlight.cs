using UnityEngine;

namespace BlackHoleGame
{
    // Bobs, sways and shakes the ship model a little. Has no effect on collisions.
    public sealed class ShipFlight : MonoBehaviour
    {
        [SerializeField] private float bobAmount = 0.06f;
        [SerializeField] private float bobSpeed = 2.2f;
        [SerializeField] private float swayAmount = 0.08f;
        [SerializeField] private float swaySpeed = 0.7f;
        [SerializeField] private float bankDegrees = 14f;
        [SerializeField] private float jitterAmount = 0.012f;
        [SerializeField] private float jitterSpeed = 25f;

        private Vector3 startPosition;
        private Quaternion startRotation;
        private float seed;

        private void Awake()
        {
            startPosition = transform.localPosition;
            startRotation = transform.localRotation;
            seed = Random.value * 100f;
        }

        private void Update()
        {
            float time = Time.time;
            float bob = Mathf.Sin(time * bobSpeed) * bobAmount;
            float sway = Noise(0f, time * swaySpeed);
            float jitterX = Noise(10f, time * jitterSpeed) * jitterAmount;
            float jitterY = Noise(20f, time * jitterSpeed) * jitterAmount;
            transform.localPosition = startPosition + new Vector3(sway * swayAmount + jitterX, bob + jitterY, 0f);

            float bank = sway * bankDegrees;
            transform.localRotation = startRotation * Quaternion.Euler(0f, -bank, -bank * 0.35f);
        }

        // From -1 to 1.
        private float Noise(float offset, float time) => Mathf.PerlinNoise(seed + offset, time) * 2f - 1f;
    }
}
