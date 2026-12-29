using System;
using UnityEngine;

namespace BlackHoleGame
{
    // The thing the player protects. It looks like a small ship, but plays the role of the balloon.
    public sealed class Balloon : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float radius = 0.45f;
        [SerializeField] private GameObject visual;

        private bool popped;

        public event Action Popped;

        private void Update()
        {
            if (popped) return;

            // Torn off pieces are not checked: the hole never lets them go, so they are safe.
            foreach (FragmentedObstacle obstacle in FragmentedObstacle.Active)
            {
                if (!obstacle.Touches(transform.position, radius)) continue;

                popped = true;
                visual.SetActive(false);
                Popped?.Invoke();
                return;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
