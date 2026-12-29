using UnityEngine;

namespace BlackHoleGame
{
    // Sits on the camera. The balloon is its child, so both go up together.
    [DefaultExecutionOrder(-30)]
    public sealed class ScrollRig : MonoBehaviour
    {
        public float Speed { get; set; }

        private void Update()
        {
            transform.position += Vector3.up * (Speed * Time.deltaTime);
        }
    }
}
