using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MinePanelController : MonoBehaviour
{
    [SerializeField] private TMP_Text summary;

    private GameManager manager;
    private Button hireButton;
    private TMP_Text label;

    private void Awake()
    {
        manager = GameManager.EnsureInstance();
        hireButton = GetComponent<Button>();
        label = GetComponentInChildren<TMP_Text>();
    }

    private void Update()
    {
        hireButton.interactable = manager.CanHireMiner;

        label.text = manager.MineEmployees >= MineRules.MaxEmployees
            ? "Max workers"
            : $"Hire miner · {manager.MineHireCost} coins";

        summary.text = $"<b>Workers</b>  {manager.MineEmployees}/{MineRules.MaxEmployees}\n" +
            $"<b>Income</b>  {manager.MineTickIncome} coins / {MineRules.IncomeInterval}s\n" +
            $"Miners earn coins while you are away for up to {MineRules.OfflineCapHours} hours.";
        if (manager.LastOfflineMineIncome > 0)
            summary.text += $"\n<color=#FFD470>Earned while away  +{manager.LastOfflineMineIncome} coins</color>";
    }

    public void HireMiner()
    {
        manager.TryHireMiner();
    }
}
