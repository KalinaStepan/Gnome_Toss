using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TreeGameController : MonoBehaviour
{
    //ROZHRANÍ
    [SerializeField] private Slider timingBar;
    [SerializeField] private Button throwButton;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private Button powerUpgradeButton;
    [SerializeField] private Button criticalUpgradeButton;
    [SerializeField] private TreeThrowEffects throwEffects;
    private GameManager manager;
    private TMP_Text powerLabel;
    private TMP_Text criticalLabel;
    private TMP_Text throwLabel;
    private int displayedCooldown = -1;
    private bool restoreThrowSelection;
    private void Awake()
    {
        manager = GameManager.EnsureInstance();
        throwLabel = throwButton.GetComponentInChildren<TMP_Text>();

        if (powerUpgradeButton != null)
            powerLabel = powerUpgradeButton.GetComponentInChildren<TMP_Text>();

        if (criticalUpgradeButton != null)
            criticalLabel = criticalUpgradeButton.GetComponentInChildren<TMP_Text>();
    }
    private void Update()
    {
        timingBar.value = manager.TreeTiming;
        throwButton.interactable = manager.CanThrow;
        if (restoreThrowSelection && throwButton.IsInteractable())
        {
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
            {
                throwButton.Select();
            }

            restoreThrowSelection = false;
        }
        int cooldown = Mathf.CeilToInt(manager.ThrowCooldownRemaining);
        if (cooldown != displayedCooldown && throwLabel != null)
        {
            throwLabel.text = cooldown > 0 ? $"Ready in {cooldown}s" : "Throw";
            displayedCooldown = cooldown;
        }
        bool canBuy = manager.Run.State == CampaignState.Active
            && Time.timeScale > 0;
        if (powerUpgradeButton != null)
            powerUpgradeButton.interactable =
                canBuy && manager.Coins >= TossUpgrades.PowerCost;
        if (criticalUpgradeButton != null)
            criticalUpgradeButton.interactable = canBuy
                && !manager.HasCriticalUpgrade
                && manager.Coins >= TossUpgrades.CriticalCost;
        if (powerLabel != null)
            powerLabel.text =
                $"POWER LV {manager.ThrowPowerLevel}\n+2 reward | {TossUpgrades.PowerCost} coins";
        if (criticalLabel != null)
            criticalLabel.text = manager.HasCriticalUpgrade
                ? "CRITICAL UNLOCKED\n25% chance | x2 reward"
                : $"CRITICAL | {TossUpgrades.CriticalCost} coins\n25% chance | x2 reward";
    }

    //HÁZENÍ
    public void TryThrow()
    {
        int reward = manager.TryTreeThrow();
        if (reward < 0) return;

        throwEffects.Play(reward > 0);

        string message = $"{manager.LastThrowGrade}! +{reward} coins";

        if (manager.LastChallengeBonus > 0)
            message += $"\nCHALLENGE COMPLETE! +{manager.LastChallengeBonus} coins";
        else if (manager.PerfectChallengeCompleted)
            message += "\nPERFECT CHALLENGE COMPLETED";
        else
            message += $"\nPERFECT CHALLENGE: {manager.PerfectHits}/{GameManager.PerfectChallengeGoal}";

        ShowResult(message);
        restoreThrowSelection = EventSystem.current != null
            && EventSystem.current.currentSelectedGameObject == throwButton.gameObject;
        throwButton.interactable = false;
    }

    //UPGRADY
    public void BuyThrowPower()
    {
        ShowResult(manager.TryBuyThrowPower()
            ? $"Power upgraded to level {manager.ThrowPowerLevel}!"
            : "Cannot buy power upgrade.");
    }
    public void BuyCritical()
    {
        ShowResult(manager.TryBuyCritical()
            ? "Critical hits unlocked!"
            : "Critical upgrade unavailable.");
    }

    //TEXT
    private void ShowResult(string message)
    {
        if (resultText != null)
            resultText.text = message;
    }

    public void ConfigureFeedback(TMP_Text label)
    {
        resultText = label;
    }
}
