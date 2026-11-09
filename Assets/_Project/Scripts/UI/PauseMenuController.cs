using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PauseMenuController : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private SettingsController settingsController;

    [Header("Audio Settings")]
    [SerializeField] private AudioSource effectsSource;
    [SerializeField] private AudioClip buttonClickSound;

    private bool isPaused = false;
    private float previousTimeScale = 1f;

    private void Start()
    {
        pausePanel.SetActive(false);
        settingsPanel.SetActive(false);
    }

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
#else
        if (Input.GetKeyDown(KeyCode.Escape))
#endif
        {
            if (settingsPanel.activeSelf)
            {
                CloseSettings();
            }
            else if (isPaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }
    }

    private void PlayButtonClickSound()
    {
        if (effectsSource != null && buttonClickSound != null)
        {
            effectsSource.PlayOneShot(buttonClickSound);
        }
    }

    public void Pause()
    {
        if (!isPaused) previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        PlayButtonClickSound();
        pausePanel.SetActive(true);
        settingsPanel.SetActive(false);
        isPaused = true;
    }

    public void Resume()
    {
        if (isPaused) Time.timeScale = previousTimeScale;
        PlayButtonClickSound();
        pausePanel.SetActive(false);
        settingsPanel.SetActive(false);
        isPaused = false;
    }

    public void OpenSettings()
    {
        if (!isPaused) previousTimeScale = Time.timeScale;
        isPaused = true;
        Time.timeScale = 0f;
        PlayButtonClickSound();
        pausePanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        PlayButtonClickSound();
        settingsController.SaveSettings();

        settingsPanel.SetActive(false);
        pausePanel.SetActive(true);
    }

    public void ReturnToMainMenu()
    {
        PlayButtonClickSound();
        StartCoroutine(LoadSceneWithDelay("MainMenu"));
    }

    private IEnumerator LoadSceneWithDelay(string sceneName)
    {
        if (buttonClickSound != null)
        {
            yield return new WaitForSecondsRealtime(buttonClickSound.length);
        }

        Time.timeScale = previousTimeScale;
        SceneManager.LoadScene(sceneName);
    }

    public void QuitGame()
    {
        PlayButtonClickSound();
        StartCoroutine(QuitGameWithDelay());
    }

    private void OnDestroy()
    {
        if (isPaused) Time.timeScale = previousTimeScale;
    }

    private IEnumerator QuitGameWithDelay()
    {
        if (buttonClickSound != null)
        {
            // Počká na dohrání zvuku i při pauznuté hře
            yield return new WaitForSecondsRealtime(buttonClickSound.length);
        }

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
