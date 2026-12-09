using System;
using System.Collections.Generic;
using UnityEngine;

namespace PaperForge.DataStructures
{
    // object pool using Queue<T> so we reuse bullets/enemies instead of Destroy
    public class GenericObjectPool<T> where T : MonoBehaviour
    {
        private readonly Queue<T> availableQueue = new Queue<T>();
        private readonly HashSet<T> activeSet = new HashSet<T>();
        private readonly Func<T> factoryMethod;
        private readonly Transform poolParent;

        public int AvailableCount => availableQueue.Count;
        public int ActiveCount => activeSet.Count;
        public int TotalCreated => availableQueue.Count + activeSet.Count;

        public GenericObjectPool(Func<T> factory, Transform parent, int initialCapacity = 8)
        {
            factoryMethod = factory ?? throw new ArgumentNullException(nameof(factory));
            poolParent = parent;

            for (int i = 0; i < initialCapacity; i++)
            {
                T item = CreateNewInstance();
                availableQueue.Enqueue(item);
            }
        }

        private T CreateNewInstance()
        {
            T instance = factoryMethod();
            if (poolParent != null)
            {
                instance.transform.SetParent(poolParent, false);
            }
            instance.gameObject.SetActive(false);
            return instance;
        }

        public T Get(Vector3 position, Quaternion rotation)
        {
            T item = availableQueue.Count > 0 ? availableQueue.Dequeue() : CreateNewInstance();
            item.transform.SetPositionAndRotation(position, rotation);
            item.gameObject.SetActive(true);
            activeSet.Add(item);
            return item;
        }

        public void ReturnToPool(T item)
        {
            if (item == null || !activeSet.Contains(item)) return;
            activeSet.Remove(item);
            item.gameObject.SetActive(false);
            availableQueue.Enqueue(item);
        }

        public void ReturnAll()
        {
            var activeCopy = new List<T>(activeSet);
            foreach (T item in activeCopy)
            {
                if (item != null)
                {
                    item.gameObject.SetActive(false);
                    availableQueue.Enqueue(item);
                }
            }
            activeSet.Clear();
        }

        public IReadOnlyCollection<T> GetActiveItems() => activeSet;
    }
}
