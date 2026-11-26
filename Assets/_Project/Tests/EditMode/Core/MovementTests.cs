using System.Collections.Generic;
using System.Linq;
using BlockBurst.Core;
using NUnit.Framework;
using static BlockBurst.Tests.TestLevels;

namespace BlockBurst.Tests
{
    public sealed class MovementTests
    {
        /// <summary>Tạo level chỉ để thử di chuyển: mỗi block vàng, hộp đủ chứa.</summary>
        static GameSimulation Create(params BlockData[] blocks)
        {
            var cells = blocks.Sum(b => b.w * b.h);
            return new GameSimulation(Level(Round(blocks, Columns(new string('Y', cells), "", "", ""))));
        }

        static List<SimEvent> Tap(GameSimulation simulation, string id)
        {
            var log = new List<SimEvent>();
            Assert.IsTrue(simulation.TryTap(id));
            Run(simulation, 3000, log);
            return log;
        }

        static SimEvent First(IEnumerable<SimEvent> log, SimEventType type) => log.First(e => e.Type == type);

        static string FirstTarget(GameSimulation simulation, IEnumerable<SimEvent> log) =>
            simulation.Board.Spec(First(log, SimEventType.ArrowFired).Target).Id;

        [Test]
        public void FreePath_SlidesOneCellPerStepThenBurstsAtEdge()
        {
            var simulation = Create(Block("A", "yellow", 2, 0, "right"));

            var log = Tap(simulation, "A");

            Assert.AreEqual(4, log.Count(e => e.Type == SimEventType.BlockStep));
            var burst = First(log, SimEventType.BlockBurst);
            Assert.AreEqual(4 * 60, burst.TimeMs);
            Assert.AreEqual(6, burst.X);
            Assert.AreEqual(4 * 60 + 120, First(log, SimEventType.ChainEnded).TimeMs);
        }

        [Test]
        public void BlockAtEdgeFacingOut_BurstsImmediately()
        {
            var simulation = Create(Block("A", "yellow", 0, 3, "left"));

            var log = Tap(simulation, "A");

            Assert.AreEqual(0, First(log, SimEventType.BlockBurst).TimeMs);
            Assert.AreEqual(0, log.Count(e => e.Type == SimEventType.ArrowFired));
        }

        [Test]
        public void TouchingBlocks_CollideImmediately()
        {
            var simulation = Create(Block("A", "yellow", 0, 0, "right"), Block("B", "yellow", 1, 0, "down"));

            var log = Tap(simulation, "A");

            Assert.AreEqual(0, First(log, SimEventType.ArrowFired).TimeMs);
            Assert.AreEqual(300, First(log, SimEventType.BlockBurst).TimeMs);
            Assert.AreEqual(300, First(log, SimEventType.BlockActivated).TimeMs);
        }

        [Test]
        public void HitBlock_StartsMovingAfterChargeAndUsesFreedCells()
        {
            // B đi sang trái xuyên qua chỗ A vừa vỡ rồi tới biên.
            var simulation = Create(Block("A", "yellow", 0, 0, "right"), Block("B", "yellow", 1, 0, "left"));

            var log = Tap(simulation, "A");

            Assert.AreEqual(300 + 140, First(log, SimEventType.BlockStep).TimeMs);
            CollectionAssert.AreEqual(new[] { "A", "B" }, Ids(simulation, log, SimEventType.BlockBurst));
            Assert.AreEqual(2, First(log, SimEventType.ChainEnded).Count);
        }

        [Test]
        public void TwoTargetsInSameColumn_ChoosesUpperOne()
        {
            var simulation = Create(
                Block("A", "yellow", 0, 0, "right", 1, 2),
                Block("Low", "yellow", 3, 1, "right"),
                Block("High", "yellow", 3, 0, "right"));

            var log = Tap(simulation, "A");

            Assert.AreEqual("High", FirstTarget(simulation, log));
        }

        [Test]
        public void TwoTargetsInSameRow_ChoosesLeftOne()
        {
            var simulation = Create(
                Block("A", "yellow", 0, 0, "down", 2, 1),
                Block("Right", "yellow", 1, 4, "down"),
                Block("Left", "yellow", 0, 4, "down"));

            var log = Tap(simulation, "A");

            Assert.AreEqual("Left", FirstTarget(simulation, log));
        }

        [Test]
        public void UpperTargetWinsOverLeftTarget()
        {
            // "Tall" bắt đầu ở hàng 1, cao hơn "Left" ở hàng 2, dù nằm bên phải.
            var simulation = Create(
                Block("A", "yellow", 0, 5, "up", 2, 1),
                Block("Left", "yellow", 0, 2, "left"),
                Block("Tall", "yellow", 1, 1, "left", 1, 2));

            var log = Tap(simulation, "A");

            Assert.AreEqual("Tall", FirstTarget(simulation, log));
        }

        [Test]
        public void LargeBlock_IsBlockedByASingleCellOnItsPath()
        {
            var simulation = Create(
                Block("A", "yellow", 0, 0, "right", 2, 2),
                Block("B", "yellow", 5, 1, "up"));

            var log = Tap(simulation, "A");

            var arrow = First(log, SimEventType.ArrowFired);
            Assert.AreEqual(3 * 60, arrow.TimeMs);
            Assert.AreEqual("B", simulation.Board.Spec(arrow.Target).Id);
            Assert.AreEqual(12, First(log, SimEventType.BlockBurst).BallCount);
        }
    }
}
