using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BlackHoleGame.Tests
{
    // Goes through the menu the way a player does: START, list of levels, a level.
    public sealed class MenuTests
    {
        private SavedProgress progress;
        private bool runInBackground;

        [SetUp]
        public void SetUp()
        {
            progress = new SavedProgress();
            runInBackground = Application.runInBackground;
            Application.runInBackground = true;
        }

        [TearDown]
        public void TearDown()
        {
            Application.runInBackground = runInBackground;
            progress.Restore();
        }

        [UnityTest]
        public IEnumerator OpenedLevelStarts_AndClosedOneIsLocked()
        {
            progress.Clear();
            LevelProgress.Complete(0, 3);
            SceneManager.LoadScene(SceneNames.Menu);
            yield return null;
            yield return null;

            Click("StartButton");
            yield return null;
            Assert.IsTrue(FindButton("Level_2").interactable, "level 2 is opened");
            Assert.IsFalse(FindButton("Level_3").interactable, "level 3 is closed");

            Click("Level_2");
            yield return null;
            yield return null;
            Assert.AreEqual(SceneNames.GamePlay, SceneManager.GetActiveScene().name);
            Assert.AreEqual(2, GameSession.Instance.LevelNumber);
        }

        private static void Click(string objectName) => FindButton(objectName).onClick.Invoke();

        private static Button FindButton(string objectName)
        {
            GameObject target = GameObject.Find(objectName);
            Assert.IsNotNull(target, objectName + " is not on the screen");
            return target.GetComponentInChildren<Button>();
        }
    }
}
