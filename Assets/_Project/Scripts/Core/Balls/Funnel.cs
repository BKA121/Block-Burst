using System.Collections.Generic;

namespace BlockBurst.Core
{
    /// <summary>
    /// Phễu: mọi bóng đã rời block mà chưa lên băng, kể cả quả đang rơi.
    /// Mỗi quả có mốc tới phễu; quả tới trước lên băng trước.
    /// </summary>
    public sealed class Funnel
    {
        struct Entry
        {
            public Ball Ball;
            public int ArrivalMs;
        }

        /// <summary>Xếp theo mốc tới giảm dần: quả được lấy tiếp theo nằm ở cuối.</summary>
        readonly List<Entry> _balls;
        int _lastId;

        public Funnel(int capacity = 0)
        {
            _balls = new List<Entry>(capacity);
        }

        /// <summary>Số bóng trong phễu, gồm cả bóng đang rơi.</summary>
        public int Count => _balls.Count;

        /// <summary>
        /// Thêm một loạt bóng cùng màu, trả về id của quả đầu tiên.
        /// Quả thứ i tới phễu tại <paramref name="firstArrivalMs"/> + i × <paramref name="gapMs"/>.
        /// </summary>
        public int Add(BallColor color, int count, int firstArrivalMs = 0, int gapMs = 0)
        {
            var first = _lastId + 1;
            for (var i = 0; i < count; i++)
            {
                var entry = new Entry { Ball = new Ball(++_lastId, color), ArrivalMs = firstArrivalMs + i * gapMs };
                // Cùng mốc thì quả vào trước được lấy trước.
                var index = _balls.Count;
                while (index > 0 && _balls[index - 1].ArrivalMs <= entry.ArrivalMs) index--;
                _balls.Insert(index, entry);
            }
            return first;
        }

        /// <summary>Lấy đúng quả này (miệng phễu thật đang giữ nó).</summary>
        public bool TryTakeById(int id, out Ball ball)
        {
            for (var i = _balls.Count - 1; i >= 0; i--)
            {
                if (_balls[i].Ball.Id != id) continue;
                ball = _balls[i].Ball;
                _balls.RemoveAt(i);
                return true;
            }
            ball = default;
            return false;
        }

        /// <summary>Lấy quả tới sớm nhất, nếu tại <paramref name="timeMs"/> nó đã tới phễu.</summary>
        public bool TryTake(int timeMs, out Ball ball)
        {
            var last = _balls.Count - 1;
            if (last < 0 || _balls[last].ArrivalMs > timeMs)
            {
                ball = default;
                return false;
            }
            ball = _balls[last].Ball;
            _balls.RemoveAt(last);
            return true;
        }
    }
}
