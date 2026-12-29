using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlackHoleGame
{
    // Used by the level generator to pick a suitable block.
    public enum Difficulty
    {
        Easy,
        Medium,
        Hard
    }

    // One obstacle inside a block.
    [Serializable]
    public struct ObstaclePlacement
    {
        public GameObject prefab;
        [Tooltip("From the bottom centre of the block")]
        public Vector2 position;
        public float rotation;
        public MotionSettings motion;
    }

    // A piece of a level: a few obstacles that make one small task for the player.
    // New blocks are made in the inspector, no code is needed.
    [CreateAssetMenu(menuName = "Black Hole Game/Block", fileName = "Block")]
    public sealed class BlockConfig : ScriptableObject
    {
        public Difficulty difficulty;
        [Min(1f)] public float height = 12f;
        public List<ObstaclePlacement> obstacles = new List<ObstaclePlacement>();
    }
}
