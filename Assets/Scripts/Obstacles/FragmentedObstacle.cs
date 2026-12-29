using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BlackHoleGame
{
    // Obstacle cut into pieces in advance. Drawn as one solid mesh until the first piece is torn off.
    [NoAutoStaticsCleanup]
    public sealed class FragmentedObstacle : MonoBehaviour
    {
        // All obstacles on the scene. The hole and the balloon go through this list instead of using colliders.
        public static readonly List<FragmentedObstacle> Active = new List<FragmentedObstacle>();

        [SerializeField] private MeshRenderer whole;
        [SerializeField] private Fragment[] fragments;

        private IMovingBody motion;
        // Circle around the obstacle, lets skip far obstacles without checking their pieces.
        private float boundingRadius;
        private bool broken;

        public IReadOnlyList<Fragment> Fragments => fragments;

        // Called by the slicer in the editor.
        public void Setup(MeshRenderer wholeRenderer, Fragment[] pieces)
        {
            whole = wholeRenderer;
            fragments = pieces;
        }

        private void Awake()
        {
            motion = GetComponentInParent<IMovingBody>();
            Bounds bounds = whole.localBounds;
            boundingRadius = ((Vector2)bounds.center).magnitude + ((Vector2)bounds.extents).magnitude;
        }

        private void OnEnable() => Active.Add(this);

        private void OnDisable() => Active.Remove(this);

        public bool IsNear(Vector2 from, Vector2 to, float radius)
        {
            return PlaneMath.DistanceToSegment(transform.position, from, to) < boundingRadius + radius;
        }

        // Used by the balloon to find out that it was hit.
        public bool Touches(Vector2 center, float radius)
        {
            if (!IsNear(center, center, radius)) return false;

            foreach (Fragment fragment in fragments)
            {
                if (fragment.IsTorn) continue;
                if (Vector2.Distance(fragment.transform.position, center) < radius + fragment.Radius) return true;
            }
            return false;
        }

        public Vector2 GetVelocityAt(Vector2 point)
        {
            return motion != null ? motion.GetVelocityAt(point) : Vector2.zero;
        }

        // Returns the speed the piece had as a part of the obstacle.
        public Vector2 TearOff(Fragment fragment, Transform newParent)
        {
            if (!broken) Break();

            Vector2 velocity = GetVelocityAt(fragment.transform.position);
            fragment.TearOff(newParent);
            return velocity;
        }

        private void Break()
        {
            broken = true;
            whole.enabled = false;
            foreach (Fragment fragment in fragments) fragment.SetVisible(true);
        }
    }
}
