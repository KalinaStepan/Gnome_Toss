using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class FortressController : MonoBehaviour
{
    [SerializeField] private TMP_Text status;
    [SerializeField] private TMP_Text health;
    [SerializeField] private TMP_Text coins;
    [SerializeField] private Button startButton;
    [SerializeField] private TMP_Text startLabel;
    [SerializeField] private FortressBattleView presentation;
    [SerializeField] private SceneReturnController navigation;
    public FortressBattle Battle => manager.Run.Battle;
    private GameManager manager;
    private Campaign bound;
    public void Configure(TMP_Text statusText, TMP_Text healthText, TMP_Text coinsText,
        Button start, FortressBattleView view, SceneReturnController returnController)
    {
        status = statusText; health = healthText; coins = coinsText; startButton = start;
        startLabel = start.GetComponentInChildren<TMP_Text>(); presentation = view; navigation = returnController;
    }
    private void Awake()
    {
        manager = GameManager.EnsureInstance();
        manager.CampaignReplaced += Bind;
        startButton.gameObject.SetActive(false);
        Bind();
    }
    private void Bind()
    {
        if (bound != null) bound.WaveStarted -= OnWaveStarted;
        bound = manager.Run;
        bound.WaveStarted += OnWaveStarted;
        presentation.Bind(Battle);
    }
    private void OnWaveStarted() { presentation.Clear(); }
    private void Update()
    {
        var run = manager.Run;
        coins.text = $"Coins: {manager.Coins} | Waves cleared: {manager.FortressWavesCompleted}/{FortressRules.MaxWave}";
        float max = Battle.State == FortressBattleState.Fighting ? Battle.Stats.Health : run.Stats.Health;
        var stats = Battle.State == FortressBattleState.Fighting ? Battle.Stats : run.Stats;
        health.text = $"Walls: {Mathf.CeilToInt(run.WallHealth)}/{stats.WallHealth:0} HP | Fortress: {Mathf.CeilToInt(run.Health)}/{max:0} HP\n{stats.Archers} Archers / {stats.Warriors} Warriors";
        status.text = run.State == CampaignState.Defeat ? "Fortress destroyed. This run is over." :
            run.State == CampaignState.Victory ? "Victory! You survived all five days." :
            Battle.State == FortressBattleState.Fighting ? $"Wave {Battle.Wave} | Defeated: {Battle.Killed}/{Battle.EnemyCount}" :
            run.NextWaveIn < 0 ? "All attacks defeated. Survive until the end of day 5." : $"Next attack in {Mathf.CeilToInt((float)run.NextWaveIn)}s. Defense is automatic.";
    }
    private void OnDestroy()
    {
        if (manager != null) manager.CampaignReplaced -= Bind;
        if (bound != null) bound.WaveStarted -= OnWaveStarted;
    }
}
