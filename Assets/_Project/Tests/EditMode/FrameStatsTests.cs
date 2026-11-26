using BlockBurst.Game.Diagnostics;
using NUnit.Framework;

namespace BlockBurst.Tests
{
    public sealed class FrameStatsTests
    {
        [Test]
        public void SteadySixtyFps_MeetsTarget()
        {
            var stats = new FrameStats();

            for (var i = 0; i < 600; i++) stats.Add(1f / 60f);

            Assert.AreEqual(60f, stats.AverageFps, 0.01f);
            Assert.AreEqual(0f, stats.SlowPercent);
            Assert.IsTrue(stats.MeetsTarget);
        }

        [Test]
        public void TooManySlowFrames_FailsTarget()
        {
            var stats = new FrameStats();

            for (var i = 0; i < 98; i++) stats.Add(1f / 60f);
            stats.Add(0.033f);
            stats.Add(0.050f);

            Assert.AreEqual(2f, stats.SlowPercent, 0.001f);
            Assert.AreEqual(50f, stats.WorstMs, 0.001f);
            Assert.IsFalse(stats.MeetsTarget);
        }

        [Test]
        public void Reset_ClearsEverything()
        {
            var stats = new FrameStats();
            stats.Add(0.040f);

            stats.Reset();

            Assert.AreEqual(0, stats.Frames);
            Assert.AreEqual(0f, stats.AverageFps);
            Assert.AreEqual(0f, stats.WorstMs);
            Assert.IsFalse(stats.MeetsTarget);
        }
    }
}
