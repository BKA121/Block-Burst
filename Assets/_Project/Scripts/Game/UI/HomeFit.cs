using UnityEngine;

namespace BlockBurst.Game.UI
{
    /// <summary>
    /// Màn Home được xếp trên khung cao <see cref="designHeight"/>. Màn dài hơn thì các nhóm giãn xa nhau;
    /// màn ngắn hơn (máy tính bảng) thì thu nhỏ các nhóm để không đè lên nhau.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class HomeFit : MonoBehaviour
    {
        [SerializeField] float designHeight = 1920f;
        [Tooltip("Mỗi nhóm bám một mép: trên, giữa, dưới")]
        [SerializeField] RectTransform[] groups;

        float _height;

        void Update()
        {
            var height = ((RectTransform)transform).rect.height;
            if (height <= 0f || Mathf.Approximately(height, _height)) return;
            _height = height;
            var scale = Vector3.one * Mathf.Min(1f, height / designHeight);
            for (var i = 0; i < groups.Length; i++) groups[i].localScale = scale;
        }
    }
}
