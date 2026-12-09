
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class HubNavigationController : MonoBehaviour
{
    [Header("Audio Settings")]
    [SerializeField] private AudioSource effectsSource;
    [SerializeField] private AudioClip buttonClickSound;

    [Header("Map navigation")]
    [SerializeField] private GameObject[] locationPanels;
    [SerializeField] private GameObject mapPanel;
    [SerializeField] private Button defaultMapButton;

    private bool isTransitioning;
    private Selectable lastMapControl;

    private void Awake() { GameManager.EnsureInstance(); }

    private void Start() => ShowLocation(GameManager.Instance.HubPanel);

    public void ShowLocation(string panelName)
    {
        var selected = EventSystem.current?.currentSelectedGameObject;
        if (selected != null && selected.transform.IsChildOf(mapPanel.transform))
        {
            lastMapControl = selected.GetComponent<Selectable>();
        }

        GameObject room = System.Array.Find(locationPanels, panel => panel.name == panelName);
        mapPanel.SetActive(room == null);
        foreach (GameObject panel in locationPanels)
        {
            panel.SetActive(panel == room);
        }

        Selectable destination = lastMapControl != null ? lastMapControl : defaultMapButton;
        if (room != null)
        {
            destination = room.transform.Find("BackButton")?.GetComponent<Selectable>();
        }

        if (destination != null && destination.IsInteractable())
        {
            destination.Select();
        }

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
