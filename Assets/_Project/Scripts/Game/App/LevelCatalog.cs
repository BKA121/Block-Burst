using System.Collections.Generic;
using BlockBurst.Core;
using UnityEngine;

namespace BlockBurst.Game.App
{
    /// <summary>Danh sách file level đã làm. Level chưa làm không có trong danh sách.</summary>
    public sealed class LevelCatalog : ScriptableObject
    {
        public const int TotalLevels = 25;

        public TextAsset[] files;

        Dictionary<int, LevelData> _levels;
        List<int> _ids;

        /// <summary>Số các level đã làm, tăng dần.</summary>
        public IReadOnlyList<int> Ids
        {
            get
            {
                Read();
                return _ids;
            }
        }

        public bool Has(int id)
        {
            Read();
            return _levels.ContainsKey(id);
        }

        public LevelData Load(int id)
        {
            Read();
            return _levels[id];
        }

        void OnEnable()
        {
            _levels = null;
            _ids = null;
        }

        void Read()
        {
            if (_levels != null) return;
            _levels = new Dictionary<int, LevelData>();
            if (files != null)
            {
                foreach (var file in files)
                {
                    if (file == null) continue;
                    var level = LevelLoader.Parse(file.text);
                    _levels[level.id] = level;
                }
            }
            _ids = new List<int>(_levels.Keys);
            _ids.Sort();
        }
    }
}
