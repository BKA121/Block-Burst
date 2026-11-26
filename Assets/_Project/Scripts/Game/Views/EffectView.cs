using BlockBurst.Game.Pooling;
using UnityEngine;

namespace BlockBurst.Game.Views
{
    /// <summary>Một hiệu ứng hạt lấy từ pool, tự báo xong sau một khoảng thời gian.</summary>
    public sealed class EffectView : MonoBehaviour, IPoolable
    {
        [Tooltip("Mọi hệ hạt của hiệu ứng")]
        [SerializeField] ParticleSystem[] _systems;
        [Tooltip("Sau bấy nhiêu giây thì trả về pool")]
        [SerializeField] float _seconds;

        float _remaining;
        Vector3 _baseScale;
        /// <summary>Các hệ hạt dạng khối (mảnh vụn), tìm một lần.</summary>
        System.Collections.Generic.List<ParticleSystemRenderer> _chunks;

        public bool IsDone => _remaining <= 0f;

        /// <param name="chunkMaterial">Material cho mảnh vụn dạng khối; để trống thì giữ material trong prefab.</param>
        public void Play(Vector3 position, Color tint, float scale = 1f, Material chunkMaterial = null)
        {
            if (chunkMaterial != null) PaintChunks(chunkMaterial);
            // Nhớ cỡ đặt trong prefab trước lần phóng đầu tiên.
            if (_baseScale == Vector3.zero) _baseScale = transform.localScale;
            transform.localScale = _baseScale * scale;
            transform.localPosition = position;
            _remaining = _seconds;
            for (var i = 0; i < _systems.Length; i++)
            {
                var main = _systems[i].main;
                main.startColor = tint;
                _systems[i].Clear(false);
                _systems[i].Play(false);
            }
        }

        public void Tick(float delta) => _remaining -= delta;

        // Mảnh vụn dạng khối lấy màu từ material, không theo màu của hạt.
        void PaintChunks(Material material)
        {
            if (_chunks == null)
            {
                _chunks = new System.Collections.Generic.List<ParticleSystemRenderer>();
                for (var i = 0; i < _systems.Length; i++)
                {
                    var renderer = _systems[i].GetComponent<ParticleSystemRenderer>();
                    if (renderer != null && renderer.renderMode == ParticleSystemRenderMode.Mesh) _chunks.Add(renderer);
                }
            }
            for (var i = 0; i < _chunks.Count; i++) _chunks[i].sharedMaterial = material;
        }

        public void OnTakenFromPool()
        {
        }

        public void OnReturnedToPool()
        {
            for (var i = 0; i < _systems.Length; i++)
                _systems[i].Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
