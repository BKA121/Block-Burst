using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlockBurst.Game.UI
{
    /// <summary>Thanh trên cùng của màn chơi: Settings, số level, Restart.</summary>
    public sealed class Hud : MonoBehaviour
    {
        [SerializeField] Button settingsButton;
        [SerializeField] Button restartButton;
        [SerializeField] TextMeshProUGUI levelText;
        [Tooltip("Chỉ hiện chữ ở level có nhiều lượt")]
        [SerializeField] TextMeshProUGUI roundText;

        public void Initialize(Action click, int level, Action settings, Action restart)
        {
            settingsButton.Bind(click, settings);
            restartButton.Bind(click, restart);
            levelText.text = "Level " + level;
            roundText.text = "";
        }

        public void SetRound(int index, int count) =>
            roundText.text = count > 1 ? "Round " + (index + 1) + "/" + count : "";
    }
}
