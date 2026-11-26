using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlockBurst.Game.UI
{
    /// <summary>Popup thắng (Next, Home) và thua (Retry, Home).</summary>
    public sealed class ResultPopup : Popup
    {
        [SerializeField] TextMeshProUGUI title;
        [SerializeField] TextMeshProUGUI message;
        [SerializeField] Image icon;
        [SerializeField] Button nextButton;
        [SerializeField] Button retryButton;
        [SerializeField] Button homeButton;
        [SerializeField] Sprite winSprite;
        [SerializeField] Sprite loseSprite;

        public void Initialize(Action click, Action next, Action retry, Action home)
        {
            nextButton.Bind(click, next);
            retryButton.Bind(click, retry);
            homeButton.Bind(click, home);
        }

        public void ShowWin(bool hasNext)
        {
            title.text = "Level Complete";
            icon.sprite = winSprite;
            message.text = hasNext ? "Great job!" : "More levels coming soon!";
            nextButton.gameObject.SetActive(hasNext);
            retryButton.gameObject.SetActive(false);
            Show();
        }

        public void ShowLose(string reason)
        {
            title.text = "Level Failed";
            icon.sprite = loseSprite;
            message.text = reason;
            nextButton.gameObject.SetActive(false);
            retryButton.gameObject.SetActive(true);
            Show();
        }
    }
}
