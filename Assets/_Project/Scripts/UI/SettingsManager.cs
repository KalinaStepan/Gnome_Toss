using UnityEngine;
using UnityEngine.Audio;

public class SettingsManager : MonoBehaviour
{
    public static SettingsManager Instance { get; private set; }

    [SerializeField] private AudioMixer audioMixer;

    private const string MasterKey = "MasterVolume";
    private const string MusicKey = "MusicVolume";
    private const string EffectsKey = "EffectsVolume";
    private const string FullscreenKey = "Fullscreen";

    public float MasterVolume { get; private set; }
    public float MusicVolume { get; private set; }
    public float EffectsVolume { get; private set; }
    public bool Fullscreen { get; private set; }

    private void Awake()
    {
        Instance = this;

        MasterVolume = LoadVolume(MasterKey);
        MusicVolume = LoadVolume(MusicKey);
        EffectsVolume = LoadVolume(EffectsKey);

        int fullscreenValue = PlayerPrefs.GetInt(FullscreenKey, 1);
        Fullscreen = fullscreenValue != 0;
    }

    private void Start()
    {
        ApplyAudioSettings();
        ApplyFullscreen();
    }

    private static float LoadVolume(string key)
    {
        return ValidateVolume(PlayerPrefs.GetFloat(key, 1f));
    }

    private static float ValidateVolume(float volume)
    {
        if (float.IsNaN(volume) || float.IsInfinity(volume))
        {
            return 1f;
        }

        return Mathf.Clamp01(volume);
    }

    private void ApplyAudioSettings()
    {
        if (audioMixer == null)
        {
            Debug.LogError(
                "SettingsManager nemá přiřazený AudioMixer.",
                this
            );
            return;
        }

        ApplyMixerVolume("MasterVolume", MasterVolume);
        ApplyMixerVolume("MusicVolume", MusicVolume);
        ApplyMixerVolume("EffectsVolume", EffectsVolume);
    }

    private void ApplyMixerVolume(string parameter, float volume)
    {
        float decibels = volume <= 0f
            ? -80f
            : Mathf.Log10(volume) * 20f;

        if (!audioMixer.SetFloat(parameter, decibels))
        {
            Debug.LogError(
                $"V AudioMixeru se nepodařilo nastavit parametr {parameter}.",
                this
            );
        }
    }

    private void ApplyFullscreen()
    {
#if !UNITY_EDITOR
        Screen.fullScreenMode = Fullscreen
            ? FullScreenMode.FullScreenWindow
            : FullScreenMode.Windowed;
#endif
    }

    public void SetMasterVolume(float volume)
    {
        MasterVolume = ValidateVolume(volume);

        ApplyMixerVolume("MasterVolume", MasterVolume);
        PlayerPrefs.SetFloat(MasterKey, MasterVolume);
    }

    public void SetMusicVolume(float volume)
    {
        MusicVolume = ValidateVolume(volume);

        ApplyMixerVolume("MusicVolume", MusicVolume);
        PlayerPrefs.SetFloat(MusicKey, MusicVolume);
    }

    public void SetEffectsVolume(float volume)
    {
        EffectsVolume = ValidateVolume(volume);

        ApplyMixerVolume("EffectsVolume", EffectsVolume);
        PlayerPrefs.SetFloat(EffectsKey, EffectsVolume);
    }

    public void SetFullscreen(bool fullscreen)
    {
        Fullscreen = fullscreen;

        ApplyFullscreen();
        PlayerPrefs.SetInt(FullscreenKey, Fullscreen ? 1 : 0);
    }

    public void SaveSettings()
    {
        PlayerPrefs.Save();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            SaveSettings();
        }
    }

    private void OnApplicationQuit()
    {
        SaveSettings();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}