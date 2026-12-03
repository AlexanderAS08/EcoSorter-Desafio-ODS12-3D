using UnityEngine;

namespace EcoSorter3D
{
    /// <summary>
    /// Música de fondo en loop y efectos de sonido (patrón Singleton). El silencio se guarda en PlayerPrefs.
    /// Reemplaza los AudioClips desde el Inspector para usar tus propios sonidos.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Fuentes de audio")]
        public AudioSource musicSource;
        public AudioSource sfxSource;

        [Header("Volumen")]
        [Range(0f, 1f)] public float musicVolume = 0.45f;
        [Range(0f, 1f)] public float sfxVolume = 0.9f;

        [Header("Música")]
        public AudioClip music;

        [Header("Efectos")]
        public AudioClip correctClip;
        public AudioClip wrongClip;
        public AudioClip explosionClip;
        public AudioClip warningClip;
        public AudioClip levelCompleteClip;
        public AudioClip victoryClip;
        public AudioClip gameOverClip;
        public AudioClip clickClip;
        public AudioClip pickupClip;
        public AudioClip dropClip;
        public AudioClip throwClip;

        [Header("Preferencias")]
        public string muteKey = "EcoSorter_Mute";

        public bool IsMuted { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            IsMuted = PlayerPrefs.GetInt(muteKey, 0) == 1;
            ApplyVolumes();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            if (musicSource != null && music != null)
            {
                musicSource.clip = music;
                musicSource.loop = true;
                musicSource.Play();
            }
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            PlayerPrefs.SetInt(muteKey, IsMuted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            if (musicSource != null)
            {
                musicSource.volume = musicVolume;
                musicSource.mute = IsMuted;
            }
            if (sfxSource != null)
            {
                sfxSource.volume = sfxVolume;
                sfxSource.mute = IsMuted;
            }
        }

        public void PlaySfx(AudioClip clip)
        {
            if (clip == null || sfxSource == null) return;
            sfxSource.PlayOneShot(clip);
        }

        public void PlayCorrect() { PlaySfx(correctClip); }
        public void PlayWrong() { PlaySfx(wrongClip); }
        public void PlayExplosion() { PlaySfx(explosionClip); }
        public void PlayWarning() { PlaySfx(warningClip); }
        public void PlayLevelComplete() { PlaySfx(levelCompleteClip); }
        public void PlayVictory() { PlaySfx(victoryClip); }
        public void PlayGameOver() { PlaySfx(gameOverClip); }
        public void PlayClick() { PlaySfx(clickClip); }
        public void PlayPickup() { PlaySfx(pickupClip); }
        public void PlayDrop() { PlaySfx(dropClip); }
        public void PlayThrow() { PlaySfx(throwClip); }
    }
}
