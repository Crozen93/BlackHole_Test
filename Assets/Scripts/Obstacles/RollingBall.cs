using UnityEngine;

namespace BlackHoleGame
{
    // Lies on other obstacles and rolls away when the hole eats its support.
    [DefaultExecutionOrder(-25)]
    public sealed class RollingBall : MonoBehaviour, IMovingBody
    {
        private const int Steps = 3;
        private const float WakeDistance = 9f; // a bit more than half of the screen

        [SerializeField] private FragmentedObstacle obstacle;
        [SerializeField, Min(0.1f)] private float radius = 0.5f;
        [SerializeField] private float gravity = 3f;
        [SerializeField] private float maxSpeed = 3f;
        [Tooltip("Part of the speed that is left after a hit")]
        [SerializeField, Range(0f, 1f)] private float bounce = 0.2f;

        private Transform view;
        private Vector2 velocity;
        private float spin; // radians per second

        public void Setup(FragmentedObstacle ownObstacle, float ballRadius)
        {
            obstacle = ownObstacle;
            radius = ballRadius;
        }

        private void Start()
        {
            view = Camera.main.transform;
        }

        private void Update()
        {
            float height = transform.position.y - view.position.y;
            if (height > WakeDistance) return;
            if (height < -WakeDistance)
            {
                gameObject.SetActive(false);
                return;
            }

            float step = Time.deltaTime / Steps;
            for (int i = 0; i < Steps; i++) Move(step);
            transform.Rotate(0f, 0f, spin * Mathf.Rad2Deg * Time.deltaTime);
        }

        public Vector2 GetVelocityAt(Vector2 point)
        {
            Vector2 fromCenter = point - (Vector2)transform.position;
            return velocity + new Vector2(-fromCenter.y, fromCenter.x) * spin;
        }

        private void Move(float step)
        {
            velocity = Vector2.ClampMagnitude(velocity + Vector2.down * (gravity * step), maxSpeed);
            Vector2 position = (Vector2)transform.position + velocity * step;

            foreach (FragmentedObstacle other in FragmentedObstacle.Active)
            {
                if (other != obstacle && other.IsNear(position, position, radius)) position = PushOut(other, position);
            }
            transform.position = position;
        }

        private Vector2 PushOut(FragmentedObstacle other, Vector2 position)
        {
            for (int i = 0; i < other.Fragments.Count; i++)
            {
                Fragment fragment = other.Fragments[i];
                if (fragment.IsTorn) continue;

                Vector2 normal = position - fragment.ClosestPoint(position);
                float distance = normal.magnitude;
                if (distance >= radius || distance < 0.0001f) continue;

                normal /= distance;
                position += normal * (radius - distance);

                Vector2 relative = velocity - other.GetVelocityAt(position - normal * radius);
                float hitSpeed = Vector2.Dot(relative, normal);
                if (hitSpeed < 0f) velocity -= normal * (hitSpeed * (1f + bounce));

                // Rolls without slipping.
                spin = Vector2.Dot(relative, new Vector2(-normal.y, normal.x)) / radius;
            }
            return position;
        }
    }
}
