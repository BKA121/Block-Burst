using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlockBurst.Game.UI
{
    /// <summary>Popup thắng (Next, Home, pháo hoa hai bên) và thua (Retry, Home).</summary>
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
        [SerializeField] Fireworks fireworks;

        [Header("Hình theo thắng, thua")]
        [SerializeField] Image ribbon;
        [SerializeField] Sprite winRibbon;
        [SerializeField] Sprite loseRibbon;
        [Tooltip("Material chữ tiêu đề, quyết định màu viền")]
        [SerializeField] Material winTitle;
        [SerializeField] Material loseTitle;
        [Tooltip("Tia sáng và quầng sau bảng")]
        [SerializeField] GameObject winDecor;
        [SerializeField] GameObject loseDecor;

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
            Dress(true);
            Show();
            fireworks.Play();
        }

        public void ShowLose(string reason)
        {
            title.text = "Level Failed";
            icon.sprite = loseSprite;
            message.text = reason;
            nextButton.gameObject.SetActive(false);
            retryButton.gameObject.SetActive(true);
            Dress(false);
            fireworks.Stop();
            Show();
        }

        void Dress(bool win)
        {
            ribbon.sprite = win ? winRibbon : loseRibbon;
            title.fontSharedMaterial = win ? winTitle : loseTitle;
            winDecor.SetActive(win);
            loseDecor.SetActive(!win);
        }

        public override void Hide()
        {
            fireworks.Stop();
            base.Hide();
        }

        public override void Tick(float delta)
        {
            base.Tick(delta);
            if (IsOpen) fireworks.Tick(delta);
        }
    }
}
