using System;
using BlockBurst.Game.App;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlockBurst.Game.UI
{
    /// <summary>Settings: chọn level, thoát level (khi đang trong level), bật tắt rung.</summary>
    public sealed class SettingsPopup : Popup
    {
        [SerializeField] Button closeButton;
        [SerializeField] Button vibrationButton;
        [SerializeField] Image vibrationImage;
        [SerializeField] TextMeshProUGUI vibrationText;
        [SerializeField] Sprite onSprite;
        [SerializeField] Sprite offSprite;
        [SerializeField] Button levelsButton;
        [Tooltip("Ẩn đối tượng này ở màn Home")]
        [SerializeField] Button exitButton;

        public void Initialize(Action click, Action levels, Action exitLevel)
        {
            closeButton.Bind(click, Hide);
            vibrationButton.Bind(click, ToggleVibration);
            levelsButton.Bind(click, () =>
            {
                Hide();
                levels();
            });
            if (exitLevel != null) exitButton.Bind(click, exitLevel);
        }

        public override void Show()
        {
            Refresh();
            base.Show();
        }

        void ToggleVibration()
        {
            ProgressStore.VibrationEnabled = !ProgressStore.VibrationEnabled;
            Refresh();
        }

        void Refresh()
        {
            var on = ProgressStore.VibrationEnabled;
            vibrationImage.sprite = on ? onSprite : offSprite;
            vibrationText.text = on ? "ON" : "OFF";
        }
    }
}
