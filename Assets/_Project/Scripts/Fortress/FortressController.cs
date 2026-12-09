using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class FortressController : MonoBehaviour
{
    [SerializeField] private TMP_Text status;
    [SerializeField] private TMP_Text health;
    [SerializeField] private Button startButton;
    [SerializeField] private FortressBattleView presentation;
    public FortressBattle Battle => manager.Run.Battle;
    private GameManager manager;
    private Campaign bound;
    public void Configure(TMP_Text statusText, TMP_Text defendersText, Button start, FortressBattleView view)
    {
        status = statusText;
        health = defendersText;
        startButton = start;
        presentation = view;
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
        var stats = Battle.State == FortressBattleState.Fighting ? Battle.Stats : run.Stats;
        health.text = $"{stats.Archers} archers  ·  {stats.Warriors} warriors";
        status.text = Battle.State == FortressBattleState.Fighting
            ? $"Enemies defeated  {Battle.Killed}/{Battle.EnemyCount}"
            : $"Waves cleared  {manager.FortressWavesCompleted}/{FortressRules.MaxWave}";
    }
    private void OnDestroy()
    {
        if (manager != null) manager.CampaignReplaced -= Bind;
        if (bound != null) bound.WaveStarted -= OnWaveStarted;
    }
}
