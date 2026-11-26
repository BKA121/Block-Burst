using System;
using System.Collections.Generic;

namespace BlockBurst.Game.Pooling
{
    /// <summary>
    /// Pool dựa trên UnityEngine.Pool: tạo sẵn khi khởi tạo, biết đối tượng nào đang dùng
    /// để trả về hàng loạt khi Restart hoặc chuyển lượt.
    /// </summary>
    public sealed class ObjectPool<T> : IPool where T : class
    {
        readonly UnityEngine.Pool.ObjectPool<T> _pool;
        readonly HashSet<T> _active = new HashSet<T>();
        readonly List<T> _buffer;
        readonly Func<T> _create;
        readonly Action<T> _onGet;
        readonly Action<T> _onRelease;
        bool _prewarmed;

        public string Name { get; }
        public int ActiveCount => _active.Count;
        public int CreatedCount { get; private set; }
        public int ExpandedCount { get; private set; }

        public ObjectPool(string name, int prewarm, Func<T> create,
            Action<T> onGet = null, Action<T> onRelease = null, Action<T> onDestroy = null)
        {
            if (prewarm < 0) throw new ArgumentOutOfRangeException(nameof(prewarm));
            Name = name;
            _create = create ?? throw new ArgumentNullException(nameof(create));
            _onGet = onGet;
            _onRelease = onRelease;
            _buffer = new List<T>(prewarm);
            _pool = new UnityEngine.Pool.ObjectPool<T>(CreateItem, null, null, onDestroy,
                false, Math.Max(1, prewarm), int.MaxValue);
            Prewarm(prewarm);
        }

        public T Get()
        {
            var item = _pool.Get();
            _active.Add(item);
            _onGet?.Invoke(item);
            (item as IPoolable)?.OnTakenFromPool();
            return item;
        }

        public void Release(T item)
        {
            if (!_active.Remove(item))
                throw new InvalidOperationException(
                    "Pool '" + Name + "': đối tượng đã được trả về hoặc không thuộc pool này.");
            (item as IPoolable)?.OnReturnedToPool();
            _onRelease?.Invoke(item);
            _pool.Release(item);
        }

        public void ReleaseAll()
        {
            _buffer.Clear();
            foreach (var item in _active) _buffer.Add(item);
            for (var i = 0; i < _buffer.Count; i++) Release(_buffer[i]);
            _buffer.Clear();
        }

        public void Clear()
        {
            ReleaseAll();
            _pool.Clear();
        }

        T CreateItem()
        {
            CreatedCount++;
            if (_prewarmed)
            {
                ExpandedCount++;
                PoolStats.TotalExpansions++;
#if BB_TEST_MODE
                if (ExpandedCount == 1)
                    UnityEngine.Debug.LogWarning("Pool '" + Name + "' phải tạo thêm đối tượng khi đang chơi.");
#endif
            }
            return _create();
        }

        void Prewarm(int count)
        {
            for (var i = 0; i < count; i++) _buffer.Add(_pool.Get());
            // Thêm rồi xóa để HashSet cấp phát đủ chỗ ngay từ đầu.
            foreach (var item in _buffer) _active.Add(item);
            foreach (var item in _buffer)
            {
                _active.Remove(item);
                _onRelease?.Invoke(item);
                _pool.Release(item);
            }
            _buffer.Clear();
            _prewarmed = true;
        }
    }
}
