using TMPro;
using UnityEngine;

/// <summary>
/// Displays a contextual "What to do next" guide card and map-pin status badges in the Hub scene.
/// </summary>
public sealed class HubGuideController : MonoBehaviour
{
    [SerializeField] private TMP_Text guideTitle;
    [SerializeField] private TMP_Text guideBody;
    [SerializeField] private GameObject treeBadge;
    [SerializeField] private GameObject shackBadge;
    [SerializeField] private GameObject minesBadge;
    [SerializeField] private GameObject fortressUpgradesBadge;
    [SerializeField] private GameObject fortressAttackBadge;

    private GameManager manager;
    private float nextRefreshTime;

    public void Configure(
        TMP_Text title,
        TMP_Text body,
        GameObject tree,
        GameObject shack,
        GameObject mines,
        GameObject fortressUpgrades,
        GameObject fortressAttack)
    {
        guideTitle = title;
        guideBody = body;
        treeBadge = tree;
        shackBadge = shack;
        minesBadge = mines;
        fortressUpgradesBadge = fortressUpgrades;
        fortressAttackBadge = fortressAttack;
    }

    private void Awake()
    {
        manager = GameManager.EnsureInstance();
    }

    private void OnEnable()
    {
        if (manager != null)
            manager.DataChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (manager != null)
            manager.DataChanged -= Refresh;
    }

    private void Update()
    {
        if (Time.unscaledTime < nextRefreshTime)
            return;
        nextRefreshTime = Time.unscaledTime + 0.25f;
        Refresh();
    }

    private void Refresh()
    {
        if (manager == null)
            return;

        var run = manager.Run;
        bool fighting = run.Battle.State == FortressBattleState.Fighting;

        if (guideTitle != null)
        {
            guideTitle.text = fighting
                ? "<color=#FCA5A5>UNDER ATTACK!</color>"
                : $"WHAT TO DO (DAY {run.Day}/{CampaignRules.Days})";
        }

        if (guideBody != null)
        {
            bool hasEconomy = manager.ThrowPowerLevel > 1 || manager.HasCriticalUpgrade || manager.MineEmployees > 0;
            bool hasFortressUpgrade =
                manager.GetFortressLevel(FortressUpgrade.Walls) > 1 ||
                manager.GetFortressLevel(FortressUpgrade.Fortress) > 1 ||
                manager.GetFortressLevel(FortressUpgrade.TrainingGrounds) > 1;

            if (fighting)
            {
                guideBody.text =
                    $"<b>Wave {run.Battle.Wave}/{FortressRules.MaxWave} is attacking!</b>\n" +
                    "• Open <b>Fortress</b> to watch defense\n" +
                    "• Or toss mushrooms at <b>Tree</b>";
            }
            else
            {
                string step1 = manager.Coins >= 20 || hasEconomy
                    ? "<color=#3E5C23>✓ 1. Toss mushrooms at Tree</color>"
                    : "<b>1. Go to Tree</b> → earn coins";
                string step2 = hasEconomy
                    ? "<color=#3E5C23>✓ 2. Boost income (Shack/Mines)</color>"
                    : "<b>2. Shack / Mines</b> → boost income";
                string step3 = hasFortressUpgrade
                    ? "<color=#3E5C23>✓ 3. Upgrade Fortress & survive</color>"
                    : "<b>3. Fortress Upgrades</b> → prepare";

                guideBody.text = $"{step1}\n{step2}\n{step3}";
            }
        }

        if (treeBadge != null)
            treeBadge.SetActive(manager.Coins < 20 && manager.CanThrow);

        bool canShackUpgrade = manager.Run.State == CampaignState.Active &&
            (manager.Coins >= TossUpgrades.PowerCost || (!manager.HasCriticalUpgrade && manager.Coins >= TossUpgrades.CriticalCost));
        if (shackBadge != null)
            shackBadge.SetActive(canShackUpgrade);

        if (minesBadge != null)
            minesBadge.SetActive(manager.CanHireMiner);

        bool canFortressUpgrade = false;
        if (manager.Run.State == CampaignState.Active)
        {
            foreach (FortressUpgrade u in System.Enum.GetValues(typeof(FortressUpgrade)))
            {
                int lvl = manager.GetFortressLevel(u);
                if (lvl < FortressRules.MaxLevel && manager.Coins >= FortressRules.UpgradeCost(u, lvl))
                {
                    canFortressUpgrade = true;
                    break;
                }
            }
        }

        if (fortressUpgradesBadge != null)
            fortressUpgradesBadge.SetActive(canFortressUpgrade);

        if (fortressAttackBadge != null)
            fortressAttackBadge.SetActive(fighting);
    }
}
