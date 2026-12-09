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
    public bool HasSavedGame { get; private set; }
    public string ContinueScene => IsGameScene(data.lastScene) ? data.lastScene : "Hub";
    public string HubPanel { get => data.hubPanel; set => data.hubPanel = value; }
    private static bool IsGameScene(string scene) => scene == "Hub" || scene == "Tree" || scene == "Fortress";
    public float TreeTiming => Mathf.PingPong(data.treeProgress, 1f);
    public bool CanThrow => Run.State == CampaignState.Active && data.treeCooldownRemaining <= 0 && Time.timeScale > 0;
    public float ThrowCooldownRemaining => data.treeCooldownRemaining;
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
                HasSavedGame = true;
            }
            catch (ArgumentException) { Debug.LogWarning("Game save could not be read. Using default progress."); }
        }
        data.coins = Mathf.Max(0, data.coins);
        data.fortressWavesCompleted = Mathf.Clamp(data.fortressWavesCompleted, 0, FortressRules.MaxWave);
        BindCampaign();
        string scene = SceneManager.GetActiveScene().name;
        if (IsGameScene(scene))
            data.lastScene = scene;
        if (HasSavedGame || IsGameScene(scene))
            ApplyOfflineMineIncome();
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

    //VÝZVA
    public const int PerfectChallengeGoal = 20;
    public const int PerfectChallengeReward = 50;
    public int PerfectHits => data.perfectHits;
    public bool PerfectChallengeCompleted => data.perfectChallengeCompleted;
    public int LastChallengeBonus { get; private set; }

    //UPGRADY HÁZENÍ
    public int ThrowPowerLevel => data.throwPowerLevel;
    public bool HasCriticalUpgrade => data.luckLevel > 0;
    //Výsledek posledního hodu pro text na obrazovce.
    public string LastThrowGrade { get; private set; } = "";
    public bool TryBuyThrowPower()
    {
        //Nakupovat lze jen během aktivní a nepozastavené hry.
        if (Run.State != CampaignState.Active || Time.timeScale <= 0)
        {
            return false;
        }
        if (!TossUpgrades.TryBuyPower(data))
        {
            return false;
        }
        Commit();
        return true;
    }

    public bool TryBuyCritical()
    {
        if (Run.State != CampaignState.Active || Time.timeScale <= 0)
        {
            return false;
        }
        if (!TossUpgrades.TryBuyCritical(data))
        {
            return false;
        }
        Commit();
        return true;
    }

    //DŮL
    public int MineEmployees => data.mineEmployees;
    public int MineHireCost => MineRules.GetHireCost(data.mineEmployees);
    public int MineTickIncome => data.mineEmployees * MineRules.CoinsPerEmployee;

    public bool CanHireMiner => Run.State == CampaignState.Active
        && Time.timeScale > 0
        && data.mineEmployees < MineRules.MaxEmployees
        && data.coins >= MineHireCost;

    public bool TryHireMiner()
    {
        if (!CanHireMiner) return false;

        data.coins -= MineHireCost;

        if (data.mineEmployees == 0)
            data.mineProgressSeconds = 0;

        data.mineEmployees++;
        Commit();
        return true;
    }

    //PŘÍJEM
    private void AdvanceMine(double seconds)
    {
        if (seconds <= 0 || data.mineEmployees <= 0
            || Run.State != CampaignState.Active)
            return;

        data.mineProgressSeconds += seconds;

        long ticks = (long)Math.Floor(
            data.mineProgressSeconds / MineRules.IncomeInterval);

        if (ticks <= 0) return;

        data.mineProgressSeconds %= MineRules.IncomeInterval;

        long income = ticks * MineTickIncome;
        data.coins = (int)Math.Min(int.MaxValue, (long)data.coins + income);
        Commit();
    }

    //OFFLINE PŘÍJEM
    public int LastOfflineMineIncome { get; private set; }

    private void ApplyOfflineMineIncome()
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        long previous = data.mineLastUpdateUnix > 0
            ? data.mineLastUpdateUnix
            : data.lastSaveUnix;

        LastOfflineMineIncome = 0;

        if (previous > 0 && previous < now
            && data.mineEmployees > 0
            && Run.State == CampaignState.Active)
        {
            double seconds = Math.Min(
                now - previous, MineRules.OfflineCapHours * 3600L);

            int coinsBefore = data.coins;
            AdvanceMine(seconds);
            LastOfflineMineIncome = data.coins - coinsBefore;
        }

        data.mineLastUpdateUnix = Math.Max(data.mineLastUpdateUnix, now);
        Save();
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

        if (applicationPaused
            || !IsGameScene(scene)
            || Run.State != CampaignState.Active)
            return;

        float dt = Time.deltaTime;

        data.treeCooldownRemaining = Mathf.Max(
            0, data.treeCooldownRemaining - dt);

        data.treeProgress = (data.treeProgress + dt) % 2f;

        Run.Advance(dt);
        AdvanceMine(dt);

        saveTimer += dt;
        if (saveTimer >= 10)
        {
            saveTimer = 0;
            Save();
        }
    }
    public int TryTreeThrow()
    {
        return TryTreeThrow(TreeTiming);
    }

    public int TryTreeThrow(float displayedTiming)
    {
        if (!CanThrow || SceneManager.GetActiveScene().name != "Tree")
            return -1;

            if (float.IsNaN(displayedTiming) || float.IsInfinity(displayedTiming))
                return -1;

            float timing = Mathf.Clamp01(displayedTiming);

            data.treeProgress = data.treeProgress <= 1f
                ? timing
                : 2f - timing;

            LastChallengeBonus = 0;
            int baseReward = CampaignRules.ThrowReward(timing);

            LastThrowGrade = baseReward == 10
            ? "PERFECT"
            : baseReward == 5 ? "GOOD" : "MISS";

        //ODMĚNA
        int reward = TossUpgrades.GetReward(baseReward, data.throwPowerLevel);
        if (reward > 0 && HasCriticalUpgrade &&
            UnityEngine.Random.value < TossUpgrades.CriticalChance)
        {
            reward = (int)Math.Min(int.MaxValue, (long)reward * 2);
            LastThrowGrade += " CRITICAL";
        }

        //VÝZVA
        if (baseReward == 10 && !data.perfectChallengeCompleted)
        {
            data.perfectHits = Mathf.Min(
                PerfectChallengeGoal, data.perfectHits + 1);

            if (data.perfectHits >= PerfectChallengeGoal)
            {
                data.perfectChallengeCompleted = true;
                LastChallengeBonus = PerfectChallengeReward;
            }
        }

        //ULOŽENÍ
        data.treeCooldownRemaining = CampaignRules.ThrowCooldown;
        data.coins = (int)Math.Min(
            int.MaxValue, (long)data.coins + reward + LastChallengeBonus);
        Commit();
        return reward;
    }
    public void RestartCampaign()
    {
        if (Run.State == CampaignState.Active) return;
        StartNewCampaign();
    }

    public void StartNewCampaign()
    {
        data = new GameData();
        HasSavedGame = true;
        LastOfflineMineIncome = 0;
        LastChallengeBonus = 0;
        LastThrowGrade = "";
        BindCampaign(); saveTimer = 0;
        CampaignReplaced?.Invoke();
        Commit();
    }
    private void Commit() { Save(); DataChanged?.Invoke(); }
    public void Save()
    {
        if (!HasSavedGame && !IsGameScene(SceneManager.GetActiveScene().name)) return;
        Run?.Capture();

        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        data.lastSaveUnix = now;
        data.mineLastUpdateUnix = Math.Max(data.mineLastUpdateUnix, now);

        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
        HasSavedGame = true;
    }
    private void OnSceneChanged(Scene before, Scene after)
    {
        if (IsGameScene(after.name))
        {
            data.lastScene = after.name;
            if (after.name != "Hub") data.hubPanel = null;
        }
        else if (!IsGameScene(before.name))
            return;
        Save();
    }
    private void OnApplicationPause(bool paused)
    {
        if (Instance != this) return;

        applicationPaused = paused;

        if (paused)
            Save();
        else if (Run != null)
            ApplyOfflineMineIncome();
    }
    private void OnApplicationQuit() { if (Instance == this) Save(); }
    private void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.activeSceneChanged -= OnSceneChanged;
        if (Run != null) Run.Changed -= Commit;
        Instance = null;
    }
}
