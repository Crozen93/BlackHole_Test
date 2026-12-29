using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace BlackHoleGame.Tests
{
    // Checks the assets: a lost reference or an empty block is found here and not by the player.
    public sealed class LevelTests
    {
        private const int StaticLevels = 5;

        private LevelSequence levels;

        [SetUp]
        public void SetUp() => levels = AssetDatabase.LoadAssetAtPath<LevelSequence>("Assets/Configs/LevelSequence.asset");

        [Test]
        public void EveryLevel_IsFilledIn([Range(0, 14)] int index)
        {
            LevelConfig level = levels.GetLevel(index);
            Assert.IsNotNull(level.theme, "theme");
            Assert.GreaterOrEqual(level.blocks.Count, 3, "blocks");
            foreach (BlockConfig block in level.blocks)
            {
                Assert.IsNotEmpty(block.obstacles, block.name);
                foreach (ObstaclePlacement placement in block.obstacles) Assert.IsNotNull(placement.prefab, block.name);
            }
        }

        [Test]
        public void EveryStaticLevel_HasMovingObstacles([Range(0, StaticLevels - 1)] int index)
        {
            IEnumerable<ObstaclePlacement> placements = levels.GetLevel(index).blocks.SelectMany(block => block.obstacles);
            Assert.IsTrue(placements.Any(placement => placement.motion.IsMoving));
        }

        // After a loss the player has to get the same level again.
        [Test]
        public void GeneratedLevel_IsTheSameEveryTime([Range(StaticLevels, 14)] int index)
        {
            CollectionAssert.AreEqual(levels.GetLevel(index).blocks, levels.GetLevel(index).blocks);
        }
    }
}
