[System.Serializable]
public class GameData
{
    //měna
    public int coins = 0;


    //postup
    public int day = 1;


    //vylepšení gnoma
    public int gnomeLevel = 0;
    public int throwPowerLevel = 1;
    public int luckLevel = 0;


    //pevnost
    public int fortressLevel = 1;


    //důl
    public int mineEmployees = 0;


    //save & afk příjem
    public long lastSaveUnix = 0;
}