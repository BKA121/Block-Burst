using BlockBurst.Game.Pooling;
using UnityEngine;

namespace BlockBurst.Game.Views
{
    /// <summary>
    /// Một hộp 3 lỗ và các bóng đang bay vào hoặc nằm trong hộp.
    /// Góc nghiêng, thân, nắp và vị trí lỗ chỉnh trong prefab.
    /// </summary>
    public sealed class BoxView : MonoBehaviour, IPoolable
    {
        public const int Holes = 3;
        const float LidOpenSeconds = 0.25f;
        /// <summary>Bóng bay được chừng này quãng đường thì dừng chờ nếu hộp chưa tới.</summary>
        const float WaitProgress = 0.6f;

        [SerializeField] MeshRenderer _renderer;
        [Tooltip("Nắp; vị trí đặt trong prefab là vị trí đậy")]
        [SerializeField] MeshRenderer _lid;
        [Tooltip("Chỗ của từng quả bóng, từ trái sang phải")]
        [SerializeField] Transform[] _holes;
        [Tooltip("Cỡ bóng khi nằm trong hộp")]
        [SerializeField] float _ballScale = 1.1111f;

        readonly BallView[] _balls = new BallView[Holes];
        readonly Vector3[] _from = new Vector3[Holes];
        readonly Vector3[] _fromScale = new Vector3[Holes];
        readonly float[] _progress = new float[Holes];
        Vector3 _lidHome;
        bool _lidHomeKnown;
        float _lidTime;
        bool _lidOpening;

        public void SetColor(ColorSet set)
        {
            var materials = _renderer.sharedMaterials;
            for (var i = 0; i < materials.Length; i++) materials[i] = i == 0 ? set.boxHoles : set.box;
            _renderer.sharedMaterials = materials;
            _lid.sharedMaterial = set.box;
        }

        /// <summary>Đậy nắp (hộp đang chờ) hoặc để hở (hộp đang hoạt động).</summary>
        public void SetLid(bool covered)
        {
            _lidOpening = false;
            _lid.transform.localPosition = LidHome;
            _lid.gameObject.SetActive(covered);
            _lid.transform.localScale = Vector3.one;
        }

        /// <summary>Hộp lên hàng đầu: nắp bật ra rồi biến mất.</summary>
        public void OpenLid()
        {
            if (!_lid.gameObject.activeSelf) return;
            _lidOpening = true;
            _lidTime = 0f;
        }

        public void TickLid(float delta)
        {
            if (!_lidOpening) return;
            _lidTime += delta;
            var t = _lidTime / LidOpenSeconds;
            if (t >= 1f)
            {
                SetLid(false);
                return;
            }
            // Trong hệ của thân hộp: +y hướng về camera, +z hướng lên màn hình.
            _lid.transform.localPosition = LidHome + new Vector3(0f, 1.2f * t, 0.9f * t);
            var scale = t < 0.35f ? 1f + 0.4f * t : Mathf.Lerp(1.14f, 0f, (t - 0.35f) / 0.65f);
            _lid.transform.localScale = Vector3.one * scale;
        }

        /// <summary>Vị trí đậy của nắp, nhớ lại trước khi hoạt cảnh di chuyển nó.</summary>
        Vector3 LidHome
        {
            get
            {
                if (_lidHomeKnown) return _lidHome;
                _lidHome = _lid.transform.localPosition;
                _lidHomeKnown = true;
                return _lidHome;
            }
        }

        /// <summary>Mọi bóng đã nhận đều đã nằm yên trong hộp.</summary>
        public bool IsSettled
        {
            get
            {
                for (var i = 0; i < Holes; i++)
                    if (_balls[i] != null && _progress[i] < 1f) return false;
                return true;
            }
        }

        public void Receive(BallView ball, int hole)
        {
            _balls[hole] = ball;
            _from[hole] = ball.transform.position;
            _fromScale[hole] = ball.transform.localScale;
            _progress[hole] = 0f;
        }

        /// <param name="front">Vị trí hàng đầu của cột, nơi bóng bay tới.</param>
        /// <param name="arrived">Hộp đã đứng ở hàng đầu. Chưa thì bóng chờ lơ lửng phía trên hàng đầu.</param>
        public void TickBalls(float delta, float flySeconds, System.Action landed, Vector3 front, bool arrived)
        {
            for (var i = 0; i < Holes; i++)
            {
                var ball = _balls[i];
                if (ball == null) continue;
                // Khoảng cách ngang giữa các lỗ co giãn theo hộp; hộp nghiêng thì lỗ nghiêng theo.
                var hole = Vector3.Scale(_holes[i].localPosition, new Vector3(transform.localScale.x, 1f, 1f));
                var target = (arrived ? transform.position : front) + transform.rotation * hole;
                if (_progress[i] < 1f)
                {
                    var limit = arrived ? 1f : Mathf.Max(_progress[i], WaitProgress);
                    _progress[i] = Mathf.Min(limit, _progress[i] + delta / flySeconds);
                    var t = _progress[i];
                    var eased = t * t * (3f - 2f * t);
                    var arc = new Vector3(0f, 0f, -1.2f) * Mathf.Sin(t * Mathf.PI);
                    ball.transform.position = Vector3.Lerp(_from[i], target, eased) + arc;
                    if (_progress[i] >= 1f) landed?.Invoke();
                }
                else ball.transform.position = target;
                // Bóng thu nhỏ dần khi bay và vừa hộp đúng lúc chạm lỗ.
                var flown = Mathf.SmoothStep(0f, 1f, _progress[i]);
                ball.transform.localScale = Vector3.Lerp(_fromScale[i], transform.localScale * _ballScale, flown);
            }
        }

        public void ReleaseBalls(ObjectPool<BallView> pool)
        {
            for (var i = 0; i < Holes; i++)
            {
                if (_balls[i] == null) continue;
                _balls[i].transform.localScale = Vector3.one;
                pool.Release(_balls[i]);
                _balls[i] = null;
            }
        }

        public void OnTakenFromPool()
        {
            transform.localScale = Vector3.one;
            for (var i = 0; i < Holes; i++) _balls[i] = null;
            SetLid(false);
        }

        public void OnReturnedToPool()
        {
        }
    }
}
