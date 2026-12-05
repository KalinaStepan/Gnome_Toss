using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MinePanelController : MonoBehaviour
{
    //ROZHRANÍ
    [SerializeField] private TMP_Text statusText;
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

        if (label != null)
            label.text = manager.MineEmployees >= MineRules.MaxEmployees
                ? "MAX WORKERS"
                : $"HIRE\n{manager.MineHireCost} coins";

        if (statusText != null)
            statusText.text =
                $"Workers: {manager.MineEmployees}/{MineRules.MaxEmployees}\n" +
                $"+{manager.MineTickIncome} coins / {MineRules.IncomeInterval}s";
    }

    //NÁKUP
    public void HireMiner()
    {
        manager.TryHireMiner();
    }
}