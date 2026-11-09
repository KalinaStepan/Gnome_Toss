using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public const string SaveKey = "GnomeToss.GameData.v1";
    [SerializeField] private GameData data = new GameData();
    public int Coins => data.coins;
    public int FortressWavesCompleted => data.fortressWavesCompleted;
    public event Action DataChanged;
    public event Action CampaignReplaced;
    public Campaign Run { get; private set; }
    public float TreeTiming => Mathf.PingPong(data.treeProgress, 1f);
    public bool CanThrow => Run.State == CampaignState.Active && data.treeCooldownRemaining <= 0 && Time.timeScale > 0;
    private float saveTimer;
    private bool applicationPaused;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        if (PlayerPrefs.HasKey(SaveKey))
        {
            try
            {
                var loaded = new GameData();
                JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(SaveKey), loaded);
                data = loaded;
            }
            catch (ArgumentException) { Debug.LogWarning("Game save could not be read. Using default progress."); }
        }
        data.coins = Mathf.Max(0, data.coins);
        data.fortressWavesCompleted = Mathf.Clamp(data.fortressWavesCompleted, 0, FortressRules.MaxWave);
        BindCampaign();
        SceneManager.activeSceneChanged += OnSceneChanged;
    }

    public static GameManager EnsureInstance()
    {
        if (Instance == null) new GameObject("GameManager").AddComponent<GameManager>();
        return Instance;
    }
    public void AddCoins(int amount)
    {
        if (amount <= 0 || Run.State != CampaignState.Active) return;
        data.coins = (int)Math.Min(int.MaxValue, (long)data.coins + amount);
        Commit();
    }
    public int GetFortressLevel(FortressUpgrade upgrade)
    {
        switch (upgrade)
        {
            case FortressUpgrade.Walls: return data.wallsTier;
            case FortressUpgrade.Fortress: return data.fortressTier;
            case FortressUpgrade.TrainingGrounds: return data.trainingGroundsTier;
            default: throw new ArgumentOutOfRangeException(nameof(upgrade));
        }
    }
    public FortressStats GetFortressStats() => Run.Stats;
    public int ArcherCount => data.archerCount;
    public int DefenderCapacity => FortressRules.Capacity(data.trainingGroundsTier);
    public bool TrySetArcherCount(int count)
    {
        if (Run.State != CampaignState.Active || Time.timeScale <= 0 || count < 0 || count > DefenderCapacity) return false;
        data.archerCount = count;
        Commit();
        return true;
    }
    public bool TryBuyFortressUpgrade(FortressUpgrade upgrade)
    {
        if (Run.State != CampaignState.Active || Time.timeScale <= 0) return false;
        int level = GetFortressLevel(upgrade);
        int cost = FortressRules.UpgradeCost(upgrade, level);
        if (level >= FortressRules.MaxLevel || data.coins < cost) return false;
        float oldHealth = GetFortressStats().Health;
        float oldWallHealth = GetFortressStats().WallHealth;
        data.coins -= cost;
        switch (upgrade)
        {
            case FortressUpgrade.Walls: data.wallsTier++; break;
            case FortressUpgrade.Fortress: data.fortressTier++; break;
            case FortressUpgrade.TrainingGrounds: data.trainingGroundsTier++; data.archerCount++; break;
        }
        if (Run.Battle.State != FortressBattleState.Fighting)
        {
            data.fortressHealth += GetFortressStats().Health - oldHealth;
            data.wallHealth += GetFortressStats().WallHealth - oldWallHealth;
        }
        Commit();
        return true;
    }
    private void BindCampaign()
    {
        if (Run != null) Run.Changed -= Commit;
        Run = new Campaign(data);
        Run.Changed += Commit;
    }
    private void Update()
    {
        string scene = SceneManager.GetActiveScene().name;
        if (applicationPaused || (scene != "Hub" && scene != "Tree" && scene != "Fortress") || Run.State != CampaignState.Active) return;
        float dt = Time.deltaTime;
        data.treeCooldownRemaining = Mathf.Max(0, data.treeCooldownRemaining - dt);
        data.treeProgress = (data.treeProgress + dt) % 2f;
        Run.Advance(dt);
        saveTimer += dt;
        if (saveTimer >= 10) { saveTimer = 0; Save(); }
    }
    public int TryTreeThrow()
    {
        if (!CanThrow || SceneManager.GetActiveScene().name != "Tree") return -1;
        int reward = CampaignRules.ThrowReward(TreeTiming);
        data.treeCooldownRemaining = CampaignRules.ThrowCooldown;
        data.coins = (int)Math.Min(int.MaxValue, (long)data.coins + reward);
        Commit();
        return reward;
    }
    public void RestartCampaign()
    {
        if (Run.State == CampaignState.Active) return;
        data = new GameData();
        BindCampaign(); saveTimer = 0;
        CampaignReplaced?.Invoke();
        Commit();
    }
    private void Commit() { Save(); DataChanged?.Invoke(); }
    public void Save()
    {
        Run?.Capture();
        data.lastSaveUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }
    private void OnSceneChanged(Scene before, Scene after) { Save(); }
    private void OnApplicationPause(bool paused) { applicationPaused = paused; if (paused && Instance == this) Save(); }
    private void OnApplicationQuit() { if (Instance == this) Save(); }
    private void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.activeSceneChanged -= OnSceneChanged;
        if (Run != null) Run.Changed -= Commit;
        Instance = null;
    }
}
