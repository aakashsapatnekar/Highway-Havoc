using System;
using System.Collections.Generic;
using UnityEngine;

namespace HighwayHavoc.Traffic
{
    /// <summary>
    /// Minimal generic object pool. Fills the "TrafficPool" role from the
    /// Feature 004 spec, but generic so the obstacle system reuses it instead
    /// of duplicating pooling logic (MDD: avoid duplicated logic).
    ///
    /// - Prewarmed: every instance is created ONCE via the factory at startup.
    /// - Get() activates a pooled instance; Release() deactivates and returns it.
    /// - If the pool runs dry, Get() returns null and the caller simply skips
    ///   this spawn — never Instantiate() mid-game (Feature 004 rule). A
    ///   warning is logged once so pool sizes can be tuned in the Inspector.
    /// </summary>
    public class SimplePool<T> where T : Component
    {
        private readonly Stack<T> _inactive = new Stack<T>();
        private readonly string _label;
        private bool _warnedEmpty;

        public SimplePool(string label, int size, Func<T> factory)
        {
            _label = label;
            for (int i = 0; i < size; i++)
            {
                T item = factory();
                item.gameObject.SetActive(false);
                _inactive.Push(item);
            }
        }

        /// <summary>Takes an instance from the pool, or null if empty (skip the spawn).</summary>
        public T Get()
        {
            if (_inactive.Count == 0)
            {
                if (!_warnedEmpty)
                {
                    Debug.LogWarning($"[SimplePool:{_label}] Pool empty — increase its size in the Inspector.");
                    _warnedEmpty = true;
                }
                return null;
            }

            T item = _inactive.Pop();
            item.gameObject.SetActive(true);
            return item;
        }

        /// <summary>Returns an instance to the pool.</summary>
        public void Release(T item)
        {
            item.gameObject.SetActive(false);
            _inactive.Push(item);
        }
    }
}
