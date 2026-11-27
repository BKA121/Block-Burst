using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlockBurst.Game.UI
{
    /// <summary>Một mốc trên đường level ở màn Home: đĩa tròn, số level, dấu tick, đầu lâu.</summary>
    public sealed class HomeLevelNode : MonoBehaviour
    {
        /// <summary>Kiểu của một mốc, chỉnh trong HomeLevelMap.</summary>
        [Serializable]
        public struct Style
        {
            public Sprite disc;
            [Tooltip("Đường kính đĩa")]
            public float size;
            public float fontSize;
            [Tooltip("Material chữ, quyết định màu viền")]
            public Material font;
            public Color textColor;
        }

        [SerializeField] Image shadow;
        [SerializeField] Image disc;
        [Tooltip("Lớp tối phủ mốc chưa tới")]
        [SerializeField] Image dim;
        [SerializeField] TextMeshProUGUI number;
        [SerializeField] Image check;
        [SerializeField] Image skull;

        public void Show(int level, Style style, bool done, bool hard, bool dimmed)
        {
            gameObject.SetActive(true);
            var size = style.size;

            disc.sprite = style.disc;
            disc.rectTransform.sizeDelta = new Vector2(size, size);
            shadow.rectTransform.sizeDelta = new Vector2(size * 1.15f, size * 0.46f);
            shadow.rectTransform.anchoredPosition = new Vector2(0f, -size * 0.47f);
            dim.enabled = dimmed;
            dim.rectTransform.sizeDelta = new Vector2(size * 0.91f, size * 0.91f);

            number.fontSharedMaterial = style.font;
            number.fontSize = style.fontSize;
            number.color = style.textColor;
            number.SetText("{0}", level);

            check.enabled = done;
            check.rectTransform.sizeDelta = new Vector2(84f, 81f) * Mathf.Max(1f, size / 150f);
            check.rectTransform.anchoredPosition = new Vector2(size * 0.48f, -size * 0.35f);

            skull.enabled = hard;
            skull.rectTransform.sizeDelta = new Vector2(96f, 103f) * Mathf.Max(1f, size / 190f);
            skull.rectTransform.anchoredPosition = new Vector2(-size * 0.42f, size * 0.37f);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
