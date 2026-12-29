using UnityEngine;

namespace BlackHoleGame
{
    // The whole game happens on the Z = 0 plane.
    public static class PlaneMath
    {
        // Where the finger points in the game world.
        public static Vector2 ScreenToPlane(Camera cam, Vector2 screenPoint)
        {
            Ray ray = cam.ScreenPointToRay(screenPoint);
            float t = -ray.origin.z / ray.direction.z;
            return ray.origin + ray.direction * t;
        }

        // Half of the visible area on the game plane, keeps the hole on the screen.
        public static Vector2 VisibleHalfSize(Camera cam)
        {
            float distance = Mathf.Abs(cam.transform.position.z);
            float halfHeight = distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            return new Vector2(halfHeight * cam.aspect, halfHeight);
        }

        // Distance from a point to the segment a-b. The segment is the path of the hole during one frame.
        public static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lengthSqr = ab.sqrMagnitude;
            if (lengthSqr < 0.000001f) return Vector2.Distance(point, a);

            float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / lengthSqr);
            return Vector2.Distance(point, a + ab * t);
        }
    }
}
