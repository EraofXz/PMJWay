#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click Editor tool that adds a sleek 2-column Bento Summary Tiles row
/// ("Favorites" | "Next Class") right below Card_TodaysTimetable inside Panel_MainMenu.
/// Registers surfaces, hairline borders, and text in ThemeManager for Dark/Light sync.
/// 100% idempotent — safe to re-run anytime.
/// </summary>
public static class BentoSummaryCreator
{
    private const string SectionName = "Section_BentoSummary";

    private static readonly Color DarkCard = new Color32(19, 38, 66, 255);        // #132642
    private static readonly Color LightCard = Color.white;
    private static readonly Color DarkBorder = new Color32(255, 255, 255, 22);
    private static readonly Color LightBorder = new Color32(226, 232, 240, 255);
    private static readonly Color DarkMuted = new Color32(148, 163, 184, 255);    // #94A3B8
    private static readonly Color LightMuted = new Color32(71, 85, 105, 255);
    private static readonly Color AccentCyan = new Color32(0, 229, 255, 255);     // #00E5FF
    private static readonly Color AccentAmber = new Color32(245, 158, 11, 255);   // #F59E0B
    private static readonly Color AccentEmerald = new Color32(16, 185, 129, 255); // #10B981

    [MenuItem("PMJWay/UI/Add Bento Summary Tiles (Main Menu)")]
    public static void AddBentoSummaryTiles()
    {
        Build(true);
    }

    internal static void Build(bool showDialog)
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Bento Summary Tiles",
                "Sila hentikan Play Mode dahulu supaya perubahan kekal disimpan.",
                "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("PMJWay Bento Summary Tiles", "Tiada Canvas dijumpai dalam scene ini.", "OK");
            return;
        }

        Transform mainMenu = canvas.transform.Find("Panel_MainMenu");
        if (mainMenu == null)
        {
            EditorUtility.DisplayDialog("PMJWay Bento Summary Tiles", "Panel_MainMenu tidak dijumpai di bawah Canvas.", "OK");
            return;
        }

        Transform contentRoot = mainMenu.Find("Scroll_MainMenu/Viewport/Content");
        if (contentRoot == null) contentRoot = mainMenu;

        // Remove previous copies so re-running never duplicates
        Transform existing = contentRoot.Find(SectionName);
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing.gameObject);
        }
        if (contentRoot != mainMenu)
        {
            Transform existingOuter = mainMenu.Find(SectionName);
            if (existingOuter != null)
            {
                Undo.DestroyObjectImmediate(existingOuter.gameObject);
            }
        }

        // Calculate clean Y placement right below Card_TodaysTimetable
        float targetY = -1216f;
        Transform timetableCard = contentRoot.Find("Card_TodaysTimetable");
        if (timetableCard == null && contentRoot != mainMenu) timetableCard = mainMenu.Find("Card_TodaysTimetable");
        if (timetableCard != null)
        {
            RectTransform tRt = timetableCard.GetComponent<RectTransform>();
            if (tRt != null)
            {
                targetY = tRt.anchoredPosition.y - tRt.sizeDelta.y - 28f;
            }
        }

        Sprite roundedCard = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_28", 128, 28);
        Sprite borderCard = RoundedUiSpriteUtility.GetOrCreateRoundedBorderSprite("UI_Border_28", 128, 28, 3f);
        Sprite roundedBadge = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_16", 64, 16);
        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);
        Sprite starIcon = RoundedUiSpriteUtility.GetOrCreateIconSprite("Star");
        Sprite calIcon = RoundedUiSpriteUtility.GetOrCreateIconSprite("Calendar");

        bool light = ThemeManager.UseLightTheme;
        ThemeManager theme = Object.FindAnyObjectByType<ThemeManager>();

        // Root 2-column horizontal container
        GameObject root = new GameObject(SectionName, typeof(RectTransform));
        root.layer = contentRoot.gameObject.layer;
        Undo.RegisterCreatedObjectUndo(root, "Create Section_BentoSummary");
        root.transform.SetParent(contentRoot, false);

        RectTransform rootRt = root.GetComponent<RectTransform>();
        rootRt.anchorMin = new Vector2(0f, 1f);
        rootRt.anchorMax = new Vector2(1f, 1f);
        rootRt.pivot = new Vector2(0.5f, 1f);
        rootRt.anchoredPosition = new Vector2(0f, targetY);
        rootRt.sizeDelta = new Vector2(-96f, 292f); // 48px left/right margins (16dp)

        HorizontalLayoutGroup hlg = root.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 24f; // 8dp crisp gap
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        // Build Left Tile: Favorites
        TileRefs favTile = CreateBentoTile(
            "Tile_Favorites",
            root.transform,
            roundedCard,
            borderCard,
            roundedBadge,
            pillSprite,
            starIcon,
            AccentAmber,
            new Color(AccentAmber.r, AccentAmber.g, AccentAmber.b, 0.18f),
            "KEGEMARAN",
            "0 Lokasi",
            "Tap untuk navigasi",
            showBadge: true,
            light,
            theme);

        // Build Right Tile: Next Class
        TileRefs nextTile = CreateBentoTile(
            "Tile_NextClass",
            root.transform,
            roundedCard,
            borderCard,
            roundedBadge,
            pillSprite,
            calIcon,
            AccentCyan,
            new Color(AccentCyan.r, AccentCyan.g, AccentCyan.b, 0.16f),
            "KELAS SETERUSNYA",
            "Tiada Kelas",
            "Tap urus jadual",
            showBadge: false,
            light,
            theme);

        // Wire BentoSummaryController
        BentoSummaryController ctrl = root.AddComponent<BentoSummaryController>();
        ctrl.favoritesButton = favTile.button;
        ctrl.favoritesLabelText = favTile.label;
        ctrl.favoritesValueText = favTile.value;
        ctrl.favoritesSubText = favTile.sub;
        ctrl.favoritesBadgeText = favTile.badge;

        ctrl.nextClassButton = nextTile.button;
        ctrl.nextClassLabelText = nextTile.label;
        ctrl.nextClassValueText = nextTile.value;
        ctrl.nextClassSubText = nextTile.sub;

        ctrl.userService = Object.FindAnyObjectByType<FirebaseUserService>();
        ctrl.bottomNav = Object.FindAnyObjectByType<BottomNavBarController>();

        // Gently shift Btn_StartNavigation below Bento tiles if it would overlap
        Transform startBtn = contentRoot.Find("Btn_StartNavigation");
        if (startBtn == null) startBtn = contentRoot.Find("Btn_StartNavigation ");
        if (startBtn == null && contentRoot != mainMenu) startBtn = mainMenu.Find("Btn_StartNavigation");
        if (startBtn == null && contentRoot != mainMenu) startBtn = mainMenu.Find("Btn_StartNavigation ");
        if (startBtn != null)
        {
            RectTransform sbRt = startBtn.GetComponent<RectTransform>();
            float minStartY = targetY - 292f - 28f;
            if (sbRt != null && sbRt.anchoredPosition.y > minStartY)
            {
                Undo.RecordObject(sbRt, "Shift Btn_StartNavigation below Bento tiles");
                sbRt.anchoredPosition = new Vector2(sbRt.anchoredPosition.x, minStartY);
                EditorUtility.SetDirty(sbRt);
            }
        }

        if (theme != null)
        {
            EditorUtility.SetDirty(theme);
        }

        EditorUtility.SetDirty(root);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = root;

        if (!showDialog) return;
        EditorUtility.DisplayDialog(
            "PMJWay Bento Summary Tiles",
            "Siap! Kad Bento 'Kegemaran' & 'Kelas Seterusnya' telah ditambah di bawah Jadual Hari Ini.\n\nSila tekan Ctrl+S untuk simpan scene!",
            "OK");
    }

    private struct TileRefs
    {
        public Button button;
        public TMP_Text label;
        public TMP_Text value;
        public TMP_Text sub;
        public TMP_Text badge;
    }

    private static TileRefs CreateBentoTile(
        string name,
        Transform parent,
        Sprite cardSprite,
        Sprite borderSprite,
        Sprite badgeIconBg,
        Sprite pillSprite,
        Sprite iconSprite,
        Color iconColor,
        Color iconBgColor,
        string labelStr,
        string valueStr,
        string subStr,
        bool showBadge,
        bool light,
        ThemeManager theme)
    {
        GameObject tile = new GameObject(name, typeof(RectTransform));
        tile.layer = parent.gameObject.layer;
        tile.transform.SetParent(parent, false);

        Image bg = tile.AddComponent<Image>();
        bg.sprite = cardSprite;
        bg.type = Image.Type.Sliced;
        bg.color = light ? LightCard : DarkCard;
        bg.raycastTarget = true;

        Button btn = tile.AddComponent<Button>();
        btn.targetGraphic = bg;
        tile.AddComponent<UiButtonBounce>();

        if (theme != null && !theme.cardSurfaces.Contains(bg))
            theme.cardSurfaces.Add(bg);

        // Crisp hairline border overlay (ignoreLayout so VerticalLayoutGroup doesn't squash it into a row)
        GameObject border = new GameObject("Border", typeof(RectTransform));
        border.layer = tile.layer;
        border.transform.SetParent(tile.transform, false);
        RectTransform brt = border.GetComponent<RectTransform>();
        brt.anchorMin = Vector2.zero;
        brt.anchorMax = Vector2.one;
        brt.offsetMin = Vector2.zero;
        brt.offsetMax = Vector2.zero;
        Image bImg = border.AddComponent<Image>();
        bImg.sprite = borderSprite;
        bImg.type = Image.Type.Sliced;
        bImg.color = light ? LightBorder : DarkBorder;
        bImg.raycastTarget = false;
        LayoutElement bLe = border.AddComponent<LayoutElement>();
        bLe.ignoreLayout = true;
        if (theme != null && !theme.borderImages.Contains(bImg))
            theme.borderImages.Add(bImg);

        // Inner vertical content layout
        VerticalLayoutGroup vl = tile.AddComponent<VerticalLayoutGroup>();
        vl.padding = new RectOffset(30, 30, 26, 26);
        vl.spacing = 8f;
        vl.childAlignment = TextAnchor.UpperLeft;
        vl.childControlWidth = true;
        vl.childControlHeight = true; // honour LayoutElement heights (fixes overflowing text)
        vl.childForceExpandWidth = true;
        vl.childForceExpandHeight = false;

        // Top row: icon badge + optional sync pill or chevron
        GameObject topRow = new GameObject("TopRow", typeof(RectTransform));
        topRow.layer = tile.layer;
        topRow.transform.SetParent(tile.transform, false);
        LayoutElement trLe = topRow.AddComponent<LayoutElement>();
        trLe.preferredHeight = 72f;
        trLe.flexibleHeight = 0f;

        HorizontalLayoutGroup topHl = topRow.AddComponent<HorizontalLayoutGroup>();
        topHl.childAlignment = TextAnchor.MiddleLeft;
        topHl.childControlWidth = true;
        topHl.childControlHeight = true;
        topHl.childForceExpandWidth = false;
        topHl.childForceExpandHeight = false;

        GameObject iconBox = new GameObject("IconBadge", typeof(RectTransform));
        iconBox.layer = tile.layer;
        iconBox.transform.SetParent(topRow.transform, false);
        RectTransform ibRt = iconBox.GetComponent<RectTransform>();
        ibRt.sizeDelta = new Vector2(70f, 70f);
        SetFixedSize(iconBox, 70f, 70f);
        Image ibImg = iconBox.AddComponent<Image>();
        ibImg.sprite = badgeIconBg;
        ibImg.type = Image.Type.Sliced;
        ibImg.color = iconBgColor;
        ibImg.raycastTarget = false;

        GameObject iconObj = new GameObject("Icon", typeof(RectTransform));
        iconObj.layer = tile.layer;
        iconObj.transform.SetParent(iconBox.transform, false);
        RectTransform icRt = iconObj.GetComponent<RectTransform>();
        icRt.anchorMin = new Vector2(0.5f, 0.5f);
        icRt.anchorMax = new Vector2(0.5f, 0.5f);
        icRt.sizeDelta = new Vector2(40f, 40f);
        Image icImg = iconObj.AddComponent<Image>();
        icImg.sprite = iconSprite;
        icImg.preserveAspect = true;
        icImg.color = iconColor;
        icImg.raycastTarget = false;

        TMP_Text badgeTmp = null;
        GameObject spacer = new GameObject("Spacer", typeof(RectTransform));
        spacer.layer = tile.layer;
        spacer.transform.SetParent(topRow.transform, false);
        LayoutElement spLe = spacer.AddComponent<LayoutElement>();
        spLe.flexibleWidth = 1f;

        if (showBadge)
        {
            GameObject badgeObj = new GameObject("StatusBadge", typeof(RectTransform));
            badgeObj.layer = tile.layer;
            badgeObj.transform.SetParent(topRow.transform, false);
            RectTransform bdRt = badgeObj.GetComponent<RectTransform>();
            bdRt.sizeDelta = new Vector2(120f, 46f);
            SetFixedSize(badgeObj, 120f, 46f);
            Image bdImg = badgeObj.AddComponent<Image>();
            bdImg.sprite = pillSprite;
            bdImg.type = Image.Type.Sliced;
            bdImg.color = new Color(AccentEmerald.r, AccentEmerald.g, AccentEmerald.b, 0.18f);
            bdImg.raycastTarget = false;

            badgeTmp = CreateText("Text_Badge", badgeObj.transform, "Lokal", 24f, FontStyles.Bold, AccentEmerald, 46f, TextAlignmentOptions.Center);
            RectTransform btRt = badgeTmp.GetComponent<RectTransform>();
            btRt.anchorMin = Vector2.zero;
            btRt.anchorMax = Vector2.one;
            btRt.offsetMin = Vector2.zero;
            btRt.offsetMax = Vector2.zero;
        }
        else
        {
            TMP_Text chevronTmp = CreateText("Text_Chevron", topRow.transform, ">", 36f, FontStyles.Bold, AccentCyan, 48f, TextAlignmentOptions.MidlineRight);
            SetFixedSize(chevronTmp.gameObject, 40f, 48f);
        }

        Color mutedCol = light ? LightMuted : DarkMuted;
        Color primaryCol = light ? new Color32(11, 25, 44, 255) : Color.white;

        TMP_Text lbl = CreateText("Text_Label", tile.transform, labelStr, 24f, FontStyles.Bold, mutedCol, 32f, TextAlignmentOptions.MidlineLeft);
        TMP_Text val = CreateText("Text_Value", tile.transform, valueStr, 44f, FontStyles.Bold, primaryCol, 56f, TextAlignmentOptions.MidlineLeft);
        TMP_Text sub = CreateText("Text_Sub", tile.transform, subStr, 26f, FontStyles.Normal, mutedCol, 36f, TextAlignmentOptions.MidlineLeft);

        if (theme != null)
        {
            if (!theme.mutedTexts.Contains(lbl)) theme.mutedTexts.Add(lbl);
            if (!theme.primaryTexts.Contains(val)) theme.primaryTexts.Add(val);
            if (!theme.mutedTexts.Contains(sub)) theme.mutedTexts.Add(sub);
        }

        border.transform.SetAsLastSibling();

        return new TileRefs
        {
            button = btn,
            label = lbl,
            value = val,
            sub = sub,
            badge = badgeTmp
        };
    }

    private static void SetFixedSize(GameObject go, float w, float h)
    {
        LayoutElement le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        le.minWidth = w;
        le.preferredWidth = w;
        le.minHeight = h;
        le.preferredHeight = h;
        le.flexibleWidth = 0f;
        le.flexibleHeight = 0f;
    }

    private static TMP_Text CreateText(string name, Transform parent, string text, float size, FontStyles style, Color color, float height, TextAlignmentOptions align)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.layer = parent.gameObject.layer;
        obj.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Truncate;
        tmp.raycastTarget = false;

        LayoutElement le = obj.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.flexibleHeight = 0f;
        return tmp;
    }
}
#endif
