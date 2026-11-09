using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TreeGameController : MonoBehaviour
{
    [SerializeField] private Slider timingBar;
    [SerializeField] private Button throwButton;
    [SerializeField] private TMP_Text resultText;
    private GameManager manager;
    private void Awake() { manager = GameManager.EnsureInstance(); }
    private void Update()
    {
        timingBar.value = manager.TreeTiming;
        throwButton.interactable = manager.CanThrow;
    }
    public void TryThrow()
    {
        int reward = manager.TryTreeThrow();
        if (reward < 0) return;
        string grade = reward == 10 ? "PERFECT" : reward == 5 ? "GOOD" : "MISS";
        if (resultText != null) resultText.text = $"{grade}! +{reward} coins";
        throwButton.interactable = false;
    }
    public void ConfigureFeedback(TMP_Text label) { resultText = label; }
}
