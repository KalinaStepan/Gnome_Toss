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
    [SerializeField] private AudioClip menuMusic;
    [SerializeField] private AudioClip buttonClickSound; // Přidáno: Zvukový efekt kliknutí
    [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.2f; // Nastavení hlasitosti hudby (0.2 = 20 %)

    private void Start()
    {
        // Spustí písničku ve smyčce hned po načtení menu

        //důležité__důležité__důležité__důležité__důležité__důležité__důležité__důležité__důležité__důležité__důležité__důležité__důležité__důležité__důležité__důležité__důležité__
        // štěpis pls pls udělej aby ta hudba nehrála tak nahlas páč mě to fakt nejde a nevim co se v tvím kodu děje a nechci ho rozmrdat na kousíčky děkuji moc za pochopení
        // posílám sílu a lásku Manager štěpik
        if (musicSource != null && menuMusic != null)
        {
            musicSource.clip = menuMusic;
            musicSource.loop = true;
            musicSource.volume = musicVolume; // Nastaví ztišenou hlasitost přímo z proměnné výše
            //musicSource.volume = SettingsController.Instance.MusicVolume; // Nastaví ztišenou hlasitost pro hudbu (nefunguje to proč? idk)
            musicSource.Play();
        }
    }

    // Pomocná metoda pro přehrání zvuku kliknutí
    private void PlayButtonClickSound()
    {
        if (musicSource != null && buttonClickSound != null)
        {
            musicSource.PlayOneShot(buttonClickSound);
        }
    }

    public void PlayGame()
    {
        PlayButtonClickSound();
        // NEMAZAT nešahat nekoukat nebo se to celí rozšuká a nebude ten zvuk slyšet 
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