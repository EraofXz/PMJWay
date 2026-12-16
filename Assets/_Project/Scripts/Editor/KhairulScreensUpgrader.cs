#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click Unity Editor tool that upgrades screens 03 (Arrival & 5-Star Rating),
/// 04 (Profile & Admin Portal), and 05 (Settings) to match Khairul's Material 3 UI design
/// with crisp vector icons, PMJWay_AppIcon brand headers, Cyan/Amber 9-sliced borders,
/// and generous touch-friendly margins.
/// </summary>
public static class KhairulScreensUpgrader
{
    private static readonly Color BgNavy = new Color32(11, 25, 44, 255);        // #0B192C
    private static readonly Color CardSurface = new Color32(19, 38, 66, 255);   // #132642
    private static readonly Color RowSurface = new Color32(27, 50, 82, 255);    // #1B3252
    private static readonly Color AccentCyan = new Color32(0, 229, 255, 255);   // #00E5FF
    private static readonly Color AccentAmber = new Color32(245, 158, 11, 255); // #F59E0B
    private static readonly Color BorderCyan = new Color32(0, 229, 255, 100);
    private static readonly Color BorderAmber = new Color32(245, 158, 11, 130);
    private static readonly Color TextDark = new Color32(11, 25, 44, 255);
    private static readonly Color TextMuted = new Color32(148, 163, 184, 255);

    [MenuItem("PMJWay/UI/Upgrade Arrival, Profile & Settings (Khairul Style)")]
    public static void UpgradeAllThreeScreens()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Screen Upgrader",
                "Sila hentikan Play Mode dahulu supaya perubahan kekal disimpan.",
                "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("PMJWay Screen Upgrader", "Tiada Canvas dijumpai dalam scene ini.", "OK");
            return;
        }

        Sprite cardSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_28", 128, 28);
        Sprite rowSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_20", 128, 20);
        Sprite badgeSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_16", 96, 16);
        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);
        Sprite borderCardSprite = RoundedUiSpriteUtility.GetOrCreateRoundedBorderSprite("UI_Border_28", 128, 28, 3f);
        Sprite borderPillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedBorderSprite("UI_Border_Pill_56", 128, 56, 3f);

        Sprite pinIcon = RoundedUiSpriteUtility.GetOrCreateIconSprite("Pin");
        Sprite starIcon = RoundedUiSpriteUtility.GetOrCreateIconSprite("Star");
        Sprite profileIcon = RoundedUiSpriteUtility.GetOrCreateIconSprite("Profile");
        Sprite micIcon = RoundedUiSpriteUtility.GetOrCreateIconSprite("Mic");
        Sprite gpsIcon = RoundedUiSpriteUtility.GetOrCreateIconSprite("Gps");
        Sprite gearIcon = RoundedUiSpriteUtility.GetOrCreateGearIconSprite();
        Sprite appIcon = LoadAppIconSprite("Assets/_Project/UI/PMJWay_AppIcon.jpg");

        // 1. Upgrade 03 — Arrival & 5-Star Rating
        UpgradeArrivalScreen(canvas, cardSprite, pillSprite, borderCardSprite, borderPillSprite, pinIcon, starIcon);

        // 2. Polish 04 — Profile & Admin Portal (Khairul header, subtitle, crisp icons & borders)
        PolishProfileScreen(canvas, rowSprite, borderPillSprite, appIcon, pinIcon, profileIcon);

        // 3. Polish 05 — Settings (Khairul header, eyebrow, scrollable cards, row icons)
        PolishSettingsScreen(canvas, rowSprite, badgeSprite, appIcon, pinIcon, micIcon, gpsIcon, gearIcon);

        // 4. Re-run Final Polish Theme registration cleanly if ThemeManager exists
        ThemeManager themeMgr = canvas.GetComponent<ThemeManager>();
        if (themeMgr != null)
        {
            FinalUiPolishCreator.ApplyFinalPolish();
        }

        EditorUtility.SetDirty(canvas.gameObject);
        Debug.Log("[PMJWay] Screens 03 (Arrival), 04 (Profile), and 05 (Settings) upgraded to Khairul Material 3 style!");
    }

    // =========================================================================
    // 03 — ARRIVAL & 5-STAR RATING (Panel_Arrival)
    // =========================================================================
    private static void UpgradeArrivalScreen(
        Canvas canvas,
        Sprite cardSprite,
        Sprite pillSprite,
        Sprite borderCardSprite,
        Sprite borderPillSprite,
        Sprite pinIcon,
        Sprite starIcon)
    {
        Transform arrivalTf = canvas.transform.Find("Panel_Arrival");
        if (arrivalTf == null)
        {
            GameObject created = CreateUiObject("Panel_Arrival", canvas.transform);
            Undo.RegisterCreatedObjectUndo(created, "Create Panel_Arrival");
            arrivalTf = created.transform;
        }

        // Preserve ArrivalFeedbackController if it was attached to Panel_Arrival
        ArrivalFeedbackController feedbackCtrl = Object.FindAnyObjectByType<ArrivalFeedbackController>(FindObjectsInactive.Include);
        if (feedbackCtrl == null)
        {
            feedbackCtrl = Undo.AddComponent<ArrivalFeedbackController>(canvas.gameObject);
        }

        StretchFull(arrivalTf.GetComponent<RectTransform>());
        Image rootBg = arrivalTf.GetComponent<Image>();
        if (rootBg == null) rootBg = arrivalTf.gameObject.AddComponent<Image>();
        rootBg.sprite = null;
        rootBg.type = Image.Type.Simple;
        rootBg.color = BgNavy;

        // Clear old basic children
        for (int i = arrivalTf.childCount - 1; i >= 0; i--)
        {
            Undo.DestroyObjectImmediate(arrivalTf.GetChild(i).gameObject);
        }

        // Center Wrapper
        GameObject card = CreateUiObject("Card_Arrival", arrivalTf);
        Undo.RegisterCreatedObjectUndo(card, "Create Card_Arrival");
        RectTransform cRt = card.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0f, 0.5f);
        cRt.anchorMax = new Vector2(1f, 0.5f);
        cRt.pivot = new Vector2(0.5f, 0.5f);
        cRt.anchoredPosition = Vector2.zero;
        cRt.sizeDelta = new Vector2(-112f, 1080f);

        Image cardBg = card.AddComponent<Image>();
        cardBg.sprite = cardSprite;
        cardBg.type = Image.Type.Sliced;
        cardBg.color = CardSurface;
        AddBorderOverlay(card.transform, borderCardSprite, BorderCyan);

        VerticalLayoutGroup cardLayout = card.AddComponent<VerticalLayoutGroup>();
        cardLayout.padding = new RectOffset(44, 44, 48, 48);
        cardLayout.spacing = 26;
        cardLayout.childAlignment = TextAnchor.UpperCenter;
        cardLayout.childControlWidth = true;
        cardLayout.childControlHeight = true;
        cardLayout.childForceExpandWidth = true;
        cardLayout.childForceExpandHeight = false;

        // Top "TIBA" Pill Badge
        GameObject tibaRow = CreateUiObject("Row_TibaBadge", card.transform);
        AddLayoutHeight(tibaRow, 58);
        HorizontalLayoutGroup trLayout = tibaRow.AddComponent<HorizontalLayoutGroup>();
        trLayout.childAlignment = TextAnchor.MiddleCenter;
        trLayout.childControlWidth = true;
        trLayout.childControlHeight = true;
        trLayout.childForceExpandWidth = false;
        trLayout.childForceExpandHeight = false;

        GameObject tibaPill = CreateUiObject("Pill_Tiba", tibaRow.transform);
        LayoutElement tpLe = tibaPill.AddComponent<LayoutElement>();
        tpLe.minWidth = 170;
        tpLe.preferredWidth = 170;
        tpLe.minHeight = 54;
        tpLe.preferredHeight = 54;
        Image tpBg = tibaPill.AddComponent<Image>();
        tpBg.sprite = pillSprite;
        tpBg.type = Image.Type.Sliced;
        tpBg.color = new Color32(0, 229, 255, 35);
        AddBorderOverlay(tibaPill.transform, borderPillSprite, BorderCyan);
        TMP_Text tibaTxt = CreateTmpText("Text_Tiba", tibaPill.transform, "TIBA", 24, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Center);
        StretchFull(tibaTxt.GetComponent<RectTransform>());

        // Big Glowing Cyan Pin Circle
        GameObject pinRow = CreateUiObject("Row_PinIcon", card.transform);
        AddLayoutHeight(pinRow, 152);
        HorizontalLayoutGroup prLayout = pinRow.AddComponent<HorizontalLayoutGroup>();
        prLayout.childAlignment = TextAnchor.MiddleCenter;
        prLayout.childControlWidth = true;
        prLayout.childControlHeight = true;
        prLayout.childForceExpandWidth = false;
        prLayout.childForceExpandHeight = false;

        GameObject pinCircle = CreateUiObject("Circle_ArrivalPin", pinRow.transform);
        LayoutElement pcLe = pinCircle.AddComponent<LayoutElement>();
        pcLe.minWidth = 144;
        pcLe.preferredWidth = 144;
        pcLe.minHeight = 144;
        pcLe.preferredHeight = 144;
        Image pcBg = pinCircle.AddComponent<Image>();
        pcBg.sprite = pillSprite;
        pcBg.type = Image.Type.Sliced;
        pcBg.color = AccentCyan;

        GameObject pinImgObj = CreateUiObject("Img_Pin", pinCircle.transform);
        RectTransform piRt = pinImgObj.GetComponent<RectTransform>();
        piRt.anchorMin = new Vector2(0.5f, 0.5f);
        piRt.anchorMax = new Vector2(0.5f, 0.5f);
        piRt.sizeDelta = new Vector2(76f, 76f);
        Image piImg = pinImgObj.AddComponent<Image>();
        piImg.sprite = pinIcon;
        piImg.color = TextDark;
        piImg.preserveAspect = true;
        piImg.raycastTarget = false;

        // Title & Destination
        TMP_Text titleTxt = CreateTmpText("Text_ArrivalTitle", card.transform, "Anda Telah Tiba!", 48, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        AddLayoutHeight(titleTxt.gameObject, 64);

        TMP_Text destTxt = CreateTmpText("Text_ArrivalDest", card.transform, "Makmal JTMK 1", 28, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Center);
        AddLayoutHeight(destTxt.gameObject, 44);

        // Rating Prompt
        TMP_Text promptTxt = CreateTmpText("Text_RatingPrompt", card.transform, "Bagaimana ketepatan laluan ini?", 25, FontStyles.Normal, TextMuted, TextAlignmentOptions.Center);
        AddLayoutHeight(promptTxt.gameObject, 52);

        // 5 Circular Amber Star Rating Buttons (1..5)
        GameObject starsRow = CreateUiObject("Row_Stars", card.transform);
        AddLayoutHeight(starsRow, 114);
        HorizontalLayoutGroup starsLayout = starsRow.AddComponent<HorizontalLayoutGroup>();
        starsLayout.spacing = 22;
        starsLayout.childAlignment = TextAnchor.MiddleCenter;
        starsLayout.childControlWidth = true;
        starsLayout.childControlHeight = true;
        starsLayout.childForceExpandWidth = false;
        starsLayout.childForceExpandHeight = false;

        Image[] starImages = new Image[5];
        for (int i = 0; i < 5; i++)
        {
            int ratingValue = i + 1;
            GameObject starObj = CreateUiObject($"Btn_Star{ratingValue}", starsRow.transform);
            LayoutElement sLe = starObj.AddComponent<LayoutElement>();
            sLe.minWidth = 104;
            sLe.preferredWidth = 104;
            sLe.minHeight = 104;
            sLe.preferredHeight = 104;

            Image sImg = starObj.AddComponent<Image>();
            sImg.sprite = pillSprite;
            sImg.type = Image.Type.Sliced;
            sImg.color = AccentAmber;
            starImages[i] = sImg;

            Button sBtn = starObj.AddComponent<Button>();
            sBtn.targetGraphic = sImg;
            UnityEventTools.AddIntPersistentListener(sBtn.onClick, feedbackCtrl.SelectRating, ratingValue);

            ReplaceIconChild(starObj.transform, "Img_Star", starIcon, TextDark, 56f);
        }

        // Submit Feedback CTA (Amber Pill)
        GameObject submitObj = CreateUiObject("Btn_SubmitFeedback", card.transform);
        AddLayoutHeight(submitObj, 108);
        Image subImg = submitObj.AddComponent<Image>();
        subImg.sprite = pillSprite;
        subImg.type = Image.Type.Sliced;
        subImg.color = AccentAmber;
        Button submitBtn = submitObj.AddComponent<Button>();
        submitBtn.targetGraphic = subImg;
        UnityEventTools.AddPersistentListener(submitBtn.onClick, feedbackCtrl.SubmitFeedback);
        TMP_Text submitTxt = CreateTmpText("Text_Submit", submitObj.transform, "HANTAR MAKLUM BALAS", 29, FontStyles.Bold, TextDark, TextAlignmentOptions.Center);
        StretchFull(submitTxt.GetComponent<RectTransform>());

        // Back Home Button (Dark Pill with Cyan Border)
        GameObject backObj = CreateUiObject("Btn_BackHome", card.transform);
        AddLayoutHeight(backObj, 98);
        Image backImg = backObj.AddComponent<Image>();
        backImg.sprite = pillSprite;
        backImg.type = Image.Type.Sliced;
        backImg.color = RowSurface;
        AddBorderOverlay(backObj.transform, borderPillSprite, BorderCyan);
        Button backBtn = backObj.AddComponent<Button>();
        backBtn.targetGraphic = backImg;
        UnityEventTools.AddPersistentListener(backBtn.onClick, feedbackCtrl.ReturnToMainMenu);
        TMP_Text backTxt = CreateTmpText("Text_BackHome", backObj.transform, "KEMBALI KE LAMAN UTAMA", 26, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        StretchFull(backTxt.GetComponent<RectTransform>());

        // Wire ArrivalFeedbackController
        Undo.RecordObject(feedbackCtrl, "Wire Material 3 Panel_Arrival");
        feedbackCtrl.arrivalPanel = arrivalTf.gameObject;
        feedbackCtrl.titleText = titleTxt;
        feedbackCtrl.destinationNameText = destTxt;
        feedbackCtrl.promptStatusText = promptTxt;
        feedbackCtrl.starImages = starImages;
        feedbackCtrl.submitButton = submitBtn;
        feedbackCtrl.submitButtonLabel = submitTxt;
        feedbackCtrl.backHomeButtonLabel = backTxt;
        feedbackCtrl.navigationUI = Object.FindAnyObjectByType<NavigationUIController>();
        EditorUtility.SetDirty(feedbackCtrl);

        NavigationUIController navUI = Object.FindAnyObjectByType<NavigationUIController>();
        if (navUI != null)
        {
            Undo.RecordObject(navUI, "Wire arrivalFeedback");
            navUI.arrivalFeedback = feedbackCtrl;
            EditorUtility.SetDirty(navUI);
        }

        BottomNavBarController navCtrl = canvas.GetComponent<BottomNavBarController>();
        if (navCtrl != null)
        {
            Undo.RecordObject(navCtrl, "Wire arrivalPanel");
            navCtrl.arrivalPanel = arrivalTf.gameObject;
            EditorUtility.SetDirty(navCtrl);
        }

        arrivalTf.gameObject.SetActive(false);
    }

    // =========================================================================
    // 04 — PROFILE & ADMIN PORTAL (Panel_Profile)
    // =========================================================================
    private static void PolishProfileScreen(
        Canvas canvas,
        Sprite rowSprite,
        Sprite borderPillSprite,
        Sprite appIcon,
        Sprite pinIcon,
        Sprite profileIcon)
    {
        Transform profilePanel = canvas.transform.Find("Panel_Profile");
        if (profilePanel == null) return;

        // Add Khairul Brand Header row at the very top of Panel_Profile
        Transform existingHeader = profilePanel.Find("Row_ProfileBrand");
        if (existingHeader != null) Undo.DestroyObjectImmediate(existingHeader.gameObject);

        GameObject brandRow = CreateBrandHeaderRow(profilePanel, "Row_ProfileBrand", appIcon, pinIcon, rowSprite);
        brandRow.transform.SetAsFirstSibling();

        // Add subtitle right below Text_ProfileTitle
        Transform existingSub = profilePanel.Find("Text_ProfileSub");
        if (existingSub != null) Undo.DestroyObjectImmediate(existingSub.gameObject);
        TMP_Text profSub = CreateTmpText("Text_ProfileSub", profilePanel, "Urus maklumat akaun dan akses anda.", 28, FontStyles.Normal, TextMuted, TextAlignmentOptions.Left);
        AddLayoutHeight(profSub.gameObject, 40);
        Transform titleTf = profilePanel.Find("Text_ProfileTitle");
        if (titleTf != null)
        {
            profSub.transform.SetSiblingIndex(titleTf.GetSiblingIndex() + 1);
        }

        // Fix NameCol vertical gap inside Card_Account (childForceExpandHeight = false!)
        Transform rowUser = profilePanel.Find("Card_Account/Row_User");
        if (rowUser != null)
        {
            AddLayoutHeight(rowUser.gameObject, 124);
            Transform nameCol = rowUser.Find("NameCol");
            if (nameCol != null)
            {
                AddLayoutHeight(nameCol.gameObject, 112);
                VerticalLayoutGroup ncLayout = nameCol.GetComponent<VerticalLayoutGroup>();
                if (ncLayout != null)
                {
                    ncLayout.spacing = 6;
                    ncLayout.childAlignment = TextAnchor.MiddleLeft;
                    ncLayout.childControlWidth = true;
                    ncLayout.childControlHeight = true;
                    ncLayout.childForceExpandWidth = true;
                    ncLayout.childForceExpandHeight = false;
                }
            }
        }

        // Fix TextCol vertical gap inside Card_Help (childForceExpandHeight = false!)
        Transform helpBtn = profilePanel.Find("Card_Help/Btn_ToggleHelp");
        if (helpBtn != null)
        {
            AddLayoutHeight(helpBtn.gameObject, 96);
            Transform textCol = helpBtn.Find("TextCol");
            if (textCol != null)
            {
                AddLayoutHeight(textCol.gameObject, 88);
                VerticalLayoutGroup tcLayout = textCol.GetComponent<VerticalLayoutGroup>();
                if (tcLayout != null)
                {
                    tcLayout.spacing = 6;
                    tcLayout.childAlignment = TextAnchor.MiddleLeft;
                    tcLayout.childControlWidth = true;
                    tcLayout.childControlHeight = true;
                    tcLayout.childForceExpandWidth = true;
                    tcLayout.childForceExpandHeight = false;
                }
            }
        }

        ProfilePanelController profCtrl = profilePanel.GetComponent<ProfilePanelController>();
        if (profCtrl != null)
        {
            Undo.RecordObject(profCtrl, "Wire screenSubtitleText");
            profCtrl.screenSubtitleText = profSub;
            EditorUtility.SetDirty(profCtrl);
        }

        // Replace "PMJ" text inside Avatar_Circle with crisp Profile vector icon
        Transform avatarCircle = profilePanel.Find("Card_Account/Row_User/Avatar_Circle");
        if (avatarCircle != null)
        {
            TMP_Text avTxt = avatarCircle.Find("Text_Avatar")?.GetComponent<TMP_Text>();
            if (avTxt != null) avTxt.text = string.Empty;
            ReplaceIconChild(avatarCircle, "Img_ProfileIcon", profileIcon, AccentCyan, 54f);
            AddBorderOverlay(avatarCircle, borderPillSprite, BorderCyan);
        }

        // Add crisp borders to Daftar Akaun & Buka Portal Admin buttons
        Transform regBtn = profilePanel.Find("Card_Account/Row_GuestButtons/Btn_OpenRegister");
        if (regBtn != null) AddBorderOverlay(regBtn, borderPillSprite, BorderCyan);

        Transform adminBtn = profilePanel.Find("Card_AdminPortal/Btn_OpenAdminPortal");
        if (adminBtn != null) AddBorderOverlay(adminBtn, borderPillSprite, BorderAmber);
    }

    // =========================================================================
    // 05 — SETTINGS (Panel_Settings)
    // =========================================================================
    private static void PolishSettingsScreen(
        Canvas canvas,
        Sprite rowSprite,
        Sprite badgeSprite,
        Sprite appIcon,
        Sprite pinIcon,
        Sprite micIcon,
        Sprite gpsIcon,
        Sprite gearIcon)
    {
        Transform mainMenu = canvas.transform.Find("Panel_MainMenu");
        Transform settingsPanel = mainMenu != null ? mainMenu.Find("Panel_Settings") : null;
        if (settingsPanel == null) return;

        // Add Khairul Brand Header row at the very top of Panel_Settings
        Transform existingHeader = settingsPanel.Find("Row_SettingsBrand");
        if (existingHeader != null) Undo.DestroyObjectImmediate(existingHeader.gameObject);

        GameObject brandRow = CreateBrandHeaderRow(settingsPanel, "Row_SettingsBrand", appIcon, pinIcon, rowSprite);
        brandRow.transform.SetAsFirstSibling();

        // Add crisp Eyebrow ("TETAPAN APLIKASI") above Row_Header
        Transform existingEye = settingsPanel.Find("Text_SettingsEyebrow");
        if (existingEye != null) Undo.DestroyObjectImmediate(existingEye.gameObject);
        TMP_Text eye = CreateTmpText("Text_SettingsEyebrow", settingsPanel, "TETAPAN APLIKASI", 24, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Left);
        eye.characterSpacing = 3.5f;
        AddLayoutHeight(eye.gameObject, 32);
        eye.transform.SetSiblingIndex(1);

        SettingsManager settingsMgr = Object.FindAnyObjectByType<SettingsManager>();
        if (settingsMgr != null)
        {
            Undo.RecordObject(settingsMgr, "Wire settingsEyebrowLabel");
            settingsMgr.settingsEyebrowLabel = eye;
            EditorUtility.SetDirty(settingsMgr);
        }

        // Unify all 3 Preference rows (Voice, Language, Theme): same icons, font size (30px), and pill widths (200px)
        Transform prefCard = settingsPanel.Find("Card_Preferences");
        if (prefCard != null)
        {
            PrependRowIcon(prefCard.Find("Row_Voice"), "Badge_VoiceIcon", micIcon, AccentCyan, badgeSprite);
            PrependRowIcon(prefCard.Find("Row_Language"), "Badge_LangIcon", gpsIcon, AccentCyan, badgeSprite);
            PrependRowIcon(prefCard.Find("Row_Theme"), "Badge_ThemeIcon", gearIcon, AccentAmber, badgeSprite);

            NormalizeSettingsRowText(prefCard.Find("Row_Voice/Text_VoiceStatus"), 31f);
            NormalizeSettingsRowText(prefCard.Find("Row_Language/Text_LanguageStatus"), 31f);
            NormalizeSettingsRowText(prefCard.Find("Row_Theme/Text_ThemeStatus"), 31f);

            WidenSettingsPillButton(prefCard.Find("Row_Language/Btn_ToggleLanguage"), 200f, 68f, 27f);
            WidenSettingsPillButton(prefCard.Find("Row_Theme/Btn_ToggleTheme"), 200f, 68f, 27f);
        }
    }

    private static void NormalizeSettingsRowText(Transform tf, float size)
    {
        if (tf == null) return;
        TMP_Text txt = tf.GetComponent<TMP_Text>();
        if (txt == null) return;
        Undo.RecordObject(txt, $"Normalize {tf.name}");
        txt.fontSize = size;
        txt.enableAutoSizing = true;
        txt.fontSizeMin = 22f;
        txt.fontSizeMax = size;
        EditorUtility.SetDirty(txt);
    }

    private static void WidenSettingsPillButton(Transform btnTf, float width, float height, float fontSize)
    {
        if (btnTf == null) return;
        LayoutElement le = btnTf.GetComponent<LayoutElement>();
        if (le != null)
        {
            Undo.RecordObject(le, $"Widen {btnTf.name}");
            le.minWidth = width;
            le.preferredWidth = width;
            le.minHeight = height;
            le.preferredHeight = height;
        }
        TMP_Text txt = btnTf.GetComponentInChildren<TMP_Text>();
        if (txt != null)
        {
            Undo.RecordObject(txt, $"Resize text in {btnTf.name}");
            txt.fontSize = fontSize;
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 20f;
            txt.fontSizeMax = fontSize;
        }
    }

    private static GameObject CreateBrandHeaderRow(Transform parent, string name, Sprite appIcon, Sprite fallbackIcon, Sprite rowSprite)
    {
        GameObject row = CreateUiObject(name, parent);
        Undo.RegisterCreatedObjectUndo(row, $"Create {name}");
        AddLayoutHeight(row, 74);

        HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 16;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        GameObject badge = CreateUiObject("Badge_BrandAppIcon", row.transform);
        LayoutElement bLe = badge.AddComponent<LayoutElement>();
        bLe.minWidth = 64;
        bLe.preferredWidth = 64;
        bLe.minHeight = 64;
        bLe.preferredHeight = 64;
        Image bMaskImg = badge.AddComponent<Image>();
        bMaskImg.sprite = rowSprite;
        bMaskImg.type = Image.Type.Sliced;
        bMaskImg.color = Color.white;
        Mask mask = badge.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        GameObject imgObj = CreateUiObject("Img_AppIcon", badge.transform);
        StretchFull(imgObj.GetComponent<RectTransform>());
        Image img = imgObj.AddComponent<Image>();
        img.sprite = appIcon != null ? appIcon : fallbackIcon;
        img.color = appIcon != null ? Color.white : AccentCyan;
        img.preserveAspect = true;
        img.raycastTarget = false;

        TMP_Text brandTxt = CreateTmpText("Text_BrandLogo", row.transform, "PMJ<color=#00E5FF>Way</color>", 40, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft);
        LayoutElement tLe = brandTxt.gameObject.AddComponent<LayoutElement>();
        tLe.flexibleWidth = 1f;
        tLe.preferredHeight = 64;

        return row;
    }

    private static void PrependRowIcon(Transform row, string badgeName, Sprite iconSprite, Color accentColor, Sprite badgeSprite)
    {
        if (row == null) return;

        Transform existing = row.Find(badgeName);
        if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);

        GameObject badge = CreateUiObject(badgeName, row);
        badge.transform.SetAsFirstSibling();
        Undo.RegisterCreatedObjectUndo(badge, $"Create {badgeName}");

        LayoutElement le = badge.AddComponent<LayoutElement>();
        le.minWidth = 64;
        le.preferredWidth = 64;
        le.minHeight = 64;
        le.preferredHeight = 64;

        Image bg = badge.AddComponent<Image>();
        bg.sprite = badgeSprite;
        bg.type = Image.Type.Sliced;
        bg.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.18f);

        ReplaceIconChild(badge.transform, "Img_Icon", iconSprite, accentColor, 36f);
    }

    private static void ReplaceIconChild(Transform parent, string childName, Sprite sprite, Color color, float size)
    {
        Transform existing = parent.Find(childName);
        if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);

        GameObject go = CreateUiObject(childName, parent);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        Image img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.preserveAspect = true;
        img.raycastTarget = false;
    }

    private static void AddBorderOverlay(Transform parent, Sprite borderSprite, Color color)
    {
        Transform existing = parent.Find("Border_Overlay");
        if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);

        GameObject overlay = CreateUiObject("Border_Overlay", parent);
        StretchFull(overlay.GetComponent<RectTransform>());
        overlay.AddComponent<LayoutElement>().ignoreLayout = true;
        Image img = overlay.AddComponent<Image>();
        img.sprite = borderSprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
        overlay.transform.SetAsLastSibling();
    }

    private static Sprite LoadAppIconSprite(string assetPath)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (sprite != null) return sprite;

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }
        return null;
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
