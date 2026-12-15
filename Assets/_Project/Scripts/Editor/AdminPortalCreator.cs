#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click Unity Editor tool that creates a Material 3 Panel_AdminPortal directly under
/// Canvas and wires AdminPortalController, FirebaseAdminService, FirebaseLocationLoader,
/// SettingsManager, ProfilePanelController, and BottomNavBarController automatically.
/// </summary>
public static class AdminPortalCreator
{
    private static readonly Color BgNavy = new Color32(11, 25, 44, 255);        // #0B192C
    private static readonly Color CardSurface = new Color32(19, 38, 66, 255);   // #132642
    private static readonly Color RowSurface = new Color32(27, 50, 82, 255);    // #1B3252
    private static readonly Color AccentCyan = new Color32(0, 229, 255, 255);   // #00E5FF
    private static readonly Color AccentAmber = new Color32(245, 158, 11, 255); // #F59E0B
    private static readonly Color AccentRed = new Color32(239, 68, 68, 255);    // #EF4444
    private static readonly Color TextDark = new Color32(11, 25, 44, 255);
    private static readonly Color TextMuted = new Color32(148, 163, 184, 255);

    [MenuItem("PMJWay/UI/Create Admin Portal (Material 3)")]
    public static void CreateAdminPortal()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Admin Portal Builder",
                "Sila hentikan Play Mode dahulu supaya perubahan kekal disimpan.",
                "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("PMJWay Admin Portal Builder", "Tiada Canvas dijumpai dalam scene ini.", "OK");
            return;
        }

        Transform existing = canvas.transform.Find("Panel_AdminPortal");
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing.gameObject);
        }

        Sprite cardSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_28", 128, 28);
        Sprite rowSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_20", 128, 20);
        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);

        // Root Panel_AdminPortal directly under Canvas (accessible from both Profile & Settings)
        GameObject panel = CreateUiObject("Panel_AdminPortal", canvas.transform);
        Undo.RegisterCreatedObjectUndo(panel, "Create Panel_AdminPortal");
        StretchFull(panel.GetComponent<RectTransform>());
        Image rootBg = panel.AddComponent<Image>();
        rootBg.color = BgNavy;

        AdminPortalController ctrl = panel.AddComponent<AdminPortalController>();
        ctrl.adminService = Object.FindAnyObjectByType<FirebaseAdminService>();
        ctrl.locationLoader = Object.FindAnyObjectByType<FirebaseLocationLoader>();
        if (Camera.main != null)
        {
            ctrl.arCameraTransform = Camera.main.transform;
        }

        SettingsManager settingsMgr = Object.FindAnyObjectByType<SettingsManager>();

        VerticalLayoutGroup rootLayout = panel.AddComponent<VerticalLayoutGroup>();
        rootLayout.padding = new RectOffset(48, 48, 72, 48);
        rootLayout.spacing = 22;
        rootLayout.childControlWidth = true;
        rootLayout.childControlHeight = true;
        rootLayout.childForceExpandWidth = true;
        rootLayout.childForceExpandHeight = false;

        // 1. Header Row
        GameObject header = CreateUiObject("Row_Header", panel.transform);
        AddLayoutHeight(header, 80);
        HorizontalLayoutGroup headerLayout = header.AddComponent<HorizontalLayoutGroup>();
        headerLayout.spacing = 16;
        headerLayout.childAlignment = TextAnchor.MiddleLeft;
        headerLayout.childControlWidth = true;
        headerLayout.childControlHeight = true;
        headerLayout.childForceExpandWidth = false;
        headerLayout.childForceExpandHeight = false;

        TMP_Text titleTxt = CreateTmpText("Text_Title", header.transform, "Portal Admin PMJWay", 38, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        LayoutElement titleLe = titleTxt.gameObject.AddComponent<LayoutElement>();
        titleLe.flexibleWidth = 1f;
        titleLe.preferredHeight = 64;

        Button closeBtn = CreatePillButton(header.transform, "Btn_CloseAdmin", "Tutup", RowSurface, Color.white, pillSprite, 150, 66);
        if (settingsMgr != null)
        {
            UnityEventTools.AddPersistentListener(closeBtn.onClick, settingsMgr.CloseAdminPortal);
        }

        // =========================================================================
        // 2. LOGIN GROUP (shown when signed out)
        // =========================================================================
        GameObject loginGroup = CreateUiObject("Group_Login", panel.transform);
        Image loginCardImg = loginGroup.AddComponent<Image>();
        loginCardImg.sprite = cardSprite;
        loginCardImg.type = Image.Type.Sliced;
        loginCardImg.color = CardSurface;
        VerticalLayoutGroup loginLayout = loginGroup.AddComponent<VerticalLayoutGroup>();
        loginLayout.padding = new RectOffset(32, 32, 36, 36);
        loginLayout.spacing = 20;
        loginLayout.childControlWidth = true;
        loginLayout.childControlHeight = true;
        loginLayout.childForceExpandWidth = true;
        loginLayout.childForceExpandHeight = false;

        TMP_Text loginHeading = CreateTmpText("Text_LoginHeading", loginGroup.transform, "Log Masuk Pentadbir", 32, FontStyles.Bold, AccentAmber, TextAlignmentOptions.Left);
        AddLayoutHeight(loginHeading.gameObject, 44);

        TMP_InputField emailInput = CreateStyledInput(loginGroup.transform, "Input_AdminEmail", "Emel Admin (cth: admin@pmjway.com)", rowSprite, false);
        TMP_InputField passInput = CreateStyledInput(loginGroup.transform, "Input_AdminPassword", "Kata Laluan Admin", rowSprite, true);

        Button loginBtn = CreateFullPillButton(loginGroup.transform, "Btn_AdminLogin", "LOG MASUK", AccentAmber, TextDark, pillSprite, 92);
        UnityEventTools.AddPersistentListener(loginBtn.onClick, ctrl.OnLoginButtonClicked);

        // =========================================================================
        // 3. EDITOR GROUP (shown when signed in)
        // =========================================================================
        GameObject editorGroup = CreateUiObject("Group_Editor", panel.transform);
        LayoutElement edLe = editorGroup.AddComponent<LayoutElement>();
        edLe.flexibleHeight = 1f;
        edLe.minHeight = 620f;
        Image editorBg = editorGroup.AddComponent<Image>();
        editorBg.sprite = cardSprite;
        editorBg.type = Image.Type.Sliced;
        editorBg.color = CardSurface;

        ScrollRect editorScroll = editorGroup.AddComponent<ScrollRect>();
        editorScroll.horizontal = false;
        editorScroll.vertical = true;

        GameObject viewport = CreateUiObject("Viewport", editorGroup.transform);
        StretchFull(viewport.GetComponent<RectTransform>(), 22f);
        viewport.AddComponent<RectMask2D>();
        editorScroll.viewport = viewport.GetComponent<RectTransform>();

        GameObject content = CreateUiObject("Content", viewport.transform);
        RectTransform cRt = content.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0f, 1f);
        cRt.anchorMax = new Vector2(1f, 1f);
        cRt.pivot = new Vector2(0.5f, 1f);
        cRt.anchoredPosition = Vector2.zero;
        cRt.sizeDelta = Vector2.zero;

        VerticalLayoutGroup cLayout = content.AddComponent<VerticalLayoutGroup>();
        cLayout.spacing = 16;
        cLayout.childControlWidth = true;
        cLayout.childControlHeight = true;
        cLayout.childForceExpandWidth = true;
        cLayout.childForceExpandHeight = false;
        ContentSizeFitter cFitter = content.AddComponent<ContentSizeFitter>();
        cFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        editorScroll.content = cRt;

        // Dropdown + "+ Baru" Row
        GameObject selectRow = CreateUiObject("Row_SelectLocation", content.transform);
        AddLayoutHeight(selectRow, 78);
        HorizontalLayoutGroup selLayout = selectRow.AddComponent<HorizontalLayoutGroup>();
        selLayout.spacing = 14;
        selLayout.childAlignment = TextAnchor.MiddleLeft;
        selLayout.childControlWidth = true;
        selLayout.childControlHeight = true;
        selLayout.childForceExpandWidth = false;
        selLayout.childForceExpandHeight = false;

        Transform mainMenu = canvas.transform.Find("Panel_MainMenu");
        TMP_Dropdown locDropdown = CreateDropdownClone(selectRow.transform, mainMenu, rowSprite);
        LayoutElement ddLe = locDropdown.gameObject.GetComponent<LayoutElement>();
        if (ddLe == null) ddLe = locDropdown.gameObject.AddComponent<LayoutElement>();
        ddLe.flexibleWidth = 1f;
        ddLe.preferredHeight = 76;

        Button newLocBtn = CreatePillButton(selectRow.transform, "Btn_NewLocation", "+ Baru", AccentCyan, TextDark, pillSprite, 170, 76);
        UnityEventTools.AddPersistentListener(newLocBtn.onClick, ctrl.OnNewLocationClicked);

        // Input fields
        TMP_InputField nameInput = CreateStyledInput(content.transform, "Input_LocationName", "Nama Lokasi", rowSprite, false);
        TMP_InputField blockInput = CreateStyledInput(content.transform, "Input_Block", "Blok (cth: Blok Akademik Barat)", rowSprite, false);
        TMP_InputField floorInput = CreateStyledInput(content.transform, "Input_Floor", "Aras (cth: Aras Bawah / Tingkat 1)", rowSprite, false);
        TMP_InputField catInput = CreateStyledInput(content.transform, "Input_Category", "Kategori (cth: Makmal / Bilik Kuliah)", rowSprite, false);
        TMP_InputField descInput = CreateStyledInput(content.transform, "Input_Description", "Penerangan Ringkas", rowSprite, false);

        // Room Status Toggle Button ("Status: Dibuka")
        Button statusToggleBtn = CreateFullPillButton(content.transform, "Btn_ToggleStatus", "Status: Dibuka", RowSurface, Color.white, pillSprite, 82, out TMP_Text statusToggleLbl);
        UnityEventTools.AddPersistentListener(statusToggleBtn.onClick, ctrl.OnToggleRoomStatusClicked);

        // AR Coordinate Capture Row
        GameObject coordRow = CreateUiObject("Row_Coordinates", content.transform);
        AddLayoutHeight(coordRow, 82);
        HorizontalLayoutGroup coordLayout = coordRow.AddComponent<HorizontalLayoutGroup>();
        coordLayout.spacing = 16;
        coordLayout.childAlignment = TextAnchor.MiddleLeft;
        coordLayout.childControlWidth = true;
        coordLayout.childControlHeight = true;
        coordLayout.childForceExpandWidth = false;
        coordLayout.childForceExpandHeight = false;

        Button captureBtn = CreatePillButton(coordRow.transform, "Btn_CaptureCoords", "Ambil Koordinat AR", AccentCyan, TextDark, pillSprite, 320, 78);
        UnityEventTools.AddPersistentListener(captureBtn.onClick, ctrl.OnCaptureCameraPositionClicked);

        TMP_Text coordsLbl = CreateTmpText("Text_Coordinates", coordRow.transform, "Koordinat: Belum ditetapkan", 22, FontStyles.Normal, TextMuted, TextAlignmentOptions.MidlineLeft);
        LayoutElement clLe = coordsLbl.gameObject.AddComponent<LayoutElement>();
        clLe.flexibleWidth = 1f;
        clLe.preferredHeight = 76;

        // Save & Delete Row
        GameObject actionRow = CreateUiObject("Row_SaveDelete", content.transform);
        AddLayoutHeight(actionRow, 88);
        HorizontalLayoutGroup actLayout = actionRow.AddComponent<HorizontalLayoutGroup>();
        actLayout.spacing = 16;
        actLayout.childControlWidth = true;
        actLayout.childControlHeight = true;
        actLayout.childForceExpandWidth = true;
        actLayout.childForceExpandHeight = false;

        Button saveBtn = CreateFullPillButton(actionRow.transform, "Btn_Save", "SIMPAN", AccentAmber, TextDark, pillSprite, 86);
        UnityEventTools.AddPersistentListener(saveBtn.onClick, ctrl.OnSaveLocationClicked);

        Button deleteBtn = CreateFullPillButton(actionRow.transform, "Btn_Delete", "PADAM", AccentRed, Color.white, pillSprite, 86);
        UnityEventTools.AddPersistentListener(deleteBtn.onClick, ctrl.OnDeleteLocationClicked);

        // Logout Button
        Button logoutBtn = CreateFullPillButton(content.transform, "Btn_Logout", "Log Keluar", RowSurface, Color.white, pillSprite, 78);
        UnityEventTools.AddPersistentListener(logoutBtn.onClick, ctrl.OnLogoutButtonClicked);

        // 4. Status Feedback Text at bottom
        TMP_Text statusMsg = CreateTmpText("Text_StatusMessage", panel.transform, string.Empty, 23, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Center);
        AddLayoutHeight(statusMsg.gameObject, 52);

        // Wire all AdminPortalController fields
        ctrl.loginGroup = loginGroup;
        ctrl.editorGroup = editorGroup;
        ctrl.emailInput = emailInput;
        ctrl.passwordInput = passInput;
        ctrl.statusMessageText = statusMsg;
        ctrl.existingLocationDropdown = locDropdown;
        ctrl.nameInput = nameInput;
        ctrl.blockInput = blockInput;
        ctrl.floorInput = floorInput;
        ctrl.categoryInput = catInput;
        ctrl.descriptionInput = descInput;
        ctrl.statusToggleLabel = statusToggleLbl;
        ctrl.coordinatesLabel = coordsLbl;

        // Wire SettingsManager, ProfilePanelController, and BottomNavBarController
        if (settingsMgr != null)
        {
            Undo.RecordObject(settingsMgr, "Wire Panel_AdminPortal to SettingsManager");
            settingsMgr.adminPortalPanel = panel;
            EditorUtility.SetDirty(settingsMgr);
        }

        ProfilePanelController profileCtrl = Object.FindAnyObjectByType<ProfilePanelController>(FindObjectsInactive.Include);
        if (profileCtrl != null)
        {
            Undo.RecordObject(profileCtrl, "Wire Panel_AdminPortal to ProfilePanelController");
            profileCtrl.adminPortalPanel = panel;
            EditorUtility.SetDirty(profileCtrl);
        }

        BottomNavBarController navCtrl = canvas.GetComponent<BottomNavBarController>();
        if (navCtrl != null)
        {
            Undo.RecordObject(navCtrl, "Wire Panel_AdminPortal to BottomNavBarController");
            navCtrl.adminPortalPanel = panel;
            EditorUtility.SetDirty(navCtrl);
        }

        // Place Panel_AdminPortal above Panel_Profile & BottomNavBar, below Panel_TAC
        panel.transform.SetAsLastSibling();
        Transform tac = canvas.transform.Find("Panel_TAC");
        if (tac != null) tac.SetAsLastSibling();

        panel.SetActive(false);
        Selection.activeGameObject = panel;
        EditorUtility.SetDirty(panel);

        Debug.Log("[PMJWay] Material 3 Panel_AdminPortal created and wired to SettingsManager, Profile, and BottomNavBar.");
    }

    private static TMP_Dropdown CreateDropdownClone(Transform parent, Transform mainMenu, Sprite rowSprite)
    {
        Transform donor = mainMenu != null ? mainMenu.Find("Dropdown_StartPoint") : null;
        if (donor != null)
        {
            GameObject clone = Object.Instantiate(donor.gameObject, parent);
            clone.name = "Dropdown_ExistingLocations";
            clone.SetActive(true);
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
                    dd.captionText.fontStyle = FontStyles.Bold;
                    RectTransform capRt = dd.captionText.rectTransform;
                    capRt.offsetMin = new Vector2(24f, 6f);
                    capRt.offsetMax = new Vector2(-56f, -6f);
                }
            }
            return dd;
        }

        GameObject fb = CreateUiObject("Dropdown_ExistingLocations", parent);
        Image fbImg = fb.AddComponent<Image>();
        fbImg.sprite = rowSprite;
        fbImg.type = Image.Type.Sliced;
        fbImg.color = RowSurface;
        return fb.AddComponent<TMP_Dropdown>();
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
        TMP_Text txt = CreateTmpText("Text", obj.transform, label, 23, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
        StretchFull(txt.GetComponent<RectTransform>());
        return btn;
    }

    private static Button CreateFullPillButton(Transform parent, string name, string label, Color bgColor, Color textColor, Sprite pillSprite, float height)
    {
        return CreateFullPillButton(parent, name, label, bgColor, textColor, pillSprite, height, out _);
    }

    private static Button CreateFullPillButton(Transform parent, string name, string label, Color bgColor, Color textColor, Sprite pillSprite, float height, out TMP_Text textOut)
    {
        GameObject obj = CreateUiObject(name, parent);
        AddLayoutHeight(obj, height);
        Image bg = obj.AddComponent<Image>();
        bg.sprite = pillSprite;
        bg.type = Image.Type.Sliced;
        bg.color = bgColor;
        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = bg;
        textOut = CreateTmpText("Text", obj.transform, label, 25, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
        StretchFull(textOut.GetComponent<RectTransform>());
        return btn;
    }

    private static TMP_InputField CreateStyledInput(Transform parent, string name, string placeholderText, Sprite bgSprite, bool isPassword)
    {
        GameObject obj = CreateUiObject(name, parent);
        AddLayoutHeight(obj, 76);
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
        if (isPassword)
        {
            field.contentType = TMP_InputField.ContentType.Password;
        }
        return field;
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
