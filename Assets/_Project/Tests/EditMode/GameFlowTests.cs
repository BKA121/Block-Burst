using System.Collections.Generic;
using BlockBurst.Core;
using BlockBurst.Game.App;
using BlockBurst.Game.Controllers;
using BlockBurst.Game.Views;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BlockBurst.Tests
{
    public sealed class GameFlowTests
    {
        static readonly int[] Built = { 1, 3, 7 };

        [Test]
        public void NewPlayer_StartsAtFirstLevel_AndOnlyItIsOpen()
        {
            var progress = new LevelProgress();

            Assert.AreEqual(1, progress.CurrentLevel(Built));
            Assert.IsTrue(progress.IsUnlocked(1, Built));
            Assert.IsFalse(progress.IsUnlocked(3, Built));
            Assert.IsFalse(progress.vibrationOff, "Rung mặc định bật.");
        }

        [Test]
        public void WinningALevel_OpensTheNextBuiltOne()
        {
            var progress = new LevelProgress();

            progress.Complete(1);
            progress.Complete(1);

            Assert.AreEqual(1, progress.completed.Count);
            Assert.AreEqual(3, progress.CurrentLevel(Built));
            Assert.IsTrue(progress.IsUnlocked(3, Built));
            Assert.IsFalse(progress.IsUnlocked(7, Built));
            Assert.IsFalse(progress.IsUnlocked(2, Built), "Level chưa làm không mở.");
        }

        [Test]
        public void AfterEveryLevel_CurrentStaysOnTheLast_AndThereIsNoNext()
        {
            var progress = new LevelProgress { completed = new List<int> { 1, 3, 7 } };

            Assert.AreEqual(7, progress.CurrentLevel(Built));
            Assert.AreEqual(7, LevelProgress.NextAfter(3, Built));
            Assert.AreEqual(0, LevelProgress.NextAfter(7, Built));
        }

        static TutorialData Tutorial() => new TutorialData { text = "Hi", taps = new[] { "A", "B" } };

        [Test]
        public void Tutorial_OnlyAllowsThePointedBlock_ThenFreesPlay()
        {
            var tutorial = new TutorialController(Tutorial(), false);
            Assert.IsTrue(tutorial.HasPopup);
            Assert.AreEqual("A", tutorial.Target);
            Assert.IsFalse(tutorial.Allows("B"));

            tutorial.Tapped("A");
            tutorial.Tapped("B");

            Assert.IsFalse(tutorial.IsGuiding);
            Assert.IsTrue(tutorial.Allows("C"));

            tutorial.Restart();
            Assert.AreEqual("A", tutorial.Target);
        }

        [Test]
        public void Tutorial_SkipsBlocksThatAreGone()
        {
            var tutorial = new TutorialController(Tutorial(), false);

            tutorial.SkipUnavailable(id => id != "A");

            Assert.AreEqual("B", tutorial.Target);
        }

        [Test]
        public void Tutorial_IsOffForCompletedOrPlainLevels()
        {
            foreach (var tutorial in new[]
                     {
                         new TutorialController(Tutorial(), true), new TutorialController(null, false),
                         new TutorialController(new TutorialData(), false)
                     })
            {
                Assert.IsFalse(tutorial.HasPopup);
                Assert.IsFalse(tutorial.IsGuiding);
                Assert.IsTrue(tutorial.Allows("A"));
            }
        }

        [Test]
        public void Layout_CellCentersMapBackToTheSameCell()
        {
            var host = new GameObject("layout");
            var layout = host.AddComponent<StageLayout>();
            layout.Configure(7, 8);

            for (var y = 0; y < 8; y++)
            for (var x = 0; x < 7; x++)
            {
                Assert.IsTrue(layout.TryGetCell(layout.CellCenter(x, y), out var cx, out var cy));
                Assert.AreEqual(x, cx);
                Assert.AreEqual(y, cy);
            }
            Assert.IsFalse(layout.TryGetCell(new Vector3(100f, 0f, 0f), out _, out _));
            Object.DestroyImmediate(host);
        }

        [Test]
        public void EveryLevelFile_IsValidAndItsSolutionWins()
        {
            var guids = AssetDatabase.FindAssets("t:TextAsset", new[] { "Assets/_Project/Levels" });
            Assert.IsNotEmpty(guids);

            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var level = LevelLoader.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(path).text);

                CollectionAssert.IsEmpty(LevelValidator.Validate(level), path);
                var result = SolutionReplayer.Replay(level);
                Assert.IsTrue(result.Success, path + ": " + result.Message);

                var taps = level.tutorial?.taps;
                if (taps == null) continue;
                for (var i = 0; i < taps.Length; i++)
                    Assert.AreEqual(level.rounds[0].solution[i], taps[i],
                        path + ": hướng dẫn phải đi theo lời giải.");
            }
        }
    }
}
