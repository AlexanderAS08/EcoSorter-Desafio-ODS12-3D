using UnityEngine;

namespace EcoSorter3D
{
    /// <summary>
    /// Reproduce una lista de sprites (por ejemplo, la explosión en pixel art).
    /// Se reinicia cada vez que el objeto se activa, así funciona con el Object Pool.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteFrameAnimator : MonoBehaviour
    {
        public Sprite[] frames;
        public float framesPerSecond = 16f;
        public bool loop = false;
        [Tooltip("Usa tiempo real (sigue animando aunque el juego se pause).")]
        public bool useUnscaledTime = true;

        private SpriteRenderer spriteRenderer;
        private float time;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            time = 0f;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            spriteRenderer.enabled = true;
            if (frames != null && frames.Length > 0) spriteRenderer.sprite = frames[0];
        }

        private void Update()
        {
            if (frames == null || frames.Length == 0 || !spriteRenderer.enabled) return;
            time += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            int index = Mathf.FloorToInt(time * framesPerSecond);
            if (index >= frames.Length)
            {
                if (!loop)
                {
                    spriteRenderer.enabled = false; // terminó: se oculta hasta la próxima activación
                    return;
                }
                index %= frames.Length;
            }
            spriteRenderer.sprite = frames[index];
        }
    }
}
