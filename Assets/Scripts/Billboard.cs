using UnityEngine;

namespace EcoSorter3D
{
    /// <summary>Hace que un sprite o texto mire siempre a la cámara (estilo 2.5D).</summary>
    public class Billboard : MonoBehaviour
    {
        private Transform cam;

        private void LateUpdate()
        {
            if (cam == null)
            {
                if (Camera.main == null) return;
                cam = Camera.main.transform;
            }
            transform.rotation = cam.rotation;
        }
    }
}
