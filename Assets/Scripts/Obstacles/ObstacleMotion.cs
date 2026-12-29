using System;
using UnityEngine;

namespace BlackHoleGame
{
    // How an obstacle moves. Set up in BlockConfig, everything can be combined.
    [Serializable]
    public struct MotionSettings
    {
        [Tooltip("Degrees per second")]
        public float rotationSpeed;
        [Tooltip("How far it moves to each side of the start point")]
        public Vector2 amplitude;
        [Min(0.1f)] public float period;
        [Range(0f, 1f)] public float phase;

        [Header("One time move")]
        public Vector2 shift;
        public float turn;
        [Min(0f)] public float duration;
        [Tooltip("Starts when the obstacle is this high above the screen centre, 0 - starts at once")]
        [Min(0f)] public float startHeight;

        public bool IsMoving => rotationSpeed != 0f || amplitude != Vector2.zero || shift != Vector2.zero || turn != 0f;
    }

    // Moves an obstacle by its settings: rotation, swinging and a one time move when it gets close.
    // Runs before the hole, so the absorption sees the obstacle in its new place.
    [DefaultExecutionOrder(-30)]
    public sealed class ObstacleMotion : MonoBehaviour, IMovingBody
    {
        [SerializeField] private MotionSettings settings;

        private Transform view;
        private Vector2 startPosition;
        private float startAngle;
        private Vector2 velocity;
        private float angularSpeed; // radians per second
        private float time;
        private bool started;

        public void Setup(MotionSettings motionSettings)
        {
            settings = motionSettings;
            settings.period = Mathf.Max(0.1f, settings.period);
        }

        private void Start()
        {
            view = Camera.main.transform;
            startPosition = transform.position;
            startAngle = transform.eulerAngles.z;
            started = settings.startHeight <= 0f;
            Place(0f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            started |= startPosition.y - view.position.y < settings.startHeight;
            if (started) Place(dt);
        }

        // Movement plus rotation: the further from the centre, the faster the point goes.
        public Vector2 GetVelocityAt(Vector2 point)
        {
            Vector2 fromCenter = point - (Vector2)transform.position;
            return velocity + new Vector2(-fromCenter.y, fromCenter.x) * angularSpeed;
        }

        // The place is calculated from the time and not added up, so mistakes do not grow.
        private void Place(float dt)
        {
            time += dt;
            float wave = Mathf.Sin((time / settings.period + settings.phase) * Mathf.PI * 2f);
            float progress = settings.duration > 0f ? Mathf.SmoothStep(0f, 1f, time / settings.duration) : 0f;

            Vector2 position = startPosition + settings.amplitude * wave + settings.shift * progress;
            float angle = startAngle + settings.rotationSpeed * time + settings.turn * progress;

            if (dt > 0f)
            {
                velocity = (position - (Vector2)transform.position) / dt;
                angularSpeed = Mathf.DeltaAngle(transform.eulerAngles.z, angle) * Mathf.Deg2Rad / dt;
            }
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
        }
    }
}
