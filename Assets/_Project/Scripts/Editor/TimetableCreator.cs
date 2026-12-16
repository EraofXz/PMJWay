#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click Unity Editor tool that replaces Text_LocationInfo on Panel_MainMenu with a
/// UUM Student 2.0-inspired "Today's Timetable / Jadual Hari Ini" card + interactive
/// Add/View/Delete Timetable Modal wired to TimetableController.
/// </summary>
public static class TimetableCreator
{
    private static readonly Color BgNavy = new Color32(11, 25, 44, 255);        // #0B192C
    private static readonly Color CardSurface = new Color32(19, 38, 66, 255);   // #132642
    private static readonly Color RowSurface = new Color32(27, 50, 82, 255);    // #1B3252
    private static readonly Color AccentCyan = new Color32(0, 229, 255, 255);   // #00E5FF
    private static readonly Color AccentAmber = new Color32(245, 158, 11, 255); // #F59E0B
    private static readonly Color AccentRed = new Color32(239, 68, 68, 255);    // #EF4444
    private static readonly Color TextDark = new Color32(11, 25, 44, 255);
    private static readonly Color TextDarkMuted = new Color32(30, 41, 59, 255);
    private static readonly Color TextMuted = new Color32(148, 163, 184, 255);

    [MenuItem("PMJWay/UI/Add Timetable Card & Modal")]
    public static void AddTimetableCardAndModal()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Timetable Builder",
                "Sila hentikan Play Mode dahulu supaya perubahan kekal disimpan.",
                "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("PMJWay Timetable Builder", "Tiada Canvas dijumpai dalam scene ini.", "OK");
            return;
        }

        Transform mainMenu = canvas.transform.Find("Panel_MainMenu");
        if (mainMenu == null)
        {
            EditorUtility.DisplayDialog("PMJWay Timetable Builder", "Panel_MainMenu tidak dijumpai.", "OK");
            return;
        }

        // Remove previous copies if rebuilding
        Transform oldCard = mainMenu.Find("Card_TodaysTimetable");
        if (oldCard != null) Undo.DestroyObjectImmediate(oldCard.gameObject);

        Transform oldModal = mainMenu.Find("Panel_TimetableModal");
        if (oldModal != null) Undo.DestroyObjectImmediate(oldModal.gameObject);

        // Hide Text_LocationInfo, Dropdown_Destination, Btn_OutdoorGps, and Text_GpsStatus cleanly
        HideIfPresent(mainMenu, "Text_LocationInfo");
        HideIfPresent(mainMenu, "Dropdown_Destination");
        HideIfPresent(mainMenu, "Btn_OutdoorGps");
        HideIfPresent(mainMenu, "Text_GpsStatus");

        Sprite cardSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_28", 128, 28);
        Sprite rowSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_20", 128, 20);
        Sprite badgeSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_16", 96, 16);
        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);

        // =========================================================================
        // 1. SUMMARY CARD ON MAIN MENU (UUM Student 2.0 inspired in PMJWay Amber!)
        // =========================================================================
        GameObject card = CreateUiObject("Card_TodaysTimetable", mainMenu);
        Undo.RegisterCreatedObjectUndo(card, "Create Card_TodaysTimetable");

        RectTransform cardRt = card.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0f, 1f);
        cardRt.anchorMax = new Vector2(1f, 1f);
        cardRt.pivot = new Vector2(0.5f, 1f);
        cardRt.anchoredPosition = new Vector2(0f, -864f); // Directly below Section_BlockCarousel
        cardRt.sizeDelta = new Vector2(-112f, 328f);

        Image cardBg = card.AddComponent<Image>();
        cardBg.sprite = cardSprite;
        cardBg.type = Image.Type.Sliced;
        cardBg.color = AccentAmber;

        VerticalLayoutGroup cardLayout = card.AddComponent<VerticalLayoutGroup>();
        cardLayout.padding = new RectOffset(32, 32, 26, 26);
        cardLayout.spacing = 18;
        cardLayout.childControlWidth = true;
        cardLayout.childControlHeight = true;
        cardLayout.childForceExpandWidth = true;
        cardLayout.childForceExpandHeight = false;

        // Top Row: Navy Icon Badge + "Jadual Hari Ini" + "Lihat Semua >"
        GameObject topRow = CreateUiObject("Row_Header", card.transform);
        AddLayoutHeight(topRow, 90);
        HorizontalLayoutGroup topLayout = topRow.AddComponent<HorizontalLayoutGroup>();
        topLayout.spacing = 20;
        topLayout.childAlignment = TextAnchor.MiddleLeft;
        topLayout.childControlWidth = true;
        topLayout.childControlHeight = true;
        topLayout.childForceExpandWidth = false;
        topLayout.childForceExpandHeight = false;

        GameObject iconBadge = CreateUiObject("Badge_Calendar", topRow.transform);
        LayoutElement iconLe = iconBadge.AddComponent<LayoutElement>();
        iconLe.minWidth = 84;
        iconLe.preferredWidth = 84;
        iconLe.minHeight = 84;
        iconLe.preferredHeight = 84;
        Image iconBg = iconBadge.AddComponent<Image>();
        iconBg.sprite = rowSprite;
        iconBg.type = Image.Type.Sliced;
        iconBg.color = CardSurface;
        TMP_Text iconTxt = CreateTmpText("Text_Icon", iconBadge.transform, "JDL", 24, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Center);
        StretchFull(iconTxt.GetComponent<RectTransform>());

        TMP_Text cardTitle = CreateTmpText("Text_CardTitle", topRow.transform, "Jadual\nHari Ini", 30, FontStyles.Bold, TextDark, TextAlignmentOptions.Left);
        LayoutElement titleLe = cardTitle.gameObject.AddComponent<LayoutElement>();
        titleLe.flexibleWidth = 1f;
        titleLe.preferredHeight = 84;

        GameObject seeAllObj = CreateUiObject("Btn_SeeAll", topRow.transform);
        LayoutElement seeLe = seeAllObj.AddComponent<LayoutElement>();
        seeLe.minWidth = 220;
        seeLe.preferredWidth = 220;
        seeLe.minHeight = 56;
        seeLe.preferredHeight = 56;
        Image seeImg = seeAllObj.AddComponent<Image>();
        seeImg.color = new Color(0, 0, 0, 0);
        Button seeAllBtn = seeAllObj.AddComponent<Button>();
        seeAllBtn.targetGraphic = seeImg;
        TMP_Text seeAllTxt = CreateTmpText("Text_SeeAll", seeAllObj.transform, "Lihat Semua >", 24, FontStyles.Bold, TextDark, TextAlignmentOptions.Right);
        StretchFull(seeAllTxt.GetComponent<RectTransform>());

        // Middle Row: Centered Navy Date Pill ("Selasa, 15 Dis 2026")
        GameObject dateRow = CreateUiObject("Row_DatePill", card.transform);
        AddLayoutHeight(dateRow, 56);
        HorizontalLayoutGroup dateRowLayout = dateRow.AddComponent<HorizontalLayoutGroup>();
        dateRowLayout.childAlignment = TextAnchor.MiddleCenter;
        dateRowLayout.childControlWidth = true;
        dateRowLayout.childControlHeight = true;
        dateRowLayout.childForceExpandWidth = false;
        dateRowLayout.childForceExpandHeight = false;

        GameObject datePill = CreateUiObject("Pill_Date", dateRow.transform);
        LayoutElement pillLe = datePill.AddComponent<LayoutElement>();
        pillLe.minWidth = 420;
        pillLe.preferredWidth = 420;
        pillLe.minHeight = 52;
        pillLe.preferredHeight = 52;
        Image datePillImg = datePill.AddComponent<Image>();
        datePillImg.sprite = pillSprite;
        datePillImg.type = Image.Type.Sliced;
        datePillImg.color = CardSurface;

        TMP_Text datePillTxt = CreateTmpText("Text_Date", datePill.transform, "Selasa, 15 Dis 2026", 24, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        StretchFull(datePillTxt.GetComponent<RectTransform>());

        // Bottom Row: Time Column + Subject/Location Column + Quick "Pergi ->" Button
        GameObject classRow = CreateUiObject("Row_NextClass", card.transform);
        AddLayoutHeight(classRow, 102);
        HorizontalLayoutGroup classLayout = classRow.AddComponent<HorizontalLayoutGroup>();
        classLayout.spacing = 18;
        classLayout.childAlignment = TextAnchor.MiddleLeft;
        classLayout.childControlWidth = true;
        classLayout.childControlHeight = true;
        classLayout.childForceExpandWidth = false;
        classLayout.childForceExpandHeight = false;

        GameObject timeCol = CreateUiObject("TimeColumn", classRow.transform);
        LayoutElement timeLe = timeCol.AddComponent<LayoutElement>();
        timeLe.minWidth = 148;
        timeLe.preferredWidth = 148;
        timeLe.preferredHeight = 90;
        VerticalLayoutGroup timeLayout = timeCol.AddComponent<VerticalLayoutGroup>();
        timeLayout.spacing = 4;
        timeLayout.childAlignment = TextAnchor.MiddleLeft;
        timeLayout.childControlWidth = true;
        timeLayout.childControlHeight = true;

        TMP_Text startTimeTxt = CreateTmpText("Text_StartTime", timeCol.transform, "10:30", 28, FontStyles.Bold, TextDark, TextAlignmentOptions.Left);
        AddLayoutHeight(startTimeTxt.gameObject, 38);
        TMP_Text endTimeTxt = CreateTmpText("Text_EndTime", timeCol.transform, "12:30PM", 22, FontStyles.Normal, TextDarkMuted, TextAlignmentOptions.Left);
        AddLayoutHeight(endTimeTxt.gameObject, 32);

        GameObject infoCol = CreateUiObject("InfoColumn", classRow.transform);
        LayoutElement infoLe = infoCol.AddComponent<LayoutElement>();
        infoLe.flexibleWidth = 1f;
        infoLe.preferredHeight = 90;
        VerticalLayoutGroup infoLayout = infoCol.AddComponent<VerticalLayoutGroup>();
        infoLayout.spacing = 4;
        infoLayout.childAlignment = TextAnchor.MiddleLeft;
        infoLayout.childControlWidth = true;
        infoLayout.childControlHeight = true;

        TMP_Text subjectTxt = CreateTmpText("Text_Subject", infoCol.transform, "Integrated Project", 27, FontStyles.Bold, TextDark, TextAlignmentOptions.Left);
        AddLayoutHeight(subjectTxt.gameObject, 38);
        TMP_Text metaTxt = CreateTmpText("Text_Meta", infoCol.transform, "DFT50194 • Bilik Kuliah 4", 22, FontStyles.Normal, TextDarkMuted, TextAlignmentOptions.Left);
        AddLayoutHeight(metaTxt.gameObject, 34);

        GameObject goBtnObj = CreateUiObject("Btn_QuickNavigate", classRow.transform);
        LayoutElement goLe = goBtnObj.AddComponent<LayoutElement>();
        goLe.minWidth = 144;
        goLe.preferredWidth = 144;
        goLe.minHeight = 64;
        goLe.preferredHeight = 64;
        Image goImg = goBtnObj.AddComponent<Image>();
        goImg.sprite = pillSprite;
        goImg.type = Image.Type.Sliced;
        goImg.color = BgNavy;
        Button goBtn = goBtnObj.AddComponent<Button>();
        goBtn.targetGraphic = goImg;
        TMP_Text goBtnTxt = CreateTmpText("Text_Go", goBtnObj.transform, "Pergi ->", 23, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Center);
        StretchFull(goBtnTxt.GetComponent<RectTransform>());

        // Position Btn_StartNavigation clearly below Timetable Card with generous spacing
        Transform startNavBtn = FindChildTrimmed(mainMenu, "Btn_StartNavigation");
        if (startNavBtn != null)
        {
            Undo.RecordObject(startNavBtn.gameObject, "Move Btn_StartNavigation below Timetable");
            startNavBtn.name = "Btn_StartNavigation";
            startNavBtn.gameObject.SetActive(true);
            RectTransform sbRt = startNavBtn.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(0f, 1f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.pivot = new Vector2(0.5f, 1f);
            sbRt.anchoredPosition = new Vector2(0f, -1240f);
            sbRt.sizeDelta = new Vector2(-112f, 108f);
            startNavBtn.SetAsLastSibling();

            Image sbImg = startNavBtn.GetComponent<Image>();
            if (sbImg != null)
            {
                sbImg.sprite = pillSprite;
                sbImg.type = Image.Type.Sliced;
                sbImg.color = AccentCyan;
            }
            TMP_Text sbTxt = startNavBtn.GetComponentInChildren<TMP_Text>();
            if (sbTxt != null)
            {
                sbTxt.color = TextDark;
                sbTxt.fontSize = 32f;
                sbTxt.fontStyle = FontStyles.Bold;
            }
        }

        // =========================================================================
        // 2. FULL TIMETABLE MODAL (Add / View / Delete / Navigate classes)
        // =========================================================================
        GameObject modal = CreateUiObject("Panel_TimetableModal", mainMenu);
        Undo.RegisterCreatedObjectUndo(modal, "Create Panel_TimetableModal");
        StretchFull(modal.GetComponent<RectTransform>());
        Image modalBg = modal.AddComponent<Image>();
        modalBg.color = BgNavy;

        VerticalLayoutGroup modalLayout = modal.AddComponent<VerticalLayoutGroup>();
        modalLayout.padding = new RectOffset(48, 48, 72, 48);
        modalLayout.spacing = 20;
        modalLayout.childControlWidth = true;
        modalLayout.childControlHeight = true;
        modalLayout.childForceExpandWidth = true;
        modalLayout.childForceExpandHeight = false;

        // Modal Header
        GameObject mHeader = CreateUiObject("ModalHeader", modal.transform);
        AddLayoutHeight(mHeader, 76);
        HorizontalLayoutGroup mHeaderLayout = mHeader.AddComponent<HorizontalLayoutGroup>();
        mHeaderLayout.spacing = 16;
        mHeaderLayout.childAlignment = TextAnchor.MiddleLeft;
        mHeaderLayout.childControlWidth = true;
        mHeaderLayout.childControlHeight = true;
        mHeaderLayout.childForceExpandWidth = false;
        mHeaderLayout.childForceExpandHeight = false;

        TMP_Text modalTitle = CreateTmpText("Text_ModalTitle", mHeader.transform, "Jadual Kelas Saya", 38, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        LayoutElement mtLe = modalTitle.gameObject.AddComponent<LayoutElement>();
        mtLe.flexibleWidth = 1f;
        mtLe.preferredHeight = 64;

        GameObject closeObj = CreateUiObject("Btn_CloseModal", mHeader.transform);
        LayoutElement clLe = closeObj.AddComponent<LayoutElement>();
        clLe.minWidth = 140;
        clLe.preferredWidth = 140;
        clLe.minHeight = 64;
        clLe.preferredHeight = 64;
        Image clImg = closeObj.AddComponent<Image>();
        clImg.sprite = pillSprite;
        clImg.type = Image.Type.Sliced;
        clImg.color = RowSurface;
        Button closeBtn = closeObj.AddComponent<Button>();
        closeBtn.targetGraphic = clImg;
        TMP_Text clTxt = CreateTmpText("Text_Close", closeObj.transform, "Tutup", 24, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        StretchFull(clTxt.GetComponent<RectTransform>());

        // Add Class Form Card placed AT THE TOP (right below ModalHeader) so the Android keyboard never covers inputs!
        GameObject formCard = CreateUiObject("Card_AddClassForm", modal.transform);
        Image formBg = formCard.AddComponent<Image>();
        formBg.sprite = cardSprite;
        formBg.type = Image.Type.Sliced;
        formBg.color = CardSurface;
        VerticalLayoutGroup formLayout = formCard.AddComponent<VerticalLayoutGroup>();
        formLayout.padding = new RectOffset(24, 24, 24, 24);
        formLayout.spacing = 14;
        formLayout.childControlWidth = true;
        formLayout.childControlHeight = true;
        formLayout.childForceExpandWidth = true;
        formLayout.childForceExpandHeight = false;

        TMP_Text formHeading = CreateTmpText("Text_FormHeading", formCard.transform, "+ Tambah Kelas Baharu", 26, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Left);
        AddLayoutHeight(formHeading.gameObject, 38);

        TMP_InputField subjectInput = CreateStyledInput(formCard.transform, "Input_Subject", "Nama Subjek (cth: Integrated Project)", rowSprite);
        TMP_InputField codeInput = CreateStyledInput(formCard.transform, "Input_Code", "Kod Subjek (cth: DFT50194)", rowSprite);

        // Day Dropdown (cloned cleanly from Dropdown_StartPoint template if available)
        TMP_Dropdown dayDropdown = CreateDayDropdown(formCard.transform, mainMenu, rowSprite);

        // Time Row (Start & End side by side)
        GameObject timeRow = CreateUiObject("Row_TimeInputs", formCard.transform);
        AddLayoutHeight(timeRow, 74);
        HorizontalLayoutGroup timeRowLayout = timeRow.AddComponent<HorizontalLayoutGroup>();
        timeRowLayout.spacing = 14;
        timeRowLayout.childControlWidth = true;
        timeRowLayout.childControlHeight = true;
        timeRowLayout.childForceExpandWidth = true;
        timeRowLayout.childForceExpandHeight = false;

        TMP_InputField startTimeInput = CreateStyledInput(timeRow.transform, "Input_StartTime", "Mula (cth: 10:30)", rowSprite);
        TMP_InputField endTimeInput = CreateStyledInput(timeRow.transform, "Input_EndTime", "Tamat (cth: 12:30PM)", rowSprite);

        TMP_InputField locationInput = CreateStyledInput(formCard.transform, "Input_Location", "Lokasi (cth: Bilik Kuliah 4 / BK4)", rowSprite);

        TMP_Text formStatus = CreateTmpText("Text_FormStatus", formCard.transform, string.Empty, 22, FontStyles.Bold, AccentAmber, TextAlignmentOptions.Center);
        AddLayoutHeight(formStatus.gameObject, 32);

        GameObject addBtnObj = CreateUiObject("Btn_AddClass", formCard.transform);
        AddLayoutHeight(addBtnObj, 86);
        Image addBtnImg = addBtnObj.AddComponent<Image>();
        addBtnImg.sprite = pillSprite;
        addBtnImg.type = Image.Type.Sliced;
        addBtnImg.color = AccentAmber;
        Button addClassBtn = addBtnObj.AddComponent<Button>();
        addClassBtn.targetGraphic = addBtnImg;
        TMP_Text addBtnTxt = CreateTmpText("Text_AddClass", addBtnObj.transform, "+ SIMPAN KE JADUAL", 26, FontStyles.Bold, TextDark, TextAlignmentOptions.Center);
        StretchFull(addBtnTxt.GetComponent<RectTransform>());

        // Scrollable Saved Classes List placed BELOW the Add Form
        GameObject listScrollObj = CreateUiObject("Scroll_Classes", modal.transform);
        LayoutElement listLe = listScrollObj.AddComponent<LayoutElement>();
        listLe.flexibleHeight = 1f;
        listLe.minHeight = 280f;
        Image listBg = listScrollObj.AddComponent<Image>();
        listBg.sprite = cardSprite;
        listBg.type = Image.Type.Sliced;
        listBg.color = CardSurface;

        ScrollRect listScroll = listScrollObj.AddComponent<ScrollRect>();
        listScroll.horizontal = false;
        listScroll.vertical = true;

        GameObject listViewport = CreateUiObject("Viewport", listScrollObj.transform);
        StretchFull(listViewport.GetComponent<RectTransform>(), 16f);
        listViewport.AddComponent<RectMask2D>();
        listScroll.viewport = listViewport.GetComponent<RectTransform>();

        GameObject listContent = CreateUiObject("Content", listViewport.transform);
        RectTransform lcRt = listContent.GetComponent<RectTransform>();
        lcRt.anchorMin = new Vector2(0f, 1f);
        lcRt.anchorMax = new Vector2(1f, 1f);
        lcRt.pivot = new Vector2(0.5f, 1f);
        lcRt.anchoredPosition = Vector2.zero;
        lcRt.sizeDelta = new Vector2(0f, 0f);
        VerticalLayoutGroup lcLayout = listContent.AddComponent<VerticalLayoutGroup>();
        lcLayout.spacing = 14;
        lcLayout.childControlWidth = true;
        lcLayout.childControlHeight = true;
        lcLayout.childForceExpandWidth = true;
        lcLayout.childForceExpandHeight = false;
        ContentSizeFitter lcFitter = listContent.AddComponent<ContentSizeFitter>();
        lcFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        listScroll.content = lcRt;

        TMP_Text emptyTxt = CreateTmpText("Text_EmptyList", listContent.transform, "Jadual masih kosong.", 24, FontStyles.Normal, TextMuted, TextAlignmentOptions.Center);
        AddLayoutHeight(emptyTxt.gameObject, 64);

        // Reusable Row Template
        GameObject rowTpl = CreateUiObject("Row_TimetableTemplate", listContent.transform);
        AddLayoutHeight(rowTpl, 128);
        Image rowTplImg = rowTpl.AddComponent<Image>();
        rowTplImg.sprite = rowSprite;
        rowTplImg.type = Image.Type.Sliced;
        rowTplImg.color = RowSurface;
        HorizontalLayoutGroup rowTplLayout = rowTpl.AddComponent<HorizontalLayoutGroup>();
        rowTplLayout.padding = new RectOffset(20, 20, 14, 14);
        rowTplLayout.spacing = 14;
        rowTplLayout.childAlignment = TextAnchor.MiddleLeft;
        rowTplLayout.childControlWidth = true;
        rowTplLayout.childControlHeight = true;
        rowTplLayout.childForceExpandWidth = false;
        rowTplLayout.childForceExpandHeight = false;

        TMP_Text tplTime = CreateTmpText("Text_Time", rowTpl.transform, "Selasa\n10:30\n12:30PM", 20, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Left);
        LayoutElement tplTimeLe = tplTime.gameObject.AddComponent<LayoutElement>();
        tplTimeLe.minWidth = 128;
        tplTimeLe.preferredWidth = 128;
        tplTimeLe.preferredHeight = 96;

        GameObject tplInfo = CreateUiObject("InfoCol", rowTpl.transform);
        LayoutElement tplInfoLe = tplInfo.AddComponent<LayoutElement>();
        tplInfoLe.flexibleWidth = 1f;
        tplInfoLe.preferredHeight = 96;
        VerticalLayoutGroup tplInfoLayout = tplInfo.AddComponent<VerticalLayoutGroup>();
        tplInfoLayout.spacing = 6;
        tplInfoLayout.childAlignment = TextAnchor.MiddleLeft;
        tplInfoLayout.childControlWidth = true;
        tplInfoLayout.childControlHeight = true;

        TMP_Text tplSubj = CreateTmpText("Text_Subject", tplInfo.transform, "Integrated Project", 24, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        AddLayoutHeight(tplSubj.gameObject, 34);
        TMP_Text tplMeta = CreateTmpText("Text_Meta", tplInfo.transform, "DFT50194 • Bilik Kuliah 4", 20, FontStyles.Normal, TextMuted, TextAlignmentOptions.Left);
        AddLayoutHeight(tplMeta.gameObject, 32);

        GameObject tplGoObj = CreateUiObject("Btn_Go", rowTpl.transform);
        LayoutElement tplGoLe = tplGoObj.AddComponent<LayoutElement>();
        tplGoLe.minWidth = 110;
        tplGoLe.preferredWidth = 110;
        tplGoLe.minHeight = 62;
        tplGoLe.preferredHeight = 62;
        Image tplGoImg = tplGoObj.AddComponent<Image>();
        tplGoImg.sprite = pillSprite;
        tplGoImg.type = Image.Type.Sliced;
        tplGoImg.color = AccentAmber;
        tplGoObj.AddComponent<Button>().targetGraphic = tplGoImg;
        TMP_Text tplGoTxt = CreateTmpText("Text_Go", tplGoObj.transform, "Pergi", 21, FontStyles.Bold, TextDark, TextAlignmentOptions.Center);
        StretchFull(tplGoTxt.GetComponent<RectTransform>());

        GameObject tplDelObj = CreateUiObject("Btn_Delete", rowTpl.transform);
        LayoutElement tplDelLe = tplDelObj.AddComponent<LayoutElement>();
        tplDelLe.minWidth = 68;
        tplDelLe.preferredWidth = 68;
        tplDelLe.minHeight = 62;
        tplDelLe.preferredHeight = 62;
        Image tplDelImg = tplDelObj.AddComponent<Image>();
        tplDelImg.sprite = badgeSprite;
        tplDelImg.type = Image.Type.Sliced;
        tplDelImg.color = AccentRed;
        tplDelObj.AddComponent<Button>().targetGraphic = tplDelImg;
        TMP_Text tplDelTxt = CreateTmpText("Text_Del", tplDelObj.transform, "X", 22, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        StretchFull(tplDelTxt.GetComponent<RectTransform>());
        rowTpl.SetActive(false);

        modal.SetActive(false);

        // =========================================================================
        // 3. WIRE TimetableController
        // =========================================================================
        TimetableController controller = card.AddComponent<TimetableController>();
        controller.navigationUI = Object.FindAnyObjectByType<NavigationUIController>();
        controller.cardTitleText = cardTitle;
        controller.seeAllButtonText = seeAllTxt;
        controller.seeAllButton = seeAllBtn;
        controller.datePillText = datePillTxt;
        controller.summaryStartTimeText = startTimeTxt;
        controller.summaryEndTimeText = endTimeTxt;
        controller.summarySubjectText = subjectTxt;
        controller.summaryMetaText = metaTxt;
        controller.summaryNavigateButton = goBtn;
        controller.summaryNavigateButtonText = goBtnTxt;

        controller.timetableModalPanel = modal;
        controller.modalTitleText = modalTitle;
        controller.closeModalButton = closeBtn;
        controller.closeModalButtonText = clTxt;
        controller.entriesContent = listContent.transform;
        controller.entryRowTemplate = rowTpl;
        controller.emptyListText = emptyTxt;

        controller.formHeadingText = formHeading;
        controller.subjectInput = subjectInput;
        controller.codeInput = codeInput;
        controller.dayDropdown = dayDropdown;
        controller.startTimeInput = startTimeInput;
        controller.endTimeInput = endTimeInput;
        controller.locationInput = locationInput;
        controller.addClassButton = addClassBtn;
        controller.addClassButtonText = addBtnTxt;
        controller.formStatusText = formStatus;

        // Keep SearchBar_Container floating above Carousel & Timetable Card, and Modal/Settings on top
        Transform searchBar = mainMenu.Find("SearchBar_Container");
        if (searchBar != null) searchBar.SetAsLastSibling();
        modal.transform.SetAsLastSibling();
        Transform settingsPanel = mainMenu.Find("Panel_Settings");
        if (settingsPanel != null) settingsPanel.SetAsLastSibling();

        Selection.activeGameObject = card;
        EditorUtility.SetDirty(mainMenu.gameObject);

        Debug.Log("[PMJWay] Today's Timetable card and Timetable Modal created and wired.");
    }

    private static TMP_Dropdown CreateDayDropdown(Transform parent, Transform mainMenu, Sprite rowSprite)
    {
        Transform donor = mainMenu.Find("Dropdown_StartPoint");
        if (donor != null)
        {
            GameObject clone = Object.Instantiate(donor.gameObject, parent);
            clone.name = "Dropdown_Day";
            clone.SetActive(true);
            AddLayoutHeight(clone, 74);

            Image bg = clone.GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = rowSprite;
                bg.type = Image.Type.Sliced;
                bg.color = RowSurface;
            }

            TMP_Dropdown dd = clone.GetComponent<TMP_Dropdown>();
            if (dd != null)
            {
                dd.onValueChanged = new TMP_Dropdown.DropdownEvent();
                if (dd.captionText != null)
                {
                    dd.captionText.color = Color.white;
                    dd.captionText.fontSize = 24f;
                    dd.captionText.fontStyle = FontStyles.Normal;
                    RectTransform capRt = dd.captionText.rectTransform;
                    capRt.offsetMin = new Vector2(24f, 6f);
                    capRt.offsetMax = new Vector2(-56f, -6f);
                }
            }
            return dd;
        }

        GameObject fallback = CreateUiObject("Dropdown_Day", parent);
        AddLayoutHeight(fallback, 74);
        Image fbImg = fallback.AddComponent<Image>();
        fbImg.sprite = rowSprite;
        fbImg.type = Image.Type.Sliced;
        fbImg.color = RowSurface;
        return fallback.AddComponent<TMP_Dropdown>();
    }

    private static TMP_InputField CreateStyledInput(Transform parent, string name, string placeholderText, Sprite bgSprite)
    {
        GameObject obj = CreateUiObject(name, parent);
        AddLayoutHeight(obj, 74);
        Image bg = obj.AddComponent<Image>();
        bg.sprite = bgSprite;
        bg.type = Image.Type.Sliced;
        bg.color = RowSurface;

        GameObject area = CreateUiObject("Text Area", obj.transform);
        RectTransform areaRt = area.GetComponent<RectTransform>();
        areaRt.anchorMin = Vector2.zero;
        areaRt.anchorMax = Vector2.one;
        areaRt.offsetMin = new Vector2(22f, 8f);
        areaRt.offsetMax = new Vector2(-22f, -8f);
        area.AddComponent<RectMask2D>();

        TMP_Text ph = CreateTmpText("Placeholder", area.transform, placeholderText, 23, FontStyles.Normal, TextMuted, TextAlignmentOptions.MidlineLeft);
        StretchFull(ph.GetComponent<RectTransform>());

        TMP_Text txt = CreateTmpText("Text", area.transform, string.Empty, 23, FontStyles.Normal, Color.white, TextAlignmentOptions.MidlineLeft);
        StretchFull(txt.GetComponent<RectTransform>());

        TMP_InputField field = obj.AddComponent<TMP_InputField>();
        field.textViewport = areaRt;
        field.textComponent = txt;
        field.placeholder = ph;
        field.caretColor = AccentCyan;
        return field;
    }

    private static void HideIfPresent(Transform parent, string childName)
    {
        Transform child = FindChildTrimmed(parent, childName);
        if (child != null)
        {
            Undo.RecordObject(child.gameObject, $"Hide {childName}");
            child.gameObject.SetActive(false);
        }
    }

    private static Transform FindChildTrimmed(Transform parent, string targetName)
    {
        if (parent == null) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (string.Equals(child.name.Trim(), targetName, System.StringComparison.OrdinalIgnoreCase))
            {
                return child;
            }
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
        if (le == null) le = go.AddComponent<LayoutElement>();
        le.minHeight = height;
        le.preferredHeight = height;
    }
}
#endif
