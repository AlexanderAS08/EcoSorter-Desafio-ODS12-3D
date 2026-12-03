using UnityEngine;

namespace EcoSorter3D
{
    /// <summary>
    /// Cinta transportadora 3D (Singleton). Mueve sus tablillas y gira los rodillos a la velocidad del juego,
    /// y define por dónde viajan los objetos: altura, profundidad y puntos de aparición y salida.
    /// </summary>
    public class ConveyorBelt : MonoBehaviour
    {
        public static ConveyorBelt Instance { get; private set; }

        [Header("Recorrido de los objetos (mundo)")]
        [Tooltip("Altura del centro de un objeto apoyado en la cinta.")]
        public float itemY = 1.55f;
        [Tooltip("Profundidad (Z) de la línea central de la cinta.")]
        public float beltZ = 1.6f;
        [Tooltip("X donde aparecen los objetos (fuera de la pantalla, a la izquierda).")]
        public float spawnX = -8.3f;
        [Tooltip("X donde un objeto se considera perdido (fuera de la pantalla, a la derecha).")]
        public float despawnX = 8.3f;

        [Header("Animación")]
        public Transform[] slats;
        [Tooltip("Distancia entre tablillas.")]
        public float slatSpacing = 0.5f;
        public Transform[] rollers;
        public float rollerRadius = 0.25f;

        private float totalLength;

        private void Awake()
        {
            Instance = this;
            totalLength = slats != null ? slats.Length * slatSpacing : 0f;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (GameManager.Instance == null) return;
            float dx = GameManager.Instance.BeltSpeed * Time.deltaTime;

            // Tablillas: avanzan y vuelven al inicio al pasar el final.
            if (slats != null && totalLength > 0f)
            {
                float half = totalLength * 0.5f;
                for (int i = 0; i < slats.Length; i++)
                {
                    Vector3 p = slats[i].localPosition;
                    p.x += dx;
                    if (p.x > half) p.x -= totalLength;
                    slats[i].localPosition = p;
                }
            }

            // Rodillos: giran según la distancia recorrida.
            if (rollers != null && rollerRadius > 0f)
            {
                float degrees = -dx / rollerRadius * Mathf.Rad2Deg;
                for (int i = 0; i < rollers.Length; i++) rollers[i].Rotate(0f, degrees, 0f, Space.Self);
            }
        }
    }
}
