using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MinePanelController : MonoBehaviour
{
    //ROZHRANÍ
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

        string hireText = manager.MineEmployees >= MineRules.MaxEmployees
            ? "MAX WORKERS"
            : $"HIRE: {manager.MineHireCost} coins";

        if (label != null)
            label.text =
                $"MINE: {manager.MineEmployees}/{MineRules.MaxEmployees} workers\n" +
                $"+{manager.MineTickIncome} coins / {MineRules.IncomeInterval}s\n" +
                hireText + $"\nOFFLINE: +{manager.LastOfflineMineIncome} coins";
    }

    //NÁKUP
    public void HireMiner()
    {
        manager.TryHireMiner();
    }
}