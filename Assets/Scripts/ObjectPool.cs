using System.Collections.Generic;
using UnityEngine;

namespace EcoSorter3D
{
    /// <summary>
    /// Patrón OBJECT POOL genérico: reutiliza objetos en lugar de crearlos y destruirlos
    /// cada vez (menos basura en memoria y menos picos en el Profiler).
    /// Se usa para los textos flotantes y las partículas.
    /// </summary>
    public class ObjectPool<T> where T : Component
    {
        private readonly T prefab;
        private readonly Transform container;
        private readonly Stack<T> available = new Stack<T>();

        /// <summary>Total de objetos creados por este pool.</summary>
        public int CountAll { get; private set; }
        /// <summary>Objetos guardados listos para reutilizar.</summary>
        public int CountAvailable { get { return available.Count; } }

        public ObjectPool(T prefab, Transform container, int prewarm)
        {
            this.prefab = prefab;
            this.container = container;
            for (int i = 0; i < prewarm; i++)
            {
                T obj = Create();
                obj.gameObject.SetActive(false);
                available.Push(obj);
            }
        }

        private T Create()
        {
            T obj = Object.Instantiate(prefab, container);
            CountAll++;
            return obj;
        }

        /// <summary>Saca un objeto del pool (o crea uno nuevo si no hay) y lo activa en la posición dada.</summary>
        public T Get(Vector3 position)
        {
            T obj = available.Count > 0 ? available.Pop() : Create();
            obj.transform.position = position;
            obj.gameObject.SetActive(true);
            return obj;
        }

        /// <summary>Devuelve un objeto al pool (lo desactiva). Si ya estaba guardado, no hace nada.</summary>
        public void Release(T obj)
        {
            if (obj == null || !obj.gameObject.activeSelf) return;
            obj.gameObject.SetActive(false);
            available.Push(obj);
        }
    }
}
