using UnityEngine;

namespace EcoSorter3D
{
    /// <summary>Sacudida de cámara que se desvanece. Usa tiempo real para funcionar aunque el juego se pause.</summary>
    public class CameraShake : MonoBehaviour
    {
        [Tooltip("Frecuencia del temblor (cambios por segundo).")]
        public float frequency = 40f;

        private Vector3 basePosition;
        private float duration;
        private float timeLeft;
        private float magnitude;
        private float nextJitter;
        private Vector3 currentOffset;

        private void Awake()
        {
            basePosition = transform.localPosition;
        }

        /// <summary>Inicia una sacudida. Si ya hay una más fuerte en curso, se mantiene la más fuerte.</summary>
        public void Shake(float shakeDuration, float shakeMagnitude)
        {
            if (timeLeft > 0f && shakeMagnitude < magnitude * (timeLeft / duration)) return;
            duration = Mathf.Max(0.01f, shakeDuration);
            timeLeft = duration;
            magnitude = shakeMagnitude;
        }

        private void LateUpdate()
        {
            if (timeLeft <= 0f) return;
            timeLeft -= Time.unscaledDeltaTime;
            if (timeLeft <= 0f)
            {
                transform.localPosition = basePosition;
                return;
            }

            nextJitter -= Time.unscaledDeltaTime;
            if (nextJitter <= 0f)
            {
                nextJitter = 1f / Mathf.Max(1f, frequency);
                currentOffset = (Vector3)(Random.insideUnitCircle * magnitude * (timeLeft / duration));
            }
            transform.localPosition = basePosition + currentOffset;
        }
    }
}
