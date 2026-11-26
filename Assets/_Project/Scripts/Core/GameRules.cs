namespace BlockBurst.Core
{
    /// <summary>Điều kiện thắng thua.</summary>
    public static class GameRules
    {
        /// <summary>Hết block, mọi hộp đã đầy và chuỗi đã dừng.</summary>
        public static bool IsRoundCleared(bool chainActive, BoardState board, BoxColumns boxes) =>
            !chainActive && board.AliveCount == 0 && boxes.AllCompleted;

        /// <summary>Có quả bóng nào trên băng mà một hộp đầu cột nhận được không.</summary>
        public static bool HasCollectableBall(Conveyor belt, BoxColumns boxes)
        {
            for (var slot = 0; slot < belt.Capacity; slot++)
            {
                var ball = belt[slot];
                if (!ball.Exists) continue;
                for (var column = 0; column < boxes.ColumnCount; column++)
                    if (boxes.Accepts(column, ball.Color)) return true;
            }
            return false;
        }

        /// <summary>Thua kẹt: còn block nhưng chỉ còn block đóng băng và vỏ Mystery.</summary>
        public static bool IsStuck(bool chainActive, BoardState board) =>
            !chainActive && board.AliveCount > 0 && !board.HasTappableBlock;

        /// <summary>Thua: băng đầy và không hộp đầu cột nào thu được quả nào.</summary>
        public static bool IsBeltDeadlocked(Conveyor belt, BoxColumns boxes) =>
            belt.IsFull && !HasCollectableBall(belt, boxes);
    }
}
