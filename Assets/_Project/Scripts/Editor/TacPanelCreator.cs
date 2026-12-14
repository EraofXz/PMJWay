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

        // 1. Brand Header (clearly visible with generous top padding)
        TMP_Text brandText = CreateTmpText(
            "Text_Brand",
            panelRoot.transform,
            "PMJ<color=#00E5FF>Way</color>",
            64,
            FontStyles.Bold,
            Color.white,
            TextAlignmentOptions.Center);
        AddLayoutHeight(brandText.gameObject, 82);

        // 2. Title & Clear Purpose Subtitle
        TMP_Text titleText = CreateTmpText(
            "Text_TacTitle",
            panelRoot.transform,
            "Terma & Kebenaran Akses",
            42,
            FontStyles.Bold,
            Color.white,
            TextAlignmentOptions.Center);
        AddLayoutHeight(titleText.gameObject, 58);

        TMP_Text subtitleText = CreateTmpText(
            "Text_TacSubtitle",
            panelRoot.transform,
            "Sebelum mula menggunakan PMJWay, sila semak dan benarkan akses berikut untuk pengalaman navigasi AR.",
            28,
            FontStyles.Normal,
            TextMuted,
            TextAlignmentOptions.Center);
        AddLayoutHeight(subtitleText.gameObject, 105);

        Sprite cardSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_28", 128, 28);
        Sprite rowSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_20", 128, 20);
        Sprite badgeSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_16", 96, 16);
        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);

        // 3. Permissions Card Container (childControlHeight = true computes height cleanly without overlap)
        GameObject card = CreateUiObject("Card_Permissions", panelRoot.transform);
        Image cardImg = card.AddComponent<Image>();
        cardImg.sprite = cardSprite;
        cardImg.type = Image.Type.Sliced;
        cardImg.color = CardSurface;
        VerticalLayoutGroup cardLayout = card.AddComponent<VerticalLayoutGroup>();
        cardLayout.padding = new RectOffset(32, 32, 32, 32);
        cardLayout.spacing = 24;
        cardLayout.childControlWidth = true;
        cardLayout.childControlHeight = true;
        cardLayout.childForceExpandWidth = true;
        cardLayout.childForceExpandHeight = false;

        // Row 1: Camera Access
        CreatePermissionRow(
            card.transform,
            "Row_CameraPermission",
            "AR",
            AccentCyan,
            "Akses Kamera (ARCore)",
            "Memaparkan anak panah 3D AR secara langsung di laluan kampus. Tiada rakaman disimpan.",
            rowSprite,
            badgeSprite,
            out TMP_Text cameraTitle,
            out TMP_Text cameraDesc);

        // Row 2: Location Access
        CreatePermissionRow(
            card.transform,
            "Row_LocationPermission",
            "GPS",
            AccentAmber,
            "Akses Lokasi (GPS Luar)",
            "Mengesan kedudukan automatik di kawasan terbuka Politeknik Mersing. Hanya aktif semasa digunakan.",
            rowSprite,
            badgeSprite,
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
        Selection.activeGameObject = panelRoot;
        EditorUtility.SetDirty(panelRoot);

        Debug.Log("[PMJWay] Panel_TAC rebuilt cleanly with large UI and Shneiderman 8 Golden Rules.");
    }

    private static void CreatePermissionRow(
        Transform parent,
        string rowName,
        string badgeLabel,
        Color badgeColor,
        string title,
        string description,
        Sprite rowSprite,
        Sprite badgeSprite,
        out TMP_Text titleOut,
        out TMP_Text descOut)
    {
        GameObject row = CreateUiObject(rowName, parent);
        Image rowImg = row.AddComponent<Image>();
        rowImg.sprite = rowSprite;
        rowImg.type = Image.Type.Sliced;
        rowImg.color = RowSurface;

        HorizontalLayoutGroup rowLayout = row.AddComponent<HorizontalLayoutGroup>();
        rowLayout.padding = new RectOffset(24, 24, 24, 24);
        rowLayout.spacing = 24;
        rowLayout.childAlignment = TextAnchor.MiddleLeft;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;
        AddLayoutHeight(row, 216);

        // Large icon badge
        GameObject badge = CreateUiObject("Icon_Badge", row.transform);
        LayoutElement badgeLe = badge.AddComponent<LayoutElement>();
        badgeLe.minWidth = 96;
        badgeLe.preferredWidth = 96;
        badgeLe.minHeight = 96;
        badgeLe.preferredHeight = 96;
        Image badgeImg = badge.AddComponent<Image>();
        badgeImg.sprite = badgeSprite;
        badgeImg.type = Image.Type.Sliced;
        badgeImg.color = new Color(badgeColor.r, badgeColor.g, badgeColor.b, 0.2f);

        TMP_Text badgeTxt = CreateTmpText("Text_Badge", badge.transform, badgeLabel, 28, FontStyles.Bold, badgeColor, TextAlignmentOptions.Center);
        StretchFull(badgeTxt.GetComponent<RectTransform>());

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

        titleOut = CreateTmpText("Text_Title", textCol.transform, title, 32, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        AddLayoutHeight(titleOut.gameObject, 44);

        descOut = CreateTmpText("Text_Desc", textCol.transform, description, 25, FontStyles.Normal, TextMuted, TextAlignmentOptions.Left);
        AddLayoutHeight(descOut.gameObject, 112);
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
