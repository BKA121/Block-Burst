using BlockBurst.Core;
using BlockBurst.Game.App;
using UnityEngine;

namespace BlockBurst.Game.UI
{
    /// <summary>
    /// Đường level ở màn Home, chỉ để xem: hai level đã qua, level đang tới ở giữa, hai level sau.
    /// Mốc và đường nối đặt sẵn trong scene.
    /// </summary>
    public sealed class HomeLevelMap : MonoBehaviour
    {
        /// <summary>Vị trí của level đang tới trong các mốc.</summary>
        const int Middle = 2;

        [Tooltip("Từ dưới lên, mốc thứ ba là level đang tới")]
        [SerializeField] HomeLevelNode[] nodes;
        [Tooltip("Đoạn đường nối mốc i với mốc i + 1; đoạn cuối là đuôi đi tiếp lên trên")]
        [SerializeField] GameObject[] trails;

        [Header("Kiểu mốc")]
        [SerializeField] HomeLevelNode.Style current;
        [SerializeField] HomeLevelNode.Style completed;
        [Tooltip("Level Khó và Rất khó chưa thắng")]
        [SerializeField] HomeLevelNode.Style danger;
        [SerializeField] HomeLevelNode.Style upcoming;

        public void Show(LevelCatalog catalog, LevelProgress progress, int level)
        {
            for (var i = 0; i < nodes.Length; i++)
            {
                var id = level + i - Middle;
                if (!catalog.Has(id))
                {
                    nodes[i].Hide();
                    continue;
                }

                var done = progress.IsCompleted(id);
                var difficulty = catalog.Load(id).difficulty;
                var hard = difficulty == LevelText.Hard || difficulty == LevelText.VeryHard;
                var style = i == Middle ? current : done ? completed : hard ? danger : upcoming;
                // Level đã thắng không cần cảnh báo nữa.
                nodes[i].Show(id, style, done, hard && !done, i > Middle && !done && !hard);
            }

            // Chỉ vẽ đoạn đường có mốc ở cả hai đầu.
            for (var i = 0; i < trails.Length; i++)
            {
                var from = level + i - Middle;
                trails[i].SetActive(catalog.Has(from) && catalog.Has(from + 1));
            }
        }
    }
}
