using System.Collections.Generic;
using System.Linq;
using BlockBurst.Core;
using NUnit.Framework;
using static BlockBurst.Tests.TestLevels;

namespace BlockBurst.Tests
{
    public sealed class ConveyorAndRulesTests
    {
        [Test]
        public void Funnel_FeedsOneBallPerBeltStep()
        {
            var simulation = new GameSimulation(SingleBlock(0), NoFall());
            simulation.TryTap("A");
            Assert.AreEqual(3, simulation.Funnel.Count);

            simulation.Advance(99);
            Assert.AreEqual(0, simulation.Belt.Count);

            simulation.Advance(1);
            Assert.AreEqual(1, simulation.Belt.Count);
            Assert.AreEqual(2, simulation.Funnel.Count);
        }

        // Bóng vào chỗ 0 ở nhịp đầu rồi đi thêm đúng số chỗ tới điểm thu của cột.
        [TestCase(0, 17)]
        [TestCase(1, 14)]
        [TestCase(2, 10)]
        [TestCase(3, 7)]
        public void Box_CollectsWhenBallReachesItsPickSlot_ThenGameIsWon(int column, int pickSlot)
        {
            var simulation = new GameSimulation(SingleBlock(column), NoFall());
            var log = new List<SimEvent>();
            simulation.TryTap("A");

            Run(simulation, 5000, log);

            var collected = log.Where(e => e.Type == SimEventType.BallCollected).ToList();
            var first = (pickSlot + 1) * 100;
            CollectionAssert.AreEqual(new[] { first, first + 100, first + 200 },
                collected.Select(e => e.TimeMs).ToArray());
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, collected.Select(e => e.Count).ToArray());
            Assert.AreEqual(1, log.Count(e => e.Type == SimEventType.BoxCompleted));
            Assert.AreEqual(first + 200, log.Single(e => e.Type == SimEventType.GameWon).TimeMs);
            Assert.AreEqual(SimState.Won, simulation.State);
            Assert.IsFalse(simulation.CanTap);
        }

        [Test]
        public void FullBox_Leaves_AndNextBoxMovesUp()
        {
            var level = Level(Round(
                new[] { Block("A", "yellow", 6, 0, "right"), Block("B", "blue", 6, 1, "right") },
                Columns("", "", "", "YB")));
            var simulation = new GameSimulation(level);
            Assert.AreEqual(2, simulation.Boxes.Remaining(3));

            simulation.TryTap("A");
            simulation.Advance(2000);

            Assert.AreEqual(1, simulation.Boxes.Remaining(3));
            Assert.AreEqual(BallColor.Blue, simulation.Boxes.ColorAt(3, 0));
        }

        [Test]
        public void BallWithoutMatchingBox_KeepsCirculating()
        {
            var simulation = new GameSimulation(Level(BeltTrap()));
            simulation.TryTap("Y0");

            simulation.Advance(10000);

            Assert.AreEqual(3, simulation.Belt.Count);
            Assert.IsTrue(simulation.IsSettled);
            Assert.AreEqual(SimState.Playing, simulation.State);
        }

        [Test]
        public void FullBeltWithNothingToCollect_Loses()
        {
            var simulation = new GameSimulation(Level(BeltTrap()));
            var log = new List<SimEvent>();

            // Tap dồn dập: bóng ra nhanh hơn băng nhận nên phễu còn dư khi băng đầy.
            for (var i = 0; i <= 8; i++)
            {
                Assert.IsTrue(simulation.TryTap("Y" + i));
                Run(simulation, 150, log);
            }
            Run(simulation, 3000, log);

            Assert.AreEqual(SimState.Lost, simulation.State);
            Assert.AreEqual(LoseReason.BeltFull, simulation.LoseReason);
            Assert.AreEqual(24, simulation.Belt.Count);
            Assert.Greater(simulation.Funnel.Count, 0);
            Assert.AreEqual(1, log.Count(e => e.Type == SimEventType.GameLost));
            Assert.IsFalse(simulation.TryTap("B"));
        }

        [Test]
        public void AfterGameEnds_TimeStops()
        {
            var simulation = new GameSimulation(SingleBlock(3));
            simulation.TryTap("A");
            simulation.Advance(5000);
            var endTime = simulation.TimeMs;
            simulation.ClearEvents();

            simulation.Advance(5000);

            Assert.AreEqual(endTime, simulation.TimeMs);
            Assert.AreEqual(0, simulation.Events.Count);
        }

        [TestCase(false, true)]
        [TestCase(true, false)]
        public void FullBelt_IsDeadlockedOnlyWithoutACollectableBall(bool lastBallMatches, bool expected)
        {
            var config = new SimConfig();
            var belt = new Conveyor(config);
            var boxes = new BoxColumns(
                new[] { new[] { BallColor.Blue }, new BallColor[0], new BallColor[0], new BallColor[0] }, 3);
            var funnel = new Funnel();
            funnel.Add(BallColor.Yellow, config.BeltSlots - 1);
            funnel.Add(lastBallMatches ? BallColor.Blue : BallColor.Yellow, 1);
            var events = new List<SimEvent>();

            for (var i = 0; i < config.BeltSlots; i++) belt.Step(funnel, boxes, events, i);

            Assert.IsTrue(belt.IsFull);
            Assert.AreEqual(expected, GameRules.IsBeltDeadlocked(belt, boxes));
        }
    }
}
