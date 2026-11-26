
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class HubNavigationController : MonoBehaviour
{
    [Header("Audio Settings")]
    [SerializeField] private AudioSource effectsSource;
    [SerializeField] private AudioClip buttonClickSound;
    [SerializeField] private GameObject[] locationPanels;

    private bool isTransitioning = false;

    private void Awake() { GameManager.EnsureInstance(); }

    private void Start() => ShowLocation(GameManager.Instance.HubPanel);

    public void ShowLocation(string panelName)
    {
        foreach (GameObject panel in locationPanels)
            panel.SetActive(panel.name == panelName);
        GameManager.Instance.HubPanel = panelName;
    }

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
