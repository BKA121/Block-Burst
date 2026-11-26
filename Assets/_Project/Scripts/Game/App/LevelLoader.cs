using System;
using BlockBurst.Core;
using UnityEngine;

namespace BlockBurst.Game.App
{
    /// <summary>Đọc file JSON của level.</summary>
    public static class LevelLoader
    {
        public static LevelData Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new ArgumentException("File level rỗng.", nameof(json));
            return JsonUtility.FromJson<LevelData>(json);
        }
    }
}
