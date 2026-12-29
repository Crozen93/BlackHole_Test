using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BlackHoleGame.Tests
{
    // Plays the real GamePlay scene. Every frame counts as 1/60 of a second no matter how long it really took,
    // so a level that lasts 20 seconds is played faster and always in the same way.
    public sealed class GamePlayTests
    {
        private const float LongestLevel = 40f;

        private SavedProgress progress;
        private bool runInBackground;
        private int vSync;
        private GameSession session;
        private BlackHole hole;
        private HolePilot pilot;

        [SetUp]
        public void SetUp()
        {
            progress = new SavedProgress();
            runInBackground = Application.runInBackground;
            vSync = QualitySettings.vSyncCount;
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Time.captureDeltaTime = 1f / 60f;
            Random.InitState(1);
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            QualitySettings.vSyncCount = vSync;
            Application.runInBackground = runInBackground;
            progress.Restore();
        }

        [UnityTest]
        public IEnumerator Level_CanBeWon([Values(1, 2, 3, 4, 5)] int level)
        {
            yield return Load(level);
            float startTime = Time.time;
            while (session.State == GameState.Playing && Time.time - startTime < LongestLevel)
            {
                pilot.ClearTheWay();
                yield return null;
            }

            Assert.AreEqual(GameState.Won, session.State);
            Assert.That(Time.time - startTime, Is.InRange(18f, 30f), "length of the level in seconds");
            Assert.Greater(session.Score.Score, 0);
            Assert.IsTrue(LevelProgress.IsOpened(level), "the next level has to be opened");
        }

        [UnityTest]
        public IEnumerator Level_IsLostAndStartsAgain_WhenHoleDoesNothing()
        {
            yield return Load(1);
            pilot.MoveTo(new Vector2(0f, 5f));
            GameSession lostSession = session;
            float startTime = Time.time;
            while (session.State == GameState.Playing && Time.time - startTime < LongestLevel)
            {
                // Above the wall the hole can not help the ship.
                yield return null;
            }
            Assert.AreEqual(GameState.Lost, session.State);

            startTime = Time.time;
            while (GameSession.Instance == lostSession && Time.time - startTime < 3f) yield return null;
            yield return null;
            Assert.AreEqual(GameState.Playing, GameSession.Instance.State);
            Assert.AreEqual(1, GameSession.Instance.LevelNumber);
        }

        [UnityTest]
        public IEnumerator FastSwipe_LeavesNoPiecesOnItsPath()
        {
            yield return Load(1);
            float startTime = Time.time;
            while (session.State == GameState.Playing && Time.time - startTime < 6f)
            {
                // From one side of the screen to the other several times a second.
                float side = Mathf.Repeat(Time.time, 0.3f) < 0.15f ? -1.8f : 1.8f;
                pilot.MoveTo(new Vector2(side, 0f));
                yield return null;

                Assert.AreEqual(0, CountPiecesUnderDisc());
            }
            Assert.Greater(session.Score.Score, 0, "the hole did not meet the wall");
        }

        [UnityTest]
        public IEnumerator Pause_StopsTheLevel()
        {
            yield return Load(1);
            session.Pause();
            yield return null;
            float height = Camera.main.transform.position.y;
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(GameState.Paused, session.State);
            Assert.AreEqual(height, Camera.main.transform.position.y);

            session.Resume();
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(GameState.Playing, session.State);
            Assert.Greater(Camera.main.transform.position.y, height);
        }

        private IEnumerator Load(int level)
        {
            GameProgress.StartFrom(level - 1);
            SceneManager.LoadScene(SceneNames.GamePlay);
            yield return null;
            yield return null;

            Application.targetFrameRate = -1;
            session = GameSession.Instance;
            hole = Object.FindAnyObjectByType<BlackHole>();
            pilot = new HolePilot(hole);
            Assert.AreEqual(level, session.LevelNumber);
        }

        private int CountPiecesUnderDisc()
        {
            int count = 0;
            foreach (FragmentedObstacle obstacle in FragmentedObstacle.Active)
            {
                foreach (Fragment fragment in obstacle.Fragments)
                {
                    if (fragment.IsTorn) continue;

                    float distance = PlaneMath.DistanceToSegment(fragment.transform.position, hole.PreviousPosition, hole.Position);
                    if (distance < hole.Config.DiscRadius) count++;
                }
            }
            return count;
        }
    }
}
