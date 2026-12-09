using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Applies the illustrated UI theme to shared prefabs and scene layouts.
/// </summary>
public static class UnifiedUIThemeSetup
{
    private const string PanelSpritePath = "Assets/_Project/Art/Illustrated/Panel.png";
    private const string ButtonSpritePath = "Assets/_Project/Art/Illustrated/Button.png";
    private const string PrimarySpritePath = "Assets/_Project/Art/Illustrated/Primary.png";
    private const string CampaignHeaderPath = "Assets/_Project/Prefabs/UI/CampaignHeader.prefab";

    private static readonly Color CreamText = new Color(0.96f, 0.92f, 0.85f, 1f);
    private static readonly Color GoldText = new Color(1f, 0.83f, 0.44f, 1f);
    private static readonly Color DarkPanelTint = Color.white;

    [MenuItem("Gnome Toss/Apply Unified UI Theme")]
    public static void ApplyAll()
    {
        var panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PanelSpritePath);
        var buttonSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ButtonSpritePath);
        var primarySprite = AssetDatabase.LoadAssetAtPath<Sprite>(PrimarySpritePath);

        if (panelSprite == null || buttonSprite == null || primarySprite == null)
        {
            Debug.LogError("UnifiedUIThemeSetup: Missing Panel, Button, or Primary sprite in Assets/_Project/Art/Illustrated.");
            return;
        }

        var original = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            StylePrefab("Assets/_Project/Prefabs/UI/PausePanel.prefab", panelSprite, buttonSprite, primarySprite);
            StylePrefab("Assets/_Project/Prefabs/UI/SettingsPanel.prefab", panelSprite, buttonSprite, primarySprite);

            StyleMainMenu(buttonSprite, primarySprite);
            StyleHubScene(panelSprite, buttonSprite, primarySprite);
            StyleTreeScene(panelSprite, buttonSprite, primarySprite);
            StyleFortressScene(panelSprite, buttonSprite, primarySprite);

            AssetDatabase.SaveAssets();
        }
        finally
        {
            if (original.Any(s => s.isLoaded && s.isActive))
                EditorSceneManager.RestoreSceneManagerSetup(original);
        }

        Debug.Log("UNIFIED_UI_THEME_OK");
    }

    private static void StylePrefab(string prefabPath, Sprite panelSprite, Sprite buttonSprite, Sprite primarySprite)
    {
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var rootImg = root.GetComponent<Image>();
            if (rootImg != null)
            {
                rootImg.sprite = null;
                rootImg.type = Image.Type.Simple;
                rootImg.color = new Color(0.045f, 0.075f, 0.065f, 0.8f);
                rootImg.raycastTarget = true;
            }

            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                if (img == rootImg) continue;
                if (img.name.Contains("Panel") || img.name.Contains("Card") || img.name.EndsWith(" frame"))
                {
                    if (img.GetComponentInParent<Slider>() == null && img.GetComponentInParent<Toggle>() == null)
                    {
                        img.sprite = panelSprite;
                        img.type = Image.Type.Sliced;
                        img.color = DarkPanelTint;
                    }
                }
            }

            foreach (var btn in root.GetComponentsInChildren<Button>(true))
            {
                bool isPrimary = btn.name.Contains("Resume") || btn.name.Contains("Save") || btn.name.Contains("Play");
                ApplyButtonStyle(btn, isPrimary ? primarySprite : buttonSprite, CreamText);
            }

            foreach (var txt in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (txt.GetComponentInParent<Button>() != null) continue;
                txt.color = txt.name.Contains("Title") ? GoldText : CreamText;
                if (txt.name.EndsWith("VolumeLabel") || txt.name.EndsWith("VolumeValue"))
                    txt.fontSize = 28;
                if (txt.name == "EffectsVolumeLabel")
                    txt.text = "Effects Volume";
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    public static TMP_Text AddCampaignHeader(Transform parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CampaignHeaderPath);
        if (prefab == null)
        {
            var header = CreateRect(null, "CampaignHeader", .535f, .885f, .965f, .975f);
            var frame = header.gameObject.AddComponent<Image>();
            frame.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PanelSpritePath);
            frame.type = Image.Type.Sliced;
            frame.raycastTarget = false;
            var overview = CreateLabel(header, "Overview",
                "Day 1/5  ·  10:00  ·  Next attack in 90s\n0 coins  ·  Walls 100/100  ·  Fortress 100/100",
                .045f, .12f, .955f, .88f, 29);
            overview.color = CreamText;
            prefab = PrefabUtility.SaveAsPrefabAsset(header.gameObject, CampaignHeaderPath);
            Object.DestroyImmediate(header.gameObject);
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.transform.SetAsFirstSibling();
        return instance.GetComponentInChildren<TMP_Text>();
    }

    private static void StyleCampaignHUD(Canvas canvas, Sprite primarySprite, Sprite buttonSprite)
    {
        var hud = canvas.transform.Find("CampaignHUD");
        if (hud == null) return;

        var header = hud.Find("CampaignHeader");
        if (header == null || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(header) != CampaignHeaderPath)
        {
            if (header != null)
                Object.DestroyImmediate(header.gameObject);
            hud.GetComponent<CampaignHUD>().ConfigureHeader(AddCampaignHeader(hud));
        }

        var pause = hud.Find("PauseButton")?.GetComponent<Button>();
        if (pause != null)
            ApplyButtonStyle(pause, buttonSprite, CreamText);

        var runResult = hud.Find("RunResult");
        if (runResult != null)
        {
            var resultText = runResult.Find("Result")?.GetComponent<TMP_Text>();
            if (resultText != null)
                resultText.color = GoldText;

            var restartBtn = runResult.Find("RestartRun")?.GetComponent<Button>();
            if (restartBtn != null)
                ApplyButtonStyle(restartBtn, primarySprite, CreamText);
        }
    }

    private static void FitArtwork(Canvas canvas)
    {
        foreach (var fitter in canvas.GetComponentsInChildren<AspectRatioFitter>(true))
        {
            var image = fitter.GetComponent<Image>();
            if (image != null && image.sprite != null)
                fitter.aspectRatio = image.sprite.rect.width / image.sprite.rect.height;
        }
    }

    private static void StyleMainMenu(Sprite buttonSprite, Sprite primarySprite)
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
        var canvas = Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
        FitArtwork(canvas);
        foreach (var button in canvas.GetComponentsInChildren<Button>(true))
        {
            if (button.transform.parent == canvas.transform)
                ApplyButtonStyle(button, button.name == "NewGameButton" ? primarySprite : buttonSprite, CreamText);
        }
        EditorSceneManager.SaveScene(scene);
    }

    private static void StyleBackButtons(Canvas canvas, Sprite buttonSprite)
    {
        foreach (var btn in canvas.GetComponentsInChildren<Button>(true))
        {
            if (btn.name != "BackButton") continue;
            var rect = btn.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.05f, 0.052f);
            rect.anchorMax = new Vector2(0.175f, 0.119f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            ApplyButtonStyle(btn, buttonSprite, CreamText);
        }
    }

    private static void StyleHubScene(Sprite panelSprite, Sprite buttonSprite, Sprite primarySprite)
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Hub.unity");
        var canvas = Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);

        FitArtwork(canvas);
        StyleCampaignHUD(canvas, primarySprite, buttonSprite);
        StyleBackButtons(canvas, buttonSprite);

        // Style FortressUpgradePanel
        var upgradesPanel = Object.FindAnyObjectByType<FortressUpgradesPanel>(FindObjectsInactive.Include);
        if (upgradesPanel != null)
        {
            var bg = upgradesPanel.GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = panelSprite;
                bg.type = Image.Type.Sliced;
                bg.color = DarkPanelTint;
            }

            var balance = upgradesPanel.transform.Find("Coins");
            if (balance != null)
                Object.DestroyImmediate(balance.gameObject);

            foreach (var txt in upgradesPanel.GetComponentsInChildren<TMP_Text>(true))
            {
                if (txt.GetComponentInParent<Button>() != null) continue;
                txt.color = txt.name == "Title" ? GoldText : CreamText;
            }

            foreach (var btn in upgradesPanel.GetComponentsInChildren<Button>(true))
            {
                bool isBuy = btn.name.StartsWith("Buy");
                ApplyButtonStyle(btn, isBuy ? primarySprite : buttonSprite, CreamText);
            }
        }

        StyleMap(canvas, panelSprite);
        StyleMine(canvas, panelSprite, primarySprite);
        StyleShack(canvas, panelSprite, primarySprite);
        foreach (var room in new[] { "MinesPanel", "ShackPanel" })
        {
            var panel = canvas.transform.Find(room);
            panel.Find("Room heading").GetComponent<TMP_Text>().color = GoldText;
        }
        EditorSceneManager.SaveScene(scene);
    }

    private static void StyleMap(Canvas canvas, Sprite panelSprite)
    {
        var mapPanel = canvas.transform.Find("HubPanel");
        var map = mapPanel.Find("Outpost map");
        var surround = mapPanel.Find("Map surround");
        if (surround != null)
            Object.DestroyImmediate(surround.gameObject);

        map.GetComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        var pins = map.GetComponentsInChildren<Button>(true);
        foreach (var button in pins)
        {
            var oldBadge = button.transform.Find("StatusBadge");
            if (oldBadge != null)
                Object.DestroyImmediate(oldBadge.gameObject);
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.color = CreamText;
                var rect = label.rectTransform;
                var min = rect.anchorMin;
                var max = rect.anchorMax;
                min.x = .055f;
                max.x = .945f;
                Position(rect, min, max);
            }
        }

        var layout = map.GetComponent<OutpostMapLayout>() ?? map.gameObject.AddComponent<OutpostMapLayout>();
        var serialized = new SerializedObject(layout);
        var destinations = serialized.FindProperty("pins");
        destinations.arraySize = pins.Length;
        for (int i = 0; i < pins.Length; i++)
            destinations.GetArrayElementAtIndex(i).objectReferenceValue = (RectTransform)pins[i].transform;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        var instruction = map.Find("Map instruction");
        if (instruction != null)
            Object.DestroyImmediate(instruction.gameObject);

        foreach (string titlePart in new[] { "Title shade", "Hub title" })
        {
            var part = map.Find(titlePart);
            if (part != null)
                part.SetParent(mapPanel, false);
        }

        var guide = mapPanel.Find("HubGuideCard") as RectTransform;
        if (guide != null && guide.Find("Parchment") != null)
        {
            Object.DestroyImmediate(guide.gameObject);
            guide = null;
        }
        var artworkGuide = map.Find("HubGuideCard") as RectTransform;
        if (artworkGuide != null)
        {
            guide = artworkGuide;
            guide.SetParent(mapPanel, false);
        }
        if (guide == null)
        {
            guide = CreateRect(mapPanel, "HubGuideCard", .342f, .025f, .658f, .155f);
            var frame = guide.gameObject.AddComponent<Image>();
            frame.sprite = panelSprite;
            frame.type = Image.Type.Sliced;
            frame.raycastTarget = false;
            var title = CreateLabel(guide, "GuideTitle", "OUTPOST GUIDE", .05f, .62f, .95f, .90f, 22);
            title.color = GoldText;
            title.fontStyle = FontStyles.Bold;
            var hint = CreateLabel(guide, "GuideBody", "Toss mushrooms at the Tree to fund your defenses.", .07f, .11f, .93f, .63f, 25);
            hint.color = CreamText;
            guide.gameObject.AddComponent<HubGuideController>().Configure(hint);
        }
    }

    private static void StyleMine(Canvas canvas, Sprite panelSprite, Sprite primarySprite)
    {
        var room = canvas.transform.Find("MinesPanel");
        var controller = room.GetComponentInChildren<MinePanelController>(true);
        var hire = controller.GetComponent<Button>();
        var portrait = hire.transform.Find("Mine worker");
        if (portrait != null)
            Object.DestroyImmediate(portrait.gameObject);

        var card = room.Find("Mine controls") as RectTransform ??
            CreateCard(room, "Mine controls", .275f, .295f, .53f, .65f, panelSprite);
        hire.transform.SetParent(card, false);
        Position((RectTransform)hire.transform, new Vector2(.10f, .13f), new Vector2(.90f, .40f));
        ApplyButtonStyle(hire, primarySprite, CreamText);
        var buttonText = hire.GetComponentInChildren<TMP_Text>(true);
        Position(buttonText.rectTransform, new Vector2(.06f, .14f), new Vector2(.94f, .86f));
        buttonText.alignment = TextAlignmentOptions.Center;
        buttonText.text = "Hire miner";

        var summary = card.Find("Mine summary")?.GetComponent<TMP_Text>() ??
            CreateLabel(card, "Mine summary", "Workers  0\nIncome  0 coins",
                .10f, .45f, .90f, .87f, 31);
        summary.color = CreamText;
        var controllerSettings = new SerializedObject(controller);
        controllerSettings.FindProperty("summary").objectReferenceValue = summary;
        controllerSettings.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void StyleShack(Canvas canvas, Sprite panelSprite, Sprite primarySprite)
    {
        var room = canvas.transform.Find("ShackPanel");
        var card = room.Find("Shack controls") as RectTransform ??
            CreateCard(room, "Shack controls", .275f, .30f, .725f, .635f, panelSprite);
        var controller = room.GetComponentInChildren<ShackUpgradesController>(true);
        var settings = new SerializedObject(controller);
        var power = (Button)settings.FindProperty("powerUpgradeButton").objectReferenceValue;
        var critical = (Button)settings.FindProperty("criticalUpgradeButton").objectReferenceValue;
        power.transform.SetParent(card, false);
        critical.transform.SetParent(card, false);
        Position((RectTransform)power.transform, new Vector2(.07f, .27f), new Vector2(.48f, .75f));
        Position((RectTransform)critical.transform, new Vector2(.52f, .27f), new Vector2(.93f, .75f));
        ApplyButtonStyle(power, primarySprite, CreamText);
        ApplyButtonStyle(critical, primarySprite, CreamText);
    }

    private static RectTransform CreateCard(Transform parent, string name, float x0, float y0, float x1, float y1, Sprite sprite)
    {
        var card = CreateRect(parent, name, x0, y0, x1, y1);
        var frame = card.gameObject.AddComponent<Image>();
        frame.sprite = sprite;
        frame.type = Image.Type.Sliced;
        frame.raycastTarget = false;
        return card;
    }

    private static void StyleTreeScene(Sprite panelSprite, Sprite buttonSprite, Sprite primarySprite)
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Tree.unity");
        var canvas = Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
        FitArtwork(canvas);
        StyleCampaignHUD(canvas, primarySprite, buttonSprite);
        StyleBackButtons(canvas, buttonSprite);

        var throwBtn = canvas.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "ThrowButton");
        if (throwBtn != null)
            ApplyButtonStyle(throwBtn, primarySprite, CreamText);

        var feedback = canvas.transform.Find("ThrowFeedback");
        if (feedback != null)
        {
            var txt = feedback.GetComponent<TMP_Text>();
            if (txt != null) txt.color = GoldText;
        }

        // Make TimingBar taller & clearer with colored MISS / GOOD / PERFECT zones
        var treeCtrl = Object.FindAnyObjectByType<TreeGameController>(FindObjectsInactive.Include);
        if (treeCtrl != null)
        {
            var so = new SerializedObject(treeCtrl);
            var slider = so.FindProperty("timingBar").objectReferenceValue as Slider;
            if (slider != null)
            {
                foreach (string name in new[] { "Good zone", "Perfect zone" })
                {
                    var legacyZone = slider.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
                    if (legacyZone != null)
                        Object.DestroyImmediate(legacyZone.gameObject);
                }
                var sliderRect = slider.GetComponent<RectTransform>();
                sliderRect.anchorMin = new Vector2(0.585f, 0.472f);
                sliderRect.anchorMax = new Vector2(0.910f, 0.526f);
                sliderRect.offsetMin = sliderRect.offsetMax = Vector2.zero;

                var bg = slider.transform.Find("Background");
                if (bg != null)
                {
                    var zones = bg.Find("TimingZones") as RectTransform ?? CreateRect(bg, "TimingZones", 0f, 0f, 1f, 1f);
                    zones.SetAsFirstSibling();

                    AddZone(zones, "MissLeft", 0f, 0.30f, new Color(0.55f, 0.18f, 0.15f, 0.55f));
                    AddZone(zones, "GoodLeft", 0.30f, 0.45f, new Color(0.24f, 0.52f, 0.30f, 0.85f));
                    AddZone(zones, "PerfectCenter", 0.45f, 0.55f, new Color(0.90f, 0.66f, 0.24f, 0.95f));
                    AddZone(zones, "GoodRight", 0.55f, 0.70f, new Color(0.24f, 0.52f, 0.30f, 0.85f));
                    AddZone(zones, "MissRight", 0.70f, 1f, new Color(0.55f, 0.18f, 0.15f, 0.55f));
                }
            }
        }

        EditorSceneManager.SaveScene(scene);
    }

    private static void StyleFortressScene(Sprite panelSprite, Sprite buttonSprite, Sprite primarySprite)
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Fortress.unity");
        var canvas = Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
        FitArtwork(canvas);
        StyleCampaignHUD(canvas, primarySprite, buttonSprite);
        StyleBackButtons(canvas, buttonSprite);

        var content = canvas.transform.Find("FortressContent");
        if (content != null)
        {
            var duplicatedBalance = content.Find("Coins");
            if (duplicatedBalance != null)
                Object.DestroyImmediate(duplicatedBalance.gameObject);

            var status = (RectTransform)content.Find("Status");
            var defenders = (RectTransform)content.Find("Health");
            Position(status, new Vector2(.085f, .767f), new Vector2(.48f, .833f));
            Position(defenders, new Vector2(.52f, .767f), new Vector2(.915f, .833f));
            status.GetComponent<TMP_Text>().text = "Waves cleared  0/25";
            defenders.GetComponent<TMP_Text>().text = "2 archers  ·  2 warriors";
            defenders.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;
            content.Find("Title").GetComponent<TMP_Text>().text = "Fortress";
            content.Find("Help").GetComponent<TMP_Text>().text = "Defenders fight automatically, even while you visit other locations.";

            foreach (var txt in content.GetComponentsInChildren<TMP_Text>(true))
            {
                if (txt.GetComponentInParent<Button>() != null) continue;
                txt.color = txt.name == "Title" ? GoldText : CreamText;
            }
        }

        EditorSceneManager.SaveScene(scene);
    }

    private static void AddZone(Transform parent, string name, float x0, float x1, Color color)
    {
        var rect = parent.Find(name) as RectTransform ?? CreateRect(parent, name, x0, .12f, x1, .88f);
        Position(rect, new Vector2(x0, .12f), new Vector2(x1, .88f));
        var img = rect.GetComponent<Image>() ?? rect.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    private static void ApplyButtonStyle(Button btn, Sprite sprite, Color labelColor)
    {
        var img = btn.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
        }

        btn.transition = Selectable.Transition.ColorTint;
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, .94f, .8f);
        colors.selectedColor = new Color(1f, .87f, .62f);
        colors.pressedColor = new Color(.77f, .7f, .56f);
        colors.disabledColor = new Color(.60f, .62f, .60f, .9f);
        btn.colors = colors;

        var label = btn.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
            label.color = labelColor;
    }

    private static RectTransform CreateRect(Transform parent, string name, float x0, float y0, float x1, float y1)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        Position(rect, new Vector2(x0, y0), new Vector2(x1, y1));
        return rect;
    }

    private static void Position(RectTransform rect, Vector2 lower, Vector2 upper)
    {
        rect.anchorMin = lower;
        rect.anchorMax = upper;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static TMP_Text CreateLabel(Transform parent, string name, string text, float x0, float y0, float x1, float y1, int size)
    {
        var label = CreateRect(parent, name, x0, y0, x1, y1).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.font = TMP_Settings.defaultFontAsset;
        label.fontSize = size;
        label.enableAutoSizing = true;
        label.fontSizeMin = 13;
        label.fontSizeMax = size;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }
}
