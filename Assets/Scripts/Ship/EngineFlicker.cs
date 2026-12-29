using UnityEngine;

namespace BlackHoleGame
{
    // Makes the engine flame longer and shorter at random.
    public sealed class EngineFlicker : MonoBehaviour
    {
        [SerializeField] private float amount = 0.25f;
        [SerializeField] private float speed = 18f;

        private Vector3 startScale;
        private float seed;

        private void Awake()
        {
            startScale = transform.localScale;
            seed = Random.value * 100f;
        }

        private void Update()
        {
            float noise = Mathf.PerlinNoise(seed, Time.time * speed) * 2f - 1f;
            transform.localScale = new Vector3(startScale.x, startScale.y * (1f + noise * amount), startScale.z);
        }
    }
}
