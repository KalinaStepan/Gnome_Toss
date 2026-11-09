using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class FortressUpgradesPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text balance;
    [SerializeField] private TMP_Text feedback;
    [SerializeField] private TMP_Text[] descriptions;
    [SerializeField] private Button[] buyButtons;
    [SerializeField] private HubNavigationController navigation;
    [SerializeField] private TMP_Text allocation;
    [SerializeField] private Button moreArchers;
    [SerializeField] private Button moreWarriors;
    private GameManager manager;
    private UnityAction[] handlers;
    public void Configure(TMP_Text coins, TMP_Text message, TMP_Text[] labels, Button[] buttons, HubNavigationController nav)
    { balance = coins; feedback = message; descriptions = labels; buyButtons = buttons; navigation = nav; }
    public void ConfigureAllocation(TMP_Text label, Button archers, Button warriors)
    { allocation = label; moreArchers = archers; moreWarriors = warriors; }
    private void Awake()
    {
        manager = GameManager.EnsureInstance();
        moreArchers.onClick.AddListener(AddArcher);
        moreWarriors.onClick.AddListener(AddWarrior);
        handlers = new UnityAction[buyButtons.Length];
        for (int i = 0; i < buyButtons.Length; i++)
        {
            var upgrade = (FortressUpgrade)i;
            handlers[i] = () => Buy(upgrade);
            buyButtons[i].onClick.AddListener(handlers[i]);
        }
    }
    private void OnEnable() { manager.DataChanged += Refresh; feedback.text = "Upgrades apply to your next battle."; Refresh(); }
    private void OnDisable() { if (manager != null) manager.DataChanged -= Refresh; }
    private void Buy(FortressUpgrade upgrade)
    {
        if (Time.timeScale == 0) return;
        navigation.PlayButtonClickSound();
        feedback.text = manager.TryBuyFortressUpgrade(upgrade)
            ? $"{FortressRules.UpgradeName(upgrade)} upgraded!" : "Not enough coins, or maximum level reached.";
        Refresh();
    }
    private void AddArcher() { Allocate(1); }
    private void AddWarrior() { Allocate(-1); }
    private void Allocate(int change)
    {
        if (!manager.TrySetArcherCount(manager.ArcherCount + change)) return;
        navigation.PlayButtonClickSound();
        feedback.text = "Defender allocation saved for the next wave.";
    }
    private void Refresh()
    {
        balance.text = $"Coins: {manager.Coins}";
        allocation.text = $"NEXT WAVE: {manager.ArcherCount} Archers / {manager.DefenderCapacity-manager.ArcherCount} Warriors\nShared capacity: {manager.DefenderCapacity}. Reassign defenders for free.";
        moreArchers.interactable = manager.Run.State == CampaignState.Active && manager.ArcherCount < manager.DefenderCapacity;
        moreWarriors.interactable = manager.Run.State == CampaignState.Active && manager.ArcherCount > 0;
        for (int i = 0; i < buyButtons.Length; i++)
        {
            var upgrade = (FortressUpgrade)i;
            int level = manager.GetFortressLevel(upgrade);
            bool max = level >= FortressRules.MaxLevel;
            int cost = FortressRules.UpgradeCost(upgrade, level);
            descriptions[i].text = $"{FortressRules.UpgradeName(upgrade)}  |  Tier {level}/{FortressRules.MaxLevel}\n" +
                FortressRules.UpgradeEffect(upgrade, level) + (max ? "  |  Maximum level" : "  ->  " + FortressRules.UpgradeEffect(upgrade, level + 1));
            buyButtons[i].GetComponentInChildren<TMP_Text>().text = max ? "MAX" : $"Upgrade: {cost} coins";
            buyButtons[i].interactable = !max && manager.Coins >= cost && manager.Run.State == CampaignState.Active;
        }
    }
    private void OnDestroy()
    {
        if (moreArchers != null) moreArchers.onClick.RemoveListener(AddArcher);
        if (moreWarriors != null) moreWarriors.onClick.RemoveListener(AddWarrior);
        if (handlers == null) return;
        for (int i = 0; i < buyButtons.Length; i++) if (buyButtons[i] != null) buyButtons[i].onClick.RemoveListener(handlers[i]);
    }
}
