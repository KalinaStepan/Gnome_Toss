using TMPro;
using UnityEngine;

public sealed class HubGuideController : MonoBehaviour
{
    [SerializeField] private TMP_Text guideBody;
    private GameManager manager;

    public void Configure(TMP_Text body) => guideBody = body;

    private void Awake() => manager = GameManager.EnsureInstance();

    private void OnEnable()
    {
        manager.DataChanged += Refresh;
        Refresh();
    }

    private void OnDisable() => manager.DataChanged -= Refresh;

    private void Refresh()
    {
        if (manager.Run.Battle.State == FortressBattleState.Fighting)
            guideBody.text = "Visit the Fortress to watch your defenders.";
        else if (manager.Coins >= TossUpgrades.PowerCost
            && manager.ThrowPowerLevel == 1 && manager.MineEmployees == 0)
            guideBody.text = "Spend coins at the Shack or hire a miner.";
        else
            guideBody.text = "Toss mushrooms at the Tree to fund your defenses.";
    }
}
