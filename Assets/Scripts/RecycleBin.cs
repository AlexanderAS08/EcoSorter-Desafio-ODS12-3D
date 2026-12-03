using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSorter3D
{
    /// <summary>Tipos de residuo según el código de colores peruano (NTP 900.058).</summary>
    public enum TrashType
    {
        Plastico,       // blanco
        Organico,       // marrón
        Metales,        // amarillo
        NoAprovechable  // negro
    }

    /// <summary>
    /// Tacho 3D. Su collider TRIGGER interior detecta los residuos que caen adentro (OnTriggerEnter)
    /// y da feedback: pulso al acertar, sacudida al fallar y luz de "¡Era aquí!".
    /// </summary>
    public class RecycleBin : MonoBehaviour
    {
        public static readonly List<RecycleBin> ActiveBins = new List<RecycleBin>();

        public TrashType acceptedType = TrashType.Plastico;

        [Header("Referencias")]
        [Tooltip("Modelo del tacho (se anima sin mover el trigger).")]
        public Transform model;
        [Tooltip("Luz sobre el tacho (se usa para resaltar).")]
        public Light binLight;

        [Header("Boca del tacho")]
        [Tooltip("Mitad del ancho (X) y del fondo (Z) de la boca, en metros.")]
        public Vector2 openingHalfSize = new Vector2(0.7f, 0.6f);
        [Tooltip("Margen extra para soltar con facilidad.")]
        public float dropMargin = 0.15f;
        public float mouthHeight = 1.25f;

        [Header("Feedback")]
        public float pulseScale = 1.12f;
        public float pulseDuration = 0.25f;
        public float wrongShakeDuration = 0.3f;
        public float wrongShakeAmount = 0.08f;
        public int hintPulses = 3;
        public float hintPulseDuration = 0.3f;
        public float hintLightIntensity = 4f;

        private Vector3 modelBaseScale = Vector3.one;
        private Vector3 modelBasePos;
        private float baseLightIntensity;
        private Coroutine feedbackRoutine;

        public Vector3 MouthPosition { get { return transform.position + Vector3.up * mouthHeight; } }

        private void Awake()
        {
            if (model == null) model = transform;
            modelBaseScale = model.localScale;
            modelBasePos = model.localPosition;
            if (binLight != null) baseLightIntensity = binLight.intensity;
        }

        private void OnEnable() { ActiveBins.Add(this); }
        private void OnDisable() { ActiveBins.Remove(this); }

        public bool Accepts(TrashType type) { return type == acceptedType; }

        /// <summary>Colisión: un residuo entró al interior del tacho.</summary>
        private void OnTriggerEnter(Collider other)
        {
            TrashItem item = other.GetComponentInParent<TrashItem>();
            if (item != null) item.LandInBin(this);
        }

        /// <summary>Busca el tacho cuya boca está debajo de un punto (en el plano XZ).</summary>
        public static RecycleBin FindBinBelow(Vector3 point)
        {
            for (int i = 0; i < ActiveBins.Count; i++)
            {
                RecycleBin bin = ActiveBins[i];
                if (bin == null) continue;
                Vector3 local = point - bin.transform.position;
                if (Mathf.Abs(local.x) <= bin.openingHalfSize.x + bin.dropMargin &&
                    Mathf.Abs(local.z) <= bin.openingHalfSize.y + bin.dropMargin)
                    return bin;
            }
            return null;
        }

        public static RecycleBin FindForType(TrashType type)
        {
            for (int i = 0; i < ActiveBins.Count; i++)
            {
                if (ActiveBins[i] != null && ActiveBins[i].acceptedType == type) return ActiveBins[i];
            }
            return null;
        }

        public void PlayCorrectFeedback() { Run(PulseRoutine(1, pulseDuration, false)); }
        public void PlayHintFeedback() { Run(PulseRoutine(hintPulses, hintPulseDuration, true)); }
        public void PlayWrongFeedback() { Run(ShakeRoutine()); }

        private void Run(IEnumerator routine)
        {
            if (feedbackRoutine != null) StopCoroutine(feedbackRoutine);
            ResetModel();
            feedbackRoutine = StartCoroutine(routine);
        }

        private void ResetModel()
        {
            model.localScale = modelBaseScale;
            model.localPosition = modelBasePos;
            if (binLight != null) binLight.intensity = baseLightIntensity;
        }

        private IEnumerator PulseRoutine(int pulses, float duration, bool useLight)
        {
            for (int i = 0; i < pulses; i++)
            {
                float t = 0f;
                while (t < duration)
                {
                    t += Time.unscaledDeltaTime;
                    float k = Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI);
                    model.localScale = modelBaseScale * Mathf.Lerp(1f, pulseScale, k);
                    if (useLight && binLight != null) binLight.intensity = Mathf.Lerp(baseLightIntensity, hintLightIntensity, k);
                    yield return null;
                }
            }
            ResetModel();
            feedbackRoutine = null;
        }

        private IEnumerator ShakeRoutine()
        {
            float t = 0f;
            while (t < wrongShakeDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = 1f - Mathf.Clamp01(t / wrongShakeDuration);
                model.localPosition = modelBasePos + new Vector3(Mathf.Sin(t * 60f) * wrongShakeAmount * k, 0f, 0f);
                yield return null;
            }
            ResetModel();
            feedbackRoutine = null;
        }
    }
}
