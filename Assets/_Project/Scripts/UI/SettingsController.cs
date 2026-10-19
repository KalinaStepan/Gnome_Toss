using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsController : MonoBehaviour
{
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private TMP_Text masterVolumeValue;

    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private TMP_Text musicVolumeValue;

    [SerializeField] private Slider effectsVolumeSlider;
    [SerializeField] private TMP_Text effectsVolumeValue;

    [SerializeField] private Toggle fullscreenToggle;

    private SettingsManager settings;

    private void Awake()
    {
        masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);
        musicVolumeSlider.onValueChanged.AddListener(SetMusicVolume);
        effectsVolumeSlider.onValueChanged.AddListener(SetEffectsVolume);
        fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
    }

    private void OnEnable()
    {
        settings = SettingsManager.Instance;

        if (settings != null)
        {
            RefreshUI();
        }
    }

    private void Start()
    {
        settings = SettingsManager.Instance;

        if (settings == null)
        {
            Debug.LogError(
                "Ve scéně chybí aktivní SettingsManager.",
                this
            );
            return;
        }

        RefreshUI();
    }

    private void RefreshUI()
    {
        masterVolumeSlider.SetValueWithoutNotify(settings.MasterVolume);
        musicVolumeSlider.SetValueWithoutNotify(settings.MusicVolume);
        effectsVolumeSlider.SetValueWithoutNotify(settings.EffectsVolume);

        UpdateVolumeText(masterVolumeValue, settings.MasterVolume);
        UpdateVolumeText(musicVolumeValue, settings.MusicVolume);
        UpdateVolumeText(effectsVolumeValue, settings.EffectsVolume);

        fullscreenToggle.SetIsOnWithoutNotify(settings.Fullscreen);
    }

    private static void UpdateVolumeText(TMP_Text text, float volume)
    {
        text.text = $"{Mathf.RoundToInt(volume * 100)} %";
    }

    public void SetMasterVolume(float volume)
    {
        if (settings == null)
        {
            return;
        }

        settings.SetMasterVolume(volume);
        UpdateVolumeText(masterVolumeValue, settings.MasterVolume);
    }

    public void SetMusicVolume(float volume)
    {
        if (settings == null)
        {
            return;
        }

        settings.SetMusicVolume(volume);
        UpdateVolumeText(musicVolumeValue, settings.MusicVolume);
    }

    public void SetEffectsVolume(float volume)
    {
        if (settings == null)
        {
            return;
        }

        settings.SetEffectsVolume(volume);
        UpdateVolumeText(effectsVolumeValue, settings.EffectsVolume);
    }

    public void SetFullscreen(bool fullscreen)
    {
        if (settings == null)
        {
            return;
        }

        settings.SetFullscreen(fullscreen);
    }

    public void SaveSettings()
    {
        if (settings != null)
        {
            settings.SaveSettings();
        }
    }

    private void OnDisable()
    {
        SaveSettings();
    }

    private void OnDestroy()
    {
        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.onValueChanged.RemoveListener(SetMasterVolume);
        }

        if (musicVolumeSlider != null)
        {
            musicVolumeSlider.onValueChanged.RemoveListener(SetMusicVolume);
        }

        if (effectsVolumeSlider != null)
        {
            effectsVolumeSlider.onValueChanged.RemoveListener(SetEffectsVolume);
        }

        if (fullscreenToggle != null)
        {
            fullscreenToggle.onValueChanged.RemoveListener(SetFullscreen);
        }
    }
}