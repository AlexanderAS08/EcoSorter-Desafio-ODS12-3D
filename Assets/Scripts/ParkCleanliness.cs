using UnityEngine;

namespace EcoSorter3D
{
    /// <summary>
    /// Narrativa visual: el parque empieza lleno de basura y se va limpiando a medida que
    /// avanzas en el nivel (escucha el evento de progreso, patrón Observer).
    /// </summary>
    public class ParkCleanliness : MonoBehaviour
    {
        [Tooltip("Basura decorativa del parque (si está vacío usa los hijos).")]
        public GameObject[] trashProps;

        private void Awake()
        {
            if (trashProps == null || trashProps.Length == 0)
            {
                trashProps = new GameObject[transform.childCount];
                for (int i = 0; i < trashProps.Length; i++) trashProps[i] = transform.GetChild(i).gameObject;
            }
        }

        private void OnEnable()
        {
            GameEvents.ProgressChanged += HandleProgress;
            GameEvents.StateChanged += HandleState;
        }

        private void OnDisable()
        {
            GameEvents.ProgressChanged -= HandleProgress;
            GameEvents.StateChanged -= HandleState;
        }

        private void HandleProgress(int current, int target)
        {
            float clean = target > 0 ? Mathf.Clamp01((float)current / target) : 0f;
            int visible = Mathf.CeilToInt(trashProps.Length * (1f - clean));
            for (int i = 0; i < trashProps.Length; i++)
            {
                if (trashProps[i] != null) trashProps[i].SetActive(i < visible);
            }
        }

        private void HandleState(GameState state)
        {
            if (state == GameState.Menu) HandleProgress(0, 1); // el menú muestra el parque sucio
        }
    }
}
