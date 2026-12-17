#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click Unity Editor tool that creates:
///   1. Panel_Profile ("Profil & Akaun" with Login/Register + Admin Portal card)
///   2. Panel_BottomNavBar (Material 3 floating 3-tab bar: Home | Navigation | Profile)
/// and wires BottomNavBarController & ProfilePanelController automatically.
/// </summary>
public static class BottomNavAndProfileCreator
{
    private static readonly Color BgNavy = new Color32(11, 25, 44, 255);        // #0B192C
    private static readonly Color CardSurface = new Color32(19, 38, 66, 255);   // #132642
    private static readonly Color RowSurface = new Color32(27, 50, 82, 255);    // #1B3252
    private static readonly Color AccentCyan = new Color32(0, 229, 255, 255);   // #00E5FF
    private static readonly Color AccentAmber = new Color32(245, 158, 11, 255); // #F59E0B
    private static readonly Color AccentRed = new Color32(239, 68, 68, 255);    // #EF4444
    private static readonly Color TextDark = new Color32(11, 25, 44, 255);
    private static readonly Color TextMuted = new Color32(148, 163, 184, 255);

    [MenuItem("PMJWay/UI/Add Bottom Nav & Profile")]
    public static void AddBottomNavAndProfile()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Bottom Nav Builder",
                "Sila hentikan Play Mode dahulu supaya perubahan kekal disimpan.",
                "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("PMJWay Bottom Nav Builder", "Tiada Canvas dijumpai dalam scene ini.", "OK");
            return;
        }

        // Remove previous copies if rebuilding
        Transform oldProfile = canvas.transform.Find("Panel_Profile");
        if (oldProfile != null) Undo.DestroyObjectImmediate(oldProfile.gameObject);

        Transform oldNav = canvas.transform.Find("Panel_BottomNavBar");
        if (oldNav != null) Undo.DestroyObjectImmediate(oldNav.gameObject);

        Sprite cardSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_28", 128, 28);
        Sprite rowSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_20", 128, 20);
        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);

        // =========================================================================
        // 1. PANEL_PROFILE (04 — Profile & Admin Portal)
        // =========================================================================
        GameObject profilePanel = CreateUiObject("Panel_Profile", canvas.transform);
        Undo.RegisterCreatedObjectUndo(profilePanel, "Create Panel_Profile");
        StretchFull(profilePanel.GetComponent<RectTransform>());
        Image profileBg = profilePanel.AddComponent<Image>();
        profileBg.color = BgNavy;

        VerticalLayoutGroup profLayout = profilePanel.AddComponent<VerticalLayoutGroup>();
        profLayout.padding = new RectOffset(56, 56, 76, 200); // Extra bottom padding for Bottom Nav Bar
        profLayout.spacing = 28;
        profLayout.childControlWidth = true;
        profLayout.childControlHeight = true;
        profLayout.childForceExpandWidth = true;
        profLayout.childForceExpandHeight = false;

        TMP_Text screenTitle = CreateTmpText("Text_ProfileTitle", profilePanel.transform, "Profil & Akaun", 44, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        AddLayoutHeight(screenTitle.gameObject, 60);

        // Account Card
        GameObject accCard = CreateUiObject("Card_Account", profilePanel.transform);
        Image accBg = accCard.AddComponent<Image>();
        accBg.sprite = cardSprite;
        accBg.type = Image.Type.Sliced;
        accBg.color = CardSurface;
        VerticalLayoutGroup accLayout = accCard.AddComponent<VerticalLayoutGroup>();
        accLayout.padding = new RectOffset(32, 32, 32, 32);
        accLayout.spacing = 24;
        accLayout.childControlWidth = true;
        accLayout.childControlHeight = true;
        accLayout.childForceExpandWidth = true;
        accLayout.childForceExpandHeight = false;

        // Avatar + Name Row
        GameObject userRow = CreateUiObject("Row_User", accCard.transform);
        AddLayoutHeight(userRow, 112);
        HorizontalLayoutGroup userRowLayout = userRow.AddComponent<HorizontalLayoutGroup>();
        userRowLayout.spacing = 24;
        userRowLayout.childAlignment = TextAnchor.MiddleLeft;
        userRowLayout.childControlWidth = true;
        userRowLayout.childControlHeight = true;
        userRowLayout.childForceExpandWidth = false;
        userRowLayout.childForceExpandHeight = false;

        GameObject avatarObj = CreateUiObject("Avatar_Circle", userRow.transform);
        LayoutElement avLe = avatarObj.AddComponent<LayoutElement>();
        avLe.minWidth = 104;
        avLe.preferredWidth = 104;
        avLe.minHeight = 104;
        avLe.preferredHeight = 104;
        Image avImg = avatarObj.AddComponent<Image>();
        avImg.sprite = pillSprite;
        avImg.type = Image.Type.Sliced;
        avImg.color = new Color32(0, 229, 255, 45);
        TMP_Text avTxt = CreateTmpText("Text_Avatar", avatarObj.transform, "PMJ", 26, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Center);
        StretchFull(avTxt.GetComponent<RectTransform>());

        GameObject nameCol = CreateUiObject("NameCol", userRow.transform);
        LayoutElement ncLe = nameCol.AddComponent<LayoutElement>();
        ncLe.flexibleWidth = 1f;
        ncLe.preferredHeight = 100;
        VerticalLayoutGroup ncLayout = nameCol.AddComponent<VerticalLayoutGroup>();
        ncLayout.spacing = 6;
        ncLayout.childAlignment = TextAnchor.MiddleLeft;
        ncLayout.childControlWidth = true;
        ncLayout.childControlHeight = true;

        TMP_Text userNameTxt = CreateTmpText("Text_UserName", nameCol.transform, "Pelajar / Pelawat PMJ", 32, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        AddLayoutHeight(userNameTxt.gameObject, 42);
        TMP_Text userSubTxt = CreateTmpText("Text_UserSubtitle", nameCol.transform, "Log masuk untuk simpan profil & lokasi kegemaran", 22, FontStyles.Normal, TextMuted, TextAlignmentOptions.Left);
        AddLayoutHeight(userSubTxt.gameObject, 48);

        // Guest Buttons Row (Log Masuk | Daftar Akaun)
        GameObject guestRow = CreateUiObject("Row_GuestButtons", accCard.transform);
        AddLayoutHeight(guestRow, 86);
        HorizontalLayoutGroup guestLayout = guestRow.AddComponent<HorizontalLayoutGroup>();
        guestLayout.spacing = 20;
        guestLayout.childControlWidth = true;
        guestLayout.childControlHeight = true;
        guestLayout.childForceExpandWidth = true;
        guestLayout.childForceExpandHeight = false;

        Button loginBtn = CreatePillButton(guestRow.transform, "Btn_OpenLogin", "Log Masuk", AccentAmber, TextDark, pillSprite, 86, out TMP_Text loginBtnTxt);
        Button registerBtn = CreatePillButton(guestRow.transform, "Btn_OpenRegister", "Daftar Akaun", RowSurface, AccentCyan, pillSprite, 86, out TMP_Text registerBtnTxt);

        // Logout Button (visible when signed in)
        Button logoutBtn = CreatePillButton(accCard.transform, "Btn_Logout", "Log Keluar", AccentRed, Color.white, pillSprite, 84, out TMP_Text logoutBtnTxt);
        logoutBtn.gameObject.SetActive(false);

        // Inline Auth Form Card (hidden until Log Masuk / Daftar Akaun tapped)
        GameObject authCard = CreateUiObject("Card_AuthForm", profilePanel.transform);
        Image authBg = authCard.AddComponent<Image>();
        authBg.sprite = cardSprite;
        authBg.type = Image.Type.Sliced;
        authBg.color = CardSurface;
        VerticalLayoutGroup authLayout = authCard.AddComponent<VerticalLayoutGroup>();
        authLayout.padding = new RectOffset(28, 28, 28, 28);
        authLayout.spacing = 16;
        authLayout.childControlWidth = true;
        authLayout.childControlHeight = true;
        authLayout.childForceExpandWidth = true;
        authLayout.childForceExpandHeight = false;

        TMP_Text authTitle = CreateTmpText("Text_AuthTitle", authCard.transform, "Log Masuk PMJWay", 30, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Left);
        AddLayoutHeight(authTitle.gameObject, 42);

        TMP_InputField nameInput = CreateStyledInput(authCard.transform, "Input_Name", "Nama Penuh", rowSprite, false);
        TMP_InputField emailInput = CreateStyledInput(authCard.transform, "Input_Email", "Emel (cth: pelajar@pmj.edu.my)", rowSprite, false);
        TMP_InputField passInput = CreateStyledInput(authCard.transform, "Input_Password", "Kata Laluan (min 6 aksara)", rowSprite, true);

        TMP_Text authStatus = CreateTmpText("Text_AuthStatus", authCard.transform, string.Empty, 22, FontStyles.Bold, AccentAmber, TextAlignmentOptions.Center);
        AddLayoutHeight(authStatus.gameObject, 32);

        GameObject authBtnRow = CreateUiObject("Row_AuthActions", authCard.transform);
        AddLayoutHeight(authBtnRow, 84);
        HorizontalLayoutGroup authBtnLayout = authBtnRow.AddComponent<HorizontalLayoutGroup>();
        authBtnLayout.spacing = 16;
        authBtnLayout.childControlWidth = true;
        authBtnLayout.childControlHeight = true;
        authBtnLayout.childForceExpandWidth = true;
        authBtnLayout.childForceExpandHeight = false;

        Button submitAuthBtn = CreatePillButton(authBtnRow.transform, "Btn_SubmitAuth", "LOG MASUK", AccentAmber, TextDark, pillSprite, 84, out TMP_Text submitAuthTxt);
        Button cancelAuthBtn = CreatePillButton(authBtnRow.transform, "Btn_CancelAuth", "Batal", RowSurface, Color.white, pillSprite, 84, out TMP_Text cancelAuthTxt);
        authCard.SetActive(false);

        // Staff Admin Portal Card
        GameObject adminCard = CreateUiObject("Card_AdminPortal", profilePanel.transform);
        Image adminBg = adminCard.AddComponent<Image>();
        adminBg.sprite = cardSprite;
        adminBg.type = Image.Type.Sliced;
        adminBg.color = CardSurface;
        VerticalLayoutGroup adminLayout = adminCard.AddComponent<VerticalLayoutGroup>();
        adminLayout.padding = new RectOffset(32, 32, 32, 32);
        adminLayout.spacing = 16;
        adminLayout.childControlWidth = true;
        adminLayout.childControlHeight = true;
        adminLayout.childForceExpandWidth = true;
        adminLayout.childForceExpandHeight = false;

        TMP_Text adminBadge = CreateTmpText("Text_AdminBadge", adminCard.transform, "Khas Untuk Staf & Pentadbir", 22, FontStyles.Bold, AccentAmber, TextAlignmentOptions.Left);
        AddLayoutHeight(adminBadge.gameObject, 32);

        TMP_Text adminTitle = CreateTmpText("Text_AdminTitle", adminCard.transform, "Portal Admin PMJWay", 34, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        AddLayoutHeight(adminTitle.gameObject, 44);

        TMP_Text adminDesc = CreateTmpText(
            "Text_AdminDesc",
            adminCard.transform,
            "Urus 104+ lokasi kampus, tukar status Dibuka/Ditutup, dan tangkap koordinat AR secara langsung.",
            23,
            FontStyles.Normal,
            TextMuted,
            TextAlignmentOptions.Left);
        AddLayoutHeight(adminDesc.gameObject, 88);

        Button openAdminBtn = CreatePillButton(adminCard.transform, "Btn_OpenAdminPortal", "BUKA PORTAL ADMIN", RowSurface, AccentAmber, pillSprite, 92, out TMP_Text openAdminTxt);

        // Wire ProfilePanelController
        ProfilePanelController profileCtrl = profilePanel.AddComponent<ProfilePanelController>();
        SettingsManager settingsMgr = Object.FindAnyObjectByType<SettingsManager>();
        profileCtrl.settingsManager = settingsMgr;
        if (settingsMgr != null) profileCtrl.adminPortalPanel = settingsMgr.adminPortalPanel;
        profileCtrl.screenTitleText = screenTitle;
        profileCtrl.userNameText = userNameTxt;
        profileCtrl.userSubtitleText = userSubTxt;
        profileCtrl.guestButtonsRow = guestRow;
        profileCtrl.openLoginButton = loginBtn;
        profileCtrl.openLoginButtonText = loginBtnTxt;
        profileCtrl.openRegisterButton = registerBtn;
        profileCtrl.openRegisterButtonText = registerBtnTxt;
        profileCtrl.logoutButton = logoutBtn;
        profileCtrl.logoutButtonText = logoutBtnTxt;
        profileCtrl.authFormCard = authCard;
        profileCtrl.authFormTitleText = authTitle;
        profileCtrl.nameInput = nameInput;
        profileCtrl.emailInput = emailInput;
        profileCtrl.passwordInput = passInput;
        profileCtrl.submitAuthButton = submitAuthBtn;
        profileCtrl.submitAuthButtonText = submitAuthTxt;
        profileCtrl.cancelAuthButton = cancelAuthBtn;
        profileCtrl.cancelAuthButtonText = cancelAuthTxt;
        profileCtrl.authStatusText = authStatus;
        profileCtrl.adminBadgeText = adminBadge;
        profileCtrl.adminTitleText = adminTitle;
        profileCtrl.adminDescText = adminDesc;
        profileCtrl.openAdminPortalButton = openAdminBtn;
        profileCtrl.openAdminPortalButtonText = openAdminTxt;

        profilePanel.SetActive(false);

        // =========================================================================
        // 2. FLOATING MATERIAL 3 BOTTOM NAVIGATION BAR (Home | Navigation | Profile)
        // =========================================================================
        GameObject navBar = CreateUiObject("Panel_BottomNavBar", canvas.transform);
        Undo.RegisterCreatedObjectUndo(navBar, "Create Panel_BottomNavBar");

        RectTransform navRt = navBar.GetComponent<RectTransform>();
        navRt.anchorMin = new Vector2(0f, 0f);
        navRt.anchorMax = new Vector2(1f, 0f);
        navRt.pivot = new Vector2(0.5f, 0f);
        navRt.anchoredPosition = new Vector2(0f, 36f);
        navRt.sizeDelta = new Vector2(-112f, 128f);

        Image navBg = navBar.AddComponent<Image>();
        navBg.sprite = pillSprite;
        navBg.type = Image.Type.Sliced;
        navBg.color = CardSurface;

        HorizontalLayoutGroup navLayout = navBar.AddComponent<HorizontalLayoutGroup>();
        navLayout.padding = new RectOffset(20, 20, 14, 14);
        navLayout.spacing = 16;
        navLayout.childAlignment = TextAnchor.MiddleCenter;
        navLayout.childControlWidth = true;
        navLayout.childControlHeight = true;
        navLayout.childForceExpandWidth = true;
        navLayout.childForceExpandHeight = true;

        Button homeBtn = CreateNavTab(navBar.transform, "Tab_Home", "H", "Utama", pillSprite, out Image homeBg, out TMP_Text homeIcon, out TMP_Text homeLabel);
        Button navBtn = CreateNavTab(navBar.transform, "Tab_Navigation", "AR", "Navigasi", pillSprite, out Image navTabBg, out TMP_Text navIcon, out TMP_Text navLabel);
        Button profBtn = CreateNavTab(navBar.transform, "Tab_Profile", "P", "Profil", pillSprite, out Image profTabBg, out TMP_Text profIcon, out TMP_Text profLabel);

        // Wire BottomNavBarController on Canvas (stays active even when navBarRoot hides!)
        BottomNavBarController navCtrl = canvas.GetComponent<BottomNavBarController>();
        if (navCtrl == null)
        {
            navCtrl = Undo.AddComponent<BottomNavBarController>(canvas.gameObject);
        }

        navCtrl.navBarRoot = navBar;
        navCtrl.mainMenuPanel = canvas.transform.Find("Panel_MainMenu")?.gameObject;
        navCtrl.profilePanel = profilePanel;
        navCtrl.navigationUI = Object.FindAnyObjectByType<NavigationUIController>();
        navCtrl.tacPanel = canvas.transform.Find("Panel_TAC")?.gameObject;
        navCtrl.navigationHudPanel = canvas.transform.Find("Panel_Navigation")?.gameObject;
        navCtrl.arrivalPanel = canvas.transform.Find("Panel_Arrival")?.gameObject;

        Transform mainMenu = canvas.transform.Find("Panel_MainMenu");
        if (mainMenu != null)
        {
            navCtrl.settingsPanel = mainMenu.Find("Panel_Settings")?.gameObject;
            navCtrl.timetableModalPanel = mainMenu.Find("Panel_TimetableModal")?.gameObject;
        }
        if (settingsMgr != null)
        {
            navCtrl.adminPortalPanel = settingsMgr.adminPortalPanel;
        }

        navCtrl.homeTabButton = homeBtn;
        navCtrl.homeTabBg = homeBg;
        navCtrl.homeTabIcon = homeIcon;
        navCtrl.homeTabLabel = homeLabel;

        navCtrl.navigationTabButton = navBtn;
        navCtrl.navigationTabBg = navTabBg;
        navCtrl.navigationTabIcon = navIcon;
        navCtrl.navigationTabLabel = navLabel;

        navCtrl.profileTabButton = profBtn;
        navCtrl.profileTabBg = profTabBg;
        navCtrl.profileTabIcon = profIcon;
        navCtrl.profileTabLabel = profLabel;

        // Keep Panel_TAC at the very top of Canvas sibling order so onboarding covers everything
        Transform tac = canvas.transform.Find("Panel_TAC");
        if (tac != null) tac.SetAsLastSibling();

        Selection.activeGameObject = navBar;
        EditorUtility.SetDirty(canvas.gameObject);

        Debug.Log("[PMJWay] Bottom Navigation Bar (Home | Navigation | Profile) and Panel_Profile created & wired.");
    }

    [MenuItem("PMJWay/UI/Switch Navbar Tab to Timetable")]
    public static void SwitchNavbarTabToTimetable()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Navbar Updater",
                "Sila hentikan Play Mode dahulu supaya perubahan kekal disimpan.",
                "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        BottomNavBarController navCtrl = canvas.GetComponent<BottomNavBarController>();
        Transform navBar = canvas.transform.Find("Panel_BottomNavBar");
        if (navBar == null || navCtrl == null)
        {
            EditorUtility.DisplayDialog("PMJWay Navbar Updater", "Panel_BottomNavBar tidak dijumpai.", "OK");
            return;
        }

        // 1. Update middle tab icon -> Calendar & label -> Jadual / Timetable
        Transform midTab = navBar.Find("Tab_Navigation") ?? navBar.Find("Tab_Timetable");
        if (midTab != null)
        {
            Undo.RecordObject(midTab.gameObject, "Switch Navbar Tab to Timetable");
            midTab.name = "Tab_Timetable";

            Image iconImg = midTab.Find("Text_Icon/Img_TabIcon")?.GetComponent<Image>();
            if (iconImg != null)
            {
                iconImg.sprite = RoundedUiSpriteUtility.GetOrCreateIconSprite("Calendar");
                EditorUtility.SetDirty(iconImg);
            }

            TMP_Text lbl = midTab.Find("Text_Label")?.GetComponent<TMP_Text>();
            if (lbl != null)
            {
                lbl.text = "Jadual";
                EditorUtility.SetDirty(lbl);
            }
        }

        // 2. Move Panel_TimetableModal directly under Canvas so it behaves as a top-level tab page
        //    alongside Panel_MainMenu & Panel_Profile, with bottom padding (216px) for the floating Bottom Nav Bar!
        TimetableController ttCtrl = Object.FindAnyObjectByType<TimetableController>(FindObjectsInactive.Include);
        Transform modal = canvas.transform.Find("Panel_TimetableModal")
                          ?? canvas.transform.Find("Panel_MainMenu/Panel_TimetableModal");

        if (modal != null)
        {
            Undo.SetTransformParent(modal, canvas.transform, "Move Panel_TimetableModal under Canvas");
            RectTransform mRt = modal.GetComponent<RectTransform>();
            mRt.anchorMin = Vector2.zero;
            mRt.anchorMax = Vector2.one;
            mRt.offsetMin = Vector2.zero;
            mRt.offsetMax = Vector2.zero;

            VerticalLayoutGroup mLayout = modal.GetComponent<VerticalLayoutGroup>();
            if (mLayout != null)
            {
                Undo.RecordObject(mLayout, "Add bottom padding for BottomNavBar");
                mLayout.padding = new RectOffset(48, 48, 72, 216);
            }

            int navIndex = navBar.GetSiblingIndex();
            modal.SetSiblingIndex(Mathf.Max(0, navIndex));
            EditorUtility.SetDirty(modal.gameObject);
        }

        Undo.RecordObject(navCtrl, "Wire Timetable tab to BottomNavBarController");
        navCtrl.timetableController = ttCtrl;
        if (modal != null) navCtrl.timetableModalPanel = modal.gameObject;
        EditorUtility.SetDirty(navCtrl);

        EditorUtility.SetDirty(canvas.gameObject);
        Debug.Log("[PMJWay] Navbar middle tab switched to Timetable (Jadual) with oval active highlight!");
    }

    [MenuItem("PMJWay/UI/Add Firebase Favorites to Profile")]
    public static void AddFirebaseFavoritesToProfile()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Firebase Profile Builder",
                "Sila hentikan Play Mode dahulu supaya perubahan kekal disimpan.",
                "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        Transform profilePanel = canvas.transform.Find("Panel_Profile");
        if (profilePanel == null)
        {
            EditorUtility.DisplayDialog("PMJWay Firebase Profile Builder", "Panel_Profile tidak dijumpai.", "OK");
            return;
        }

        // 1. Ensure FirebaseUserService exists on FirebaseManager (or Canvas)
        FirebaseUserService userSvc = Object.FindAnyObjectByType<FirebaseUserService>();
        if (userSvc == null)
        {
            FirebaseAdminService adminSvc = Object.FindAnyObjectByType<FirebaseAdminService>();
            GameObject host = adminSvc != null ? adminSvc.gameObject : canvas.gameObject;
            userSvc = Undo.AddComponent<FirebaseUserService>(host);
            if (adminSvc != null)
            {
                userSvc.firebaseWebApiKey = adminSvc.firebaseWebApiKey;
                userSvc.databaseUrl = adminSvc.databaseUrl;
            }
            EditorUtility.SetDirty(host);
        }

        // 2. Rebuild Card_Favorites cleanly inside Panel_Profile
        Transform existingFav = profilePanel.Find("Card_Favorites");
        if (existingFav != null) Undo.DestroyObjectImmediate(existingFav.gameObject);

        Sprite cardSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_28", 128, 28);
        Sprite rowSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_20", 128, 20);
        Sprite badgeSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_16", 96, 16);
        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);
        Sprite borderCardSprite = RoundedUiSpriteUtility.GetOrCreateRoundedBorderSprite("UI_Border_28", 128, 28, 3f);

        GameObject favCard = CreateUiObject("Card_Favorites", profilePanel);
        Undo.RegisterCreatedObjectUndo(favCard, "Create Card_Favorites");

        Image favBg = favCard.AddComponent<Image>();
        favBg.sprite = cardSprite;
        favBg.type = Image.Type.Sliced;
        favBg.color = CardSurface;

        VerticalLayoutGroup favLayout = favCard.AddComponent<VerticalLayoutGroup>();
        favLayout.padding = new RectOffset(32, 32, 26, 26);
        favLayout.spacing = 16;
        favLayout.childControlWidth = true;
        favLayout.childControlHeight = true;
        favLayout.childForceExpandWidth = true;
        favLayout.childForceExpandHeight = false;

        // Place Card_Favorites right after Card_AuthForm (or Card_Account)
        Transform authCard = profilePanel.Find("Card_AuthForm");
        Transform accCard = profilePanel.Find("Card_Account");
        if (authCard != null) favCard.transform.SetSiblingIndex(authCard.GetSiblingIndex() + 1);
        else if (accCard != null) favCard.transform.SetSiblingIndex(accCard.GetSiblingIndex() + 1);

        // Header
        TMP_Text favTitle = CreateTmpText("Text_FavoritesTitle", favCard.transform, "Lokasi Kegemaran", 32, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        AddLayoutHeight(favTitle.gameObject, 42);

        TMP_Text favSub = CreateTmpText("Text_FavoritesSubtitle", favCard.transform, "Disimpan di peranti • Log masuk untuk sync", 22, FontStyles.Normal, TextMuted, TextAlignmentOptions.Left);
        AddLayoutHeight(favSub.gameObject, 30);

        // Add Input + "+ Simpan" Row
        GameObject addRow = CreateUiObject("Row_AddFavorite", favCard.transform);
        AddLayoutHeight(addRow, 76);
        HorizontalLayoutGroup addLayout = addRow.AddComponent<HorizontalLayoutGroup>();
        addLayout.spacing = 14;
        addLayout.childControlWidth = true;
        addLayout.childControlHeight = true;
        addLayout.childForceExpandWidth = false;
        addLayout.childForceExpandHeight = false;

        TMP_InputField addInput = CreateStyledInput(addRow.transform, "Input_AddFavorite", "Tambah kegemaran (cth: Makmal FIS / BK4)", rowSprite, false);
        LayoutElement aiLe = addInput.GetComponent<LayoutElement>();
        aiLe.flexibleWidth = 1f;
        aiLe.minHeight = 76;
        aiLe.preferredHeight = 76;

        Button addBtn = CreatePillButton(addRow.transform, "Btn_AddFavorite", "+ Simpan", AccentCyan, TextDark, pillSprite, 76, out TMP_Text addBtnTxt);
        LayoutElement abLe = addBtn.GetComponent<LayoutElement>();
        abLe.minWidth = 186;
        abLe.preferredWidth = 186;

        // Favorites List Container
        GameObject favContent = CreateUiObject("FavoritesContent", favCard.transform);
        VerticalLayoutGroup fcLayout = favContent.AddComponent<VerticalLayoutGroup>();
        fcLayout.spacing = 10;
        fcLayout.childControlWidth = true;
        fcLayout.childControlHeight = true;
        fcLayout.childForceExpandWidth = true;
        fcLayout.childForceExpandHeight = false;

        TMP_Text emptyTxt = CreateTmpText("Text_FavoritesEmpty", favContent.transform, "Tiada lokasi kegemaran lagi. Tambah di atas.", 22, FontStyles.Normal, TextMuted, TextAlignmentOptions.Center);
        AddLayoutHeight(emptyTxt.gameObject, 44);

        // Row Template
        GameObject rowTpl = CreateUiObject("Row_FavoriteTemplate", favContent.transform);
        AddLayoutHeight(rowTpl, 76);
        Image rBg = rowTpl.AddComponent<Image>();
        rBg.sprite = rowSprite;
        rBg.type = Image.Type.Sliced;
        rBg.color = RowSurface;

        HorizontalLayoutGroup rLayout = rowTpl.AddComponent<HorizontalLayoutGroup>();
        rLayout.padding = new RectOffset(20, 14, 10, 10);
        rLayout.spacing = 12;
        rLayout.childAlignment = TextAnchor.MiddleLeft;
        rLayout.childControlWidth = true;
        rLayout.childControlHeight = true;
        rLayout.childForceExpandWidth = false;
        rLayout.childForceExpandHeight = false;

        TMP_Text rowName = CreateTmpText("Text_FavName", rowTpl.transform, "Makmal FIS", 25, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft);
        LayoutElement rnLe = rowName.gameObject.AddComponent<LayoutElement>();
        rnLe.flexibleWidth = 1f;
        rnLe.preferredHeight = 56;

        Button goBtn = CreatePillButton(rowTpl.transform, "Btn_FavGo", "Pergi ->", AccentAmber, TextDark, pillSprite, 56);
        LayoutElement goLe = goBtn.GetComponent<LayoutElement>();
        goLe.minWidth = 136;
        goLe.preferredWidth = 136;

        Button delBtn = CreatePillButton(rowTpl.transform, "Btn_FavDelete", "X", AccentRed, Color.white, badgeSprite, 56);
        LayoutElement delLe = delBtn.GetComponent<LayoutElement>();
        delLe.minWidth = 56;
        delLe.preferredWidth = 56;

        rowTpl.SetActive(false);

        TMP_Text statusTxt = CreateTmpText("Text_FavoritesStatus", favCard.transform, string.Empty, 21, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Center);
        AddLayoutHeight(statusTxt.gameObject, 28);

        // Cyan Border_Overlay on Card_Favorites
        GameObject borderObj = CreateUiObject("Border_Overlay", favCard.transform);
        StretchFull(borderObj.GetComponent<RectTransform>());
        borderObj.AddComponent<LayoutElement>().ignoreLayout = true;
        Image borderImg = borderObj.AddComponent<Image>();
        borderImg.sprite = borderCardSprite;
        borderImg.type = Image.Type.Sliced;
        borderImg.color = new Color32(0, 229, 255, 95);
        borderImg.raycastTarget = false;

        // Wire ProfilePanelController
        ProfilePanelController profCtrl = profilePanel.GetComponent<ProfilePanelController>();
        if (profCtrl != null)
        {
            Undo.RecordObject(profCtrl, "Wire Firebase Favorites to ProfilePanelController");
            profCtrl.userService = userSvc;
            profCtrl.navigationUI = Object.FindAnyObjectByType<NavigationUIController>();
            profCtrl.bottomNavBar = canvas.GetComponent<BottomNavBarController>();
            profCtrl.favoritesTitleText = favTitle;
            profCtrl.favoritesSubtitleText = favSub;
            profCtrl.addFavoriteInput = addInput;
            profCtrl.addFavoriteButton = addBtn;
            profCtrl.addFavoriteButtonText = addBtnTxt;
            profCtrl.favoritesContent = favContent.transform;
            profCtrl.favoriteRowTemplate = rowTpl;
            profCtrl.favoritesEmptyText = emptyTxt;
            profCtrl.favoritesStatusText = statusTxt;
            EditorUtility.SetDirty(profCtrl);
        }

        // Refresh ThemeManager & Animations if present
        if (canvas.GetComponent<ThemeManager>() != null)
        {
            FinalUiPolishCreator.ApplyFinalPolish();
        }
        KhairulScreensUpgrader.UpgradeAllThreeScreens();
        UiMotionInstaller.AddMaterial3Animations();

        EditorUtility.SetDirty(canvas.gameObject);
        Debug.Log("[PMJWay] FirebaseUserService and Card_Favorites added to Panel_Profile!");
    }

    private static Button CreateNavTab(
        Transform parent,
        string name,
        string iconGlyph,
        string label,
        Sprite pillSprite,
        out Image bgImg,
        out TMP_Text iconOut,
        out TMP_Text labelOut)
    {
        GameObject tab = CreateUiObject(name, parent);
        bgImg = tab.AddComponent<Image>();
        bgImg.sprite = pillSprite;
        bgImg.type = Image.Type.Sliced;
        bgImg.color = Color.clear;

        Button btn = tab.AddComponent<Button>();
        btn.targetGraphic = bgImg;

        VerticalLayoutGroup layout = tab.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(8, 8, 10, 10);
        layout.spacing = 4;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        iconOut = CreateTmpText("Text_Icon", tab.transform, iconGlyph, 28, FontStyles.Bold, TextMuted, TextAlignmentOptions.Center);
        AddLayoutHeight(iconOut.gameObject, 38);

        labelOut = CreateTmpText("Text_Label", tab.transform, label, 21, FontStyles.Bold, TextMuted, TextAlignmentOptions.Center);
        AddLayoutHeight(labelOut.gameObject, 30);

        return btn;
    }

    private static Button CreatePillButton(
        Transform parent,
        string name,
        string label,
        Color bgColor,
        Color textColor,
        Sprite pillSprite,
        float height)
    {
        return CreatePillButton(parent, name, label, bgColor, textColor, pillSprite, height, out _);
    }

    private static Button CreatePillButton(
        Transform parent,
        string name,
        string label,
        Color bgColor,
        Color textColor,
        Sprite pillSprite,
        float height,
        out TMP_Text textOut)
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
