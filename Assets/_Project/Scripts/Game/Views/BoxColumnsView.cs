using System;
using System.Collections.Generic;
using BlockBurst.Core;
using BlockBurst.Game.Pooling;
using UnityEngine;

namespace BlockBurst.Game.Views
{
    /// <summary>
    /// Các cột hộp. Giữ bản sao thứ tự màu để diễn theo event, không phụ thuộc lúc đọc.
    /// Hộp đầy phải biến mất hẳn rồi hộp sau mới tiến lên; Core có thể đã giao bóng cho hộp sau
    /// trước đó, bóng ấy chờ phía trên hàng đầu tới khi hộp tới nơi.
    /// </summary>
    public sealed class BoxColumnsView
    {
        const int VisibleDepth = 5;
        const float AdvanceEase = 12f;
        /// <summary>Hộp phình lên thì nhô về phía camera chừng này, để không lún vào nền.</summary>
        const float PopLift = 0.5f;
        /// <summary>Hộp cách vị trí hàng đầu không quá chừng này thì nhận bóng vào lỗ.</summary>
        const float ArriveDistance = 0.15f;

        sealed class Column
        {
            public readonly List<BallColor> Colors = new List<BallColor>(64);
            public readonly List<BoxView> Boxes = new List<BoxView>(VisibleDepth);
            /// <summary>Số hộp đã rời đi.</summary>
            public int Done;
            /// <summary>Số hộp ở đầu danh sách đã đầy theo Core nhưng chưa rời đi trên hình.</summary>
            public int Full;
            /// <summary>Hộp đầu đã rời được bao lâu; 0 là chưa bắt đầu.</summary>
            public float Leaving;
        }

        readonly ThemeConfig _theme;
        readonly StageLayout _layout;
        readonly ObjectPool<BoxView> _pool;
        readonly ObjectPool<BallView> _ballPool;
        readonly List<Column> _columns = new List<Column>(4);

        public BoxColumnsView(ThemeConfig theme, StageLayout layout, ObjectPool<BoxView> pool,
            ObjectPool<BallView> ballPool)
        {
            _theme = theme;
            _layout = layout;
            _pool = pool;
            _ballPool = ballPool;
        }

        /// <summary>Có quả bóng vừa nằm vào hộp.</summary>
        public event Action BallLanded;

        /// <summary>Một hộp đầy vừa biến mất, tại vị trí này.</summary>
        public event Action<Vector3> BoxLeft;

        public bool IsIdle
        {
            get
            {
                foreach (var column in _columns)
                {
                    if (column.Full > 0) return false;
                    if (column.Boxes.Count > 0 && !column.Boxes[0].IsSettled) return false;
                }
                return true;
            }
        }

        public void Build(BoxColumns boxes)
        {
            _columns.Clear();
            for (var i = 0; i < boxes.ColumnCount; i++)
            {
                var column = new Column();
                for (var k = 0; k < boxes.Remaining(i); k++) column.Colors.Add(boxes.ColorAt(i, k));
                _columns.Add(column);
                Refill(i, boxes.ColumnCount);
            }
        }

        public void Receive(int column, BallView ball, int fill)
        {
            var data = _columns[column];
            // Hộp đang hoạt động theo Core: sau các hộp đã đầy còn đang chờ rời đi.
            if (data.Full >= data.Boxes.Count) return;
            data.Boxes[data.Full].Receive(ball, fill - 1);
        }

        public void Complete(int column)
        {
            var data = _columns[column];
            if (data.Full >= data.Boxes.Count) return;
            data.Full++;
            Refill(column, _columns.Count);
        }

        public void Tick(float delta)
        {
            var ease = 1f - Mathf.Exp(-delta * AdvanceEase);
            for (var c = 0; c < _columns.Count; c++)
            {
                var column = _columns[c];
                var front = _layout.BoxPosition(c, _columns.Count, 0);
                TickLeaving(c, column, front, delta);

                var boxes = column.Boxes;
                // Hộp đang rời đi do TickLeaving điều khiển; các hộp sau đứng chờ ở chỗ cũ.
                for (var k = column.Leaving > 0f ? 1 : 0; k < boxes.Count; k++)
                {
                    var box = boxes[k];
                    var target = _layout.BoxPosition(c, _columns.Count, k);
                    box.transform.localPosition = Vector3.Lerp(box.transform.localPosition, target, ease);
                    var arrived = k == 0 && (box.transform.localPosition - front).sqrMagnitude <
                        ArriveDistance * ArriveDistance;
                    box.TickBalls(delta, _layout.BoxFlySeconds, BallLanded, front, arrived);
                    box.TickLid(delta);
                }
            }
        }

        /// <summary>Quên mọi hộp đang giữ; pool được thu hồi ở nơi quản lý pool.</summary>
        public void Clear() => _columns.Clear();

        void TickLeaving(int index, Column column, Vector3 front, float delta)
        {
            // Hộp đầu đầy và bóng cuối đã nằm vào lỗ thì bắt đầu rời đi.
            if (column.Full == 0 || (column.Leaving <= 0f && !column.Boxes[0].IsSettled)) return;

            var box = column.Boxes[0];
            column.Leaving += delta;
            var grow = _layout.BoxGrowSeconds;
            var shrink = _layout.BoxShrinkSeconds;
            if (column.Leaving < grow + shrink)
            {
                float scale, lift;
                if (column.Leaving < grow)
                {
                    // Phình nhanh rồi chậm lại ở đỉnh.
                    var t = column.Leaving / grow;
                    lift = t * (2f - t);
                    scale = Mathf.Lerp(1f, _layout.BoxPopScale, lift);
                }
                else
                {
                    // Co mỗi lúc một nhanh nên biến mất gọn.
                    var t = (column.Leaving - grow) / shrink;
                    lift = 1f;
                    scale = Mathf.Lerp(_layout.BoxPopScale, 0f, t * t);
                }

                box.transform.localPosition = front + Vector3.back * (PopLift * lift);
                box.transform.localScale = Vector3.one * scale;
                box.TickBalls(0f, _layout.BoxFlySeconds, null, front, true);
                return;
            }

            // Đã biến mất: phát hiệu ứng, giờ hộp sau mới tiến lên và mở nắp.
            BoxLeft?.Invoke(box.transform.position);
            box.ReleaseBalls(_ballPool);
            _pool.Release(box);
            column.Boxes.RemoveAt(0);
            column.Done++;
            column.Full--;
            column.Leaving = 0f;
            Refill(index, _columns.Count);
            if (column.Boxes.Count > 0) column.Boxes[0].OpenLid();
        }

        void Refill(int column, int columnCount)
        {
            var data = _columns.Count > column ? _columns[column] : null;
            if (data == null) return;
            // Luôn có sẵn hộp đang hoạt động theo Core, kể cả khi hình ảnh đang chậm vài hộp.
            var wanted = Mathf.Max(VisibleDepth, data.Full + 1);
            while (data.Boxes.Count < wanted && data.Done + data.Boxes.Count < data.Colors.Count)
            {
                var box = _pool.Get();
                box.SetColor(_theme.Colors((int)data.Colors[data.Done + data.Boxes.Count]));
                box.transform.localPosition = _layout.BoxPosition(column, columnCount, data.Boxes.Count);
                box.SetLid(data.Boxes.Count > 0);
                data.Boxes.Add(box);
            }
        }
    }
}
