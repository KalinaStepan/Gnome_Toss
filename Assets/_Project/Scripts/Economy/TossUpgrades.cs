public static class TossUpgrades
{
    //CENY A NASTAVENÍ
    public const int PowerCost = 20;
    public const int CriticalCost = 30;
    public const int PowerBonusPerLevel = 2;
    public const float CriticalChance = 0.25f;

    //NÁKUP SÍLY HODU
    public static bool TryBuyPower(GameData data)
    {
        if (data.coins < PowerCost)
        {
            return false;
        }
        data.coins -= PowerCost;
        data.throwPowerLevel++;
        return true;
    }

    //JEDNORÁZOVÉ ODEMČENÍ KRITICKÉHO HODU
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

    //BONUS K ODMĚNĚ
    public static int GetReward(int baseReward, int powerLevel)
    {
        //Minutí nikdy nevydělává mince.
        if (baseReward <= 0)
        {
            return 0;
        }
        int purchasedLevels = System.Math.Max(0, powerLevel - 1);
        return baseReward + purchasedLevels * PowerBonusPerLevel;
    }
}