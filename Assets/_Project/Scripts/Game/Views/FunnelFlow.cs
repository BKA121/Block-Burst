using System.Collections.Generic;
using UnityEngine;

namespace BlockBurst.Game.Views
{
    /// <summary>
    /// Dòng bóng trong phễu. Bóng tự lăn theo vật lý và luôn va chạm với nhau; lớp này chỉ: chạy vật lý
    /// theo bước nhỏ và chặn bóng bật lên, đặt cửa miệng phễu sát bóng trên băng, tìm quả đang ở miệng,
    /// cho quả sau tụt xuống kịp, tạo rung khi cọ vào bóng dưới băng và gỡ kẹt khi miệng trống mà bóng không xuống.
    /// </summary>
    public sealed class FunnelFlow
    {
        /// <summary>Bước vật lý nhỏ để bóng không lún vào nhau.</summary>
        const float MaxPhysicsStep = 1f / 120f;

        /// <summary>Quả cách vị trí nằm ở miệng không quá chừng này coi như đã tới miệng.</summary>
        const float ReadyHeight = 0.35f;
        const float ReadySide = 0.15f;
        /// <summary>Vùng ngay trên miệng: các quả ở đây được đẩy xuống khi miệng vừa trống.</summary>
        const float NeckHeight = 2.5f;
        const float NeckHalfWidth = 1.1f;

        const float Progress = 0.05f;
        const float NudgeEvery = 0.15f;
        const float NudgeSpeed = 1.2f;
        /// <summary>Kẹt quá lâu thì quả thấp nhất nặng dần lên và được kéo xuống chậm.</summary>
        const float PressAfter = 0.45f;
        const float PressSpeed = 1f;
        const float PressStartMass = 3f;
        const float PressMassPerSecond = 8f;
        const float PressMaxMass = 12f;
        /// <summary>Ép quá chừng này giây chưa xong thì thả ra, chọn lại quả thấp nhất.</summary>
        const float PressSeconds = 1.5f;
        /// <summary>Bóng ra ngoài vùng này (lỗi vật lý) được đưa trở lại.</summary>
        const float OutsideX = 6f;
        /// <summary>Tâm bóng không đặt sát thành hơn chừng này.</summary>
        const float SpotHalfWidth = 5.1f;
        const float SpotRise = 0.25f;
        static readonly float[] SpotShifts = { 0f, -0.4f, 0.4f, -0.8f, 0.8f };

        /// <summary>Tâm miệng phễu: x giữa miệng, y là mặt cửa đỡ bóng.</summary>
        Vector2 _mouth;
        float _stuck;
        float _lowestY = float.MaxValue;
        float _nextNudge = NudgeEvery;
        BallView _pressed;
        float _pressTime;

        /// <summary>Tốc độ đi lên lớn nhất của bóng: chặn mọi cú bật khi bóng chèn nhau.</summary>
        public float MaxRise { get; set; } = 0.3f;

        /// <summary>
        /// Đặt cửa miệng phễu sao cho quả đang chờ tựa nhẹ lên quả nằm ở chỗ băng ngay dưới.
        /// </summary>
        public void PlaceGate(Transform gate, Vector3 beltBall, float beltBallRadius, float press)
        {
            _mouth = new Vector2(beltBall.x, beltBall.y + beltBallRadius - press);
            gate.position = new Vector3(_mouth.x, _mouth.y, 0f);
        }

        public Vector2 Mouth => _mouth;

        /// <summary>Số lần phải ép quả thấp nhất xuống để gỡ kẹt.</summary>
        public int ForcedCount { get; private set; }

        /// <summary>Cho vật lý chạy một khoảng thời gian.</summary>
        public void Simulate(float delta, List<BallView> balls)
        {
            if (delta <= 0f) return;
            var steps = Mathf.CeilToInt(delta / MaxPhysicsStep);
            for (var step = 0; step < steps; step++)
            {
                Physics2D.Simulate(delta / steps);
                for (var i = 0; i < balls.Count; i++)
                {
                    if (!balls[i].IsFalling) continue;
                    var velocity = balls[i].Velocity;
                    if (velocity.y <= MaxRise) continue;
                    velocity.y = MaxRise;
                    balls[i].Velocity = velocity;
                }
            }
        }

        /// <summary>
        /// Chỗ trống để đặt một quả mới: đúng chỗ muốn đặt nếu không đè lên quả nào, nếu không thì
        /// ngay phía trên.
        /// </summary>
        public static Vector2 FreeSpot(List<BallView> balls, Vector2 wanted, float radius)
        {
            for (var level = 0; level < 80; level++)
            for (var i = 0; i < SpotShifts.Length; i++)
            {
                var spot = new Vector2(
                    Mathf.Clamp(wanted.x + SpotShifts[i], -SpotHalfWidth, SpotHalfWidth),
                    wanted.y + level * SpotRise);
                if (IsFree(balls, spot, radius)) return spot;
            }
            return wanted;
        }

        public bool IsAtMouth(BallView ball)
        {
            if (!ball.IsFalling) return false;
            Vector2 position = ball.transform.position;
            return position.y <= _mouth.y + ball.Radius + ReadyHeight &&
                   Mathf.Abs(position.x - _mouth.x) <= ball.Radius + ReadySide;
        }

        /// <summary>Quả vừa rời miệng: đánh thức đống bóng và cho quả thấp nhất ngay trên miệng tụt xuống.</summary>
        public void BallLeft(List<BallView> balls, float dropSpeed)
        {
            BallView next = null;
            var lowest = _mouth.y + NeckHeight;
            for (var i = 0; i < balls.Count; i++)
            {
                var ball = balls[i];
                ball.Wake();
                if (!ball.IsFalling) continue;
                Vector2 position = ball.transform.position;
                if (position.y >= lowest || Mathf.Abs(position.x - _mouth.x) > NeckHalfWidth) continue;
                next = ball;
                lowest = position.y;
            }
            if (next == null) return;

            // Chỉ đẩy một quả: đẩy cả cụm dễ làm chúng chèn nhau ở miệng.
            var velocity = next.Velocity;
            velocity.y = Mathf.Min(velocity.y, -dropSpeed);
            next.Velocity = velocity;
        }

        /// <summary>Quả đang nằm chờ ở miệng bị quả trên băng lướt qua bên dưới đẩy nảy nhẹ.</summary>
        public void Rub(List<BallView> balls, Vector2 impulse)
        {
            for (var i = 0; i < balls.Count; i++)
            {
                var ball = balls[i];
                if (!IsAtMouth(ball) || ball.Velocity.sqrMagnitude > 1f) continue;
                ball.Wake();
                ball.Velocity += new Vector2(impulse.x * Random.Range(0.6f, 1f), impulse.y * Random.Range(0.6f, 1f));
                return;
            }
        }

        public void Reset()
        {
            Release();
            ResetStuck();
        }

        /// <param name="balls">Mọi quả đang rơi, lăn hoặc nằm trong phễu.</param>
        public void Tick(float delta, List<BallView> balls)
        {
            if (delta <= 0f) return;
            Rescue(balls);

            BallView lowest = null;
            var lowestY = float.MaxValue;
            for (var i = 0; i < balls.Count; i++)
            {
                if (!balls[i].IsFalling) continue;
                // Miệng đã có bóng: không kẹt.
                if (IsAtMouth(balls[i]))
                {
                    Release();
                    ResetStuck();
                    return;
                }
                var y = balls[i].transform.position.y;
                if (y >= lowestY) continue;
                lowest = balls[i];
                lowestY = y;
            }

            if (_pressed != null)
            {
                Press(delta, balls);
                return;
            }

            if (lowest == null)
            {
                ResetStuck();
                return;
            }

            // Quả thấp nhất còn đang đi xuống: chờ.
            if (lowestY < _lowestY - Progress)
            {
                _lowestY = lowestY;
                _stuck = 0f;
                _nextNudge = NudgeEvery;
                return;
            }

            _stuck += delta;
            if (_stuck >= PressAfter)
            {
                ForcedCount++;
                _pressed = lowest;
                _pressTime = 0f;
                Press(delta, balls);
            }
            else if (_stuck >= _nextNudge)
            {
                _nextNudge += NudgeEvery;
                Nudge(lowest, balls);
            }
        }

        static bool IsFree(List<BallView> balls, Vector2 spot, float radius)
        {
            for (var i = 0; i < balls.Count; i++)
            {
                var ball = balls[i];
                if (!ball.IsFalling) continue;
                // Quả vừa tuôn ra còn đang phóng to: tính theo cỡ đầy đủ.
                var reach = radius + Mathf.Max(ball.Radius, radius);
                if (((Vector2)ball.transform.position - spot).sqrMagnitude < reach * reach) return false;
            }
            return true;
        }

        void ResetStuck()
        {
            _stuck = 0f;
            _lowestY = float.MaxValue;
            _nextNudge = NudgeEvery;
        }

        /// <summary>Gạt nhẹ các quả đang chèn sang hai bên và cho quả thấp nhất nhích xuống.</summary>
        void Nudge(BallView lowest, List<BallView> balls)
        {
            Vector2 position = lowest.transform.position;
            for (var i = 0; i < balls.Count; i++)
            {
                var other = balls[i];
                if (other == lowest || !other.IsFalling) continue;
                var away = (Vector2)other.transform.position - position;
                var touching = (lowest.Radius + other.Radius) * 1.1f;
                if (away.sqrMagnitude > touching * touching) continue;
                other.Wake();
                // Lực mỗi lần mỗi khác để cụm bóng không rơi lại đúng thế cũ. Không bao giờ hất lên.
                var velocity = other.Velocity;
                velocity.x = Mathf.Sign(away.x) * (NudgeSpeed * Random.Range(0.2f, 0.7f));
                velocity.y = Mathf.Min(velocity.y, 0f);
                other.Velocity = velocity;
            }
            lowest.Wake();
            lowest.Velocity = Downward(lowest, NudgeSpeed);
        }

        /// <summary>
        /// Cách cuối: quả thấp nhất nặng dần lên và len xuống miệng. Nó vẫn va chạm như mọi quả khác
        /// nên không xuyên qua quả nào; quả chèn dạt ra từ từ.
        /// </summary>
        void Press(float delta, List<BallView> balls)
        {
            _pressTime += delta;
            // Băng chuyền đã lấy mất quả này, hoặc ép lâu mà chưa xong.
            if (!balls.Contains(_pressed) || !_pressed.IsFalling || _pressTime > PressSeconds)
            {
                Release();
                ResetStuck();
                return;
            }
            _pressed.Mass = Mathf.Min(PressMaxMass, PressStartMass + PressMassPerSecond * _pressTime);
            _pressed.Wake();
            _pressed.Velocity = Downward(_pressed, PressSpeed);
        }

        void Release()
        {
            if (_pressed != null) _pressed.Mass = 1f;
            _pressed = null;
        }

        /// <summary>Hướng về phía trên miệng rồi xuống miệng, không bao giờ đi lên.</summary>
        Vector2 Downward(BallView ball, float speed)
        {
            Vector2 position = ball.transform.position;
            var bottom = _mouth.y + ball.Radius;
            // Còn lệch và ở cao thì nhắm vào đầu cổ phễu để không ép vào thành.
            var aside = Mathf.Abs(position.x - _mouth.x) > ReadySide && position.y > bottom + 1f;
            var target = new Vector2(_mouth.x, aside ? bottom + 0.8f : bottom);
            var velocity = (target - position).normalized * speed;
            velocity.y = Mathf.Min(velocity.y, 0f);
            return velocity;
        }

        void Rescue(List<BallView> balls)
        {
            for (var i = 0; i < balls.Count; i++)
            {
                var ball = balls[i];
                if (!ball.IsFalling) continue;
                var position = ball.transform.position;
                if (Mathf.Abs(position.x - _mouth.x) <= OutsideX && position.y >= _mouth.y - 0.2f) continue;
                var spot = FreeSpot(balls, new Vector2(_mouth.x, _mouth.y + 2f), ball.Radius);
                ball.Drop(new Vector3(spot.x, spot.y, position.z), Vector2.zero);
            }
        }
    }
}
