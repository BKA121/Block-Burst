using System;
using System.Collections.Generic;
using System.Linq;
using BlockBurst.Core;

namespace BlockBurst.LevelTools
{
    /// <summary>Miệng phễu giả lập: quả nào đã rơi tới thì có thể được lấy, thứ tự ngẫu nhiên như vật lý.</summary>
    sealed class RandomMouth : IFunnelMouth
    {
        readonly GameSimulation _simulation;
        readonly Random _random;
        readonly List<(int id, int arrival)> _balls = new List<(int, int)>(128);
        readonly List<int> _ready = new List<int>(128);

        public RandomMouth(GameSimulation simulation, int seed)
        {
            _simulation = simulation;
            _random = new Random(seed);
        }

        /// <summary>Đọc event mới của Core để biết bóng nào đang ở trong phễu.</summary>
        public int Read()
        {
            var maxCombo = 0;
            foreach (var e in _simulation.Events)
            {
                if (e.Type == SimEventType.BlockBurst)
                {
                    for (var i = 0; i < e.BallCount; i++)
                        _balls.Add((e.BallId + i, e.TimeMs + 450 + i * 70 + _random.Next(700)));
                }
                else if (e.Type == SimEventType.BallEntered) _balls.RemoveAll(ball => ball.id == e.BallId);
                else if (e.Type == SimEventType.RoundStarted) _balls.Clear();
                else if (e.Type == SimEventType.ChainEnded) maxCombo = Math.Max(maxCombo, e.Count);
            }
            _simulation.ClearEvents();
            return maxCombo;
        }

        public bool TryGetBall(out int ballId)
        {
            _ready.Clear();
            foreach (var ball in _balls)
                if (ball.arrival <= _simulation.TimeMs) _ready.Add(ball.id);
            ballId = _ready.Count > 0 ? _ready[_random.Next(_ready.Count)] : 0;
            return _ready.Count > 0;
        }
    }

    /// <summary>Một ván đang chơi theo kiểu kiên nhẫn: tap, chờ bóng ổn định, rồi mới tap tiếp.</summary>
    sealed class Session
    {
        readonly RandomMouth _mouth;

        public Session(LevelData level, int ballSeed, SimConfig config = null)
        {
            Simulation = new GameSimulation(level, config);
            _mouth = new RandomMouth(Simulation, ballSeed);
            Simulation.Mouth = _mouth;
        }

        public GameSimulation Simulation { get; }
        public int MaxCombo { get; private set; }
        public bool Won => Simulation.State == SimState.Won;
        public bool Over => Simulation.State == SimState.Won || Simulation.State == SimState.Lost;

        public List<int> Tappable()
        {
            var list = new List<int>();
            for (var i = 0; i < Simulation.Board.BlockCount; i++)
                if (Simulation.Board.IsTappable(i)) list.Add(i);
            return list;
        }

        public bool Tap(int block)
        {
            if (!Simulation.TryTap(block)) return false;
            Read();
            // Chờ chuỗi dừng và bóng ổn định.
            for (var guard = 0; guard < 6000 && !Over && !Simulation.IsSettled; guard++)
            {
                Simulation.Advance(100);
                Read();
            }
            return true;
        }

        void Read() => MaxCombo = Math.Max(MaxCombo, _mouth.Read());
    }

    static class Playtester
    {
        /// <summary>Một ván tap ngẫu nhiên.</summary>
        public static bool PlayRandom(LevelData level, int seed, out List<string> taps, out int maxCombo)
        {
            var random = new Random(seed);
            var session = new Session(level, seed * 31 + 5);
            taps = new List<string>();
            while (!session.Over)
            {
                var options = session.Tappable();
                if (options.Count == 0) break;
                var block = options[random.Next(options.Count)];
                var id = session.Simulation.Board.Spec(block).Id;
                if (!session.Tap(block)) break;
                taps.Add(id);
            }
            maxCombo = session.MaxCombo;
            return session.Won;
        }

        /// <summary>Thứ tự tap này có thắng trong mọi thứ tự bóng đem thử không (level một hoặc nhiều lượt).</summary>
        public static bool IsReliable(LevelData level, IList<string> taps, int orders, out int maxCombo)
        {
            maxCombo = 0;
            for (var order = 0; order < orders; order++)
            {
                var session = new Session(level, 9001 + order * 77);
                foreach (var id in taps)
                {
                    if (session.Over) break;
                    if (!session.Tap(session.Simulation.Board.IndexOf(id))) return false;
                }
                if (!session.Won) return false;
                maxCombo = Math.Max(maxCombo, session.MaxCombo);
            }
            return true;
        }

        /// <summary>
        /// Solver: dò theo chiều sâu, ưu tiên nước đi để lại ít bóng kẹt trên băng nhất.
        /// Chỉ dùng cho level một lượt.
        /// </summary>
        public static List<string> Solve(LevelData level, int budget)
        {
            var path = new List<string>();
            var random = new Random(4242);
            return Search(level, path, random, ref budget) ? path : null;
        }

        static Session Replay(LevelData level, List<string> path)
        {
            var session = new Session(level, 123);
            foreach (var id in path) session.Tap(session.Simulation.Board.IndexOf(id));
            return session;
        }

        static bool Search(LevelData level, List<string> path, Random random, ref int budget)
        {
            var here = Replay(level, path);
            var children = new List<(string id, int score)>();
            foreach (var block in here.Tappable())
            {
                if (budget-- <= 0) return false;
                var id = here.Simulation.Board.Spec(block).Id;
                path.Add(id);
                var next = Replay(level, path);
                path.RemoveAt(path.Count - 1);
                if (next.Won)
                {
                    path.Add(id);
                    return true;
                }
                if (next.Over) continue;
                children.Add((id, next.Simulation.Belt.Count * 8 + random.Next(8)));
            }

            foreach (var child in children.OrderBy(c => c.score).Take(4))
            {
                path.Add(child.id);
                if (Search(level, path, random, ref budget)) return true;
                path.RemoveAt(path.Count - 1);
                if (budget <= 0) return false;
            }
            return false;
        }
    }
}
