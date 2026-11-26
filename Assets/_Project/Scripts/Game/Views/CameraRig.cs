using UnityEngine;

namespace BlockBurst.Game.Views
{
    /// <summary>
    /// Camera đặt tay như bình thường bằng Transform và Field of View, theo khung hình thiết kế.
    /// Component này không sửa các giá trị đó: chỉ nới hoặc thu vùng nhìn khi màn hình khác tỉ lệ, và rung màn.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        const float ShakeFade = 0.7f;

        [Tooltip("Khung hình chọn ở Game view khi đặt camera. Ở khung này camera hiện đúng như bạn chỉnh")]
        [SerializeField] Vector2 designResolution = new Vector2(1080f, 2400f);
        [Tooltip("Màn rộng hơn khung thiết kế vẫn thấy ít nhất chừng này chiều cao")]
        [Range(0.5f, 1f)]
        [SerializeField] float minHeightKept = 0.833f;

        Camera _camera;
        Vector3 _shakeOffset;
        float _shake;

        public Camera Camera => _camera != null ? _camera : _camera = GetComponent<Camera>();

        public void Shake(float amount) => _shake = Mathf.Max(_shake, amount);

        /// <summary>
        /// Giữ bề ngang và mép dưới của khung thiết kế trên màn hình hiện tại:
        /// màn cao hơn thì thấy thêm phía trên.
        /// </summary>
        public void Apply()
        {
            var view = Camera;
            var aspect = Mathf.Max(0.1f, view.aspect);
            var ratio = designResolution.x / designResolution.y / aspect;
            if (Mathf.Abs(ratio - 1f) < 0.001f)
            {
                view.ResetProjectionMatrix();
                return;
            }

            var near = view.nearClipPlane;
            var designHalf = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) * near;
            var half = designHalf * Mathf.Max(ratio, minHeightKept);
            var width = half * aspect;
            view.projectionMatrix = Matrix4x4.Frustum(-width, width, -designHalf, 2f * half - designHalf,
                near, view.farClipPlane);
        }

        void OnEnable() => Apply();

        void OnDisable()
        {
            MoveShake(Vector3.zero);
            Camera.ResetProjectionMatrix();
        }

        void LateUpdate()
        {
            Apply();
            if (!Application.isPlaying) return;

            var offset = Vector3.zero;
            if (_shake > 0f)
            {
                var random = Random.insideUnitCircle * _shake;
                offset = transform.right * random.x + transform.up * random.y;
                _shake = Mathf.Max(0f, _shake - ShakeFade * Time.deltaTime);
            }
            MoveShake(offset);
        }

        /// <summary>Chỉ cộng trừ phần rung, nên vị trí bạn đặt luôn được giữ.</summary>
        void MoveShake(Vector3 offset)
        {
            if (offset == _shakeOffset) return;
            transform.position += offset - _shakeOffset;
            _shakeOffset = offset;
        }
    }
}
