using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Driftlight.Tests
{
    public class ObjectPoolTests
    {
        readonly List<GameObject> _created = new();

        ObjectPool<Transform> MakePool(int capacity) =>
            new(capacity, () =>
            {
                var go = new GameObject("pooled");
                _created.Add(go);
                return go.transform;
            });

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _created) Object.DestroyImmediate(go);
            _created.Clear();
        }

        [Test]
        public void CreatesEverythingUpFrontAndInactive()
        {
            MakePool(5);
            Assert.AreEqual(5, _created.Count);
            Assert.IsTrue(_created.TrueForAll(go => !go.activeSelf));
        }

        [Test]
        public void GetActivatesAndTracks()
        {
            var pool = MakePool(2);
            var item = pool.Get();
            Assert.IsTrue(item.gameObject.activeSelf);
            Assert.AreEqual(1, pool.Active.Count);
        }

        [Test]
        public void ReturnsNullWhenExhaustedInsteadOfAllocating()
        {
            var pool = MakePool(2);
            pool.Get();
            pool.Get();
            Assert.IsNull(pool.Get());
            Assert.AreEqual(2, _created.Count);
        }

        [Test]
        public void ReleasedItemsAreReused()
        {
            var pool = MakePool(1);
            var first = pool.Get();
            pool.Release(first);
            Assert.IsFalse(first.gameObject.activeSelf);
            Assert.AreSame(first, pool.Get());
        }

        [Test]
        public void ReleaseAllEmptiesActiveList()
        {
            var pool = MakePool(3);
            pool.Get();
            pool.Get();
            pool.ReleaseAll();
            Assert.AreEqual(0, pool.Active.Count);
            Assert.IsNotNull(pool.Get());
        }

        [Test]
        public void ReleasingAnItemTwiceIsHarmless()
        {
            var pool = MakePool(2);
            var item = pool.Get();
            pool.Release(item);
            pool.Release(item);
            pool.Get();
            pool.Get();
            Assert.IsNull(pool.Get()); // a double release must not create a phantom third slot
        }
    }
}
