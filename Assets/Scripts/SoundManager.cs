using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(AudioSource))]
public class SoundManager : MonoBehaviour
{
    [SerializeField] private Slider volumeSlider;
    public AudioClip accelerateSound;
    public AudioClip gameBgMusic;

    private AudioSource loopSource;       // For accelerate loop soun
    private AudioSource bgMusicSource;    // For background music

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

        // Add two additional AudioSources for SFX and BGM
        loopSource = gameObject.AddComponent<AudioSource>();
        bgMusicSource = gameObject.AddComponent<AudioSource>();

        loopSource.loop = true;
        loopSource.playOnAwake = false;

        bgMusicSource.loop = true;
        bgMusicSource.playOnAwake = false;

        // Subscribe to scene change
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        if (!PlayerPrefs.HasKey("musicVolume"))
        {
            PlayerPrefs.SetFloat("musicVolume", 1);
        }

        Load();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {

        if (scene.name == "GameScene")
        {
            PlayGameBgMusic();
        }
        else
        {
            StopGameBgMusic();
        }
    }

    public void ChangeVolume()
    {
        AudioListener.volume = volumeSlider.value;
        Save();
    }

    private void Load()
    {
        float volume = PlayerPrefs.GetFloat("musicVolume");
        AudioListener.volume = volume;
        if (volumeSlider != null)
        {
            volumeSlider.value = volume;
        }
    }

    private void Save()
    {
        PlayerPrefs.SetFloat("musicVolume", volumeSlider.value);
    }

    public void StartAccelerateLoop()
    {
        if (accelerateSound == null || loopSource == null) return;

        if (!loopSource.isPlaying)
        {
            loopSource.clip = accelerateSound;
            loopSource.Play();
        }
    }

    public void StopAccelerateLoop()
    {
        if (loopSource != null && loopSource.isPlaying)
        {
            loopSource.Stop();
        }
    }


    public void PlayGameBgMusic()
    {
        if (gameBgMusic == null || bgMusicSource == null) return;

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
