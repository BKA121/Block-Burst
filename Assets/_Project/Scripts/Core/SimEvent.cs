namespace BlockBurst.Core
{
    public enum SimEventType
    {
        RoundStarted,
        ChainStarted,
        BlockStep,
        ArrowFired,
        BlockActivated,
        BlockBurst,
        /// <summary>Block Split tách thành hai mảnh (Block: block cũ, Target: mảnh đầu).</summary>
        BlockSplit,
        /// <summary>Block đóng băng mất một lớp (Count: số lớp còn lại).</summary>
        IceCracked,
        /// <summary>Vỏ Mystery vỡ.</summary>
        ShellBroken,
        /// <summary>Block trong vỏ lộ ra.</summary>
        BlockRevealed,
        /// <summary>Hai block đang trượt tông nhau (Block, Target).</summary>
        BlocksClashed,
        ChainEnded,
        BeltStepped,
        BallEntered,
        BallCollected,
        BoxCompleted,
        RoundCleared,
        GameWon,
        GameLost
    }

    public enum LoseReason
    {
        None,
        BeltFull,
        /// <summary>Còn block nhưng không còn block nào tap được.</summary>
        Stuck
    }

    /// <summary>Cú đâm tác động thế nào lên block bị đâm (ArrowFired).</summary>
    public enum HitKind
    {
        /// <summary>Block bị đâm được kích hoạt.</summary>
        Activate,
        /// <summary>Phá một lớp băng.</summary>
        Ice,
        /// <summary>Phá vỏ Mystery.</summary>
        Shell,
        /// <summary>Block bị đâm đã được nhánh khác kích hoạt: chỉ block đâm vỡ.</summary>
        Blocked
    }

    /// <summary>
    /// Điều Core báo ra ngoài. Mỗi loại event chỉ dùng một số trường,
    /// trường không dùng mang giá trị -1 hoặc 0.
    /// </summary>
    public struct SimEvent
    {
        public SimEventType Type;
        public int TimeMs;
        public int Round;

        /// <summary>Block gây ra event.</summary>
        public int Block;
        /// <summary>Block bị đâm (ArrowFired).</summary>
        public int Target;
        /// <summary>BlockStep: ô sẽ tới. BlockBurst: ô đang đứng.</summary>
        public int X;
        public int Y;
        public int DurationMs;

        public BallColor Color;
        /// <summary>BlockBurst: id quả đầu tiên. Event về bóng: id quả đó.</summary>
        public int BallId;
        public int BallCount;
        /// <summary>BlockBurst: số bóng rác, là những quả cuối của loạt.</summary>
        public int JunkCount;
        public HitKind Hit;
        public int Column;
        public int Slot;
        /// <summary>BlockBurst, BlockSplit, ChainEnded: số combo. BallCollected: số bóng trong hộp.</summary>
        public int Count;
        public LoseReason Reason;

        public SimEvent(SimEventType type, int timeMs) : this()
        {
            Type = type;
            TimeMs = timeMs;
            Block = -1;
            Target = -1;
            Column = -1;
            Slot = -1;
        }

        public override string ToString() =>
            TimeMs + " " + Type + " round=" + Round + " block=" + Block + " target=" + Target
            + " pos=(" + X + "," + Y + ") dur=" + DurationMs + " color=" + Color + " ball=" + BallId
            + "x" + BallCount + " column=" + Column + " slot=" + Slot + " count=" + Count + " reason=" + Reason;
    }
}
