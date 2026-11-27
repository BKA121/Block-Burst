using BlockBurst.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlockBurst.Game.UI
{
    /// <summary>
    /// Cảnh báo khi vào level khó: viền màn hình và banner level nháy đỏ vài nhịp; sau đó banner giữ màu đỏ,
    /// đầu lâu ở lại góc banner suốt màn. Hình và vị trí đặt sẵn trong scene.
    /// </summary>
    public sealed class DangerAlert : MonoBehaviour
    {
        const float SkullPopSeconds = 0.35f;
        /// <summary>Khung hình khựng lúc nạp scene không được nuốt mất nhịp nháy.</summary>
        const float MaxStep = 0.05f;

        [Tooltip("Viền đỏ phủ cả màn hình, không nhận chạm")]
        [SerializeField] Graphic frame;
        [Tooltip("Banner đỏ phủ lên banner level")]
        [SerializeField] Graphic bannerRed;
        [Tooltip("Đầu lâu gắn trên banner")]
        [SerializeField] RectTransform skull;
        [Tooltip("Chữ trên banner: level khó đổi màu viền và lệch phải nhường chỗ đầu lâu")]
        [SerializeField] TMP_Text label;
        [SerializeField] Material normalText;
        [SerializeField] Material hardText;
        [SerializeField] float hardTextShift = 24f;

        [Header("Level khó")]
        [SerializeField] int hardPulses = 2;
        [SerializeField] float hardSeconds = 1f;
        [Range(0f, 1f)]
        [SerializeField] float hardStrength = 0.7f;

        [Header("Level rất khó")]
        [SerializeField] int veryHardPulses = 3;
        [SerializeField] float veryHardSeconds = 1.5f;
        [Range(0f, 1f)]
        [SerializeField] float veryHardStrength = 1f;

        int _pulses;
        float _seconds;
        float _strength;
        float _time;
        float _skullTime = SkullPopSeconds;
        Vector3 _skullScale = Vector3.one;
        bool _skullScaleKnown;

        /// <param name="difficulty">Độ khó ghi trong level; mức khác thì không cảnh báo.</param>
        public void Show(string difficulty)
        {
            // Nhớ cỡ đặt trong scene trước khi hoạt cảnh thay đổi nó.
            if (!_skullScaleKnown)
            {
                _skullScale = skull.localScale;
                _skullScaleKnown = true;
            }

            var veryHard = difficulty == LevelText.VeryHard;
            var warn = veryHard || difficulty == LevelText.Hard;
            _pulses = veryHard ? veryHardPulses : hardPulses;
            _strength = veryHard ? veryHardStrength : hardStrength;
            _seconds = warn ? (veryHard ? veryHardSeconds : hardSeconds) : 0f;
            _time = 0f;
            _skullTime = warn ? 0f : SkullPopSeconds;

            label.fontSharedMaterial = warn ? hardText : normalText;
            var position = label.rectTransform.anchoredPosition;
            position.x = warn ? hardTextShift : 0f;
            label.rectTransform.anchoredPosition = position;

            skull.gameObject.SetActive(warn);
            skull.localScale = Vector3.zero;
            frame.gameObject.SetActive(warn);
            bannerRed.gameObject.SetActive(warn);
            Paint(0f);
        }

        public void Tick(float delta)
        {
            delta = Mathf.Min(delta, MaxStep);

            if (_skullTime < SkullPopSeconds)
            {
                _skullTime += delta;
                var t = Mathf.Clamp01(_skullTime / SkullPopSeconds);
                // Phóng hơi quá cỡ rồi thu về.
                skull.localScale = _skullScale * (t + Mathf.Sin(t * Mathf.PI) * 0.4f);
            }

            if (_time >= _seconds) return;
            _time += delta;
            if (_time >= _seconds)
            {
                frame.gameObject.SetActive(false);
                // Banner giữ màu đỏ suốt màn.
                SetAlpha(bannerRed, 1f);
                return;
            }
            // Mỗi nhịp sáng lên rồi tắt.
            Paint(Mathf.Abs(Mathf.Sin(_time / _seconds * Mathf.PI * _pulses)));
        }

        void Paint(float wave)
        {
            SetAlpha(frame, wave * _strength);
            SetAlpha(bannerRed, wave);
        }

        static void SetAlpha(Graphic graphic, float alpha)
        {
            var color = graphic.color;
            color.a = alpha;
            graphic.color = color;
        }
    }
}
