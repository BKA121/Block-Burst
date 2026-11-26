namespace BlockBurst.Game.Diagnostics
{
    /// <summary>Cộng dồn thời gian frame để nghiệm thu hiệu năng trên máy thật.</summary>
    public sealed class FrameStats
    {
        public const float SlowFrameSeconds = 0.020f;
        public const float RequiredAverageFps = 59f;
        public const float AllowedSlowPercent = 1f;

        double _totalSeconds;
        float _worstSeconds;
        int _slowFrames;

        public int Frames { get; private set; }
        public float TotalSeconds => (float)_totalSeconds;
        public float AverageFps => _totalSeconds > 0 ? (float)(Frames / _totalSeconds) : 0f;
        public float SlowPercent => Frames > 0 ? 100f * _slowFrames / Frames : 0f;
        public float WorstMs => _worstSeconds * 1000f;

        public bool MeetsTarget =>
            Frames > 0 && AverageFps >= RequiredAverageFps && SlowPercent <= AllowedSlowPercent;

        public void Add(float deltaSeconds)
        {
            if (deltaSeconds <= 0f) return;
            Frames++;
            _totalSeconds += deltaSeconds;
            if (deltaSeconds > SlowFrameSeconds) _slowFrames++;
            if (deltaSeconds > _worstSeconds) _worstSeconds = deltaSeconds;
        }

        public void Reset()
        {
            Frames = 0;
            _slowFrames = 0;
            _totalSeconds = 0;
            _worstSeconds = 0f;
        }
    }
}
