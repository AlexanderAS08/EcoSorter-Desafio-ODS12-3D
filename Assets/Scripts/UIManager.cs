using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSorter3D
{
    /// <summary>
    /// Controla toda la interfaz: paneles, HUD, banner de nivel, corazones, destello rojo y datos educativos.
    /// El HUD se actualiza escuchando los eventos del juego (patrón OBSERVER, ver GameEvents).
    /// Todas las referencias las asigna el constructor (EcoSorter 3D > Construir juego).
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("Paneles")]
        public GameObject mainMenuPanel;
        public GameObject howToPlayPanel;
        public GameObject hudPanel;
        public GameObject pausePanel;
        public GameObject levelCompletePanel;
        public GameObject victoryPanel;
        public GameObject gameOverPanel;

        [Header("HUD")]
        public TMP_Text scoreText;
        public TMP_Text levelText;
        public TMP_Text progressText;
        public RectTransform progressFill;
        public RectTransform heartsContainer;
        public Image heartTemplate;
        public Sprite heartFullSprite;
        public Sprite heartEmptySprite;
        public GameObject pauseButton;
        public float scorePunchScale = 1.3f;
        public float scorePunchDuration = 0.2f;

        [Header("Botón de sonido")]
        public Image muteIcon;
        public Sprite soundOnSprite;
        public Sprite soundOffSprite;

        [Header("Menú principal")]
        public TMP_Text menuRecordText;

        [Header("Banner de nivel")]
        public CanvasGroup bannerGroup;
        public TMP_Text bannerTitle;
        public TMP_Text bannerSubtitle;

        [Header("Nivel completado")]
        public TMP_Text levelCompleteTitle;
        public TMP_Text levelCompleteScoreText;
        public TMP_Text levelCompleteLifeText;
        public TMP_Text levelCompleteFactText;

        [Header("Victoria")]
        public TMP_Text victoryScoreText;
        public TMP_Text victoryRecordText;
        public GameObject victoryNewRecord;
        public TMP_Text victoryFactText;

        [Header("Game Over")]
        public TMP_Text gameOverScoreText;
        public TMP_Text gameOverRecordText;
        public GameObject gameOverNewRecord;
        public TMP_Text gameOverFactText;

        [Header("Destello de daño")]
        public Image damageFlash;
        public float flashAlpha = 0.45f;
        public float flashDuration = 0.35f;

        [Header("Datos educativos del ODS 12")]
        [TextArea(2, 4)]
        public string[] facts =
        {
            "Una botella de plástico puede tardar hasta 500 años en degradarse.",
            "Una lata de aluminio puede durar unos 200 años en el ambiente, pero se puede reciclar una y otra vez.",
            "Reciclar aluminio ahorra cerca del 95 % de la energía necesaria para fabricarlo desde cero.",
            "Una bolsa plástica se usa unos minutos, pero puede durar cientos de años en la naturaleza.",
            "Las colillas de cigarro tienen sustancias tóxicas que contaminan el suelo y el agua.",
            "Con los residuos orgánicos se hace compost, un abono natural para plantas y huertos.",
            "Alrededor de un tercio de los alimentos que se producen en el mundo se pierde o se desperdicia.",
            "El ODS 12 busca garantizar modalidades de consumo y producción sostenibles.",
            "Reducir, reutilizar y reciclar: reducir es siempre lo que más ayuda al planeta.",
            "Separar tus residuos en casa facilita el trabajo de los recicladores y evita que la basura llegue a ríos y mares.",
            "Un pañal desechable puede tardar cientos de años en degradarse.",
            "En el Perú, la NTP 900.058 define los colores de los tachos para separar residuos.",
            "Usar una botella reutilizable evita cientos de botellas descartables al año.",
            "Los metales pueden reciclarse muchas veces sin perder su calidad.",
            "Reparar, donar o vender lo que ya no usas alarga su vida útil y reduce la basura."
        };

        private Image[] hearts = new Image[0];
        private Coroutine bannerRoutine;
        private Coroutine flashRoutine;
        private Coroutine punchRoutine;
        private int lastFactIndex = -1;

        private void Awake()
        {
            // Sonido de clic para todos los botones.
            Button[] buttons = GetComponentsInChildren<Button>(true);
            foreach (Button b in buttons)
            {
                b.onClick.AddListener(PlayClick);
            }
            if (bannerGroup != null) bannerGroup.gameObject.SetActive(false);
            if (damageFlash != null) SetFlashAlpha(0f);
            if (heartTemplate != null) heartTemplate.gameObject.SetActive(false);
        }

        private void Start()
        {
            SetMuted(AudioManager.Instance != null && AudioManager.Instance.IsMuted);
        }

        // ------------------------------------------------------------------
        // Suscripción a eventos (Observer)
        // ------------------------------------------------------------------

        private GameState lastState = GameState.Menu;
        private int lastLives = -1;

        private void OnEnable()
        {
            GameEvents.StateChanged += HandleState;
            GameEvents.LevelStarted += HandleLevelStarted;
            GameEvents.ScoreChanged += HandleScore;
            GameEvents.LivesChanged += HandleLives;
            GameEvents.ProgressChanged += SetProgress;
        }

        private void OnDisable()
        {
            GameEvents.StateChanged -= HandleState;
            GameEvents.LevelStarted -= HandleLevelStarted;
            GameEvents.ScoreChanged -= HandleScore;
            GameEvents.LivesChanged -= HandleLives;
            GameEvents.ProgressChanged -= SetProgress;
        }

        private void HandleState(GameState state)
        {
            switch (state)
            {
                case GameState.Menu:
                    ShowMainMenu(GameManager.Instance != null ? GameManager.Instance.Record : 0);
                    break;
                case GameState.HowToPlay:
                    ShowHowToPlay();
                    break;
                case GameState.Playing:
                    if (lastState == GameState.Paused) ShowPause(false);
                    else ShowGameplay();
                    break;
                case GameState.Paused:
                    ShowPause(true);
                    break;
                case GameState.LevelComplete:
                case GameState.Victory:
                case GameState.GameOver:
                    SetActive(pauseButton, false); // los paneles finales los muestra el GameManager tras una pausa
                    break;
            }
            lastState = state;
        }

        private void HandleLevelStarted(int number, LevelConfig config)
        {
            SetLevel(number, config.levelName);
            float duration = GameManager.Instance != null ? GameManager.Instance.levelBannerDuration : 2f;
            ShowLevelBanner(number, config.levelName, duration);
        }

        private void HandleScore(int score)
        {
            SetScore(score, score > 0);
        }

        private void HandleLives(int lives, int max)
        {
            if (hearts.Length != max) BuildHearts(max);
            SetLives(lives, max);
            if (lastLives >= 0 && lives < lastLives) FlashDamage();
            lastLives = lives;
        }

        private static void PlayClick()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
        }

        // ------------------------------------------------------------------
        // Paneles
        // ------------------------------------------------------------------

        private void HideAllPanels()
        {
            SetActive(mainMenuPanel, false);
            SetActive(howToPlayPanel, false);
            SetActive(hudPanel, false);
            SetActive(pausePanel, false);
            SetActive(levelCompletePanel, false);
            SetActive(victoryPanel, false);
            SetActive(gameOverPanel, false);
            if (bannerGroup != null) bannerGroup.gameObject.SetActive(false);
        }

        private static void SetActive(GameObject go, bool active)
        {
            if (go != null) go.SetActive(active);
        }

        public void ShowMainMenu(int record)
        {
            HideAllPanels();
            SetActive(mainMenuPanel, true);
            if (menuRecordText != null) menuRecordText.text = "Récord: " + record;
        }

        public void ShowHowToPlay()
        {
            HideAllPanels();
            SetActive(howToPlayPanel, true);
        }

        public void ShowGameplay()
        {
            HideAllPanels();
            SetActive(hudPanel, true);
            SetActive(pauseButton, true);
        }

        public void ShowPause(bool show)
        {
            SetActive(pausePanel, show);
        }

        public void ShowLevelComplete(int levelNumber, int score, bool recoveredLife)
        {
            SetActive(pauseButton, false);
            SetActive(levelCompletePanel, true);
            if (levelCompleteTitle != null) levelCompleteTitle.text = "¡Nivel " + levelNumber + " completado!";
            if (levelCompleteScoreText != null) levelCompleteScoreText.text = "Puntaje: " + score;
            if (levelCompleteLifeText != null) levelCompleteLifeText.text = recoveredLife ? "Recuperas 1 vida para el siguiente nivel" : "¡Tienes todas tus vidas!";
            if (levelCompleteFactText != null) levelCompleteFactText.text = GetRandomFact();
        }

        public void ShowVictory(int score, int record, bool isNewRecord)
        {
            SetActive(pauseButton, false);
            SetActive(victoryPanel, true);
            if (victoryScoreText != null) victoryScoreText.text = "Puntaje: " + score;
            if (victoryRecordText != null) victoryRecordText.text = "Récord: " + record;
            SetActive(victoryNewRecord, isNewRecord);
            if (victoryFactText != null) victoryFactText.text = GetRandomFact();
        }

        public void ShowGameOver(int score, int record, bool isNewRecord)
        {
            SetActive(pauseButton, false);
            SetActive(gameOverPanel, true);
            if (gameOverScoreText != null) gameOverScoreText.text = "Puntaje: " + score;
            if (gameOverRecordText != null) gameOverRecordText.text = "Récord: " + record;
            SetActive(gameOverNewRecord, isNewRecord);
            if (gameOverFactText != null) gameOverFactText.text = GetRandomFact();
        }

        // ------------------------------------------------------------------
        // HUD
        // ------------------------------------------------------------------

        /// <summary>Crea un corazón por cada vida máxima a partir de la plantilla.</summary>
        public void BuildHearts(int maxLives)
        {
            if (heartsContainer == null || heartTemplate == null) return;
            foreach (Image h in hearts)
            {
                if (h != null) Destroy(h.gameObject);
            }
            hearts = new Image[Mathf.Max(0, maxLives)];
            for (int i = 0; i < hearts.Length; i++)
            {
                Image heart = Instantiate(heartTemplate, heartsContainer);
                heart.gameObject.name = "Corazon_" + (i + 1);
                heart.gameObject.SetActive(true);
                hearts[i] = heart;
            }
        }

        public void SetLives(int lives, int maxLives)
        {
            if (hearts.Length != maxLives) BuildHearts(maxLives);
            for (int i = 0; i < hearts.Length; i++)
            {
                if (hearts[i] != null) hearts[i].sprite = i < lives ? heartFullSprite : heartEmptySprite;
            }
        }

        public void SetScore(int score, bool punch)
        {
            if (scoreText == null) return;
            scoreText.text = "Puntos: " + score;
            if (punch)
            {
                if (punchRoutine != null) StopCoroutine(punchRoutine);
                punchRoutine = StartCoroutine(Punch(scoreText.rectTransform));
            }
        }

        public void SetLevel(int levelNumber, string levelName)
        {
            if (levelText != null) levelText.text = "Nivel " + levelNumber + " · " + levelName;
        }

        public void SetProgress(int current, int target)
        {
            float k = target > 0 ? Mathf.Clamp01((float)current / target) : 0f;
            if (progressFill != null)
            {
                progressFill.anchorMin = new Vector2(0f, 0f);
                progressFill.anchorMax = new Vector2(k, 1f);
                progressFill.offsetMin = Vector2.zero;
                progressFill.offsetMax = Vector2.zero;
                progressFill.gameObject.SetActive(k > 0f);
            }
            if (progressText != null) progressText.text = Mathf.Min(current, target) + " / " + target;
        }

        public void SetMuted(bool muted)
        {
            if (muteIcon != null) muteIcon.sprite = muted ? soundOffSprite : soundOnSprite;
        }

        // ------------------------------------------------------------------
        // Efectos de la interfaz
        // ------------------------------------------------------------------

        public void ShowLevelBanner(int levelNumber, string levelName, float duration)
        {
            if (bannerGroup == null) return;
            if (bannerTitle != null) bannerTitle.text = "Nivel " + levelNumber;
            if (bannerSubtitle != null) bannerSubtitle.text = levelName;
            if (bannerRoutine != null) StopCoroutine(bannerRoutine);
            bannerRoutine = StartCoroutine(BannerRoutine(duration));
        }

        private IEnumerator BannerRoutine(float duration)
        {
            GameObject go = bannerGroup.gameObject;
            go.SetActive(true);
            Transform tr = bannerGroup.transform;
            float appear = 0.25f, fade = 0.4f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                if (t < appear)
                {
                    float k = t / appear;
                    bannerGroup.alpha = k;
                    tr.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, 1f - (1f - k) * (1f - k));
                }
                else if (t > duration - fade)
                {
                    bannerGroup.alpha = Mathf.Clamp01((duration - t) / fade);
                    tr.localScale = Vector3.one;
                }
                else
                {
                    bannerGroup.alpha = 1f;
                    tr.localScale = Vector3.one;
                }
                yield return null;
            }
            go.SetActive(false);
            bannerRoutine = null;
        }

        public void FlashDamage()
        {
            if (damageFlash == null) return;
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(FlashRoutine());
        }

        private IEnumerator FlashRoutine()
        {
            float t = 0f;
            while (t < flashDuration)
            {
                t += Time.unscaledDeltaTime;
                SetFlashAlpha(flashAlpha * (1f - Mathf.Clamp01(t / flashDuration)));
                yield return null;
            }
            SetFlashAlpha(0f);
            flashRoutine = null;
        }

        private void SetFlashAlpha(float a)
        {
            Color c = damageFlash.color;
            c.a = a;
            damageFlash.color = c;
        }

        private IEnumerator Punch(RectTransform target)
        {
            float t = 0f;
            while (t < scorePunchDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Sin(Mathf.Clamp01(t / scorePunchDuration) * Mathf.PI);
                target.localScale = Vector3.one * Mathf.Lerp(1f, scorePunchScale, k);
                yield return null;
            }
            target.localScale = Vector3.one;
            punchRoutine = null;
        }

        /// <summary>Devuelve un dato educativo al azar (sin repetir el anterior).</summary>
        public string GetRandomFact()
        {
            if (facts == null || facts.Length == 0) return string.Empty;
            int index = Random.Range(0, facts.Length);
            if (facts.Length > 1 && index == lastFactIndex) index = (index + 1) % facts.Length;
            lastFactIndex = index;
            return "Dato ODS 12: " + facts[index];
        }
    }
}
