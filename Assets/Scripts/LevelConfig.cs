using UnityEngine;

namespace EcoSorter3D
{
    /// <summary>
    /// Configuración de un nivel (ScriptableObject). Cambia estos valores para ajustar la dificultad,
    /// el comportamiento del NPC y la iluminación sin tocar código. Velocidades en metros por segundo.
    /// </summary>
    [CreateAssetMenu(fileName = "NuevoNivel", menuName = "EcoSorter 3D/Level Config")]
    public class LevelConfig : ScriptableObject
    {
        [Header("General")]
        public string levelName = "Introducción";
        [Tooltip("Puntos que hay que ganar en este nivel para completarlo.")]
        public int pointsToComplete = 100;

        [Header("Velocidad de la cinta (m/s)")]
        public float initialSpeed = 1.2f;
        public float speedIncreasePerSecond = 0.012f;
        public float maxSpeed = 1.7f;

        [Header("Aparición de objetos (segundos)")]
        [Tooltip("Intervalo entre objetos a la velocidad inicial. Se acorta al acelerar para mantener la separación.")]
        public float spawnInterval = 2.6f;
        public float minSpawnInterval = 1.6f;

        [Header("Bombas")]
        [Range(0f, 1f)] public float bombChance = 0f;

        [Header("Objetos dorados súper rápidos")]
        [Range(0f, 1f)] public float fastItemChance = 0f;
        public float fastSpeedMultiplier = 2.2f;
        public int fastItemPoints = 30;
        [Tooltip("Si está activo, dejar pasar un objeto dorado quita una vida.")]
        public bool fastItemsPenalizeOnMiss = false;

        [Header("NPC: vecino descuidado")]
        public bool npcThrowsTrash = true;
        [Tooltip("Segundos mínimos y máximos entre cada basura que lanza el NPC.")]
        public float npcThrowIntervalMin = 9f;
        public float npcThrowIntervalMax = 14f;

        [Header("Iluminación del nivel")]
        public Color sunColor = new Color(1f, 0.96f, 0.86f);
        public float sunIntensity = 1.15f;
        public Vector3 sunRotation = new Vector3(50f, -30f, 0f);
        public Color ambientSky = new Color(0.62f, 0.74f, 0.9f);
        public Color ambientEquator = new Color(0.55f, 0.62f, 0.55f);
        public Color ambientGround = new Color(0.32f, 0.3f, 0.26f);
        public Color fogColor = new Color(0.72f, 0.84f, 0.92f);
        [Tooltip("Enciende los faroles del parque.")]
        public bool lampsOn = false;

        [Header("Listas de objetos")]
        public TrashData[] normalItems;
        public TrashData[] bombItems;
        public TrashData[] fastItems;
    }
}
