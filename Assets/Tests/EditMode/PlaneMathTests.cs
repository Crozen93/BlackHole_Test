using NUnit.Framework;
using UnityEngine;

namespace BlackHoleGame.Tests
{
    public sealed class PlaneMathTests
    {
        private static readonly Vector2 start = new Vector2(-2f, 0f);
        private static readonly Vector2 end = new Vector2(2f, 0f);

        [Test]
        public void Distance_IsMeasuredToTheMiddleOfThePath()
        {
            Assert.AreEqual(1.5f, PlaneMath.DistanceToSegment(new Vector2(0.5f, 1.5f), start, end), 0.0001f);
        }

        [Test]
        public void Distance_IsMeasuredToTheEnd_WhenPointIsBehindIt()
        {
            Assert.AreEqual(5f, PlaneMath.DistanceToSegment(new Vector2(5f, 4f), start, end), 0.0001f);
        }

        [Test]
        public void Distance_Works_WhenHoleStandsStill()
        {
            Assert.AreEqual(5f, PlaneMath.DistanceToSegment(new Vector2(1f, 4f), start, start), 0.0001f);
        }
    }
}
