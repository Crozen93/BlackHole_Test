using System.Collections.Generic;
using UnityEngine;

namespace BlackHoleGame.Tests
{
    // Tests change the real PlayerPrefs, so the progress of the player is remembered and put back after them.
    public sealed class SavedProgress
    {
        private readonly Dictionary<string, int> values = new Dictionary<string, int>();

        public SavedProgress()
        {
            Remember("BlackHoleGame.OpenedLevels");
            Remember("BlackHoleGame.BestScore");
            for (int i = 0; i < 20; i++) Remember("BlackHoleGame.Stars." + i);
        }

        public void Clear()
        {
            foreach (string key in values.Keys) PlayerPrefs.DeleteKey(key);
        }

        public void Restore()
        {
            foreach (KeyValuePair<string, int> value in values)
            {
                if (value.Value < 0) PlayerPrefs.DeleteKey(value.Key);
                else PlayerPrefs.SetInt(value.Key, value.Value);
            }
            PlayerPrefs.Save();
        }

        private void Remember(string key) => values[key] = PlayerPrefs.GetInt(key, -1);
    }
}
