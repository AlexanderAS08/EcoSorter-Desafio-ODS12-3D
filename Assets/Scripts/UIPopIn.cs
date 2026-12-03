using System.Collections;
using UnityEngine;

namespace EcoSorter3D
{
    /// <summary>Animación de entrada con rebote cada vez que el panel se activa. Usa tiempo real.</summary>
    public class UIPopIn : MonoBehaviour
    {
        public float duration = 0.28f;
        public float startScale = 0.6f;
        [Tooltip("Rebote: cuánto se pasa de 1 antes de asentarse.")]
        public float overshoot = 1.6f;

        private void OnEnable()
        {
            StartCoroutine(Play());
        }

        private IEnumerator Play()
        {
            float t = 0f;
            transform.localScale = Vector3.one * startScale;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration) - 1f;
                // Curva "ease out back".
                float ease = 1f + (overshoot + 1f) * k * k * k + overshoot * k * k;
                transform.localScale = Vector3.one * Mathf.LerpUnclamped(startScale, 1f, ease);
                yield return null;
            }
            transform.localScale = Vector3.one;
        }
    }
}
