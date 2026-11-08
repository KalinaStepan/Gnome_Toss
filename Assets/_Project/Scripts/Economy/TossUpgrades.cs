public static class TossUpgrades
{
    // upgrade na sílu hodu
    public const int ThrowPowerCost = 20;
    public static bool TryBuyThrowPower(GameData data)
    {
        if (data.coins < ThrowPowerCost)
        {
            return false;
        }
        data.coins -= ThrowPowerCost;
        data.throwPowerLevel++;
        return true;
    }

    // odměna za hod
    public static int GetThrowReward(int baseReward, int powerLevel)
    {
        if (baseReward <= 0)
        {
            return 0;
        }
        return baseReward + 2 * System.Math.Max(0, powerLevel - 1);
    }

    // kritický hod
    public const int CriticalCost = 30;
    public const float CriticalChance = 0.25f;
    public static bool TryBuyCritical(GameData data)
    {
        if (data.luckLevel > 0 || data.coins < CriticalCost)
        {
            return false;
        }
        data.coins -= CriticalCost;
        data.luckLevel = 1;
        return true;
    }
}