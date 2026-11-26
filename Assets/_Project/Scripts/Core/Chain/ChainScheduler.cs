using System.Collections.Generic;

namespace BlockBurst.Core
{
    /// <summary>
    /// Chạy chuỗi va chạm theo mốc thời gian. Block trượt từng ô một.
    /// Mỗi nhánh đang chạy là một phần tử trong danh sách; Split tạo thêm nhánh.
    /// </summary>
    sealed class ChainScheduler
    {
        enum Phase
        {
            Charging,
            Stepping,
            Arrow,
            EdgePause
        }

        struct Actor
        {
            public Phase Phase;
            public int Block;
            public int Target;
            public int DueMs;
        }

        enum StepResult
        {
            Free,
            Edge,
            Hit
        }

        readonly SimConfig _config;
        readonly List<SimEvent> _events;
        readonly List<Actor> _actors = new List<Actor>(8);
        BoardState _board;
        Funnel _funnel;
        int _round;
        int _combo;

        public ChainScheduler(SimConfig config, List<SimEvent> events)
        {
            _config = config;
            _events = events;
        }

        public bool IsActive => _actors.Count > 0;

        public int NextDueMs
        {
            get
            {
                var next = int.MaxValue;
                for (var i = 0; i < _actors.Count; i++)
                    if (_actors[i].DueMs < next) next = _actors[i].DueMs;
                return next;
            }
        }

        public void Reset(BoardState board, Funnel funnel, int round)
        {
            _board = board;
            _funnel = funnel;
            _round = round;
            _combo = 0;
            _actors.Clear();
        }

        /// <summary>Người chơi tap: block trượt ngay, không cần nạp.</summary>
        public void Start(int block, int now)
        {
            _combo = 0;
            Emit(new SimEvent(SimEventType.ChainStarted, now) { Block = block });
            _actors.Add(new Actor { Block = block, DueMs = now });
            Launch(_actors.Count - 1, now);
            Process(now);
        }

        /// <summary>Xử lý mọi việc đến hạn tại thời điểm này, theo thứ tự cố định.</summary>
        public void Process(int now)
        {
            if (!IsActive) return;

            for (var i = 0; i < _actors.Count; i++)
            {
                if (_actors[i].DueMs > now) continue;
                if (!Resolve(i, now))
                {
                    _actors.RemoveAt(i);
                }
                // Việc tiếp theo có thể đến hạn ngay, nên xét lại từ đầu.
                i = -1;
            }

            if (!IsActive) Emit(new SimEvent(SimEventType.ChainEnded, now) { Count = _combo });
        }

        /// <returns>false khi khối này đã xong việc.</returns>
        bool Resolve(int index, int now)
        {
            var actor = _actors[index];
            switch (actor.Phase)
            {
                case Phase.Charging:
                    Launch(index, now);
                    return true;

                case Phase.Stepping:
                    Offset(_board.Spec(actor.Block).Direction, out var dx, out var dy);
                    _board.MoveTo(actor.Block, _board.X(actor.Block) + dx, _board.Y(actor.Block) + dy);
                    TryStep(index, now);
                    return true;

                case Phase.Arrow:
                    // Năng lượng tới nơi: block đâm vỡ, rồi mới tác động lên block bị đâm.
                    Burst(actor.Block, now);
                    if (_board.StateOf(actor.Target) != BlockState.Idle)
                    {
                        Pause(index, now);
                        return true;
                    }
                    if (_board.IceOn(actor.Target) > 0)
                    {
                        // Mất một lớp băng, combo của nhánh này kết thúc.
                        var left = _board.Crack(actor.Target);
                        Emit(new SimEvent(SimEventType.IceCracked, now) { Block = actor.Target, Count = left });
                        Pause(index, now);
                        return true;
                    }
                    if (_board.Spec(actor.Target).Kind == BlockKind.Mystery)
                    {
                        BreakShell(actor.Target, now);
                        Pause(index, now);
                        return true;
                    }
                    _board.SetState(actor.Target, BlockState.Activated);
                    Emit(new SimEvent(SimEventType.BlockActivated, now)
                    {
                        Block = actor.Target, DurationMs = _config.ChargeMs
                    });
                    _actors[index] = new Actor
                    {
                        Phase = Phase.Charging, Block = actor.Target, DueMs = now + _config.ChargeMs
                    };
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>Block được kích hoạt: block Split thì tách, block khác thì trượt.</summary>
        void Launch(int index, int now)
        {
            var block = _actors[index].Block;
            if (_board.Spec(block).Kind == BlockKind.Split)
            {
                Split(index, now);
                return;
            }
            _board.Lift(block);
            TryStep(index, now);
        }

        /// <summary>Hai mảnh đứng đúng chỗ block cũ và cùng lao đi, mỗi mảnh một nhánh.</summary>
        void Split(int index, int now)
        {
            var parent = _actors[index].Block;
            var spec = _board.Spec(parent);
            var first = spec.FirstPiece;
            // Block Split tính là 1 trong combo.
            _combo++;
            Emit(new SimEvent(SimEventType.BlockSplit, now)
            {
                Block = parent, Target = first, X = _board.X(parent), Y = _board.Y(parent), Color = spec.Color,
                Count = _combo
            });
            _board.Remove(parent);
            // Nhấc cả hai mảnh trước khi mảnh nào bước đi.
            for (var piece = first; piece < first + 2; piece++)
            {
                _board.Reveal(piece);
                _board.Lift(piece);
            }

            _actors[index] = new Actor { Block = first, DueMs = now };
            _actors.Add(new Actor { Block = first + 1, DueMs = now });
            var second = _actors.Count - 1;
            TryStep(index, now);
            if (_board.StateOf(first + 1) == BlockState.Sliding) TryStep(second, now);
        }

        void BreakShell(int shell, int now)
        {
            Emit(new SimEvent(SimEventType.ShellBroken, now) { Block = shell });
            _board.Remove(shell);
            for (var block = 0; block < _board.BlockCount; block++)
            {
                if (_board.Spec(block).Parent != shell) continue;
                _board.Reveal(block);
                Emit(new SimEvent(SimEventType.BlockRevealed, now) { Block = block });
            }
        }

        /// <summary>Nhánh đã xong việc, chờ một chút cho hình ảnh diễn rồi kết thúc.</summary>
        void Pause(int index, int now) => _actors[index] = new Actor
        {
            Phase = Phase.EdgePause, Block = _actors[index].Block, DueMs = now + _config.EdgePauseMs
        };

        void TryStep(int index, int now)
        {
            var block = _actors[index].Block;
            switch (Probe(block, out var x, out var y, out var target))
            {
                case StepResult.Free:
                    var other = SlidingConflict(index, x, y);
                    if (other >= 0)
                    {
                        Clash(index, other, now);
                        break;
                    }
                    Emit(new SimEvent(SimEventType.BlockStep, now)
                    {
                        Block = block, X = x, Y = y, DurationMs = _config.SlideMsPerCell
                    });
                    _actors[index] = new Actor
                    {
                        Phase = Phase.Stepping, Block = block, DueMs = now + _config.SlideMsPerCell
                    };
                    break;

                case StepResult.Hit:
                    var hit = Judge(target);
                    var blocked = hit == HitKind.Blocked;
                    Emit(new SimEvent(SimEventType.ArrowFired, now)
                    {
                        Block = block, Target = target, Hit = hit, Color = _board.Spec(block).Color,
                        DurationMs = blocked ? 0 : _config.ArrowMs
                    });
                    if (blocked)
                    {
                        Burst(block, now);
                        Pause(index, now);
                        break;
                    }
                    _board.Stop(block);
                    _actors[index] = new Actor
                    {
                        Phase = Phase.Arrow, Block = block, Target = target, DueMs = now + _config.ArrowMs
                    };
                    break;

                default:
                    Burst(block, now);
                    Pause(index, now);
                    break;
            }
        }

        /// <summary>Cú đâm sắp tác động thế nào lên block này.</summary>
        HitKind Judge(int target)
        {
            if (_board.StateOf(target) != BlockState.Idle) return HitKind.Blocked;
            // Mỗi cú đâm phá một lớp băng, kể cả khi hai nhánh cùng đâm.
            if (_board.IceOn(target) > 0) return HitKind.Ice;
            // Block chỉ được kích hoạt một lần: nhánh đến sau vỡ.
            for (var i = 0; i < _actors.Count; i++)
                if (_actors[i].Phase == Phase.Arrow && _actors[i].Target == target) return HitKind.Blocked;
            return _board.Spec(target).Kind == BlockKind.Mystery ? HitKind.Shell : HitKind.Activate;
        }

        /// <summary>Nhánh có block đang trượt sẽ bị đụng nếu block này bước tới ô (x, y).</summary>
        /// <returns>Chỉ số nhánh, hoặc -1.</returns>
        int SlidingConflict(int index, int x, int y)
        {
            var block = _actors[index].Block;
            for (var i = 0; i < _actors.Count; i++)
            {
                if (i == index) continue;
                var actor = _actors[i];
                if (_board.StateOf(actor.Block) != BlockState.Sliding) continue;

                var otherX = _board.X(actor.Block);
                var otherY = _board.Y(actor.Block);
                var nextX = otherX;
                var nextY = otherY;
                if (actor.Phase == Phase.Stepping)
                {
                    Offset(_board.Spec(actor.Block).Direction, out var dx, out var dy);
                    nextX += dx;
                    nextY += dy;
                }
                // Cùng giành một chỗ, hoặc đi xuyên qua nhau.
                if (Overlap(block, x, y, actor.Block, nextX, nextY)) return i;
                if (Overlap(block, x, y, actor.Block, otherX, otherY)
                    && Overlap(block, _board.X(block), _board.Y(block), actor.Block, nextX, nextY)) return i;
            }
            return -1;
        }

        bool Overlap(int a, int ax, int ay, int b, int bx, int by)
        {
            var first = _board.Spec(a);
            var second = _board.Spec(b);
            return ax < bx + second.Width && bx < ax + first.Width && ay < by + second.Height && by < ay + first.Height;
        }

        /// <summary>Hai block đang trượt gặp nhau: cả hai vỡ, hai nhánh kết thúc.</summary>
        void Clash(int index, int other, int now)
        {
            var block = _actors[index].Block;
            var partner = _actors[other].Block;
            Emit(new SimEvent(SimEventType.BlocksClashed, now) { Block = block, Target = partner });
            Burst(block, now);
            Pause(index, now);
            Burst(partner, now);
            Pause(other, now);
        }

        /// <summary>Xét bước kế tiếp của một block đang trượt.</summary>
        StepResult Probe(int block, out int nextX, out int nextY, out int target)
        {
            var spec = _board.Spec(block);
            Offset(spec.Direction, out var dx, out var dy);
            nextX = _board.X(block) + dx;
            nextY = _board.Y(block) + dy;
            target = BoardState.Empty;
            var bestContact = 0;

            for (var y = nextY; y < nextY + spec.Height; y++)
            for (var x = nextX; x < nextX + spec.Width; x++)
            {
                if (!_board.Contains(x, y)) return StepResult.Edge;
                var other = _board.BlockAt(x, y);
                if (other == BoardState.Empty || other == target) continue;

                var contact = Contact(other, nextX, nextY, spec.Width, spec.Height);
                if (contact > bestContact || (contact == bestContact && IsHigherOrLeft(other, target)))
                {
                    target = other;
                    bestContact = contact;
                }
            }

            return target == BoardState.Empty ? StepResult.Free : StepResult.Hit;
        }

        /// <summary>Số ô của block khác nằm trong vùng sắp tới.</summary>
        int Contact(int other, int x, int y, int width, int height)
        {
            var spec = _board.Spec(other);
            var left = _board.X(other);
            var top = _board.Y(other);
            var across = System.Math.Min(x + width, left + spec.Width) - System.Math.Max(x, left);
            var down = System.Math.Min(y + height, top + spec.Height) - System.Math.Max(y, top);
            return across * down;
        }

        bool IsHigherOrLeft(int candidate, int current)
        {
            var dy = _board.Y(candidate) - _board.Y(current);
            return dy < 0 || (dy == 0 && _board.X(candidate) < _board.X(current));
        }

        void Burst(int block, int now)
        {
            var spec = _board.Spec(block);
            var count = spec.BallCount(_config.BallsPerCell);
            var colored = count - spec.Junk;
            _board.Remove(block);
            _combo++;
            // Block càng cao thì bóng rơi càng lâu; càng xa giữa board thì lăn càng lâu.
            // Khoảng cách tới giữa tính theo nửa ô để giữ số nguyên.
            var halfCells = System.Math.Abs(2 * _board.X(block) + spec.Width - _board.Columns);
            var rowsAbove = _board.Rows - (_board.Y(block) + spec.Height);
            var arrival = now + _config.FallBaseMs + _config.FallPerRowMs * rowsAbove
                          + _config.FallRollPerCellMs * halfCells / 2;
            var firstBall = _funnel.Add(spec.Color, colored, arrival, _config.BallReleaseGapMs);
            // Bóng màu ra trước, bóng rác ra sau.
            if (spec.Junk > 0)
                _funnel.Add(BallColor.Junk, spec.Junk, arrival + colored * _config.BallReleaseGapMs,
                    _config.BallReleaseGapMs);
            Emit(new SimEvent(SimEventType.BlockBurst, now)
            {
                Block = block, X = _board.X(block), Y = _board.Y(block), Color = spec.Color,
                BallId = firstBall, BallCount = count, JunkCount = spec.Junk, Count = _combo
            });
        }

        void Emit(SimEvent e)
        {
            e.Round = _round;
            _events.Add(e);
        }

        static void Offset(Direction direction, out int dx, out int dy)
        {
            dx = direction == Direction.Left ? -1 : direction == Direction.Right ? 1 : 0;
            dy = direction == Direction.Up ? -1 : direction == Direction.Down ? 1 : 0;
        }
    }
}
