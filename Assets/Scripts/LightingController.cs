using System.Collections;
using UnityEngine;

namespace EcoSorter3D
{
    /// <summary>
    /// Iluminación por nivel: al empezar un nivel (evento Observer) cambia suavemente el sol,
    /// la luz ambiental, la niebla y los faroles. Nivel 1 = día, Nivel 2 = atardecer.
    /// </summary>
    public class LightingController : MonoBehaviour
    {
        public Light sun;
        public Light[] lampLights;
        [Tooltip("Focos de los faroles (se les enciende la emisión).")]
        public Renderer[] lampBulbs;
        public Material bulbOnMaterial;
        public Material bulbOffMaterial;
        public float lampIntensity = 2.2f;
        public float transitionTime = 1.5f;
        [Tooltip("Configuración que se muestra en el menú.")]
        public LevelConfig menuLighting;

        private Coroutine transition;

        private void OnEnable() { GameEvents.LevelStarted += HandleLevelStarted; GameEvents.StateChanged += HandleState; }
        private void OnDisable() { GameEvents.LevelStarted -= HandleLevelStarted; GameEvents.StateChanged -= HandleState; }

        private void Start()
        {
            if (menuLighting != null) ApplyInstant(menuLighting);
        }

        private void HandleLevelStarted(int number, LevelConfig config)
        {
            if (config == null) return;
            if (transition != null) StopCoroutine(transition);
            transition = StartCoroutine(Transition(config));
        }

        private void HandleState(GameState state)
        {
            if (state == GameState.Menu && menuLighting != null)
            {
                if (transition != null) StopCoroutine(transition);
                transition = StartCoroutine(Transition(menuLighting));
            }
        }

        private void ApplyInstant(LevelConfig c)
        {
            if (sun != null)
            {
                sun.color = c.sunColor;
                sun.intensity = c.sunIntensity;
                sun.transform.rotation = Quaternion.Euler(c.sunRotation);
            }
            RenderSettings.ambientSkyColor = c.ambientSky;
            RenderSettings.ambientEquatorColor = c.ambientEquator;
            RenderSettings.ambientGroundColor = c.ambientGround;
            RenderSettings.fogColor = c.fogColor;
            SetLamps(c.lampsOn, c.lampsOn ? 1f : 0f);
        }

        private IEnumerator Transition(LevelConfig c)
        {
            Color sunColor0 = sun != null ? sun.color : Color.white;
            float sunIntensity0 = sun != null ? sun.intensity : 1f;
            Quaternion sunRot0 = sun != null ? sun.transform.rotation : Quaternion.identity;
            Quaternion sunRot1 = Quaternion.Euler(c.sunRotation);
            Color sky0 = RenderSettings.ambientSkyColor, eq0 = RenderSettings.ambientEquatorColor, gr0 = RenderSettings.ambientGroundColor, fog0 = RenderSettings.fogColor;
            float lamp0 = lampLights != null && lampLights.Length > 0 && lampLights[0] != null && lampLights[0].enabled ? lampLights[0].intensity / lampIntensity : 0f;
            float lamp1 = c.lampsOn ? 1f : 0f;

            float t = 0f;
            while (t < transitionTime)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / transitionTime));
                if (sun != null)
                {
                    sun.color = Color.Lerp(sunColor0, c.sunColor, k);
                    sun.intensity = Mathf.Lerp(sunIntensity0, c.sunIntensity, k);
                    sun.transform.rotation = Quaternion.Slerp(sunRot0, sunRot1, k);
                }
                RenderSettings.ambientSkyColor = Color.Lerp(sky0, c.ambientSky, k);
                RenderSettings.ambientEquatorColor = Color.Lerp(eq0, c.ambientEquator, k);
                RenderSettings.ambientGroundColor = Color.Lerp(gr0, c.ambientGround, k);
                RenderSettings.fogColor = Color.Lerp(fog0, c.fogColor, k);
                SetLamps(c.lampsOn || lamp0 > 0f, Mathf.Lerp(lamp0, lamp1, k));
                yield return null;
            }
            ApplyInstant(c);
            transition = null;
        }

        private void SetLamps(bool on, float level)
        {
            if (lampLights != null)
            {
                foreach (Light l in lampLights)
                {
                    if (l == null) continue;
                    l.enabled = on && level > 0.01f;
                    l.intensity = lampIntensity * level;
                }
            }
            if (lampBulbs != null)
            {
                Material m = level > 0.5f ? bulbOnMaterial : bulbOffMaterial;
                if (m == null) return;
                foreach (Renderer r in lampBulbs)
                {
                    if (r != null) r.sharedMaterial = m;
                }
            }
        }
    }
}
