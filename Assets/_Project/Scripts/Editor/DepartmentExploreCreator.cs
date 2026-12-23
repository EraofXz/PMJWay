#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click Editor tool that replaces the old block-by-block carousel with Khairul's
/// Department-based Explore section ("Terokai Ikut Jabatan": Semua, JTMK, JKE, JP, Kemudahan)
/// plus horizontal room/lab cards. Safely hides Section_BlockCarousel (non-destructive).
/// </summary>
public static class DepartmentExploreCreator
{
    private const string SectionName = "Section_DepartmentExplore";

    private static readonly Color DarkCard = new Color32(19, 38, 66, 255);        // #132642
    private static readonly Color DarkBorder = new Color32(255, 255, 255, 22);
    private static readonly Color DarkMuted = new Color32(148, 163, 184, 255);    // #94A3B8
    private static readonly Color AccentCyan = new Color32(0, 229, 255, 255);     // #00E5FF

    [MenuItem("PMJWay/UI/Replace Block Carousel with Explore by Department")]
    public static void BuildDepartmentExplore()
    {
        Build(true);
    }

    internal static void Build(bool showDialog)
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Explore by Department",
                "Sila hentikan Play Mode dahulu supaya perubahan kekal disimpan.",
                "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("PMJWay Explore by Department", "Tiada Canvas dijumpai dalam scene ini.", "OK");
            return;
        }

        Transform mainMenu = canvas.transform.Find("Panel_MainMenu");
        if (mainMenu == null)
        {
            EditorUtility.DisplayDialog("PMJWay Explore by Department", "Panel_MainMenu tidak dijumpai di bawah Canvas.", "OK");
            return;
        }

        Transform contentRoot = mainMenu.Find("Scroll_MainMenu/Viewport/Content");
        if (contentRoot == null) contentRoot = mainMenu;

        // Safely hide old Block Carousel instead of deleting it
        float targetY = -748f;
        Transform oldCarousel = contentRoot.Find("Section_BlockCarousel");
        if (oldCarousel == null && contentRoot != mainMenu) oldCarousel = mainMenu.Find("Section_BlockCarousel");
        if (oldCarousel != null)
        {
            RectTransform oldRt = oldCarousel.GetComponent<RectTransform>();
            if (oldRt != null) targetY = oldRt.anchoredPosition.y;
            Undo.RecordObject(oldCarousel.gameObject, "Hide old Section_BlockCarousel");
            oldCarousel.gameObject.SetActive(false);
        }

        // Remove previous copies from both mainMenu and contentRoot so re-running is 100% idempotent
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

        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);
        Sprite borderPill = RoundedUiSpriteUtility.GetOrCreateRoundedBorderSprite("UI_Border_Pill_56", 128, 56, 3f);
        Sprite roundedCard = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_28", 128, 28);
        Sprite borderCard = RoundedUiSpriteUtility.GetOrCreateRoundedBorderSprite("UI_Border_28", 128, 28, 3f);

        // Root vertical section
        GameObject root = new GameObject(SectionName, typeof(RectTransform));
        root.layer = contentRoot.gameObject.layer;
        Undo.RegisterCreatedObjectUndo(root, "Create Section_DepartmentExplore");
        root.transform.SetParent(contentRoot, false);

        RectTransform rootRt = root.GetComponent<RectTransform>();
        rootRt.anchorMin = new Vector2(0f, 1f);
        rootRt.anchorMax = new Vector2(1f, 1f);
        rootRt.pivot = new Vector2(0.5f, 1f);
        rootRt.anchoredPosition = new Vector2(0f, targetY);
        rootRt.sizeDelta = new Vector2(-96f, 386f);

        VerticalLayoutGroup rootVl = root.AddComponent<VerticalLayoutGroup>();
        rootVl.spacing = 16f;
        rootVl.childControlWidth = true;
        rootVl.childControlHeight = true; // honour LayoutElement heights (fixes squashed rows)
        rootVl.childForceExpandWidth = true;
        rootVl.childForceExpandHeight = false;

        // 1. Header Row
        GameObject headerRow = CreateObj("HeaderRow", root.transform);
        AddLayoutHeight(headerRow, 42f);
        HorizontalLayoutGroup hHl = headerRow.AddComponent<HorizontalLayoutGroup>();
        hHl.childAlignment = TextAnchor.MiddleLeft;
        hHl.childControlWidth = true;
        hHl.childControlHeight = true;
        hHl.childForceExpandWidth = true;

        TMP_Text titleTxt = CreateText("Text_SectionTitle", headerRow.transform, "TEROKAI IKUT JABATAN", 28f, FontStyles.Bold, DarkMuted, TextAlignmentOptions.MidlineLeft);
        titleTxt.characterSpacing = 2.0f;
        TMP_Text countTxt = CreateText("Text_Count", headerRow.transform, "106 lokasi", 28f, FontStyles.Bold, AccentCyan, TextAlignmentOptions.MidlineRight);

        // 2. Scrollable Filter Chip Strip (prevents narrow-screen overflow with larger readable chips)
        GameObject chipScrollObj = CreateObj("Scroll_FilterChips", root.transform);
        AddLayoutHeight(chipScrollObj, 76f);
        ScrollRect chipSr = chipScrollObj.AddComponent<ScrollRect>();
        chipSr.horizontal = true;
        chipSr.vertical = false;
        chipSr.movementType = ScrollRect.MovementType.Elastic;
        chipScrollObj.AddComponent<NestedScrollRectFix>();

        GameObject chipViewport = CreateObj("Viewport", chipScrollObj.transform);
        StretchFull(chipViewport.GetComponent<RectTransform>());
        chipViewport.AddComponent<RectMask2D>();
        chipSr.viewport = chipViewport.GetComponent<RectTransform>();

        GameObject chipContent = CreateObj("Content", chipViewport.transform);
        RectTransform ccRt = chipContent.GetComponent<RectTransform>();
        ccRt.anchorMin = new Vector2(0f, 0f);
        ccRt.anchorMax = new Vector2(0f, 1f);
        ccRt.pivot = new Vector2(0f, 0.5f);
        ccRt.offsetMin = Vector2.zero;
        ccRt.offsetMax = Vector2.zero;

        HorizontalLayoutGroup chipHl = chipContent.AddComponent<HorizontalLayoutGroup>();
        chipHl.spacing = 16f;
        chipHl.childAlignment = TextAnchor.MiddleLeft;
        chipHl.childControlWidth = false;
        chipHl.childControlHeight = false;
        chipHl.childForceExpandWidth = false;
        chipHl.childForceExpandHeight = false;

        ContentSizeFitter chipCsf = chipContent.AddComponent<ContentSizeFitter>();
        chipCsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        chipCsf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
        chipSr.content = ccRt;

        List<DepartmentExploreController.FilterChip> chipBindings = new List<DepartmentExploreController.FilterChip>();
        (DepartmentExploreController.DepartmentFilter filter, string label, float width)[] defs =
        {
            (DepartmentExploreController.DepartmentFilter.All, "Semua", 168f),
            (DepartmentExploreController.DepartmentFilter.JTMK, "JTMK", 152f),
            (DepartmentExploreController.DepartmentFilter.JKE, "JKE", 132f),
            (DepartmentExploreController.DepartmentFilter.JP, "JP", 114f),
            (DepartmentExploreController.DepartmentFilter.Facilities, "Kemudahan", 236f)
        };

        foreach (var d in defs)
        {
            GameObject chipObj = CreateObj($"Chip_{d.filter}", chipContent.transform);
            chipObj.GetComponent<RectTransform>().sizeDelta = new Vector2(d.width, 70f);
            SetFixedSize(chipObj, d.width, 70f);

            Image cBg = chipObj.AddComponent<Image>();
            cBg.sprite = pillSprite;
            cBg.type = Image.Type.Sliced;
            cBg.color = d.filter == DepartmentExploreController.DepartmentFilter.All ? AccentCyan : DarkCard;
            cBg.raycastTarget = true;

            Button cBtn = chipObj.AddComponent<Button>();
            cBtn.targetGraphic = cBg;
            chipObj.AddComponent<UiButtonBounce>();

            TMP_Text cLbl = CreateText(
                "Label",
                chipObj.transform,
                d.label,
                28f,
                FontStyles.Bold,
                d.filter == DepartmentExploreController.DepartmentFilter.All ? new Color32(11, 25, 44, 255) : DarkMuted,
                TextAlignmentOptions.Center);
            StretchFull(cLbl.GetComponent<RectTransform>());

            GameObject chipBorder = CreateObj("Border", chipObj.transform);
            StretchFull(chipBorder.GetComponent<RectTransform>());
            Image cbImg = chipBorder.AddComponent<Image>();
            cbImg.sprite = borderPill;
            cbImg.type = Image.Type.Sliced;
            cbImg.color = d.filter == DepartmentExploreController.DepartmentFilter.All
                ? new Color(0f, 0f, 0f, 0f)
                : DarkBorder;
            cbImg.raycastTarget = false;
            LayoutElement cbLe = chipBorder.AddComponent<LayoutElement>();
            cbLe.ignoreLayout = true;
            chipBorder.transform.SetAsLastSibling();

            chipBindings.Add(new DepartmentExploreController.FilterChip
            {
                filter = d.filter,
                button = cBtn,
                background = cBg,
                label = cLbl
            });
        }

        // 3. Horizontal ScrollView for Department Location Cards
        GameObject scrollObj = CreateObj("Scroll_DeptCards", root.transform);
        AddLayoutHeight(scrollObj, 236f);
        ScrollRect sr = scrollObj.AddComponent<ScrollRect>();
        sr.horizontal = true;
        sr.vertical = false;
        sr.movementType = ScrollRect.MovementType.Elastic;
        scrollObj.AddComponent<NestedScrollRectFix>();

        GameObject viewport = CreateObj("Viewport", scrollObj.transform);
        StretchFull(viewport.GetComponent<RectTransform>());
        viewport.AddComponent<RectMask2D>();
        sr.viewport = viewport.GetComponent<RectTransform>();

        GameObject content = CreateObj("Content", viewport.transform);
        RectTransform cRt = content.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0f, 0f);
        cRt.anchorMax = new Vector2(0f, 1f);
        cRt.pivot = new Vector2(0f, 0.5f);
        cRt.offsetMin = Vector2.zero;
        cRt.offsetMax = Vector2.zero;

        HorizontalLayoutGroup contentHl = content.AddComponent<HorizontalLayoutGroup>();
        contentHl.spacing = 22f;
        contentHl.childAlignment = TextAnchor.MiddleLeft;
        contentHl.childControlWidth = false;
        contentHl.childControlHeight = true;
        contentHl.childForceExpandWidth = false;
        contentHl.childForceExpandHeight = true;

        ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
        sr.content = cRt;

        // 4. Card Template (cloned dynamically at runtime)
        GameObject tpl = CreateObj("DeptCard_Template", content.transform);
        RectTransform tplRt = tpl.GetComponent<RectTransform>();
        tplRt.sizeDelta = new Vector2(480f, 226f);
        SetFixedSize(tpl, 480f, 226f);

        Image tplBg = tpl.AddComponent<Image>();
        tplBg.sprite = roundedCard;
        tplBg.type = Image.Type.Sliced;
        tplBg.color = DarkCard;
        tplBg.raycastTarget = true;

        Button tplBtn = tpl.AddComponent<Button>();
        tplBtn.targetGraphic = tplBg;
        tpl.AddComponent<UiButtonBounce>();

        // Crisp hairline border overlay (ignoreLayout so VerticalLayoutGroup doesn't squash it into a row)
        GameObject borderObj = CreateObj("Border", tpl.transform);
        StretchFull(borderObj.GetComponent<RectTransform>());
        Image bImg = borderObj.AddComponent<Image>();
        bImg.sprite = borderCard;
        bImg.type = Image.Type.Sliced;
        bImg.color = DarkBorder;
        bImg.raycastTarget = false;
        LayoutElement bLe = borderObj.AddComponent<LayoutElement>();
        bLe.ignoreLayout = true;

        VerticalLayoutGroup tplVl = tpl.AddComponent<VerticalLayoutGroup>();
        tplVl.padding = new RectOffset(30, 30, 26, 26);
        tplVl.spacing = 10f;
        tplVl.childControlWidth = true;
        tplVl.childControlHeight = true; // honour LayoutElement heights (fixes hidden badge/sub text)
        tplVl.childForceExpandWidth = true;
        tplVl.childForceExpandHeight = false;

        // TopRow inside card: DeptBadge + Go ->
        GameObject topRow = CreateObj("TopRow", tpl.transform);
        AddLayoutHeight(topRow, 48f);
        HorizontalLayoutGroup trHl = topRow.AddComponent<HorizontalLayoutGroup>();
        trHl.childAlignment = TextAnchor.MiddleLeft;
        trHl.childControlWidth = true;
        trHl.childControlHeight = true;
        trHl.childForceExpandWidth = false;
        trHl.childForceExpandHeight = false;

        GameObject badgeObj = CreateObj("DeptBadge", topRow.transform);
        SetFixedSize(badgeObj, 126f, 46f);
        Image bdImg = badgeObj.AddComponent<Image>();
        bdImg.sprite = pillSprite;
        bdImg.type = Image.Type.Sliced;
        bdImg.color = new Color32(6, 182, 212, 46);
        bdImg.raycastTarget = false;
        TMP_Text bdTxt = CreateText("Text", badgeObj.transform, "JTMK", 24f, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Center);
        StretchFull(bdTxt.GetComponent<RectTransform>());

        GameObject spacer = CreateObj("Spacer", topRow.transform);
        LayoutElement spLe = spacer.AddComponent<LayoutElement>();
        spLe.flexibleWidth = 1f;

        TMP_Text goTxt = CreateText("Text_Go", topRow.transform, "Go ->", 26f, FontStyles.Bold, AccentCyan, TextAlignmentOptions.MidlineRight);
        SetFixedSize(goTxt.gameObject, 112f, 46f);

        TMP_Text nameTxt = CreateText("Text_Name", tpl.transform, "Makmal FIS", 34f, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft);
        AddLayoutHeight(nameTxt.gameObject, 48f);
        nameTxt.overflowMode = TextOverflowModes.Truncate;
        nameTxt.textWrappingMode = TextWrappingModes.NoWrap;

        TMP_Text subTxt = CreateText("Text_Sub", tpl.transform, "Teknologi Maklumat", 26f, FontStyles.Normal, DarkMuted, TextAlignmentOptions.MidlineLeft);
        AddLayoutHeight(subTxt.gameObject, 36f);
        subTxt.overflowMode = TextOverflowModes.Truncate;
        subTxt.textWrappingMode = TextWrappingModes.NoWrap;

        borderObj.transform.SetAsLastSibling();
        tpl.SetActive(false);

        // Wire DepartmentExploreController
        DepartmentExploreController ctrl = root.AddComponent<DepartmentExploreController>();
        ctrl.locationLoader = Object.FindAnyObjectByType<FirebaseLocationLoader>();
        ctrl.navigationUI = Object.FindAnyObjectByType<NavigationUIController>();
        ctrl.sectionTitleText = titleTxt;
        ctrl.countLabelText = countTxt;
        ctrl.chips = chipBindings;
        ctrl.cardsContent = content.transform;
        ctrl.cardTemplate = tpl;
        ctrl.cardsScrollRect = sr;

        // Also update Start Location label wording per Khairul's feedback
        Transform lblStart = contentRoot.Find("Label_LokasiMula");
        if (lblStart == null && contentRoot != mainMenu) lblStart = mainMenu.Find("Label_LokasiMula");
        if (lblStart != null)
        {
            TMP_Text lsTxt = lblStart.GetComponent<TMP_Text>();
            if (lsTxt != null)
            {
                Undo.RecordObject(lsTxt, "Clarify Start Location label");
                lsTxt.text = "LOKASI MULA (KELAS / MAKMAL)";
                EditorUtility.SetDirty(lsTxt);
            }
        }

        EditorUtility.SetDirty(root);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = root;

        if (!showDialog) return;
        EditorUtility.DisplayDialog(
            "PMJWay Explore by Department",
            "Siap! 'Terokai Ikut Jabatan' (Semua, JTMK, JKE, JP, Kemudahan) dah ditambah & dihubungkan terus ke FirebaseLocationLoader!\n\nSila tekan Ctrl+S untuk simpan scene.",
            "OK");
    }

    private static GameObject CreateObj(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return go;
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

    private static void AddLayoutHeight(GameObject go, float h)
    {
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = h;
        le.flexibleHeight = 0f;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static TMP_Text CreateText(string name, Transform parent, string text, float size, FontStyles style, Color color, TextAlignmentOptions align)
    {
        GameObject obj = CreateObj(name, parent);
        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }
}
#endif
