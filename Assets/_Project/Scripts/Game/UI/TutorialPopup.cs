using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlockBurst.Game.UI
{
    /// <summary>Popup giới thiệu của level: chữ và hình block mẫu. Chạm bất kỳ đâu để tắt.</summary>
    public sealed class TutorialPopup : Popup
    {
        [Serializable]
        public struct Sample
        {
            [Tooltip("Tên ghi trong file level")]
            public string name;
            public GameObject picture;
        }

        [Tooltip("Hình minh họa, mỗi level chọn một")]
        [SerializeField] Sample[] samples;
        [SerializeField] TextMeshProUGUI title;
        [SerializeField] TextMeshProUGUI body;
        [Tooltip("Nút phủ cả màn hình")]
        [SerializeField] Button closeArea;

        public void Initialize() => closeArea.onClick.AddListener(Hide);

        public void Show(string heading, string text, string sample)
        {
            if (!string.IsNullOrEmpty(heading)) title.text = heading;
            body.text = text;
            foreach (var item in samples) item.picture.SetActive(item.name == sample);
            Show();
        }
    }
}
