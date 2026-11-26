using System;

namespace BlockBurst.Core
{
    public enum BlockState
    {
        /// <summary>Đứng yên, tap được hoặc bị đâm được.</summary>
        Idle,
        /// <summary>Chưa có trên board: còn trong vỏ Mystery hoặc là mảnh chưa tách.</summary>
        Hidden,
        /// <summary>Vừa bị đâm, đang nạp năng lượng, vẫn là vật cản.</summary>
        Activated,
        /// <summary>Đang trượt, không còn chiếm ô.</summary>
        Sliding,
        /// <summary>Đã đâm vào block khác, chờ vỡ.</summary>
        Stopped,
        /// <summary>Đã vỡ.</summary>
        Gone
    }

    /// <summary>Vị trí, trạng thái và ô bị chiếm của các block trong một lượt.</summary>
    public sealed class BoardState
    {
        public const int Empty = -1;

        readonly BlockSpec[] _specs;
        readonly int[] _x;
        readonly int[] _y;
        readonly BlockState[] _states;
        readonly int[] _cells;
        readonly int[] _ice;

        public int Columns { get; }
        public int Rows { get; }
        public int BlockCount => _specs.Length;
        public int AliveCount { get; private set; }

        public BoardState(int columns, int rows, BlockSpec[] specs, int iceLayers = 2)
        {
            Columns = columns;
            Rows = rows;
            _specs = specs;
            _x = new int[specs.Length];
            _y = new int[specs.Length];
            _states = new BlockState[specs.Length];
            _cells = new int[columns * rows];
            for (var i = 0; i < _cells.Length; i++) _cells[i] = Empty;

            _ice = new int[specs.Length];
            for (var i = 0; i < specs.Length; i++)
            {
                _x[i] = specs[i].X;
                _y[i] = specs[i].Y;
                if (specs[i].Kind == BlockKind.Frozen) _ice[i] = iceLayers;
                // Mảnh Split chỉ được tính khi block cũ đã tách; block trong vỏ tính ngay từ đầu.
                if (!IsPiece(i)) AliveCount++;
                if (specs[i].Parent >= 0) _states[i] = BlockState.Hidden;
                else Fill(i, i);
            }
        }

        public BlockSpec Spec(int block) => _specs[block];
        public int X(int block) => _x[block];
        public int Y(int block) => _y[block];
        public BlockState StateOf(int block) => _states[block];

        /// <summary>Số lớp băng còn lại.</summary>
        public int IceOn(int block) => _ice[block];

        public bool IsTappable(int block) =>
            _states[block] == BlockState.Idle && _ice[block] == 0 && _specs[block].Kind != BlockKind.Mystery;

        public bool HasTappableBlock
        {
            get
            {
                for (var i = 0; i < _specs.Length; i++)
                    if (IsTappable(i)) return true;
                return false;
            }
        }

        public bool Contains(int x, int y) => x >= 0 && y >= 0 && x < Columns && y < Rows;

        /// <summary>Block đang chiếm ô, hoặc <see cref="Empty"/>.</summary>
        public int BlockAt(int x, int y) => Contains(x, y) ? _cells[y * Columns + x] : Empty;

        public int IndexOf(string id)
        {
            for (var i = 0; i < _specs.Length; i++)
                if (string.Equals(_specs[i].Id, id, StringComparison.Ordinal)) return i;
            return Empty;
        }

        internal void SetState(int block, BlockState state) => _states[block] = state;

        /// <summary>Phá một lớp băng, trả về số lớp còn lại.</summary>
        internal int Crack(int block) => --_ice[block];

        /// <summary>Đưa block đang ẩn lên board.</summary>
        internal void Reveal(int block)
        {
            Fill(block, block);
            _states[block] = BlockState.Idle;
            if (IsPiece(block)) AliveCount++;
        }

        /// <summary>Nhấc block khỏi lưới khi bắt đầu trượt.</summary>
        internal void Lift(int block)
        {
            Fill(block, Empty);
            _states[block] = BlockState.Sliding;
        }

        internal void MoveTo(int block, int x, int y)
        {
            _x[block] = x;
            _y[block] = y;
        }

        /// <summary>Đặt block đang trượt trở lại lưới tại vị trí hiện tại.</summary>
        internal void Stop(int block)
        {
            Fill(block, block);
            _states[block] = BlockState.Stopped;
        }

        internal void Remove(int block)
        {
            // Block đang trượt không chiếm ô nào nên không được xóa ô của block khác.
            if (_states[block] != BlockState.Sliding) Fill(block, Empty);
            _states[block] = BlockState.Gone;
            AliveCount--;
        }

        bool IsPiece(int block)
        {
            var parent = _specs[block].Parent;
            return parent >= 0 && _specs[parent].Kind == BlockKind.Split;
        }

        void Fill(int block, int value)
        {
            for (var y = _y[block]; y < _y[block] + _specs[block].Height; y++)
            for (var x = _x[block]; x < _x[block] + _specs[block].Width; x++)
                _cells[y * Columns + x] = value;
        }
    }
}
