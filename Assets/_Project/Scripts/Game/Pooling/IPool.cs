namespace BlockBurst.Game.Pooling
{
    /// <summary>Đối tượng cần đặt lại trạng thái khi ra hoặc về pool.</summary>
    public interface IPoolable
    {
        void OnTakenFromPool();
        void OnReturnedToPool();
    }

    public interface IPool
    {
        string Name { get; }
        int ActiveCount { get; }
        int CreatedCount { get; }

        /// <summary>Số đối tượng phải tạo thêm sau khi đã tạo sẵn. Bình thường bằng 0.</summary>
        int ExpandedCount { get; }

        void ReleaseAll();
        void Clear();
    }

    /// <summary>Thống kê chung cho bảng FPS ở chế độ test.</summary>
    public static class PoolStats
    {
        public static int TotalExpansions { get; internal set; }

        public static void Reset() => TotalExpansions = 0;
    }
}
