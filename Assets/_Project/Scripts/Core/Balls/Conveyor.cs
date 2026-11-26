using System.Collections.Generic;

namespace BlockBurst.Core
{
    /// <summary>Băng chuyền tuần hoàn. Mỗi nhịp bóng tiến một chỗ.</summary>
    public sealed class Conveyor
    {
        readonly Ball[] _slots;
        readonly int _entrySlot;
        readonly int[] _pickSlots;

        public Conveyor(SimConfig config)
        {
            _slots = new Ball[config.BeltSlots];
            _entrySlot = config.EntrySlot;
            _pickSlots = (int[])config.PickSlots.Clone();
        }

        public int Capacity => _slots.Length;
        public int Count { get; private set; }
        public bool IsFull => Count == Capacity;

        public Ball this[int slot] => _slots[slot];

        /// <summary>Quay một chỗ, nhận bóng từ phễu, rồi cho các cột thu bóng.</summary>
        public void Step(Funnel funnel, BoxColumns boxes, List<SimEvent> events, int timeMs, IFunnelMouth mouth = null)
        {
            events.Add(new SimEvent(SimEventType.BeltStepped, timeMs));
            Rotate();
            TakeFromFunnel(funnel, mouth, events, timeMs);
            for (var column = 0; column < boxes.ColumnCount; column++)
                Collect(column, boxes, events, timeMs);
        }

        void Rotate()
        {
            var last = _slots[_slots.Length - 1];
            for (var i = _slots.Length - 1; i > 0; i--) _slots[i] = _slots[i - 1];
            _slots[0] = last;
        }

        void TakeFromFunnel(Funnel funnel, IFunnelMouth mouth, List<SimEvent> events, int timeMs)
        {
            if (_slots[_entrySlot].Exists) return;
            Ball ball;
            if (mouth == null)
            {
                if (!funnel.TryTake(timeMs, out ball)) return;
            }
            else if (!mouth.TryGetBall(out var id) || !funnel.TryTakeById(id, out ball)) return;
            _slots[_entrySlot] = ball;
            Count++;
            events.Add(new SimEvent(SimEventType.BallEntered, timeMs)
            {
                BallId = ball.Id, Color = ball.Color, Slot = _entrySlot
            });
        }

        void Collect(int column, BoxColumns boxes, List<SimEvent> events, int timeMs)
        {
            var slot = _pickSlots[column];
            var ball = _slots[slot];
            if (!ball.Exists || !boxes.Accepts(column, ball.Color)) return;

            _slots[slot] = default;
            Count--;
            var fill = boxes.Fill(column) + 1;
            var completed = boxes.Collect(column);
            events.Add(new SimEvent(SimEventType.BallCollected, timeMs)
            {
                BallId = ball.Id, Color = ball.Color, Column = column, Slot = slot, Count = fill
            });
            if (completed)
                events.Add(new SimEvent(SimEventType.BoxCompleted, timeMs) { Column = column, Color = ball.Color });
        }
    }
}
