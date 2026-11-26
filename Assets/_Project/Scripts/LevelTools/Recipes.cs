namespace BlockBurst.LevelTools
{
    public enum Difficulty
    {
        Easy,
        Medium,
        Hard,
        VeryHard
    }

    /// <summary>Một vỏ Mystery: cỡ vuông, số block giấu bên trong và loại của chúng.</summary>
    public sealed class ShellRecipe
    {
        public int Size;
        public int Inside;
        public int Frozen;
        public int Split;
        public int Double;
    }

    /// <summary>Thành phần của một lượt chơi.</summary>
    public sealed class RoundRecipe
    {
        /// <summary>Tổng số block, gồm cả vỏ và block giấu trong vỏ.</summary>
        public int Blocks;
        public int Colors = 4;
        /// <summary>Block nhân ×2, ×3 nằm ngoài vỏ.</summary>
        public int Double;
        public int Triple;
        public int Frozen;
        public int Split;
        public int Junk;
        public int JunkPerBlock;
        public ShellRecipe[] Shells = new ShellRecipe[0];
        public int MaxBalls = 108;
    }

    public sealed class LevelRecipe
    {
        public int Id;
        public Difficulty Difficulty;
        public RoundRecipe[] Rounds;
        /// <summary>Đổi số này để sinh lại một level khác cùng công thức.</summary>
        public int Seed;
    }

    /// <summary>19 level còn lại theo mục 9 của CLAUDE.md.</summary>
    public static class Recipes
    {
        public static LevelRecipe[] All() => new[]
        {
            Level(2, Difficulty.Easy, new RoundRecipe { Blocks = 9, MaxBalls = 39 }),

            Level(4, Difficulty.Easy, new RoundRecipe { Blocks = 10, Double = 3, MaxBalls = 48 }),
            Level(5, Difficulty.Medium, new RoundRecipe { Blocks = 13, Double = 3, Triple = 2, MaxBalls = 78 }),
            Level(6, Difficulty.Hard,
                new RoundRecipe { Blocks = 19, Colors = 5, Double = 4, Triple = 2, MaxBalls = 105 }),

            Level(8, Difficulty.Easy, new RoundRecipe { Blocks = 10, Frozen = 2, MaxBalls = 42 }),
            Level(9, Difficulty.Medium, new RoundRecipe { Blocks = 15, Frozen = 4, MaxBalls = 63 }),
            Level(10, Difficulty.Hard,
                new RoundRecipe { Blocks = 20, Colors = 5, Frozen = 3, Double = 2, Triple = 1, MaxBalls = 105 }),

            Level(12, Difficulty.Easy, new RoundRecipe
                { Blocks = 10, MaxBalls = 39, Shells = new[] { new ShellRecipe { Size = 3, Inside = 4 } } }),
            Level(13, Difficulty.Medium, new RoundRecipe
            {
                Blocks = 16, MaxBalls = 66, Shells = new[]
                {
                    new ShellRecipe { Size = 2, Inside = 2 }, new ShellRecipe { Size = 2, Inside = 2 },
                    new ShellRecipe { Size = 2, Inside = 2 }
                }
            }),
            Level(14, Difficulty.Hard, new RoundRecipe
            {
                Blocks = 20, Colors = 5, Frozen = 1, MaxBalls = 90, Shells = new[]
                {
                    new ShellRecipe { Size = 3, Inside = 4, Frozen = 2 },
                    new ShellRecipe { Size = 2, Inside = 2, Frozen = 1 }
                }
            }),

            Level(16, Difficulty.Medium, new RoundRecipe { Blocks = 14, Split = 3, MaxBalls = 66 }),
            Level(17, Difficulty.Hard,
                new RoundRecipe { Blocks = 19, Colors = 5, Split = 3, Double = 2, Triple = 1, MaxBalls = 102 }),
            Level(18, Difficulty.VeryHard, new RoundRecipe
            {
                Blocks = 25, Colors = 6, Split = 2, Frozen = 2, Shells = new[]
                {
                    new ShellRecipe { Size = 3, Inside = 4, Split = 1 },
                    new ShellRecipe { Size = 2, Inside = 2, Frozen = 1 }
                }
            }),

            Level(20, Difficulty.Medium,
                new RoundRecipe { Blocks = 15, Junk = 3, JunkPerBlock = 3, MaxBalls = 69 }),
            Level(21, Difficulty.Hard, new RoundRecipe
                { Blocks = 19, Colors = 5, Junk = 4, JunkPerBlock = 3, Double = 3, MaxBalls = 99 }),
            Level(22, Difficulty.VeryHard, new RoundRecipe
                { Blocks = 24, Colors = 6, Junk = 5, JunkPerBlock = 3, Split = 4 }),

            Level(23, Difficulty.Hard, new RoundRecipe
            {
                Blocks = 22, Colors = 5, Frozen = 2, Split = 2, MaxBalls = 99, Shells = new[]
                {
                    new ShellRecipe { Size = 3, Inside = 4, Split = 1 },
                    new ShellRecipe { Size = 2, Inside = 2, Frozen = 1 }
                }
            }),
            Level(24, Difficulty.VeryHard, new RoundRecipe
            {
                Blocks = 24, Colors = 6, Double = 2, Triple = 1, Split = 3, Junk = 2, JunkPerBlock = 6, MaxBalls = 120
            }),

            Level(25, Difficulty.VeryHard,
                new RoundRecipe
                {
                    Blocks = 20, Colors = 6, Double = 1, Triple = 1, Frozen = 2, Split = 2, MaxBalls = 96,
                    Shells = new[] { new ShellRecipe { Size = 2, Inside = 2 } }
                },
                new RoundRecipe
                {
                    Blocks = 24, Colors = 6, Double = 2, Triple = 1, Frozen = 1, Split = 2, Junk = 3, JunkPerBlock = 3,
                    Shells = new[] { new ShellRecipe { Size = 3, Inside = 4, Frozen = 1, Double = 1 } }
                })
        };

        static LevelRecipe Level(int id, Difficulty difficulty, params RoundRecipe[] rounds) =>
            new LevelRecipe { Id = id, Difficulty = difficulty, Rounds = rounds, Seed = id * 1000 + 7 };
    }
}
