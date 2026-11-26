using UnityEngine;

namespace BlockBurst.Game.UI
{
    /// <summary>Khung popup: nền mờ chặn chạm và bảng giữa màn hình. Lưu ở trạng thái ẩn.</summary>
    public abstract class Popup : MonoBehaviour
    {
        const float OpenSeconds = 0.18f;

        [Tooltip("Bảng phóng to khi mở")]
        [SerializeField] RectTransform panel;

        float _time;

        public bool IsOpen => gameObject.activeSelf;

        public virtual void Show()
        {
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            panel.localScale = Vector3.one * 0.7f;
            _time = 0f;
        }

        public virtual void Hide() => gameObject.SetActive(false);

        public virtual void Tick(float delta)
        {
            if (!IsOpen || _time >= OpenSeconds) return;
            _time += delta;
            var t = Mathf.Clamp01(_time / OpenSeconds);
            // Phóng to hơi quá rồi thu lại.
            var scale = Mathf.Lerp(0.7f, 1f, t) + Mathf.Sin(t * Mathf.PI) * 0.06f;
            panel.localScale = Vector3.one * scale;
        }
    }
}
