using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BlackHoleGame
{
    // What has to survive a scene reload: the current level and the score it started with.
    [NoAutoStaticsCleanup]
    public static class GameProgress
    {
        public static int LevelIndex { get; private set; }
        public static int StartScore { get; private set; }

        // Domain reload is off in this project, so statics have to be cleared by hand on Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => StartFrom(0);

        public static void StartFrom(int levelIndex)
        {
            LevelIndex = levelIndex;
            StartScore = 0;
        }

        public static void CompleteLevel(int score)
        {
            LevelIndex++;
            StartScore = score;
        }
    }
}
