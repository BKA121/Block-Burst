using System.Collections.Generic;
using System.Linq;
using BlockBurst.Core;

namespace BlockBurst.Tests
{
    static class TestLevels
    {
        public static BlockData Block(string id, string color, int x, int y, string dir, int w = 1, int h = 1) =>
            new BlockData { id = id, type = "normal", color = color, x = x, y = y, w = w, h = h, dir = dir };

        /// <summary>Mỗi chuỗi là một cột, ký tự đầu là hộp đang hoạt động. Y, B, P, G.</summary>
        public static ColumnData[] Columns(params string[] columns) =>
            columns.Select(text => new ColumnData { boxes = text.Select(ColorName).ToArray() }).ToArray();

        public static RoundData Round(BlockData[] blocks, ColumnData[] columns, params string[] solution) =>
            new RoundData { blocks = blocks, columns = columns, solution = solution };

        public static LevelData Level(params RoundData[] rounds) =>
            new LevelData { id = 1, cols = 7, rows = 8, rounds = rounds };

        static string ColorName(char letter)
        {
            switch (letter)
            {
                case 'Y': return "yellow";
                case 'B': return "blue";
                case 'P': return "pink";
                default: return "green";
            }
        }

        /// <summary>Level của bản demo HTML.</summary>
        public static LevelData Demo() => Level(Round(
            new[]
            {
                Block("A", "yellow", 0, 1, "right"),
                Block("B", "blue", 3, 1, "down"),
                Block("C", "pink", 3, 4, "left", 2, 1),
                Block("D", "green", 0, 4, "up", 1, 2),
                Block("E", "yellow", 5, 0, "down", 2, 2),
                Block("F", "blue", 6, 5, "left"),
                Block("G", "green", 1, 7, "up", 2, 1),
                Block("H", "blue", 2, 2, "right"),
                Block("I", "pink", 4, 6, "up"),
                Block("J", "yellow", 5, 3, "left", 1, 2),
                Block("K", "pink", 6, 7, "left"),
                Block("L", "green", 3, 6, "right"),
                Block("M", "blue", 0, 2, "right", 1, 2),
                Block("N", "pink", 6, 2, "left")
            },
            Columns("YGPBYG", "BYGPYB", "PBYGP", "GPYBY")));

        /// <summary>Một block vàng ở mép phải, hộp nằm ở cột chỉ định.</summary>
        public static LevelData SingleBlock(int column)
        {
            var columns = new[] { "", "", "", "" };
            columns[column] = "Y";
            return Level(Round(new[] { Block("A", "yellow", 6, 0, "right") }, Columns(columns), "A"));
        }

        /// <summary>
        /// Hộp đầu duy nhất màu xanh dương nhưng có 9 block vàng (27 bóng):
        /// phá hết vàng trước sẽ đầy băng.
        /// </summary>
        public static RoundData BeltTrap()
        {
            var blocks = new List<BlockData>();
            for (var i = 0; i < 8; i++) blocks.Add(Block("Y" + i, "yellow", 6, i, "right"));
            blocks.Add(Block("Y8", "yellow", 0, 0, "left"));
            blocks.Add(Block("B", "blue", 0, 7, "left"));
            return Round(blocks.ToArray(), Columns("BYYYYYYYYY", "", "", ""));
        }

        public static List<string> Ids(GameSimulation simulation, IEnumerable<SimEvent> events, SimEventType type) =>
            events.Where(e => e.Type == type).Select(e => simulation.Board.Spec(e.Block).Id).ToList();

        /// <summary>Bóng tới phễu ngay khi block vỡ: dùng cho test đo mốc của băng và hộp.</summary>
        public static SimConfig NoFall() =>
            new SimConfig { BallReleaseGapMs = 0, FallBaseMs = 0, FallPerRowMs = 0, FallRollPerCellMs = 0 };

        /// <summary>Cho thời gian trôi và gom mọi event.</summary>
        public static void Run(GameSimulation simulation, int ms, List<SimEvent> log)
        {
            simulation.Advance(ms);
            log.AddRange(simulation.Events);
            simulation.ClearEvents();
        }
    }
}
