using UnityEngine;

namespace EcoSorter3D
{
    /// <summary>
    /// Mantiene el encuadre en cualquier pantalla: si la pantalla es más angosta que 16:9,
    /// abre el campo de visión vertical para que el ancho visible no cambie.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFit : MonoBehaviour
    {
        [Tooltip("Campo de visión vertical en pantallas 16:9 o más anchas.")]
        public float baseVerticalFov = 40f;
        public float referenceAspect = 16f / 9f;

        private Camera cam;
        private float lastAspect = -1f;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            Apply();
        }

        private void Update()
        {
            if (!Mathf.Approximately(cam.aspect, lastAspect)) Apply();
        }

        private void Apply()
        {
            float aspect = Mathf.Max(0.1f, cam.aspect);
            lastAspect = cam.aspect;
            if (aspect >= referenceAspect)
            {
                cam.fieldOfView = baseVerticalFov;
                return;
            }
            // Mismo campo de visión horizontal que en 16:9.
            float halfHorizontal = Mathf.Atan(Mathf.Tan(baseVerticalFov * 0.5f * Mathf.Deg2Rad) * referenceAspect);
            cam.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(halfHorizontal) / aspect) * Mathf.Rad2Deg;
        }
    }
}
