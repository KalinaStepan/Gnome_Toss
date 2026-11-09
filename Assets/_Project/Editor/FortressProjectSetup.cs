using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Explicit, idempotent installer. Never runs automatically on import.
public static class FortressProjectSetup
{
    [MenuItem("Gnome Toss/Install Fortress UI")]
    public static void Install()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var original = EditorSceneManager.GetSceneManagerSetup();
        try { InstallFortress(); InstallHub(); AssetDatabase.SaveAssets(); }
        finally
        {
            if (original.Any(s => s.isLoaded && s.isActive)) EditorSceneManager.RestoreSceneManagerSetup(original);
        }
        Debug.Log("FORTRESS_INSTALL_OK");
        InstallCampaign();
    }
    public static void InstallAndVerify() { Install(); FortressVerification.Run(); }
    public static void InstallCampaignAndVerify() { InstallCampaign(); FortressVerification.Run(); }
    [MenuItem("Gnome Toss/Install Campaign HUD")]
    public static void InstallCampaign()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var original = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            foreach (string name in new[] { "Hub", "Tree", "Fortress" })
            {
                var scene = EditorSceneManager.OpenScene($"Assets/_Project/Scenes/{name}.unity");
                var canvas = Find<Canvas>();
                var old = canvas.transform.Find("CampaignHUD");
                if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
                var root = Rect(canvas.transform,"CampaignHUD",0,0,1,1);
                var header = Rect(root,"CampaignHeader",0,.95f,1,1);
                var headerImage = header.gameObject.AddComponent<Image>();
                headerImage.color = new Color(.08f,.1f,.13f,.96f); headerImage.raycastTarget = false;
                var label = Label(header,"Overview","Day 1/5 | 10:00 | Next attack: 90s",.01f,0,.99f,1,24);
                var end = Rect(root,"RunResult",0,0,1,1);
                end.gameObject.AddComponent<Image>().color = new Color(.06f,.08f,.1f,.98f);
                var message = Label(end,"Result","Run complete",.1f,.4f,.9f,.75f,40);
                var restart = Button(end,"RestartRun","Start New Run",.35f,.22f,.65f,.33f);
                var pause = new SerializedObject(Find<PauseMenuController>());
                var source = (AudioSource)pause.FindProperty("effectsSource").objectReferenceValue;
                var clip = (AudioClip)pause.FindProperty("buttonClickSound").objectReferenceValue;
                root.gameObject.AddComponent<CampaignHUD>().Configure(label,end.gameObject,message,restart,source,clip);
                end.gameObject.SetActive(false);
                // Insert below the existing pause/settings overlays; preserve their callbacks and order.
                var pausePanel = (GameObject)pause.FindProperty("pausePanel").objectReferenceValue;
                var settingsPanel = (GameObject)pause.FindProperty("settingsPanel").objectReferenceValue;
                root.SetSiblingIndex(Math.Min(pausePanel.transform.GetSiblingIndex(),settingsPanel.transform.GetSiblingIndex()));
                if (name == "Fortress")
                {
                    var content = canvas.transform.Find("FortressContent");
                    content.Find("StartWaveButton").gameObject.SetActive(false);
                    content.Find("Help").GetComponent<TMP_Text>().text = "Defense continues in every gameplay scene. Upgrades apply to the next attack. Survive five days.";
                }
                if (name == "Tree")
                {
                    var previous = canvas.transform.Find("ThrowFeedback");
                    if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
                    var feedback = Label(canvas.transform,"ThrowFeedback","GOOD: 5 coins | PERFECT: 10 coins | Throw cooldown: 2s",.1f,.77f,.9f,.85f,26);
                    feedback.transform.SetSiblingIndex(root.GetSiblingIndex());
                    Find<TreeGameController>().ConfigureFeedback(feedback);
                }
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
        }
        finally { if (original.Any(s => s.isLoaded && s.isActive)) EditorSceneManager.RestoreSceneManagerSetup(original); }
        Debug.Log("CAMPAIGN_INSTALL_OK");
    }
    private static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
    private static RectTransform Rect(Transform parent, string name, float x0, float y0, float x1, float y1)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false); rect.anchorMin = new Vector2(x0,y0); rect.anchorMax = new Vector2(x1,y1);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }
    private static TMP_Text Label(Transform parent, string name, string text, float x0, float y0, float x1, float y1, int size = 28)
    {
        var label = Rect(parent,name,x0,y0,x1,y1).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text; label.font = TMP_Settings.defaultFontAsset; label.fontSize = size;
        label.enableAutoSizing = true; label.fontSizeMin = 14; label.fontSizeMax = size;
        label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false;
        label.color = Color.white;
        return label;
    }
    private static Button Button(Transform parent, string name, string text, float x0, float y0, float x1, float y1)
    {
        var rect = Rect(parent,name,x0,y0,x1,y1);
        var image = rect.gameObject.AddComponent<Image>(); image.color = new Color(.18f,.3f,.4f);
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
        var colors = button.colors; colors.disabledColor = new Color(.4f,.4f,.4f,.65f); button.colors = colors;
        Label(rect,"Label",text,.02f,.05f,.98f,.95f,26);
        return button;
    }
    private static RectTransform Content(Transform parent)
    {
        var old = parent.Find("FortressContent");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        return Rect(parent,"FortressContent",.08f,.15f,.92f,.95f);
    }
    private static void InstallFortress()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Fortress.unity");
        var canvas = Find<Canvas>();
        var content = Content(canvas.transform);
        content.SetAsFirstSibling(); // Keep existing Back, pause and settings above gameplay.
        var controller = content.gameObject.AddComponent<FortressController>();
        var view = content.gameObject.AddComponent<FortressPlaceholderView>();
        Label(content,"Title","FORTRESS",0,.91f,1,1,40);
        var coins = Label(content,"Coins","Coins",0,.83f,1,.9f);
        var status = Label(content,"Status","Prepare for battle",0,.73f,1,.83f);
        var health = Label(content,"Health","Fortress health",0,.65f,1,.73f);
        var field = Rect(content,"Battlefield",0,.24f,1,.64f);
        var background = field.gameObject.AddComponent<Image>(); background.color = new Color(.12f,.15f,.18f); background.raycastTarget = false;
        var wall = Rect(field,"FortressPlaceholder",.07f,.13f,.14f,.87f);
        var wallImage = wall.gameObject.AddComponent<Image>(); wallImage.color = new Color(.3f,.55f,.65f); wallImage.raycastTarget = false;
        Label(wall,"Label","FORT",0,0,1,1,22);
        var outerWall = Rect(field,"WallsPlaceholder",.265f,.05f,.29f,.95f);
        var outerImage = outerWall.gameObject.AddComponent<Image>(); outerImage.color = new Color(.5f,.5f,.5f); outerImage.raycastTarget = false;
        Label(field,"WallsLabel","WALLS",.23f,.91f,.32f,1,18);
        var log = Label(content,"CombatLog","Archers shoot from range. Warriors defend the walls and the inner fortress.",0,.15f,1,.23f,23);
        var start = Button(content,"StartWaveButton","Automatic Waves",.32f,.04f,.68f,.14f);
        start.gameObject.SetActive(false);
        Label(content,"Help","Defense continues in every gameplay scene. Upgrades apply to the next attack. Survive five days.",0,-.04f,1,.03f,21);
        view.Configure(field,log);
        controller.Configure(status,health,coins,start,view,Find<SceneReturnController>());
        EditorSceneManager.SaveScene(scene);
    }
    private static void InstallHub()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Hub.unity");
        var panel = UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include)
            .Single(t => t.name == "FortressUpgradePanel");
        var content = Content(panel); content.SetAsFirstSibling();
        var background = content.gameObject.AddComponent<Image>(); background.color = new Color(.12f,.15f,.18f);
        var ui = content.gameObject.AddComponent<FortressUpgradesPanel>();
        Label(content,"Title","FORTRESS UPGRADES",.02f,.88f,.98f,.99f,40);
        var coins = Label(content,"Coins","Coins",.02f,.78f,.98f,.87f);
        var labels = new TMP_Text[3]; var buttons = new Button[3];
        for (int i = 0; i < 3; i++)
        {
            float y = .61f - i * .15f;
            labels[i] = Label(content,$"UpgradeDescription{i}","Upgrade",.03f,y,.65f,y+.13f,27);
            buttons[i] = Button(content,$"Buy{(FortressUpgrade)i}","Upgrade",.68f,y+.02f,.97f,y+.11f);
        }
        var allocation = Label(content,"Allocation","Defender allocation",.2f,.16f,.8f,.3f,25);
        var archers = Button(content,"MoreArchers","+ Archer",.02f,.18f,.19f,.27f);
        var warriors = Button(content,"MoreWarriors","+ Warrior",.81f,.18f,.98f,.27f);
        var feedback = Label(content,"Feedback","Upgrades and allocation apply to the next wave.",.02f,.015f,.98f,.13f,23);
        ui.Configure(coins,feedback,labels,buttons,Find<HubNavigationController>());
        ui.ConfigureAllocation(allocation,archers,warriors);
        EditorSceneManager.SaveScene(scene);
    }
}
