using System;
using BlockBurst.Game.App;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlockBurst.Game.UI
{
    /// <summary>Lưới 25 level. Tự chứa: bỏ nút mở nó trong Settings là gỡ được cả tính năng.</summary>
    public sealed class LevelSelectPopup : Popup
    {
        [SerializeField] Button closeButton;
        [Tooltip("Theo thứ tự level 1 đến 25")]
        [SerializeField] Button[] buttons;
        [Tooltip("Dấu đã thắng hoặc ổ khóa trên từng nút")]
        [SerializeField] Image[] icons;
        [SerializeField] TextMeshProUGUI[] labels;
        [SerializeField] Sprite completedSprite;
        [SerializeField] Sprite lockedSprite;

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
            for (var i = 0; i < buttons.Length; i++)
            {
                var level = i + 1;
                var built = _catalog.Has(level);
                var open = built && (TestMode.Enabled || progress.IsUnlocked(level, _catalog.Ids));
                var done = progress.IsCompleted(level);

                buttons[i].interactable = open;
                buttons[i].targetGraphic.color = open ? Color.white : new Color(0.6f, 0.6f, 0.68f);
                labels[i].alpha = open ? 1f : 0.55f;
                icons[i].enabled = done || (built && !open);
                icons[i].sprite = done ? completedSprite : lockedSprite;
            }
            base.Show();
        }
    }
}
