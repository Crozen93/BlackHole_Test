using NUnit.Framework;

namespace BlackHoleGame.Tests
{
    // Score, stars and opened levels.
    public sealed class ProgressTests
    {
        private SavedProgress progress;

        [SetUp]
        public void SetUp()
        {
            progress = new SavedProgress();
            progress.Clear();
        }

        [TearDown]
        public void TearDown() => progress.Restore();

        [Test]
        public void OnlyFirstLevelIsOpened_AtTheStart()
        {
            Assert.IsTrue(LevelProgress.IsOpened(0));
            Assert.IsFalse(LevelProgress.IsOpened(1));
        }

        [Test]
        public void CompletedLevel_OpensOnlyTheNextOne()
        {
            LevelProgress.Complete(0, 1);
            Assert.IsTrue(LevelProgress.IsOpened(1));
            Assert.IsFalse(LevelProgress.IsOpened(2));
        }

        [Test]
        public void OldLevelPlayedAgain_DoesNotCloseOpenedOnes()
        {
            LevelProgress.Complete(3, 1);
            LevelProgress.Complete(0, 1);
            Assert.AreEqual(5, LevelProgress.OpenedCount);
        }

        [Test]
        public void WorseResult_DoesNotTakeStarsAway()
        {
            LevelProgress.Complete(0, 3);
            LevelProgress.Complete(0, 1);
            Assert.AreEqual(3, LevelProgress.GetStars(0));
        }

        [Test]
        public void Score_GoesOnFromThePreviousLevel_AndTellsAboutChanges()
        {
            ScoreKeeper score = new ScoreKeeper(100);
            int shown = 0;
            score.Changed += value => shown = value;
            score.Add(5);
            Assert.AreEqual(105, score.Score);
            Assert.AreEqual(105, shown);
        }

        [Test]
        public void BestScore_IsReplacedOnlyByBiggerOne()
        {
            new ScoreKeeper(50).SaveBest();
            new ScoreKeeper(20).SaveBest();
            Assert.AreEqual(50, ScoreKeeper.BestScore);
        }
    }
}
