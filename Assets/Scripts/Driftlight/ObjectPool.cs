using System;
using System.Collections.Generic;
using UnityEngine;

namespace Driftlight
{
    /// <summary>
    /// Fixed-capacity pool. Everything is created up front, so nothing is
    /// instantiated or garbage collected while the game is running: on WebGL a
    /// GC spike is a visible hitch.
    /// </summary>
    public sealed class ObjectPool<T> where T : Component
    {
        readonly Stack<T> _free;
        readonly List<T> _active;

        public IReadOnlyList<T> Active => _active;

        public ObjectPool(int capacity, Func<T> factory)
        {
            _free = new Stack<T>(capacity);
            _active = new List<T>(capacity);
            for (int i = 0; i < capacity; i++)
            {
                var item = factory();
                item.gameObject.SetActive(false);
                _free.Push(item);
            }
        }

        /// <summary>Returns null when exhausted: callers skip the spawn rather than allocate.</summary>
        public T Get()
        {
            if (_free.Count == 0) return null;
            var item = _free.Pop();
            item.gameObject.SetActive(true);
            _active.Add(item);
            return item;
        }

        public void Release(T item)
        {
            // Swap-remove: order doesn't matter and this keeps release O(1).
            int i = _active.IndexOf(item);
            if (i < 0) return;
            _active[i] = _active[_active.Count - 1];
            _active.RemoveAt(_active.Count - 1);
            item.gameObject.SetActive(false);
            _free.Push(item);
        }

        public void ReleaseAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--) Release(_active[i]);
        }
    }
}
