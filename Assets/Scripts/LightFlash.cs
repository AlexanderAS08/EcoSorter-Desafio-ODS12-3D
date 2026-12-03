using UnityEngine;

namespace EcoSorter3D
{
    /// <summary>Destello de luz que se apaga solo (explosiones). Se reinicia al activarse, compatible con el Object Pool.</summary>
    [RequireComponent(typeof(Light))]
    public class LightFlash : MonoBehaviour
    {
        public float peakIntensity = 6f;
        public float duration = 0.45f;

        private Light flashLight;
        private float time;

        private void Awake()
        {
            flashLight = GetComponent<Light>();
        }

        private void OnEnable()
        {
            time = 0f;
            if (flashLight == null) flashLight = GetComponent<Light>();
            flashLight.intensity = peakIntensity;
            flashLight.enabled = true;
        }

        private void Update()
        {
            time += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(time / duration);
            flashLight.intensity = peakIntensity * (1f - k) * (1f - k);
            if (k >= 1f) flashLight.enabled = false;
        }
    }
}
