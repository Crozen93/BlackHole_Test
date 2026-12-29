using UnityEngine;

namespace BlackHoleGame
{
    // Opened levels and their stars, saved between game launches.
    public static class LevelProgress
    {
        private const string OpenedKey = "BlackHoleGame.OpenedLevels";
        private const string StarsKey = "BlackHoleGame.Stars.";

        public static int OpenedCount => PlayerPrefs.GetInt(OpenedKey, 1);

        public static bool IsOpened(int levelIndex) => levelIndex < OpenedCount;

        public static int GetStars(int levelIndex) => PlayerPrefs.GetInt(StarsKey + levelIndex, 0);

        public static void Complete(int levelIndex, int stars)
        {
            if (stars > GetStars(levelIndex)) PlayerPrefs.SetInt(StarsKey + levelIndex, stars);
            // Winning the newest level opens the next one, +2 because it is a count and not an index.
            if (levelIndex + 1 >= OpenedCount) PlayerPrefs.SetInt(OpenedKey, levelIndex + 2);
            PlayerPrefs.Save();
        }
    }
}
