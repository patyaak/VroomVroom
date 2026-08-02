using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(AudioSource))]
public class SoundManager : MonoBehaviour
{
    [Header("Volume Sliders")]
    [SerializeField] private Slider volumeSlider;       // Master volume slider
    [SerializeField] private Slider bgMusicSlider;      // BG Music volume slider
    [SerializeField] private Slider sfxSlider;          // SFX / Acceleration volume slider

    [Header("Audio Clips")]
    public AudioClip accelerateSound;
    public AudioClip gameBgMusic;

    private AudioSource loopSource;       // For accelerate loop sound
    private AudioSource bgMusicSource;    // For background music

    private float masterVolume = 1f;
    private float bgMusicVolume = 1f;
    private float sfxVolume = 1f;

    private bool isLoopPausedByGamePause = false;

    private static SoundManager instance;
    public static SoundManager Instance => instance;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(this.gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        // Add AudioSources for SFX and BGM
        loopSource = gameObject.AddComponent<AudioSource>();
        bgMusicSource = gameObject.AddComponent<AudioSource>();

        loopSource.loop = true;
        loopSource.playOnAwake = false;

        bgMusicSource.loop = true;
        bgMusicSource.playOnAwake = false;

        // Load saved preferences immediately on Awake
        Load();

        // Subscribe to scene change
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        Load();
    }

    private void Update()
    {
        // Automatically handle pausing acceleration sound when Time.timeScale is 0 (Pause Menu)
        if (Time.timeScale == 0f)
        {
            if (loopSource != null && loopSource.isPlaying)
            {
                loopSource.Pause();
                isLoopPausedByGamePause = true;
            }
        }
        else if (isLoopPausedByGamePause)
        {
            if (loopSource != null)
            {
                loopSource.UnPause();
            }
            isLoopPausedByGamePause = false;
        }
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Load();
        FindAndBindSliders();

        if (scene.name == "GameScene")
        {
            PlayGameBgMusic();
        }
        else
        {
            StopGameBgMusic();
        }
    }

    public void FindAndBindSliders()
    {
        // Find sliders in newly loaded scene if references are null or destroyed
        Slider[] allSliders = Resources.FindObjectsOfTypeAll<Slider>();

        if (volumeSlider == null || volumeSlider.Equals(null))
        {
            foreach (var s in allSliders)
            {
                if (s != null && s.gameObject.scene.isLoaded)
                {
                    string sName = s.gameObject.name.ToLower();
                    if (sName.Contains("sound") || sName.Contains("volume") || sName.Contains("master"))
                    {
                        volumeSlider = s;
                        break;
                    }
                }
            }

            // Fallback: Use first loaded slider found in scene if no specific name matches
            if ((volumeSlider == null || volumeSlider.Equals(null)) && allSliders.Length > 0)
            {
                foreach (var s in allSliders)
                {
                    if (s != null && s.gameObject.scene.isLoaded)
                    {
                        volumeSlider = s;
                        break;
                    }
                }
            }
        }

        if (bgMusicSlider == null || bgMusicSlider.Equals(null))
        {
            foreach (var s in allSliders)
            {
                if (s != null && s.gameObject.scene.isLoaded && s != volumeSlider)
                {
                    string sName = s.gameObject.name.ToLower();
                    if (sName.Contains("music") || sName.Contains("bg"))
                    {
                        bgMusicSlider = s;
                        break;
                    }
                }
            }
        }

        if (sfxSlider == null || sfxSlider.Equals(null))
        {
            foreach (var s in allSliders)
            {
                if (s != null && s.gameObject.scene.isLoaded && s != volumeSlider && s != bgMusicSlider)
                {
                    string sName = s.gameObject.name.ToLower();
                    if (sName.Contains("sfx") || sName.Contains("accel") || sName.Contains("effect"))
                    {
                        sfxSlider = s;
                        break;
                    }
                }
            }
        }

        // Apply saved values to sliders without triggering onValueChanged listeners
        if (volumeSlider != null && !volumeSlider.Equals(null))
        {
            volumeSlider.onValueChanged.RemoveListener(ChangeVolume);
            volumeSlider.value = masterVolume;
            volumeSlider.onValueChanged.AddListener(ChangeVolume);
        }

        if (bgMusicSlider != null && !bgMusicSlider.Equals(null))
        {
            bgMusicSlider.onValueChanged.RemoveListener(ChangeBgVolume);
            bgMusicSlider.value = bgMusicVolume;
            bgMusicSlider.onValueChanged.AddListener(ChangeBgVolume);
        }

        if (sfxSlider != null && !sfxSlider.Equals(null))
        {
            sfxSlider.onValueChanged.RemoveListener(ChangeSfxVolume);
            sfxSlider.value = sfxVolume;
            sfxSlider.onValueChanged.AddListener(ChangeSfxVolume);
        }

        UpdateAudioSourceVolumes();
    }

    public void ChangeVolume(float val)
    {
        masterVolume = val;
        UpdateAudioSourceVolumes();
        Save();
    }

    public void ChangeVolume()
    {
        if (volumeSlider != null && !volumeSlider.Equals(null))
        {
            masterVolume = volumeSlider.value;
            UpdateAudioSourceVolumes();
            Save();
        }
    }

    public void ChangeBgVolume(float val)
    {
        bgMusicVolume = val;
        UpdateAudioSourceVolumes();
        Save();
    }

    public void ChangeBgVolume()
    {
        if (bgMusicSlider != null && !bgMusicSlider.Equals(null))
        {
            bgMusicVolume = bgMusicSlider.value;
            UpdateAudioSourceVolumes();
            Save();
        }
    }

    public void ChangeSfxVolume(float val)
    {
        sfxVolume = val;
        UpdateAudioSourceVolumes();
        Save();
    }

    public void ChangeSfxVolume()
    {
        if (sfxSlider != null && !sfxSlider.Equals(null))
        {
            sfxVolume = sfxSlider.value;
            UpdateAudioSourceVolumes();
            Save();
        }
    }

    private void UpdateAudioSourceVolumes()
    {
        AudioListener.volume = masterVolume;

        if (bgMusicSource != null)
        {
            bgMusicSource.volume = bgMusicVolume * masterVolume;
        }

        if (loopSource != null)
        {
            loopSource.volume = sfxVolume * masterVolume;
        }
    }

    public void Load()
    {
        if (PlayerPrefs.HasKey("masterVolume"))
        {
            masterVolume = PlayerPrefs.GetFloat("masterVolume");
        }
        else if (PlayerPrefs.HasKey("musicVolume"))
        {
            masterVolume = PlayerPrefs.GetFloat("musicVolume");
        }
        else
        {
            masterVolume = 1f;
        }

        bgMusicVolume = PlayerPrefs.GetFloat("bgMusicVolume", 1f);
        sfxVolume = PlayerPrefs.GetFloat("sfxVolume", 1f);

        UpdateAudioSourceVolumes();
    }

    public void Save()
    {
        PlayerPrefs.SetFloat("masterVolume", masterVolume);
        PlayerPrefs.SetFloat("musicVolume", masterVolume);
        PlayerPrefs.SetFloat("bgMusicVolume", bgMusicVolume);
        PlayerPrefs.SetFloat("sfxVolume", sfxVolume);
        PlayerPrefs.Save();
    }

    public void StartAccelerateLoop()
    {
        if (accelerateSound == null || loopSource == null) return;

        if (Time.timeScale == 0f) return; // Do not start playing while paused

        UpdateAudioSourceVolumes();

        if (!loopSource.isPlaying)
        {
            loopSource.clip = accelerateSound;
            loopSource.Play();
        }
    }

    public void StopAccelerateLoop()
    {
        isLoopPausedByGamePause = false;
        if (loopSource != null && loopSource.isPlaying)
        {
            loopSource.Stop();
        }
    }

    public void PauseAccelerateLoop()
    {
        if (loopSource != null && loopSource.isPlaying)
        {
            loopSource.Pause();
            isLoopPausedByGamePause = true;
        }
    }

    public void ResumeAccelerateLoop()
    {
        if (loopSource != null && isLoopPausedByGamePause)
        {
            loopSource.UnPause();
            isLoopPausedByGamePause = false;
        }
    }

    public void PlayGameBgMusic()
    {
        if (gameBgMusic == null || bgMusicSource == null) return;

        UpdateAudioSourceVolumes();

        if (!bgMusicSource.isPlaying)
        {
            bgMusicSource.clip = gameBgMusic;
            bgMusicSource.Play();
        }
    }

    public void StopGameBgMusic()
    {
        if (bgMusicSource != null && bgMusicSource.isPlaying)
        {
            bgMusicSource.Stop();
        }
    }
}
