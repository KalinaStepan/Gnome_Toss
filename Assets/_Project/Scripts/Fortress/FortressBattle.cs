using System;
using System.Collections.Generic;

public enum FortressUpgrade { Walls, Fortress, TrainingGrounds }
public enum FortressBattleState { Ready, Fighting, Victory, Defeat }
public enum FortressEnemyKind { Goblin, JumpingGoblin, Orc }
public enum FortressDefenderKind { Archer, Warrior }

[Serializable]
public struct FortressStats
{
    public float Health, WallHealth, Damage, WarriorDamage, ShotInterval, WarriorInterval, Armor;
    public int Archers, Warriors;
}

public static class FortressRules
{
    public const int MaxLevel = 3;
    public const int MaxWave = 25;
    public const float WallDistance = 20;
    public const float CoreDistance = 5;
    public static int Capacity(int tier) => 4 + (tier - 1) * 2;
    public static FortressStats Stats(int walls, int fortress, int training, int archers)
    {
        int capacity = Capacity(training);
        archers = Math.Max(0, Math.Min(capacity, archers));
        return new FortressStats {
            Health = 140 + (fortress - 1) * 50, WallHealth = walls == 1 ? 140 : walls == 2 ? 260 : 420,
            Armor = (walls - 1) * 2, Damage = 4 + (fortress - 1) * 2,
            WarriorDamage = fortress == 1 ? 9 : fortress == 2 ? 14 : 20,
            ShotInterval = 1.2f, WarriorInterval = 1.1f, Archers = archers, Warriors = capacity - archers
        };
    }
    public static int UpgradeCost(FortressUpgrade upgrade, int tier)
    {
        if (tier >= MaxLevel) return 0;
        int first = upgrade == FortressUpgrade.Walls ? 220 : upgrade == FortressUpgrade.Fortress ? 350 : 300;
        return tier == 1 ? first : first * 3;
    }
    public static int WaveReward(int wave) => 10 + ((wave - 1) / 5 + 1) * 5;
    public static string UpgradeName(FortressUpgrade upgrade) => upgrade == FortressUpgrade.TrainingGrounds ? "Training Grounds" : upgrade.ToString();
    public static string EnemyName(FortressEnemyKind kind) => kind == FortressEnemyKind.JumpingGoblin ? "Jumping Goblin" : kind.ToString();
    public static string UpgradeEffect(FortressUpgrade upgrade, int tier)
    {
        var stats = Stats(tier,tier,tier,2);
        switch (upgrade)
        {
            case FortressUpgrade.Walls: return $"{stats.WallHealth:0} wall HP, {stats.Armor:0} armor";
            case FortressUpgrade.Fortress: return $"{stats.Health:0} core HP, {stats.Damage:0}/{stats.WarriorDamage:0} archer/warrior damage";
            default: return $"{Capacity(tier)} defenders";
        }
    }
    // Translate the previous four upgrade tracks once; preserve campaign time and saved combat.
    public static void Migrate(GameData data)
    {
        if (data.fortressTierVersion < 2)
        {
            int LegacyTier(int level) => Math.Max(1, Math.Min(3, 1 + (level - 1) / 2));
            data.wallsTier = LegacyTier(Math.Max(data.fortressLevel,data.fortressArmorLevel));
            data.fortressTier = LegacyTier(data.fortressDamageLevel);
            data.trainingGroundsTier = LegacyTier(data.fortressSpeedLevel);
            data.archerCount = Capacity(data.trainingGroundsTier) / 2;
            int oldSpent = 0;
            int[] levels = { data.fortressLevel,data.fortressDamageLevel,data.fortressSpeedLevel,data.fortressArmorLevel };
            for (int i=0;i<4;i++) for(int level=1;level<Math.Min(6,levels[i]);level++) oldSpent += (i==1 || i==2 ? 100 : 60)*level;
            int newSpent = 0;
            int[] tiers = { data.wallsTier,data.fortressTier,data.trainingGroundsTier };
            for(int i=0;i<3;i++) for(int tier=1;tier<tiers[i];tier++) newSpent += UpgradeCost((FortressUpgrade)i,tier);
            data.coins = (int)Math.Min(int.MaxValue,(long)data.coins + Math.Max(0,oldSpent-newSpent));
            data.fortressTierVersion = 2;
        }
        data.wallsTier = Math.Max(1,Math.Min(MaxLevel,data.wallsTier));
        data.fortressTier = Math.Max(1,Math.Min(MaxLevel,data.fortressTier));
        data.trainingGroundsTier = Math.Max(1,Math.Min(MaxLevel,data.trainingGroundsTier));
        data.archerCount = Math.Max(0,Math.Min(Capacity(data.trainingGroundsTier),data.archerCount));
        var stats = Stats(data.wallsTier,data.fortressTier,data.trainingGroundsTier,data.archerCount);
        if(data.wallHealth < 0) data.wallHealth = stats.WallHealth;
        if(data.fortressBattle != null && data.fortressBattle.combatVersion < 2)
        {
            var snapshot = data.fortressBattle;
            snapshot.health = snapshot.stats.Health > 0 ? stats.Health * Math.Min(1,snapshot.health/snapshot.stats.Health) : stats.Health;
            snapshot.stats = stats; snapshot.wallHealth = stats.WallHealth;
            snapshot.defenderTimers = new float[stats.Archers+stats.Warriors];
            snapshot.combatVersion = 2;
            foreach(var enemy in snapshot.enemies) { enemy.Distance = Math.Max(WallDistance,enemy.Distance); enemy.HasJumped = false; }
            data.fortressHealth = snapshot.health;
        }
    }
}

[Serializable]
public sealed class FortressEnemy
{
    public int Id;
    public FortressEnemyKind Kind;
    public float Health, MaxHealth, Distance, Speed, Damage, Range, AttackInterval, AttackTimer;
    public bool HasJumped;
    public FortressEnemy Copy() => (FortressEnemy)MemberwiseClone();
}

[Serializable]
public sealed class FortressBattleSnapshot
{
    public int combatVersion;
    public FortressBattleState state;
    public FortressStats stats;
    public float health, wallHealth, spawnTimer, shotTimer, accumulator;
    public float[] defenderTimers;
    public int wave, spawned, killed;
    public List<FortressEnemy> enemies = new List<FortressEnemy>();
}

public sealed class FortressBattle
{
    private readonly List<FortressEnemy> enemies = new List<FortressEnemy>();
    public IReadOnlyList<FortressEnemy> Enemies => enemies;
    public FortressBattleState State { get; private set; } = FortressBattleState.Ready;
    public FortressStats Stats { get; private set; }
    public float Health { get; private set; }
    public float WallHealth { get; private set; }
    public int Wave { get; private set; }
    public int Spawned { get; private set; }
    public int Killed { get; private set; }
    public int EnemyCount => 5 + ((Wave - 1) / 5) * 2 + (Wave - 1) % 5;
    public event Action<FortressEnemy> EnemySpawned, EnemyAttacked, EnemyKilled, EnemyJumped;
    public event Action<FortressDefenderKind,int,FortressEnemy,float> DefenderAttacked;
    private float spawnTimer, accumulator;
    private float[] defenderTimers = Array.Empty<float>();

    public bool Start(int wave, FortressStats stats, float health = -1, float wallHealth = -1)
    {
        if (State == FortressBattleState.Fighting || wave < 1 || wave > FortressRules.MaxWave) return false;
        Wave = wave; Stats = stats;
        Health = health < 0 ? stats.Health : Math.Min(stats.Health, health);
        WallHealth = wallHealth < 0 ? stats.WallHealth : Math.Min(stats.WallHealth, wallHealth);
        enemies.Clear(); Spawned = Killed = 0; spawnTimer = accumulator = 0;
        defenderTimers = new float[stats.Archers + stats.Warriors];
        State = FortressBattleState.Fighting;
        return true;
    }
    public FortressBattleSnapshot Capture()
    {
        var snapshot = new FortressBattleSnapshot { combatVersion=2,state=State,stats=Stats,health=Health,wallHealth=WallHealth,
            wave=Wave,spawned=Spawned,killed=Killed,spawnTimer=spawnTimer,accumulator=accumulator,defenderTimers=(float[])defenderTimers.Clone() };
        foreach(var enemy in enemies) snapshot.enemies.Add(enemy.Copy());
        return snapshot;
    }
    public void Restore(FortressBattleSnapshot snapshot)
    {
        State=snapshot.state;Stats=snapshot.stats;Health=snapshot.health;WallHealth=snapshot.wallHealth;Wave=snapshot.wave;
        Spawned=snapshot.spawned;Killed=snapshot.killed;spawnTimer=snapshot.spawnTimer;accumulator=snapshot.accumulator;
        defenderTimers=snapshot.defenderTimers == null ? new float[Stats.Archers+Stats.Warriors] : (float[])snapshot.defenderTimers.Clone();
        enemies.Clear();foreach(var enemy in snapshot.enemies) enemies.Add(enemy.Copy());
    }
    public void Tick(float deltaTime)
    {
        if(State!=FortressBattleState.Fighting || deltaTime<=0 || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
        accumulator+=Math.Min(deltaTime,.5f);
        while(accumulator>=.02f && State==FortressBattleState.Fighting) { accumulator-=.02f;Step(.02f); }
    }
    private void Step(float dt)
    {
        spawnTimer-=dt;
        if(Spawned<EnemyCount && spawnTimer<=0)
        {
            int day=(Wave-1)/5+1;
            var kind=day>=2 && Spawned%4==3 ? FortressEnemyKind.Orc : Wave>=3 && Spawned%3==1 ? FortressEnemyKind.JumpingGoblin : FortressEnemyKind.Goblin;
            float scale=1+(day-1)*.30f+((Wave-1)%5)*.025f;
            var enemy=new FortressEnemy {
                Id=++Spawned,Kind=kind,Distance=100,
                MaxHealth=(kind==FortressEnemyKind.Orc?85:kind==FortressEnemyKind.JumpingGoblin?22:35)*scale,
                Speed=kind==FortressEnemyKind.JumpingGoblin?15:kind==FortressEnemyKind.Orc?5:8,
                Damage=(kind==FortressEnemyKind.Orc?16:kind==FortressEnemyKind.JumpingGoblin?5:8)*scale,
                Range=FortressRules.CoreDistance,AttackInterval=kind==FortressEnemyKind.Orc?2:1.3f
            };
            enemy.Health=enemy.MaxHealth;enemies.Add(enemy);
            spawnTimer=Math.Max(1.65f,2.8f-(day-1)*.25f);EnemySpawned?.Invoke(enemy);
        }
        foreach(var enemy in enemies)
        {
            float stop=WallHealth>0 && !enemy.HasJumped ? FortressRules.WallDistance : FortressRules.CoreDistance;
            enemy.Distance=Math.Max(stop,enemy.Distance-enemy.Speed*dt);
            if(enemy.Kind==FortressEnemyKind.JumpingGoblin && !enemy.HasJumped && enemy.Distance<=FortressRules.WallDistance)
            {
                enemy.HasJumped=true;enemy.Distance=10;EnemyJumped?.Invoke(enemy);
            }
        }
        for(int i=0;i<defenderTimers.Length;i++)
        {
            defenderTimers[i]-=dt;
            if(defenderTimers[i]>0) continue;
            bool archer=i<Stats.Archers;
            FortressEnemy target=null;
            foreach(var enemy in enemies)
                if(enemy.Distance<=(archer?85:25) && (target==null || enemy.Distance<target.Distance)) target=enemy;
            if(target==null) continue;
            defenderTimers[i]=archer?Stats.ShotInterval:Stats.WarriorInterval;
            float damage=archer?Stats.Damage:Stats.WarriorDamage;
            // Orc armor resists arrows; warriors bypass it in close combat.
            if(archer && target.Kind==FortressEnemyKind.Orc) damage=Math.Max(1,damage-2);
            target.Health=Math.Max(0,target.Health-damage);
            DefenderAttacked?.Invoke(archer?FortressDefenderKind.Archer:FortressDefenderKind.Warrior,i,target,damage);
            if(target.Health<=0) { enemies.Remove(target);Killed++;EnemyKilled?.Invoke(target); }
        }
        foreach(var enemy in enemies)
        {
            bool wallTarget=WallHealth>0 && !enemy.HasJumped;
            if(enemy.Distance>(wallTarget?FortressRules.WallDistance:FortressRules.CoreDistance)) continue;
            enemy.AttackTimer-=dt;
            if(enemy.AttackTimer>0) continue;
            enemy.AttackTimer=enemy.AttackInterval;
            if(wallTarget) WallHealth=Math.Max(0,WallHealth-Math.Max(1,enemy.Damage-Stats.Armor));
            else Health=Math.Max(0,Health-enemy.Damage);
            EnemyAttacked?.Invoke(enemy);
            if(Health<=0) { State=FortressBattleState.Defeat;return; }
        }
        if(Spawned==EnemyCount && enemies.Count==0) State=FortressBattleState.Victory;
    }
}
