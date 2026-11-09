
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneReturnController : MonoBehaviour
{
    [Header("Audio Settings")]
    [SerializeField] private AudioSource effectsSource;
    [SerializeField] private AudioClip buttonClickSound;

    private bool isTransitioning = false;

    public void PlayButtonClickSound()
    {
        if (effectsSource != null && buttonClickSound != null) effectsSource.PlayOneShot(buttonClickSound);
    }

    public void ReturnToHub()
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

        StartCoroutine(LoadHubWithDelay());
    }

    private IEnumerator LoadHubWithDelay()
    {
        if (effectsSource != null && buttonClickSound != null)
        {
            yield return new WaitForSecondsRealtime(buttonClickSound.length);
        }

        SceneManager.LoadScene("Hub");
    }
}
