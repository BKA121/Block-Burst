using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BlockBurst.Core;

namespace BlockBurst.LevelTools
{
    /// <summary>Kết quả tốt nhất tìm được cho một level.</summary>
    public sealed class LevelResult
    {
        public LevelData Level;
        public double WinRate;
        public int MaxCombo;
        public int Generated;
        public bool InBand;
    }

    /// <summary>
    /// Sinh level: mỗi lượt sinh tối đa <see cref="Candidates"/> bản đồ, đo mỗi bản bằng <see cref="Games"/>
    /// ván tap ngẫu nhiên, lấy bản gần độ khó mục tiêu nhất mà có lời giải chắc thắng.
    /// Cùng công thức và hạt giống thì ra cùng kết quả.
    /// </summary>
    public static class LevelSearch
    {
        public const int Candidates = 50;
        public const int Games = 50;
        const int BallOrders = 10;
        const int BatchSize = 10;

        sealed class Candidate
        {
            public RoundData Round;
            public double WinRate;
            public int MaxCombo;
            public double Score;
            public bool Solved;
        }

        public static LevelResult Generate(LevelRecipe recipe)
        {
            var rounds = new List<Candidate>();
            var generated = 0;
            for (var r = 0; r < recipe.Rounds.Length; r++)
            {
                // Level hai lượt: mỗi lượt dễ hơn một level Very Hard, ghép lại mới ra độ khó đó.
                var target = recipe.Rounds.Length > 1 ? (r == 0 ? 0.25 : 0.16) : Target(recipe.Difficulty);
                var best = SearchRound(recipe.Rounds[r], recipe.Difficulty, target, recipe.Rounds.Length > 1,
                    recipe.Seed + r * 100000, ref generated);
                if (best == null) throw new InvalidOperationException("Level " + recipe.Id + ": không tìm được bản đồ.");
                rounds.Add(best);
            }

            var level = new LevelData
            {
                id = recipe.Id, cols = LayoutBuilder.Columns, rows = LayoutBuilder.Rows,
                difficulty = recipe.Difficulty == Difficulty.Hard ? LevelText.Hard
                    : recipe.Difficulty == Difficulty.VeryHard ? LevelText.VeryHard : null,
                rounds = rounds.Select(c => c.Round).ToArray()
            };
            var rate = rounds[0].WinRate;
            if (rounds.Count > 1)
            {
                var wins = 0;
                for (var game = 0; game < Games; game++)
                    if (Playtester.PlayRandom(level, recipe.Seed + 555 + game, out _, out _)) wins++;
                rate = wins / (double)Games;
            }
            return new LevelResult
            {
                Level = level, WinRate = rate, MaxCombo = rounds.Max(c => c.MaxCombo), Generated = generated,
                InBand = InBand(recipe.Difficulty, rate)
            };
        }

        public static double Target(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return 0.9;
                case Difficulty.Medium: return 0.5;
                case Difficulty.Hard: return 0.25;
                default: return 0.05;
            }
        }

        public static bool InBand(Difficulty difficulty, double rate)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return rate > 0.8;
                case Difficulty.Medium: return rate >= 0.38 && rate <= 0.62;
                case Difficulty.Hard: return rate >= 0.16 && rate <= 0.34;
                default: return rate < 0.1;
            }
        }

        static Candidate SearchRound(RoundRecipe recipe, Difficulty difficulty, double target, bool part, int seed,
            ref int generated)
        {
            // Độ gắt của hàng hộp: 0 là mỗi hàng đủ màu, 1 trở lên là theo đúng một thứ tự phá và xáo thêm.
            var tightness = target >= 0.8 ? 0.1 : target >= 0.45 ? 0.5 : target >= 0.2 ? 0.75 : 1.0;
            Candidate best = null;

            for (var batch = 0; batch < Candidates / BatchSize; batch++)
            {
                var results = new Candidate[BatchSize];
                var current = tightness;
                var first = seed + batch * BatchSize;
                Parallel.For(0, BatchSize, i =>
                {
                    // Trải độ gắt quanh mức hiện tại để dò hai phía.
                    var spread = current + (i % 5 - 2) * 0.08;
                    results[i] = Try(recipe, difficulty, target, part, Math.Max(0.0, spread), first * 7919 + i);
                });
                generated += BatchSize;

                var measured = results.Where(c => c != null).ToList();
                foreach (var candidate in measured.Where(c => c.Solved))
                    if (best == null || candidate.Score < best.Score) best = candidate;
                if (measured.Count == 0) continue;

                var average = measured.Average(c => c.WinRate);
                if (average > target + 0.07) tightness = Math.Min(1.6, tightness + 0.18);
                else if (average < target - 0.07) tightness = Math.Max(0.0, tightness - 0.18);
            }

            // Hết lượt mà chưa có bản nào dùng được thì sinh thêm.
            for (var extra = 0; best == null && extra < 200; extra++)
            {
                var candidate = Try(recipe, difficulty, target, part, Math.Max(0.0, tightness - extra * 0.01),
                    seed * 13 + extra);
                generated++;
                if (candidate != null && candidate.Solved) best = candidate;
            }
            return best;
        }

        static Candidate Try(RoundRecipe recipe, Difficulty difficulty, double target, bool part, double tightness,
            int seed)
        {
            var random = new Random(seed);
            for (var attempt = 0; attempt < 60; attempt++)
            {
                var blocks = LayoutBuilder.TryBuild(recipe, difficulty, random);
                if (blocks == null) continue;
                var round = new RoundData
                {
                    junkPerBlock = recipe.Junk > 0 ? recipe.JunkPerBlock : 0, blocks = blocks
                };
                var colors = BallsPerColor(round);
                round.columns = Columns(Interleaved(colors, random));
                var level = Wrap(round);
                if (LevelValidator.Validate(level).Count > 0) continue;

                // Bản đồ phải phá hết được: thử với băng thật rộng để chỉ xét đường đi của block.
                var order = ClearingOrder(level, random);
                if (order == null) continue;
                round.columns = Columns(Arrange(colors, order.Value.balls, tightness, random));
                if (LevelValidator.Validate(level).Count > 0) continue;

                return Measure(level, order.Value.taps, target, part, seed);
            }
            return null;
        }

        static Candidate Measure(LevelData level, List<string> designed, double target, bool part, int seed)
        {
            var wins = new List<List<string>>();
            var combo = 0;
            for (var game = 0; game < Games; game++)
                if (Playtester.PlayRandom(level, seed * 101 + game, out var taps, out var best))
                {
                    wins.Add(taps);
                    combo = Math.Max(combo, best);
                }

            var rate = wins.Count / (double)Games;
            var score = target >= 0.8 ? Math.Max(0.0, 0.84 - rate) : Math.Abs(rate - target);
            var candidate = new Candidate { Round = level.rounds[0], WinRate = rate, Score = score };

            // Lời giải: thử thứ tự lúc thiết kế, các ván thắng, rồi mới nhờ solver.
            var options = new List<List<string>> { designed };
            options.AddRange(wins.Take(8));
            foreach (var taps in options)
                if (Accept(level, taps, candidate))
                    return candidate;

            // Bản kém xa mục tiêu thì không tốn công giải.
            if (score > 0.3 && !part) return candidate;
            var solved = Playtester.Solve(level, 800);
            if (solved != null) Accept(level, solved, candidate);
            return candidate;
        }

        static bool Accept(LevelData level, List<string> taps, Candidate candidate)
        {
            if (!Playtester.IsReliable(level, taps, BallOrders, out var combo) || combo < 3) return false;
            level.rounds[0].solution = taps.ToArray();
            // Thắng cả khi bóng lên băng theo thời gian rơi tính sẵn.
            if (!SolutionReplayer.Replay(level).Success) return false;
            candidate.Solved = true;
            candidate.MaxCombo = combo;
            // Cùng độ khó thì thích bản có combo dài hơn.
            candidate.Score -= Math.Min(combo, 8) * 0.002;
            return true;
        }

        static LevelData Wrap(RoundData round) => new LevelData
        {
            id = 99, cols = LayoutBuilder.Columns, rows = LayoutBuilder.Rows, rounds = new[] { round }
        };

        // ---------- Hàng hộp ----------

        static Dictionary<BallColor, int> BallsPerColor(RoundData round)
        {
            var result = new Dictionary<BallColor, int>();
            foreach (var spec in LevelReader.Blocks(round))
            {
                var balls = spec.BallCount(3) - spec.Junk;
                if (balls <= 0) continue;
                result.TryGetValue(spec.Color, out var sum);
                result[spec.Color] = sum + balls;
            }
            return result;
        }

        static string Name(BallColor color) => color.ToString().ToLowerInvariant();

        /// <summary>Xen kẽ các màu: dễ thu bóng nhất.</summary>
        static List<BallColor> Interleaved(Dictionary<BallColor, int> balls, Random random)
        {
            var left = balls.ToDictionary(p => p.Key, p => p.Value / 3);
            var order = balls.Keys.OrderBy(_ => random.Next()).ToList();
            var result = new List<BallColor>();
            while (left.Values.Any(v => v > 0))
                foreach (var color in order)
                    if (left[color] > 0)
                    {
                        left[color]--;
                        result.Add(color);
                    }
            return result;
        }

        static (List<string> taps, List<BallColor> balls)? ClearingOrder(LevelData level, Random random)
        {
            var wide = new SimConfig { BeltSlots = 600 };
            for (var attempt = 0; attempt < 25; attempt++)
            {
                var simulation = new GameSimulation(level, wide);
                var taps = new List<string>();
                var colors = new List<BallColor>();
                while (simulation.State == SimState.Playing && simulation.Board.AliveCount > 0)
                {
                    var options = Enumerable.Range(0, simulation.Board.BlockCount)
                        .Where(simulation.Board.IsTappable).ToList();
                    if (options.Count == 0) break;
                    var block = options[random.Next(options.Count)];
                    var id = simulation.Board.Spec(block).Id;
                    if (!simulation.TryTap(block)) break;
                    taps.Add(id);
                    while (simulation.State == SimState.Playing && simulation.IsChainActive) simulation.Advance(60);
                    foreach (var e in simulation.Events)
                        if (e.Type == SimEventType.BlockBurst)
                            for (var i = 0; i < e.BallCount - e.JunkCount; i++)
                                colors.Add(e.Color);
                    simulation.ClearEvents();
                }
                if (simulation.Board.AliveCount == 0) return (taps, colors);
            }
            return null;
        }

        /// <summary>Trộn giữa thứ tự xen kẽ và thứ tự hộp đầy dần theo một lần phá bản đồ.</summary>
        static List<BallColor> Arrange(Dictionary<BallColor, int> balls, List<BallColor> released, double tightness,
            Random random)
        {
            var designed = new List<BallColor>();
            var partial = new Dictionary<BallColor, int>();
            foreach (var color in released)
            {
                partial.TryGetValue(color, out var count);
                partial[color] = ++count;
                if (count % 3 == 0) designed.Add(color);
            }
            var easy = Interleaved(balls, random);

            var follow = Math.Min(1.0, tightness);
            var noise = Math.Max(0.0, tightness - 1.0) * designed.Count * 0.6 + follow * 1.5;
            var seenDesigned = new Dictionary<BallColor, int>();
            var seenEasy = new Dictionary<BallColor, List<int>>();
            for (var i = 0; i < easy.Count; i++)
            {
                if (!seenEasy.TryGetValue(easy[i], out var list)) seenEasy[easy[i]] = list = new List<int>();
                list.Add(i);
            }

            var keyed = new List<(double key, BallColor color)>();
            for (var i = 0; i < designed.Count; i++)
            {
                var color = designed[i];
                seenDesigned.TryGetValue(color, out var k);
                seenDesigned[color] = k + 1;
                var calm = seenEasy[color][k];
                keyed.Add(((1.0 - follow) * calm + follow * i + (random.NextDouble() - 0.5) * noise, color));
            }
            return keyed.OrderBy(p => p.key).Select(p => p.color).ToList();
        }

        static ColumnData[] Columns(List<BallColor> boxes)
        {
            var columns = new List<string>[4];
            for (var c = 0; c < 4; c++) columns[c] = new List<string>();
            for (var i = 0; i < boxes.Count; i++) columns[i % 4].Add(Name(boxes[i]));
            return columns.Select(c => new ColumnData { boxes = c.ToArray() }).ToArray();
        }

        // ---------- Ghi file ----------

        public static void Write(LevelData level, string path)
        {
            var text = new StringBuilder();
            text.Append("{\n  \"id\": ").Append(level.id).Append(",\n  \"cols\": ").Append(level.cols)
                .Append(",\n  \"rows\": ").Append(level.rows).Append(",\n");
            if (!string.IsNullOrEmpty(level.difficulty))
                text.Append("  \"difficulty\": \"").Append(level.difficulty).Append("\",\n");
            text.Append("  \"rounds\": [\n");
            for (var r = 0; r < level.rounds.Length; r++)
            {
                var round = level.rounds[r];
                text.Append("    {\n");
                if (round.junkPerBlock > 0) text.Append("      \"junkPerBlock\": ").Append(round.junkPerBlock).Append(",\n");
                text.Append("      \"blocks\": [\n");
                text.Append(string.Join(",\n", round.blocks.Select(b => "        " + Describe(b))));
                text.Append("\n      ],\n      \"columns\": [\n");
                text.Append(string.Join(",\n",
                    round.columns.Select(c => "        { \"boxes\": [" + Quote(c.boxes) + "] }")));
                text.Append("\n      ],\n      \"solution\": [").Append(Quote(round.solution)).Append("]\n    }");
                text.Append(r < level.rounds.Length - 1 ? ",\n" : "\n");
            }
            text.Append("  ]\n}\n");
            File.WriteAllText(path, text.ToString(), new UTF8Encoding(false));
        }

        static string Quote(IEnumerable<string> values) => string.Join(", ", values.Select(v => "\"" + v + "\""));

        static string Describe(BlockData b)
        {
            var parts = new List<string> { "\"id\": \"" + b.id + "\"", "\"type\": \"" + b.type + "\"" };
            if (b.factor > 0) parts.Add("\"factor\": " + b.factor.ToString(CultureInfo.InvariantCulture));
            if (!string.IsNullOrEmpty(b.color)) parts.Add("\"color\": \"" + b.color + "\"");
            parts.Add("\"x\": " + b.x);
            parts.Add("\"y\": " + b.y);
            parts.Add("\"w\": " + b.w);
            parts.Add("\"h\": " + b.h);
            if (!string.IsNullOrEmpty(b.dir)) parts.Add("\"dir\": \"" + b.dir + "\"");
            if (b.pieces != null) parts.Add("\"pieces\": [" + Quote(b.pieces) + "]");
            if (!string.IsNullOrEmpty(b.inside)) parts.Add("\"inside\": \"" + b.inside + "\"");
            return "{ " + string.Join(", ", parts) + " }";
        }
    }
}
