using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;

public class SettingsController : MonoBehaviour
{
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private TMP_Text masterVolumeValue;
    [SerializeField] private Toggle fullscreenToggle;

    private const string VolumeKey = "MasterVolume";
    private const string FullscreenKey = "Fullscreen";

    private const string MasterVolumeParameter = "MasterVolume";
    private const string MusicVolumeParameter = "MusicVolume";
    private const string EffectsVolumeParameter = "EffectsVolume";

    private static float SliderToDecibels(float value)
    {
        if (value <= 0f)
        {
            return -80f;
        }

        return Mathf.Log10(value) * 20f;
    }

    private void Awake()
    {
        float volume = PlayerPrefs.GetFloat(VolumeKey, 1f);

        audioMixer.SetFloat(
            MasterVolumeParameter,
            SliderToDecibels(volume)
        );

        masterVolumeSlider.SetValueWithoutNotify(volume);
        UpdateVolumeText(volume);

        bool fullscreen = PlayerPrefs.GetInt(FullscreenKey, 1) == 1;

        fullscreenToggle.SetIsOnWithoutNotify(fullscreen);
        ApplyFullscreen(fullscreen);

        masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);
        fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
    }

    public void SetMasterVolume(float volume)
    {
        audioMixer.SetFloat(
            MasterVolumeParameter,
            SliderToDecibels(volume)
        );

        PlayerPrefs.SetFloat(VolumeKey, volume);
        UpdateVolumeText(volume);
    }

    private void UpdateVolumeText(float volume)
    {
        masterVolumeValue.text = $"{Mathf.RoundToInt(volume * 100)} %";
    }

    public void SetFullscreen(bool fullscreen)
    {
        ApplyFullscreen(fullscreen);
        PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
    }

    private void ApplyFullscreen(bool fullscreen)
    {
#if !UNITY_EDITOR
        Screen.fullScreenMode = fullscreen
            ? FullScreenMode.FullScreenWindow
            : FullScreenMode.Windowed;
#endif
    }

    public void SaveSettings()
    {
        PlayerPrefs.Save();
    }

    private void OnApplicationQuit()
    {
        SaveSettings();
    }

    private void OnDestroy()
    {
        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.onValueChanged.RemoveListener(SetMasterVolume);
        }

        if (fullscreenToggle != null)
        {
            fullscreenToggle.onValueChanged.RemoveListener(SetFullscreen);
        }
    }
}