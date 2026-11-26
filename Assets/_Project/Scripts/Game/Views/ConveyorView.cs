using BlockBurst.Core;
using UnityEngine;

namespace BlockBurst.Game.Views
{
    /// <summary>
    /// Băng chuyền. Các chỗ chạy vòng qua đúng những vị trí và góc đã đặt trong scene,
    /// nên băng nghiêng hay uốn thế nào chỉ cần đặt các chỗ lên mặt băng. Đổi đỏ khi gần đầy.
    /// </summary>
    public sealed class ConveyorView : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [Tooltip("Mặt băng, đổi màu khi gần đầy")]
        [SerializeField] MeshRenderer track;
        [Tooltip("Các chỗ trên băng theo thứ tự chạy. Vị trí đặt trong scene chính là đường chạy")]
        [SerializeField] Transform[] slots;
        [Tooltip("Vị trí quả bóng so với chỗ chứa nó, theo trục của Conveyor (z âm là gần camera hơn)")]
        [SerializeField] Vector3 ballOffset = new Vector3(0f, 0.12f, -0.33f);
        [Tooltip("Số bóng trên băng bắt đầu đổi đỏ")]
        [SerializeField] int warningCount = 20;
        [SerializeField] Color warningColor = new Color(1f, 0.2f, 0.22f);

        Vector3[] _points;
        Quaternion[] _rotations;
        Material _track;
        Color _trackColor;
        float _alert;
        float _time;

        public void Initialize(SimConfig config)
        {
            if (slots.Length != config.BeltSlots)
                Debug.LogError("Băng chuyền cần đúng " + config.BeltSlots + " chỗ, đang có " + slots.Length + ".", this);

            // Nhớ đường chạy trước khi bắt đầu di chuyển các chỗ.
            _points = new Vector3[slots.Length];
            _rotations = new Quaternion[slots.Length];
            for (var i = 0; i < slots.Length; i++)
            {
                _points[i] = slots[i].position;
                _rotations[i] = slots[i].rotation;
            }

            // Bản sao riêng để đổi màu cảnh báo mà không sửa material gốc.
            _track = new Material(track.sharedMaterial);
            _trackColor = _track.GetColor(BaseColor);
            track.sharedMaterial = _track;
            _alert = 0f;
            _time = 0f;
            Tick(0f, 0f, 0);
        }

        /// <summary>Vị trí quả bóng nằm ở một chỗ trên băng; chỗ được phép lẻ.</summary>
        public Vector3 BallPosition(float slot)
        {
            Pose(slot, out var position, out _);
            // Không phụ thuộc góc xoay của từng chỗ: xoay chỗ không làm bóng lệch.
            return position + transform.rotation * ballOffset;
        }

        public void Tick(float delta, float progress, int ballCount)
        {
            for (var i = 0; i < slots.Length; i++)
            {
                Pose(i + progress, out var position, out var rotation);
                slots[i].SetPositionAndRotation(position, rotation);
            }

            _time += delta;
            var target = ballCount >= warningCount ? 1f : 0f;
            _alert = Mathf.MoveTowards(_alert, target, delta * 4f);
            var pulse = _alert * (0.65f + 0.35f * Mathf.Sin(_time * 9f));
            _track.SetColor(BaseColor, Color.Lerp(_trackColor, warningColor, pulse));
        }

        /// <summary>Điểm trên đường chạy: đi qua từng vị trí đã đặt, uốn mượt ở hai đầu băng.</summary>
        void Pose(float slot, out Vector3 position, out Quaternion rotation)
        {
            var count = _points.Length;
            var wrapped = Mathf.Repeat(slot, count);
            var index = (int)wrapped;
            var t = wrapped - index;
            index %= count;
            var next = (index + 1) % count;

            var a = _points[(index + count - 1) % count];
            var b = _points[index];
            var c = _points[next];
            var d = _points[(index + 2) % count];
            // Đường cong Catmull-Rom.
            position = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t)
                               + (3f * b - a - 3f * c + d) * (t * t * t));
            rotation = Quaternion.Slerp(_rotations[index], _rotations[next], t);
        }

        void OnDestroy()
        {
            if (_track != null) Destroy(_track);
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            if (slots == null || Application.isPlaying) return;
            // Chỗ bóng sẽ nằm; chỗ thu bóng của mỗi cột màu đỏ.
            var config = new SimConfig();
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                Gizmos.color = System.Array.IndexOf(config.PickSlots, i) >= 0 ? Color.red : Color.cyan;
                Gizmos.DrawWireSphere(slots[i].position + transform.rotation * ballOffset, 0.15f);
            }
        }
#endif
    }
}
