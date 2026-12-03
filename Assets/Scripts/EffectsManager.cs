using UnityEngine;

namespace EcoSorter3D
{
    /// <summary>
    /// Efectos visuales del juego (Singleton). Usa el patrón OBJECT POOL para reutilizar
    /// textos flotantes, confeti y explosiones en lugar de crearlos y destruirlos.
    /// </summary>
    public class EffectsManager : MonoBehaviour
    {
        public static EffectsManager Instance { get; private set; }

        [Header("Prefabs")]
        public FloatingText floatingTextPrefab;
        public PooledParticle confettiPrefab;
        public PooledParticle explosionPrefab;

        [Header("Objetos creados al inicio")]
        public int prewarmTexts = 8;
        public int prewarmConfetti = 6;
        public int prewarmExplosions = 2;

        private ObjectPool<FloatingText> textPool;
        private ObjectPool<PooledParticle> confettiPool;
        private ObjectPool<PooledParticle> explosionPool;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (floatingTextPrefab != null) textPool = new ObjectPool<FloatingText>(floatingTextPrefab, transform, prewarmTexts);
            if (confettiPrefab != null) confettiPool = new ObjectPool<PooledParticle>(confettiPrefab, transform, prewarmConfetti);
            if (explosionPrefab != null) explosionPool = new ObjectPool<PooledParticle>(explosionPrefab, transform, prewarmExplosions);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ShowText(Vector3 position, string message, Color color)
        {
            if (textPool == null) return;
            FloatingText ft = textPool.Get(position);
            ft.Play(message, color, textPool.Release);
        }

        public void Confetti(Vector3 position)
        {
            if (confettiPool == null) return;
            confettiPool.Get(position).Play(confettiPool.Release);
        }

        public void Explosion(Vector3 position)
        {
            if (explosionPool == null) return;
            explosionPool.Get(position).Play(explosionPool.Release);
        }
    }
}
