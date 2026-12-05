using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShackUpgradesController : MonoBehaviour
{
    //ROZHRANÍ
    [SerializeField] private Button powerUpgradeButton;
    [SerializeField] private Button criticalUpgradeButton;
    private GameManager manager;
    private TMP_Text powerLabel;
    private TMP_Text criticalLabel;

    private void Awake()
    {
        manager = GameManager.EnsureInstance();

        if (powerUpgradeButton != null)
            powerLabel = powerUpgradeButton.GetComponentInChildren<TMP_Text>();

        if (criticalUpgradeButton != null)
            criticalLabel = criticalUpgradeButton.GetComponentInChildren<TMP_Text>();
    }

    private void Update()
    {
        bool canBuy = manager.Run.State == CampaignState.Active
            && Time.timeScale > 0;

        int cost = TossUpgrades.GetPowerCost(manager.ThrowPowerLevel);

        string multiplier = TossUpgrades.GetMultiplier(manager.ThrowPowerLevel)
            .ToString("F1", System.Globalization.CultureInfo.InvariantCulture);

        if (powerUpgradeButton != null)
            powerUpgradeButton.interactable = canBuy
                && manager.ThrowPowerLevel < int.MaxValue
                && manager.Coins >= cost;

        if (criticalUpgradeButton != null)
            criticalUpgradeButton.interactable = canBuy
                && !manager.HasCriticalUpgrade
                && manager.Coins >= TossUpgrades.CriticalCost;

        if (powerLabel != null)
            powerLabel.text =
                $"THROW MULTIPLIER x{multiplier}\n+0.2x | {cost} coins";

        if (criticalLabel != null)
            criticalLabel.text = manager.HasCriticalUpgrade
                ? "LUCKY THROW UNLOCKED\n25% chance | x2 coins"
                : $"LUCKY THROW | {TossUpgrades.CriticalCost} coins\n25% chance | x2 coins";
    }

    //UPGRADY
    public void BuyThrowPower()
    {
        manager.TryBuyThrowPower();
    }

    public void BuyCritical()
    {
        manager.TryBuyCritical();
    }
}