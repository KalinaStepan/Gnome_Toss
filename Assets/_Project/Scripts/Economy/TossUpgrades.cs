public static class TossUpgrades
{
    //NASTAVENÍ
    public const int PowerCost = 20;
    public const int CriticalCost = 30;
    public const float CriticalChance = 0.25f;

    //CENA
    public static int GetPowerCost(int powerLevel)
    {
        long upgrades = System.Math.Max(0L, (long)powerLevel - 1);
        return (int)System.Math.Min(int.MaxValue, PowerCost + upgrades * 10);
    }

    //NÁSOBIČ
    public static double GetMultiplier(int powerLevel)
    {
        long upgrades = System.Math.Max(0L, (long)powerLevel - 1);
        return 1.0 + upgrades * 0.2;
    }

    //NÁKUP NÁSOBIČE
    public static bool TryBuyPower(GameData data)
    {
        int cost = GetPowerCost(data.throwPowerLevel);

        if (data.coins < cost || data.throwPowerLevel == int.MaxValue)
            return false;

        data.coins -= cost;
        data.throwPowerLevel = System.Math.Max(1, data.throwPowerLevel) + 1;
        return true;
    }

    //LUCKY THROW
    public static bool TryBuyCritical(GameData data)
    {
        if (data.luckLevel > 0 || data.coins < CriticalCost)
            return false;

        data.coins -= CriticalCost;
        data.luckLevel = 1;
        return true;
    }

    //ODMĚNA
    public static int GetReward(int baseReward, int powerLevel)
    {
        if (baseReward <= 0)
            return 0;

        long upgrades = System.Math.Max(0L, (long)powerLevel - 1);
        long reward = (long)baseReward * (5 + upgrades) / 5;

        return (int)System.Math.Min(int.MaxValue, reward);
    }
}