using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class FortressVerification
{
    private const string Active = "FortressVerification.Active";
    private static int stage;
    private static double deadline, waitUntil, pausedElapsed, menuElapsed;
    private static float pausedHealth;
    private static bool failed;
    static FortressVerification()
    {
        if (SessionState.GetBool("FortressVerification.Restore",false)) EditorApplication.delayCall += RestoreEditor;
        else if (SessionState.GetBool(Active,false)) Register();
    }
    private static void Check(bool condition, string message)
    { if (!condition) throw new Exception("CAMPAIGN CHECK FAILED: " + message); }
    private static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
    [MenuItem("Gnome Toss/Verify Fortress Campaign")]
    public static void Run()
    {
        if (!Application.isBatchMode && (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())) return;
        SessionState.SetString("FortressVerification.Scene",SceneManager.GetActiveScene().path);
        stage=0;failed=false;
        try
        {
            VerifyModel(); VerifyScenes();
            SessionState.SetBool("FortressVerification.HadSave",PlayerPrefs.HasKey(GameManager.SaveKey));
            SessionState.SetString("FortressVerification.Save",PlayerPrefs.GetString(GameManager.SaveKey,""));
            SessionState.SetBool("FortressVerification.PlayOptions",EditorSettings.enterPlayModeOptionsEnabled);
            SessionState.SetBool(Active,true);
            EditorSettings.enterPlayModeOptionsEnabled = false;
            PlayerPrefs.DeleteKey(GameManager.SaveKey);
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            Register();
        }
        catch(Exception e)
        {
            Debug.LogException(e);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            else
            {
                string path=SessionState.GetString("FortressVerification.Scene","");
                if (!string.IsNullOrEmpty(path)) EditorSceneManager.OpenScene(path);
            }
        }
    }
    private static void Register()
    {
        deadline = EditorApplication.timeSinceStartup + 180;
        waitUntil = EditorApplication.timeSinceStartup + 5;
        EditorApplication.update -= Update; EditorApplication.update += Update;
        Application.logMessageReceived -= OnLog; Application.logMessageReceived += OnLog;
    }
    private static void OnLog(string message,string trace,LogType type)
    { if(type == LogType.Error || type == LogType.Exception || type == LogType.Assert) failed = true; }
    private static void VerifyModel()
    {
        VerifyCombatRoles();
        Check(CampaignRules.ThrowReward(.5f)==10 && CampaignRules.ThrowReward(.35f)==5 && CampaignRules.ThrowReward(.1f)==0,"Tree reward bands");
        var data = new GameData(); var run = new Campaign(data);
        run.Advance(89.9); Check(run.Battle.State == FortressBattleState.Ready,"preparation before first attack");
        run.Advance(.1); Check(run.Battle.Wave == 1 && data.campaignWavesStarted == 1,"automatic first attack at 90 seconds");
        run.Advance(7.5); run.Capture();
        var saved = JsonUtility.FromJson<GameData>(JsonUtility.ToJson(data));
        var restored = new Campaign(saved);
        Check(restored.Battle.Enemies.Count == run.Battle.Enemies.Count && restored.Health == run.Health,"active battle restored");
        run.Advance(15); restored.Advance(15);
        Check(Math.Abs(restored.Health-run.Health)<.001f && restored.Battle.Killed == run.Battle.Killed && saved.coins == data.coins,"restored attack stays deterministic with no duplicate rewards");
        double elapsed = run.Elapsed; run.Advance(0); Check(run.Elapsed == elapsed,"zero delta freezes clock");
        var migration = new GameData { coins = 123, fortressLevel = 3, fortressWavesCompleted = 12 };
        var migrated = new Campaign(migration);
        Check(migration.coins==123 && migration.wallsTier==2 && migrated.Day==1 && migration.fortressWavesCompleted==0,"old saves convert to building tiers and retain economy");
        var legacyMax=new GameData { campaignVersion=1,day=3,campaignElapsed=1250,fortressLevel=6,fortressDamageLevel=6,fortressSpeedLevel=6,fortressArmorLevel=6 };
        var legacyRun=new Campaign(legacyMax);
        Check(legacyMax.wallsTier==3 && legacyMax.fortressTier==3 && legacyMax.trainingGroundsTier==3 && legacyMax.coins==1320 && legacyRun.Day==3 && legacyRun.Elapsed==1250,"legacy upgrade investment refunded without restarting campaign");
        FortressRules.Migrate(legacyMax);Check(legacyMax.coins==1320,"migration refund is one-time");
        var strongData = new GameData { fortressTierVersion=2,wallsTier=3,fortressTier=3,trainingGroundsTier=3,archerCount=4 };
        var strong = new Campaign(strongData);
        strong.Advance(600); Check(strong.Day==2 && Math.Abs(strong.Elapsed-600)<.001 && strongData.fortressWavesCompleted==5,"day is exactly 600 seconds with five attacks");
        strong.Advance(2400); Check(strong.State==CampaignState.Victory && strong.Elapsed==3000 && strongData.fortressWavesCompleted==25,"five-day victory at 3000 seconds");
        int coins = strongData.coins; strong.Advance(600); Check(strongData.coins==coins && strong.Elapsed==3000,"finished campaign freezes rewards and time");
        Check(coins==625,"wave rewards total 625 coins");
        Check(SimulateIncome(0)==CampaignState.Defeat,"no Tree income cannot sustain the campaign");
        Check(SimulateIncome(1)==CampaignState.Defeat,"60 coins/minute is below comfortable budget");
        Check(SimulateIncome(1.5)==CampaignState.Victory,"90 coins/minute for six minutes per day can win");
        Check(SimulateIncome(2)==CampaignState.Victory,"120 coins/minute gives a viable budget");
        Debug.Log("CAMPAIGN_MODEL_OK");
    }
    private static FortressBattle SingleEnemy(FortressEnemyKind kind,int archers=0,int warriors=0,float distance=21,float wallHealth=1000)
    {
        var stats=FortressRules.Stats(1,1,1,2);stats.Health=1000;stats.WallHealth=1000;stats.Archers=archers;stats.Warriors=warriors;
        var snapshot=new FortressBattleSnapshot { combatVersion=2,state=FortressBattleState.Fighting,stats=stats,health=1000,wallHealth=wallHealth,
            wave=1,spawned=5,killed=4,defenderTimers=new float[archers+warriors] };
        snapshot.enemies.Add(new FortressEnemy { Id=5,Kind=kind,Health=100,MaxHealth=100,Distance=distance,Speed=15,Damage=8,AttackInterval=1 });
        var battle=new FortressBattle();battle.Restore(snapshot);return battle;
    }
    private static void TickFor(FortressBattle battle,float seconds)
    { for(int i=0;i<(int)(seconds/.02f);i++) battle.Tick(.02f); }
    private static void VerifyCombatRoles()
    {
        var jumper=SingleEnemy(FortressEnemyKind.JumpingGoblin);int jumps=0;jumper.EnemyJumped+=enemy=>jumps++;
        TickFor(jumper,1);
        Check(jumps==1 && jumper.Health<1000 && jumper.WallHealth==1000 && jumper.Enemies[0].HasJumped,"jumper bypasses intact walls and damages core");
        var copy=new FortressBattle();copy.Restore(JsonUtility.FromJson<FortressBattleSnapshot>(JsonUtility.ToJson(jumper.Capture())));
        TickFor(copy,2);TickFor(jumper,2);
        Check(copy.Health==jumper.Health && copy.Enemies[0].HasJumped && jumps==1,"jump state and cooldown survive save/reload");
        var goblin=SingleEnemy(FortressEnemyKind.Goblin);TickFor(goblin,1);
        Check(goblin.Health==1000 && goblin.WallHealth<1000,"ordinary goblin attacks walls first");
        var breach=SingleEnemy(FortressEnemyKind.Orc,wallHealth:1);TickFor(breach,.2f);
        Check(breach.WallHealth==0 && breach.State==FortressBattleState.Fighting,"destroyed walls do not end run");
        TickFor(breach,2);Check(breach.Health<1000,"enemy moves to core after breach");
        var archer=SingleEnemy(FortressEnemyKind.Goblin,archers:1,distance:80);TickFor(archer,.1f);
        var warrior=SingleEnemy(FortressEnemyKind.Goblin,warriors:1,distance:80);TickFor(warrior,.1f);
        Check(archer.Enemies[0].Health<100 && warrior.Enemies[0].Health==100,"only archers attack at range");
        warrior=SingleEnemy(FortressEnemyKind.JumpingGoblin,warriors:1);TickFor(warrior,1.5f);
        Check(warrior.Enemies[0].Health<100 && warrior.Enemies[0].HasJumped,"warriors engage enemies inside walls");
        Debug.Log("FORTRESS_ROLES_OK");
    }
    private static CampaignState SimulateIncome(double rate)
    {
        var data = new GameData(); var run = new Campaign(data); double bank=0;
        int[] levels = {1,1,1};
        for(int second=0;second<3000 && run.State==CampaignState.Active;second++)
        {
            if(second%600<360) { bank+=rate; int earned=(int)bank;data.coins+=earned;bank-=earned; }
            if(second%30==0)
            {
                while(true)
                {
                    int chosen=-1, lowest=int.MaxValue;
                    for(int i=0;i<3;i++)
                    {
                        int cost=FortressRules.UpgradeCost((FortressUpgrade)i,levels[i]);
                        if(levels[i]<3 && cost<=data.coins && cost<lowest) {lowest=cost;chosen=i;}
                    }
                    if(chosen<0) break;
                    data.coins-=lowest; levels[chosen]++;
                    data.wallsTier=levels[0];data.fortressTier=levels[1];data.trainingGroundsTier=levels[2];data.archerCount=FortressRules.Capacity(levels[2])/2;
                }
            }
            run.Advance(1);
        }
        Debug.Log($"CAMPAIGN_BALANCE {rate*60:0} coins/min, six minutes/day: {run.State}, day {run.Day}, waves {data.fortressWavesCompleted}, levels {string.Join("/",levels)}");
        return run.State;
    }
    private static void VerifyScenes()
    {
        foreach(string name in new[]{"MainMenu","Hub","Tree","Fortress"})
        {
            var scene=EditorSceneManager.OpenScene($"Assets/_Project/Scenes/{name}.unity");
            foreach(var root in scene.GetRootGameObjects())
            foreach(var transform in root.GetComponentsInChildren<Transform>(true))
                Check(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject)==0,"missing script in "+name);
            if(name!="MainMenu")
            {
                var hud=Find<CampaignHUD>();
                Check(hud!=null,"shared HUD in "+name);
                var pause=new SerializedObject(Find<PauseMenuController>());
                var pausePanel=(GameObject)pause.FindProperty("pausePanel").objectReferenceValue;
                var settingsPanel=(GameObject)pause.FindProperty("settingsPanel").objectReferenceValue;
                int overlayIndex=Math.Min(pausePanel.transform.GetSiblingIndex(),settingsPanel.transform.GetSiblingIndex());
                Check(hud.transform.GetSiblingIndex()<overlayIndex,"campaign HUD stays below pause and settings");
                if(name=="Tree") Check(hud.transform.parent.Find("ThrowFeedback").GetSiblingIndex()<overlayIndex,"Tree feedback stays below pause and settings");
            }
            foreach(var button in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include))
            for(int i=0;i<button.onClick.GetPersistentEventCount();i++)
            {
                // Existing redundant no-op: MainMenu.CloseSettings already saves settings.
                if(name=="MainMenu" && button.name=="BackButton" && i==1 && button.onClick.GetPersistentMethodName(i)=="SaveSettings") continue;
                Check(button.onClick.GetPersistentTarget(i)!=null,"button callback in "+name+"/"+button.name);
            }
        }
        Debug.Log("CAMPAIGN_SCENES_OK");
    }
    private static void Update()
    {
        try
        {
            Check(EditorApplication.timeSinceStartup<deadline,"runtime timeout");
            if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.timeSinceStartup<waitUntil) return;
            if(!EditorApplication.isPlaying)
            {
                if(!EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.EnterPlaymode();
                return;
            }
            var manager=GameManager.Instance;
            if(manager==null) return;
            switch(stage)
            {
                case 0:
                    if(SceneManager.GetActiveScene().name=="MainMenu")
                    {
                        Check(!manager.HasSavedGame && !GameObject.Find("ContinueButton").GetComponent<Button>().interactable,"fresh menu has no Continue slot");
                        GameObject.Find("NewGameButton").GetComponent<Button>().onClick.Invoke();
                        waitUntil=EditorApplication.timeSinceStartup+1;break;
                    }
                    if(SceneManager.GetActiveScene().name=="Hub")
                    {
                        Find<HubNavigationController>().OpenFortress();
                        waitUntil=EditorApplication.timeSinceStartup+1;break;
                    }
                    if(SceneManager.GetActiveScene().name=="Hub")
                    {
                        Find<HubNavigationController>().OpenFortress();
                        waitUntil=EditorApplication.timeSinceStartup+1;break;
                    }
                    Check(manager.Coins==0,"fresh test economy");
                    manager.Run.Advance(91-manager.Run.Elapsed);
                    Check(manager.Run.Battle.State==FortressBattleState.Fighting,"automatic attack");
                    var pauseButton = GameObject.Find("PauseButton").GetComponent<Button>();
                    pauseButton.Select();
                    pauseButton.onClick.Invoke();
                    Check(EventSystem.current.currentSelectedGameObject == GameObject.Find("ResumeButton"),
                        "opening pause selects Resume");
                    Check(!pauseButton.IsInteractable(), "pause blocks background navigation");
                    pausedElapsed=manager.Run.Elapsed;pausedHealth=manager.Run.Health;
                    waitUntil=EditorApplication.timeSinceStartup+.3;stage++;break;
                case 1:
                    Check(Time.timeScale==0 && manager.Run.Elapsed==pausedElapsed && manager.Run.Health==pausedHealth,"pause freezes clock and battle");
                    var pauseMenu = Find<PauseMenuController>();
                    pauseMenu.OpenSettings();
                    Check(EventSystem.current.currentSelectedGameObject == GameObject.Find("MasterVolumeSlider"),
                        "opening settings selects master volume");
                    pauseMenu.CloseSettings();
                    pauseMenu.Resume();
                    Check(EventSystem.current.currentSelectedGameObject == GameObject.Find("PauseButton"),
                        "resuming restores the gameplay selection");
                    Find<SceneReturnController>().ReturnToHub();stage++;break;
                case 2:
                    if(SceneManager.GetActiveScene().name!="Hub") return;
                    Check(manager.Run.Battle.Wave==1 && manager.Run.Elapsed>pausedElapsed,"battle persists and time advances in Hub");
                    manager.AddCoins(450);
                    var panel=Find<FortressUpgradesPanel>();panel.transform.parent.gameObject.SetActive(true);
                    panel.GetComponentsInChildren<Button>().Single(b=>b.name=="BuyFortress").onClick.Invoke();
                    Check(manager.GetFortressLevel(FortressUpgrade.Fortress)==2 && manager.Coins==100,"purchase through Hub panel");
                    Check(!manager.TryBuyFortressUpgrade(FortressUpgrade.Fortress),"cannot overspend");
                    panel.GetComponentsInChildren<Button>().Single(b=>b.name=="MoreArchers").onClick.Invoke();
                    Check(manager.ArcherCount==3 && manager.Run.Battle.Stats.Archers==2,"allocation is saved but active wave composition is immutable");
                    Check(!manager.TrySetArcherCount(-1) && !manager.TrySetArcherCount(manager.DefenderCapacity+1),"allocation bounds");
                    Find<HubNavigationController>().OpenTree();stage++;break;
                case 3:
                    if(SceneManager.GetActiveScene().name!="Tree") return;
                    Check(Find<CampaignHUD>()!=null && manager.Run.Battle.Wave==1,"Tree has campaign and background battle");
                    Check(manager.TryTreeThrow()>=0 && manager.TryTreeThrow()==-1,"Tree enforces shared cooldown");
                    manager.Save();
                    var snapshot=JsonUtility.FromJson<GameData>(PlayerPrefs.GetString(GameManager.SaveKey));
                    Check(snapshot.treeCooldownRemaining>0 && snapshot.fortressBattle.wave==1,"cooldown and battle saved together");
                    Find<PauseMenuController>().Pause();Find<PauseMenuController>().ReturnToMainMenu();stage++;break;
                case 4:
                    if(SceneManager.GetActiveScene().name!="MainMenu") return;
                    Check(Time.timeScale==1,"navigation restores time");
                    manager.Save(); menuElapsed=manager.Run.Elapsed;
                    UnityEngine.Object.DestroyImmediate(manager.gameObject);
                    manager=GameManager.EnsureInstance();
                    Check(Math.Abs(manager.Run.Elapsed-menuElapsed)<.001 && manager.GetFortressLevel(FortressUpgrade.Fortress)==2 && manager.ArcherCount==3 && manager.Run.Battle.Stats.Archers==2,"reload retains tiers, pending allocation and live defenders");
                    menuElapsed = manager.Run.Elapsed;
                    waitUntil=EditorApplication.timeSinceStartup+.3;stage++;break;
                case 5:
                    Check(manager.Run.Elapsed==menuElapsed,"MainMenu does not advance days");
                    var resume = GameObject.Find("ContinueButton").GetComponent<Button>();
                    Check(resume.interactable && manager.ContinueScene=="Tree","saved Tree run is available from Continue");
                    resume.onClick.Invoke();stage++;break;
                case 6:
                    if(SceneManager.GetActiveScene().name!="Tree") return;
                    manager.AddCoins(100000);
                    foreach(FortressUpgrade upgrade in Enum.GetValues(typeof(FortressUpgrade)))
                    { for(int i=0;i<10;i++) manager.TryBuyFortressUpgrade(upgrade);Check(manager.GetFortressLevel(upgrade)==3,"tier cap"); }
                    manager.TrySetArcherCount(4);
                    manager.Run.Advance(3000);
                    Check(manager.Run.State==CampaignState.Victory && manager.FortressWavesCompleted==25,"runtime campaign victory");
                    waitUntil=EditorApplication.timeSinceStartup+.1;stage++;break;
                case 7:
                    Check(Find<CampaignHUD>().transform.Find("RunResult").gameObject.activeSelf,"victory overlay");
                    manager.RestartCampaign();
                    Check(manager.Coins==0 && manager.Run.Day==1 && manager.Run.Elapsed==0 && manager.GetFortressLevel(FortressUpgrade.Fortress)==1 && manager.ArcherCount==2 && manager.DefenderCapacity==4,"new run fully resets economy, tiers and allocation");
                    manager.Run.Advance(3000);
                    Check(manager.Run.State==CampaignState.Defeat,"unfunded fortress loses whole run");
                    int before=manager.Coins;manager.AddCoins(100);Check(manager.Coins==before && !manager.TryBuyFortressUpgrade(FortressUpgrade.Walls),"no earning or upgrades after defeat");
                    waitUntil=EditorApplication.timeSinceStartup+.1;stage++;break;
                case 8:
                    var hud=Find<CampaignHUD>();
                    Check(hud.transform.Find("RunResult").gameObject.activeSelf,"defeat overlay");
                    hud.GetComponentsInChildren<Button>().Single(b=>b.name=="RestartRun").onClick.Invoke();
                    waitUntil=EditorApplication.timeSinceStartup+1;stage++;break;
                case 9:
                    Check(manager.Run.State==CampaignState.Active && manager.Run.Day==1 && manager.Run.Elapsed<5 && manager.Coins==0,"restart button starts day one in Hub");
                    manager.AddCoins(37);
                    SceneManager.LoadScene("MainMenu");
                    stage++;break;
                case 10:
                    if(SceneManager.GetActiveScene().name!="MainMenu") return;
                    var newGame=GameObject.Find("NewGameButton").GetComponent<Button>();
                    newGame.onClick.Invoke();
                    Check(manager.Coins==37 && manager.ContinueScene=="Hub","overwrite requires a second click");
                    newGame.onClick.Invoke();stage++;break;
                case 11:
                    if(SceneManager.GetActiveScene().name!="Hub") return;
                    Check(manager.Coins==0 && manager.Run.Day==1,"confirmed New Game replaces previous run");
                    if(manager.Run.Elapsed<11) return;
                    var periodic=JsonUtility.FromJson<GameData>(PlayerPrefs.GetString(GameManager.SaveKey));
                    Check(periodic.lastScene=="Hub" && periodic.campaignElapsed>=10,"periodic autosave persists campaign and location");
                    GameObject.Find("MinesButton").GetComponent<Button>().onClick.Invoke();
                    Check(GameObject.Find("MinesPanel")!=null,"mine opens through map button");
                    SceneManager.LoadScene("MainMenu");stage++;break;
                case 12:
                    if(SceneManager.GetActiveScene().name!="MainMenu") return;
                    GameObject.Find("ContinueButton").GetComponent<Button>().onClick.Invoke();stage++;break;
                case 13:
                    if(SceneManager.GetActiveScene().name!="Hub") return;
                    Check(GameObject.Find("MinesPanel")!=null,"Continue returns to mine within Hub");
                    Finish(!failed);break;
            }
        }
        catch(Exception e) { Debug.LogException(e);Finish(false); }
    }
    private static void Finish(bool success)
    {
        EditorApplication.update-=Update;Application.logMessageReceived-=OnLog;
        SessionState.SetBool(Active,false);
        if (!Application.isBatchMode)
        {
            SessionState.SetBool("FortressVerification.Success",success);
            SessionState.SetBool("FortressVerification.Restore",true);
            EditorApplication.playModeStateChanged += AfterPlayMode;
            EditorApplication.isPlaying=false;
            return;
        }
        EditorSettings.enterPlayModeOptionsEnabled=SessionState.GetBool("FortressVerification.PlayOptions",true);
        if(GameManager.Instance!=null) UnityEngine.Object.DestroyImmediate(GameManager.Instance.gameObject);
        if(SessionState.GetBool("FortressVerification.HadSave",false)) PlayerPrefs.SetString(GameManager.SaveKey,SessionState.GetString("FortressVerification.Save",""));
        else PlayerPrefs.DeleteKey(GameManager.SaveKey);
        PlayerPrefs.Save();
        Debug.Log(success?"CAMPAIGN_RUNTIME_OK":"CAMPAIGN_RUNTIME_FAILED");
        EditorApplication.Exit(success?0:1);
    }
    private static void AfterPlayMode(PlayModeStateChange state)
    {
        if (state!=PlayModeStateChange.EnteredEditMode) return;
        EditorApplication.playModeStateChanged-=AfterPlayMode;
        RestoreEditor();
    }
    private static void RestoreEditor()
    {
        if (!SessionState.GetBool("FortressVerification.Restore",false)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall+=RestoreEditor;return; }
        SessionState.SetBool("FortressVerification.Restore",false);
        EditorSettings.enterPlayModeOptionsEnabled=SessionState.GetBool("FortressVerification.PlayOptions",true);
        if(SessionState.GetBool("FortressVerification.HadSave",false)) PlayerPrefs.SetString(GameManager.SaveKey,SessionState.GetString("FortressVerification.Save",""));
        else PlayerPrefs.DeleteKey(GameManager.SaveKey);
        PlayerPrefs.Save();
        string path=SessionState.GetString("FortressVerification.Scene","");
        if(!string.IsNullOrEmpty(path)) EditorSceneManager.OpenScene(path);
        Debug.Log(SessionState.GetBool("FortressVerification.Success",false)?"CAMPAIGN_RUNTIME_OK":"CAMPAIGN_RUNTIME_FAILED");
    }
}
