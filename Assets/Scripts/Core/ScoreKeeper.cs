using System;
using UnityEngine;

namespace BlackHoleGame
{
    // Score of the current run and the best score saved on the device. One absorbed piece is one point.
    public sealed class ScoreKeeper
    {
        private const string BestScoreKey = "BlackHoleGame.BestScore";

        public static int BestScore => PlayerPrefs.GetInt(BestScoreKey, 0);

        public int Score { get; private set; }

        public event Action<int> Changed;

        // The score goes on from level to level, so it does not always start from zero.
        public ScoreKeeper(int startScore)
        {
            Score = startScore;
        }

        public void Add(int points)
        {
            Score += points;
            Changed?.Invoke(Score);
        }

        public void SaveBest()
        {
            if (Score <= BestScore) return;

            PlayerPrefs.SetInt(BestScoreKey, Score);
            PlayerPrefs.Save();
        }
    }
}
