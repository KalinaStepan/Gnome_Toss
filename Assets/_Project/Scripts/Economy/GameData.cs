[System.Serializable]
public class GameData
{
    //měna
    public int coins = 0;


    //postup
    public int day = 1;
    public string lastScene = "Hub";
    public string hubPanel;
    public int campaignVersion;
    public double campaignElapsed;
    public CampaignState campaignState;
    public int campaignWavesStarted;
    public float fortressHealth = -1;
    public float wallHealth = -1;
    public FortressBattleSnapshot fortressBattle;
    public float treeCooldownRemaining;
    public float treeProgress;


    //vylepšení gnoma
    public int gnomeLevel = 0;
    public int throwPowerLevel = 1;
    public int luckLevel = 0;

    //VÝZVA
    public int perfectHits = 0;
    public bool perfectChallengeCompleted = false;

    //pevnost
    public int fortressTierVersion;
    public int wallsTier = 1;
    public int fortressTier = 1;
    public int trainingGroundsTier = 1;
    public int archerCount = 2;
    // Legacy fields retained only for save migration.
    public int fortressLevel = 1;
    public int fortressDamageLevel = 1;
    public int fortressSpeedLevel = 1;
    public int fortressArmorLevel = 1;
    public int fortressWavesCompleted = 0;


    //důl
    public int mineEmployees = 0;
    public double mineProgressSeconds = 0;
    public long mineLastUpdateUnix = 0;


    //save & afk příjem
    public long lastSaveUnix = 0;
}
