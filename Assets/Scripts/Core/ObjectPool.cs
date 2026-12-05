using System.Collections.Generic;
using UnityEngine;

namespace IronFront.Core
{
    /// <summary>
    /// Generic object pool. Bullets, particles, loot visuals and bots are
    /// recycled instead of Instantiate/Destroy to protect mobile frame time.
    /// </summary>
    public class ObjectPool<T> where T : Component
    {
        readonly T _prefab;
        readonly Transform _parent;
        readonly Queue<T> _free = new Queue<T>();
        readonly List<T> _all = new List<T>();

        public ObjectPool(T prefab, Transform parent, int prewarm = 0)
        {
            _prefab = prefab;
            _parent = parent;
            for (int i = 0; i < prewarm; i++) Release(Create());
        }

        T Create()
        {
            T obj = Object.Instantiate(_prefab, _parent);
            obj.gameObject.SetActive(false);
            _all.Add(obj);
            return obj;
        }

        public T Get(Vector3 position, Quaternion rotation)
        {
            T obj = _free.Count > 0 ? _free.Dequeue() : Create();
            obj.transform.SetPositionAndRotation(position, rotation);
            obj.gameObject.SetActive(true);
            return obj;
        }

        public void Release(T obj)
        {
            if (obj == null) return;
            obj.gameObject.SetActive(false);
            _free.Enqueue(obj);
        }

        public void Clear()
        {
            foreach (T o in _all) if (o != null) Object.Destroy(o.gameObject);
            _all.Clear(); _free.Clear();
        }
    }
}
