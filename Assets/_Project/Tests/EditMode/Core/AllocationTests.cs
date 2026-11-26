using BlockBurst.Core;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using static BlockBurst.Tests.TestLevels;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace BlockBurst.Tests
{
    public sealed class AllocationTests
    {
        [Test]
        public void AdvancingFrames_DoesNotAllocateMemory()
        {
            var simulation = new GameSimulation(Demo());
            // Chạy một chuỗi trước để code được nạp sẵn.
            simulation.TryTap("E");
            for (var i = 0; i < 200; i++)
            {
                simulation.Advance(16);
                simulation.ClearEvents();
            }

            Assert.That(() =>
            {
                simulation.TryTap(0);
                for (var i = 0; i < 300; i++)
                {
                    simulation.Advance(16);
                    simulation.ClearEvents();
                }
            }, Is.Not.AllocatingGCMemory());
        }
    }
}
