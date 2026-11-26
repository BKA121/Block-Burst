using UnityEngine;

namespace BlockBurst.Game.UI
{
    /// <summary>
    /// Bàn tay chỉ vào block cần tap, nhấp nhả liên tục.
    /// Pivot của Rect Transform đặt ở đầu ngón trỏ.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class HandPointer : MonoBehaviour
    {
        float _time;

        public bool IsVisible => gameObject.activeSelf;

        public void Show(Vector2 screenPosition, float delta)
        {
            var hand = (RectTransform)transform;
            if (!UiHelpers.TryGetPoint((RectTransform)hand.parent, screenPosition, out var point)) return;
            gameObject.SetActive(true);
            hand.SetAsLastSibling();
            _time += delta;
            var press = Mathf.Abs(Mathf.Sin(_time * 4f));
            hand.anchoredPosition = point + new Vector2(18f, -24f) * press;
            hand.localScale = Vector3.one * (1f - 0.12f * (1f - press));
        }

        public void Hide()
        {
            _time = 0f;
            gameObject.SetActive(false);
        }
    }
}
