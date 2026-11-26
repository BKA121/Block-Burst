using System;
using BlockBurst.Game.Pooling;
using NUnit.Framework;

namespace BlockBurst.Tests
{
    public sealed class ObjectPoolTests
    {
        sealed class Item : IPoolable
        {
            public bool Active;
            public int Taken;
            public int Returned;
            public void OnTakenFromPool() => Taken++;
            public void OnReturnedToPool() => Returned++;
        }

        static ObjectPool<Item> CreatePool(int prewarm) =>
            new ObjectPool<Item>("test", prewarm, () => new Item(),
                item => item.Active = true, item => item.Active = false);

        [SetUp]
        public void ResetStats() => PoolStats.Reset();

        [Test]
        public void Prewarm_CreatesAllItemsInactive()
        {
            var pool = CreatePool(10);

            Assert.AreEqual(10, pool.CreatedCount);
            Assert.AreEqual(0, pool.ActiveCount);
            Assert.AreEqual(0, pool.ExpandedCount);
        }

        [Test]
        public void GetAndRelease_ReusesItemsWithoutCreating()
        {
            var pool = CreatePool(3);

            for (var i = 0; i < 100; i++) pool.Release(pool.Get());

            Assert.AreEqual(3, pool.CreatedCount);
            Assert.AreEqual(0, pool.ExpandedCount);
        }

        [Test]
        public void Get_ActivatesAndNotifiesItem()
        {
            var pool = CreatePool(1);

            var item = pool.Get();

            Assert.IsTrue(item.Active);
            Assert.AreEqual(1, item.Taken);
            pool.Release(item);
            Assert.IsFalse(item.Active);
            Assert.AreEqual(1, item.Returned);
        }

        [Test]
        public void Get_BeyondPrewarm_CountsExpansion()
        {
            var pool = CreatePool(2);

            pool.Get();
            pool.Get();
            pool.Get();

            Assert.AreEqual(1, pool.ExpandedCount);
            Assert.AreEqual(1, PoolStats.TotalExpansions);
        }

        [Test]
        public void ReleaseAll_ReturnsEveryActiveItem()
        {
            var pool = CreatePool(4);
            var first = pool.Get();
            var second = pool.Get();

            pool.ReleaseAll();

            Assert.AreEqual(0, pool.ActiveCount);
            Assert.IsFalse(first.Active);
            Assert.IsFalse(second.Active);
        }

        [Test]
        public void Release_Twice_Throws()
        {
            var pool = CreatePool(1);
            var item = pool.Get();
            pool.Release(item);

            Assert.Throws<InvalidOperationException>(() => pool.Release(item));
        }

        [Test]
        public void Release_ForeignItem_Throws()
        {
            var pool = CreatePool(1);

            Assert.Throws<InvalidOperationException>(() => pool.Release(new Item()));
        }
    }
}
