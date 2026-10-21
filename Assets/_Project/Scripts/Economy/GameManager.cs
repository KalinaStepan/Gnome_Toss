using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private GameData data = new GameData();
    public int Coins => data.coins;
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
}
