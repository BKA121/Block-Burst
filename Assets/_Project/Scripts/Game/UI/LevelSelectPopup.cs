using System;
using BlockBurst.Core;
using BlockBurst.Game.App;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlockBurst.Game.UI
{
    /// <summary>Lưới 25 level. Tự chứa: bỏ nút mở nó trong Settings là gỡ được cả tính năng.</summary>
    public sealed class LevelSelectPopup : Popup
    {
        /// <summary>Hình một ô level theo trạng thái.</summary>
        [Serializable]
        public struct Tile
        {
            public Sprite sprite;
            [Tooltip("Material chữ số, quyết định màu viền")]
            public Material text;
        }

        [SerializeField] Button closeButton;
        [Tooltip("Theo thứ tự level 1 đến 25")]
        [SerializeField] Button[] buttons;
        [Tooltip("Dấu đã thắng hoặc ổ khóa trên từng nút")]
        [SerializeField] Image[] icons;
        [SerializeField] TextMeshProUGUI[] labels;
        [SerializeField] Sprite completedSprite;
        [SerializeField] Sprite lockedSprite;

        [Header("Ô level theo trạng thái")]
        [Tooltip("Đầu lâu trên từng ô, theo thứ tự level")]
        [SerializeField] Image[] skulls;
        [SerializeField] Tile completedTile;
        [Tooltip("Level đang tới")]
        [SerializeField] Tile currentTile;
        [Tooltip("Level khác đang mở")]
        [SerializeField] Tile openTile;
        [SerializeField] Tile lockedTile;
        [SerializeField] Tile hardTile;
        [SerializeField] Tile veryHardTile;

        LevelCatalog _catalog;

        public void Initialize(Action click, LevelCatalog catalog, Action<int> select)
        {
            _catalog = catalog;
            closeButton.Bind(click, Hide);
            for (var i = 0; i < buttons.Length; i++)
            {
                var level = i + 1;
                buttons[i].Bind(click, () => select(level));
            }
        }

        public override void Show()
        {
            var progress = ProgressStore.Current;
            var current = progress.CurrentLevel(_catalog.Ids);
            for (var i = 0; i < buttons.Length; i++)
            {
                var level = i + 1;
                var built = _catalog.Has(level);
                var open = built && (TestMode.Enabled || progress.IsUnlocked(level, _catalog.Ids));
                var done = progress.IsCompleted(level);

                var difficulty = built ? _catalog.Load(level).difficulty : null;
                var veryHard = difficulty == LevelText.VeryHard;
                var hard = difficulty == LevelText.Hard;
                var tile = done ? completedTile
                    : open && level == current ? currentTile
                    : veryHard ? veryHardTile
                    : hard ? hardTile
                    : open ? openTile
                    : lockedTile;

                buttons[i].interactable = open;
                ((Image)buttons[i].targetGraphic).sprite = tile.sprite;
                labels[i].fontSharedMaterial = tile.text;
                skulls[i].enabled = (hard || veryHard) && !done;
                icons[i].enabled = done || (built && !open);
                icons[i].sprite = done ? completedSprite : lockedSprite;
            }
            base.Show();
        }
    }
}
