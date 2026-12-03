using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Idempotent editor utility that unifies UI styling across prefabs and gameplay scenes
/// using the project's illustrated 9-slice frames (Panel, Button, Primary) and warm parchment cards.
/// </summary>
public static class UnifiedUIThemeSetup
{
    private const string PanelSpritePath = "Assets/_Project/Art/Illustrated/Panel.png";
    private const string ButtonSpritePath = "Assets/_Project/Art/Illustrated/Button.png";
    private const string PrimarySpritePath = "Assets/_Project/Art/Illustrated/Primary.png";

    private static readonly Color CreamText = new Color(0.96f, 0.92f, 0.85f, 1f);
    private static readonly Color GoldText = new Color(1f, 0.83f, 0.44f, 1f);
    private static readonly Color DarkInkText = new Color(0.15f, 0.11f, 0.08f, 1f);
    private static readonly Color ParchmentFill = new Color(0.96f, 0.92f, 0.85f, 0.97f);
    private static readonly Color DarkPanelTint = Color.white;
    private static readonly Color HudTint = new Color(0.90f, 0.95f, 0.94f, 0.96f);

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
                rootImg.sprite = panelSprite;
                rootImg.type = Image.Type.Sliced;
                rootImg.color = DarkPanelTint;
            }

            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                if (img == rootImg) continue;
                if (img.gameObject.name.Contains("Panel") || img.gameObject.name.Contains("Background"))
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
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void StyleCampaignHUD(Canvas canvas, Sprite panelSprite, Sprite primarySprite)
    {
        var hud = canvas.transform.Find("CampaignHUD");
        if (hud == null) return;

        var header = hud.Find("CampaignHeader");
        if (header != null)
        {
            var headerImg = header.GetComponent<Image>();
            if (headerImg != null)
            {
                headerImg.sprite = panelSprite;
                headerImg.type = Image.Type.Sliced;
                headerImg.color = HudTint;
            }

            var overview = header.Find("Overview")?.GetComponent<TMP_Text>();
            if (overview != null)
                overview.color = CreamText;
        }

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

    private static void StyleHubScene(Sprite panelSprite, Sprite buttonSprite, Sprite primarySprite)
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Hub.unity");
        var canvas = Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
        StyleCampaignHUD(canvas, panelSprite, primarySprite);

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

            foreach (var txt in upgradesPanel.GetComponentsInChildren<TMP_Text>(true))
            {
                if (txt.GetComponentInParent<Button>() != null) continue;
                if (txt.name == "Title") txt.color = GoldText;
                else if (txt.name == "Coins") txt.color = GoldText;
                else txt.color = CreamText;
            }

            foreach (var btn in upgradesPanel.GetComponentsInChildren<Button>(true))
            {
                bool isBuy = btn.name.StartsWith("Buy");
                ApplyButtonStyle(btn, isBuy ? primarySprite : buttonSprite, CreamText);
            }
        }

        // Style MinesPanel & ShackPanel buttons
        var mineCtrl = Object.FindAnyObjectByType<MinePanelController>(FindObjectsInactive.Include);
        if (mineCtrl != null && mineCtrl.GetComponent<Button>() != null)
            ApplyButtonStyle(mineCtrl.GetComponent<Button>(), primarySprite, CreamText);

        var shackCtrl = Object.FindAnyObjectByType<ShackUpgradesController>(FindObjectsInactive.Include);
        if (shackCtrl != null)
        {
            foreach (var btn in shackCtrl.GetComponentsInChildren<Button>(true))
            {
                if (btn.name.Contains("Upgrade") || btn.name.Contains("Power") || btn.name.Contains("Critical"))
                    ApplyButtonStyle(btn, primarySprite, CreamText);
            }
        }

        // Ensure HubGuideCard ("What to do?") & Map Pin Badges
        BuildHubGuideAndBadges(canvas, panelSprite);

        EditorSceneManager.SaveScene(scene);
    }

    private static void BuildHubGuideAndBadges(Canvas canvas, Sprite panelSprite)
    {
        var oldGuide = canvas.transform.Find("HubGuideCard");
        if (oldGuide != null) Object.DestroyImmediate(oldGuide.gameObject);

        var guideRect = CreateRect(canvas.transform, "HubGuideCard", 0.015f, 0.025f, 0.295f, 0.265f);
        var guideBg = guideRect.gameObject.AddComponent<Image>();
        guideBg.sprite = panelSprite;
        guideBg.type = Image.Type.Sliced;
        guideBg.color = DarkPanelTint;
        guideBg.raycastTarget = false;

        var inner = CreateRect(guideRect, "Parchment", 0.05f, 0.08f, 0.95f, 0.72f);
        var innerImg = inner.gameObject.AddComponent<Image>();
        innerImg.color = ParchmentFill;
        innerImg.raycastTarget = false;

        var title = CreateLabel(guideRect, "GuideTitle", "WHAT TO DO", 0.06f, 0.74f, 0.94f, 0.93f, 20);
        title.color = GoldText;
        title.fontStyle = FontStyles.Bold;

        var body = CreateLabel(inner, "GuideBody", "1. Go to Tree -> earn coins", 0.05f, 0.06f, 0.95f, 0.94f, 16);
        body.color = DarkInkText;
        body.alignment = TextAlignmentOptions.MidlineLeft;

        // Place HubGuideCard below location panels (ShackPanel, MinesPanel, FortressUpgradePanel)
        var nav = Object.FindAnyObjectByType<HubNavigationController>(FindObjectsInactive.Include);
        if (nav != null)
        {
            var navSO = new SerializedObject(nav);
            var panelsProp = navSO.FindProperty("locationPanels");
            int minSibling = canvas.transform.childCount;
            for (int i = 0; i < panelsProp.arraySize; i++)
            {
                var panelObj = panelsProp.GetArrayElementAtIndex(i).objectReferenceValue as GameObject;
                if (panelObj != null && panelObj.transform.parent == canvas.transform)
                    minSibling = Mathf.Min(minSibling, panelObj.transform.GetSiblingIndex());
            }
            guideRect.SetSiblingIndex(minSibling);
        }

        // Create/refresh status badges on map buttons
        var treeBadge = EnsurePinBadge(canvas.transform, "TreeButton", "+COINS", new Color(0.42f, 0.27f, 0.14f, 0.96f), GoldText);
        var shackBadge = EnsurePinBadge(canvas.transform, "ShackButton", "UPGRADE", new Color(0.88f, 0.65f, 0.22f, 0.98f), DarkInkText);
        var minesBadge = EnsurePinBadge(canvas.transform, "MinesButton", "HIRE", new Color(0.88f, 0.65f, 0.22f, 0.98f), DarkInkText);
        var fortUpBadge = EnsurePinBadge(canvas.transform, "FortressUpgradesButton", "UPGRADE", new Color(0.88f, 0.65f, 0.22f, 0.98f), DarkInkText);
        var fortAtkBadge = EnsurePinBadge(canvas.transform, "FortressButton", "FIGHT!", new Color(0.72f, 0.20f, 0.16f, 0.98f), Color.white);

        var guideCtrl = guideRect.gameObject.AddComponent<HubGuideController>();
        guideCtrl.Configure(title, body, treeBadge, shackBadge, minesBadge, fortUpBadge, fortAtkBadge);
    }

    private static GameObject EnsurePinBadge(Transform canvas, string buttonName, string text, Color bgColor, Color textColor)
    {
        var btnTransform = canvas.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == buttonName);
        if (btnTransform == null) return null;

        var existing = btnTransform.Find("StatusBadge");
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        var badge = CreateRect(btnTransform, "StatusBadge", 0.15f, 0.92f, 0.85f, 1.24f);
        var img = badge.gameObject.AddComponent<Image>();
        img.color = bgColor;
        img.raycastTarget = false;

        var label = CreateLabel(badge, "Label", text, 0.05f, 0.05f, 0.95f, 0.95f, 14);
        label.color = textColor;
        label.fontStyle = FontStyles.Bold;

        badge.gameObject.SetActive(false);
        return badge.gameObject;
    }

    private static void StyleTreeScene(Sprite panelSprite, Sprite buttonSprite, Sprite primarySprite)
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Tree.unity");
        var canvas = Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
        StyleCampaignHUD(canvas, panelSprite, primarySprite);

        var throwBtn = canvas.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "ThrowButton");
        if (throwBtn != null)
            ApplyButtonStyle(throwBtn, primarySprite, CreamText);

        var backBtn = canvas.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "BackButton");
        if (backBtn != null)
            ApplyButtonStyle(backBtn, buttonSprite, CreamText);

        var feedback = canvas.transform.Find("ThrowFeedback");
        if (feedback != null)
        {
            var txt = feedback.GetComponent<TMP_Text>();
            if (txt != null) txt.color = GoldText;
        }

        // Add clear GOOD / PERFECT zones to TimingBar background
        var treeCtrl = Object.FindAnyObjectByType<TreeGameController>(FindObjectsInactive.Include);
        if (treeCtrl != null)
        {
            var so = new SerializedObject(treeCtrl);
            var slider = so.FindProperty("timingBar").objectReferenceValue as Slider;
            if (slider != null)
            {
                var bg = slider.transform.Find("Background");
                if (bg != null)
                {
                    var oldZones = bg.Find("TimingZones");
                    if (oldZones != null) Object.DestroyImmediate(oldZones.gameObject);

                    var zones = CreateRect(bg, "TimingZones", 0f, 0f, 1f, 1f);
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
        StyleCampaignHUD(canvas, panelSprite, primarySprite);

        var backBtn = canvas.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "BackButton");
        if (backBtn != null)
            ApplyButtonStyle(backBtn, buttonSprite, CreamText);

        var content = canvas.transform.Find("FortressContent");
        if (content != null)
        {
            foreach (var txt in content.GetComponentsInChildren<TMP_Text>(true))
            {
                if (txt.GetComponentInParent<Button>() != null) continue;
                if (txt.name == "Title" || txt.name == "Coins") txt.color = GoldText;
                else txt.color = CreamText;
            }
        }

        EditorSceneManager.SaveScene(scene);
    }

    private static void AddZone(Transform parent, string name, float x0, float x1, Color color)
    {
        var rect = CreateRect(parent, name, x0, 0.1f, x1, 0.9f);
        var img = rect.gameObject.AddComponent<Image>();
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

        var label = btn.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
            label.color = labelColor;
    }

    private static RectTransform CreateRect(Transform parent, string name, float x0, float y0, float x1, float y1)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(x0, y0);
        rect.anchorMax = new Vector2(x1, y1);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static TMP_Text CreateLabel(Transform parent, string name, string text, float x0, float y0, float x1, float y1, int size)
    {
        var label = CreateRect(parent, name, x0, y0, x1, y1).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.font = TMP_Settings.defaultFontAsset;
        label.fontSize = size;
        label.enableAutoSizing = true;
        label.fontSizeMin = 11;
        label.fontSizeMax = size;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }
}
