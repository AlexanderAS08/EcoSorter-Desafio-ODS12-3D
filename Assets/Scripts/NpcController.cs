using UnityEngine;

namespace EcoSorter3D
{
    /// <summary>Estados de la IA del vecino descuidado.</summary>
    public enum NpcState
    {
        Esperar,    // quieto, mirando al jugador
        Caminar,    // pasea a un punto al azar detrás de la cinta
        Lanzar,     // toma impulso y lanza basura a la cinta
        Asustado,   // huye corriendo después de una explosión
        Celebrar    // salta cuando el jugador completa un nivel
    }

    /// <summary>
    /// IA de NPC con MÁQUINA DE ESTADOS FINITOS (FSM).
    /// Cada estado tiene su entrada (Enter), su lógica por cuadro (Update) y sus transiciones.
    /// Reacciona a eventos del juego (patrón Observer): bombas y nivel completado.
    /// La animación de caminar, lanzar, huir y saltar es procedural (sin clips de animación).
    /// </summary>
    public class NpcController : MonoBehaviour
    {
        [Header("Referencias")]
        public TrashSpawner spawner;
        public Transform model;
        public Transform leftLeg;
        public Transform rightLeg;
        public Transform leftArm;
        public Transform rightArm;
        [Tooltip("Punto desde donde sale la basura lanzada.")]
        public Transform hand;

        [Header("Movimiento")]
        public float walkSpeed = 1.4f;
        public float scaredSpeed = 4.2f;
        public float minX = -5.5f;
        public float maxX = 5.5f;
        public Vector2 idleTimeRange = new Vector2(1.2f, 3f);

        [Header("Lanzamiento")]
        [Tooltip("Tiempo tomando impulso antes de soltar la basura.")]
        public float throwWindup = 0.55f;
        public float throwRecover = 0.45f;
        public float flightTime = 0.9f;
        [Tooltip("Rango de X (visible) donde puede caer la basura en la cinta.")]
        public Vector2 landingRangeX = new Vector2(-5f, 2.5f);

        [Header("Otros estados")]
        public float scaredDuration = 2.2f;
        public float celebrateDuration = 2.5f;

        public NpcState State { get; private set; }

        private float stateTime;
        private float idleDuration;
        private float targetX;
        private float nextThrowTime;
        private bool thrownThisState;
        private float walkCycle;

        private void OnEnable()
        {
            GameEvents.BombExploded += HandleBomb;
            GameEvents.StateChanged += HandleGameState;
            GameEvents.LevelStarted += HandleLevelStarted;
        }

        private void OnDisable()
        {
            GameEvents.BombExploded -= HandleBomb;
            GameEvents.StateChanged -= HandleGameState;
            GameEvents.LevelStarted -= HandleLevelStarted;
        }

        private void Start()
        {
            ChangeState(NpcState.Esperar);
        }

        // ------------------------------------------------------------------
        // Máquina de estados
        // ------------------------------------------------------------------

        public void ChangeState(NpcState next)
        {
            State = next;
            stateTime = 0f;
            // Entrada (Enter) de cada estado
            switch (next)
            {
                case NpcState.Esperar:
                    idleDuration = Random.Range(idleTimeRange.x, idleTimeRange.y);
                    break;
                case NpcState.Caminar:
                    targetX = Random.Range(minX, maxX);
                    break;
                case NpcState.Lanzar:
                    thrownThisState = false;
                    break;
                case NpcState.Asustado:
                    // Huye hacia el extremo más lejano.
                    targetX = transform.position.x < 0f ? maxX : minX;
                    break;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            stateTime += dt;

            switch (State)
            {
                case NpcState.Esperar: UpdateWaiting(); break;
                case NpcState.Caminar: UpdateWalking(dt); break;
                case NpcState.Lanzar: UpdateThrowing(); break;
                case NpcState.Asustado: UpdateScared(dt); break;
                case NpcState.Celebrar: UpdateCelebrating(); break;
            }
        }

        private void UpdateWaiting()
        {
            Face(180f); // mira hacia el jugador
            Pose(0f, 0f, 0f, 0f, 0f);
            if (stateTime < idleDuration) return;
            ChangeState(CanThrow() ? NpcState.Lanzar : NpcState.Caminar);
        }

        private void UpdateWalking(float dt)
        {
            if (MoveTowardsX(targetX, walkSpeed, dt))
            {
                ChangeState(CanThrow() ? NpcState.Lanzar : NpcState.Esperar);
                return;
            }
            float swing = Mathf.Sin(walkCycle) * 30f;
            Pose(swing, -swing, -swing, swing, Mathf.Abs(Mathf.Sin(walkCycle)) * 0.05f);
        }

        private void UpdateThrowing()
        {
            Face(180f); // mira hacia la cinta (y hacia el jugador)
            if (stateTime < throwWindup)
            {
                // Toma impulso: brazo derecho hacia atrás.
                float k = stateTime / throwWindup;
                Pose(0f, 0f, 0f, Mathf.Lerp(0f, 150f, k), 0f);
                return;
            }
            if (!thrownThisState)
            {
                thrownThisState = true;
                ThrowTrash();
            }
            Pose(0f, 0f, 0f, -60f, 0f);
            if (stateTime > throwWindup + throwRecover) ChangeState(NpcState.Esperar);
        }

        private void UpdateScared(float dt)
        {
            float swing = Mathf.Sin(walkCycle) * 45f;
            Pose(swing, -swing, 170f, 170f, Mathf.Abs(Mathf.Sin(walkCycle)) * 0.08f); // corre con las manos arriba
            bool arrived = MoveTowardsX(targetX, scaredSpeed, dt);
            if (arrived || stateTime > scaredDuration) ChangeState(NpcState.Esperar);
        }

        private void UpdateCelebrating()
        {
            Face(180f);
            float jump = Mathf.Abs(Mathf.Sin(stateTime * 8f)) * 0.35f;
            Pose(0f, 0f, 160f, 160f, jump);
            if (stateTime > celebrateDuration) ChangeState(NpcState.Esperar);
        }

        // ------------------------------------------------------------------
        // Decisiones y acciones
        // ------------------------------------------------------------------

        private bool CanThrow()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying || gm.CurrentLevel == null || !gm.CurrentLevel.npcThrowsTrash) return false;
            return Time.time >= nextThrowTime;
        }

        private void ScheduleNextThrow()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.CurrentLevel == null) return;
            nextThrowTime = Time.time + Random.Range(gm.CurrentLevel.npcThrowIntervalMin, gm.CurrentLevel.npcThrowIntervalMax);
        }

        private void ThrowTrash()
        {
            ScheduleNextThrow();
            ConveyorBelt belt = ConveyorBelt.Instance;
            if (spawner == null || belt == null || hand == null) return;
            TrashData data = spawner.PickNormalItem();
            if (data == null) return;
            float landX = Mathf.Clamp(transform.position.x + Random.Range(-1.5f, 1.5f), landingRangeX.x, landingRangeX.y);
            Vector3 target = new Vector3(landX, belt.itemY, belt.beltZ);
            spawner.SpawnThrown(data, hand.position, target, flightTime);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayThrow();
        }

        /// <summary>Camina hacia una X. Devuelve true al llegar.</summary>
        private bool MoveTowardsX(float x, float speed, float dt)
        {
            Vector3 p = transform.position;
            float dir = Mathf.Sign(x - p.x);
            Face(dir > 0f ? 90f : -90f);
            p.x = Mathf.MoveTowards(p.x, x, speed * dt);
            transform.position = p;
            walkCycle += dt * speed * 6f;
            return Mathf.Abs(p.x - x) < 0.02f;
        }

        private void Face(float yaw)
        {
            Quaternion target = Quaternion.Euler(0f, yaw, 0f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, 540f * Time.deltaTime);
        }

        /// <summary>Pose procedural: piernas, brazos y salto (rotación en X de cada pivote; brazo positivo = hacia atrás).</summary>
        private void Pose(float leftLegX, float rightLegX, float leftArmX, float rightArmX, float bounce)
        {
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(leftLegX, 0f, 0f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(rightLegX, 0f, 0f);
            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(leftArmX, 0f, 0f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(rightArmX, 0f, 0f);
            if (model != null) model.localPosition = new Vector3(0f, bounce, 0f);
        }

        // ------------------------------------------------------------------
        // Reacciones a eventos (Observer)
        // ------------------------------------------------------------------

        private void HandleBomb(Vector3 position)
        {
            ChangeState(NpcState.Asustado);
        }

        private void HandleGameState(GameState state)
        {
            if (state == GameState.LevelComplete || state == GameState.Victory) ChangeState(NpcState.Celebrar);
            else if (state == GameState.Menu) ChangeState(NpcState.Esperar);
        }

        private void HandleLevelStarted(int number, LevelConfig config)
        {
            // Da unos segundos de calma al empezar el nivel.
            nextThrowTime = Time.time + Random.Range(config.npcThrowIntervalMin, config.npcThrowIntervalMax) * 0.5f + 2f;
        }
    }
}
