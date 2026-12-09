using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private SettingsController settingsController;
    [SerializeField] private Button continueButton;
    [SerializeField] private TMP_Text newGameLabel;
    private bool confirmingOverwrite;
    private bool loading;

    [Header("Audio Settings")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource effectsSource;
    [SerializeField] private AudioClip menuMusic;
    [SerializeField] private AudioClip buttonClickSound;

    private void Start()
    {
        continueButton.interactable = GameManager.EnsureInstance().HasSavedGame;
        continueButton.onClick.AddListener(ContinueGame);
        if (continueButton.interactable)
        {
            continueButton.Select();
        }
        else
        {
            continueButton.GetComponentInChildren<TMP_Text>().text = "No saved game";
        }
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
        if (loading) return;
        PlayButtonClickSound();
        var manager = GameManager.EnsureInstance();
        if (manager.HasSavedGame && !confirmingOverwrite)
        {
            confirmingOverwrite = true;
            newGameLabel.text = "Replace saved game?\n<size=60%>Press again to confirm</size>";
            return;
        }
        loading = true;
        manager.StartNewCampaign();
        StartCoroutine(LoadSceneWithDelay("Hub"));
    }

    public void ContinueGame()
    {
        var manager = GameManager.EnsureInstance();
        if (loading || !manager.HasSavedGame) return;
        loading = true;
        PlayButtonClickSound();
        StartCoroutine(LoadSceneWithDelay(manager.ContinueScene));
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
        confirmingOverwrite = false;
        newGameLabel.text = "New Game";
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
        if (!settingsPanel.activeSelf && !confirmingOverwrite)
            return;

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
            else
            {
                confirmingOverwrite = false;
                newGameLabel.text = "New Game";
            }
        }
    }
}
