#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Non-destructive 1-click Editor tool that applies the P0 + P1 improvements cleanly:
/// 1. Raises AR HUD Card_BottomHud (y = 96, bottom padding = 36) so Remaining text never hugs the screen edge.
/// 2. Adds "Row_ClassSync" (all 22 DIT class codes dropdown + Auto-Fill button) into Panel_TimetableModal.
/// 3. Adds "Card_SupportTools" (AR Calibration Guide & Report Problem) into Panel_Profile + both modals.
/// Safe to re-run (idempotent) — never deletes Pill_OnTrackIndicator or existing screens.
/// </summary>
public static class P0P1ImprovementsCreator
{
    private static readonly Color BgNavy = new Color32(11, 25, 44, 255);
    private static readonly Color CardSurface = new Color32(19, 38, 66, 255);
    private static readonly Color RowSurface = new Color32(27, 50, 82, 255);
    private static readonly Color BorderSubtle = new Color32(255, 255, 255, 24);
    private static readonly Color AccentCyan = new Color32(0, 229, 255, 255);
    private static readonly Color AccentAmber = new Color32(245, 158, 11, 255);
    private static readonly Color TextMuted = new Color32(148, 163, 184, 255);
    private static readonly Color TextDark = new Color32(11, 25, 44, 255);

    [MenuItem("PMJWay/UI/Apply P0 + P1 Improvements (HUD, Support & Class Sync)")]
    public static void ApplyAll()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("PMJWay Improvements", "Sila hentikan Play Mode dahulu.", "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("PMJWay Improvements", "Tiada Canvas dijumpai.", "OK");
            return;
        }

        Sprite cardSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_28", 128, 28);
        Sprite borderSprite = RoundedUiSpriteUtility.GetOrCreateRoundedBorderSprite("UI_Border_28", 128, 28, 3f);
        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);
        Sprite rowSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_16", 64, 16);

        bool hudFixed = FixArBottomHudPadding(canvas.transform);
        bool classSyncAdded = AddTimetableClassSync(canvas.transform, cardSprite, borderSprite, pillSprite);
        bool supportAdded = AddProfileSupportTools(canvas.transform, cardSprite, borderSprite, pillSprite, rowSprite);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        EditorUtility.DisplayDialog(
            "PMJWay P0 + P1 Siap!",
            $"• AR HUD Bottom Padding: {(hudFixed ? "Dikemas kini (y=96, pad=36)" : "Tidak dijumpai")}\n" +
            $"• Timetable Auto-Fill (22 kelas DIT): {(classSyncAdded ? "Ditambah" : "Tidak dijumpai")}\n" +
            $"• Profile Calibration Guide & Report Problem: {(supportAdded ? "Ditambah" : "Tidak dijumpai")}\n" +
            $"• AndroidManifest RECORD_AUDIO + Offline Cache: Aktif secara automatik!\n\n" +
            "Tekan Ctrl+S untuk simpan scene.",
            "OK");
    }

    private static bool FixArBottomHudPadding(Transform canvasRoot)
    {
        Transform botHud = canvasRoot.Find("Panel_Navigation/Card_BottomHud");
        if (botHud == null) return false;

        RectTransform rt = botHud.GetComponent<RectTransform>();
        if (rt != null)
        {
            Undo.RecordObject(rt, "Raise Card_BottomHud");
            rt.anchoredPosition = new Vector2(0f, 96f);
            rt.sizeDelta = new Vector2(-96f, 308f);
            EditorUtility.SetDirty(rt);
        }

        VerticalLayoutGroup vl = botHud.GetComponent<VerticalLayoutGroup>();
        if (vl != null)
        {
            Undo.RecordObject(vl, "Increase Card_BottomHud bottom padding");
            vl.padding = new RectOffset(vl.padding.left, vl.padding.right, vl.padding.top, 36);
            EditorUtility.SetDirty(vl);
        }
        return true;
    }

    private static bool AddTimetableClassSync(Transform canvasRoot, Sprite cardSprite, Sprite borderSprite, Sprite pillSprite)
    {
        // BottomNavAndProfileCreator moves Panel_TimetableModal directly under Canvas; check both locations.
        Transform modal = canvasRoot.Find("Panel_TimetableModal")
                          ?? canvasRoot.Find("Panel_MainMenu/Panel_TimetableModal");
        if (modal == null) return false;

        Transform existing = modal.Find("Row_ClassSync");
        if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);

        GameObject row = CreateObj("Row_ClassSync", modal);
        Undo.RegisterCreatedObjectUndo(row, "Create Row_ClassSync");
        Transform header = modal.Find("ModalHeader");
        row.transform.SetSiblingIndex(header != null ? header.GetSiblingIndex() + 1 : 1);

        Image rowBg = row.AddComponent<Image>();
        rowBg.sprite = cardSprite;
        rowBg.type = Image.Type.Sliced;
        rowBg.color = CardSurface;

        GameObject border = CreateObj("Border", row.transform);
        StretchFull(border.GetComponent<RectTransform>());
        Image bImg = border.AddComponent<Image>();
        bImg.sprite = borderSprite;
        bImg.type = Image.Type.Sliced;
        bImg.color = BorderSubtle;
        bImg.raycastTarget = false;
        border.AddComponent<LayoutElement>().ignoreLayout = true;

        LayoutElement rowLe = row.AddComponent<LayoutElement>();
        rowLe.preferredHeight = 96f;
        rowLe.flexibleHeight = 0f;

        HorizontalLayoutGroup hl = row.AddComponent<HorizontalLayoutGroup>();
        hl.padding = new RectOffset(16, 16, 12, 12);
        hl.spacing = 12f;
        hl.childAlignment = TextAnchor.MiddleLeft;
        hl.childControlWidth = true;
        hl.childControlHeight = true;
        hl.childForceExpandWidth = false;
        hl.childForceExpandHeight = true;

        // Clone day dropdown cleanly if present
        TMP_Dropdown sourceDd = modal.GetComponentInChildren<TMP_Dropdown>(true);
        TMP_Dropdown classDd = null;
        if (sourceDd != null)
        {
            GameObject ddObj = Object.Instantiate(sourceDd.gameObject, row.transform);
            ddObj.name = "Dropdown_ClassCode";
            LayoutElement ddLe = ddObj.GetComponent<LayoutElement>();
            if (ddLe == null) ddLe = ddObj.AddComponent<LayoutElement>();
            ddLe.minWidth = 210f;
            ddLe.preferredWidth = 240f;
            ddLe.flexibleWidth = 0f;
            classDd = ddObj.GetComponent<TMP_Dropdown>();
            classDd.onValueChanged = new TMP_Dropdown.DropdownEvent();
            classDd.ClearOptions();
            classDd.AddOptions(new List<string>
            {
                "DIT1A", "DIT1B", "DIT1C",
                "DIT2A", "DIT2B", "DIT2C", "DIT2D", "DIT2E", "DIT2F", "DIT2G", "DIT2H",
                "DIT3A", "DIT3B", "DIT3C",
                "DIT4A", "DIT4B", "DIT4C", "DIT4D", "DIT4E",
                "DIT5A", "DIT5B", "DIT5C"
            });
            classDd.SetValueWithoutNotify(21); // default DIT5C
            classDd.RefreshShownValue();

            // Give the dropdown popover plenty of height to scroll through 22 classes comfortably
            if (classDd.template != null)
            {
                Vector2 sz = classDd.template.sizeDelta;
                classDd.template.sizeDelta = new Vector2(sz.x, Mathf.Max(sz.y, 440f));
            }
        }

        // Auto-Fill Button
        GameObject syncBtnObj = CreateObj("Btn_SyncClass", row.transform);
        LayoutElement sbLe = syncBtnObj.AddComponent<LayoutElement>();
        sbLe.minWidth = 170f;
        sbLe.preferredWidth = 190f;
        Image sbImg = syncBtnObj.AddComponent<Image>();
        sbImg.sprite = pillSprite;
        sbImg.type = Image.Type.Sliced;
        sbImg.color = AccentCyan;
        Button sb = syncBtnObj.AddComponent<Button>();
        sb.targetGraphic = sbImg;
        syncBtnObj.AddComponent<UiButtonBounce>();
        TMP_Text sbTxt = CreateText("Label", syncBtnObj.transform, "Auto-Fill", 24f, FontStyles.Bold, TextDark, TextAlignmentOptions.Center);
        StretchFull(sbTxt.GetComponent<RectTransform>());

        // Status readout
        TMP_Text statusTmp = CreateText("Text_SyncStatus", row.transform, "Pilih kelas anda", 20f, FontStyles.Normal, TextMuted, TextAlignmentOptions.MidlineLeft);
        statusTmp.textWrappingMode = TextWrappingModes.Normal;
        statusTmp.overflowMode = TextOverflowModes.Truncate;
        LayoutElement stLe = statusTmp.gameObject.AddComponent<LayoutElement>();
        stLe.flexibleWidth = 1f;

        border.transform.SetAsLastSibling();

        FirebaseTimetableService svc = modal.GetComponent<FirebaseTimetableService>();
        if (svc == null) svc = Undo.AddComponent<FirebaseTimetableService>(modal.gameObject);
        svc.classDropdown = classDd;
        svc.syncButton = sb;
        svc.statusText = statusTmp;
        svc.timetableController = Object.FindAnyObjectByType<TimetableController>(FindObjectsInactive.Include);
        EditorUtility.SetDirty(svc);

        return true;
    }

    private static bool AddProfileSupportTools(Transform canvasRoot, Sprite cardSprite, Sprite borderSprite, Sprite pillSprite, Sprite rowSprite)
    {
        Transform profile = canvasRoot.Find("Panel_Profile");
        if (profile == null) return false;

        Transform existingCard = profile.Find("Card_SupportTools");
        if (existingCard != null) Undo.DestroyObjectImmediate(existingCard.gameObject);

        Transform oldCal = canvasRoot.Find("Panel_CalibrationModal");
        if (oldCal != null) Undo.DestroyObjectImmediate(oldCal.gameObject);

        Transform oldRep = canvasRoot.Find("Panel_ReportModal");
        if (oldRep != null) Undo.DestroyObjectImmediate(oldRep.gameObject);

        // Find Scroll content or Profile root
        Transform parentTarget = profile.Find("Scroll_Profile/Viewport/Content");
        if (parentTarget == null) parentTarget = profile;

        GameObject card = CreateObj("Card_SupportTools", parentTarget);
        Undo.RegisterCreatedObjectUndo(card, "Create Card_SupportTools");
        LayoutElement cardLe = card.AddComponent<LayoutElement>();
        cardLe.preferredHeight = 104f;
        cardLe.flexibleHeight = 0f;

        HorizontalLayoutGroup hl = card.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 16f;
        hl.childControlWidth = true;
        hl.childControlHeight = true;
        hl.childForceExpandWidth = true;
        hl.childForceExpandHeight = true;

        Button calBtn = CreatePillButton("Btn_CalibrationGuide", card.transform, "AR Guide", pillSprite, CardSurface, AccentCyan);
        Button repBtn = CreatePillButton("Btn_ReportProblem", card.transform, "Report Issue", pillSprite, AccentAmber, TextDark);

        // Build AR Calibration Modal (full screen under Canvas)
        GameObject calModal = CreateModalBase("Panel_CalibrationModal", canvasRoot, "Panduan Kalibrasi AR", cardSprite, borderSprite, pillSprite, out Button closeCalBtn, out TMP_Text calTitle);
        TMP_Text calBody = CreateText("Text_Body", calModal.transform.Find("Card"), "Loading...", 32f, FontStyles.Normal, Color.white, TextAlignmentOptions.TopLeft);
        calBody.textWrappingMode = TextWrappingModes.Normal;
        calBody.lineSpacing = 10f;
        LayoutElement bodyLe = calBody.gameObject.AddComponent<LayoutElement>();
        bodyLe.minHeight = 200f;
        bodyLe.preferredHeight = 0f;
        bodyLe.flexibleHeight = 1f;
        calModal.SetActive(false);

        // Build Report Problem Modal (full screen under Canvas)
        GameObject repModal = CreateModalBase("Panel_ReportModal", canvasRoot, "Lapor Masalah", cardSprite, borderSprite, pillSprite, out Button closeRepBtn, out TMP_Text repTitle);
        Transform repCard = repModal.transform.Find("Card");

        TMP_Dropdown catDd = null;
        TMP_Dropdown anyDd = canvasRoot.GetComponentInChildren<TMP_Dropdown>(true);
        if (anyDd != null)
        {
            GameObject ddObj = Object.Instantiate(anyDd.gameObject, repCard);
            ddObj.name = "Dropdown_Category";
            LayoutElement ddLe = ddObj.GetComponent<LayoutElement>();
            if (ddLe == null) ddLe = ddObj.AddComponent<LayoutElement>();
            ddLe.minHeight = 88f;
            ddLe.preferredHeight = 88f;
            ddLe.flexibleHeight = 0f;
            catDd = ddObj.GetComponent<TMP_Dropdown>();
            catDd.onValueChanged = new TMP_Dropdown.DropdownEvent();
        }

        TMP_InputField descInput = CreateInput("Input_Description", repCard, "Terangkan masalah (cth: mic tak keluar / AR lari)...", rowSprite, 240f, true);
        LayoutElement descLe = descInput.GetComponent<LayoutElement>();
        descLe.minHeight = 220f;
        descLe.preferredHeight = 260f;
        descLe.flexibleHeight = 1f;

        TMP_InputField contactInput = CreateInput("Input_Contact", repCard, "Nama / Emel (pilihan)", rowSprite, 88f, false);
        LayoutElement contLe = contactInput.GetComponent<LayoutElement>();
        contLe.minHeight = 88f;
        contLe.preferredHeight = 88f;
        contLe.flexibleHeight = 0f;

        TMP_Text statusTmp = CreateText("Text_Status", repCard, string.Empty, 26f, FontStyles.Bold, AccentAmber, TextAlignmentOptions.Center);
        LayoutElement stLe = statusTmp.gameObject.AddComponent<LayoutElement>();
        stLe.minHeight = 44f;
        stLe.preferredHeight = 44f;
        stLe.flexibleHeight = 0f;

        Button submitBtn = CreatePillButton("Btn_SubmitReport", repCard, "HANTAR LAPORAN", pillSprite, AccentCyan, TextDark);
        LayoutElement subLe = submitBtn.gameObject.AddComponent<LayoutElement>();
        subLe.minHeight = 108f;
        subLe.preferredHeight = 108f;
        subLe.flexibleHeight = 0f;
        TMP_Text subBtnTxt = submitBtn.transform.Find("Label")?.GetComponent<TMP_Text>();
        if (subBtnTxt != null) subBtnTxt.fontSize = 32f;
        repModal.SetActive(false);

        // Wire SupportToolsController on Panel_Profile
        SupportToolsController ctrl = profile.GetComponent<SupportToolsController>();
        if (ctrl == null) ctrl = Undo.AddComponent<SupportToolsController>(profile.gameObject);
        ctrl.openCalibrationButton = calBtn;
        ctrl.openReportButton = repBtn;
        ctrl.calibrationModal = calModal;
        ctrl.closeCalibrationButton = closeCalBtn;
        ctrl.calibrationTitleText = calTitle;
        ctrl.calibrationBodyText = calBody;
        ctrl.reportModal = repModal;
        ctrl.closeReportButton = closeRepBtn;
        ctrl.categoryDropdown = catDd;
        ctrl.descriptionInput = descInput;
        ctrl.contactInput = contactInput;
        ctrl.submitReportButton = submitBtn;
        ctrl.reportStatusText = statusTmp;
        ctrl.reportTitleText = repTitle;
        EditorUtility.SetDirty(ctrl);

        return true;
    }

    private static GameObject CreateModalBase(string name, Transform canvasRoot, string title, Sprite cardSprite, Sprite borderSprite, Sprite pillSprite, out Button closeBtn, out TMP_Text titleTxt)
    {
        GameObject modal = CreateObj(name, canvasRoot);
        StretchFull(modal.GetComponent<RectTransform>());
        Image bg = modal.AddComponent<Image>();
        bg.color = new Color(0.02f, 0.05f, 0.1f, 0.88f);
        bg.raycastTarget = true;

        GameObject card = CreateObj("Card", modal.transform);
        RectTransform cRt = card.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0.06f, 0.16f);
        cRt.anchorMax = new Vector2(0.94f, 0.84f);
        cRt.offsetMin = Vector2.zero;
        cRt.offsetMax = Vector2.zero;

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
        vl.padding = new RectOffset(36, 36, 36, 36);
        vl.spacing = 22f;
        vl.childControlWidth = true;
        vl.childControlHeight = true;
        vl.childForceExpandWidth = true;
        vl.childForceExpandHeight = false;

        GameObject header = CreateObj("Header", card.transform);
        LayoutElement hdrLe = header.AddComponent<LayoutElement>();
        hdrLe.minHeight = 84f;
        hdrLe.preferredHeight = 84f;
        hdrLe.flexibleHeight = 0f;
        HorizontalLayoutGroup hl = header.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 14f;
        hl.childAlignment = TextAnchor.MiddleLeft;
        hl.childControlWidth = true;
        hl.childControlHeight = true;
        hl.childForceExpandWidth = false;
        hl.childForceExpandHeight = true;

        titleTxt = CreateText("Text_Title", header.transform, title, 40f, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft);
        titleTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        closeBtn = CreatePillButton("Btn_Close", header.transform, "Tutup", pillSprite, RowSurface, Color.white);
        LayoutElement clLe = closeBtn.gameObject.AddComponent<LayoutElement>();
        clLe.minWidth = 156f;
        clLe.preferredWidth = 156f;
        clLe.flexibleWidth = 0f;
        TMP_Text clTxt = closeBtn.transform.Find("Label")?.GetComponent<TMP_Text>();
        if (clTxt != null) clTxt.fontSize = 28f;

        border.transform.SetAsLastSibling();
        return modal;
    }

    private static Button CreatePillButton(string name, Transform parent, string label, Sprite pillSprite, Color bgCol, Color txtCol)
    {
        GameObject obj = CreateObj(name, parent);
        Image img = obj.AddComponent<Image>();
        img.sprite = pillSprite;
        img.type = Image.Type.Sliced;
        img.color = bgCol;
        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = img;
        obj.AddComponent<UiButtonBounce>();
        TMP_Text txt = CreateText("Label", obj.transform, label, 24f, FontStyles.Bold, txtCol, TextAlignmentOptions.Center);
        StretchFull(txt.GetComponent<RectTransform>());
        return btn;
    }

    private static TMP_InputField CreateInput(string name, Transform parent, string placeholder, Sprite sprite, float height, bool multiline)
    {
        GameObject obj = CreateObj(name, parent);
        obj.AddComponent<LayoutElement>().preferredHeight = height;
        Image img = obj.AddComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = RowSurface;

        GameObject textArea = CreateObj("Text Area", obj.transform);
        RectTransform taRt = textArea.GetComponent<RectTransform>();
        taRt.anchorMin = Vector2.zero;
        taRt.anchorMax = Vector2.one;
        taRt.offsetMin = new Vector2(20f, 12f);
        taRt.offsetMax = new Vector2(-20f, -12f);
        textArea.AddComponent<RectMask2D>();

        TMP_Text ph = CreateText("Placeholder", textArea.transform, placeholder, 28f, FontStyles.Normal, TextMuted, multiline ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.MidlineLeft);
        ph.textWrappingMode = TextWrappingModes.Normal;
        StretchFull(ph.GetComponent<RectTransform>());

        TMP_Text txt = CreateText("Text", textArea.transform, string.Empty, 30f, FontStyles.Normal, Color.white, multiline ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.MidlineLeft);
        txt.textWrappingMode = TextWrappingModes.Normal;
        StretchFull(txt.GetComponent<RectTransform>());

        TMP_InputField field = obj.AddComponent<TMP_InputField>();
        field.textViewport = taRt;
        field.placeholder = ph;
        field.textComponent = txt;
        field.lineType = multiline ? TMP_InputField.LineType.MultiLineNewline : TMP_InputField.LineType.SingleLine;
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
