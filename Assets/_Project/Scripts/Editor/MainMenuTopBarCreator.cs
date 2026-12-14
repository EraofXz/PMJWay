#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click Unity Editor tool that adds the Material 3 Main Menu Top Bar
/// (PMJWay brand logo + subtitle on the left, circular Gear Settings icon button on the right)
/// and wires it automatically to SettingsManager.OpenSettings().
/// </summary>
public static class MainMenuTopBarCreator
{
    private static readonly Color SurfaceColor = new Color32(19, 38, 66, 255); // #132642
    private static readonly Color AccentCyan = new Color32(0, 229, 255, 255);  // #00E5FF
    private static readonly Color TextMuted = new Color32(148, 163, 184, 255); // #94A3B8

    [MenuItem("PMJWay/UI/Add Main Menu Top Bar")]
    public static void AddMainMenuTopBar()
    {
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Top Bar Builder",
                "Tiada Canvas dijumpai dalam scene ini. Sila buka scene PMJ_ARNavigation terlebih dahulu.",
                "OK");
            return;
        }

        Transform mainMenu = canvas.transform.Find("Panel_MainMenu");
        if (mainMenu == null)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Top Bar Builder",
                "Panel_MainMenu tidak dijumpai di bawah Canvas.",
                "OK");
            return;
        }

        Transform existing = mainMenu.Find("TopBar_Header");
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing.gameObject);
        }

        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);
        Sprite gearSprite = RoundedUiSpriteUtility.GetOrCreateGearIconSprite();

        // TopBar_Header anchored at the top of Panel_MainMenu (above SearchBar_Container at y=-190)
        GameObject topBar = CreateUiObject("TopBar_Header", mainMenu);
        Undo.RegisterCreatedObjectUndo(topBar, "Create TopBar_Header");

        RectTransform topRt = topBar.GetComponent<RectTransform>();
        topRt.anchorMin = new Vector2(0f, 1f);
        topRt.anchorMax = new Vector2(1f, 1f);
        topRt.pivot = new Vector2(0.5f, 1f);
        topRt.anchoredPosition = new Vector2(0f, -54f);
        topRt.sizeDelta = new Vector2(-112f, 112f); // 56px left & right margins

        HorizontalLayoutGroup barLayout = topBar.AddComponent<HorizontalLayoutGroup>();
        barLayout.spacing = 16;
        barLayout.childAlignment = TextAnchor.MiddleLeft;
        barLayout.childControlWidth = true;
        barLayout.childControlHeight = true;
        barLayout.childForceExpandWidth = false;
        barLayout.childForceExpandHeight = false;

        // Left: Brand Logo + Subtitle column
        GameObject brandCol = CreateUiObject("BrandColumn", topBar.transform);
        LayoutElement brandLe = brandCol.AddComponent<LayoutElement>();
        brandLe.flexibleWidth = 1f;
        brandLe.minHeight = 104;
        brandLe.preferredHeight = 104;

        VerticalLayoutGroup brandLayout = brandCol.AddComponent<VerticalLayoutGroup>();
        brandLayout.spacing = 4;
        brandLayout.childAlignment = TextAnchor.MiddleLeft;
        brandLayout.childControlWidth = true;
        brandLayout.childControlHeight = true;
        brandLayout.childForceExpandWidth = true;
        brandLayout.childForceExpandHeight = false;

        TMP_Text brandTitle = CreateTmpText(
            "Text_BrandLogo",
            brandCol.transform,
            "PMJ<color=#00E5FF>Way</color>",
            54,
            FontStyles.Bold,
            Color.white,
            TextAlignmentOptions.Left);
        AddLayoutHeight(brandTitle.gameObject, 64);

        TMP_Text brandSubtitle = CreateTmpText(
            "Text_BrandSubtitle",
            brandCol.transform,
            "Politeknik Mersing AR Navigation",
            22,
            FontStyles.Normal,
            TextMuted,
            TextAlignmentOptions.Left);
        AddLayoutHeight(brandSubtitle.gameObject, 32);

        // Right: Circular Material 3 Settings Icon Button
        GameObject settingsBtnObj = CreateUiObject("Btn_SettingsIcon", topBar.transform);
        LayoutElement btnLe = settingsBtnObj.AddComponent<LayoutElement>();
        btnLe.minWidth = 88;
        btnLe.preferredWidth = 88;
        btnLe.minHeight = 88;
        btnLe.preferredHeight = 88;

        Image btnBg = settingsBtnObj.AddComponent<Image>();
        btnBg.sprite = pillSprite;
        btnBg.type = Image.Type.Sliced;
        btnBg.color = SurfaceColor;

        Button settingsBtn = settingsBtnObj.AddComponent<Button>();
        settingsBtn.targetGraphic = btnBg;
        ColorBlock cb = settingsBtn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color32(0, 229, 255, 80);
        cb.pressedColor = new Color32(0, 229, 255, 140);
        settingsBtn.colors = cb;

        // Crisp Cyan Gear Icon inside button
        GameObject iconObj = CreateUiObject("Icon_Gear", settingsBtnObj.transform);
        RectTransform iconRt = iconObj.GetComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0.5f, 0.5f);
        iconRt.anchorMax = new Vector2(0.5f, 0.5f);
        iconRt.sizeDelta = new Vector2(48f, 48f);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = gearSprite;
        iconImg.color = AccentCyan;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        // Wire persistent onClick -> SettingsManager.OpenSettings()
        SettingsManager settingsManager = Object.FindAnyObjectByType<SettingsManager>();
        if (settingsManager != null)
        {
            UnityEventTools.AddPersistentListener(settingsBtn.onClick, settingsManager.OpenSettings);
        }

        // Hide the old legacy Btn_Settings if present so it doesn't clutter the top-right corner
        Transform legacyBtn = mainMenu.Find("Btn_Settings");
        if (legacyBtn != null)
        {
            Undo.RecordObject(legacyBtn.gameObject, "Hide Legacy Btn_Settings");
            legacyBtn.gameObject.SetActive(false);
        }

        // Ensure SearchBar_Container remains on top so suggestions float above everything
        Transform searchBar = mainMenu.Find("SearchBar_Container");
        if (searchBar != null)
        {
            searchBar.SetAsLastSibling();
        }

        // Ensure Panel_Settings stays above TopBar & SearchBar when opened
        Transform settingsPanel = mainMenu.Find("Panel_Settings");
        if (settingsPanel != null)
        {
            settingsPanel.SetAsLastSibling();
        }

        Selection.activeGameObject = topBar;
        EditorUtility.SetDirty(topBar);

        Debug.Log("[PMJWay] TopBar_Header created in Panel_MainMenu with PMJWay logo and Gear Settings icon.");
    }

    private static GameObject CreateUiObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static TMP_Text CreateTmpText(
        string name,
        Transform parent,
        string content,
        float fontSize,
        FontStyles style,
        Color color,
        TextAlignmentOptions alignment)
    {
        GameObject go = CreateUiObject(name, parent);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    private static void AddLayoutHeight(GameObject go, float height)
    {
        LayoutElement le = go.GetComponent<LayoutElement>();
        if (le == null)
        {
            le = go.AddComponent<LayoutElement>();
        }
        le.minHeight = height;
        le.preferredHeight = height;
    }
}
#endif
