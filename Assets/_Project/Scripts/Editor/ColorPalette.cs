using BlockBurst.Game.Views;
using UnityEngine;

namespace BlockBurst.EditorTools
{
    /// <summary>
    /// Một bộ màu của màn chơi: material theo màu trong ThemeConfig và nội dung các material dùng chung.
    /// Chỉ dùng trong Editor; chuyển bộ bằng menu BlockBurst > Colors.
    /// </summary>
    public sealed class ColorPalette : ScriptableObject
    {
        [Tooltip("Bộ đang được áp dụng cho project")]
        public bool active;

        [Tooltip("Cùng thứ tự ThemeConfig > Colors")]
        public ColorSet[] colors;

        [Tooltip("Material bị đổi nội dung (shader, giá trị) khi chuyển bộ")]
        public Material[] materials;

        [Tooltip("Thư mục chứa bản lưu nội dung các material của bộ này")]
        public string folder;
    }
}
