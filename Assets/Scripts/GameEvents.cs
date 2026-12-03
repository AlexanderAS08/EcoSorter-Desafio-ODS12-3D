using System;
using UnityEngine;

namespace EcoSorter3D
{
    /// <summary>
    /// Patrón OBSERVER: eventos globales del juego.
    /// El GameManager los publica y otros sistemas (UI, NPC, iluminación, limpieza del parque)
    /// se suscriben sin conocerse entre sí. Así el código queda desacoplado.
    /// </summary>
    public static class GameEvents
    {
        /// <summary>Cambió el estado del juego (menú, jugando, pausa...).</summary>
        public static event Action<GameState> StateChanged;
        /// <summary>Empezó un nivel: número (1, 2...) y su configuración.</summary>
        public static event Action<int, LevelConfig> LevelStarted;
        /// <summary>Cambió el puntaje total.</summary>
        public static event Action<int> ScoreChanged;
        /// <summary>Cambiaron las vidas: actuales y máximas.</summary>
        public static event Action<int, int> LivesChanged;
        /// <summary>Cambió el progreso del nivel: puntos del nivel y meta.</summary>
        public static event Action<int, int> ProgressChanged;
        /// <summary>Se clasificó un residuo: true si fue correcto.</summary>
        public static event Action<bool> ItemSorted;
        /// <summary>Explotó una bomba en esta posición.</summary>
        public static event Action<Vector3> BombExploded;

        public static void RaiseStateChanged(GameState state) { if (StateChanged != null) StateChanged(state); }
        public static void RaiseLevelStarted(int number, LevelConfig config) { if (LevelStarted != null) LevelStarted(number, config); }
        public static void RaiseScoreChanged(int score) { if (ScoreChanged != null) ScoreChanged(score); }
        public static void RaiseLivesChanged(int lives, int max) { if (LivesChanged != null) LivesChanged(lives, max); }
        public static void RaiseProgressChanged(int current, int target) { if (ProgressChanged != null) ProgressChanged(current, target); }
        public static void RaiseItemSorted(bool correct) { if (ItemSorted != null) ItemSorted(correct); }
        public static void RaiseBombExploded(Vector3 position) { if (BombExploded != null) BombExploded(position); }
    }
}
