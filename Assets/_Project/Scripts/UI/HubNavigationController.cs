
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class HubNavigationController : MonoBehaviour
{
    [Header("Audio Settings")]
    [SerializeField] private AudioSource effectsSource;
    [SerializeField] private AudioClip buttonClickSound;

    private bool isTransitioning = false;

    private void Awake() { GameManager.EnsureInstance(); }

    public void PlayButtonClickSound()
    {
        if (effectsSource != null && buttonClickSound != null) effectsSource.PlayOneShot(buttonClickSound);
    }

    public void OpenTree()
    {
        OpenScene("Tree");
    }

    public void OpenFortress()
    {
        OpenScene("Fortress");
    }

    private void OpenScene(string sceneName)
    {
        if (isTransitioning)
        {
            return;
        }

        isTransitioning = true;

        if (effectsSource != null && buttonClickSound != null)
        {
            effectsSource.PlayOneShot(buttonClickSound);
        }

        StartCoroutine(LoadSceneWithDelay(sceneName));
    }

    private IEnumerator LoadSceneWithDelay(string sceneName)
    {
        if (effectsSource != null && buttonClickSound != null)
        {
            yield return new WaitForSecondsRealtime(buttonClickSound.length);
        }

        SceneManager.LoadScene(sceneName);
    }
}
