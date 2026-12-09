using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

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
    private float displayedTiming;
    private int displayedCooldown = -1;
    private bool restoreThrowSelection;
    private void Awake()
    {
        manager = GameManager.EnsureInstance();
        timingBar.SetValueWithoutNotify(manager.TreeTiming);
        displayedTiming = timingBar.normalizedValue;
        throwLabel = throwButton.GetComponentInChildren<TMP_Text>();

        if (powerUpgradeButton != null)
            powerLabel = powerUpgradeButton.GetComponentInChildren<TMP_Text>();

        if (criticalUpgradeButton != null)
            criticalLabel = criticalUpgradeButton.GetComponentInChildren<TMP_Text>();
    }
    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        bool spacePressed = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
        bool spacePressed = Input.GetKeyDown(KeyCode.Space);
#endif
        if (spacePressed)
            TryThrow();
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
        int powerCost = TossUpgrades.GetPowerCost(manager.ThrowPowerLevel);
        bool canBuy = manager.Run.State == CampaignState.Active
            && Time.timeScale > 0;
        if (powerUpgradeButton != null)
            powerUpgradeButton.interactable =
                canBuy && manager.ThrowPowerLevel < int.MaxValue && manager.Coins >= powerCost;
        if (criticalUpgradeButton != null)
            criticalUpgradeButton.interactable = canBuy
                && !manager.HasCriticalUpgrade
                && manager.Coins >= TossUpgrades.CriticalCost;
        if (powerLabel != null)
            powerLabel.text =
                $"Throw multiplier x{TossUpgrades.GetMultiplier(manager.ThrowPowerLevel):0.0}\n+0.2x | {powerCost} coins";
        if (criticalLabel != null)
            criticalLabel.text = manager.HasCriticalUpgrade
                ? "CRITICAL UNLOCKED\n25% chance | x2 reward"
                : $"CRITICAL | {TossUpgrades.CriticalCost} coins\n25% chance | x2 reward";
    }

    private void LateUpdate()
    {
        timingBar.SetValueWithoutNotify(manager.TreeTiming);
        displayedTiming = timingBar.normalizedValue;
    }

    //HÁZENÍ
    public void TryThrow()
    {
        int reward = manager.TryTreeThrow(displayedTiming);
        if (reward < 0) return;

        if (throwEffects != null)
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
