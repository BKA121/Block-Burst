using System;
using System.Collections.Generic;

namespace BlockBurst.Core
{
    public enum SimState
    {
        Playing,
        RoundTransition,
        Won,
        Lost
    }

    /// <summary>
    /// Cửa vào duy nhất của luật chơi cho một lần chơi một level. Chơi lại = tạo đối tượng mới.
    /// Thời gian chỉ trôi khi gọi <see cref="Advance"/>; kết quả không phụ thuộc cách chia nhỏ.
    /// </summary>
    public sealed class GameSimulation
    {
        readonly SimConfig _config;
        readonly List<SimEvent> _events = new List<SimEvent>(256);
        readonly ChainScheduler _chain;
        readonly int _columns;
        readonly int _rows;
        readonly BlockSpec[][] _blocks;
        readonly BallColor[][][] _boxes;
        int _nextBeltMs;
        int _transitionEndMs;

        public GameSimulation(LevelData level, SimConfig config = null)
        {
            _config = config ?? new SimConfig();
            var errors = LevelValidator.Validate(level, _config);
            if (errors.Count > 0)
                throw new ArgumentException("Level không hợp lệ:\n" + string.Join("\n", errors), nameof(level));

            _columns = level.cols;
            _rows = level.rows;
            _blocks = new BlockSpec[level.rounds.Length][];
            _boxes = new BallColor[level.rounds.Length][][];
            for (var i = 0; i < level.rounds.Length; i++)
            {
                _blocks[i] = LevelReader.Blocks(level.rounds[i]);
                _boxes[i] = ReadBoxes(level.rounds[i]);
            }

            _chain = new ChainScheduler(_config, _events);
            _nextBeltMs = _config.BeltStepMs;
            LoadRound(0);
        }

        public int TimeMs { get; private set; }
        public SimState State { get; private set; }
        public LoseReason LoseReason { get; private set; }
        public int RoundIndex { get; private set; }
        public int RoundCount => _blocks.Length;

        public BoardState Board { get; private set; }
        public Funnel Funnel { get; private set; }
        public Conveyor Belt { get; private set; }
        public BoxColumns Boxes { get; private set; }

        /// <summary>Miệng phễu thật. Để trống thì bóng lên băng theo thời gian rơi tính sẵn.</summary>
        public IFunnelMouth Mouth { get; set; }

        /// <summary>Event chưa được đọc. Gọi <see cref="ClearEvents"/> sau khi xử lý.</summary>
        public IReadOnlyList<SimEvent> Events => _events;

        public bool IsChainActive => _chain.IsActive;
        public bool CanTap => State == SimState.Playing && !_chain.IsActive;

        /// <summary>Còn bao lâu tới nhịp băng chuyền kế, dùng để nội suy hình ảnh.</summary>
        public int NextBeltStepInMs => _nextBeltMs - TimeMs;

        /// <summary>Không còn gì tự xảy ra cho tới khi người chơi tap.</summary>
        public bool IsSettled =>
            CanTap && Funnel.Count == 0 && !GameRules.HasCollectableBall(Belt, Boxes);

        public void ClearEvents() => _events.Clear();

        public bool TryTap(string blockId) => TryTap(Board.IndexOf(blockId));

        public bool TryTap(int block)
        {
            if (!CanTap || block < 0 || block >= Board.BlockCount) return false;
            if (!Board.IsTappable(block)) return false;

            _chain.Start(block, TimeMs);
            ApplyRules();
            return true;
        }

        public void Advance(int deltaMs)
        {
            if (deltaMs < 0) throw new ArgumentOutOfRangeException(nameof(deltaMs));
            var target = TimeMs + deltaMs;

            // Thua kẹt thì board đã ổn định, băng chuyền vẫn chạy tiếp cùng các bóng còn lại.
            while (State == SimState.Playing || State == SimState.RoundTransition || LoseReason == LoseReason.Stuck)
            {
                var next = Math.Min(_nextBeltMs, _chain.NextDueMs);
                if (State == SimState.RoundTransition) next = Math.Min(next, _transitionEndMs);
                if (next > target)
                {
                    TimeMs = target;
                    return;
                }

                TimeMs = next;
                // Cùng một mốc: chuyển lượt, rồi chuỗi block, rồi băng chuyền, cuối cùng xét luật.
                if (State == SimState.RoundTransition && next == _transitionEndMs) StartNextRound();
                _chain.Process(next);
                if (next == _nextBeltMs) StepBelt();
                ApplyRules();
            }
        }

        void StepBelt()
        {
            var first = _events.Count;
            Belt.Step(Funnel, Boxes, _events, _nextBeltMs, Mouth);
            _nextBeltMs += _config.BeltStepMs;

            for (var i = first; i < _events.Count; i++)
            {
                var e = _events[i];
                e.Round = RoundIndex;
                _events[i] = e;
            }
        }

        void ApplyRules()
        {
            if (State != SimState.Playing) return;

            // Xét thắng trước.
            if (GameRules.IsRoundCleared(_chain.IsActive, Board, Boxes))
            {
                Emit(SimEventType.RoundCleared);
                if (RoundIndex == RoundCount - 1)
                {
                    State = SimState.Won;
                    Emit(SimEventType.GameWon);
                }
                else
                {
                    State = SimState.RoundTransition;
                    _transitionEndMs = TimeMs + _config.RoundTransitionMs;
                }
            }
            else if (GameRules.IsBeltDeadlocked(Belt, Boxes)) Lose(LoseReason.BeltFull);
            // Kẹt chỉ được báo khi bóng thu được đã vào hộp hết; trong lúc đó băng đầy thì thua vì đầy băng.
            else if (GameRules.IsStuck(_chain.IsActive, Board) && IsSettled) Lose(LoseReason.Stuck);
        }

        void Lose(LoseReason reason)
        {
            State = SimState.Lost;
            LoseReason = reason;
            _events.Add(new SimEvent(SimEventType.GameLost, TimeMs) { Round = RoundIndex, Reason = reason });
        }

        void StartNextRound()
        {
            LoadRound(RoundIndex + 1);
            Emit(SimEventType.RoundStarted);
        }

        void LoadRound(int index)
        {
            RoundIndex = index;
            var specs = _blocks[index];
            var balls = 0;
            foreach (var spec in specs) balls += spec.BallCount(_config.BallsPerCell);

            Board = new BoardState(_columns, _rows, specs, _config.IceLayers);
            Funnel = new Funnel(balls);
            Belt = new Conveyor(_config);
            Boxes = new BoxColumns(_boxes[index], _config.BoxCapacity);
            _chain.Reset(Board, Funnel, index);
            State = SimState.Playing;
        }

        void Emit(SimEventType type) => _events.Add(new SimEvent(type, TimeMs) { Round = RoundIndex });

        // Dữ liệu đã được LevelValidator kiểm tra nên việc đọc ở đây không thể sai.
        static BallColor[][] ReadBoxes(RoundData round)
        {
            var columns = new BallColor[round.columns.Length][];
            for (var i = 0; i < columns.Length; i++)
            {
                var boxes = round.columns[i]?.boxes ?? Array.Empty<string>();
                columns[i] = new BallColor[boxes.Length];
                for (var k = 0; k < boxes.Length; k++) LevelText.TryParseColor(boxes[k], out columns[i][k]);
            }
            return columns;
        }
    }
}
