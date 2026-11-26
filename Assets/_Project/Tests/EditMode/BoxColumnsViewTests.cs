using System.Collections.Generic;
using BlockBurst.Core;
using BlockBurst.Game.Pooling;
using BlockBurst.Game.Views;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BlockBurst.Tests
{
    public sealed class BoxColumnsViewTests
    {
        const float Step = 1f / 60f;

        [Test]
        public void NextBox_MovesUpOnlyAfterTheFullBoxHasDisappeared()
        {
            var theme = AssetDatabase.LoadAssetAtPath<ThemeConfig>("Assets/_Project/Settings/ThemeConfig.asset");
            var host = new GameObject("boxes");
            try
            {
                var layout = host.AddComponent<StageLayout>();
                var pools = new PoolRegistry();
                var boxPool = pools.CreateComponentPool("box", theme.collectBox, 8, host.transform);
                var ballPool = pools.CreateComponentPool("ball", theme.ball, 6, host.transform);
                var view = new BoxColumnsView(theme, layout, boxPool, ballPool);
                var left = 0;
                var landed = 0;
                view.BoxLeft += _ => left++;
                view.BallLanded += () => landed++;
                view.Build(new BoxColumns(new[]
                {
                    new[] { BallColor.Yellow, BallColor.Blue, BallColor.Pink }, new BallColor[0], new BallColor[0],
                    new BallColor[0]
                }, 3));
                var boxes = new List<BoxView>(host.GetComponentsInChildren<BoxView>());
                var front = layout.BoxPosition(0, 4, 0);
                var second = layout.BoxPosition(0, 4, 1);
                boxes.Sort((a, b) => b.transform.localPosition.y.CompareTo(a.transform.localPosition.y));
                Assert.AreEqual(3, boxes.Count);

                // Core lấp đầy liền hai hộp, nhanh hơn hình ảnh.
                for (var box = 0; box < 2; box++)
                {
                    for (var fill = 1; fill <= 3; fill++) view.Receive(0, ballPool.Get(), fill);
                    view.Complete(0);
                }

                var frames = 0;
                while (!view.IsIdle && frames++ < 600)
                {
                    view.Tick(Step);
                    if (boxes[0].gameObject.activeSelf)
                    {
                        Assert.Less(Vector3.Distance(second, boxes[1].transform.localPosition), 0.01f,
                            "Hộp sau tiến lên khi hộp đầu chưa biến mất.");
                        Assert.LessOrEqual(landed, 3, "Bóng của hộp sau nằm vào trước khi hộp tới.");
                    }
                    else if (boxes[1].gameObject.activeSelf)
                    {
                        // Được tiến từ hàng ba lên hàng hai, nhưng không vượt quá hàng hai.
                        Assert.LessOrEqual(boxes[2].transform.localPosition.y, second.y + 0.01f,
                            "Hộp thứ ba tiến lên hàng đầu khi hộp thứ hai chưa biến mất.");
                    }
                }

                Assert.IsTrue(view.IsIdle, "Không hoàn tất.");
                Assert.AreEqual(2, left);
                Assert.AreEqual(6, landed);
                Assert.IsFalse(boxes[0].gameObject.activeSelf || boxes[1].gameObject.activeSelf);
                for (var i = 0; i < 60; i++) view.Tick(Step);
                Assert.Less(Vector3.Distance(front, boxes[2].transform.localPosition), 0.01f);
                Assert.AreEqual(0, ballPool.ActiveCount);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
