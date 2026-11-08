using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private GameData data = new GameData();
    public int Coins => data.coins;
    public int ThrowPowerLevel => data.throwPowerLevel;
    // Zavolání nakupního tlačítka
    public void BuyThrowPower()
    {
        if (!TossUpgrades.TryBuyThrowPower(data))
        {
            Debug.Log($"Na upgrade potřebuješ {TossUpgrades.ThrowPowerCost} mincí.");
            return;
        }
        Debug.Log($"Síla hodu: úroveň {ThrowPowerLevel}. Zbývá {Coins} mincí.");
    }
    // Spuštění správce
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

    }
    // Přidávání mincí
    public void AddCoins(int amount)
    {
        if(amount <=0)
        {
            return;
        }
        data.coins += amount;
        Debug.Log($"Přidáno {amount} mincí. Celkem: {Coins}");
    }

    // Úklid při odstranění
     private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public bool HasCriticalUpgrade => data.luckLevel > 0;
    public void BuyCritical()
    {
        if (HasCriticalUpgrade)
        {
            Debug.Log("Kritický hod už je odemčený.");
            return;
        }
        if (!TossUpgrades.TryBuyCritical(data))
        {
            Debug.Log($"Na kritický hod potřebuješ {TossUpgrades.CriticalCost} mincí.");
            return;
        }
        Debug.Log($"Kritický hod odemčen. Zbývá {Coins} mincí.");
    }
}
