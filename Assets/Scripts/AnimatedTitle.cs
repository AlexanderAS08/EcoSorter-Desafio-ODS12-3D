using UnityEngine;

namespace EcoSorter3D
{
    /// <summary>Hace que un elemento de la UI flote y lata (título del menú). Usa tiempo real.</summary>
    [RequireComponent(typeof(RectTransform))]
    public class AnimatedTitle : MonoBehaviour
    {
        [Header("Flotación")]
        public float floatSpeed = 2f;
        public float floatAmount = 14f;

        [Header("Latido")]
        public float pulseSpeed = 2.6f;
        public float pulseAmount = 0.04f;

        private RectTransform rect;
        private Vector2 basePosition;
        private Vector3 baseScale;

        private void Awake()
        {
            rect = GetComponent<RectTransform>();
            basePosition = rect.anchoredPosition;
            baseScale = rect.localScale;
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            rect.anchoredPosition = basePosition + Vector2.up * Mathf.Sin(t * floatSpeed) * floatAmount;
            rect.localScale = baseScale * (1f + Mathf.Sin(t * pulseSpeed) * pulseAmount);
        }
    }
}
