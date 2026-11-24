using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class FortressIllustratedView : FortressBattleView
{
    [SerializeField] private RectTransform battlefield;
    [SerializeField] private TMP_Text combatLog;
    [SerializeField] private Sprite goblin, jumpingGoblin, orc, archer, warrior;
    [SerializeField] private AudioSource effects;
    [SerializeField] private AudioClip hitSound, jumpSound;

    private sealed class EnemyView
    {
        public RectTransform root;
        public Image portrait;
        public TMP_Text health;
        public float flashUntil;
        public float jumpUntil;
    }

    private readonly Dictionary<int, EnemyView> enemies = new();
    private readonly List<GameObject> defenders = new();
    private FortressBattle battle;
    private float nextHitSound;

    public override void Bind(FortressBattle model)
    {
        Unbind();
        battle = model;
        Clear();
        battle.EnemySpawned += Spawn;
        battle.EnemyKilled += Remove;
        battle.DefenderAttacked += Shot;
        battle.EnemyJumped += Jump;
        battle.EnemyAttacked += Attack;
        foreach (var enemy in battle.Enemies)
            Spawn(enemy);
    }

    public override void Clear()
    {
        foreach (var view in enemies.Values)
            Destroy(view.root.gameObject);
        enemies.Clear();
        foreach (var defender in defenders)
            Destroy(defender);
        defenders.Clear();

        if (battle == null)
            return;

        var stats = battle.State == FortressBattleState.Ready
            ? GameManager.Instance.GetFortressStats()
            : battle.Stats;
        AddDefenders(archer, "Archer", stats.Archers, .185f);
        AddDefenders(warrior, "Warrior", stats.Warriors, .245f);
        combatLog.text = "Archers fire from range. Warriors hold the line.";
    }

    private void AddDefenders(Sprite sprite, string role, int count, float x)
    {
        for (int index = 0; index < count; index++)
        {
            var image = Portrait(battlefield, role, sprite);
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(x, .15f + index * .09f);
            rect.sizeDelta = new Vector2(54, 62);
            defenders.Add(image.gameObject);
        }
    }

    private static Image Portrait(Transform parent, string name, Sprite sprite)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    private void Spawn(FortressEnemy enemy)
    {
        Sprite sprite = enemy.Kind switch
        {
            FortressEnemyKind.Orc => orc,
            FortressEnemyKind.JumpingGoblin => jumpingGoblin,
            _ => goblin
        };
        string name = FortressRules.EnemyName(enemy.Kind);
        var portrait = Portrait(battlefield, name, sprite);
        var root = portrait.rectTransform;
        root.sizeDelta = enemy.Kind == FortressEnemyKind.Orc ? new Vector2(100, 101) : new Vector2(79, 76);

        var health = new GameObject("Health", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        health.transform.SetParent(root, false);
        health.rectTransform.anchorMin = health.rectTransform.anchorMax = new Vector2(.5f, 0);
        health.rectTransform.sizeDelta = new Vector2(156, 22);
        health.font = combatLog.font;
        health.fontSize = 16;
        health.fontStyle = FontStyles.Bold;
        health.alignment = TextAlignmentOptions.Center;
        health.color = new Color32(255, 232, 178, 255);
        health.raycastTarget = false;

        var view = new EnemyView { root = root, portrait = portrait, health = health };
        enemies.Add(enemy.Id, view);
        Position(enemy, view);
    }

    private void LateUpdate()
    {
        if (battle == null)
            return;
        foreach (var enemy in battle.Enemies)
            if (enemies.TryGetValue(enemy.Id, out var view))
                Position(enemy, view);
    }

    private void Position(FortressEnemy enemy, EnemyView view)
    {
        view.root.anchorMin = view.root.anchorMax =
            new Vector2(.12f + .8f * enemy.Distance / 100f, .22f + (enemy.Id % 4) * .18f);
        float jump = Mathf.Clamp01((view.jumpUntil - Time.time) / .34f);
        view.root.anchoredPosition = new Vector2(0, Mathf.Sin(jump * Mathf.PI) * 45f);
        view.portrait.color = view.flashUntil > Time.time ? new Color32(255, 157, 120, 255) : Color.white;
        view.health.text = $"{FortressRules.EnemyName(enemy.Kind)} · {Mathf.CeilToInt(enemy.Health)} HP";
    }

    private void Remove(FortressEnemy enemy)
    {
        if (enemies.Remove(enemy.Id, out var view))
            Destroy(view.root.gameObject);
    }

    private void Shot(FortressDefenderKind kind, int index, FortressEnemy enemy, float damage)
    {
        if (enemies.TryGetValue(enemy.Id, out var view))
            view.flashUntil = Time.time + .13f;
        PlayHit();
        combatLog.text = $"{kind} hit {FortressRules.EnemyName(enemy.Kind)} for {damage:0} damage.";
    }

    private void Jump(FortressEnemy enemy)
    {
        if (enemies.TryGetValue(enemy.Id, out var view))
            view.jumpUntil = Time.time + .34f;
        effects.PlayOneShot(jumpSound, .32f);
        combatLog.text = "Jumping Goblin vaulted the walls!";
    }

    private void Attack(FortressEnemy enemy)
    {
        PlayHit();
        combatLog.text = $"{FortressRules.EnemyName(enemy.Kind)} attacked {(enemy.HasJumped || battle.WallHealth <= 0 ? "the fortress" : "the walls")}!";
    }

    private void PlayHit()
    {
        if (Time.unscaledTime < nextHitSound)
            return;
        nextHitSound = Time.unscaledTime + .11f;
        effects.PlayOneShot(hitSound, .27f);
    }

    private void Unbind()
    {
        if (battle == null)
            return;
        battle.EnemySpawned -= Spawn;
        battle.EnemyKilled -= Remove;
        battle.DefenderAttacked -= Shot;
        battle.EnemyJumped -= Jump;
        battle.EnemyAttacked -= Attack;
    }

    private void OnDestroy() => Unbind();
}
