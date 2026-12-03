using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace EcoSorter3D
{
    /// <summary>Estados del juego.</summary>
    public enum GameState
    {
        Menu,
        HowToPlay,
        Playing,
        Paused,
        LevelComplete,
        Victory,
        GameOver
    }

    /// <summary>
    /// Cerebro del juego (patrón SINGLETON). Controla los estados, niveles, puntaje, vidas y récord.
    /// Publica eventos (patrón OBSERVER, ver GameEvents) para que la UI, el NPC, la iluminación
    /// y el parque reaccionen sin depender directamente de este script.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Partida")]
        public int maxLives = 3;
        public int livesRecoveredOnLevelComplete = 1;
        public LevelConfig[] levels;

        [Header("Cinta en el menú")]
        public float menuBeltSpeed = 0.6f;

        [Header("Referencias")]
        public UIManager ui;
        public TrashSpawner spawner;
        public CameraShake cameraShake;

        [Header("Tiempos (segundos)")]
        public float levelBannerDuration = 2f;
        public float endPanelDelay = 1.0f;

        [Header("Sacudida de cámara")]
        public float mistakeShakeDuration = 0.25f;
        public float mistakeShakeMagnitude = 0.12f;
        public float bombShakeDuration = 0.5f;
        public float bombShakeMagnitude = 0.3f;

        [Header("Explosión (física)")]
        public float explosionForce = 6f;
        public float explosionRadius = 3f;

        [Header("Textos flotantes")]
        public Color correctColor = new Color(0.45f, 0.95f, 0.4f);
        public Color mistakeColor = new Color(1f, 0.35f, 0.3f);
        public Color hintColor = new Color(1f, 0.88f, 0.3f);
        public string lifeLostText = "-1 Vida";
        public string hintText = "¡Era aquí!";

        [Header("Récord")]
        public string recordKey = "EcoSorter3D_Record";

        public GameState State { get; private set; }
        public bool IsPlaying { get { return State == GameState.Playing; } }
        public int Score { get; private set; }
        public int Lives { get; private set; }
        public int LevelPoints { get; private set; }
        public int LevelIndex { get; private set; }
        public LevelConfig CurrentLevel { get; private set; }
        public float CurrentSpeed { get; private set; }
        public int Record { get { return PlayerPrefs.GetInt(recordKey, 0); } }

        public float BeltSpeed
        {
            get
            {
                if (State == GameState.Menu || State == GameState.HowToPlay || CurrentLevel == null) return menuBeltSpeed;
                return CurrentSpeed;
            }
        }

        private float levelTime;
        private Coroutine endRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            Lives = maxLives;
            GoToMainMenu();
        }

        private void Update()
        {
            if (EscapePressed())
            {
                if (State == GameState.Playing) PauseGame();
                else if (State == GameState.Paused) ResumeGame();
            }

            if (State != GameState.Playing || CurrentLevel == null) return;
            levelTime += Time.deltaTime;
            CurrentSpeed = Mathf.Min(CurrentLevel.initialSpeed + CurrentLevel.speedIncreasePerSecond * levelTime, CurrentLevel.maxSpeed);
        }

        private static bool EscapePressed()
        {
            bool pressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) pressed = true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape)) pressed = true;
#endif
            return pressed;
        }

        private void SetState(GameState next)
        {
            State = next;
            GameEvents.RaiseStateChanged(next);
        }

        // ------------------------------------------------------------------
        // Botones
        // ------------------------------------------------------------------

        public void PlayGame()
        {
            Score = 0;
            Lives = maxLives;
            StartLevel(0);
        }

        public void ShowHowToPlay()
        {
            StopEndRoutine();
            SetState(GameState.HowToPlay);
        }

        public void CloseHowToPlay() { GoToMainMenu(); }

        public void PauseGame()
        {
            if (State != GameState.Playing) return;
            Time.timeScale = 0f;
            SetState(GameState.Paused);
        }

        public void ResumeGame()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }

        public void RetryGame()
        {
            Time.timeScale = 1f;
            PlayGame();
        }

        public void NextLevel()
        {
            if (State != GameState.LevelComplete) return;
            Lives = Mathf.Min(maxLives, Lives + livesRecoveredOnLevelComplete);
            StartLevel(LevelIndex + 1);
        }

        public void GoToMainMenu()
        {
            StopEndRoutine();
            Time.timeScale = 1f;
            CurrentLevel = null;
            if (spawner != null) spawner.Stop();
            ClearItems(false);
            SetState(GameState.Menu);
        }

        public void ToggleMute()
        {
            if (AudioManager.Instance == null) return;
            AudioManager.Instance.ToggleMute();
            if (ui != null) ui.SetMuted(AudioManager.Instance.IsMuted);
        }

        // ------------------------------------------------------------------
        // Niveles
        // ------------------------------------------------------------------

        private void StartLevel(int index)
        {
            StopEndRoutine();
            if (levels == null || levels.Length == 0)
            {
                Debug.LogError("[EcoSorter3D] El GameManager no tiene niveles asignados.");
                return;
            }
            LevelIndex = Mathf.Clamp(index, 0, levels.Length - 1);
            CurrentLevel = levels[LevelIndex];
            LevelPoints = 0;
            levelTime = 0f;
            CurrentSpeed = CurrentLevel.initialSpeed;
            Time.timeScale = 1f;
            ClearItems(false);

            SetState(GameState.Playing);
            GameEvents.RaiseLevelStarted(LevelIndex + 1, CurrentLevel);
            GameEvents.RaiseScoreChanged(Score);
            GameEvents.RaiseProgressChanged(LevelPoints, CurrentLevel.pointsToComplete);
            GameEvents.RaiseLivesChanged(Lives, maxLives);

            if (spawner != null) spawner.BeginLevel(CurrentLevel, levelBannerDuration);
        }

        private void CompleteLevel()
        {
            bool isLast = LevelIndex >= levels.Length - 1;
            if (spawner != null) spawner.Stop();
            ClearItems(true);
            SetState(isLast ? GameState.Victory : GameState.LevelComplete);

            if (isLast)
            {
                bool newRecord = SaveRecordIfNeeded();
                if (AudioManager.Instance != null) AudioManager.Instance.PlayVictory();
                endRoutine = StartCoroutine(ShowPanelAfterDelay(() => ui.ShowVictory(Score, Record, newRecord)));
            }
            else
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlayLevelComplete();
                bool canRecover = Lives < maxLives && livesRecoveredOnLevelComplete > 0;
                endRoutine = StartCoroutine(ShowPanelAfterDelay(() => ui.ShowLevelComplete(LevelIndex + 1, Score, canRecover)));
            }
        }

        private void TriggerGameOver()
        {
            if (spawner != null) spawner.Stop();
            SetState(GameState.GameOver);
            bool newRecord = SaveRecordIfNeeded();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayGameOver();
            endRoutine = StartCoroutine(ShowPanelAfterDelay(() => ui.ShowGameOver(Score, Record, newRecord)));
        }

        private IEnumerator ShowPanelAfterDelay(System.Action showPanel)
        {
            yield return new WaitForSecondsRealtime(endPanelDelay);
            ClearItems(false);
            Time.timeScale = 0f;
            if (ui != null && showPanel != null) showPanel();
            endRoutine = null;
        }

        private void StopEndRoutine()
        {
            if (endRoutine != null)
            {
                StopCoroutine(endRoutine);
                endRoutine = null;
            }
        }

        private bool SaveRecordIfNeeded()
        {
            if (Score <= Record) return false;
            PlayerPrefs.SetInt(recordKey, Score);
            PlayerPrefs.Save();
            return true;
        }

        private void ClearItems(bool withEffect)
        {
            List<TrashItem> copy = new List<TrashItem>(TrashItem.ActiveItems);
            foreach (TrashItem item in copy)
            {
                if (item == null) continue;
                if (withEffect && !item.IsResolved && EffectsManager.Instance != null) EffectsManager.Instance.Confetti(item.transform.position);
                item.RemoveFromGame();
            }
        }

        // ------------------------------------------------------------------
        // Eventos de los objetos
        // ------------------------------------------------------------------

        public void OnItemSorted(TrashItem item, RecycleBin bin, bool correct)
        {
            if (!IsPlaying) return;
            Vector3 textPos = bin.MouthPosition + Vector3.up * 0.6f;
            EffectsManager fx = EffectsManager.Instance;
            GameEvents.RaiseItemSorted(correct);

            if (correct)
            {
                bin.PlayCorrectFeedback();
                if (fx != null)
                {
                    fx.Confetti(bin.MouthPosition);
                    fx.ShowText(textPos, "+" + item.Points, correctColor);
                }
                if (AudioManager.Instance != null) AudioManager.Instance.PlayCorrect();
                AddScore(item.Points);
            }
            else
            {
                bin.PlayWrongFeedback();
                RecycleBin rightBin = RecycleBin.FindForType(item.Data.type);
                if (rightBin != null)
                {
                    rightBin.PlayHintFeedback();
                    if (fx != null) fx.ShowText(rightBin.MouthPosition + Vector3.up * 0.2f, hintText, hintColor);
                }
                LoseLife(textPos, false);
            }
        }

        public void OnItemEscaped(TrashItem item)
        {
            if (!IsPlaying || item.IsBomb) return; // dejar pasar una bomba no quita vida
            if (item.Mode == ItemMode.Fast && (CurrentLevel == null || !CurrentLevel.fastItemsPenalizeOnMiss)) return;
            LoseLife(item.transform.position + new Vector3(-1.2f, 0.8f, 0f), false);
        }

        public void OnBombExploded(Vector3 position)
        {
            if (!IsPlaying) return;
            if (EffectsManager.Instance != null) EffectsManager.Instance.Explosion(position);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayExplosion();
            // Física: empuja a los objetos que están en el aire cerca de la explosión.
            foreach (TrashItem other in TrashItem.ActiveItems) other.ApplyExplosion(explosionForce, position, explosionRadius);
            GameEvents.RaiseBombExploded(position);
            LoseLife(position + Vector3.up * 0.8f, true);
        }

        private void AddScore(int points)
        {
            Score += points;
            LevelPoints += points;
            GameEvents.RaiseScoreChanged(Score);
            GameEvents.RaiseProgressChanged(LevelPoints, CurrentLevel.pointsToComplete);
            if (LevelPoints >= CurrentLevel.pointsToComplete) CompleteLevel();
        }

        private void LoseLife(Vector3 textPosition, bool isBomb)
        {
            Lives = Mathf.Max(0, Lives - 1);
            if (EffectsManager.Instance != null) EffectsManager.Instance.ShowText(textPosition, lifeLostText, mistakeColor);
            if (!isBomb && AudioManager.Instance != null) AudioManager.Instance.PlayWrong();
            if (cameraShake != null)
            {
                if (isBomb) cameraShake.Shake(bombShakeDuration, bombShakeMagnitude);
                else cameraShake.Shake(mistakeShakeDuration, mistakeShakeMagnitude);
            }
            GameEvents.RaiseLivesChanged(Lives, maxLives);
            if (Lives <= 0) TriggerGameOver();
        }
    }
}
