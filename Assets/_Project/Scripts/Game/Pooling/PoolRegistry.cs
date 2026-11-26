using System.Collections.Generic;
using UnityEngine;

namespace BlockBurst.Game.Pooling
{
    /// <summary>Giữ mọi pool của một màn chơi.</summary>
    public sealed class PoolRegistry
    {
        readonly List<IPool> _pools = new List<IPool>();

        public IReadOnlyList<IPool> Pools => _pools;

        public ObjectPool<T> CreateComponentPool<T>(string name, T template, int prewarm, Transform parent)
            where T : Component
        {
            var pool = new ObjectPool<T>(
                name,
                prewarm,
                () =>
                {
                    var instance = Object.Instantiate(template, parent);
                    instance.gameObject.SetActive(false);
                    return instance;
                },
                item => item.gameObject.SetActive(true),
                item => item.gameObject.SetActive(false),
                item =>
                {
                    if (item != null) Object.Destroy(item.gameObject);
                });
            _pools.Add(pool);
            return pool;
        }

        public void ReleaseAll()
        {
            for (var i = 0; i < _pools.Count; i++) _pools[i].ReleaseAll();
        }

        public void Clear()
        {
            for (var i = 0; i < _pools.Count; i++) _pools[i].Clear();
            _pools.Clear();
        }
    }
}
