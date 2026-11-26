using System.Collections.Generic;
using System.Linq;
using BlockBurst.Core;
using NUnit.Framework;
using static BlockBurst.Tests.TestLevels;

namespace BlockBurst.Tests
{
    public sealed class RoundTests
    {
        static RoundData EasyRound(string color, char box, string id) =>
            Round(new[] { Block(id, color, 6, 0, "right") }, Columns("", "", "", box.ToString()), id);

        static LevelData TwoRounds() => Level(EasyRound("yellow", 'Y', "A"), EasyRound("blue", 'B', "Z"));

        [Test]
        public void ClearingFirstRound_LoadsSecondRoundAfterTransition()
        {
            var simulation = new GameSimulation(TwoRounds(), NoFall());
            var log = new List<SimEvent>();
            simulation.TryTap("A");

            Run(simulation, 1000, log);

            Assert.AreEqual(SimState.RoundTransition, simulation.State);
            Assert.AreEqual(1000, log.Single(e => e.Type == SimEventType.RoundCleared).TimeMs);
            Assert.IsFalse(simulation.TryTap("A"));
            Assert.IsFalse(simulation.TryTap("Z"));

            Run(simulation, 800, log);

            var started = log.Single(e => e.Type == SimEventType.RoundStarted);
            Assert.AreEqual(1800, started.TimeMs);
            Assert.AreEqual(1, started.Round);
            Assert.AreEqual(1, simulation.RoundIndex);
            Assert.AreEqual(1, simulation.Board.AliveCount);
            Assert.AreEqual(0, simulation.Belt.Count);
            Assert.IsTrue(simulation.CanTap);
        }

        [Test]
        public void ClearingLastRound_WinsTheLevel()
        {
            var simulation = new GameSimulation(TwoRounds(), NoFall());
            var log = new List<SimEvent>();
            simulation.TryTap("A");
            Run(simulation, 1800, log);
            Assert.AreEqual(0, log.Count(e => e.Type == SimEventType.GameWon));

            Assert.IsTrue(simulation.TryTap("Z"));
            Run(simulation, 5000, log);

            Assert.AreEqual(SimState.Won, simulation.State);
            Assert.AreEqual(2, log.Count(e => e.Type == SimEventType.RoundCleared));
            Assert.AreEqual(1, log.Count(e => e.Type == SimEventType.GameWon));
        }

        [Test]
        public void LosingInSecondRound_LosesTheLevel_AndRestartBeginsAtFirstRound()
        {
            var level = Level(EasyRound("yellow", 'Y', "A"), BeltTrap());
            var simulation = new GameSimulation(level);
            simulation.TryTap("A");
            simulation.Advance(1800);

            for (var i = 0; i <= 8 && simulation.State == SimState.Playing; i++)
            {
                simulation.TryTap("Y" + i);
                simulation.Advance(1000);
            }
            // Chỗ trống cuối cùng phải quay tới cổng vào thì băng mới đầy.
            simulation.Advance(3000);

            Assert.AreEqual(SimState.Lost, simulation.State);
            Assert.AreEqual(1, simulation.RoundIndex);
            Assert.AreEqual(0, new GameSimulation(level).RoundIndex);
        }

        [Test]
        public void Replay_SucceedsAcrossRounds()
        {
            var result = SolutionReplayer.Replay(TwoRounds());

            Assert.IsTrue(result.Success, result.Message);
        }

        [Test]
        public void Replay_FailsWhenSolutionIsIncomplete()
        {
            var level = TwoRounds();
            level.rounds[1].solution = new string[0];

            var result = SolutionReplayer.Replay(level);

            Assert.IsFalse(result.Success);
            StringAssert.Contains("Lượt 2", result.Message);
        }

        [Test]
        public void Replay_FailsWhenSolutionLoses()
        {
            var round = BeltTrap();
            round.solution = Enumerable.Range(0, 9).Select(i => "Y" + i).ToArray();

            var result = SolutionReplayer.Replay(Level(round));

            Assert.IsFalse(result.Success);
            StringAssert.Contains("BeltFull", result.Message);
        }

        [Test]
        public void Replay_SucceedsWhenTrapIsPlayedInTheRightOrder()
        {
            var round = BeltTrap();
            round.solution = new[] { "B" }.Concat(Enumerable.Range(0, 9).Select(i => "Y" + i)).ToArray();

            var result = SolutionReplayer.Replay(Level(round));

            Assert.IsTrue(result.Success, result.Message);
        }
    }
}
