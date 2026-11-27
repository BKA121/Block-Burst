using UnityEngine;
using UnityEngine.UI;

namespace BlockBurst.Game.UI
{
    /// <summary>
    /// Pháo hoa trên UI, nổ dọc hai cạnh bên của bảng thắng: vệt sáng bay lên, chớp sáng rồi tia tỏa tròn.
    /// Mọi hạt là ảnh đặt sẵn trong prefab và dùng lại; hết hạt rảnh thì bỏ bớt, không tạo thêm.
    /// </summary>
    public sealed class Fireworks : MonoBehaviour
    {
        enum Kind : byte
        {
            None,
            /// <summary>Vệt bay lên trước khi nổ.</summary>
            Rocket,
            Flash,
            Spark
        }

        struct Particle
        {
            public Kind Kind;
            public float Age;
            public float Life;
            public Vector2 Position;
            /// <summary>Vận tốc của tia; với vệt bay lên là điểm sẽ nổ.</summary>
            public Vector2 Motion;
            public float Size;
            public float Spin;
            public Color Color;
        }

        /// <summary>Tia chậm dần: càng lớn càng khựng sớm.</summary>
        const float Drag = 3.6f;
        const float MaxStep = 0.05f;

        [Tooltip("Các hạt đặt sẵn")]
        [SerializeField] Image[] images;
        [SerializeField] Sprite star;
        [SerializeField] Sprite dot;
        [SerializeField] Sprite glow;
        [SerializeField] Color[] colors;

        [Header("Vị trí, tính từ tâm màn hình")]
        [Tooltip("Hai cạnh bên cách tâm chừng này")]
        [SerializeField] float sideX = 440f;
        [SerializeField] float sideJitter = 60f;
        [SerializeField] float lowest = -330f;
        [SerializeField] float highest = 370f;

        [Header("Một quả pháo")]
        [SerializeField] int sparks = 26;
        [SerializeField] float radius = 240f;
        [SerializeField] float sparkSize = 40f;
        [SerializeField] float sparkLife = 0.95f;
        [SerializeField] float gravity = 280f;
        [SerializeField] float riseSeconds = 0.26f;
        [SerializeField] float riseDistance = 280f;

        [Header("Nhịp nổ")]
        [Tooltip("Đoạn đầu nổ dồn dập trong chừng này giây")]
        [SerializeField] float openingSeconds = 2.5f;
        [SerializeField] float openingInterval = 0.3f;
        [SerializeField] float laterInterval = 1.5f;

        Particle[] _particles;
        bool _playing;
        float _time;
        float _next;
        bool _leftSide;

        public void Play()
        {
            Stop();
            _playing = true;
            _time = 0f;
            // Mở màn bằng hai quả ở hai bên cùng lúc.
            Launch(true);
            Launch(false);
            _next = openingInterval;
            _leftSide = true;
        }

        public void Stop()
        {
            if (_particles == null) _particles = new Particle[images.Length];
            _playing = false;
            for (var i = 0; i < images.Length; i++)
            {
                _particles[i].Kind = Kind.None;
                images[i].enabled = false;
            }
        }

        public void Tick(float delta)
        {
            if (!_playing) return;
            delta = Mathf.Min(delta, MaxStep);
            _time += delta;
            if (_time >= _next)
            {
                Launch(_leftSide);
                _leftSide = !_leftSide;
                _next += _time < openingSeconds ? openingInterval : laterInterval;
            }

            for (var i = 0; i < _particles.Length; i++)
                if (_particles[i].Kind != Kind.None) Step(i, delta);
        }

        void Launch(bool left)
        {
            var x = (left ? -sideX : sideX) + Random.Range(-sideJitter, sideJitter);
            var target = new Vector2(x, Random.Range(lowest, highest));
            Spawn(new Particle
            {
                Kind = Kind.Rocket, Life = riseSeconds, Position = target + Vector2.down * riseDistance,
                Motion = target, Size = sparkSize, Color = PickColor()
            }, dot);
        }

        void Explode(Vector2 center, Color color)
        {
            Spawn(new Particle
            {
                Kind = Kind.Flash, Life = 0.32f, Position = center, Size = radius * 1.7f,
                Color = Color.Lerp(color, Color.white, 0.4f)
            }, glow);

            var second = PickColor();
            for (var i = 0; i < sparks; i++)
            {
                // Chia đều theo vòng tròn rồi xê dịch; xen kẽ vòng ngoài và vòng trong.
                var angle = (i + Random.Range(-0.35f, 0.35f)) / sparks * Mathf.PI * 2f;
                var outer = i % 3 != 0;
                var reach = radius * (outer ? Random.Range(0.8f, 1.05f) : Random.Range(0.35f, 0.65f));
                var starry = i % 2 == 0;
                Spawn(new Particle
                {
                    Kind = Kind.Spark, Life = sparkLife * Random.Range(0.75f, 1.15f), Position = center,
                    Motion = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (reach * Drag),
                    Size = sparkSize * (starry ? Random.Range(0.9f, 1.3f) : Random.Range(0.45f, 0.7f)),
                    Spin = starry ? Random.Range(-220f, 220f) : 0f,
                    Color = outer ? color : Color.Lerp(second, Color.white, 0.5f)
                }, starry ? star : dot);
            }
        }

        void Spawn(Particle particle, Sprite sprite)
        {
            for (var i = 0; i < _particles.Length; i++)
            {
                if (_particles[i].Kind != Kind.None) continue;
                _particles[i] = particle;
                var image = images[i];
                image.sprite = sprite;
                image.rectTransform.localRotation = Quaternion.identity;
                image.enabled = true;
                Draw(i, particle.Position, new Vector2(particle.Size, particle.Size), particle.Color, 0f);
                return;
            }
        }

        void Step(int index, float delta)
        {
            var p = _particles[index];
            p.Age += delta;
            var t = Mathf.Clamp01(p.Age / p.Life);

            if (p.Kind == Kind.Rocket)
            {
                var eased = 1f - (1f - t) * (1f - t);
                var from = p.Motion + Vector2.down * riseDistance;
                var position = Vector2.Lerp(from, p.Motion, eased);
                // Vệt dài lúc bay nhanh, ngắn lại khi sắp tới đỉnh.
                Draw(index, position, new Vector2(p.Size * 0.4f, p.Size * (0.7f + 2.6f * (1f - t))), p.Color, 0f);
                _particles[index] = p;
                if (t < 1f) return;
                Free(index);
                Explode(p.Motion, p.Color);
                return;
            }

            if (t >= 1f)
            {
                Free(index);
                return;
            }

            if (p.Kind == Kind.Flash)
            {
                var size = p.Size * (0.35f + 0.65f * Mathf.Sqrt(t));
                Draw(index, p.Position, new Vector2(size, size), Fade(p.Color, 0.9f * (1f - t)), 0f);
            }
            else
            {
                p.Motion *= Mathf.Exp(-Drag * delta);
                p.Position += p.Motion * delta;
                p.Position.y -= gravity * p.Age * delta;
                var size = p.Size * (1f - 0.55f * t);
                // Gần tắt thì lấp lánh.
                var flicker = t > 0.6f ? 0.7f + 0.3f * Mathf.Sin(p.Age * 40f + index) : 1f;
                Draw(index, p.Position, new Vector2(size, size), Fade(p.Color, (1f - t * t) * flicker),
                    p.Spin * p.Age);
            }
            _particles[index] = p;
        }

        void Draw(int index, Vector2 position, Vector2 size, Color color, float angle)
        {
            var image = images[index];
            var rect = image.rectTransform;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
            image.color = color;
        }

        void Free(int index)
        {
            _particles[index].Kind = Kind.None;
            images[index].enabled = false;
        }

        Color PickColor() => colors[Random.Range(0, colors.Length)];

        static Color Fade(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
