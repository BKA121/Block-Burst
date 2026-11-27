using UnityEngine;
using UnityEngine.UI;

namespace BlockBurst.Game.UI
{
    /// <summary>
    /// Chuyển động trang trí của màn Home: block và bóng trôi nhẹ, tia sáng và vòng quanh mốc xoay,
    /// đốm sáng nhấp nháy. Mọi hình đặt sẵn trong scene.
    /// </summary>
    public sealed class HomeDecor : MonoBehaviour
    {
        [Header("Trôi nhẹ")]
        [SerializeField] RectTransform[] floating;
        [Tooltip("Biên độ lên xuống")]
        [SerializeField] float floatHeight = 14f;
        [Tooltip("Nghiêng qua lại, tính bằng độ")]
        [SerializeField] float floatTilt = 4f;
        [SerializeField] float floatSpeed = 1.3f;

        [Header("Xoay")]
        [SerializeField] RectTransform rays;
        [SerializeField] float raysSpeed = 6f;
        [SerializeField] RectTransform ring;
        [SerializeField] float ringSpeed = -25f;

        [Header("Nhấp nháy")]
        [SerializeField] Graphic[] sparks;
        [SerializeField] float sparkSpeed = 2.4f;

        Vector2[] _homes;
        float[] _angles;
        float _time;

        void Start()
        {
            _homes = new Vector2[floating.Length];
            _angles = new float[floating.Length];
            for (var i = 0; i < floating.Length; i++)
            {
                _homes[i] = floating[i].anchoredPosition;
                _angles[i] = floating[i].localEulerAngles.z;
            }
        }

        void Update()
        {
            var delta = Time.unscaledDeltaTime;
            _time += delta;

            for (var i = 0; i < floating.Length; i++)
            {
                // Mỗi vật lệch pha để không nhấp nhô cùng nhịp.
                var phase = _time * floatSpeed * (0.8f + 0.07f * (i % 6)) + i * 1.7f;
                floating[i].anchoredPosition = _homes[i] + new Vector2(0f, Mathf.Sin(phase) * floatHeight);
                floating[i].localRotation = Quaternion.Euler(0f, 0f, _angles[i] + Mathf.Sin(phase * 0.7f) * floatTilt);
            }

            rays.Rotate(0f, 0f, raysSpeed * delta);
            ring.Rotate(0f, 0f, ringSpeed * delta);

            for (var i = 0; i < sparks.Length; i++)
            {
                var wave = 0.5f + 0.5f * Mathf.Sin(_time * sparkSpeed + i * 2.3f);
                sparks[i].rectTransform.localScale = Vector3.one * (0.45f + 0.65f * wave);
                var color = sparks[i].color;
                color.a = 0.25f + 0.75f * wave;
                sparks[i].color = color;
            }
        }
    }
}
