using System;
using BlockBurst.Core;
using BlockBurst.Game.App;
using NUnit.Framework;
using static BlockBurst.Tests.TestLevels;

namespace BlockBurst.Tests
{
    public sealed class LevelDataTests
    {
        static LevelData Valid() => Level(Round(
            new[] { Block("A", "yellow", 0, 0, "right"), Block("B", "blue", 2, 0, "down") },
            Columns("Y", "B", "", ""),
            "A"));

        static void AssertError(LevelData level, string expected)
        {
            var errors = LevelValidator.Validate(level);

            StringAssert.Contains(expected, string.Join("\n", errors));
            Assert.Throws<ArgumentException>(() => new GameSimulation(level));
        }

        static void AssertBlockError(Action<BlockData> change, string expected)
        {
            var level = Valid();
            change(level.rounds[0].blocks[0]);
            AssertError(level, expected);
        }

        [Test]
        public void ValidLevels_HaveNoErrors()
        {
            CollectionAssert.IsEmpty(LevelValidator.Validate(Valid()));
            CollectionAssert.IsEmpty(LevelValidator.Validate(Demo()));
        }

        [Test]
        public void MissingLevel_OrRounds_IsReported()
        {
            AssertError(null, "Không có dữ liệu level");
            AssertError(Level(), "ít nhất một lượt");
            AssertError(Level(new RoundData()), "không có block");
        }

        [Test]
        public void BadBlockFields_AreReported()
        {
            AssertBlockError(b => b.id = "", "thiếu id");
            AssertBlockError(b => b.id = "B", "trùng id");
            AssertBlockError(b => b.type = "ghost", "chưa được hỗ trợ");
            AssertBlockError(b => b.dir = "north", "hướng không hợp lệ");
            AssertBlockError(b => b.color = "red", "màu không hợp lệ");
            AssertBlockError(b => b.w = 3, "kích thước không hợp lệ");
            AssertBlockError(b => b.x = 7, "ngoài board");
            AssertBlockError(b => b.x = 2, "chồng lên");
        }

        [Test]
        public void WrongColumnCount_IsReported()
        {
            var level = Valid();
            level.rounds[0].columns = Columns("Y", "B");

            AssertError(level, "đúng 4 cột");
        }

        [Test]
        public void BallsNotMatchingBoxes_IsReported()
        {
            var level = Valid();
            level.rounds[0].columns = Columns("YY", "B", "", "");

            AssertError(level, "hộp chứa được 6");
        }

        [Test]
        public void BallBalance_IsCheckedPerRound()
        {
            // Tổng cả hai lượt thì khớp nhưng từng lượt thì lệch.
            var level = Level(
                Round(new[] { Block("A", "yellow", 0, 0, "right") }, Columns("YY", "", "", "")),
                Round(new[] { Block("B", "yellow", 0, 0, "right") }, Columns("", "", "", "")));

            AssertError(level, "Lượt 2");
        }

        [Test]
        public void TooManyBlocks_IsReported()
        {
            var config = new SimConfig { MaxBlocksPerRound = 1 };

            var errors = LevelValidator.Validate(Valid(), config);

            StringAssert.Contains("quá 1 block", string.Join("\n", errors));
        }

        [Test]
        public void JunkAndUnknownSolutionIds_AreReported()
        {
            var junk = Valid();
            junk.rounds[0].junkPerBlock = 4;
            AssertError(junk, "bóng rác");

            var solution = Valid();
            solution.rounds[0].solution = new[] { "Q" };
            AssertError(solution, "không tồn tại");
        }

        [Test]
        public void Json_LoadsIntoAPlayableLevel()
        {
            const string json = @"{
              ""id"": 9, ""cols"": 5, ""rows"": 6,
              ""rounds"": [ {
                  ""blocks"": [ { ""id"": ""A"", ""type"": ""normal"", ""color"": ""pink"",
                                 ""x"": 1, ""y"": 2, ""w"": 2, ""h"": 1, ""dir"": ""up"" } ],
                  ""columns"": [ { ""boxes"": [""pink""] }, { ""boxes"": [] },
                                 { ""boxes"": [] }, { ""boxes"": [""pink""] } ],
                  ""solution"": [""A""]
              } ]
            }";

            var level = LevelLoader.Parse(json);

            Assert.AreEqual(9, level.id);
            Assert.AreEqual(5, level.cols);
            CollectionAssert.IsEmpty(LevelValidator.Validate(level));
            var result = SolutionReplayer.Replay(level);
            Assert.IsTrue(result.Success, result.Message);
        }

        [Test]
        public void EmptyJson_Throws()
        {
            Assert.Throws<ArgumentException>(() => LevelLoader.Parse("  "));
        }
    }
}
