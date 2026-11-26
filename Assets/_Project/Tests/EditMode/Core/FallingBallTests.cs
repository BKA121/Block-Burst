using System.Collections.Generic;
using System.Linq;
using BlockBurst.Core;
using NUnit.Framework;
using static BlockBurst.Tests.TestLevels;

namespace BlockBurst.Tests
{
    public sealed class FallingBallTests
    {
        [Test]
        public void Belt_TakesABallOnlyAfterItHasFallenIntoTheFunnel()
        {
            var config = new SimConfig();
            var simulation = new GameSimulation(SingleBlock(0), config);
            var log = new List<SimEvent>();
            simulation.TryTap("A");

            Run(simulation, 5000, log);

            var burst = log.Single(e => e.Type == SimEventType.BlockBurst);
            var rows = simulation.Board.Rows;
            var halfCells = System.Math.Abs(2 * burst.X + 1 - simulation.Board.Columns);
            var arrival = burst.TimeMs + config.FallBaseMs + config.FallPerRowMs * (rows - burst.Y - 1)
                          + config.FallRollPerCellMs * halfCells / 2;
            var entered = log.Where(e => e.Type == SimEventType.BallEntered).ToList();
            Assert.AreEqual(3, entered.Count);
            for (var i = 0; i < entered.Count; i++)
                Assert.GreaterOrEqual(entered[i].TimeMs, arrival + i * config.BallReleaseGapMs);
            Assert.Less(entered[0].TimeMs, arrival + config.BeltStepMs, "Tới nơi thì lên băng ở nhịp kế.");
        }

        [Test]
        public void Funnel_GivesBallsInArrivalOrder_OlderFirstWhenEqual()
        {
            var funnel = new Funnel();
            var high = funnel.Add(BallColor.Yellow, 2, 900, 50);
            var low = funnel.Add(BallColor.Blue, 2, 400, 50);
            var same = funnel.Add(BallColor.Pink, 1, 900);

            Assert.IsFalse(funnel.TryTake(399, out _));
            var order = new List<int>();
            while (funnel.TryTake(10000, out var ball)) order.Add(ball.Id);

            CollectionAssert.AreEqual(new[] { low, low + 1, high, same, high + 1 }, order);
        }

        [Test]
        public void BallsStillFalling_CountAsBeingInTheFunnel()
        {
            var simulation = new GameSimulation(SingleBlock(0));
            simulation.TryTap("A");

            simulation.Advance(200);

            Assert.AreEqual(3, simulation.Funnel.Count);
            Assert.AreEqual(0, simulation.Belt.Count);
            Assert.IsFalse(simulation.IsSettled);
        }
    }
}
