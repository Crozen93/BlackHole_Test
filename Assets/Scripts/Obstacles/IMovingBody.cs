using UnityEngine;

namespace BlackHoleGame
{
    // A torn off piece keeps the speed it had as a part of the moving obstacle.
    public interface IMovingBody
    {
        Vector2 GetVelocityAt(Vector2 point);
    }
}
