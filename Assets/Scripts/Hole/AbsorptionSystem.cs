using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BlackHoleGame
{
    // The main mechanic: tears pieces off the obstacles and pulls them into the hole.
    // There is no physics engine here. All flying pieces are moved in one loop, it is cheap even for
    // hundreds of pieces and gives full control over how the suction feels.
    [DefaultExecutionOrder(-10)]
    public sealed class AbsorptionSystem : MonoBehaviour
    {
        // The flight is calculated in small steps, so it looks the same at any frame rate.
        // MaxSteps protects from a long loop after a freeze.
        private const float StepsPerSecond = 120f;
        private const int MaxSteps = 8;
        // Turning along the path starts at this distance from the centre, in disc radii.
        private const float StretchZone = 2.5f;
        private const float TurnSpeed = 1500f;

        // A struct in a list: no garbage for every torn off piece.
        private struct FlyingPiece
        {
            public Fragment Fragment;
            public Vector2 Position;
            public Vector2 Velocity;
            public Vector3 SpinAxis;
            public float Age;
        }

        [SerializeField] private BlackHole hole;

        private readonly List<FlyingPiece> pieces = new List<FlyingPiece>(512);

        public event Action FragmentAbsorbed;

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            foreach (FragmentedObstacle obstacle in FragmentedObstacle.Active)
            {
                TearOffPieces(obstacle, dt);
            }
            MovePieces(dt);
        }

        // Step 1. Checks which pieces of the obstacle are close enough to break off.
        private void TearOffPieces(FragmentedObstacle obstacle, float dt)
        {
            HoleConfig config = hole.Config;
            Vector2 from = hole.PreviousPosition;
            Vector2 to = hole.Position;
            if (!obstacle.IsNear(from, to, config.OuterRadius)) return;

            Vector2 holeVelocity = Vector2.ClampMagnitude((to - from) / dt, config.MaxSpeed);

            for (int i = 0; i < obstacle.Fragments.Count; i++)
            {
                Fragment fragment = obstacle.Fragments[i];
                if (fragment.IsTorn) continue;

                // Distance to the whole path of this frame, otherwise a fast swipe jumps over pieces.
                float distance = PlaneMath.DistanceToSegment(fragment.transform.position, from, to);
                // Under the disc a piece breaks off at once, in the outer zone only from the edge and by chance.
                if (distance <= config.DiscRadius)
                {
                    AddPiece(obstacle, fragment, holeVelocity * config.InheritedSpeed);
                }
                else if (distance < config.OuterRadius && fragment.IsExposed && ShouldTear(distance, dt))
                {
                    AddPiece(obstacle, fragment, Vector2.zero);
                }
            }
        }

        // The closer to the disc, the higher the chance. Exp makes it the same at 30 and 60 fps.
        private bool ShouldTear(float distance, float dt)
        {
            HoleConfig config = hole.Config;
            float closeness = Mathf.InverseLerp(config.OuterRadius, config.DiscRadius, distance);
            return Random.value < 1f - Mathf.Exp(-config.TearRate * closeness * dt);
        }

        private void AddPiece(FragmentedObstacle obstacle, Fragment fragment, Vector2 push)
        {
            Vector2 velocity = obstacle.TearOff(fragment, transform);
            pieces.Add(new FlyingPiece
            {
                Fragment = fragment,
                Position = fragment.transform.position,
                Velocity = velocity + push,
                SpinAxis = Random.onUnitSphere
            });
        }

        // Step 2. Moves everything that is already in the air and removes the pieces that reached the centre.
        private void MovePieces(float dt)
        {
            HoleConfig config = hole.Config;
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt * StepsPerSecond), 1, MaxSteps);

            for (int i = pieces.Count - 1; i >= 0; i--)
            {
                FlyingPiece piece = pieces[i];
                piece.Age += dt;

                if (Fly(ref piece, dt / steps, steps))
                {
                    piece.Fragment.gameObject.SetActive(false);
                    // The last piece takes the free place, it is faster than shifting the whole list.
                    pieces[i] = pieces[pieces.Count - 1];
                    pieces.RemoveAt(pieces.Count - 1);
                    FragmentAbsorbed?.Invoke();
                    continue;
                }

                pieces[i] = piece;
                UpdateView(piece, config, dt);
            }
        }

        // The pull changes the velocity, not the position. That is what bends the path after a sharp turn.
        // Returns true when the piece reached the centre.
        private bool Fly(ref FlyingPiece piece, float step, int steps)
        {
            HoleConfig config = hole.Config;
            float pull = config.Pull * (1f + config.PullGrowth * piece.Age);
            float slowdown = Mathf.Exp(-config.Damping * step);

            for (int i = 1; i <= steps; i++)
            {
                // The hole moves during the frame too, so every step has its own centre.
                Vector2 center = Vector2.Lerp(hole.PreviousPosition, hole.Position, (float)i / steps);
                Vector2 toCenter = center - piece.Position;
                float distance = toCenter.magnitude;
                if (distance <= config.InnerRadius) return true;

                Vector2 direction = toCenter / distance;
                // Pull goes to the centre, swirl goes sideways. Together they make a spiral.
                Vector2 side = new Vector2(-direction.y, direction.x);
                Vector2 acceleration = (direction * pull + side * config.Swirl) / piece.Fragment.Mass;

                piece.Velocity = (piece.Velocity + acceleration * step) * slowdown;
                piece.Velocity = Vector2.ClampMagnitude(piece.Velocity, config.MaxSpeed);
                piece.Position += piece.Velocity * step;
            }
            return false;
        }

        // Step 3. Only the look: a piece shrinks, spins and stretches on its way to the centre.
        private void UpdateView(FlyingPiece piece, HoleConfig config, float dt)
        {
            float distance = Vector2.Distance(piece.Position, hole.Position);
            float scale = Mathf.Lerp(config.MinScale, 1f, Mathf.InverseLerp(config.InnerRadius, config.DiscRadius, distance));

            Transform view = piece.Fragment.transform;
            view.position = new Vector3(piece.Position.x, piece.Position.y, view.position.z);

            // Far from the disc a piece tumbles, close to it turns along its path and gets stretched.
            float closeness = Mathf.InverseLerp(config.DiscRadius * StretchZone, config.DiscRadius, distance);
            view.Rotate(piece.SpinAxis, config.SpinSpeed * (1f - closeness) * dt, Space.World);
            Quaternion alongPath = Quaternion.LookRotation(Vector3.forward, piece.Velocity);
            view.rotation = Quaternion.RotateTowards(view.rotation, alongPath, TurnSpeed * closeness * dt);

            float length = 1f + config.Stretch * closeness * piece.Velocity.magnitude / config.MaxSpeed;
            // Longer means thinner, so the volume of the piece looks the same.
            float width = 1f / Mathf.Sqrt(length);
            view.localScale = new Vector3(width, length, width) * scale;
        }
    }
}
