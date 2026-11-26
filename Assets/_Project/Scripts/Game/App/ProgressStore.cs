using UnityEngine;

namespace BlockBurst.Game.App
{
    /// <summary>Lưu và đọc tiến độ bằng PlayerPrefs.</summary>
    public static class ProgressStore
    {
        const string Key = "bb.progress";
        static LevelProgress _current;

        public static LevelProgress Current => _current ?? (_current = Read());

        public static bool VibrationEnabled
        {
            get => !Current.vibrationOff;
            set
            {
                Current.vibrationOff = !value;
                Save();
            }
        }

        public static void Complete(int level)
        {
            Current.Complete(level);
            Save();
        }

        static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Current));
            PlayerPrefs.Save();
        }

        static LevelProgress Read()
        {
            var json = PlayerPrefs.GetString(Key, string.Empty);
            if (string.IsNullOrEmpty(json)) return new LevelProgress();
            return JsonUtility.FromJson<LevelProgress>(json) ?? new LevelProgress();
        }
    }
}
