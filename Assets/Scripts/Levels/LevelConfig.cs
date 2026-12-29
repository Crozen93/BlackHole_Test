using System.Collections.Generic;
using UnityEngine;

namespace BlackHoleGame
{
    // A level is a list of blocks from the bottom to the top, plus the speed and the colours.
    [CreateAssetMenu(menuName = "Black Hole Game/Level", fileName = "Level")]
    public sealed class LevelConfig : ScriptableObject
    {
        [Min(0.1f)] public float scrollSpeed = 2f;
        [Tooltip("Empty space between blocks")]
        [Min(0f)] public float gap = 4f;
        public SpaceTheme theme;
        public List<BlockConfig> blocks = new List<BlockConfig>();
    }
}
