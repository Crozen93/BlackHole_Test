using System.Reflection;
using UnityEngine;

namespace BlackHoleGame.Tests
{
    // Moves the hole instead of the player.
    public sealed class HolePilot
    {
        private const float Speed = 9f;

        private readonly FieldInfo target = typeof(BlackHole).GetField("targetOffset", BindingFlags.NonPublic | BindingFlags.Instance);
        private readonly BlackHole hole;
        private readonly Transform view;

        private Vector2 place = new Vector2(0f, -2f);

        public HolePilot(BlackHole blackHole)
        {
            hole = blackHole;
            view = Camera.main.transform;
            hole.InputEnabled = false;
        }

        // The place is relative to the centre of the screen.
        public void MoveTo(Vector2 newPlace)
        {
            place = newPlace;
            target.SetValue(hole, place);
        }

        // Goes to the lowest piece that is on the way of the ship.
        public void ClearTheWay()
        {
            Vector2 goal = Vector2.zero;
            float lowest = 3f;
            foreach (FragmentedObstacle obstacle in FragmentedObstacle.Active)
            {
                foreach (Fragment fragment in obstacle.Fragments)
                {
                    if (fragment.IsTorn) continue;

                    Vector2 piece = fragment.transform.position - view.position;
                    if (Mathf.Abs(piece.x) > 1.9f || piece.y < -5.6f || piece.y > lowest) continue;

                    lowest = piece.y;
                    goal = piece;
                }
            }
            MoveTo(Vector2.MoveTowards(place, goal, Speed * Time.deltaTime));
        }
    }
}
