using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlackHoleGame
{
    // Order of difficulties in a generated level, for example Easy, Medium, Hard.
    [Serializable]
    public struct DifficultyTemplate
    {
        public string name;
        public Difficulty[] pattern;
    }

    // Hand-made levels go first, after them levels are put together from random blocks.
    [CreateAssetMenu(menuName = "Black Hole Game/Level Sequence", fileName = "LevelSequence")]
    public sealed class LevelSequence : ScriptableObject
    {
        [SerializeField] private List<LevelConfig> staticLevels;

        [Header("Generated levels")]
        [SerializeField] private List<BlockConfig> blockLibrary;
        [SerializeField] private List<DifficultyTemplate> templates;
        [SerializeField, Min(0.1f)] private float scrollSpeed = 2f;
        [SerializeField, Min(0f)] private float gap = 4f;
        [SerializeField] private List<SpaceTheme> themes;

        public LevelConfig GetLevel(int index)
        {
            return index < staticLevels.Count ? staticLevels[index] : Generate(index);
        }

        // The index is the seed, so after a loss the player gets the same level again.
        private LevelConfig Generate(int index)
        {
            System.Random random = new System.Random(index);
            LevelConfig level = CreateInstance<LevelConfig>();
            level.name = "Generated " + index;
            level.scrollSpeed = scrollSpeed;
            level.gap = gap;
            level.theme = themes[index % themes.Count];

            DifficultyTemplate template = templates[index % templates.Count];
            foreach (Difficulty difficulty in template.pattern)
            {
                level.blocks.Add(PickBlock(difficulty, random));
            }
            return level;
        }

        private BlockConfig PickBlock(Difficulty difficulty, System.Random random)
        {
            List<BlockConfig> suitable = blockLibrary.FindAll(block => block.difficulty == difficulty);
            return suitable[random.Next(suitable.Count)];
        }
    }
}
