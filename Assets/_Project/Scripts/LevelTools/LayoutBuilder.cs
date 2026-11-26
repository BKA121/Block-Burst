using System;
using System.Collections.Generic;
using System.Linq;
using BlockBurst.Core;

namespace BlockBurst.LevelTools
{
    /// <summary>
    /// Dựng một bản đồ ngẫu nhiên theo công thức: chọn cỡ block, xếp ưu tiên đối xứng trái phải,
    /// đặt mũi tên để tạo combo và bảo đảm block băng, vỏ bí ẩn có block đâm tới. Chưa có hàng hộp.
    /// </summary>
    sealed class LayoutBuilder
    {
        public const int Columns = 7;
        public const int Rows = 8;
        static readonly string[] ColorNames = { "yellow", "blue", "pink", "green", "purple", "orange" };
        static readonly string[] Directions = { "up", "down", "left", "right" };

        sealed class Item
        {
            public string Kind = "normal";
            public int W = 1;
            public int H = 1;
            public int X;
            public int Y;
            public int Factor;
            public string Dir;
            public string[] Pieces;
            public string Color;
            public string Id;
            public Item Shell;
            public Item Mirror;
            public bool Aimed;
            public ShellRecipe Content;
        }

        readonly RoundRecipe _recipe;
        readonly Difficulty _difficulty;
        readonly Random _random;
        readonly List<Item> _items = new List<Item>();
        readonly List<Item> _placed = new List<Item>();
        /// <summary>Số hàng chừa trống trên và dưới khi bản đồ thưa.</summary>
        int _margin;

        LayoutBuilder(RoundRecipe recipe, Difficulty difficulty, Random random)
        {
            _recipe = recipe;
            _difficulty = difficulty;
            _random = random;
        }

        /// <returns>null khi lần thử này không xếp được.</returns>
        public static BlockData[] TryBuild(RoundRecipe recipe, Difficulty difficulty, Random random)
        {
            var builder = new LayoutBuilder(recipe, difficulty, random);
            builder.Choose();
            if (!builder.ChooseSizes() || !builder.PlaceOutside() || !builder.PlaceInside()) return null;
            builder.Aim();
            if (!builder.AimAtObstacles()) return null;
            builder.Paint();
            return builder.Export();
        }

        // ---------- Thành phần ----------

        void Choose()
        {
            var inside = 0;
            foreach (var shell in _recipe.Shells)
            {
                var cover = new Item { Kind = "mystery", W = shell.Size, H = shell.Size, Content = shell };
                _items.Add(cover);
                var kinds = new List<string>();
                for (var i = 0; i < shell.Frozen; i++) kinds.Add("frozen");
                for (var i = 0; i < shell.Split; i++) kinds.Add("split");
                for (var i = 0; i < shell.Double; i++) kinds.Add("multiplier");
                while (kinds.Count < shell.Inside) kinds.Add("normal");
                foreach (var kind in kinds)
                    _items.Add(new Item { Kind = kind, Shell = cover, Factor = kind == "multiplier" ? 2 : 0 });
                inside += shell.Inside;
            }

            for (var i = 0; i < _recipe.Double; i++) _items.Add(new Item { Kind = "multiplier", Factor = 2 });
            for (var i = 0; i < _recipe.Triple; i++) _items.Add(new Item { Kind = "multiplier", Factor = 3 });
            for (var i = 0; i < _recipe.Frozen; i++) _items.Add(new Item { Kind = "frozen" });
            for (var i = 0; i < _recipe.Split; i++) _items.Add(new Item { Kind = "split" });
            for (var i = 0; i < _recipe.Junk; i++) _items.Add(new Item { Kind = "junk" });
            var normals = _recipe.Blocks - _recipe.Shells.Length - inside
                          - (_items.Count(item => item.Shell == null && item.Kind != "mystery"));
            for (var i = 0; i < normals; i++) _items.Add(new Item());
        }

        /// <summary>Số bóng của block, kể cả bóng rác; vỏ không có bóng.</summary>
        static int Balls(Item item) =>
            item.Kind == "mystery" ? 0 : item.W * item.H * 3 * Math.Max(1, item.Factor);

        int TotalBalls() => _items.Sum(Balls);

        bool ChooseSizes()
        {
            // Cỡ nhỏ nhất bắt buộc của từng loại.
            var splits = 0;
            foreach (var item in _items)
            {
                if (item.Kind == "split")
                {
                    // Lần lượt ngang, dọc, rồi to (nếu còn chỗ bóng).
                    var turn = splits++ % 3;
                    item.W = turn == 1 ? 1 : 2;
                    item.H = turn == 1 ? 2 : 1;
                    if (turn == 2 && item.Shell == null) item.H = 2;
                }
                else if (item.Kind == "junk")
                {
                    if (_recipe.JunkPerBlock == 6) item.W = item.H = 2;
                    else if (_random.Next(2) == 0) item.W = 2;
                    else item.H = 2;
                }
            }
            if (TotalBalls() > _recipe.MaxBalls) return false;

            // Phóng to ngẫu nhiên một số block cho bản đồ đỡ đều, trong giới hạn số bóng và số ô.
            var bigger = _difficulty == Difficulty.Easy ? 0.2 : 0.3;
            foreach (var item in _items.OrderBy(_ => _random.Next()).ToList())
            {
                if (item.Kind == "mystery" || item.Kind == "split" || item.Kind == "junk" || item.Shell != null) continue;
                if (_random.NextDouble() > bigger) continue;
                var big = item.Kind == "normal" && _random.NextDouble() < 0.25;
                if (big) item.W = item.H = 2;
                else if (_random.Next(2) == 0) item.W = 2;
                else item.H = 2;
                if (TotalBalls() > _recipe.MaxBalls || OutsideCells() > 44)
                    item.W = item.H = 1;
            }
            return OutsideCells() <= 50;
        }

        int OutsideCells() => _items.Where(item => item.Shell == null).Sum(item => item.W * item.H);

        // ---------- Xếp chỗ ----------

        bool PlaceOutside()
        {
            var taken = new bool[Columns * Rows];
            // Ít block thì gom vào giữa board cho gọn.
            _margin = OutsideCells() <= 22 ? 1 : 0;
            var waiting = _items.Where(item => item.Shell == null)
                .OrderByDescending(item => item.W * item.H).ThenBy(_ => _random.Next()).ToList();

            while (waiting.Count > 0)
            {
                var item = waiting[0];
                waiting.RemoveAt(0);
                var partner = waiting.FirstOrDefault(other =>
                    other.W == item.W && other.H == item.H && (other.Kind == item.Kind || _random.NextDouble() < 0.15));
                if (partner != null && PlacePair(item, partner, taken))
                {
                    waiting.Remove(partner);
                    continue;
                }
                if (!PlaceOne(item, taken)) return false;
            }
            return true;
        }

        bool PlacePair(Item left, Item right, bool[] taken)
        {
            var options = new List<(int x, int y)>();
            for (var attempt = 0; attempt < 60 && options.Count < 5; attempt++)
            {
                var x = _random.Next(0, Columns - left.W + 1);
                var y = _random.Next(_margin, Rows - _margin - left.H + 1);
                var mirror = Columns - x - left.W;
                // Hai bản đối xứng không được chồng nhau.
                if (x + left.W > mirror) continue;
                if (!Free(taken, x, y, left.W, left.H) || !Free(taken, mirror, y, right.W, right.H)) continue;
                options.Add((x, y));
            }
            if (options.Count == 0) return false;

            var chosen = Weighted(options, o => Alignment(o.x, o.y, left.W, left.H));
            Take(taken, left, chosen.x, chosen.y);
            Take(taken, right, Columns - chosen.x - left.W, chosen.y);
            left.Mirror = right;
            right.Mirror = left;
            return true;
        }

        /// <summary>Chỗ thẳng hàng với nhiều block khác thì đáng chọn hơn: đường trượt dễ gặp nhau.</summary>
        double Alignment(int x, int y, int w, int h)
        {
            var aligned = _placed.Count(other => (x < other.X + other.W && other.X < x + w)
                                                 || (y < other.Y + other.H && other.Y < y + h));
            return 1.0 + Math.Min(aligned, 5);
        }

        bool PlaceOne(Item item, bool[] taken)
        {
            var options = new List<(int x, int y)>();
            for (var attempt = 0; attempt < 160 && options.Count < 4; attempt++)
            {
                // Những lần thử đầu đặt vào trục giữa cho cân; hết chỗ mới dùng cả hàng chừa trống.
                var x = attempt < 30
                    ? (Columns - item.W) / 2 + (item.W % 2 == 0 ? _random.Next(2) : 0)
                    : _random.Next(0, Columns - item.W + 1);
                var margin = attempt < 100 ? _margin : 0;
                var y = _random.Next(margin, Rows - margin - item.H + 1);
                if (Free(taken, x, y, item.W, item.H)) options.Add((x, y));
            }
            if (options.Count == 0) return false;

            var chosen = Weighted(options, o => Alignment(o.x, o.y, item.W, item.H));
            Take(taken, item, chosen.x, chosen.y);
            return true;
        }

        static bool Free(bool[] taken, int x, int y, int w, int h)
        {
            for (var row = y; row < y + h; row++)
            for (var column = x; column < x + w; column++)
                if (taken[row * Columns + column]) return false;
            return true;
        }

        void Take(bool[] taken, Item item, int x, int y)
        {
            if (item.Shell == null) _placed.Add(item);
            item.X = x;
            item.Y = y;
            for (var row = y; row < y + item.H; row++)
            for (var column = x; column < x + item.W; column++)
                taken[row * Columns + column] = true;
        }

        bool PlaceInside()
        {
            foreach (var shell in _items.Where(item => item.Kind == "mystery").ToList())
            {
                var content = _items.Where(item => item.Shell == shell).OrderByDescending(item => item.W * item.H).ToList();
                var placed = false;
                for (var attempt = 0; attempt < 60 && !placed; attempt++)
                {
                    var taken = new bool[Columns * Rows];
                    placed = true;
                    foreach (var item in content)
                    {
                        if (item.W > shell.W || item.H > shell.H) return false;
                        var found = false;
                        for (var k = 0; k < 30 && !found; k++)
                        {
                            var x = shell.X + _random.Next(0, shell.W - item.W + 1);
                            var y = shell.Y + _random.Next(0, shell.H - item.H + 1);
                            if (!Free(taken, x, y, item.W, item.H)) continue;
                            Take(taken, item, x, y);
                            found = true;
                        }
                        if (!found)
                        {
                            placed = false;
                            break;
                        }
                    }
                }
                if (!placed) return false;
            }
            return true;
        }

        // ---------- Mũi tên ----------

        /// <summary>Đi thẳng từ ô đang đứng có gặp block nào không (xét cùng lớp lúc nó có thể chạy).</summary>
        bool PathHits(Item from, int x, int y, int w, int h, string dir)
        {
            Step(dir, out var dx, out var dy);
            for (var step = 1; step < 9; step++)
            {
                var left = x + dx * step;
                var top = y + dy * step;
                if (left < 0 || top < 0 || left + w > Columns || top + h > Rows) return false;
                foreach (var other in _items)
                {
                    if (other == from) continue;
                    var visible = from.Shell == null
                        ? other.Shell == null
                        : other.Shell == from.Shell || (other.Shell == null && other != from.Shell);
                    if (visible && Overlap(left, top, w, h, other)) return true;
                }
            }
            return false;
        }

        static bool Overlap(int x, int y, int w, int h, Item other) =>
            x < other.X + other.W && other.X < x + w && y < other.Y + other.H && other.Y < y + h;

        static void Step(string dir, out int dx, out int dy)
        {
            dx = dir == "left" ? -1 : dir == "right" ? 1 : 0;
            dy = dir == "up" ? -1 : dir == "down" ? 1 : 0;
        }

        static string Flip(string dir) => dir == "left" ? "right" : dir == "right" ? "left" : dir;

        void Aim()
        {
            foreach (var item in _items)
            {
                if (item.Kind == "mystery") continue;
                if (item.Kind == "split")
                {
                    AimPieces(item);
                    continue;
                }
                if (item.Mirror?.Dir != null && _random.NextDouble() < 0.7)
                {
                    item.Dir = Flip(item.Mirror.Dir);
                    continue;
                }
                item.Dir = Weighted(Directions, dir => Worth(item, item.X, item.Y, item.W, item.H, dir));
            }
        }

        void AimPieces(Item item)
        {
            var upright = item.W == 1;
            var width = upright ? 1 : item.W / 2;
            var height = upright ? item.H / 2 : item.H;
            var pairs = new List<string[]>();
            foreach (var first in Directions)
            foreach (var second in Directions)
            {
                // Hai mảnh khác hướng và không mảnh nào lao vào mảnh kia.
                if (first == second || first == (upright ? "down" : "right") || second == (upright ? "up" : "left"))
                    continue;
                pairs.Add(new[] { first, second });
            }
            item.Pieces = Weighted(pairs, pair =>
                Worth(item, item.X, item.Y, width, height, pair[0])
                * Worth(item, item.X + (upright ? 0 : width), item.Y + (upright ? height : 0), width, height, pair[1]));
        }

        /// <summary>Hướng đâm vào block khác đáng chọn nhất; chĩa thẳng ra mép ngay cạnh thì kém nhất.</summary>
        double Worth(Item item, int x, int y, int w, int h, string dir)
        {
            if (PathHits(item, x, y, w, h, dir)) return 5.0;
            Step(dir, out var dx, out var dy);
            var atEdge = x + dx < 0 || y + dy < 0 || x + dx + w > Columns || y + dy + h > Rows;
            return atEdge ? 0.25 : 1.0;
        }

        T Weighted<T>(IList<T> options, Func<T, double> weight)
        {
            var weights = options.Select(weight).ToList();
            var pick = _random.NextDouble() * weights.Sum();
            for (var i = 0; i < options.Count; i++)
            {
                pick -= weights[i];
                if (pick <= 0) return options[i];
            }
            return options[options.Count - 1];
        }

        /// <summary>Quay mũi tên của vài block về phía block băng và vỏ bí ẩn, ưu tiên đường đang trống.</summary>
        bool AimAtObstacles()
        {
            var easy = _difficulty == Difficulty.Easy;
            foreach (var target in _items.Where(item => item.Kind == "frozen" || item.Kind == "mystery")
                         .OrderBy(item => item.Shell == null ? 0 : 1).ThenBy(_ => _random.Next()).ToList())
            {
                var needed = target.Kind == "frozen" ? (easy ? 3 : 2) : (easy ? 2 : 1);
                var found = 0;
                var used = new HashSet<string>();

                // Block đã chĩa sẵn vào mục tiêu được tính trước.
                foreach (var attacker in Attackers(target))
                {
                    if (found >= needed || attacker.item.Dir != attacker.dir) continue;
                    attacker.item.Aimed = true;
                    used.Add(attacker.dir);
                    found++;
                }

                var rest = Attackers(target).Where(a => !a.item.Aimed)
                    .OrderBy(a => a.blockers).ThenBy(_ => _random.Next()).ToList();
                while (found < needed && rest.Count > 0)
                {
                    var index = rest.FindIndex(a => !used.Contains(a.dir));
                    if (index < 0 || rest[index].blockers > rest[0].blockers + 1) index = 0;
                    var chosen = rest[index];
                    rest.RemoveAt(index);
                    chosen.item.Dir = chosen.dir;
                    chosen.item.Aimed = true;
                    used.Add(chosen.dir);
                    found++;
                }

                // Block băng cần hai cú đâm, từ ít nhất hai hướng khác nhau.
                if (target.Kind == "frozen" ? found < 2 || used.Count < 2 : found < 1) return false;
            }
            return true;
        }

        List<(Item item, string dir, int blockers)> Attackers(Item target)
        {
            var result = new List<(Item, string, int)>();
            foreach (var item in _items)
            {
                if (item == target || item.Kind == "mystery" || item.Kind == "split" || item.Kind == "frozen") continue;
                // Block trong vỏ chỉ đâm được thứ cùng vỏ; vỏ chỉ bị block bên ngoài đâm.
                if (item.Shell != null && item.Shell != target.Shell) continue;

                string dir = null;
                var sameRow = item.Y < target.Y + target.H && target.Y < item.Y + item.H;
                var sameColumn = item.X < target.X + target.W && target.X < item.X + item.W;
                if (sameRow && item.X + item.W <= target.X) dir = "right";
                else if (sameRow && target.X + target.W <= item.X) dir = "left";
                else if (sameColumn && item.Y + item.H <= target.Y) dir = "down";
                else if (sameColumn && target.Y + target.H <= item.Y) dir = "up";
                if (dir == null) continue;

                Step(dir, out var dx, out var dy);
                var blockers = new HashSet<Item>();
                for (var step = 1; step < 9; step++)
                {
                    var x = item.X + dx * step;
                    var y = item.Y + dy * step;
                    if (x < 0 || y < 0 || x + item.W > Columns || y + item.H > Rows) break;
                    if (Overlap(x, y, item.W, item.H, target)) break;
                    foreach (var other in _items)
                        if (other != item && other != target && other.Shell == null && other != item.Shell
                            && other != target.Shell && Overlap(x, y, item.W, item.H, other))
                            blockers.Add(other);
                }
                result.Add((item, dir, blockers.Count));
            }
            return result;
        }

        // ---------- Màu và xuất ----------

        void Paint()
        {
            var colored = _items.Where(item => item.Kind != "mystery").OrderBy(_ => _random.Next()).ToList();
            var deck = new List<string>();
            for (var i = 0; i < colored.Count; i++) deck.Add(ColorNames[i % _recipe.Colors]);
            deck = deck.OrderBy(_ => _random.Next()).ToList();
            for (var i = 0; i < colored.Count; i++) colored[i].Color = deck[i];
        }

        BlockData[] Export()
        {
            // Đặt tên theo thứ tự từ trên xuống, trái sang phải; vỏ có tiền tố M.
            var shells = 0;
            var others = 0;
            foreach (var item in _items.OrderBy(item => item.Y).ThenBy(item => item.X))
                item.Id = item.Kind == "mystery" ? "M" + ++shells : "B" + ++others;

            return _items.OrderBy(item => item.Kind == "mystery" ? 0 : 1).ThenBy(item => item.Y).ThenBy(item => item.X)
                .Select(item => new BlockData
                {
                    id = item.Id, type = item.Kind, color = item.Color, x = item.X, y = item.Y, w = item.W, h = item.H,
                    dir = item.Kind == "mystery" || item.Kind == "split" ? null : item.Dir,
                    factor = item.Factor, pieces = item.Pieces, inside = item.Shell?.Id
                }).ToArray();
        }
    }
}
