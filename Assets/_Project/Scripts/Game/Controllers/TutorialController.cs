using System;
using BlockBurst.Core;

namespace BlockBurst.Game.Controllers
{
    /// <summary>
    /// Quyết định phần hướng dẫn của một level: có popup không, đang chỉ block nào,
    /// block nào được tap. Level đã thắng thì không hướng dẫn nữa.
    /// </summary>
    public sealed class TutorialController
    {
        readonly string[] _taps;
        int _step;

        public TutorialController(TutorialData data, bool completed)
        {
            var enabled = !completed && data != null;
            _taps = enabled && data.taps != null ? data.taps : Array.Empty<string>();
            HasPopup = enabled && !string.IsNullOrEmpty(data.text);
        }

        /// <summary>Có popup giới thiệu khi vào level.</summary>
        public bool HasPopup { get; }

        /// <summary>Bàn tay đang chỉ dẫn.</summary>
        public bool IsGuiding => _step < _taps.Length;

        /// <summary>Id block cần tap, hoặc null khi không chỉ dẫn.</summary>
        public string Target => IsGuiding ? _taps[_step] : null;

        public bool Allows(string blockId) => !IsGuiding || blockId == Target;

        public void Tapped(string blockId)
        {
            if (IsGuiding && blockId == Target) _step++;
        }

        /// <summary>Bỏ qua bước trỏ tới block không còn trên board.</summary>
        public void SkipUnavailable(Func<string, bool> isAvailable)
        {
            while (IsGuiding && !isAvailable(Target)) _step++;
        }

        /// <summary>Chơi lại: chỉ dẫn từ đầu.</summary>
        public void Restart() => _step = 0;
    }
}
