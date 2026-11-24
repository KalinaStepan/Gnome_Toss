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
    private GameManager manager;
    private bool restarting;
    public void Configure(TMP_Text header, GameObject panel, TMP_Text message, Button button, AudioSource source, AudioClip clip)
    { overview = header; endPanel = panel; result = message; restart = button; effects = source; click = clip; }
    private void Awake()
    {
        manager = GameManager.EnsureInstance();
        restart.onClick.AddListener(Restart);
    }
    private void Update()
    {
        var run = manager.Run;
        int seconds = Mathf.CeilToInt((float)run.DayRemaining);
        string attack = run.Battle.State == FortressBattleState.Fighting ? $"UNDER ATTACK - Wave {run.Battle.Wave}" :
            run.NextWaveIn < 0 ? "No more attacks" : $"Next attack: {Mathf.CeilToInt((float)run.NextWaveIn)}s";
        string dayAndAttack = $"Day {run.Day}/5   ·   {seconds / 60:00}:{seconds % 60:00}     {attack}";
        overview.text = showResources
            ? $"{dayAndAttack}\nWalls {Mathf.CeilToInt(run.WallHealth)}   ·   Fortress {Mathf.CeilToInt(run.Health)}   ·   Coins {manager.Coins}"
            : dayAndAttack;
        overview.color = run.Battle.State == FortressBattleState.Fighting ? new Color(1,.55f,.45f) :
            run.NextWaveIn >= 0 && run.NextWaveIn <= 30 ? new Color(1,.85f,.3f) : Color.white;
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
