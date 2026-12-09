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
    private GameManager manager;
    private bool restarting;
    public void Configure(TMP_Text header, GameObject panel, TMP_Text message, Button button, AudioSource source, AudioClip clip)
    { overview = header; endPanel = panel; result = message; restart = button; effects = source; click = clip; }

    public void ConfigureHeader(TMP_Text header) => overview = header;

    private void Awake()
    {
        manager = GameManager.EnsureInstance();
        restart.onClick.AddListener(Restart);
    }
    private void Update()
    {
        var run = manager.Run;
        int seconds = Mathf.CeilToInt((float)run.DayRemaining);
        var battle = run.Battle;
        var stats = battle.State == FortressBattleState.Fighting ? battle.Stats : run.Stats;
        string attack;
        if (battle.State == FortressBattleState.Fighting)
            attack = $"<color=#FFADA0><b>Wave {battle.Wave}/{FortressRules.MaxWave} attacking</b></color>";
        else if (run.NextWaveIn < 0)
            attack = "All waves cleared";
        else
        {
            string countdown = $"Next attack in {Mathf.CeilToInt((float)run.NextWaveIn)}s";
            attack = run.NextWaveIn <= 30 ? $"<color=#FFD470>{countdown}</color>" : countdown;
        }

        overview.text = $"<b>Day {run.Day}/{CampaignRules.Days}</b>  ·  {seconds / 60:00}:{seconds % 60:00}  ·  {attack}\n" +
            $"<color=#FFD470><b>{manager.Coins} coins</b></color>  ·  Walls {Mathf.CeilToInt(run.WallHealth)}/{stats.WallHealth:0}" +
            $"  ·  Fortress {Mathf.CeilToInt(run.Health)}/{stats.Health:0}";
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
