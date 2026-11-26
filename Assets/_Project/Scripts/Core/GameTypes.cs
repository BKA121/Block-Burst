namespace BlockBurst.Core
{
    public enum BallColor
    {
        Yellow,
        Blue,
        Pink,
        Green,
        /// <summary>Bóng rác màu xám: không hộp nào nhận.</summary>
        Junk,
        // Màu thêm cho các màn khó; xếp sau Junk để giữ nguyên chỉ số của các màu cũ.
        Purple,
        Orange
    }

    public enum BlockKind
    {
        Normal,
        /// <summary>Giải phóng số bóng gấp 2 hoặc 3.</summary>
        Multiplier,
        /// <summary>Còn băng thì không tap được và không di chuyển.</summary>
        Frozen,
        /// <summary>Khối vỏ che các block bên trong, không sinh bóng.</summary>
        Mystery,
        /// <summary>Tách thành hai mảnh chạy cùng lúc.</summary>
        Split,
        /// <summary>Một phần bóng là bóng rác.</summary>
        Junk
    }

    public enum Direction
    {
        Up,
        Down,
        Left,
        Right
    }

    /// <summary>Một quả bóng. Id bắt đầu từ 1, Id = 0 nghĩa là không có bóng.</summary>
    public readonly struct Ball
    {
        public readonly int Id;
        public readonly BallColor Color;

        public Ball(int id, BallColor color)
        {
            Id = id;
            Color = color;
        }

        public bool Exists => Id != 0;
    }

    /// <summary>Thông số không đổi của một block. Gốc tọa độ ở góc trên trái, y tăng xuống dưới.</summary>
    public readonly struct BlockSpec
    {
        public readonly string Id;
        public readonly BallColor Color;
        public readonly Direction Direction;
        public readonly int X;
        public readonly int Y;
        public readonly int Width;
        public readonly int Height;
        public readonly BlockKind Kind;
        /// <summary>Hệ số bóng, 1 với block không phải Multiplier.</summary>
        public readonly int Factor;
        /// <summary>Số bóng rác nằm trong tổng số bóng.</summary>
        public readonly int Junk;
        /// <summary>Vỏ Mystery chứa block này, hoặc block Split sinh ra mảnh này; -1 nếu không có.</summary>
        public readonly int Parent;
        /// <summary>Block Split: chỉ số mảnh đầu, mảnh thứ hai ngay sau; -1 nếu không phải Split.</summary>
        public readonly int FirstPiece;

        public BlockSpec(string id, BallColor color, Direction direction, int x, int y, int width, int height,
            BlockKind kind = BlockKind.Normal, int factor = 1, int junk = 0, int parent = -1, int firstPiece = -1)
        {
            Kind = kind;
            Factor = factor;
            Junk = junk;
            Parent = parent;
            FirstPiece = firstPiece;
            Id = id;
            Color = color;
            Direction = direction;
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public int Cells => Width * Height;

        /// <summary>Số bóng block này giải phóng khi vỡ. Vỏ và block Split tự nó không có bóng.</summary>
        public int BallCount(int ballsPerCell) =>
            Kind == BlockKind.Mystery || Kind == BlockKind.Split ? 0 : Cells * ballsPerCell * Factor;
    }
}
