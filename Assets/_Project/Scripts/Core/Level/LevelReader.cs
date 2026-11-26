using System;
using System.Collections.Generic;

namespace BlockBurst.Core
{
    /// <summary>
    /// Đổi dữ liệu level đã qua <see cref="LevelValidator"/> thành thông số block.
    /// Giữ nguyên thứ tự trong file; mảnh của các block Split nối thêm ở cuối.
    /// </summary>
    public static class LevelReader
    {
        public static BlockSpec[] Blocks(RoundData round)
        {
            var specs = new List<BlockSpec>(round.blocks.Length);
            var pieces = new List<BlockSpec>();
            for (var i = 0; i < round.blocks.Length; i++)
            {
                var data = round.blocks[i];
                LevelText.TryParseKind(data.type, out var kind);
                LevelText.TryParseColor(data.color, out var color);
                LevelText.TryParseDirection(data.dir, out var direction);
                var parent = string.IsNullOrEmpty(data.inside)
                    ? -1
                    : Array.FindIndex(round.blocks, other => other.id == data.inside);

                var firstPiece = -1;
                if (kind == BlockKind.Split)
                {
                    firstPiece = round.blocks.Length + pieces.Count;
                    // Block 1 cột thì tách trên dưới, còn lại tách trái phải.
                    var upright = data.w == 1;
                    var width = upright ? 1 : data.w / 2;
                    var height = upright ? data.h / 2 : data.h;
                    for (var k = 0; k < 2; k++)
                    {
                        LevelText.TryParseDirection(data.pieces[k], out var heading);
                        pieces.Add(new BlockSpec(data.id + "/" + (k + 1), color, heading,
                            data.x + (upright ? 0 : k * width), data.y + (upright ? k * height : 0), width, height,
                            parent: i));
                    }
                }

                specs.Add(new BlockSpec(data.id, color, direction, data.x, data.y, data.w, data.h, kind,
                    kind == BlockKind.Multiplier ? data.factor : 1,
                    kind == BlockKind.Junk ? round.junkPerBlock : 0, parent, firstPiece));
            }
            specs.AddRange(pieces);
            return specs.ToArray();
        }
    }
}
