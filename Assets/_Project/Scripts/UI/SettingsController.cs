using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsController : MonoBehaviour
{
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private TMP_Text masterVolumeValue;

    private const string VolumeKey = "MasterVolume";

    private void Awake()
    {
        float volume = PlayerPrefs.GetFloat(VolumeKey, 1f);

        AudioListener.volume = volume;
        masterVolumeSlider.SetValueWithoutNotify(volume);
        UpdateVolumeText(volume);

        masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);
    }

    public void SetMasterVolume(float volume)
    {
        AudioListener.volume = volume;
        PlayerPrefs.SetFloat(VolumeKey, volume);
        UpdateVolumeText(volume);
    }

    private void UpdateVolumeText(float volume)
    {
        masterVolumeValue.text = $"{Mathf.RoundToInt(volume * 100)} %";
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
        masterVolumeSlider.onValueChanged.RemoveListener(SetMasterVolume);
    }
}