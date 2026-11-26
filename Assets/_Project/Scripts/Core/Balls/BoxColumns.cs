namespace BlockBurst.Core
{
    /// <summary>Các cột hộp. Chỉ hộp đầu mỗi cột nhận bóng.</summary>
    public sealed class BoxColumns
    {
        readonly BallColor[][] _columns;
        readonly int[] _front;
        readonly int[] _fill;

        public int Capacity { get; }
        public int ColumnCount => _columns.Length;

        public BoxColumns(BallColor[][] columns, int capacity)
        {
            _columns = columns;
            _front = new int[columns.Length];
            _fill = new int[columns.Length];
            Capacity = capacity;
        }

        /// <summary>Số hộp còn lại trong cột, kể cả hộp đang hoạt động.</summary>
        public int Remaining(int column) => _columns[column].Length - _front[column];

        /// <summary>Màu hộp thứ <paramref name="depth"/> tính từ hộp đầu (0).</summary>
        public BallColor ColorAt(int column, int depth) => _columns[column][_front[column] + depth];

        /// <summary>Số bóng đang có trong hộp đầu cột.</summary>
        public int Fill(int column) => _fill[column];

        public bool Accepts(int column, BallColor color) => Remaining(column) > 0 && ColorAt(column, 0) == color;

        public bool AllCompleted
        {
            get
            {
                for (var i = 0; i < _columns.Length; i++)
                    if (Remaining(i) > 0) return false;
                return true;
            }
        }

        /// <summary>Bỏ một bóng vào hộp đầu cột. Trả về true nếu hộp vừa đầy và rời đi.</summary>
        internal bool Collect(int column)
        {
            if (++_fill[column] < Capacity) return false;
            _fill[column] = 0;
            _front[column]++;
            return true;
        }
    }
}
