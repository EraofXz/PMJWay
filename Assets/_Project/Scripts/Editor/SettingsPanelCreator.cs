#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click Unity Editor tool that upgrades Panel_Settings inside Panel_MainMenu
/// to the PMJWay Material 3 design system (Voice Guidance toggle, Language BM/EN switch,
/// AR Guide card, TAC review button, Admin Portal link, and Version footer) and wires
/// SettingsManager & BottomNavBarController automatically.
/// </summary>
public static class SettingsPanelCreator
{
    private static readonly Color BgNavy = new Color32(11, 25, 44, 255);        // #0B192C
    private static readonly Color CardSurface = new Color32(19, 38, 66, 255);   // #132642
    private static readonly Color RowSurface = new Color32(27, 50, 82, 255);    // #1B3252
    private static readonly Color AccentCyan = new Color32(0, 229, 255, 255);   // #00E5FF
    private static readonly Color AccentAmber = new Color32(245, 158, 11, 255); // #F59E0B
    private static readonly Color TextDark = new Color32(11, 25, 44, 255);
    private static readonly Color TextMuted = new Color32(148, 163, 184, 255);

    [MenuItem("PMJWay/UI/Upgrade Settings Panel (Material 3)")]
    public static void UpgradeSettingsPanel()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Settings Builder",
                "Sila hentikan Play Mode dahulu supaya perubahan kekal disimpan.",
                "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("PMJWay Settings Builder", "Tiada Canvas dijumpai dalam scene ini.", "OK");
            return;
        }

        Transform mainMenu = canvas.transform.Find("Panel_MainMenu");
        if (mainMenu == null)
        {
            EditorUtility.DisplayDialog("PMJWay Settings Builder", "Panel_MainMenu tidak dijumpai.", "OK");
            return;
        }

        SettingsManager settingsMgr = Object.FindAnyObjectByType<SettingsManager>();

        // Preserve SettingsManager if it happened to live on the old Panel_Settings
        Transform oldPanel = mainMenu.Find("Panel_Settings");
        if (oldPanel != null)
        {
            if (oldPanel.GetComponent<SettingsManager>() != null)
            {
                // Move SettingsManager safely onto Canvas before rebuilding Panel_Settings
                SettingsManager newMgr = canvas.GetComponent<SettingsManager>();
                if (newMgr == null)
                {
                    newMgr = Undo.AddComponent<SettingsManager>(canvas.gameObject);
                    newMgr.adminPortalPanel = settingsMgr.adminPortalPanel;
                    newMgr.startNavigationButtonLabel = settingsMgr.startNavigationButtonLabel;
                    newMgr.stopNavigationButtonLabel = settingsMgr.stopNavigationButtonLabel;
                }
                settingsMgr = newMgr;
            }
            Undo.DestroyObjectImmediate(oldPanel.gameObject);
        }

        if (settingsMgr == null)
        {
            settingsMgr = Undo.AddComponent<SettingsManager>(canvas.gameObject);
        }

        Sprite cardSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_28", 128, 28);
        Sprite rowSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_20", 128, 20);
        Sprite badgeSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_16", 96, 16);
        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);

        // Root Panel_Settings (full-screen dark overlay)
        GameObject panel = CreateUiObject("Panel_Settings", mainMenu);
        Undo.RegisterCreatedObjectUndo(panel, "Create Material 3 Panel_Settings");
        StretchFull(panel.GetComponent<RectTransform>());
        Image bg = panel.AddComponent<Image>();
        bg.color = BgNavy;

        VerticalLayoutGroup rootLayout = panel.AddComponent<VerticalLayoutGroup>();
        rootLayout.padding = new RectOffset(56, 56, 76, 64);
        rootLayout.spacing = 28;
        rootLayout.childControlWidth = true;
        rootLayout.childControlHeight = true;
        rootLayout.childForceExpandWidth = true;
        rootLayout.childForceExpandHeight = false;

        // 1. Header Row ("TETAPAN" + "Tutup" pill)
        GameObject header = CreateUiObject("Row_Header", panel.transform);
        AddLayoutHeight(header, 84);
        HorizontalLayoutGroup headerLayout = header.AddComponent<HorizontalLayoutGroup>();
        headerLayout.spacing = 16;
        headerLayout.childAlignment = TextAnchor.MiddleLeft;
        headerLayout.childControlWidth = true;
        headerLayout.childControlHeight = true;
        headerLayout.childForceExpandWidth = false;
        headerLayout.childForceExpandHeight = false;

        TMP_Text titleTxt = CreateTmpText("Text_SettingsTitle", header.transform, "TETAPAN", 44, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        LayoutElement titleLe = titleTxt.gameObject.AddComponent<LayoutElement>();
        titleLe.flexibleWidth = 1f;
        titleLe.preferredHeight = 68;

        Button closeBtn = CreatePillButton(header.transform, "Btn_CloseSettings", "Tutup", RowSurface, Color.white, pillSprite, 160, 68);
        UnityEventTools.AddPersistentListener(closeBtn.onClick, settingsMgr.CloseSettings);

        // 2. Preferences Card (Voice Guidance + Language)
        GameObject prefCard = CreateCard("Card_Preferences", panel.transform, cardSprite);

        TMP_Text prefHeading = CreateTmpText("Text_PrefHeading", prefCard.transform, "Pilihan Navigasi & Bahasa", 24, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Left);
        AddLayoutHeight(prefHeading.gameObject, 34);

        // Row A: Voice Guidance Toggle
        GameObject voiceRow = CreateUiObject("Row_Voice", prefCard.transform);
        AddLayoutHeight(voiceRow, 108);
        Image voiceRowImg = voiceRow.AddComponent<Image>();
        voiceRowImg.sprite = rowSprite;
        voiceRowImg.type = Image.Type.Sliced;
        voiceRowImg.color = RowSurface;

        HorizontalLayoutGroup voiceLayout = voiceRow.AddComponent<HorizontalLayoutGroup>();
        voiceLayout.padding = new RectOffset(26, 26, 18, 18);
        voiceLayout.spacing = 16;
        voiceLayout.childAlignment = TextAnchor.MiddleLeft;
        voiceLayout.childControlWidth = true;
        voiceLayout.childControlHeight = true;
        voiceLayout.childForceExpandWidth = false;
        voiceLayout.childForceExpandHeight = false;

        TMP_Text voiceStatusTxt = CreateTmpText("Text_VoiceStatus", voiceRow.transform, "Panduan Suara: AKTIF", 27, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        LayoutElement vsLe = voiceStatusTxt.gameObject.AddComponent<LayoutElement>();
        vsLe.flexibleWidth = 1f;
        vsLe.preferredHeight = 64;

        GameObject toggleObj = CreateUiObject("Toggle_Voice", voiceRow.transform);
        LayoutElement tgLe = toggleObj.AddComponent<LayoutElement>();
        tgLe.minWidth = 64;
        tgLe.preferredWidth = 64;
        tgLe.minHeight = 64;
        tgLe.preferredHeight = 64;
        Toggle voiceToggle = toggleObj.AddComponent<Toggle>();
        voiceToggle.isOn = true;

        Image tgBg = toggleObj.AddComponent<Image>();
        tgBg.sprite = badgeSprite;
        tgBg.type = Image.Type.Sliced;
        tgBg.color = CardSurface;

        GameObject checkObj = CreateUiObject("Checkmark", toggleObj.transform);
        StretchFull(checkObj.GetComponent<RectTransform>(), 10f);
        Image checkImg = checkObj.AddComponent<Image>();
        checkImg.sprite = badgeSprite;
        checkImg.type = Image.Type.Sliced;
        checkImg.color = AccentCyan;

        voiceToggle.targetGraphic = tgBg;
        voiceToggle.graphic = checkImg;

        // Row B: Language Toggle (BM / EN)
        GameObject langRow = CreateUiObject("Row_Language", prefCard.transform);
        AddLayoutHeight(langRow, 108);
        Image langRowImg = langRow.AddComponent<Image>();
        langRowImg.sprite = rowSprite;
        langRowImg.type = Image.Type.Sliced;
        langRowImg.color = RowSurface;

        HorizontalLayoutGroup langLayout = langRow.AddComponent<HorizontalLayoutGroup>();
        langLayout.padding = new RectOffset(26, 26, 18, 18);
        langLayout.spacing = 16;
        langLayout.childAlignment = TextAnchor.MiddleLeft;
        langLayout.childControlWidth = true;
        langLayout.childControlHeight = true;
        langLayout.childForceExpandWidth = false;
        langLayout.childForceExpandHeight = false;

        TMP_Text langStatusTxt = CreateTmpText("Text_LanguageStatus", langRow.transform, "Bahasa: Bahasa Melayu", 27, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        LayoutElement lsLe = langStatusTxt.gameObject.AddComponent<LayoutElement>();
        lsLe.flexibleWidth = 1f;
        lsLe.preferredHeight = 64;

        Button langBtn = CreatePillButton(langRow.transform, "Btn_ToggleLanguage", "BM / EN", AccentCyan, TextDark, pillSprite, 160, 64);
        UnityEventTools.AddPersistentListener(langBtn.onClick, settingsMgr.ToggleLanguage);

        // 3. AR Calibration Tip Card
        GameObject tipCard = CreateCard("Card_ArGuide", panel.transform, cardSprite);
        TMP_Text tipHeading = CreateTmpText("Text_TipHeading", tipCard.transform, "Panduan Kestabilan AR", 24, FontStyles.Bold, AccentAmber, TextAlignmentOptions.Left);
        AddLayoutHeight(tipHeading.gameObject, 34);

        TMP_Text arGuideTxt = CreateTmpText(
            "Text_ArGuide",
            tipCard.transform,
            "Tip: Halakan kamera ke lantai bercorak untuk kunci AR. Tekan Reset AR jika anak panah tersasar.",
            24,
            FontStyles.Normal,
            TextMuted,
            TextAlignmentOptions.Left);
        AddLayoutHeight(arGuideTxt.gameObject, 96);

        // 4. Privacy & Admin Card
        GameObject sysCard = CreateCard("Card_System", panel.transform, cardSprite);
        TMP_Text sysHeading = CreateTmpText("Text_SysHeading", sysCard.transform, "Privasi & Pentadbiran", 24, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Left);
        AddLayoutHeight(sysHeading.gameObject, 34);

        Button tacBtn = CreateFullWidthPillButton(sysCard.transform, "Btn_ViewTac", "Semak Terma & Kebenaran (TAC)", RowSurface, Color.white, pillSprite, 86);
        TacConsentController tacCtrl = Object.FindAnyObjectByType<TacConsentController>();
        if (tacCtrl != null)
        {
            UnityEventTools.AddPersistentListener(tacBtn.onClick, settingsMgr.CloseSettings);
            UnityEventTools.AddPersistentListener(tacBtn.onClick, tacCtrl.ShowTacPanel);
        }

        Button adminBtn = CreateFullWidthPillButton(sysCard.transform, "Btn_OpenAdmin", "Buka Portal Admin PMJWay", RowSurface, AccentAmber, pillSprite, 86);
        UnityEventTools.AddPersistentListener(adminBtn.onClick, settingsMgr.OpenAdminPortal);

        // Flexible spacer + Version Footer
        GameObject spacer = CreateUiObject("Spacer", panel.transform);
        spacer.AddComponent<LayoutElement>().flexibleHeight = 1f;

        TMP_Text versionTxt = CreateTmpText("Text_Version", panel.transform, $"PMJWay {Application.version}", 24, FontStyles.Bold, TextMuted, TextAlignmentOptions.Center);
        AddLayoutHeight(versionTxt.gameObject, 40);

        // Wire SettingsManager references
        Undo.RecordObject(settingsMgr, "Wire Material 3 Panel_Settings to SettingsManager");
        settingsMgr.settingsPanel = panel;
        settingsMgr.voiceToggle = voiceToggle;
        settingsMgr.voiceStatusLabel = voiceStatusTxt;
        settingsMgr.languageStatusLabel = langStatusTxt;
        settingsMgr.settingsTitleLabel = titleTxt;
        settingsMgr.arGuideLabel = arGuideTxt;
        settingsMgr.versionText = versionTxt;
        settingsMgr.closeSettingsButtonLabel = closeBtn.GetComponentInChildren<TMP_Text>();
        settingsMgr.preferencesHeadingLabel = prefHeading;
        settingsMgr.arTipHeadingLabel = tipHeading;
        settingsMgr.systemHeadingLabel = sysHeading;
        settingsMgr.viewTacButtonLabel = tacBtn.GetComponentInChildren<TMP_Text>();
        settingsMgr.openAdminButtonLabel = adminBtn.GetComponentInChildren<TMP_Text>();
        EditorUtility.SetDirty(settingsMgr);

        // Update TopBar Gear button to point to SettingsManager.OpenSettings
        Transform topBar = mainMenu.Find("TopBar_Header");
        if (topBar != null)
        {
            Button gearBtn = topBar.Find("Btn_SettingsIcon")?.GetComponent<Button>();
            if (gearBtn != null)
            {
                while (gearBtn.onClick.GetPersistentEventCount() > 0)
                {
                    UnityEventTools.RemovePersistentListener(gearBtn.onClick, 0);
                }
                UnityEventTools.AddPersistentListener(gearBtn.onClick, settingsMgr.OpenSettings);
                EditorUtility.SetDirty(gearBtn);
            }
        }

        // Update BottomNavBarController.settingsPanel so bottom nav hides when Settings opens
        BottomNavBarController navCtrl = canvas.GetComponent<BottomNavBarController>();
        if (navCtrl != null)
        {
            Undo.RecordObject(navCtrl, "Update BottomNavBarController.settingsPanel");
            navCtrl.settingsPanel = panel;
            EditorUtility.SetDirty(navCtrl);
        }

        panel.transform.SetAsLastSibling();
        panel.SetActive(false);

        Selection.activeGameObject = panel;
        EditorUtility.SetDirty(panel);

        Debug.Log("[PMJWay] Material 3 Panel_Settings created and wired to SettingsManager.");
    }

    private static GameObject CreateCard(string name, Transform parent, Sprite cardSprite)
    {
        GameObject card = CreateUiObject(name, parent);
        Image bg = card.AddComponent<Image>();
        bg.sprite = cardSprite;
        bg.type = Image.Type.Sliced;
        bg.color = CardSurface;
        VerticalLayoutGroup layout = card.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(28, 28, 26, 26);
        layout.spacing = 18;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        return card;
    }

    private static Button CreatePillButton(Transform parent, string name, string label, Color bgColor, Color textColor, Sprite pillSprite, float width, float height)
    {
        GameObject obj = CreateUiObject(name, parent);
        LayoutElement le = obj.AddComponent<LayoutElement>();
        le.minWidth = width;
        le.preferredWidth = width;
        le.minHeight = height;
        le.preferredHeight = height;
        Image bg = obj.AddComponent<Image>();
        bg.sprite = pillSprite;
        bg.type = Image.Type.Sliced;
        bg.color = bgColor;
        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = bg;
        TMP_Text txt = CreateTmpText("Text", obj.transform, label, 24, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
        StretchFull(txt.GetComponent<RectTransform>());
        return btn;
    }

    private static Button CreateFullWidthPillButton(Transform parent, string name, string label, Color bgColor, Color textColor, Sprite pillSprite, float height)
    {
        GameObject obj = CreateUiObject(name, parent);
        AddLayoutHeight(obj, height);
        Image bg = obj.AddComponent<Image>();
        bg.sprite = pillSprite;
        bg.type = Image.Type.Sliced;
        bg.color = bgColor;
        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = bg;
        TMP_Text txt = CreateTmpText("Text", obj.transform, label, 25, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
        StretchFull(txt.GetComponent<RectTransform>());
        return btn;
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

    private static void StretchFull(RectTransform rt, float inset = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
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
