using System;

namespace BlockBurst.Core
{
    // Các lớp dưới đây khớp từng trường với file JSON của level.
    // Chỉ dùng mảng một chiều vì JsonUtility không đọc được mảng lồng mảng.

    [Serializable]
    public sealed class LevelData
    {
        public int id;
        public int cols = 7;
        public int rows = 8;
        public RoundData[] rounds;

        /// <summary>"hard" hoặc "veryhard" thì vào level có cảnh báo; để trống nếu không. Luật chơi không dùng tới.</summary>
        public string difficulty;

        /// <summary>Hướng dẫn của level; để trống nếu không có. Luật chơi không dùng tới.</summary>
        public TutorialData tutorial;
    }

    [Serializable]
    public sealed class TutorialData
    {
        public string title;
        public string text;

        /// <summary>Block phải tap theo thứ tự ở lượt đầu.</summary>
        public string[] taps;

        /// <summary>Hiện số bóng mỗi khi một block vỡ.</summary>
        public bool showBallCount;

        /// <summary>Tên hình minh họa trong popup; để trống nếu chỉ có chữ.</summary>
        public string sample;
    }

    /// <summary>Một lượt chơi. Level thường có 1 lượt, level 25 có 2.</summary>
    [Serializable]
    public sealed class RoundData
    {
        public int junkPerBlock;
        public BlockData[] blocks;
        public ColumnData[] columns;

        /// <summary>Thứ tự tap thắng ghi sẵn khi làm level.</summary>
        public string[] solution;
    }

    [Serializable]
    public sealed class BlockData
    {
        public string id;
        public string type;
        public string color;
        public int x;
        public int y;
        public int w = 1;
        public int h = 1;
        public string dir;

        /// <summary>Multiplier: hệ số 2 hoặc 3.</summary>
        public int factor;

        /// <summary>Split: hướng của mảnh trái (hoặc trên) rồi mảnh phải (hoặc dưới).</summary>
        public string[] pieces;

        /// <summary>Id vỏ Mystery đang che block này; để trống nếu block nằm ngoài.</summary>
        public string inside;
    }

    [Serializable]
    public sealed class ColumnData
    {
        /// <summary>Màu các hộp, phần tử đầu là hộp đang hoạt động.</summary>
        public string[] boxes;
    }

    public static class LevelText
    {
        public const string Hard = "hard";
        public const string VeryHard = "veryhard";

        public static bool TryParseKind(string text, out BlockKind kind)
        {
            switch (text)
            {
                case null:
                case "":
                case "normal": kind = BlockKind.Normal; return true;
                case "multiplier": kind = BlockKind.Multiplier; return true;
                case "frozen": kind = BlockKind.Frozen; return true;
                case "mystery": kind = BlockKind.Mystery; return true;
                case "split": kind = BlockKind.Split; return true;
                case "junk": kind = BlockKind.Junk; return true;
                default: kind = default; return false;
            }
        }

        public static bool TryParseColor(string text, out BallColor color)
        {
            switch (text)
            {
                case "yellow": color = BallColor.Yellow; return true;
                case "blue": color = BallColor.Blue; return true;
                case "pink": color = BallColor.Pink; return true;
                case "green": color = BallColor.Green; return true;
                case "purple": color = BallColor.Purple; return true;
                case "orange": color = BallColor.Orange; return true;
                default: color = default; return false;
            }
        }

        public static bool TryParseDirection(string text, out Direction direction)
        {
            switch (text)
            {
                case "up": direction = Direction.Up; return true;
                case "down": direction = Direction.Down; return true;
                case "left": direction = Direction.Left; return true;
                case "right": direction = Direction.Right; return true;
                default: direction = default; return false;
            }
        }
    }
}
