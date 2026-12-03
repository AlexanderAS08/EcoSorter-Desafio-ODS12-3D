using UnityEngine;

namespace EcoSorter3D
{
    /// <summary>
    /// Fábrica de residuos: crea los objetos al inicio de la cinta según el LevelConfig
    /// y también los que lanza el NPC. El intervalo se acorta cuando la cinta acelera
    /// para que la separación entre objetos se mantenga.
    /// </summary>
    public class TrashSpawner : MonoBehaviour
    {
        [Header("Prefab")]
        public TrashItem itemPrefab;

        [Header("Separación")]
        [Tooltip("Distancia mínima (m) entre el último objeto y el punto de aparición.")]
        public float minDistanceBetweenItems = 1.6f;
        public float spacingRetryDelay = 0.05f;

        [Header("Aviso de objeto dorado")]
        public GameObject warningIndicator;
        public float warningDuration = 0.8f;
        public float warningBlinkInterval = 0.1f;

        private LevelConfig level;
        private bool running;
        private float startDelay;
        private float timer;
        private bool lastWasBomb;
        private bool fastPending;
        private float fastTimer;
        private TrashData pendingFastData;
        private TrashItem lastSpawned;

        private void Awake()
        {
            SetWarning(false);
        }

        public void BeginLevel(LevelConfig config, float delay)
        {
            level = config;
            running = config != null;
            startDelay = delay;
            timer = 0f;
            lastWasBomb = false;
            fastPending = false;
            lastSpawned = null;
            SetWarning(false);
        }

        public void Stop()
        {
            running = false;
            fastPending = false;
            SetWarning(false);
        }

        private void Update()
        {
            if (!running || level == null) return;
            GameManager gm = GameManager.Instance;
            ConveyorBelt belt = ConveyorBelt.Instance;
            if (gm == null || belt == null || !gm.IsPlaying) return;

            float dt = Time.deltaTime;
            if (startDelay > 0f)
            {
                startDelay -= dt;
                return;
            }

            // Aviso parpadeante antes del objeto dorado.
            if (fastPending)
            {
                fastTimer -= dt;
                SetWarning(Mathf.Repeat(fastTimer, warningBlinkInterval * 2f) > warningBlinkInterval);
                if (fastTimer <= 0f)
                {
                    fastPending = false;
                    SetWarning(false);
                    SpawnOnBelt(pendingFastData, ItemMode.Fast);
                }
                return;
            }

            timer -= dt;
            if (timer > 0f) return;

            // Mantiene la separación: espera si el último objeto sigue muy cerca del inicio.
            if (lastSpawned != null && lastSpawned.State == ItemState.OnBelt &&
                lastSpawned.transform.position.x - belt.spawnX < minDistanceBetweenItems)
            {
                timer = spacingRetryDelay;
                return;
            }

            ChooseAndSpawn();
            timer = CurrentInterval(gm.CurrentSpeed);
        }

        private float CurrentInterval(float currentSpeed)
        {
            float ratio = level.initialSpeed / Mathf.Max(0.01f, currentSpeed);
            return Mathf.Clamp(level.spawnInterval * ratio, level.minSpawnInterval, level.spawnInterval);
        }

        private void ChooseAndSpawn()
        {
            bool hasBombs = level.bombItems != null && level.bombItems.Length > 0 && level.bombChance > 0f;
            if (hasBombs && !lastWasBomb && Random.value < level.bombChance)
            {
                SpawnOnBelt(Pick(level.bombItems), ItemMode.Bomb);
                lastWasBomb = true; // nunca dos bombas seguidas
                return;
            }
            lastWasBomb = false;

            bool hasFast = level.fastItems != null && level.fastItems.Length > 0 && level.fastItemChance > 0f;
            if (hasFast && Random.value < level.fastItemChance)
            {
                pendingFastData = Pick(level.fastItems);
                if (pendingFastData != null)
                {
                    fastPending = true;
                    fastTimer = warningDuration;
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayWarning();
                    return;
                }
            }

            SpawnOnBelt(Pick(level.normalItems), ItemMode.Normal);
        }

        /// <summary>Elige un residuo normal al azar del nivel actual (lo usa el NPC).</summary>
        public TrashData PickNormalItem()
        {
            return level != null ? Pick(level.normalItems) : null;
        }

        private static TrashData Pick(TrashData[] list)
        {
            if (list == null || list.Length == 0) return null;
            return list[Random.Range(0, list.Length)];
        }

        private TrashItem Create(TrashData data, ItemMode mode, Vector3 position)
        {
            if (data == null || itemPrefab == null || level == null) return null;
            TrashItem item = Instantiate(itemPrefab, position, Quaternion.identity);
            float speedMult = mode == ItemMode.Fast ? level.fastSpeedMultiplier : 1f;
            int points = mode == ItemMode.Fast ? level.fastItemPoints : data.points;
            item.Init(data, mode, speedMult, points);
            return item;
        }

        private void SpawnOnBelt(TrashData data, ItemMode mode)
        {
            ConveyorBelt belt = ConveyorBelt.Instance;
            if (belt == null) return;
            TrashItem item = Create(data, mode, new Vector3(belt.spawnX, belt.itemY, belt.beltZ));
            if (item != null) lastSpawned = item;
        }

        /// <summary>
        /// Crea un residuo en la mano del NPC y lo lanza en tiro parabólico
        /// para que caiga sobre la cinta en 'target' tras 'flightTime' segundos.
        /// </summary>
        public TrashItem SpawnThrown(TrashData data, Vector3 from, Vector3 target, float flightTime)
        {
            TrashItem item = Create(data, ItemMode.Normal, from);
            if (item == null) return null;
            // v = d / t - g * t / 2  (física de tiro parabólico)
            float t = Mathf.Max(0.2f, flightTime);
            Vector3 velocity = (target - from) / t - Physics.gravity * (0.5f * t);
            item.Launch(velocity);
            return item;
        }

        private void SetWarning(bool visible)
        {
            if (warningIndicator != null && warningIndicator.activeSelf != visible) warningIndicator.SetActive(visible);
        }
    }
}
