using System;

public enum CampaignState { Active, Defeat, Victory }

public static class CampaignRules
{
    public const int Days = 5;
    public const int DaySeconds = 600;
    public const int WavesPerDay = 5;
    public const int Duration = Days * DaySeconds;
    public const float ThrowCooldown = 2f;
    public static double WaveTime(int zeroBasedWave) =>
        (zeroBasedWave / WavesPerDay) * DaySeconds + 90 + (zeroBasedWave % WavesPerDay) * 105;
    public static int ThrowReward(float timing) => Math.Abs(timing - .5f) <= .05f ? 10 : Math.Abs(timing - .5f) <= .2f ? 5 : 0;
}

// The same campaign runs regardless of which gameplay scene is visible.
public sealed class Campaign
{
    private readonly GameData data;
    public FortressBattle Battle { get; } = new FortressBattle();
    public event Action Changed;
    public event Action WaveStarted;
    public CampaignState State => data.campaignState;
    public int Day => data.day;
    public double Elapsed => data.campaignElapsed;
    public double DayRemaining => State == CampaignState.Victory ? 0 : Math.Max(0, Day * 600 - Elapsed);
    public double NextWaveIn => data.campaignWavesStarted >= FortressRules.MaxWave ? -1 : Math.Max(0, CampaignRules.WaveTime(data.campaignWavesStarted) - Elapsed);
    public float Health => Battle.State == FortressBattleState.Fighting ? Battle.Health : data.fortressHealth;
    public float WallHealth => Battle.State == FortressBattleState.Fighting ? Battle.WallHealth : data.wallHealth;
    public FortressStats Stats => FortressRules.Stats(data.wallsTier, data.fortressTier, data.trainingGroundsTier, data.archerCount);

    public Campaign(GameData gameData)
    {
        data = gameData;
        FortressRules.Migrate(data);
        if (data.campaignVersion == 0)
        {
            // Keep previously earned coins and upgrades; the new five-day schedule starts at day 1.
            data.campaignVersion = 1; data.day = 1; data.campaignElapsed = 0;
            data.campaignState = CampaignState.Active; data.campaignWavesStarted = 0;
            data.fortressWavesCompleted = 0; data.fortressBattle = null; data.fortressHealth = Stats.Health;
            data.wallHealth = Stats.WallHealth;
        }
        if (data.fortressHealth < 0) data.fortressHealth = Stats.Health;
        if (data.fortressBattle != null) Battle.Restore(data.fortressBattle);
    }

    public void Advance(double seconds)
    {
        if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds <= 0) return;
        while (seconds > .0000001 && State == CampaignState.Active)
        {
            double step = Math.Min(.02, seconds);
            seconds -= step;
            data.campaignElapsed = Math.Min(CampaignRules.Duration, data.campaignElapsed + step);
            int day = Math.Min(CampaignRules.Days, (int)((data.campaignElapsed + .0000001) / CampaignRules.DaySeconds) + 1);
            if (day != data.day)
            {
                data.day = day;
                data.fortressHealth = Stats.Health;
                data.wallHealth = Stats.WallHealth;
                Changed?.Invoke();
            }
            if (Battle.State != FortressBattleState.Fighting && data.campaignWavesStarted < FortressRules.MaxWave &&
                data.campaignElapsed + .0000001 >= CampaignRules.WaveTime(data.campaignWavesStarted))
            {
                Battle.Start(++data.campaignWavesStarted, Stats, Math.Min(Stats.Health, data.fortressHealth), Math.Min(Stats.WallHealth, data.wallHealth));
                WaveStarted?.Invoke(); Changed?.Invoke();
            }
            if (Battle.State == FortressBattleState.Fighting)
            {
                Battle.Tick((float)step);
                data.fortressHealth = Battle.Health;
                data.wallHealth = Battle.WallHealth;
                if (Battle.State == FortressBattleState.Defeat)
                {
                    data.campaignState = CampaignState.Defeat;
                    Changed?.Invoke();
                }
                else if (Battle.State == FortressBattleState.Victory)
                {
                    data.fortressWavesCompleted++;
                    data.coins = (int)Math.Min(int.MaxValue, (long)data.coins + FortressRules.WaveReward(Battle.Wave));
                    data.fortressHealth = Math.Min(Stats.Health, data.fortressHealth + Stats.Health * .25f);
                    data.wallHealth = Math.Min(Stats.WallHealth, data.wallHealth + Stats.WallHealth * .25f);
                    Changed?.Invoke();
                }
            }
            if (data.campaignElapsed >= CampaignRules.Duration - .0000001 && State == CampaignState.Active)
            {
                data.campaignElapsed = CampaignRules.Duration;
                data.campaignState = data.fortressWavesCompleted == FortressRules.MaxWave ? CampaignState.Victory : CampaignState.Defeat;
                Changed?.Invoke();
            }
        }
    }
    public void Capture() { data.fortressBattle = Battle.Capture(); }
}
