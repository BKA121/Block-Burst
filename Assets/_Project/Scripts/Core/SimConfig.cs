namespace BlockBurst.Core
{
    /// <summary>Hằng số luật và thời lượng của một ván. Mọi thời gian tính bằng ms.</summary>
    public sealed class SimConfig
    {
        public int BeltSlots = 24;
        public int EntrySlot = 0;

        /// <summary>Chỗ thu bóng trên băng của 4 cột hộp, từ trái sang phải.</summary>
        public int[] PickSlots = { 17, 14, 10, 7 };

        public int BoxCapacity = 3;
        public int BallsPerCell = 3;
        public int IceLayers = 2;
        public int MaxBlocksPerRound = 64;

        public int BeltStepMs = 100;
        public int SlideMsPerCell = 60;
        public int ArrowMs = 300;
        public int ChargeMs = 140;
        public int EdgePauseMs = 120;
        public int RoundTransitionMs = 800;

        /// <summary>Khoảng cách giữa hai quả bóng tuôn ra từ một block.</summary>
        public int BallReleaseGapMs = 70;

        /// <summary>Thời gian bóng rơi từ hàng dưới cùng tới phễu; mỗi hàng cao hơn cộng thêm.</summary>
        public int FallBaseMs = 400;
        public int FallPerRowMs = 80;

        /// <summary>Thời gian bóng lăn tới cổ phễu, tính trên mỗi ô cách giữa board.</summary>
        public int FallRollPerCellMs = 120;

        public int ColumnCount => PickSlots.Length;
    }
}
