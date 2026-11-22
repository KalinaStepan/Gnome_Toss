public static class MineRules
{
    //NASTAVENÍ
    public const int MaxEmployees = 10;
    public const double IncomeInterval = 5;
    public const int CoinsPerEmployee = 1;
    public const int OfflineCapHours = 8;

    //CENA ZAMĚSTNANCE
    public static int GetHireCost(int employees)
    {
        return 50 + employees * 25;
    }
}