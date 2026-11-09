using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Replace this presentation component, or assign an enemy UI prefab, without changing combat.
// Combat events can drive final audio, projectiles and animations independently.
public sealed class FortressPlaceholderView : FortressBattleView
{
    [SerializeField] private RectTransform battlefield;
    [SerializeField] private RectTransform enemyPrefab;
    [SerializeField] private TMP_Text combatLog;
    private FortressBattle battle;
    private readonly Dictionary<int, RectTransform> views = new Dictionary<int, RectTransform>();
    private readonly List<GameObject> defenders = new List<GameObject>();
    public void Configure(RectTransform field, TMP_Text log) { battlefield = field; combatLog = log; }
    public override void Bind(FortressBattle model)
    {
        Unbind(); battle = model; Clear();
        battle.EnemySpawned += Spawn;
        battle.EnemyKilled += Remove;
        battle.DefenderAttacked += Shot;
        battle.EnemyJumped += Jump;
        battle.EnemyAttacked += Attack;
        foreach (var enemy in battle.Enemies) Spawn(enemy);
    }
    public override void Clear()
    {
        foreach (var view in views.Values) if (view != null) Destroy(view.gameObject);
        views.Clear();
        foreach (var defender in defenders) if (defender != null) Destroy(defender);
        defenders.Clear();
        if (battle != null)
        {
            var stats = battle.State == FortressBattleState.Ready ? GameManager.Instance.GetFortressStats() : battle.Stats;
            for (int i=0;i<stats.Archers+stats.Warriors;i++)
            {
                bool archer=i<stats.Archers;
                int index=archer?i:i-stats.Archers;
                var marker=new GameObject(archer?"Archer":"Warrior",typeof(RectTransform),typeof(Image));
                var rect=(RectTransform)marker.transform;rect.SetParent(battlefield,false);
                rect.anchorMin=rect.anchorMax=new Vector2(archer?.20f:.25f,.12f+index*.1f);
                rect.sizeDelta=new Vector2(28,22);
                marker.GetComponent<Image>().color=archer?new Color(.3f,.7f,.4f):new Color(.3f,.5f,.9f);
                marker.GetComponent<Image>().raycastTarget=false;
                defenders.Add(marker);
            }
        }
        combatLog.text = "Green: Archers | Blue: Warriors. Jumping Goblins bypass walls.";
    }
    private void Spawn(FortressEnemy enemy)
    {
        RectTransform rect;
        if (enemyPrefab != null) rect = Instantiate(enemyPrefab, battlefield);
        else
        {
            var go = new GameObject(enemy.Kind.ToString(), typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            rect = (RectTransform)go.transform;
            rect.SetParent(battlefield, false);
            var image = go.GetComponent<Image>();
            image.color = enemy.Kind == FortressEnemyKind.Orc ? new Color(.65f,.3f,.65f) :
                enemy.Kind == FortressEnemyKind.JumpingGoblin ? new Color(.9f,.65f,.2f) : new Color(.8f,.35f,.3f);
            image.raycastTarget = false;
            var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.transform.SetParent(rect, false);
            label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.sizeDelta = Vector2.zero;
            label.fontSize = 16; label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false;
        }
        rect.sizeDelta = new Vector2(105, 58);
        views.Add(enemy.Id, rect);
        Position(enemy, rect);
    }
    private void LateUpdate()
    {
        if (battle == null) return;
        foreach (var enemy in battle.Enemies)
            if (views.TryGetValue(enemy.Id, out var rect)) Position(enemy, rect);
    }
    private void Position(FortressEnemy enemy, RectTransform rect)
    {
        var anchor = new Vector2(.12f + .8f * enemy.Distance / 100, .22f + (enemy.Id % 4) * .18f);
        rect.anchorMin = rect.anchorMax = anchor; rect.anchoredPosition = Vector2.zero;
        var label = rect.GetComponentInChildren<TMP_Text>();
        if (label != null) label.text = $"{FortressRules.EnemyName(enemy.Kind)}\n{Mathf.CeilToInt(enemy.Health)} HP";
    }
    private void Remove(FortressEnemy enemy)
    {
        if (views.TryGetValue(enemy.Id, out var rect)) Destroy(rect.gameObject);
        views.Remove(enemy.Id);
    }
    private void Shot(FortressDefenderKind kind,int index,FortressEnemy enemy,float damage) { combatLog.text = $"{kind} hit {FortressRules.EnemyName(enemy.Kind)} for {damage:0} damage."; }
    private void Jump(FortressEnemy enemy) { combatLog.text = "Jumping Goblin vaulted the walls!"; }
    private void Attack(FortressEnemy enemy) { combatLog.text = $"{FortressRules.EnemyName(enemy.Kind)} attacked {(enemy.HasJumped || battle.WallHealth<=0 ? "the fortress" : "the walls")}!"; }
    private void Unbind()
    {
        if (battle == null) return;
        battle.EnemySpawned -= Spawn; battle.EnemyKilled -= Remove;
        battle.DefenderAttacked -= Shot; battle.EnemyAttacked -= Attack; battle.EnemyJumped -= Jump;
    }
    private void OnDestroy() { Unbind(); }
}
