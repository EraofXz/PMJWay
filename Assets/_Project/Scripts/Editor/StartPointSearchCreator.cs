#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click idempotent Editor builder that adds a sleek Search button beside Dropdown_StartPoint
/// (next to Btn_ScanLocation) and builds Panel_StartPointSearchModal for instant room-to-room
/// Start Point lookup (e.g. TEC 3, BK10, Makmal FIT 1).
/// </summary>
public static class StartPointSearchCreator
{
    private static readonly Color CardSurface = new Color32(19, 38, 66, 255);
    private static readonly Color RowSurface = new Color32(27, 50, 82, 255);
    private static readonly Color BorderSubtle = new Color32(255, 255, 255, 28);
    private static readonly Color AccentCyan = new Color32(0, 229, 255, 255);
    private static readonly Color TextPrimary = Color.white;
    private static readonly Color TextMuted = new Color32(148, 163, 184, 255);
    private static readonly Color TextDark = new Color32(11, 25, 44, 255);

    [MenuItem("PMJWay/UI/Add Start Point Search Button & Modal")]
    public static void BuildStartPointSearch()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("PMJWay Start Search", "Sila hentikan Play Mode dahulu.", "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("PMJWay Start Search", "Tiada Canvas dijumpai dalam scene.", "OK");
            return;
        }

        Transform mainMenu = canvas.transform.Find("Panel_MainMenu");
        Transform contentRoot = mainMenu != null ? mainMenu.Find("Scroll_MainMenu/Viewport/Content") : null;
        if (contentRoot == null) contentRoot = mainMenu;

        Transform startDd = contentRoot != null ? contentRoot.Find("Dropdown_StartPoint") : null;
        if (startDd == null)
        {
            EditorUtility.DisplayDialog("PMJWay Start Search", "Dropdown_StartPoint tidak dijumpai dalam Panel_MainMenu.", "OK");
            return;
        }

        // Remove previous instances cleanly (idempotent)
        Transform oldBtn = contentRoot.Find("Btn_SearchStartPoint");
        if (oldBtn != null) Undo.DestroyObjectImmediate(oldBtn.gameObject);

        Transform oldModal = canvas.transform.Find("Panel_StartPointSearchModal");
        if (oldModal != null) Undo.DestroyObjectImmediate(oldModal.gameObject);

        Transform oldMgr = canvas.transform.Find("Manager_StartPointSearch");
        if (oldMgr != null) Undo.DestroyObjectImmediate(oldMgr.gameObject);

        Sprite cardSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_28", 128, 28);
        Sprite borderSprite = RoundedUiSpriteUtility.GetOrCreateRoundedBorderSprite("UI_Border_28", 128, 28, 3f);
        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);
        Sprite rowSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_16", 64, 16);
        Sprite searchIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/UI/UI_Icon_Search.png")
                            ?? RoundedUiSpriteUtility.GetOrCreateIconSprite("Search");

        // 1. Place sleek Search button right beside Btn_ScanLocation on the Start Point row
        RectTransform startRt = startDd.GetComponent<RectTransform>();
        Transform scanBtn = contentRoot.Find("Btn_ScanLocation");

        GameObject searchBtnObj = CreateObj("Btn_SearchStartPoint", contentRoot);
        Undo.RegisterCreatedObjectUndo(searchBtnObj, "Create Btn_SearchStartPoint");
        RectTransform sbRt = searchBtnObj.GetComponent<RectTransform>();
        sbRt.anchorMin = new Vector2(1f, 1f);
        sbRt.anchorMax = new Vector2(1f, 1f);
        sbRt.pivot = new Vector2(1f, 1f);

        if (scanBtn != null)
        {
            RectTransform scanRt = scanBtn.GetComponent<RectTransform>();
            float btnSize = Mathf.Max(84f, scanRt.sizeDelta.y);
            sbRt.sizeDelta = new Vector2(btnSize, btnSize);
            // Sit cleanly to the left of Btn_ScanLocation with 12px gap
            sbRt.anchoredPosition = new Vector2(scanRt.anchoredPosition.x - scanRt.sizeDelta.x - 12f, scanRt.anchoredPosition.y);
        }
        else
        {
            sbRt.sizeDelta = new Vector2(92f, 92f);
            sbRt.anchoredPosition = new Vector2(-62f, startRt.anchoredPosition.y - 14f);
        }

        Image sbImg = searchBtnObj.AddComponent<Image>();
        sbImg.sprite = pillSprite;
        sbImg.type = Image.Type.Sliced;
        sbImg.color = AccentCyan;

        Button sbBtn = searchBtnObj.AddComponent<Button>();
        sbBtn.targetGraphic = sbImg;
        searchBtnObj.AddComponent<UiButtonBounce>();

        if (searchIcon != null)
        {
            GameObject iconObj = CreateObj("Icon_Search", searchBtnObj.transform);
            RectTransform icRt = iconObj.GetComponent<RectTransform>();
            icRt.anchorMin = icRt.anchorMax = new Vector2(0.5f, 0.5f);
            icRt.sizeDelta = new Vector2(44f, 44f);
            Image icImg = iconObj.AddComponent<Image>();
            icImg.sprite = searchIcon;
            icImg.preserveAspect = true;
            icImg.color = TextDark;
            icImg.raycastTarget = false;
        }
        else
        {
            TMP_Text fallbackTxt = CreateText("Label", searchBtnObj.transform, "Cari", 24f, FontStyles.Bold, TextDark, TextAlignmentOptions.Center);
            StretchFull(fallbackTxt.GetComponent<RectTransform>());
        }

        // Reserve extra right padding on Dropdown_StartPoint caption so long names never overlap the Search + Scan buttons
        TMP_Dropdown ddComp = startDd.GetComponent<TMP_Dropdown>();
        if (ddComp != null && ddComp.captionText != null)
        {
            RectTransform capRt = ddComp.captionText.rectTransform;
            Undo.RecordObject(capRt, "Adjust Dropdown_StartPoint right padding");
            capRt.offsetMax = new Vector2(Mathf.Min(capRt.offsetMax.x, -230f), capRt.offsetMax.y);
            EditorUtility.SetDirty(capRt);
        }

        // Place button right after Dropdown_StartPoint so it renders cleanly on top of the pill
        searchBtnObj.transform.SetSiblingIndex(startDd.GetSiblingIndex() + 1);

        // 2. Build full-screen searchable Start Point Modal under Canvas
        GameObject modal = CreateObj("Panel_StartPointSearchModal", canvas.transform);
        Undo.RegisterCreatedObjectUndo(modal, "Create Panel_StartPointSearchModal");
        StretchFull(modal.GetComponent<RectTransform>());
        Image modalDim = modal.AddComponent<Image>();
        modalDim.color = new Color(0.02f, 0.05f, 0.1f, 0.88f);
        modalDim.raycastTarget = true;

        GameObject card = CreateObj("Card", modal.transform);
        RectTransform cRt = card.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0.05f, 0.10f);
        cRt.anchorMax = new Vector2(0.95f, 0.90f);
        cRt.offsetMin = cRt.offsetMax = Vector2.zero;
        Image cBg = card.AddComponent<Image>();
        cBg.sprite = cardSprite;
        cBg.type = Image.Type.Sliced;
        cBg.color = CardSurface;

        GameObject border = CreateObj("Border", card.transform);
        StretchFull(border.GetComponent<RectTransform>());
        Image bImg = border.AddComponent<Image>();
        bImg.sprite = borderSprite;
        bImg.type = Image.Type.Sliced;
        bImg.color = BorderSubtle;
        bImg.raycastTarget = false;
        border.AddComponent<LayoutElement>().ignoreLayout = true;

        VerticalLayoutGroup vl = card.AddComponent<VerticalLayoutGroup>();
        vl.padding = new RectOffset(32, 32, 32, 32);
        vl.spacing = 20f;
        vl.childControlWidth = true;
        vl.childControlHeight = true;
        vl.childForceExpandWidth = true;
        vl.childForceExpandHeight = false;

        // Header (strict fixed height so VerticalLayoutGroup never stretches it)
        GameObject header = CreateObj("Header", card.transform);
        LayoutElement hdrLe = header.AddComponent<LayoutElement>();
        hdrLe.minHeight = 84f;
        hdrLe.preferredHeight = 84f;
        hdrLe.flexibleHeight = 0f;
        HorizontalLayoutGroup hhl = header.AddComponent<HorizontalLayoutGroup>();
        hhl.spacing = 14f;
        hhl.childAlignment = TextAnchor.MiddleLeft;
        hhl.childControlWidth = true;
        hhl.childControlHeight = true;
        hhl.childForceExpandWidth = false;
        hhl.childForceExpandHeight = true;

        TMP_Text titleTxt = CreateText("Text_Title", header.transform, "Cari Lokasi Mula", 42f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.MidlineLeft);
        titleTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        GameObject closeObj = CreateObj("Btn_Close", header.transform);
        LayoutElement clLe = closeObj.AddComponent<LayoutElement>();
        clLe.minWidth = 160f;
        clLe.preferredWidth = 160f;
        clLe.flexibleWidth = 0f;
        Image clBg = closeObj.AddComponent<Image>();
        clBg.sprite = pillSprite;
        clBg.type = Image.Type.Sliced;
        clBg.color = RowSurface;
        Button closeBtn = closeObj.AddComponent<Button>();
        closeBtn.targetGraphic = clBg;
        closeObj.AddComponent<UiButtonBounce>();
        TMP_Text closeTxt = CreateText("Label", closeObj.transform, "Tutup", 28f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center);
        StretchFull(closeTxt.GetComponent<RectTransform>());

        // Search input row (strict fixed height)
        GameObject searchRow = CreateObj("Row_SearchInput", card.transform);
        LayoutElement srRowLe = searchRow.AddComponent<LayoutElement>();
        srRowLe.minHeight = 96f;
        srRowLe.preferredHeight = 96f;
        srRowLe.flexibleHeight = 0f;
        HorizontalLayoutGroup shl = searchRow.AddComponent<HorizontalLayoutGroup>();
        shl.spacing = 12f;
        shl.childControlWidth = true;
        shl.childControlHeight = true;
        shl.childForceExpandWidth = false;
        shl.childForceExpandHeight = true;

        TMP_InputField inputField = CreateSearchInput(searchRow.transform, rowSprite, out Image inputBg);
        inputField.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        GameObject clearObj = CreateObj("Btn_Clear", searchRow.transform);
        LayoutElement clrLe = clearObj.AddComponent<LayoutElement>();
        clrLe.minWidth = 96f;
        clrLe.preferredWidth = 96f;
        clrLe.flexibleWidth = 0f;
        Image clrBg = clearObj.AddComponent<Image>();
        clrBg.sprite = rowSprite;
        clrBg.type = Image.Type.Sliced;
        clrBg.color = RowSurface;
        Button clearBtn = clearObj.AddComponent<Button>();
        clearBtn.targetGraphic = clrBg;
        TMP_Text clrTxt = CreateText("Label", clearObj.transform, "X", 30f, FontStyles.Bold, TextMuted, TextAlignmentOptions.Center);
        StretchFull(clrTxt.GetComponent<RectTransform>());

        // Result count label (strict fixed height)
        TMP_Text countTxt = CreateText("Text_Count", card.transform, "Taip nama bilik untuk tapis...", 24f, FontStyles.Normal, TextMuted, TextAlignmentOptions.MidlineLeft);
        LayoutElement cntTxtLe = countTxt.gameObject.AddComponent<LayoutElement>();
        cntTxtLe.minHeight = 38f;
        cntTxtLe.preferredHeight = 38f;
        cntTxtLe.flexibleHeight = 0f;

        // Scrollable results list (takes ALL remaining vertical height!)
        GameObject scrollObj = CreateObj("Scroll_Results", card.transform);
        LayoutElement scLe = scrollObj.AddComponent<LayoutElement>();
        scLe.minHeight = 200f;
        scLe.preferredHeight = 0f;
        scLe.flexibleHeight = 1f;
        Image scBg = scrollObj.AddComponent<Image>();
        scBg.color = new Color(0f, 0f, 0f, 0f);
        ScrollRect sr = scrollObj.AddComponent<ScrollRect>();
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Elastic;

        GameObject viewport = CreateObj("Viewport", scrollObj.transform);
        StretchFull(viewport.GetComponent<RectTransform>());
        viewport.AddComponent<RectMask2D>();
        sr.viewport = viewport.GetComponent<RectTransform>();

        GameObject content = CreateObj("Content", viewport.transform);
        RectTransform cntRt = content.GetComponent<RectTransform>();
        cntRt.anchorMin = new Vector2(0f, 1f);
        cntRt.anchorMax = new Vector2(1f, 1f);
        cntRt.pivot = new Vector2(0.5f, 1f);
        cntRt.anchoredPosition = Vector2.zero;
        cntRt.sizeDelta = Vector2.zero;
        VerticalLayoutGroup cvl = content.AddComponent<VerticalLayoutGroup>();
        cvl.spacing = 14f;
        cvl.padding = new RectOffset(4, 4, 4, 16);
        cvl.childControlWidth = true;
        cvl.childControlHeight = true;
        cvl.childForceExpandWidth = true;
        cvl.childForceExpandHeight = false;
        ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        sr.content = cntRt;

        // Row template (thumb-friendly 112px tall)
        GameObject rowTpl = CreateObj("Row_Template", content.transform);
        rowTpl.AddComponent<LayoutElement>().preferredHeight = 112f;
        Image rBg = rowTpl.AddComponent<Image>();
        rBg.sprite = rowSprite;
        rBg.type = Image.Type.Sliced;
        rBg.color = RowSurface;
        Button rBtn = rowTpl.AddComponent<Button>();
        rBtn.targetGraphic = rBg;
        rowTpl.AddComponent<UiButtonBounce>();

        VerticalLayoutGroup rvl = rowTpl.AddComponent<VerticalLayoutGroup>();
        rvl.padding = new RectOffset(24, 24, 14, 14);
        rvl.spacing = 4f;
        rvl.childControlWidth = true;
        rvl.childControlHeight = true;
        rvl.childForceExpandWidth = true;
        rvl.childForceExpandHeight = false;

        TMP_Text rName = CreateText("Text_Name", rowTpl.transform, "TEC 3", 32f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.MidlineLeft);
        rName.overflowMode = TextOverflowModes.Truncate;
        rName.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;

        TMP_Text rMeta = CreateText("Text_Meta", rowTpl.transform, "Blok JTMK - Aras 1", 24f, FontStyles.Normal, TextMuted, TextAlignmentOptions.MidlineLeft);
        rMeta.overflowMode = TextOverflowModes.Truncate;
        rMeta.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;
        rowTpl.SetActive(false);

        TMP_Text emptyTxt = CreateText("Text_Empty", content.transform, "Tiada lokasi mula ditemui.", 28f, FontStyles.Normal, TextMuted, TextAlignmentOptions.Center);
        emptyTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 80f;
        emptyTxt.gameObject.SetActive(false);

        border.transform.SetAsLastSibling();
        modal.SetActive(false);

        // 3. Always-active manager under Canvas
        GameObject mgrObj = CreateObj("Manager_StartPointSearch", canvas.transform);
        Undo.RegisterCreatedObjectUndo(mgrObj, "Create Manager_StartPointSearch");
        StartPointSearchModalController ctrl = mgrObj.AddComponent<StartPointSearchModalController>();
        ctrl.navigationUI = Object.FindAnyObjectByType<NavigationUIController>(FindObjectsInactive.Include);
        ctrl.openSearchButton = sbBtn;
        ctrl.modalPanel = modal;
        ctrl.modalCardBg = cBg;
        ctrl.modalCardBorder = bImg;
        ctrl.titleText = titleTxt;
        ctrl.closeButton = closeBtn;
        ctrl.closeButtonBg = clBg;
        ctrl.closeButtonText = closeTxt;
        ctrl.searchInput = inputField;
        ctrl.searchInputBg = inputBg;
        ctrl.clearSearchButton = clearBtn;
        ctrl.clearButtonBg = clrBg;
        ctrl.clearButtonText = clrTxt;
        ctrl.resultCountText = countTxt;
        ctrl.resultsContent = content.transform;
        ctrl.resultRowTemplate = rowTpl;
        ctrl.emptyText = emptyTxt;
        EditorUtility.SetDirty(ctrl);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog(
            "PMJWay Start Search Siap!",
            "• Butang Search (kanta pembesar cyan) ditambah di sebelah Dropdown_StartPoint!\n" +
            "• Modal Carian Lokasi Mula (sokong singkatan BK10, TEC 3, MK, dll.) dicipta!\n\n" +
            "Tekan Ctrl+S untuk simpan scene.",
            "OK");
    }

    private static TMP_InputField CreateSearchInput(Transform parent, Sprite sprite, out Image bgOut)
    {
        GameObject obj = CreateObj("Input_SearchStart", parent);
        bgOut = obj.AddComponent<Image>();
        bgOut.sprite = sprite;
        bgOut.type = Image.Type.Sliced;
        bgOut.color = RowSurface;

        GameObject textArea = CreateObj("Text Area", obj.transform);
        RectTransform taRt = textArea.GetComponent<RectTransform>();
        taRt.anchorMin = Vector2.zero;
        taRt.anchorMax = Vector2.one;
        taRt.offsetMin = new Vector2(24f, 12f);
        taRt.offsetMax = new Vector2(-24f, -12f);
        textArea.AddComponent<RectMask2D>();

        TMP_Text ph = CreateText("Placeholder", textArea.transform, "Taip bilik (cth: TEC 3, BK10, Surau)...", 28f, FontStyles.Normal, TextMuted, TextAlignmentOptions.MidlineLeft);
        StretchFull(ph.GetComponent<RectTransform>());

        TMP_Text txt = CreateText("Text", textArea.transform, string.Empty, 30f, FontStyles.Normal, TextPrimary, TextAlignmentOptions.MidlineLeft);
        StretchFull(txt.GetComponent<RectTransform>());

        TMP_InputField field = obj.AddComponent<TMP_InputField>();
        field.textViewport = taRt;
        field.placeholder = ph;
        field.textComponent = txt;
        field.lineType = TMP_InputField.LineType.SingleLine;
        return field;
    }

    private static GameObject CreateObj(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return go;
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
