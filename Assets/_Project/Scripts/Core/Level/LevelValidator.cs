using System;
using System.Collections.Generic;

namespace BlockBurst.Core
{
    /// <summary>Kiểm tra dữ liệu level theo luật. Không kiểm tra level có giải được hay không.</summary>
    public static class LevelValidator
    {
        public static List<string> Validate(LevelData level, SimConfig config = null)
        {
            config = config ?? new SimConfig();
            var errors = new List<string>();

            if (level == null)
            {
                errors.Add("Không có dữ liệu level.");
                return errors;
            }
            if (level.cols <= 0 || level.rows <= 0)
            {
                errors.Add("Kích thước board phải lớn hơn 0.");
                return errors;
            }
            if (level.rounds == null || level.rounds.Length == 0)
            {
                errors.Add("Level phải có ít nhất một lượt chơi.");
                return errors;
            }

            for (var i = 0; i < level.rounds.Length; i++)
                ValidateRound(level, level.rounds[i], "Lượt " + (i + 1) + ": ", config, errors);
            ValidateTutorial(level, errors);
            if (!string.IsNullOrEmpty(level.difficulty) && level.difficulty != LevelText.Hard
                                                       && level.difficulty != LevelText.VeryHard)
                errors.Add("Độ khó không hợp lệ: '" + level.difficulty + "'.");
            return errors;
        }

        static void ValidateTutorial(LevelData level, List<string> errors)
        {
            var taps = level.tutorial?.taps;
            var blocks = level.rounds[0]?.blocks;
            if (taps == null || blocks == null) return;

            foreach (var id in taps)
                if (!Array.Exists(blocks, block => block != null && block.id == id))
                    errors.Add("Hướng dẫn nhắc block không tồn tại: '" + id + "'.");
        }

        static void ValidateRound(LevelData level, RoundData round, string prefix, SimConfig config,
            List<string> errors)
        {
            if (round == null || round.blocks == null || round.blocks.Length == 0)
            {
                errors.Add(prefix + "không có block nào.");
                return;
            }
            if (round.junkPerBlock != 0 && round.junkPerBlock != 3 && round.junkPerBlock != 6)
                errors.Add(prefix + "số bóng rác mỗi block phải là 3 hoặc 6.");

            var colorCount = Enum.GetValues(typeof(BallColor)).Length;
            var ballsByColor = new int[colorCount];
            var boxesByColor = new int[colorCount];
            var ids = new HashSet<string>();
            // Mỗi lớp một lưới: lớp ngoài (khóa rỗng) và bên trong từng vỏ.
            var layers = new Dictionary<string, string[]>();
            var specCount = 0;

            foreach (var block in round.blocks)
            {
                if (block == null || string.IsNullOrEmpty(block.id))
                {
                    errors.Add(prefix + "có block thiếu id.");
                    continue;
                }

                var name = prefix + "block '" + block.id + "' ";
                if (!ids.Add(block.id)) errors.Add(name + "bị trùng id.");
                if (!LevelText.TryParseKind(block.type, out var kind))
                {
                    errors.Add(name + "thuộc loại '" + block.type + "' chưa được hỗ trợ.");
                    continue;
                }
                specCount += kind == BlockKind.Split ? 3 : 1;

                if (kind != BlockKind.Mystery && kind != BlockKind.Split
                    && !LevelText.TryParseDirection(block.dir, out _))
                    errors.Add(name + "có hướng không hợp lệ: '" + block.dir + "'.");

                var color = default(BallColor);
                var hasColor = kind != BlockKind.Mystery && LevelText.TryParseColor(block.color, out color);
                if (kind != BlockKind.Mystery && !hasColor)
                    errors.Add(name + "có màu không hợp lệ: '" + block.color + "'.");

                var smallest = kind == BlockKind.Mystery ? 2 : 1;
                var largest = kind == BlockKind.Mystery ? 3 : 2;
                if (block.w < smallest || block.w > largest || block.h < smallest || block.h > largest)
                {
                    errors.Add(name + "có kích thước không hợp lệ " + block.w + "x" + block.h + ".");
                    continue;
                }

                var balls = block.w * block.h * config.BallsPerCell;
                var junk = 0;
                switch (kind)
                {
                    case BlockKind.Mystery:
                        balls = 0;
                        break;
                    case BlockKind.Multiplier:
                        if (block.factor != 2 && block.factor != 3) errors.Add(name + "phải có hệ số 2 hoặc 3.");
                        balls *= block.factor;
                        break;
                    case BlockKind.Split:
                        ValidatePieces(block, name, errors);
                        break;
                    case BlockKind.Junk:
                        junk = round.junkPerBlock;
                        if (junk == 0) errors.Add(name + "là block rác nhưng lượt không đặt số bóng rác.");
                        // Mỗi block rác còn ít nhất 3 bóng màu.
                        else if (balls - junk < config.BallsPerCell)
                            errors.Add(name + "quá nhỏ cho " + junk + " bóng rác.");
                        break;
                }
                if (hasColor) ballsByColor[(int)color] += balls - junk;

                if (block.x < 0 || block.y < 0 || block.x + block.w > level.cols || block.y + block.h > level.rows)
                {
                    errors.Add(name + "nằm ngoài board.");
                    continue;
                }

                var layer = block.inside ?? "";
                if (layer.Length > 0 && !IsInsideShell(round, block, kind, name, errors)) continue;
                if (!layers.TryGetValue(layer, out var occupied))
                    layers[layer] = occupied = new string[level.cols * level.rows];
                for (var y = block.y; y < block.y + block.h; y++)
                for (var x = block.x; x < block.x + block.w; x++)
                {
                    var cell = y * level.cols + x;
                    if (occupied[cell] != null)
                        errors.Add(name + "chồng lên block '" + occupied[cell] + "' tại ô (" + x + "," + y + ").");
                    occupied[cell] = block.id;
                }
            }

            if (specCount > config.MaxBlocksPerRound)
                errors.Add(prefix + "có quá " + config.MaxBlocksPerRound + " block.");

            ValidateColumns(round, prefix, config, boxesByColor, errors);

            for (var i = 0; i < colorCount; i++)
            {
                var capacity = boxesByColor[i] * config.BoxCapacity;
                if (ballsByColor[i] != capacity)
                    errors.Add(prefix + "màu " + (BallColor)i + " có " + ballsByColor[i]
                               + " bóng nhưng hộp chứa được " + capacity + ".");
            }

            if (round.solution == null) return;
            foreach (var id in round.solution)
                if (!ids.Contains(id))
                    errors.Add(prefix + "lời giải nhắc block không tồn tại: '" + id + "'.");
        }

        static void ValidatePieces(BlockData block, string name, List<string> errors)
        {
            if (block.w * block.h == 1)
            {
                errors.Add(name + "có kích thước không hợp lệ: không có Split 1x1.");
                return;
            }
            if (block.pieces == null || block.pieces.Length != 2
                || !LevelText.TryParseDirection(block.pieces[0], out var first)
                || !LevelText.TryParseDirection(block.pieces[1], out var second))
            {
                errors.Add(name + "cần đúng hai hướng cho hai mảnh.");
                return;
            }
            // Hai mảnh khác hướng và không mảnh nào lao vào mảnh kia.
            var towardSecond = block.w == 1 ? Direction.Down : Direction.Right;
            var towardFirst = block.w == 1 ? Direction.Up : Direction.Left;
            if (first == second || first == towardSecond || second == towardFirst)
                errors.Add(name + "có cặp hướng mảnh bị cấm.");
        }

        static bool IsInsideShell(RoundData round, BlockData block, BlockKind kind, string name, List<string> errors)
        {
            var shell = Array.Find(round.blocks, other => other != null && other.id == block.inside);
            if (shell == null || !LevelText.TryParseKind(shell.type, out var shellKind)
                              || shellKind != BlockKind.Mystery)
            {
                errors.Add(name + "nằm trong vỏ không tồn tại: '" + block.inside + "'.");
                return false;
            }
            if (kind == BlockKind.Mystery)
            {
                errors.Add(name + "là vỏ Mystery nên không được nằm trong vỏ khác.");
                return false;
            }
            if (block.x < shell.x || block.y < shell.y
                                  || block.x + block.w > shell.x + shell.w || block.y + block.h > shell.y + shell.h)
            {
                errors.Add(name + "nằm ngoài vùng vỏ.");
                return false;
            }
            return true;
        }

        static void ValidateColumns(RoundData round, string prefix, SimConfig config, int[] boxesByColor,
            List<string> errors)
        {
            if (round.columns == null || round.columns.Length != config.ColumnCount)
            {
                errors.Add(prefix + "phải có đúng " + config.ColumnCount + " cột hộp.");
                return;
            }

            foreach (var column in round.columns)
            {
                if (column?.boxes == null) continue;
                foreach (var box in column.boxes)
                {
                    if (LevelText.TryParseColor(box, out var color)) boxesByColor[(int)color]++;
                    else errors.Add(prefix + "có hộp màu không hợp lệ: '" + box + "'.");
                }
            }
        }
    }
}
