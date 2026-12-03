using System;
using TMPro;
using UnityEngine;

namespace EcoSorter3D
{
    /// <summary>Texto en el mundo 3D ("+10", "-1 Vida") que salta, sube y se desvanece. Lo administra un Object Pool.</summary>
    public class FloatingText : MonoBehaviour
    {
        public TMP_Text label;
        [Tooltip("Velocidad de subida (m/s).")]
        public float riseSpeed = 1.1f;
        public float lifetime = 1.0f;
        public float popDuration = 0.15f;
        public float popScale = 1.35f;

        private float age;
        private Color baseColor = Color.white;
        private Vector3 baseScale = Vector3.one;
        private bool scaleCaptured;
        private Action<FloatingText> onFinished;

        /// <summary>Muestra el texto. Al terminar llama a 'finished' (devolverlo al pool).</summary>
        public void Play(string message, Color color, Action<FloatingText> finished)
        {
            if (!scaleCaptured)
            {
                baseScale = transform.localScale;
                scaleCaptured = true;
            }
            age = 0f;
            baseColor = color;
            onFinished = finished;
            if (label == null) label = GetComponent<TMP_Text>();
            if (label != null)
            {
                label.text = message;
                label.color = color;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime; // tiempo real: termina aunque el juego se pause
            age += dt;
            transform.position += Vector3.up * riseSpeed * dt;
            float pop = age < popDuration ? Mathf.Lerp(popScale, 1f, age / popDuration) : 1f;
            transform.localScale = baseScale * pop;

            float k = Mathf.Clamp01(age / lifetime);
            if (label != null)
            {
                Color c = baseColor;
                c.a = 1f - k * k;
                label.color = c;
            }
            if (age >= lifetime)
            {
                Action<FloatingText> done = onFinished;
                onFinished = null;
                if (done != null) done(this);
                else gameObject.SetActive(false);
            }
        }
    }
}
