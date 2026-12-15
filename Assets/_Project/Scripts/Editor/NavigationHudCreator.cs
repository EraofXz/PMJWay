#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click Unity Editor tool that upgrades Panel_Navigation into the Waze-style Material 3
/// AR Navigation HUD (02 — Navigasi AR HUD):
///   - Top floating translucent Navy instruction card with Cyan Navigation icon & Cyan border
///   - Auto-hiding ARCore tracking status pill
///   - Bottom floating Waze card with large Distance, Destination Title, Cyan ETA badge,
///     Red "Tamat / End" pill button, and Cyan-bordered "Reset AR" pill button
/// Wires NavigationUIController, SettingsManager, and ARTrackingMonitor automatically.
/// </summary>
public static class NavigationHudCreator
{
    private static readonly Color HudSurface = new Color32(11, 25, 44, 228);     // #0B192C translucent
    private static readonly Color RowSurface = new Color32(27, 50, 82, 235);     // #1B3252
    private static readonly Color AccentCyan = new Color32(0, 229, 255, 255);    // #00E5FF
    private static readonly Color AccentAmber = new Color32(245, 158, 11, 255);  // #F59E0B
    private static readonly Color AccentRed = new Color32(239, 68, 68, 255);     // #EF4444
    private static readonly Color BorderCyan = new Color32(0, 229, 255, 110);
    private static readonly Color BorderAmber = new Color32(245, 158, 11, 140);
    private static readonly Color TextMuted = new Color32(148, 163, 184, 255);

    [MenuItem("PMJWay/UI/Upgrade AR Navigation HUD (Material 3)")]
    public static void UpgradeNavigationHud()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "PMJWay AR HUD Builder",
                "Sila hentikan Play Mode dahulu supaya perubahan kekal disimpan.",
                "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("PMJWay AR HUD Builder", "Tiada Canvas dijumpai dalam scene ini.", "OK");
            return;
        }

        Transform navPanel = canvas.transform.Find("Panel_Navigation");
        if (navPanel == null)
        {
            EditorUtility.DisplayDialog("PMJWay AR HUD Builder", "Panel_Navigation tidak dijumpai di bawah Canvas.", "OK");
            return;
        }

        // Ensure Panel_Navigation root is full-screen and completely transparent (live AR camera shows through)
        RectTransform rootRt = navPanel.GetComponent<RectTransform>();
        StretchFull(rootRt);
        Image rootImg = navPanel.GetComponent<Image>();
        if (rootImg != null)
        {
            Undo.RecordObject(rootImg, "Make Panel_Navigation transparent");
            rootImg.color = new Color(0, 0, 0, 0);
            rootImg.raycastTarget = false;
        }

        // Remove old legacy HUD children cleanly
        for (int i = navPanel.childCount - 1; i >= 0; i--)
        {
            Undo.DestroyObjectImmediate(navPanel.GetChild(i).gameObject);
        }

        Sprite cardSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_28", 128, 28);
        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);
        Sprite borderCardSprite = RoundedUiSpriteUtility.GetOrCreateRoundedBorderSprite("UI_Border_28", 128, 28, 3f);
        Sprite borderPillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedBorderSprite("UI_Border_Pill_56", 128, 56, 3f);
        Sprite navIcon = RoundedUiSpriteUtility.GetOrCreateIconSprite("Nav");

        // =========================================================================
        // 1. TOP FLOATING TURN-BY-TURN INSTRUCTION CARD
        // =========================================================================
        GameObject topCard = CreateUiObject("Card_TopInstruction", navPanel);
        Undo.RegisterCreatedObjectUndo(topCard, "Create Card_TopInstruction");
        RectTransform topRt = topCard.GetComponent<RectTransform>();
        topRt.anchorMin = new Vector2(0f, 1f);
        topRt.anchorMax = new Vector2(1f, 1f);
        topRt.pivot = new Vector2(0.5f, 1f);
        topRt.anchoredPosition = new Vector2(0f, -68f);
        topRt.sizeDelta = new Vector2(-96f, 148f);

        Image topBg = topCard.AddComponent<Image>();
        topBg.sprite = cardSprite;
        topBg.type = Image.Type.Sliced;
        topBg.color = HudSurface;
        AddBorderOverlay(topCard.transform, borderCardSprite, BorderCyan);

        HorizontalLayoutGroup topLayout = topCard.AddComponent<HorizontalLayoutGroup>();
        topLayout.padding = new RectOffset(24, 24, 20, 20);
        topLayout.spacing = 22;
        topLayout.childAlignment = TextAnchor.MiddleLeft;
        topLayout.childControlWidth = true;
        topLayout.childControlHeight = true;
        topLayout.childForceExpandWidth = false;
        topLayout.childForceExpandHeight = false;

        // Cyan Navigation Icon Badge
        GameObject navBadge = CreateUiObject("Badge_TurnIcon", topCard.transform);
        LayoutElement nbLe = navBadge.AddComponent<LayoutElement>();
        nbLe.minWidth = 86;
        nbLe.preferredWidth = 86;
        nbLe.minHeight = 86;
        nbLe.preferredHeight = 86;
        Image nbBg = navBadge.AddComponent<Image>();
        nbBg.sprite = pillSprite;
        nbBg.type = Image.Type.Sliced;
        nbBg.color = new Color32(0, 229, 255, 45);

        GameObject navIconObj = CreateUiObject("Img_NavArrow", navBadge.transform);
        RectTransform niRt = navIconObj.GetComponent<RectTransform>();
        niRt.anchorMin = new Vector2(0.5f, 0.5f);
        niRt.anchorMax = new Vector2(0.5f, 0.5f);
        niRt.sizeDelta = new Vector2(46f, 46f);
        Image niImg = navIconObj.AddComponent<Image>();
        niImg.sprite = navIcon;
        niImg.color = AccentCyan;
        niImg.preserveAspect = true;
        niImg.raycastTarget = false;

        TMP_Text nextStepTxt = CreateTmpText("Text_NextStep", topCard.transform, "Terus ke hadapan menuju destinasi.", 29, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft);
        LayoutElement nsLe = nextStepTxt.gameObject.AddComponent<LayoutElement>();
        nsLe.flexibleWidth = 1f;
        nsLe.preferredHeight = 104;

        // =========================================================================
        // 2. ARCORE TRACKING STATUS PILL (auto-hides when AR tracking is locked)
        // =========================================================================
        GameObject trackBanner = CreateUiObject("Banner_ArTracking", navPanel);
        RectTransform tbRt = trackBanner.GetComponent<RectTransform>();
        tbRt.anchorMin = new Vector2(0f, 1f);
        tbRt.anchorMax = new Vector2(1f, 1f);
        tbRt.pivot = new Vector2(0.5f, 1f);
        tbRt.anchoredPosition = new Vector2(0f, -234f);
        tbRt.sizeDelta = new Vector2(-140f, 64f);

        Image tbBg = trackBanner.AddComponent<Image>();
        tbBg.sprite = pillSprite;
        tbBg.type = Image.Type.Sliced;
        tbBg.color = new Color32(11, 25, 44, 210);
        AddBorderOverlay(trackBanner.transform, borderPillSprite, BorderAmber);

        TMP_Text trackTxt = CreateTmpText("Text_ArTrackingStatus", trackBanner.transform, "Mengimbas lantai ARCore...", 22, FontStyles.Bold, AccentAmber, TextAlignmentOptions.Center);
        StretchFull(trackTxt.GetComponent<RectTransform>(), 16f);

        // =========================================================================
        // 3. BOTTOM FLOATING WAZE-STYLE SUMMARY CARD
        // =========================================================================
        GameObject bottomCard = CreateUiObject("Card_BottomHud", navPanel);
        Undo.RegisterCreatedObjectUndo(bottomCard, "Create Card_BottomHud");
        RectTransform botRt = bottomCard.GetComponent<RectTransform>();
        botRt.anchorMin = new Vector2(0f, 0f);
        botRt.anchorMax = new Vector2(1f, 0f);
        botRt.pivot = new Vector2(0.5f, 0f);
        botRt.anchoredPosition = new Vector2(0f, 44f);
        botRt.sizeDelta = new Vector2(-96f, 296f);

        Image botBg = bottomCard.AddComponent<Image>();
        botBg.sprite = cardSprite;
        botBg.type = Image.Type.Sliced;
        botBg.color = HudSurface;
        AddBorderOverlay(bottomCard.transform, borderCardSprite, BorderCyan);

        VerticalLayoutGroup botLayout = bottomCard.AddComponent<VerticalLayoutGroup>();
        botLayout.padding = new RectOffset(30, 30, 26, 26);
        botLayout.spacing = 22;
        botLayout.childControlWidth = true;
        botLayout.childControlHeight = true;
        botLayout.childForceExpandWidth = true;
        botLayout.childForceExpandHeight = false;

        // Top Metrics Row (Distance + Destination Title on left, ETA Pill on right)
        GameObject metricsRow = CreateUiObject("Row_Metrics", bottomCard.transform);
        AddLayoutHeight(metricsRow, 124);
        HorizontalLayoutGroup metLayout = metricsRow.AddComponent<HorizontalLayoutGroup>();
        metLayout.spacing = 18;
        metLayout.childAlignment = TextAnchor.MiddleLeft;
        metLayout.childControlWidth = true;
        metLayout.childControlHeight = true;
        metLayout.childForceExpandWidth = false;
        metLayout.childForceExpandHeight = false;

        GameObject distCol = CreateUiObject("DistCol", metricsRow.transform);
        LayoutElement dcLe = distCol.AddComponent<LayoutElement>();
        dcLe.flexibleWidth = 1f;
        dcLe.preferredHeight = 118;
        VerticalLayoutGroup dcLayout = distCol.AddComponent<VerticalLayoutGroup>();
        dcLayout.spacing = 4;
        dcLayout.childAlignment = TextAnchor.MiddleLeft;
        dcLayout.childControlWidth = true;
        dcLayout.childControlHeight = true;
        dcLayout.childForceExpandWidth = true;
        dcLayout.childForceExpandHeight = false;

        TMP_Text distanceTxt = CreateTmpText("Text_Distance", distCol.transform, "47.2 m", 50, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        AddLayoutHeight(distanceTxt.gameObject, 64);

        TMP_Text destTitleTxt = CreateTmpText("Text_DestinationTitle", distCol.transform, "Makmal JTMK 1", 25, FontStyles.Normal, TextMuted, TextAlignmentOptions.Left);
        AddLayoutHeight(destTitleTxt.gameObject, 38);

        // ETA Pill Badge
        GameObject etaBadge = CreateUiObject("Badge_Eta", metricsRow.transform);
        LayoutElement etaLe = etaBadge.AddComponent<LayoutElement>();
        etaLe.minWidth = 176;
        etaLe.preferredWidth = 176;
        etaLe.minHeight = 68;
        etaLe.preferredHeight = 68;
        Image etaBg = etaBadge.AddComponent<Image>();
        etaBg.sprite = pillSprite;
        etaBg.type = Image.Type.Sliced;
        etaBg.color = new Color32(0, 229, 255, 38);
        AddBorderOverlay(etaBadge.transform, borderPillSprite, BorderCyan);

        TMP_Text etaTxt = CreateTmpText("Text_Eta", etaBadge.transform, "~1 min", 28, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Center);
        StretchFull(etaTxt.GetComponent<RectTransform>());

        // Bottom Buttons Row (Red "Tamat" + Cyan-bordered "Reset AR")
        GameObject btnRow = CreateUiObject("Row_Actions", bottomCard.transform);
        AddLayoutHeight(btnRow, 94);
        HorizontalLayoutGroup btnLayout = btnRow.AddComponent<HorizontalLayoutGroup>();
        btnLayout.spacing = 20;
        btnLayout.childControlWidth = true;
        btnLayout.childControlHeight = true;
        btnLayout.childForceExpandWidth = true;
        btnLayout.childForceExpandHeight = false;

        Button endBtn = CreateActionPill(btnRow.transform, "Btn_EndNavigation", "Tamat", AccentRed, Color.white, pillSprite, null, default, out TMP_Text endBtnTxt);
        Button resetArBtn = CreateActionPill(btnRow.transform, "Btn_ResetAr", "Reset AR", RowSurface, AccentCyan, pillSprite, borderPillSprite, BorderCyan, out _);

        // =========================================================================
        // 4. WIRE NavigationUIController, SettingsManager & ARTrackingMonitor
        // =========================================================================
        NavigationUIController navUI = Object.FindAnyObjectByType<NavigationUIController>();
        if (navUI != null)
        {
            Undo.RecordObject(navUI, "Wire Material 3 AR Navigation HUD");
            navUI.navigationHudPanel = navPanel.gameObject;
            navUI.nextStepText = nextStepTxt;
            navUI.distanceText = distanceTxt;
            navUI.destinationTitleText = destTitleTxt;
            navUI.etaText = etaTxt;
            EditorUtility.SetDirty(navUI);

            UnityEventTools.AddPersistentListener(endBtn.onClick, navUI.StopNavigation);
            UnityEventTools.AddPersistentListener(resetArBtn.onClick, navUI.ResyncCurrentAnchor);
        }

        SettingsManager settingsMgr = Object.FindAnyObjectByType<SettingsManager>();
        if (settingsMgr != null)
        {
            Undo.RecordObject(settingsMgr, "Wire stopNavigationButtonLabel");
            settingsMgr.stopNavigationButtonLabel = endBtnTxt;
            EditorUtility.SetDirty(settingsMgr);
        }

        ARTrackingMonitor arMonitor = Object.FindAnyObjectByType<ARTrackingMonitor>();
        if (arMonitor != null)
        {
            Undo.RecordObject(arMonitor, "Wire ARTrackingMonitor HUD banner");
            arMonitor.trackingWarningBanner = trackBanner;
            arMonitor.trackingStatusText = trackTxt;
            EditorUtility.SetDirty(arMonitor);
        }

        Selection.activeGameObject = navPanel.gameObject;
        EditorUtility.SetDirty(navPanel.gameObject);

        Debug.Log("[PMJWay] Material 3 Waze-style AR Navigation HUD created and wired!");
    }

    private static Button CreateActionPill(
        Transform parent,
        string name,
        string label,
        Color bgColor,
        Color textColor,
        Sprite pillSprite,
        Sprite borderSprite,
        Color borderColor,
        out TMP_Text labelOut)
    {
        GameObject obj = CreateUiObject(name, parent);
        AddLayoutHeight(obj, 92);
        Image bg = obj.AddComponent<Image>();
        bg.sprite = pillSprite;
        bg.type = Image.Type.Sliced;
        bg.color = bgColor;

        if (borderSprite != null)
        {
            AddBorderOverlay(obj.transform, borderSprite, borderColor);
        }

        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = bg;

        labelOut = CreateTmpText("Text", obj.transform, label, 28, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
        StretchFull(labelOut.GetComponent<RectTransform>());
        return btn;
    }

    private static void AddBorderOverlay(Transform parent, Sprite borderSprite, Color color)
    {
        GameObject overlay = CreateUiObject("Border_Overlay", parent);
        StretchFull(overlay.GetComponent<RectTransform>());
        overlay.AddComponent<LayoutElement>().ignoreLayout = true;
        Image img = overlay.AddComponent<Image>();
        img.sprite = borderSprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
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
