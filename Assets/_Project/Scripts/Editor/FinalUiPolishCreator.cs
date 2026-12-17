#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click Unity Editor tool that applies the final Khairul-inspired polish across PMJWay:
///   1. Crisp 9-sliced Cyan & Amber borders on Material 3 cards and pills (ignoreLayout = true).
///   2. Expandable "Perlukan Bantuan?" (Need Help?) quick guide card in Panel_Profile.
///   3. Dark / Light "Tema Aplikasi" switch in Panel_Settings + ThemeManager auto-wiring.
/// Safe to re-run (idempotent — replaces existing overlays/rows cleanly).
/// </summary>
public static class FinalUiPolishCreator
{
    private static readonly Color DarkBg = new Color32(11, 25, 44, 255);          // #0B192C
    private static readonly Color CardSurface = new Color32(19, 38, 66, 255);     // #132642
    private static readonly Color RowSurface = new Color32(27, 50, 82, 255);      // #1B3252
    private static readonly Color AccentCyan = new Color32(0, 229, 255, 255);     // #00E5FF
    private static readonly Color AccentAmber = new Color32(245, 158, 11, 255);   // #F59E0B
    private static readonly Color BorderCyan = new Color32(0, 229, 255, 95);
    private static readonly Color BorderAmber = new Color32(245, 158, 11, 120);
    private static readonly Color TextDark = new Color32(11, 25, 44, 255);
    private static readonly Color TextMuted = new Color32(148, 163, 184, 255);

    [MenuItem("PMJWay/UI/Apply Final Polish (Borders, Help & Theme)")]
    public static void ApplyFinalPolish()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Final Polish",
                "Sila hentikan Play Mode dahulu supaya perubahan kekal disimpan.",
                "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("PMJWay Final Polish", "Tiada Canvas dijumpai dalam scene ini.", "OK");
            return;
        }

        Sprite cardSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_28", 128, 28);
        Sprite rowSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_20", 128, 20);
        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);
        Sprite borderCardSprite = RoundedUiSpriteUtility.GetOrCreateRoundedBorderSprite("UI_Border_28", 128, 28, 3f);
        Sprite borderPillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedBorderSprite("UI_Border_Pill_56", 128, 56, 3f);

        // =========================================================================
        // 1. ADD "PERLUKAN BANTUAN?" CARD TO PANEL_PROFILE
        // =========================================================================
        Transform profilePanel = canvas.transform.Find("Panel_Profile");
        if (profilePanel != null)
        {
            AddHelpCardToProfile(profilePanel, cardSprite, rowSprite);
        }

        // =========================================================================
        // 2. ADD "TEMA APLIKASI (DARK / LIGHT)" ROW TO PANEL_SETTINGS + THEMEMANAGER
        // =========================================================================
        ThemeManager themeMgr = canvas.GetComponent<ThemeManager>();
        if (themeMgr == null)
        {
            themeMgr = Undo.AddComponent<ThemeManager>(canvas.gameObject);
        }

        Transform mainMenu = canvas.transform.Find("Panel_MainMenu");
        Transform settingsPanel = mainMenu != null ? mainMenu.Find("Panel_Settings") : null;
        if (settingsPanel != null)
        {
            AddThemeRowToSettings(settingsPanel, themeMgr, rowSprite, pillSprite);
        }

        // =========================================================================
        // 3. APPLY CRISP CYAN & AMBER 9-SLICED BORDERS
        // =========================================================================
        // Cyan borders on cards & pills
        AddBorderIfFound(canvas.transform, "Panel_TAC/Card_Permissions", borderCardSprite, BorderCyan);
        AddBorderIfFound(canvas.transform, "Panel_MainMenu/Dropdown_StartPoint", borderPillSprite, BorderCyan);
        AddBorderIfFound(canvas.transform, "Panel_MainMenu/SearchBar_Container/Bar_SearchPill", borderPillSprite, BorderCyan);
        AddBorderIfFound(canvas.transform, "Panel_BottomNavBar", borderPillSprite, BorderCyan);
        AddBorderIfFound(canvas.transform, "Panel_Profile/Card_Account", borderCardSprite, BorderCyan);
        AddBorderIfFound(canvas.transform, "Panel_Profile/Card_Help", borderCardSprite, BorderCyan);
        AddBorderIfFound(canvas.transform, "Panel_MainMenu/Panel_Settings/Card_Preferences", borderCardSprite, BorderCyan);
        AddBorderIfFound(canvas.transform, "Panel_MainMenu/Panel_Settings/Card_System", borderCardSprite, BorderCyan);

        // Carousel cards borders
        Transform carouselContent = canvas.transform.Find("Panel_MainMenu/Section_BlockCarousel/Scroll_Blocks/Viewport/Content");
        if (carouselContent != null)
        {
            for (int i = 0; i < carouselContent.childCount; i++)
            {
                Transform card = carouselContent.GetChild(i);
                Color c = i == 1 ? BorderAmber : BorderCyan;
                AddBorderOverlay(card, borderCardSprite, c);
            }
        }

        // Amber borders on Admin & AR Guide cards
        AddBorderIfFound(canvas.transform, "Panel_Profile/Card_AdminPortal", borderCardSprite, BorderAmber);
        AddBorderIfFound(canvas.transform, "Panel_MainMenu/Panel_Settings/Card_ArGuide", borderCardSprite, BorderAmber);
        AddBorderIfFound(canvas.transform, "Panel_AdminPortal/Group_Login", borderCardSprite, BorderAmber);

        // =========================================================================
        // 4. AUTO-REGISTER THEMED ELEMENTS ON THEMEMANAGER
        // =========================================================================
        PopulateThemeManagerTargets(canvas.transform, themeMgr);

        EditorUtility.SetDirty(canvas.gameObject);
        Debug.Log("[PMJWay] Final Polish applied: Cyan/Amber card borders, Profile Help card, and Dark/Light ThemeManager.");
    }

    private static void AddHelpCardToProfile(Transform profilePanel, Sprite cardSprite, Sprite rowSprite)
    {
        Transform existing = profilePanel.Find("Card_Help");
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing.gameObject);
        }

        GameObject helpCard = CreateUiObject("Card_Help", profilePanel);
        Undo.RegisterCreatedObjectUndo(helpCard, "Create Card_Help");
        Image cardBg = helpCard.AddComponent<Image>();
        cardBg.sprite = cardSprite;
        cardBg.type = Image.Type.Sliced;
        cardBg.color = CardSurface;

        VerticalLayoutGroup cardLayout = helpCard.AddComponent<VerticalLayoutGroup>();
        cardLayout.padding = new RectOffset(28, 28, 24, 24);
        cardLayout.spacing = 16;
        cardLayout.childControlWidth = true;
        cardLayout.childControlHeight = true;
        cardLayout.childForceExpandWidth = true;
        cardLayout.childForceExpandHeight = false;

        // Tappable Header Row
        GameObject headerBtnObj = CreateUiObject("Btn_ToggleHelp", helpCard.transform);
        AddLayoutHeight(headerBtnObj, 82);
        Image headerImg = headerBtnObj.AddComponent<Image>();
        headerImg.color = new Color(0, 0, 0, 0);
        Button helpBtn = headerBtnObj.AddComponent<Button>();
        helpBtn.targetGraphic = headerImg;

        HorizontalLayoutGroup hLayout = headerBtnObj.AddComponent<HorizontalLayoutGroup>();
        hLayout.spacing = 20;
        hLayout.childAlignment = TextAnchor.MiddleLeft;
        hLayout.childControlWidth = true;
        hLayout.childControlHeight = true;
        hLayout.childForceExpandWidth = false;
        hLayout.childForceExpandHeight = false;

        // "?" Badge
        GameObject badge = CreateUiObject("Badge_Help", headerBtnObj.transform);
        LayoutElement bLe = badge.AddComponent<LayoutElement>();
        bLe.minWidth = 68;
        bLe.preferredWidth = 68;
        bLe.minHeight = 68;
        bLe.preferredHeight = 68;
        Image bImg = badge.AddComponent<Image>();
        bImg.sprite = rowSprite;
        bImg.type = Image.Type.Sliced;
        bImg.color = new Color32(0, 229, 255, 45);
        TMP_Text bTxt = CreateTmpText("Text_Q", badge.transform, "?", 32, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Center);
        StretchFull(bTxt.GetComponent<RectTransform>());

        // Title + Subtitle (childForceExpandHeight = false so they stay tightly grouped!)
        GameObject textCol = CreateUiObject("TextCol", headerBtnObj.transform);
        LayoutElement tcLe = textCol.AddComponent<LayoutElement>();
        tcLe.flexibleWidth = 1f;
        tcLe.minHeight = 82;
        tcLe.preferredHeight = 82;
        tcLe.flexibleHeight = 0f;
        VerticalLayoutGroup tcLayout = textCol.AddComponent<VerticalLayoutGroup>();
        tcLayout.spacing = 4;
        tcLayout.childAlignment = TextAnchor.MiddleLeft;
        tcLayout.childControlWidth = true;
        tcLayout.childControlHeight = true;
        tcLayout.childForceExpandWidth = true;
        tcLayout.childForceExpandHeight = false;

        TMP_Text titleTxt = CreateTmpText("Text_HelpTitle", textCol.transform, "Perlukan Bantuan?", 30, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        AddLayoutHeight(titleTxt.gameObject, 40);
        TMP_Text subTxt = CreateTmpText("Text_HelpSubtitle", textCol.transform, "Panduan ringkas AR, GPS & carian", 23, FontStyles.Normal, TextMuted, TextAlignmentOptions.Left);
        AddLayoutHeight(subTxt.gameObject, 32);

        TMP_Text chevron = CreateTmpText("Text_Chevron", headerBtnObj.transform, "v", 26, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Center);
        LayoutElement chLe = chevron.gameObject.AddComponent<LayoutElement>();
        chLe.minWidth = 40;
        chLe.preferredWidth = 40;
        chLe.preferredHeight = 40;

        // Expandable Help Body
        GameObject bodyObj = CreateUiObject("HelpBody_Container", helpCard.transform);
        Image bodyBg = bodyObj.AddComponent<Image>();
        bodyBg.sprite = rowSprite;
        bodyBg.type = Image.Type.Sliced;
        bodyBg.color = RowSurface;

        VerticalLayoutGroup bodyLayout = bodyObj.AddComponent<VerticalLayoutGroup>();
        bodyLayout.padding = new RectOffset(22, 22, 18, 18);
        bodyLayout.childControlWidth = true;
        bodyLayout.childControlHeight = true;
        bodyLayout.childForceExpandWidth = true;
        bodyLayout.childForceExpandHeight = false;

        TMP_Text bodyTxt = CreateTmpText(
            "Text_HelpBody",
            bodyObj.transform,
            "• ARCore: Halakan kamera ke lantai bercorak untuk kunci anak panah 3D.\n• GPS Luar: Tekan butang GPS di sebelah Titik Mula bila di luar bangunan.\n• Carian Pantas: Guna singkatan seperti BK4, DK1, DM, atau tekan MIC untuk suara.",
            22,
            FontStyles.Normal,
            TextMuted,
            TextAlignmentOptions.Left);
        AddLayoutHeight(bodyTxt.gameObject, 170);

        bodyObj.SetActive(false);

        ProfilePanelController profileCtrl = profilePanel.GetComponent<ProfilePanelController>();
        if (profileCtrl != null)
        {
            Undo.RecordObject(profileCtrl, "Wire Card_Help to ProfilePanelController");
            profileCtrl.helpToggleButton = helpBtn;
            profileCtrl.helpTitleText = titleTxt;
            profileCtrl.helpSubtitleText = subTxt;
            profileCtrl.helpBodyContainer = bodyObj;
            profileCtrl.helpBodyText = bodyTxt;
            EditorUtility.SetDirty(profileCtrl);
        }
    }

    private static void AddThemeRowToSettings(Transform settingsPanel, ThemeManager themeMgr, Sprite rowSprite, Sprite pillSprite)
    {
        Transform prefCard = settingsPanel.Find("Card_Preferences");
        if (prefCard == null) return;

        Transform existing = prefCard.Find("Row_Theme");
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing.gameObject);
        }

        GameObject themeRow = CreateUiObject("Row_Theme", prefCard);
        Undo.RegisterCreatedObjectUndo(themeRow, "Create Row_Theme");
        AddLayoutHeight(themeRow, 108);

        Image rowBg = themeRow.AddComponent<Image>();
        rowBg.sprite = rowSprite;
        rowBg.type = Image.Type.Sliced;
        rowBg.color = RowSurface;

        HorizontalLayoutGroup rowLayout = themeRow.AddComponent<HorizontalLayoutGroup>();
        rowLayout.padding = new RectOffset(26, 26, 18, 18);
        rowLayout.spacing = 16;
        rowLayout.childAlignment = TextAnchor.MiddleLeft;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;

        TMP_Text themeStatus = CreateTmpText("Text_ThemeStatus", themeRow.transform, "Tema Aplikasi: Gelap", 27, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        LayoutElement tsLe = themeStatus.gameObject.AddComponent<LayoutElement>();
        tsLe.flexibleWidth = 1f;
        tsLe.preferredHeight = 64;

        GameObject btnObj = CreateUiObject("Btn_ToggleTheme", themeRow.transform);
        LayoutElement btnLe = btnObj.AddComponent<LayoutElement>();
        btnLe.minWidth = 160;
        btnLe.preferredWidth = 160;
        btnLe.minHeight = 64;
        btnLe.preferredHeight = 64;

        Image btnImg = btnObj.AddComponent<Image>();
        btnImg.sprite = pillSprite;
        btnImg.type = Image.Type.Sliced;
        btnImg.color = AccentAmber;

        Button themeBtn = btnObj.AddComponent<Button>();
        themeBtn.targetGraphic = btnImg;
        UnityEventTools.AddPersistentListener(themeBtn.onClick, themeMgr.ToggleTheme);

        TMP_Text btnTxt = CreateTmpText("Text_ThemeBtn", btnObj.transform, "Cerah", 24, FontStyles.Bold, TextDark, TextAlignmentOptions.Center);
        StretchFull(btnTxt.GetComponent<RectTransform>());

        Undo.RecordObject(themeMgr, "Wire Theme controls");
        themeMgr.themeStatusLabel = themeStatus;
        themeMgr.themeToggleButtonLabel = btnTxt;
    }

    private static void PopulateThemeManagerTargets(Transform canvasRoot, ThemeManager themeMgr)
    {
        Undo.RecordObject(themeMgr, "Populate ThemeManager targets");
        themeMgr.pageBackgrounds.Clear();
        themeMgr.cardSurfaces.Clear();
        themeMgr.rowSurfaces.Clear();
        themeMgr.primaryTexts.Clear();
        themeMgr.mutedTexts.Clear();
        themeMgr.accentTexts.Clear();
        themeMgr.brandLogoTexts.Clear();

        string[] themedRoots =
        {
            "Panel_MainMenu",
            "Panel_TAC",
            "Panel_Profile",
            "Panel_AdminPortal",
            "Panel_BottomNavBar"
        };

        foreach (string rootName in themedRoots)
        {
            Transform root = canvasRoot.Find(rootName);
            if (root == null) continue;
            CollectThemedChildren(root, themeMgr);
        }

        EditorUtility.SetDirty(themeMgr);
    }

    private static void CollectThemedChildren(Transform node, ThemeManager themeMgr)
    {
        // Skip brand-protected subtrees that must retain their own contrast in both themes
        string n = node.name;
        if (n == "Card_TodaysTimetable" || n == "Image_BlockPhoto" || n == "Border_Overlay" ||
            n == "Panel_Navigation" || n == "Btn_StartNavigation" || n == "Btn_AcceptTac")
        {
            return;
        }

        Image img = node.GetComponent<Image>();
        if (img != null && img.color.a > 0.9f)
        {
            if (IsColorClose(img.color, DarkBg))
            {
                themeMgr.pageBackgrounds.Add(img);
            }
            else if (IsColorClose(img.color, CardSurface))
            {
                themeMgr.cardSurfaces.Add(img);
            }
            else if (IsColorClose(img.color, RowSurface))
            {
                themeMgr.rowSurfaces.Add(img);
            }
        }

        TMP_Text txt = node.GetComponent<TMP_Text>();
        if (txt != null)
        {
            if (n == "Text_Brand" || n == "Text_BrandLogo")
            {
                themeMgr.brandLogoTexts.Add(txt);
            }
            else if (IsColorClose(txt.color, Color.white))
            {
                themeMgr.primaryTexts.Add(txt);
            }
            else if (IsColorClose(txt.color, TextMuted))
            {
                themeMgr.mutedTexts.Add(txt);
            }
            else if (IsColorClose(txt.color, AccentCyan))
            {
                themeMgr.accentTexts.Add(txt);
            }
        }

        for (int i = 0; i < node.childCount; i++)
        {
            CollectThemedChildren(node.GetChild(i), themeMgr);
        }
    }

    private static bool IsColorClose(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) < 0.04f &&
               Mathf.Abs(a.g - b.g) < 0.04f &&
               Mathf.Abs(a.b - b.b) < 0.04f;
    }

    private static void AddBorderIfFound(Transform root, string path, Sprite borderSprite, Color borderColor)
    {
        Transform target = root.Find(path);
        if (target != null)
        {
            AddBorderOverlay(target, borderSprite, borderColor);
        }
    }

    private static void AddBorderOverlay(Transform parent, Sprite borderSprite, Color borderColor)
    {
        Transform existing = parent.Find("Border_Overlay");
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing.gameObject);
        }

        GameObject overlay = CreateUiObject("Border_Overlay", parent);
        Undo.RegisterCreatedObjectUndo(overlay, "Add Border_Overlay");
        StretchFull(overlay.GetComponent<RectTransform>());

        // Crucial: ignoreLayout = true so it never shifts Vertical/HorizontalLayoutGroup children!
        LayoutElement le = overlay.AddComponent<LayoutElement>();
        le.ignoreLayout = true;

        Image img = overlay.AddComponent<Image>();
        img.sprite = borderSprite;
        img.type = Image.Type.Sliced;
        img.color = borderColor;
        img.raycastTarget = false;

        overlay.transform.SetAsLastSibling();
    }

    private static GameObject CreateUiObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static TMP_Text CreateTmpText(string name, Transform parent, string content, float fontSize, FontStyles style, Color color, TextAlignmentOptions alignment)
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

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void AddLayoutHeight(GameObject go, float height)
    {
        LayoutElement le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        le.minHeight = height;
        le.preferredHeight = height;
    }
}
#endif
