using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private SettingsController settingsController;

    [Header("Audio Settings")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource effectsSource;
    [SerializeField] private AudioClip menuMusic;
    [SerializeField] private AudioClip buttonClickSound;

    private void Start()
    {
        if (musicSource != null && menuMusic != null)
        {
            musicSource.clip = menuMusic;
            musicSource.loop = true;
            musicSource.Play();
        }
    }

    private void PlayButtonClickSound()
    {
        if (effectsSource != null && buttonClickSound != null)
        {
            effectsSource.PlayOneShot(buttonClickSound);
        }
    }

    public void PlayGame()
    {
        PlayButtonClickSound();
        StartCoroutine(LoadSceneWithDelay("Hub"));
    }

    private IEnumerator LoadSceneWithDelay(string sceneName)
    {
        if (buttonClickSound != null)
        {
            yield return new WaitForSecondsRealtime(buttonClickSound.length);
        }

        SceneManager.LoadScene(sceneName);
    }

    public void OpenSettings()
    {
        PlayButtonClickSound();
        settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        PlayButtonClickSound();
        settingsController.SaveSettings();
        settingsPanel.SetActive(false);
    }

    public void QuitGame()
    {
        PlayButtonClickSound();
        StartCoroutine(QuitGameWithDelay());
    }

    private IEnumerator QuitGameWithDelay()
    {
        if (buttonClickSound != null)
        {
            yield return new WaitForSecondsRealtime(buttonClickSound.length);
        }

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void Update()
    {
        if (!settingsPanel.activeSelf)
            return;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
#else
        if (Input.GetKeyDown(KeyCode.Escape))
#endif
        {
            CloseSettings();
        }
    }
}