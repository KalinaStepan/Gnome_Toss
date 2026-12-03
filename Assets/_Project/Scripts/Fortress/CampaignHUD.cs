using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class CampaignHUD : MonoBehaviour
{
    [SerializeField] private TMP_Text overview;
    [SerializeField] private GameObject endPanel;
    [SerializeField] private TMP_Text result;
    [SerializeField] private Button restart;
    [SerializeField] private AudioSource effects;
    [SerializeField] private AudioClip click;
    [SerializeField] private bool showResources = true;
    [SerializeField] private Image headerBackground;
    private static readonly Color CalmHeaderColor = new Color(0.11f, 0.16f, 0.15f, 0.94f);
    private static readonly Color WarningHeaderColor = new Color(0.24f, 0.20f, 0.11f, 0.95f);
    private static readonly Color AttackHeaderColor = new Color(0.40f, 0.13f, 0.11f, 0.96f);
    private GameManager manager;
    private bool restarting;
    public void Configure(TMP_Text header, GameObject panel, TMP_Text message, Button button, AudioSource source, AudioClip clip)
    { overview = header; endPanel = panel; result = message; restart = button; effects = source; click = clip; }
    private void Awake()
    {
        manager = GameManager.EnsureInstance();
        if (headerBackground == null)
        {
            var header = transform.Find("CampaignHeader");
            if (header != null) headerBackground = header.GetComponent<Image>();
        }
        restart.onClick.AddListener(Restart);
    }
    private void Update()
    {
        var run = manager.Run;
        int seconds = Mathf.CeilToInt((float)run.DayRemaining);
        string attack = run.Battle.State == FortressBattleState.Fighting
            ? $"<color=#FCA5A5><b>UNDER ATTACK - Wave {run.Battle.Wave}/{FortressRules.MaxWave}</b></color>"
            : run.NextWaveIn < 0
                ? "All waves cleared"
                : $"Next attack: {Mathf.CeilToInt((float)run.NextWaveIn)}s";
        string dayAndAttack = $"Day {run.Day}/{CampaignRules.Days}  |  {seconds / 60:00}:{seconds % 60:00}  |  {attack}";
        overview.text = showResources
            ? $"{dayAndAttack}\nWalls {Mathf.CeilToInt(run.WallHealth)}  ·  Fortress {Mathf.CeilToInt(run.Health)}  ·  <color=#FFD470><b>Coins {manager.Coins}</b></color>"
            : dayAndAttack;

        bool fighting = run.Battle.State == FortressBattleState.Fighting;
        bool warning = !fighting && run.NextWaveIn >= 0 && run.NextWaveIn <= 30;
        overview.color = fighting ? new Color(1f, 0.88f, 0.86f) : warning ? new Color(1f, 0.93f, 0.72f) : new Color(0.96f, 0.92f, 0.85f);
        if (headerBackground != null)
            headerBackground.color = fighting ? AttackHeaderColor : warning ? WarningHeaderColor : CalmHeaderColor;
        bool ended = run.State != CampaignState.Active;
        endPanel.SetActive(ended);
        if (ended)
        {
            result.text = run.State == CampaignState.Victory ? "VICTORY\nYou survived five days!\nStart a new run from day 1." :
                $"FORTRESS DESTROYED\nYour run ended on day {run.Day}.\nA new run resets coins and upgrades.";
            restart.interactable = !restarting && Time.timeScale > 0;
        }
    }
    private void Restart()
    {
        if (restarting || Time.timeScale <= 0 || manager.Run.State == CampaignState.Active) return;
        restarting = true;
        StartCoroutine(RestartWithSound());
    }
    private IEnumerator RestartWithSound()
    {
        if (effects != null && click != null)
        {
            effects.PlayOneShot(click);
            yield return new WaitForSecondsRealtime(click.length);
        }
        manager.RestartCampaign();
        SceneManager.LoadScene("Hub");
    }
    private void OnDestroy() { if (restart != null) restart.onClick.RemoveListener(Restart); }
}
