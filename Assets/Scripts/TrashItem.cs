using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSorter3D
{
    /// <summary>Estados de un objeto (pequeña máquina de estados).</summary>
    public enum ItemState
    {
        Thrown,     // lanzado por el NPC, vuela con física
        OnBelt,     // viaja sobre la cinta
        Dragging,   // el jugador lo está arrastrando
        Returning,  // soltado fuera de un tacho: vuelve a la cinta
        Falling,    // soltado sobre un tacho: cae con gravedad
        Resolved    // ya se clasificó, explotó o se perdió
    }

    /// <summary>Cómo se comporta un objeto.</summary>
    public enum ItemMode
    {
        Normal,
        Fast,   // dorado y súper rápido
        Bomb    // no se toca
    }

    /// <summary>
    /// Residuo 3D con física: viaja en la cinta (Rigidbody cinemático), cae con gravedad dentro del tacho
    /// (Rigidbody dinámico) y es detectado por el trigger del tacho (colisiones).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class TrashItem : MonoBehaviour
    {
        /// <summary>Lista estática de objetos activos (evita FindObjectsOfType).</summary>
        public static readonly List<TrashItem> ActiveItems = new List<TrashItem>();

        [Header("Referencias")]
        public Rigidbody body;
        public Collider itemCollider;
        public SpriteRenderer spriteRenderer;
        [Tooltip("Luz que brilla en objetos dorados y bombas.")]
        public Light glowLight;
        [Tooltip("Partículas doradas que deja el objeto rápido.")]
        public ParticleSystem sparkle;

        [Header("Movimiento")]
        public float returnSpeed = 6f;
        [Tooltip("Tiempo máximo cayendo antes de asignarlo al tacho elegido (respaldo).")]
        public float maxFallTime = 1.6f;
        [Tooltip("Tiempo máximo en el aire tras ser lanzado antes de volver a la cinta (respaldo).")]
        public float maxThrownTime = 2.5f;
        public float enterBinDuration = 0.25f;

        [Header("Arrastre")]
        public float dragScaleMultiplier = 1.15f;
        public int normalSortingOrder = 10;
        public int draggingSortingOrder = 50;

        [Header("Aspecto dorado")]
        public Color fastTint = new Color(1f, 0.82f, 0.25f);
        public Color fastLightColor = new Color(1f, 0.8f, 0.3f);
        public float fastPulseSpeed = 9f;
        public float fastPulseAmount = 0.08f;

        [Header("Bomba")]
        public Color bombLightColor = new Color(1f, 0.2f, 0.15f);
        public float bombBlinkInterval = 0.2f;

        public TrashData Data { get; private set; }
        public ItemMode Mode { get; private set; }
        public ItemState State { get; private set; }
        public int Points { get; private set; }
        public bool IsBomb { get { return Mode == ItemMode.Bomb; } }
        public bool IsResolved { get { return State == ItemState.Resolved; } }
        public bool IsDragging { get { return State == ItemState.Dragging; } }

        private float speedMultiplier = 1f;
        private float stateTime;
        private float lifeTime;
        private Vector3 spriteBaseScale = Vector3.one;
        private RecycleBin targetBin;

        private void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody>();
            if (itemCollider == null) itemCollider = GetComponent<Collider>();
            if (spriteRenderer != null) spriteBaseScale = spriteRenderer.transform.localScale;
        }

        private void OnEnable() { ActiveItems.Add(this); }
        private void OnDisable() { ActiveItems.Remove(this); }

        /// <summary>Configura el objeto recién creado.</summary>
        public void Init(TrashData data, ItemMode mode, float speedMult, int points)
        {
            Data = data;
            Mode = mode;
            speedMultiplier = speedMult;
            Points = points;
            if (spriteRenderer != null && data != null && data.sprite != null) spriteRenderer.sprite = data.sprite;
            if (spriteRenderer != null) spriteRenderer.color = mode == ItemMode.Fast ? fastTint : Color.white;
            if (glowLight != null)
            {
                glowLight.enabled = mode != ItemMode.Normal;
                glowLight.color = mode == ItemMode.Bomb ? bombLightColor : fastLightColor;
            }
            if (sparkle != null && mode == ItemMode.Fast) sparkle.Play();
            name = (data != null ? data.itemName : "Objeto") + " (" + mode + ")";
            SetState(ItemState.OnBelt);
        }

        /// <summary>El NPC lo lanza: vuela con física hasta caer sobre la cinta.</summary>
        public void Launch(Vector3 velocity)
        {
            SetState(ItemState.Thrown);
            body.AddForce(velocity, ForceMode.VelocityChange);
        }

        private void SetState(ItemState newState)
        {
            State = newState;
            stateTime = 0f;
            bool physics = newState == ItemState.Thrown || newState == ItemState.Falling;
            body.isKinematic = !physics;
            body.useGravity = physics;
            body.interpolation = physics ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
        }

        private void Update()
        {
            if (State == ItemState.Resolved) return;
            float dt = Time.deltaTime;
            stateTime += dt;
            lifeTime += dt;
            ConveyorBelt belt = ConveyorBelt.Instance;
            if (belt == null) return;

            switch (State)
            {
                case ItemState.OnBelt:
                {
                    float speed = GameManager.Instance != null ? GameManager.Instance.CurrentSpeed : 0f;
                    Vector3 p = transform.position;
                    p.x += speed * speedMultiplier * dt;
                    p.y = Mathf.MoveTowards(p.y, belt.itemY, returnSpeed * dt);
                    p.z = Mathf.MoveTowards(p.z, belt.beltZ, returnSpeed * dt);
                    transform.position = p;
                    if (p.x > belt.despawnX) Escape();
                    break;
                }
                case ItemState.Returning:
                {
                    Vector3 target = new Vector3(transform.position.x, belt.itemY, belt.beltZ);
                    transform.position = Vector3.MoveTowards(transform.position, target, returnSpeed * dt);
                    if ((transform.position - target).sqrMagnitude < 0.0004f) SetState(ItemState.OnBelt);
                    break;
                }
                case ItemState.Falling:
                    // Respaldo: si por algún rebote no entra al trigger, se asigna al tacho donde se soltó.
                    if (stateTime > maxFallTime && targetBin != null) LandInBin(targetBin);
                    break;
                case ItemState.Thrown:
                    if (stateTime > maxThrownTime) SetState(ItemState.Returning);
                    break;
            }

            UpdateVisuals();
        }

        private void UpdateVisuals()
        {
            if (spriteRenderer == null) return;
            float scale = State == ItemState.Dragging ? dragScaleMultiplier : 1f;
            if (Mode == ItemMode.Fast)
            {
                scale *= 1f + Mathf.Sin(lifeTime * fastPulseSpeed) * fastPulseAmount;
                if (glowLight != null) glowLight.intensity = 1.2f + 0.6f * Mathf.Sin(lifeTime * fastPulseSpeed);
            }
            else if (Mode == ItemMode.Bomb && Data != null && Data.altSprite != null)
            {
                bool red = Mathf.Repeat(lifeTime, bombBlinkInterval * 2f) > bombBlinkInterval;
                spriteRenderer.sprite = red ? Data.altSprite : Data.sprite;
                if (glowLight != null) glowLight.intensity = red ? 2.2f : 0.4f;
            }
            spriteRenderer.transform.localScale = spriteBaseScale * scale;
        }

        // ------------------------------------------------------------------
        // Física y colisiones
        // ------------------------------------------------------------------

        private void OnCollisionEnter(Collision collision)
        {
            // Un objeto lanzado por el NPC aterriza sobre la cinta.
            if (State == ItemState.Thrown && collision.collider.GetComponentInParent<ConveyorBelt>() != null)
            {
                SetState(ItemState.OnBelt);
            }
        }

        /// <summary>Lo llama el trigger del tacho cuando el objeto cae adentro.</summary>
        public void LandInBin(RecycleBin bin)
        {
            if (State != ItemState.Falling) return;
            SetState(ItemState.Resolved);
            if (itemCollider != null) itemCollider.enabled = false;
            if (sparkle != null) sparkle.Stop();
            bool correct = Data != null && bin.Accepts(Data.type);
            StartCoroutine(ShrinkAndDestroy());
            if (GameManager.Instance != null) GameManager.Instance.OnItemSorted(this, bin, correct);
        }

        // ------------------------------------------------------------------
        // Arrastre (lo llama DragAndDropItem)
        // ------------------------------------------------------------------

        public bool CanBeDragged
        {
            get { return !IsBomb && (State == ItemState.OnBelt || State == ItemState.Returning || State == ItemState.Thrown); }
        }

        public void BeginDrag()
        {
            SetState(ItemState.Dragging);
            if (spriteRenderer != null) spriteRenderer.sortingOrder = draggingSortingOrder;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayPickup();
        }

        public void EndDrag()
        {
            if (State != ItemState.Dragging) return;
            if (spriteRenderer != null) spriteRenderer.sortingOrder = normalSortingOrder;
            bool playing = GameManager.Instance != null && GameManager.Instance.IsPlaying;
            RecycleBin bin = playing ? RecycleBin.FindBinBelow(transform.position) : null;
            if (bin != null)
            {
                // Sobre un tacho: se suelta y cae con gravedad.
                targetBin = bin;
                SetState(ItemState.Falling);
                body.AddForce(Vector3.down * 1.5f, ForceMode.VelocityChange);
            }
            else
            {
                SetState(ItemState.Returning);
                if (AudioManager.Instance != null) AudioManager.Instance.PlayDrop();
            }
        }

        // ------------------------------------------------------------------
        // Bomba, escape y limpieza
        // ------------------------------------------------------------------

        /// <summary>El jugador presionó la bomba: explota una sola vez.</summary>
        public void Explode()
        {
            if (State == ItemState.Resolved || !IsBomb) return;
            SetState(ItemState.Resolved); // bandera "ya resuelto": nunca quita dos vidas
            if (itemCollider != null) itemCollider.enabled = false;
            if (GameManager.Instance != null) GameManager.Instance.OnBombExploded(transform.position);
            Destroy(gameObject);
        }

        private void Escape()
        {
            SetState(ItemState.Resolved);
            if (GameManager.Instance != null) GameManager.Instance.OnItemEscaped(this);
            Destroy(gameObject);
        }

        /// <summary>Lo saca del juego sin consecuencias (fin de nivel, menú).</summary>
        public void RemoveFromGame()
        {
            if (State != ItemState.Resolved) SetState(ItemState.Resolved);
            Destroy(gameObject);
        }

        /// <summary>Empuje de una explosión cercana (solo afecta a objetos con física activa).</summary>
        public void ApplyExplosion(float force, Vector3 position, float radius)
        {
            if (body != null && !body.isKinematic) body.AddExplosionForce(force, position, radius, 0.5f, ForceMode.Impulse);
        }

        private IEnumerator ShrinkAndDestroy()
        {
            Vector3 start = transform.localScale;
            float t = 0f;
            while (t < enterBinDuration)
            {
                t += Time.unscaledDeltaTime;
                transform.localScale = Vector3.Lerp(start, Vector3.zero, Mathf.Clamp01(t / enterBinDuration));
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
