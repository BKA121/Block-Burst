using System;
using System.Collections.Generic;

namespace BlockBurst.Game.App
{
    /// <summary>Tiến độ người chơi. Quy tắc mở khóa nằm ở đây, không phụ thuộc nơi lưu.</summary>
    [Serializable]
    public sealed class LevelProgress
    {
        public List<int> completed = new List<int>();

        /// <summary>Lưu dạng "tắt" để mặc định là bật rung.</summary>
        public bool vibrationOff;

        public bool IsCompleted(int id) => completed.Contains(id);

        public void Complete(int id)
        {
            if (!IsCompleted(id)) completed.Add(id);
        }

        /// <summary>Level đang tới: level đầu tiên chưa thắng; thắng hết thì là level cuối.</summary>
        public int CurrentLevel(IReadOnlyList<int> available)
        {
            if (available.Count == 0) return 0;
            for (var i = 0; i < available.Count; i++)
                if (!IsCompleted(available[i])) return available[i];
            return available[available.Count - 1];
        }

        /// <summary>Mở khi mọi level đã làm đứng trước đều đã thắng.</summary>
        public bool IsUnlocked(int id, IReadOnlyList<int> available)
        {
            for (var i = 0; i < available.Count; i++)
            {
                if (available[i] == id) return true;
                if (!IsCompleted(available[i])) return false;
            }
            return false;
        }

        /// <summary>Level đã làm kế tiếp, hoặc 0 nếu không còn.</summary>
        public static int NextAfter(int id, IReadOnlyList<int> available)
        {
            for (var i = 0; i < available.Count; i++)
                if (available[i] > id) return available[i];
            return 0;
        }
    }
}
