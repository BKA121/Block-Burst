using System.Collections.Generic;
using BlockBurst.Core;
using BlockBurst.Game.Pooling;
using UnityEngine;

namespace BlockBurst.Game.Views
{
    /// <summary>
    /// Bóng rơi vào phễu và chạy trên băng chuyền. Trong phễu bóng lăn tự nhiên theo vật lý;
    /// quả nào tới miệng phễu thì quả đó rơi xuống chỗ trống trên băng ngay bên dưới.
    /// </summary>
    public sealed class BallsView : IFunnelMouth
    {
        const float BeltEase = 22f;
        const float ScaleSpeed = 8f;
        const float GrowSeconds = 0.1f;
        const float DropSpeed = 4f;
        const float SideSpeed = 0.6f;
        const int BallsAcrossCell = 2;

        enum Phase : byte
        {
            None,
            /// <summary>Chưa tới lượt tuôn ra khỏi block.</summary>
            Waiting,
            /// <summary>Đang rơi, lăn hoặc nằm trong phễu.</summary>
            Falling,
            /// <summary>Đang rơi từ miệng phễu xuống băng.</summary>
            Dropping,
            Belt
        }

        struct BallState
        {
            public BallView View;
            public Phase Phase;
            public float Delay;
            public float Age;
            public float Drop;
            public Vector3 Position;
            public Vector3 Start;
            public Vector2 Velocity;
            public bool Settled;
        }

        readonly ThemeConfig _theme;
        readonly StageLayout _layout;
        readonly ObjectPool<BallView> _pool;
        readonly ConveyorView _belt;
        readonly float _releaseGap;
        readonly BallState[] _balls;
        /// <summary>Id các quả chưa lên băng.</summary>
        readonly List<int> _funnel;
        readonly List<BallView> _falling;
        readonly FunnelFlow _flow = new FunnelFlow();
        /// <summary>Bán kính bóng khi đã phóng to đủ trong phễu.</summary>
        readonly float _fallingRadius;

        public BallsView(ThemeConfig theme, StageLayout layout, ObjectPool<BallView> pool, ConveyorView belt,
            int maxBalls, float releaseGap)
        {
            _theme = theme;
            _layout = layout;
            _pool = pool;
            _belt = belt;
            _releaseGap = releaseGap;
            _balls = new BallState[maxBalls + 1];
            _funnel = new List<int>(maxBalls);
            _falling = new List<BallView>(maxBalls);

            var beltBallRadius = theme.ball.GetComponent<CircleCollider2D>().radius * layout.BeltBallScale;
            _flow.PlaceGate(layout.FunnelGate, belt.BallPosition(0f), beltBallRadius, layout.MouthPress);
            _flow.MaxRise = layout.MaxRiseSpeed;
            _fallingRadius = theme.ball.GetComponent<CircleCollider2D>().radius * layout.FallingBallScale;
        }

        /// <summary>Số quả chưa lên băng.</summary>
        public int FunnelCount => _funnel.Count;

        /// <summary>Core hỏi: quả nào đang ở miệng phễu.</summary>
        public bool TryGetBall(out int ballId)
        {
            ballId = 0;
            var lowest = float.MaxValue;
            for (var i = 0; i < _funnel.Count; i++)
            {
                var id = _funnel[i];
                if (_balls[id].Phase != Phase.Falling || !_flow.IsAtMouth(_balls[id].View)) continue;
                var y = _balls[id].View.transform.position.y;
                if (y >= lowest) continue;
                lowest = y;
                ballId = id;
            }
            return ballId != 0;
        }

        /// <summary>Block vỡ: bóng tuôn ra từng quả, rải theo bề ngang block.</summary>
        /// <param name="junk">Số bóng rác nằm ở cuối loạt.</param>
        public void Spawn(int firstId, int count, BallColor color, Vector3 center, int widthInCells, int junk = 0)
        {
            var across = widthInCells * BallsAcrossCell;
            for (var i = 0; i < count; i++)
            {
                var id = firstId + i;
                var view = _pool.Get();
                view.Material = _theme.Colors((int)(i < count - junk ? color : BallColor.Junk)).ball;
                view.Visible = false;
                var offset = (i % across - (across - 1) * 0.5f) * _layout.BurstSpacing;
                var position = new Vector3(center.x + offset, center.y, _layout.FallZ);
                view.transform.localPosition = position;
                _balls[id] = new BallState
                {
                    View = view,
                    Phase = Phase.Waiting,
                    Delay = i * _releaseGap,
                    Position = position,
                    Velocity = new Vector2(Random.Range(-SideSpeed, SideSpeed), -DropSpeed)
                };
                _funnel.Add(id);
            }
        }

        /// <summary>Băng nhận quả đang ở miệng phễu: quả rơi xuống chỗ ngay bên dưới.</summary>
        public void EnterBelt(int id)
        {
            var view = _balls[id].View;
            if (view == null) return;

            _funnel.Remove(id);
            _falling.Remove(view);
            view.Hold();
            view.Visible = true;
            _balls[id].Start = view.transform.localPosition;
            _balls[id].Position = _balls[id].Start;
            _balls[id].Phase = Phase.Dropping;
            _balls[id].Drop = 0f;
            _balls[id].Settled = false;

            _flow.BallLeft(_falling, _layout.NeckDropSpeed);
        }

        /// <summary>Băng vừa nhích một chỗ mà dưới miệng phễu có bóng: quả đang chờ cọ vào nó.</summary>
        public void RubAgainstBelt() => _flow.Rub(_falling, _layout.RubImpulse);

        /// <summary>Trao quả bóng cho hộp: từ đây BoxColumnsView điều khiển nó.</summary>
        public BallView Take(int id)
        {
            var view = _balls[id].View;
            _balls[id] = default;
            return view;
        }

        /// <summary>Cho vật lý của bóng trong phễu chạy.</summary>
        public void Simulate(float delta) => _flow.Simulate(delta, _falling);

        public void Tick(float delta, Conveyor belt, float progress)
        {
            TickFunnel(delta);
            TickBelt(delta, belt, progress);
        }

        public void Clear()
        {
            _funnel.Clear();
            _falling.Clear();
            _flow.Reset();
            System.Array.Clear(_balls, 0, _balls.Length);
        }

        void TickFunnel(float delta)
        {
            _falling.Clear();
            for (var i = 0; i < _funnel.Count; i++)
                if (_balls[_funnel[i]].Phase == Phase.Falling) _falling.Add(_balls[_funnel[i]].View);

            for (var i = 0; i < _funnel.Count; i++)
            {
                var id = _funnel[i];
                if (_balls[id].Phase == Phase.Waiting)
                {
                    _balls[id].Delay -= delta;
                    if (_balls[id].Delay > 0f) continue;

                    // Chỗ block vỡ đang có bóng thì quả mới hiện ngay phía trên, không mọc đè lên.
                    var wanted = _balls[id].Position;
                    var spot = FunnelFlow.FreeSpot(_falling, wanted, _fallingRadius);
                    _balls[id].Phase = Phase.Falling;
                    _balls[id].View.Visible = true;
                    _balls[id].View.Drop(new Vector3(spot.x, spot.y, wanted.z), _balls[id].Velocity);
                    _falling.Add(_balls[id].View);
                }

                var view = _balls[id].View;
                if (_balls[id].Age < GrowSeconds)
                {
                    // Vừa tuôn ra: phóng to nhanh.
                    _balls[id].Age += delta;
                    view.Scale = Mathf.Lerp(1f, _layout.FallingBallScale, _balls[id].Age / GrowSeconds);
                }
            }
            _flow.Tick(delta, _falling);
        }

        void TickBelt(float delta, Conveyor belt, float progress)
        {
            var ease = 1f - Mathf.Exp(-delta * BeltEase);
            for (var slot = 0; slot < belt.Capacity; slot++)
            {
                var id = belt[slot].Id;
                if (id == 0) continue;
                var ball = _balls[id];
                if (ball.View == null) continue;

                var target = _belt.BallPosition(slot + progress);
                if (ball.Phase == Phase.Dropping)
                {
                    // Rơi xuống chỗ đang chạy bên dưới: ngang theo băng, dọc nhanh dần.
                    ball.Drop = Mathf.Min(1f, ball.Drop + delta / _layout.DropSeconds);
                    var t = ball.Drop;
                    ball.Position = new Vector3(Mathf.Lerp(ball.Start.x, target.x, t),
                        Mathf.Lerp(ball.Start.y, target.y, t * t), Mathf.Lerp(ball.Start.z, target.z, t));
                    if (t >= 1f)
                    {
                        ball.Phase = Phase.Belt;
                        ball.Settled = true;
                    }
                }
                else if (ball.Settled) ball.Position = target;
                else
                {
                    ball.Position = Vector3.Lerp(ball.Position, target, ease);
                    ball.Settled = (ball.Position - target).sqrMagnitude < 0.02f;
                }
                ball.View.transform.localPosition = ball.Position;
                ball.View.Scale = Mathf.MoveTowards(ball.View.Scale, _layout.BeltBallScale, delta * ScaleSpeed);
                _balls[id] = ball;
            }
        }
    }
}
