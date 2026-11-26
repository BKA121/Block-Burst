using BlockBurst.Game.Pooling;
using UnityEngine;

namespace BlockBurst.Game.Views
{
    /// <summary>
    /// Một quả bóng lấy từ pool. Khi đang rơi trong phễu thì vật lý điều khiển;
    /// trên băng và trong hộp thì code điều khiển. Trọng lực, độ nảy chỉnh trong prefab.
    /// </summary>
    public sealed class BallView : MonoBehaviour, IPoolable
    {
        [SerializeField] MeshRenderer _renderer;
        [SerializeField] Rigidbody2D _body;

        CircleCollider2D _circle;

        public Material Material
        {
            set => _renderer.sharedMaterial = value;
        }

        public bool Visible
        {
            set => _renderer.enabled = value;
        }

        /// <summary>Cỡ so với prefab; vùng va chạm to nhỏ theo.</summary>
        public float Scale
        {
            get => transform.localScale.x;
            set => transform.localScale = Vector3.one * value;
        }

        /// <summary>Bán kính va chạm hiện tại trong màn chơi.</summary>
        public float Radius
        {
            get
            {
                if (_circle == null) _circle = GetComponent<CircleCollider2D>();
                return _circle.radius * transform.localScale.x;
            }
        }

        public bool IsFalling => _body.simulated;

        /// <summary>Khối lượng khi cần ép quả bóng len qua chỗ kẹt; bình thường là 1.</summary>
        public float Mass
        {
            set => _body.mass = value;
        }

        public Vector2 Velocity
        {
            get => _body.velocity;
            set => _body.velocity = value;
        }

        /// <summary>Thả quả bóng từ vị trí này, giao cho vật lý.</summary>
        public void Drop(Vector3 position, Vector2 velocity)
        {
            transform.localPosition = position;
            _body.mass = 1f;
            _body.simulated = true;
            _body.velocity = velocity;
        }

        /// <summary>Lấy quả bóng ra khỏi vật lý.</summary>
        public void Hold() => _body.simulated = false;

        /// <summary>Đánh thức quả bóng đang nằm yên khi đống bóng bên dưới vừa đổi.</summary>
        public void Wake()
        {
            if (_body.simulated) _body.WakeUp();
        }

        public void OnTakenFromPool()
        {
            Hold();
            _body.mass = 1f;
            Scale = 1f;
        }

        public void OnReturnedToPool() => Hold();
    }
}
