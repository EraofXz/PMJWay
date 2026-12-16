#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click Unity Editor tool that generates the Material 3 TAC (Terms & Permissions)
/// panel inside the active Canvas, sized for mobile portrait readability and following
/// Shneiderman's 8 Golden Rules of Interface Design.
/// </summary>
public static class TacPanelCreator
{
    private static readonly Color BgNavy = new Color32(11, 25, 44, 255);        // #0B192C
    private static readonly Color CardSurface = new Color32(19, 38, 66, 255);   // #132642
    private static readonly Color RowSurface = new Color32(27, 50, 82, 255);    // #1B3252
    private static readonly Color AccentCyan = new Color32(0, 229, 255, 255);   // #00E5FF
    private static readonly Color AccentAmber = new Color32(245, 158, 11, 255); // #F59E0B
    private static readonly Color TextMuted = new Color32(148, 163, 184, 255);  // #94A3B8
    private static readonly Color TextDark = new Color32(11, 25, 44, 255);

    [MenuItem("PMJWay/UI/Create TAC Panel")]
    public static void CreateTacPanel()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "PMJWay TAC Builder",
                "Sila hentikan Play Mode dahulu sebelum klik Create TAC Panel supaya perubahan kekal disimpan.",
                "OK");
            return;
        }

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog(
                "PMJWay TAC Builder",
                "Tiada Canvas dijumpai dalam scene ini. Sila buka scene PMJ_ARNavigation terlebih dahulu.",
                "OK");
            return;
        }

        // Rebuild cleanly if Panel_TAC already exists so layout updates apply immediately.
        Transform existing = canvas.transform.Find("Panel_TAC");
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing.gameObject);
        }

        // Root Panel_TAC (full-screen overlay)
        GameObject panelRoot = CreateUiObject("Panel_TAC", canvas.transform);
        Undo.RegisterCreatedObjectUndo(panelRoot, "Create Panel_TAC");
        StretchFull(panelRoot.GetComponent<RectTransform>());

        Image rootBg = panelRoot.AddComponent<Image>();
        rootBg.color = BgNavy;

        VerticalLayoutGroup rootLayout = panelRoot.AddComponent<VerticalLayoutGroup>();
        rootLayout.padding = new RectOffset(56, 56, 110, 72);
        rootLayout.spacing = 28;
        rootLayout.childAlignment = TextAnchor.UpperCenter;
        rootLayout.childControlWidth = true;
        rootLayout.childControlHeight = true;
        rootLayout.childForceExpandWidth = true;
        rootLayout.childForceExpandHeight = false;

        Sprite cardSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_28", 128, 28);
        Sprite rowSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_20", 128, 20);
        Sprite badgeSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_16", 96, 16);
        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);
        Sprite borderCardSprite = RoundedUiSpriteUtility.GetOrCreateRoundedBorderSprite("UI_Border_28", 128, 28, 3f);
        Sprite cameraIcon = RoundedUiSpriteUtility.GetOrCreateIconSprite("Camera");
        Sprite pinIcon = RoundedUiSpriteUtility.GetOrCreateIconSprite("Pin");
        Sprite appIconSprite = LoadAppIconSprite("Assets/_Project/UI/PMJWay_AppIcon.jpg");

        // 1. Centered Brand Row (PMJWay_AppIcon.jpg + PMJWay / POLITEKNIK MERSING)
        GameObject brandRow = CreateUiObject("Row_BrandHeader", panelRoot.transform);
        AddLayoutHeight(brandRow, 96);
        brandRow.GetComponent<LayoutElement>().flexibleHeight = 0f;
        HorizontalLayoutGroup brandRowLayout = brandRow.AddComponent<HorizontalLayoutGroup>();
        brandRowLayout.spacing = 20;
        brandRowLayout.childAlignment = TextAnchor.MiddleCenter;
        brandRowLayout.childControlWidth = true;
        brandRowLayout.childControlHeight = true;
        brandRowLayout.childForceExpandWidth = false;
        brandRowLayout.childForceExpandHeight = false;

        GameObject iconMaskObj = CreateUiObject("Badge_AppIcon", brandRow.transform);
        LayoutElement imLe = iconMaskObj.AddComponent<LayoutElement>();
        imLe.minWidth = 84;
        imLe.preferredWidth = 84;
        imLe.minHeight = 84;
        imLe.preferredHeight = 84;
        Image imBg = iconMaskObj.AddComponent<Image>();
        imBg.sprite = rowSprite;
        imBg.type = Image.Type.Sliced;
        imBg.color = Color.white;
        Mask mask = iconMaskObj.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        GameObject appIconImgObj = CreateUiObject("Img_AppIcon", iconMaskObj.transform);
        StretchFull(appIconImgObj.GetComponent<RectTransform>());
        Image appIconImg = appIconImgObj.AddComponent<Image>();
        appIconImg.sprite = appIconSprite != null ? appIconSprite : pinIcon;
        appIconImg.color = appIconSprite != null ? Color.white : AccentCyan;
        appIconImg.preserveAspect = true;
        appIconImg.raycastTarget = false;

        GameObject brandTextCol = CreateUiObject("BrandTextCol", brandRow.transform);
        LayoutElement btLe = brandTextCol.AddComponent<LayoutElement>();
        btLe.minWidth = 310;
        btLe.preferredWidth = 310;
        btLe.minHeight = 88;
        btLe.preferredHeight = 88;
        btLe.flexibleHeight = 0f;
        VerticalLayoutGroup btLayout = brandTextCol.AddComponent<VerticalLayoutGroup>();
        btLayout.spacing = 2;
        btLayout.childAlignment = TextAnchor.MiddleLeft;
        btLayout.childControlWidth = true;
        btLayout.childControlHeight = true;
        btLayout.childForceExpandWidth = true;
        btLayout.childForceExpandHeight = false;

        TMP_Text brandText = CreateTmpText("Text_Brand", brandTextCol.transform, "PMJ<color=#00E5FF>Way</color>", 52, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        AddLayoutHeight(brandText.gameObject, 58);

        TMP_Text brandSub = CreateTmpText("Text_BrandSub", brandTextCol.transform, "POLITEKNIK MERSING", 20, FontStyles.Normal, TextMuted, TextAlignmentOptions.Left);
        brandSub.characterSpacing = 3f;
        AddLayoutHeight(brandSub.gameObject, 28);

        // 2. Eyebrow, Title & Clear Purpose Subtitle
        TMP_Text eyebrowText = CreateTmpText("Text_TacEyebrow", panelRoot.transform, "PERSEDIAAN PERTAMA", 22, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Center);
        eyebrowText.characterSpacing = 4f;
        AddLayoutHeight(eyebrowText.gameObject, 32);

        TMP_Text titleText = CreateTmpText(
            "Text_TacTitle",
            panelRoot.transform,
            "Terma & Kebenaran Akses",
            44,
            FontStyles.Bold,
            Color.white,
            TextAlignmentOptions.Center);
        AddLayoutHeight(titleText.gameObject, 58);

        TMP_Text subtitleText = CreateTmpText(
            "Text_TacSubtitle",
            panelRoot.transform,
            "Sebelum mula menggunakan PMJWay, sila semak dan benarkan akses berikut untuk pengalaman navigasi AR.",
            26,
            FontStyles.Normal,
            TextMuted,
            TextAlignmentOptions.Center);
        AddLayoutHeight(subtitleText.gameObject, 96);

        // 3. Permissions Card Container with crisp Cyan 9-sliced border
        GameObject card = CreateUiObject("Card_Permissions", panelRoot.transform);
        Image cardImg = card.AddComponent<Image>();
        cardImg.sprite = cardSprite;
        cardImg.type = Image.Type.Sliced;
        cardImg.color = CardSurface;

        GameObject borderObj = CreateUiObject("Border_Overlay", card.transform);
        StretchFull(borderObj.GetComponent<RectTransform>());
        borderObj.AddComponent<LayoutElement>().ignoreLayout = true;
        Image borderImg = borderObj.AddComponent<Image>();
        borderImg.sprite = borderCardSprite;
        borderImg.type = Image.Type.Sliced;
        borderImg.color = new Color32(0, 229, 255, 95);
        borderImg.raycastTarget = false;
        VerticalLayoutGroup cardLayout = card.AddComponent<VerticalLayoutGroup>();
        cardLayout.padding = new RectOffset(32, 32, 32, 32);
        cardLayout.spacing = 24;
        cardLayout.childControlWidth = true;
        cardLayout.childControlHeight = true;
        cardLayout.childForceExpandWidth = true;
        cardLayout.childForceExpandHeight = false;

        // Row 1: Camera Access (with crisp Camera icon + Cyan dot)
        CreatePermissionRow(
            card.transform,
            "Row_CameraPermission",
            cameraIcon,
            AccentCyan,
            "Akses Kamera (ARCore)",
            "Memaparkan anak panah 3D AR secara langsung di laluan kampus. Tiada rakaman disimpan.",
            rowSprite,
            badgeSprite,
            pillSprite,
            out TMP_Text cameraTitle,
            out TMP_Text cameraDesc);

        // Row 2: Location Access (with crisp Location Pin icon + Amber dot)
        CreatePermissionRow(
            card.transform,
            "Row_LocationPermission",
            pinIcon,
            AccentAmber,
            "Akses Lokasi (GPS Luar)",
            "Mengesan kedudukan automatik di kawasan terbuka Politeknik Mersing. Hanya aktif semasa digunakan.",
            rowSprite,
            badgeSprite,
            pillSprite,
            out TMP_Text locationTitle,
            out TMP_Text locationDesc);

        // Row 3: Large Touch-Friendly Consent Checkbox Toggle
        GameObject toggleObj = CreateUiObject("Toggle_AgreeTac", card.transform);
        AddLayoutHeight(toggleObj, 104);
        Toggle toggle = toggleObj.AddComponent<Toggle>();
        toggle.isOn = false;

        HorizontalLayoutGroup toggleLayout = toggleObj.AddComponent<HorizontalLayoutGroup>();
        toggleLayout.padding = new RectOffset(8, 8, 8, 8);
        toggleLayout.spacing = 24;
        toggleLayout.childAlignment = TextAnchor.MiddleLeft;
        toggleLayout.childControlWidth = true;
        toggleLayout.childControlHeight = true;
        toggleLayout.childForceExpandWidth = false;
        toggleLayout.childForceExpandHeight = false;

        GameObject boxBgObj = CreateUiObject("Background", toggleObj.transform);
        LayoutElement boxLe = boxBgObj.AddComponent<LayoutElement>();
        boxLe.minWidth = 60;
        boxLe.preferredWidth = 60;
        boxLe.minHeight = 60;
        boxLe.preferredHeight = 60;
        Image boxBgImg = boxBgObj.AddComponent<Image>();
        boxBgImg.sprite = badgeSprite;
        boxBgImg.type = Image.Type.Sliced;
        boxBgImg.color = RowSurface;

        GameObject checkObj = CreateUiObject("Checkmark", boxBgObj.transform);
        StretchFull(checkObj.GetComponent<RectTransform>(), 10);
        Image checkImg = checkObj.AddComponent<Image>();
        checkImg.sprite = badgeSprite;
        checkImg.type = Image.Type.Sliced;
        checkImg.color = AccentCyan;

        toggle.targetGraphic = boxBgImg;
        toggle.graphic = checkImg;

        TMP_Text checkboxLabel = CreateTmpText(
            "Text_CheckboxLabel",
            toggleObj.transform,
            "Saya bersetuju dengan Terma & Syarat serta Dasar Privasi PMJWay.",
            26,
            FontStyles.Normal,
            Color.white,
            TextAlignmentOptions.Left);
        LayoutElement labelLe = checkboxLabel.gameObject.AddComponent<LayoutElement>();
        labelLe.flexibleWidth = 1f;
        labelLe.preferredHeight = 84;

        // 4. Informative Feedback Banner (Shneiderman Rule #3)
        TMP_Text statusText = CreateTmpText(
            "Text_TacStatus",
            panelRoot.transform,
            "Tandakan kotak persetujuan di atas untuk aktifkan butang.",
            25,
            FontStyles.Bold,
            AccentAmber,
            TextAlignmentOptions.Center);
        AddLayoutHeight(statusText.gameObject, 48);

        // Flexible spacer pushes primary CTA button comfortably to the bottom thumb zone
        GameObject spacer = CreateUiObject("Spacer", panelRoot.transform);
        LayoutElement spacerLe = spacer.AddComponent<LayoutElement>();
        spacerLe.flexibleHeight = 1f;

        // 5. Large Thumb-Friendly Primary CTA Pill Button
        GameObject btnObj = CreateUiObject("Btn_AcceptTac", panelRoot.transform);
        AddLayoutHeight(btnObj, 112);
        Image btnImg = btnObj.AddComponent<Image>();
        btnImg.sprite = pillSprite;
        btnImg.type = Image.Type.Sliced;
        btnImg.color = Color.white;
        Button acceptBtn = btnObj.AddComponent<Button>();
        acceptBtn.targetGraphic = btnImg;
        ColorBlock cb = acceptBtn.colors;
        cb.normalColor = AccentAmber;
        cb.highlightedColor = new Color32(251, 191, 36, 255);
        cb.pressedColor = new Color32(217, 119, 6, 255);
        cb.disabledColor = new Color32(51, 65, 85, 255);
        cb.colorMultiplier = 1f;
        acceptBtn.colors = cb;
        acceptBtn.interactable = false;

        TMP_Text btnText = CreateTmpText(
            "Text_AcceptBtn",
            btnObj.transform,
            "SETUJU & TERUSKAN",
            34,
            FontStyles.Bold,
            TextDark,
            TextAlignmentOptions.Center);
        StretchFull(btnText.GetComponent<RectTransform>());

        // Wire TacConsentController on Panel_TAC
        TacConsentController controller = panelRoot.AddComponent<TacConsentController>();
        controller.tacPanel = panelRoot;

        Transform mainMenu = canvas.transform.Find("Panel_MainMenu");
        if (mainMenu != null)
        {
            controller.mainMenuPanel = mainMenu.gameObject;
        }

        controller.agreeToggle = toggle;
        controller.acceptButton = acceptBtn;
        controller.eyebrowText = eyebrowText;
        controller.titleText = titleText;
        controller.subtitleText = subtitleText;
        controller.cameraTitleText = cameraTitle;
        controller.cameraDescText = cameraDesc;
        controller.locationTitleText = locationTitle;
        controller.locationDescText = locationDesc;
        controller.checkboxLabelText = checkboxLabel;
        controller.acceptButtonText = btnText;
        controller.statusText = statusText;

        panelRoot.transform.SetAsLastSibling();

        // Keep BottomNavBarController.tacPanel synced so Bottom Nav stays hidden during TAC
        BottomNavBarController navCtrl = canvas.GetComponent<BottomNavBarController>();
        if (navCtrl != null)
        {
            Undo.RecordObject(navCtrl, "Sync BottomNavBarController.tacPanel");
            navCtrl.tacPanel = panelRoot;
            EditorUtility.SetDirty(navCtrl);
        }

        Selection.activeGameObject = panelRoot;
        EditorUtility.SetDirty(panelRoot);

        Debug.Log("[PMJWay] Panel_TAC rebuilt cleanly with large UI and Shneiderman 8 Golden Rules.");
    }

    private static void CreatePermissionRow(
        Transform parent,
        string rowName,
        Sprite iconSprite,
        Color accentColor,
        string title,
        string description,
        Sprite rowSprite,
        Sprite badgeSprite,
        Sprite pillSprite,
        out TMP_Text titleOut,
        out TMP_Text descOut)
    {
        GameObject row = CreateUiObject(rowName, parent);
        Image rowImg = row.AddComponent<Image>();
        rowImg.sprite = rowSprite;
        rowImg.type = Image.Type.Sliced;
        rowImg.color = RowSurface;

        HorizontalLayoutGroup rowLayout = row.AddComponent<HorizontalLayoutGroup>();
        rowLayout.padding = new RectOffset(24, 24, 22, 22);
        rowLayout.spacing = 22;
        rowLayout.childAlignment = TextAnchor.MiddleLeft;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;
        AddLayoutHeight(row, 212);

        // Large icon badge with real vector icon
        GameObject badge = CreateUiObject("Icon_Badge", row.transform);
        LayoutElement badgeLe = badge.AddComponent<LayoutElement>();
        badgeLe.minWidth = 92;
        badgeLe.preferredWidth = 92;
        badgeLe.minHeight = 92;
        badgeLe.preferredHeight = 92;
        Image badgeImg = badge.AddComponent<Image>();
        badgeImg.sprite = badgeSprite;
        badgeImg.type = Image.Type.Sliced;
        badgeImg.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.2f);

        GameObject iconObj = CreateUiObject("Img_Icon", badge.transform);
        RectTransform iconRt = iconObj.GetComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0.5f, 0.5f);
        iconRt.anchorMax = new Vector2(0.5f, 0.5f);
        iconRt.sizeDelta = new Vector2(52f, 52f);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = iconSprite;
        iconImg.color = accentColor;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        // Text column
        GameObject textCol = CreateUiObject("TextColumn", row.transform);
        LayoutElement colLe = textCol.AddComponent<LayoutElement>();
        colLe.flexibleWidth = 1f;
        colLe.preferredHeight = 166;
        VerticalLayoutGroup colLayout = textCol.AddComponent<VerticalLayoutGroup>();
        colLayout.spacing = 8;
        colLayout.childAlignment = TextAnchor.MiddleLeft;
        colLayout.childControlWidth = true;
        colLayout.childControlHeight = true;
        colLayout.childForceExpandWidth = true;
        colLayout.childForceExpandHeight = false;

        titleOut = CreateTmpText("Text_Title", textCol.transform, title, 30, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        AddLayoutHeight(titleOut.gameObject, 42);

        descOut = CreateTmpText("Text_Desc", textCol.transform, description, 23, FontStyles.Normal, TextMuted, TextAlignmentOptions.Left);
        AddLayoutHeight(descOut.gameObject, 110);

        // Glowing accent dot on the right (matching Khairul's TAC design)
        GameObject dotObj = CreateUiObject("Dot_Indicator", row.transform);
        LayoutElement dotLe = dotObj.AddComponent<LayoutElement>();
        dotLe.minWidth = 22;
        dotLe.preferredWidth = 22;
        dotLe.minHeight = 22;
        dotLe.preferredHeight = 22;
        Image dotImg = dotObj.AddComponent<Image>();
        dotImg.sprite = pillSprite;
        dotImg.type = Image.Type.Sliced;
        dotImg.color = accentColor;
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
        if (le == null)
        {
            le = go.AddComponent<LayoutElement>();
        }
        le.minHeight = height;
        le.preferredHeight = height;
    }
}
#endif
