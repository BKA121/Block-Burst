using TMPro;
using UnityEngine;

namespace BlockBurst.Game.UI
{
    /// <summary>
    /// Chữ nổi: số bóng "+N", hệ số "xN" tại chỗ block vỡ và chữ COMBO. Đặt sẵn trong vùng UI này, dùng lại.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class FloatingTexts : MonoBehaviour
    {
        const float CountSeconds = 0.9f;
        const float ComboSeconds = 1.1f;
        const float FactorSize = 1.6f;

        [Tooltip("Các chữ +N dùng luân phiên")]
        [SerializeField] TextMeshProUGUI[] counts;
        [SerializeField] TextMeshProUGUI combo;

        Vector2[] _origins;
        float[] _ages;
        float[] _sizes;
        float _comboAge = ComboSeconds;
        int _next;

        /// <param name="offset">Lệch khỏi điểm trên màn hình, theo đơn vị của UI.</param>
        public void ShowCount(Vector2 screenPosition, int balls, Color color, Vector2 offset = default) =>
            Show(screenPosition, offset, "+{0}", balls, color, 1f);

        /// <summary>Hệ số của block nhân bóng bật to khi nó vỡ.</summary>
        public void ShowFactor(Vector2 screenPosition, int factor, Color color) =>
            Show(screenPosition, new Vector2(0f, 110f), "x{0}", factor, color, FactorSize);

        void Show(Vector2 screenPosition, Vector2 offset, string format, int value, Color color, float size)
        {
            Prepare();
            var index = _next;
            _next = (_next + 1) % counts.Length;
            _origins[index] = ToArea(screenPosition) + offset;
            _ages[index] = 0f;
            _sizes[index] = size;
            var label = counts[index];
            label.color = Color.Lerp(color, Color.white, 0.45f);
            label.SetText(format, value);
            label.gameObject.SetActive(true);
            label.transform.SetAsLastSibling();
        }

        public void ShowCombo(Vector2 screenPosition, int count) => Banner(screenPosition, "COMBO x{0}", count);

        /// <summary>Báo sang lượt mới, dùng chung chữ lớn với COMBO.</summary>
        public void ShowRound(Vector2 screenPosition, int round) => Banner(screenPosition, "ROUND {0}", round);

        void Banner(Vector2 screenPosition, string format, int value)
        {
            combo.rectTransform.anchoredPosition = ToArea(screenPosition);
            combo.SetText(format, value);
            combo.gameObject.SetActive(true);
            _comboAge = 0f;
        }

        public void Tick(float delta)
        {
            Prepare();
            for (var i = 0; i < counts.Length; i++)
            {
                if (_ages[i] >= CountSeconds) continue;
                _ages[i] += delta;
                var t = Mathf.Clamp01(_ages[i] / CountSeconds);
                var label = counts[i];
                label.rectTransform.anchoredPosition = _origins[i] + new Vector2(0f, 60f + 140f * t);
                // Bật to lúc mới hiện; chữ hệ số bật mạnh hơn.
                var pop = _sizes[i] > 1f ? 1.1f : 0.4f;
                label.rectTransform.localScale = Vector3.one * (_sizes[i] * (1f + pop * Mathf.Max(0f, 0.25f - t) * 4f));
                label.alpha = Mathf.Clamp01((1f - t) * 2.5f);
                if (t >= 1f) label.gameObject.SetActive(false);
            }

            if (_comboAge >= ComboSeconds) return;
            _comboAge += delta;
            var c = Mathf.Clamp01(_comboAge / ComboSeconds);
            combo.rectTransform.localScale = Vector3.one * (1f + Mathf.Max(0f, 0.15f - c) * 3f);
            combo.alpha = Mathf.Clamp01((1f - c) * 2.5f);
            if (c >= 1f) combo.gameObject.SetActive(false);
        }

        public void Clear()
        {
            Prepare();
            for (var i = 0; i < counts.Length; i++)
            {
                _ages[i] = CountSeconds;
                counts[i].gameObject.SetActive(false);
            }
            _comboAge = ComboSeconds;
            combo.gameObject.SetActive(false);
        }

        void Prepare()
        {
            if (_ages != null) return;
            _origins = new Vector2[counts.Length];
            _ages = new float[counts.Length];
            _sizes = new float[counts.Length];
            for (var i = 0; i < _ages.Length; i++) _ages[i] = CountSeconds;
        }

        Vector2 ToArea(Vector2 screen)
        {
            UiHelpers.TryGetPoint((RectTransform)transform, screen, out var point);
            return point;
        }
    }
}
