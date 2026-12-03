using UnityEngine;
using UnityEngine.EventSystems;

namespace EcoSorter3D
{
    /// <summary>
    /// Arrastrar y soltar en 3D con mouse o dedo (PhysicsRaycaster en la cámara + EventSystem).
    /// El objeto se mueve sobre un plano horizontal invisible a la altura 'dragHeight'.
    /// Las bombas no se arrastran: al presionarlas explotan.
    /// </summary>
    [RequireComponent(typeof(TrashItem))]
    public class DragAndDropItem : MonoBehaviour, IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Tooltip("Altura del plano por donde se arrastra (por encima de los tachos).")]
        public float dragHeight = 1.95f;
        [Tooltip("Límites del arrastre en X y Z (mínimo, máximo).")]
        public Vector2 limitsX = new Vector2(-6.8f, 6.8f);
        public Vector2 limitsZ = new Vector2(-2.4f, 2.6f);

        private TrashItem item;
        private Camera cam;
        private Vector3 grabOffset;
        private bool dragging;
        private int activePointerId;

        private void Awake()
        {
            item = GetComponent<TrashItem>();
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false; // sigue al dedo desde el primer píxel
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying || item.IsResolved) return;

            if (item.IsBomb)
            {
                item.Explode();
                return;
            }
            if (dragging || !item.CanBeDragged) return;

            Vector3 hit;
            if (!PointerOnPlane(eventData, out hit)) return;
            dragging = true;
            activePointerId = eventData.pointerId;
            // Desfase en el plano: el objeto no "salta" bajo el puntero.
            grabOffset = new Vector3(transform.position.x - hit.x, 0f, transform.position.z - hit.z);
            item.BeginDrag();
            transform.position = new Vector3(transform.position.x, dragHeight, transform.position.z);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!dragging || eventData.pointerId != activePointerId) return;
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;

            Vector3 hit;
            if (!PointerOnPlane(eventData, out hit)) return;
            Vector3 p = hit + grabOffset;
            p.x = Mathf.Clamp(p.x, limitsX.x, limitsX.y);
            p.z = Mathf.Clamp(p.z, limitsZ.x, limitsZ.y);
            p.y = dragHeight;
            transform.position = p;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!dragging || eventData.pointerId != activePointerId) return;
            dragging = false;
            item.EndDrag();
        }

        private void OnDisable()
        {
            dragging = false;
        }

        /// <summary>Intersección del rayo del puntero con el plano horizontal de arrastre.</summary>
        private bool PointerOnPlane(PointerEventData eventData, out Vector3 point)
        {
            point = Vector3.zero;
            if (cam == null) cam = eventData.pressEventCamera != null ? eventData.pressEventCamera : Camera.main;
            if (cam == null) return false;
            Ray ray = cam.ScreenPointToRay(eventData.position);
            Plane plane = new Plane(Vector3.up, new Vector3(0f, dragHeight, 0f));
            float distance;
            if (!plane.Raycast(ray, out distance)) return false;
            point = ray.GetPoint(distance);
            return true;
        }
    }
}
