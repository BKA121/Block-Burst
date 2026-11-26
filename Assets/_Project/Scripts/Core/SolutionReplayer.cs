namespace BlockBurst.Core
{
    public readonly struct ReplayResult
    {
        public readonly bool Success;
        public readonly string Message;

        public ReplayResult(bool success, string message)
        {
            Success = success;
            Message = message;
        }

        public override string ToString() => Message;
    }

    /// <summary>
    /// Phát lại thứ tự tap ghi sẵn trong level để chắc level thắng được.
    /// Mỗi lần tap chờ tới khi bóng ổn định. Đây không phải solver: không tự tìm lời giải.
    /// </summary>
    public static class SolutionReplayer
    {
        const int StepMs = 10;
        const int TimeLimitMs = 10 * 60 * 1000;

        public static ReplayResult Replay(LevelData level, SimConfig config = null)
        {
            var simulation = new GameSimulation(level, config);
            var round = 0;
            var tap = 0;

            while (simulation.TimeMs < TimeLimitMs)
            {
                if (simulation.State == SimState.Won) return new ReplayResult(true, "Thắng.");
                if (simulation.State == SimState.Lost)
                    return Fail(round, "thua sau " + tap + " lần tap: " + simulation.LoseReason + ".");

                if (simulation.RoundIndex != round)
                {
                    round = simulation.RoundIndex;
                    tap = 0;
                }

                if (simulation.IsSettled)
                {
                    var solution = level.rounds[round].solution;
                    if (solution == null || tap >= solution.Length)
                        return Fail(round, "hết lời giải nhưng còn " + simulation.Board.AliveCount + " block.");
                    if (!simulation.TryTap(solution[tap]))
                        return Fail(round, "không tap được block '" + solution[tap] + "'.");
                    tap++;
                }

                simulation.Advance(StepMs);
                simulation.ClearEvents();
            }

            return Fail(round, "quá thời gian.");
        }

        static ReplayResult Fail(int round, string reason) =>
            new ReplayResult(false, "Lượt " + (round + 1) + ": " + reason);
    }
}
