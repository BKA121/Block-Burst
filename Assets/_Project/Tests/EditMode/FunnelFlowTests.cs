using System.Collections.Generic;
using BlockBurst.Core;
using BlockBurst.Game.Views;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BlockBurst.Tests
{
    /// <summary>
    /// Vật lý phễu: thả bóng vào phễu thật của scene như khi block vỡ, rồi cho một băng giả nhận bóng ở miệng.
    /// Băng có lúc trống, có lúc bận (bóng chờ ở miệng và cọ). Mọi quả đều phải ra được, không quả nào lọt ngoài,
    /// không quả nào bật lên và không lún thấy được vào quả khác hay vào thành.
    /// </summary>
    public sealed class FunnelFlowTests
    {
        const float Step = 1f / 60f;
        /// <summary>Số khung hình giữa hai nhịp băng (0,1 giây).</summary>
        const int FramesPerBeltStep = 6;
        /// <summary>Thời gian tối đa miệng trống trong khi băng đang chờ nhận.</summary>
        const float LongestWait = 2.5f;
        /// <summary>Độ lún lớn nhất cho phép, cỡ vài điểm ảnh trên điện thoại.</summary>
        const float DeepestOverlap = 0.06f;
        /// <summary>Nửa đầu là lượt vừa, nửa sau là lượt đông bóng như màn có block nhân.</summary>
        const int Rounds = 60;
        /// <summary>Lượt đông có từ 50 tới 100 quả; chơi thật hiếm khi nhiều hơn.</summary>
        const int FewestHeavy = 50;
        const int MostBalls = 100;

        [Test]
        public void EveryBallGetsThroughTheMouth()
        {
            var scene = SceneWiringTests.Open("Assets/_Project/Scenes/Gameplay.unity");
            var theme = AssetDatabase.LoadAssetAtPath<ThemeConfig>("Assets/_Project/Settings/ThemeConfig.asset");
            var previous = Physics2D.simulationMode;
            var balls = new List<BallView>();
            var report = new List<string>();
            var walls = new List<Vector2[]>();
            try
            {
                StageLayout layout = null;
                ConveyorView conveyor = null;
                foreach (var root in scene.GetRootGameObjects())
                {
                    if (layout == null) layout = root.GetComponentInChildren<StageLayout>();
                    if (conveyor == null) conveyor = root.GetComponentInChildren<ConveyorView>();
                }
                layout.Configure(7, 8);
                conveyor.Initialize(new SimConfig());
                Physics2D.simulationMode = SimulationMode2D.Script;

                var random = new System.Random(99);
                var beltRadius = theme.ball.GetComponent<CircleCollider2D>().radius * layout.BeltBallScale;
                var longest = 0f;
                var taken = 0;
                var busyFrames = 0f;
                var forced = 0;
                var rise = 0f;
                var ballDepth = 0f;
                var wallDepth = 0f;
                foreach (var root in scene.GetRootGameObjects())
                foreach (var edge in root.GetComponentsInChildren<EdgeCollider2D>())
                    if (edge.transform != layout.FunnelGate)
                    {
                        var points = edge.points;
                        for (var i = 0; i < points.Length; i++)
                            points[i] = edge.transform.TransformPoint(points[i] + edge.offset);
                        walls.Add(points);
                    }

                for (var round = 0; round < Rounds; round++)
                {
                    var flow = new FunnelFlow { MaxRise = layout.MaxRiseSpeed };
                    flow.PlaceGate(layout.FunnelGate, conveyor.BallPosition(0f), beltRadius, layout.MouthPress);
                    Physics2D.SyncTransforms();

                    // Nhiều block vỡ nối nhau, mỗi block 3, 6 hoặc 12 quả, có block nhân đôi ở lượt đông.
                    var heavy = round >= Rounds / 2;
                    var pending = new List<(float at, Vector3 from, int index, int across)>();
                    var blocks = heavy ? int.MaxValue : 1 + random.Next(4);
                    var wanted = heavy ? random.Next(FewestHeavy, MostBalls + 1) : MostBalls;
                    for (var b = 0; b < blocks && pending.Count < wanted; b++)
                    {
                        var cells = new[] { 1, 2, 4 }[random.Next(3)];
                        var factor = heavy && random.Next(4) == 0 ? 2 : 1;
                        var width = cells == 4 ? 2 : cells == 2 && random.Next(2) == 0 ? 2 : 1;
                        var from = layout.CellCenter(random.Next(7 - width + 1), random.Next(8), width, 1);
                        for (var i = 0; i < cells * 3 * factor && pending.Count < MostBalls; i++)
                            pending.Add((b * 0.4f + i * 0.07f, from, i, width * 2));
                    }

                    var time = 0f;
                    var waiting = 0f;
                    var busyUntil = heavy ? 2f + random.Next(5) : round % 3 == 0 ? 3f : 0f;
                    var frame = 0;
                    while ((pending.Count > 0 || balls.Count > 0) && time < 60f)
                    {
                        for (var i = pending.Count - 1; i >= 0; i--)
                        {
                            if (pending[i].at > time) continue;
                            var spawn = pending[i];
                            pending.RemoveAt(i);
                            var ball = Object.Instantiate(theme.ball);
                            ball.Scale = layout.FallingBallScale;
                            var offset = (spawn.index % spawn.across - (spawn.across - 1) * 0.5f) * layout.BurstSpacing;
                            var spot = FunnelFlow.FreeSpot(balls,
                                new Vector2(spawn.from.x + offset, spawn.from.y), ball.Radius);
                            ball.Drop(new Vector3(spot.x, spot.y, layout.FallZ),
                                new Vector2((float)(random.NextDouble() * 1.2 - 0.6), -4f));
                            balls.Add(ball);
                        }

                        flow.Simulate(Step, balls);
                        foreach (var ball in balls) rise = Mathf.Max(rise, ball.Velocity.y);
                        flow.Tick(Step, balls);
                        time += Step;
                        frame++;

                        foreach (var ball in balls)
                        {
                            var position = ball.transform.position;
                            Assert.Less(Mathf.Abs(position.x), 5.7f, "Lọt ra ngoài thành: " + position);
                            Assert.Greater(position.y, flow.Mouth.y - 0.1f, "Lọt qua cửa miệng phễu: " + position);
                        }
                        Measure(balls, walls, ref ballDepth, ref wallDepth);

                        // Thỉnh thoảng băng kín chỗ một lúc.
                        if (time >= busyUntil && random.Next(600) == 0)
                            busyUntil = time + 0.5f + (float)random.NextDouble() * 2f;
                        var busy = time < busyUntil;
                        // Chỉ tính chờ khi đã có bóng xuống tới phễu.
                        if (!busy && balls.Exists(x => x.transform.position.y < flow.Mouth.y + 2f)) waiting += Step;
                        if (busy) busyFrames++;

                        if (frame % FramesPerBeltStep != 0) continue;
                        if (busy)
                        {
                            flow.Rub(balls, layout.RubImpulse);
                            waiting = 0f;
                            continue;
                        }

                        BallView mouth = null;
                        foreach (var ball in balls)
                            if (flow.IsAtMouth(ball) &&
                                (mouth == null || ball.transform.position.y < mouth.transform.position.y))
                                mouth = ball;
                        if (mouth == null)
                        {
                            if (waiting <= LongestWait) continue;
                            report.Add("lượt " + round + " lúc " + time.ToString("0.0") + " còn " + balls.Count +
                                       " quả: " + string.Join(" ",
                                           balls.ConvertAll(x => ((Vector2)x.transform.position).ToString("F1"))));
                            break;
                        }

                        longest = Mathf.Max(longest, waiting);
                        waiting = 0f;
                        taken++;
                        balls.Remove(mouth);
                        Object.DestroyImmediate(mouth.gameObject);
                        flow.BallLeft(balls, layout.NeckDropSpeed);
                    }

                    forced += flow.ForcedCount;
                    if (time >= 60f) report.Add("lượt " + round + " không rút hết sau 60 giây");
                    foreach (var ball in balls) Object.DestroyImmediate(ball.gameObject);
                    balls.Clear();
                }

                Debug.Log("[flow] số quả qua miệng " + taken + ", miệng trống lâu nhất " + longest.ToString("0.00") +
                          " giây, băng bận " + (busyFrames * Step).ToString("0") + " giây, ép gỡ kẹt " + forced +
                          " lần, đi lên nhanh nhất " + rise.ToString("0.00") + ", lún bóng " +
                          ballDepth.ToString("0.000") + ", lún thành " + wallDepth.ToString("0.000"));
                CollectionAssert.IsEmpty(report);
                Assert.LessOrEqual(rise, layout.MaxRiseSpeed + 0.001f, "Có quả bật lên");
                Assert.LessOrEqual(ballDepth, DeepestOverlap, "Hai bóng lún vào nhau");
                Assert.LessOrEqual(wallDepth, DeepestOverlap, "Bóng lún vào thành");
            }
            finally
            {
                foreach (var ball in balls)
                    if (ball != null) Object.DestroyImmediate(ball.gameObject);
                Physics2D.simulationMode = previous;
                SceneWiringTests.Close(scene);
            }
        }

        /// <summary>Độ lún lớn nhất giữa hai bóng và giữa bóng với thành phễu.</summary>
        static void Measure(List<BallView> balls, List<Vector2[]> walls, ref float ballDepth, ref float wallDepth)
        {
            for (var i = 0; i < balls.Count; i++)
            {
                Vector2 position = balls[i].transform.position;
                for (var k = i + 1; k < balls.Count; k++)
                    ballDepth = Mathf.Max(ballDepth, balls[i].Radius + balls[k].Radius -
                                                     Vector2.Distance(position, balls[k].transform.position));
                foreach (var wall in walls)
                    for (var s = 0; s + 1 < wall.Length; s++)
                    {
                        var along = wall[s + 1] - wall[s];
                        var t = Mathf.Clamp01(Vector2.Dot(position - wall[s], along) / along.sqrMagnitude);
                        var depth = balls[i].Radius - Vector2.Distance(position, wall[s] + along * t);
                        wallDepth = Mathf.Max(wallDepth, depth);
                    }
            }
        }
    }
}
