using System.Collections.Generic;
using System.Linq;
using BlockBurst.Core;
using NUnit.Framework;
using static BlockBurst.Tests.TestLevels;

namespace BlockBurst.Tests
{
    public sealed class ChainTests
    {
        static List<SimEvent> TapDemo(string id, out GameSimulation simulation, int ms = 5000)
        {
            simulation = new GameSimulation(Demo());
            var log = new List<SimEvent>();
            Assert.IsTrue(simulation.TryTap(id));
            Run(simulation, ms, log);
            return log;
        }

        [Test]
        public void DemoLevel_TapA_BurstsSevenBlocksInOrder()
        {
            var log = TapDemo("A", out var simulation);

            CollectionAssert.AreEqual(new[] { "A", "B", "C", "D", "M", "H", "N" },
                Ids(simulation, log, SimEventType.BlockBurst));
            CollectionAssert.AreEqual(new[] { 420, 980, 1540, 1980, 2480, 3100, 3600 },
                log.Where(e => e.Type == SimEventType.BlockBurst).Select(e => e.TimeMs).ToArray());
            Assert.AreEqual(30, log.Where(e => e.Type == SimEventType.BlockBurst).Sum(e => e.BallCount));
            var end = log.Single(e => e.Type == SimEventType.ChainEnded);
            Assert.AreEqual(3720, end.TimeMs);
            Assert.AreEqual(7, end.Count);
        }

        [Test]
        public void DemoLevel_TapE_BurstsThreeBlocksInOrder()
        {
            var log = TapDemo("E", out var simulation);

            CollectionAssert.AreEqual(new[] { "E", "N", "H" }, Ids(simulation, log, SimEventType.BlockBurst));
            Assert.AreEqual(1420, log.Single(e => e.Type == SimEventType.ChainEnded).TimeMs);
        }

        [Test]
        public void ComboCount_IncreasesWithEveryBurst()
        {
            var log = TapDemo("E", out _);

            CollectionAssert.AreEqual(new[] { 1, 2, 3 },
                log.Where(e => e.Type == SimEventType.BlockBurst).Select(e => e.Count).ToArray());
        }

        [Test]
        public void Tap_IsRejectedWhileChainRuns_AndAcceptedRightAfter()
        {
            var simulation = new GameSimulation(Demo());
            Assert.IsTrue(simulation.TryTap("E"));

            simulation.Advance(1419);
            Assert.IsFalse(simulation.CanTap);
            Assert.IsFalse(simulation.TryTap("K"));

            simulation.Advance(1);
            Assert.IsFalse(simulation.IsSettled, "Bóng vẫn còn đang chạy.");
            Assert.IsTrue(simulation.TryTap("K"));
        }

        [Test]
        public void Tap_OnUnknownOrBurstBlock_IsRejected()
        {
            var simulation = new GameSimulation(Demo());
            Assert.IsFalse(simulation.TryTap("Z"));

            Assert.IsTrue(simulation.TryTap("E"));
            simulation.Advance(2000);

            Assert.IsFalse(simulation.TryTap("E"));
        }

        [Test]
        public void BurstBlocks_LeaveTheBoard()
        {
            TapDemo("E", out var simulation);

            Assert.AreEqual(11, simulation.Board.AliveCount);
            for (var y = 0; y < 2; y++)
            for (var x = 5; x < 7; x++)
                Assert.AreEqual(BoardState.Empty, simulation.Board.BlockAt(x, y));
        }

        [Test]
        public void Balls_AreNeverCreatedOrLost()
        {
            var simulation = new GameSimulation(Demo());
            Assert.IsTrue(simulation.TryTap("A"));
            var released = 0;
            var collected = 0;

            for (var step = 0; step < 200; step++)
            {
                foreach (var e in simulation.Events)
                {
                    if (e.Type == SimEventType.BlockBurst) released += e.BallCount;
                    if (e.Type == SimEventType.BallCollected) collected++;
                }
                simulation.ClearEvents();
                Assert.AreEqual(released, simulation.Funnel.Count + simulation.Belt.Count + collected);
                simulation.Advance(50);
            }

            Assert.AreEqual(30, released);
            Assert.Greater(collected, 0);
        }

        [TestCase(1)]
        [TestCase(16)]
        [TestCase(50)]
        [TestCase(997)]
        public void Result_DoesNotDependOnHowTimeIsSliced(int chunk)
        {
            var expected = Play(100000);

            var actual = Play(chunk);

            CollectionAssert.AreEqual(expected, actual);
        }

        /// <summary>Tap ở các mốc cố định, cho thời gian trôi theo từng đoạn dài chunk.</summary>
        static List<string> Play(int chunk)
        {
            var simulation = new GameSimulation(Demo());
            var log = new List<SimEvent>();
            var taps = new[] { (at: 0, id: "E"), (at: 1500, id: "K"), (at: 3005, id: "A") };

            foreach (var tap in taps)
            {
                while (simulation.TimeMs < tap.at)
                    Run(simulation, System.Math.Min(chunk, tap.at - simulation.TimeMs), log);
                Assert.IsTrue(simulation.TryTap(tap.id), tap.id);
            }
            while (simulation.TimeMs < 12000)
                Run(simulation, System.Math.Min(chunk, 12000 - simulation.TimeMs), log);

            return log.Select(e => e.ToString()).ToList();
        }
    }
}
