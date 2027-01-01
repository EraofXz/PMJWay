#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// One-click idempotent Editor builder for PMJWay's 3-screen First-Launch Onboarding Flow
/// (Welcome & Language -> Choose Class [all 22 DIT classes] -> Permissions & Ready)
/// plus the quick "Kelas Saya -> Tukar" shortcut card inside Panel_Profile.
/// </summary>
public static class OnboardingFlowCreator
{
    private static readonly Color BgNavy = new Color32(11, 25, 44, 255);
    private static readonly Color CardSurface = new Color32(19, 38, 66, 255);
    private static readonly Color RowSurface = new Color32(23, 45, 76, 255);
    private static readonly Color BorderSubtle = new Color32(255, 255, 255, 28);
    private static readonly Color AccentCyan = new Color32(0, 229, 255, 255);
    private static readonly Color AccentAmber = new Color32(245, 158, 11, 255);
    private static readonly Color AccentGreen = new Color32(52, 211, 153, 255);
    private static readonly Color TextPrimary = Color.white;
    private static readonly Color TextMuted = new Color32(148, 163, 184, 255);
    private static readonly Color TextDark = new Color32(11, 25, 44, 255);
    private static readonly Color DotDim = new Color32(51, 65, 85, 255);

    private static readonly (string heading, string[] codes)[] ClassGroups =
    {
        ("DIT 1", new[] { "DIT1A", "DIT1B", "DIT1C" }),
        ("DIT 2", new[] { "DIT2A", "DIT2B", "DIT2C", "DIT2D", "DIT2E", "DIT2F", "DIT2G", "DIT2H" }),
        ("DIT 3", new[] { "DIT3A", "DIT3B", "DIT3C" }),
        ("DIT 4", new[] { "DIT4A", "DIT4B", "DIT4C", "DIT4D", "DIT4E" }),
        ("DIT 5", new[] { "DIT5A", "DIT5B", "DIT5C" })
    };

    [MenuItem("PMJWay/UI/Build 3-Screen Onboarding & Profile Class Picker")]
    public static void BuildAll()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("PMJWay Onboarding", "Sila hentikan Play Mode dahulu.", "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("PMJWay Onboarding", "Tiada Canvas dijumpai dalam scene.", "OK");
            return;
        }

        Transform oldPanel = canvas.transform.Find("Panel_Onboarding");
        if (oldPanel != null) Undo.DestroyObjectImmediate(oldPanel.gameObject);

        Transform oldMgr = canvas.transform.Find("Manager_Onboarding");
        if (oldMgr != null) Undo.DestroyObjectImmediate(oldMgr.gameObject);

        Sprite cardSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_28", 128, 28);
        Sprite borderSprite = RoundedUiSpriteUtility.GetOrCreateRoundedBorderSprite("UI_Border_28", 128, 28, 3f);
        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);
        Sprite circleSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Circle_64", 128, 64);
        Sprite circleBorderSprite = RoundedUiSpriteUtility.GetOrCreateRoundedBorderSprite("UI_Border_Circle_64", 128, 64, 4f);
        Sprite chipSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_16", 64, 16);
        Sprite chipBorderSprite = RoundedUiSpriteUtility.GetOrCreateRoundedBorderSprite("UI_Border_16", 64, 16, 2.5f);
        Sprite pinSprite = RoundedUiSpriteUtility.GetOrCreateIconSprite("Pin");

        // Root overlay panel under Canvas
        GameObject root = CreateObj("Panel_Onboarding", canvas.transform);
        Undo.RegisterCreatedObjectUndo(root, "Create Panel_Onboarding");
        StretchFull(root.GetComponent<RectTransform>());
        Image rootBg = root.AddComponent<Image>();
        rootBg.color = BgNavy;
        rootBg.raycastTarget = true;

        // Keep controller on an ALWAYS-ACTIVE manager object so Awake/Start run even while Panel_Onboarding is hidden
        GameObject mgrObj = CreateObj("Manager_Onboarding", canvas.transform);
        Undo.RegisterCreatedObjectUndo(mgrObj, "Create Manager_Onboarding");
        OnboardingFlowController ctrl = mgrObj.AddComponent<OnboardingFlowController>();
        ctrl.onboardingPanel = root;
        ctrl.mainMenuPanel = canvas.transform.Find("Panel_MainMenu")?.gameObject;
        ctrl.legacyTacPanel = canvas.transform.Find("Panel_TAC")?.gameObject;
        ctrl.settingsManager = Object.FindAnyObjectByType<SettingsManager>(FindObjectsInactive.Include);
        ctrl.timetableService = Object.FindAnyObjectByType<FirebaseTimetableService>(FindObjectsInactive.Include);
        ctrl.timetableController = Object.FindAnyObjectByType<TimetableController>(FindObjectsInactive.Include);

        // Defer ARSession & ARCameraManager startup so Android Camera permission popup NEVER interrupts
        // the Compass Snap Intro Splash — OnboardingFlowController enables them cleanly after Step 3/3 (or immediately for returning users).
        ARSession arSession = Object.FindAnyObjectByType<ARSession>(FindObjectsInactive.Include);
        if (arSession != null)
        {
            Undo.RecordObject(arSession, "Defer ARSession until Onboarding finishes");
            arSession.enabled = false;
            EditorUtility.SetDirty(arSession);
            ctrl.arSession = arSession;
        }
        ARCameraManager arCam = Object.FindAnyObjectByType<ARCameraManager>(FindObjectsInactive.Include);
        if (arCam != null)
        {
            Undo.RecordObject(arCam, "Defer ARCameraManager until Onboarding finishes");
            arCam.enabled = false;
            EditorUtility.SetDirty(arCam);
            ctrl.arCameraManager = arCam;
        }

        // Top Step Bar (step badge + 3 dots + top-right Skip button)
        BuildTopBar(root.transform, pillSprite, ctrl);

        AssetDatabase.Refresh();
        Sprite heroLogoSprite = EnsureSplashSprite("UI_Hero_PMJWayPin.png") ?? pinSprite;
        Sprite radialGlowSprite = EnsureSplashSprite("UI_RadialGlow.png") ?? circleSprite;

        // 3 Step Screens
        ctrl.stepWelcome = BuildStepWelcome(root.transform, heroLogoSprite, pillSprite, radialGlowSprite, circleBorderSprite, ctrl);
        ctrl.stepClassPicker = BuildStepClassPicker(root.transform, cardSprite, borderSprite, pillSprite, chipSprite, chipBorderSprite, ctrl);
        ctrl.stepPermissions = BuildStepPermissions(root.transform, cardSprite, borderSprite, pillSprite, chipSprite, chipBorderSprite, ctrl);

        // Profile "Kelas Saya -> Tukar" shortcut card
        bool profileCardAdded = AddProfileMyClassCard(canvas.transform, cardSprite, borderSprite, pillSprite, ctrl);

        // Build lightweight procedural Intro Splash (~1.5s, 60 FPS uGUI)
        BuildIntroSplash(canvas.transform, pinSprite, pillSprite, circleBorderSprite);

        // Default hidden at edit-time so MainMenu remains easy to edit in Scene view; controller shows on first launch
        root.SetActive(false);
        root.transform.SetAsLastSibling();

        Transform splash = canvas.transform.Find("Panel_IntroSplash");
        if (splash != null) splash.SetAsLastSibling();

        EditorUtility.SetDirty(ctrl);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        EditorUtility.DisplayDialog(
            "PMJWay Onboarding Siap!",
            "• Panel_IntroSplash (~1.5s uGUI 60 FPS, tap untuk skip): Dicipta!\n" +
            "• Panel_Onboarding (3 skrin + transisi slide/fade): Dicipta!\n" +
            "  1/3 Welcome & Bahasa (BM / EN)\n" +
            "  2/3 Pilih Kelas (22 kelas rasmi DIT1A..DIT5C)\n" +
            "  3/3 Kebenaran (Kamera AR, Mikrofon, Storan Offline)\n" +
            $"• Pintasan 'Kelas Saya' dalam Profil: {(profileCardAdded ? "Ditambah!" : "Panel_Profile tidak dijumpai")}\n\n" +
            "Tip uji: Jalankan menu 'PMJWay > UI > Reset Onboarding Flag (Test First Launch)' sebelum tekan Play.\n" +
            "Tekan Ctrl+S untuk simpan scene.",
            "OK");
    }

    [MenuItem("PMJWay/UI/Reset Onboarding Flag (Test First Launch)")]
    public static void ResetOnboardingFlag()
    {
        PlayerPrefs.DeleteKey(OnboardingFlowController.PrefOnboardingDoneKey);
        PlayerPrefs.DeleteKey("PMJWay_TacAccepted_v1");
        PlayerPrefs.Save();
        EditorUtility.DisplayDialog(
            "Onboarding Reset",
            "Flag onboarding telah dikosongkan. Tekan Play untuk lihat aliran 3 skrin pengguna baharu!",
            "OK");
    }

    private static void BuildTopBar(Transform parent, Sprite pillSprite, OnboardingFlowController ctrl)
    {
        GameObject topBar = CreateObj("TopBar_Steps", parent);
        RectTransform rt = topBar.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -96f);
        rt.sizeDelta = new Vector2(-96f, 88f);

        // Step badge left ("1/3")
        TMP_Text badge = CreateText("Text_StepBadge", topBar.transform, "1/3", 36f, FontStyles.Bold, AccentCyan, TextAlignmentOptions.MidlineLeft);
        RectTransform bRt = badge.GetComponent<RectTransform>();
        bRt.anchorMin = new Vector2(0f, 0f);
        bRt.anchorMax = new Vector2(0.25f, 1f);
        bRt.offsetMin = Vector2.zero;
        bRt.offsetMax = Vector2.zero;
        ctrl.stepBadgeText = badge;

        // Centered dots
        GameObject dotsRow = CreateObj("DotsRow", topBar.transform);
        RectTransform dRt = dotsRow.GetComponent<RectTransform>();
        dRt.anchorMin = new Vector2(0.5f, 0.5f);
        dRt.anchorMax = new Vector2(0.5f, 0.5f);
        dRt.sizeDelta = new Vector2(180f, 28f);
        HorizontalLayoutGroup dhl = dotsRow.AddComponent<HorizontalLayoutGroup>();
        dhl.spacing = 14f;
        dhl.childAlignment = TextAnchor.MiddleCenter;
        dhl.childControlWidth = false;
        dhl.childControlHeight = false;

        ctrl.stepDots = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            GameObject dot = CreateObj($"Dot_{i + 1}", dotsRow.transform);
            RectTransform dotRt = dot.GetComponent<RectTransform>();
            dotRt.sizeDelta = new Vector2(i == 0 ? 64f : 20f, 18f);
            Image dotImg = dot.AddComponent<Image>();
            dotImg.sprite = pillSprite;
            dotImg.type = Image.Type.Sliced;
            dotImg.color = i == 0 ? AccentCyan : DotDim;
            ctrl.stepDots[i] = dotImg;
        }
    }

    private static GameObject BuildStepWelcome(Transform parent, Sprite pinSprite, Sprite pillSprite, Sprite circleSprite, Sprite circleBorderSprite, OnboardingFlowController ctrl)
    {
        GameObject step = CreateStepContainer("Step1_Welcome", parent);

        // Responsive VerticalLayoutGroup so Step 1 NEVER overlaps on tall phones, short phones, or tablets!
        VerticalLayoutGroup svl = step.AddComponent<VerticalLayoutGroup>();
        svl.padding = new RectOffset(56, 56, 200, 96);
        svl.spacing = 28f;
        svl.childAlignment = TextAnchor.MiddleCenter;
        svl.childControlWidth = true;
        svl.childControlHeight = true;
        svl.childForceExpandWidth = true;
        svl.childForceExpandHeight = false;

        // Top flexible spacer housing Hero Pin
        GameObject heroZone = CreateObj("Hero_PinZone", step.transform);
        LayoutElement hzLe = heroZone.AddComponent<LayoutElement>();
        hzLe.minHeight = 360f;
        hzLe.preferredHeight = 460f;
        hzLe.flexibleHeight = 1f;

        GameObject halo = CreateObj("Halo", heroZone.transform);
        RectTransform haloRt = halo.GetComponent<RectTransform>();
        haloRt.anchorMin = haloRt.anchorMax = new Vector2(0.5f, 0.5f);
        haloRt.sizeDelta = new Vector2(460f, 460f);
        Image haloImg = halo.AddComponent<Image>();
        haloImg.sprite = circleSprite;
        haloImg.type = Image.Type.Simple;
        haloImg.preserveAspect = true;
        haloImg.color = new Color(0.03f, 0.88f, 1f, 0.28f);
        haloImg.raycastTarget = false;

        GameObject ring = CreateObj("PulseRing", heroZone.transform);
        RectTransform ringRt = ring.GetComponent<RectTransform>();
        ringRt.anchorMin = ringRt.anchorMax = new Vector2(0.5f, 0.5f);
        ringRt.sizeDelta = new Vector2(260f, 260f);
        Image ringImg = ring.AddComponent<Image>();
        ringImg.sprite = circleBorderSprite;
        ringImg.type = Image.Type.Simple;
        ringImg.preserveAspect = true;
        ringImg.color = AccentCyan;
        ringImg.raycastTarget = false;

        GameObject shadow = CreateObj("Shadow", heroZone.transform);
        RectTransform shRt = shadow.GetComponent<RectTransform>();
        shRt.anchorMin = shRt.anchorMax = new Vector2(0.5f, 0.5f);
        shRt.anchoredPosition = new Vector2(0f, -148f);
        shRt.sizeDelta = new Vector2(180f, 30f);
        Image shImg = shadow.AddComponent<Image>();
        shImg.sprite = pillSprite;
        shImg.type = Image.Type.Sliced;
        shImg.color = new Color(0.03f, 0.88f, 1f, 0.30f);
        shImg.raycastTarget = false;

        GameObject pin = CreateObj("PinIcon", heroZone.transform);
        RectTransform pinRt = pin.GetComponent<RectTransform>();
        pinRt.anchorMin = pinRt.anchorMax = new Vector2(0.5f, 0.5f);
        pinRt.anchoredPosition = new Vector2(0f, 10f);
        pinRt.sizeDelta = new Vector2(280f, 280f);
        Image pinImg = pin.AddComponent<Image>();
        pinImg.sprite = pinSprite;
        pinImg.preserveAspect = true;
        pinImg.color = Color.white;

        HeroPinAnimator anim = heroZone.AddComponent<HeroPinAnimator>();
        anim.preservePinColor = true;
        anim.pinRect = pinRt;
        anim.shadowRect = shRt;
        anim.pulseRingRect = ringRt;
        anim.pinImage = pinImg;
        anim.pulseRingImage = ringImg;
        anim.haloImage = haloImg;
        anim.shadowImage = shImg;

        // Title & Subtitle
        TMP_Text title = CreateText("Text_WelcomeTitle", step.transform, "Selamat Datang ke\nPMJWay", 72f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center);
        title.textWrappingMode = TextWrappingModes.Normal;
        LayoutElement tLe = title.gameObject.AddComponent<LayoutElement>();
        tLe.minHeight = 156f;
        tLe.preferredHeight = 180f;
        tLe.flexibleHeight = 0f;
        ctrl.welcomeTitleText = title;

        TMP_Text sub = CreateText("Text_WelcomeSubtitle", step.transform, "Navigasi AR & jadual kelas Politeknik Mersing dalam satu aplikasi.", 36f, FontStyles.Normal, TextMuted, TextAlignmentOptions.Center);
        sub.textWrappingMode = TextWrappingModes.Normal;
        sub.lineSpacing = 8f;
        LayoutElement sLe = sub.gameObject.AddComponent<LayoutElement>();
        sLe.minHeight = 100f;
        sLe.preferredHeight = 120f;
        sLe.flexibleHeight = 0f;
        ctrl.welcomeSubtitleText = sub;

        // Centered BM / EN Segmented Toggle wrapper
        GameObject langWrap = CreateObj("Wrap_Language", step.transform);
        LayoutElement lwLe = langWrap.AddComponent<LayoutElement>();
        lwLe.minHeight = 112f;
        lwLe.preferredHeight = 112f;
        lwLe.flexibleHeight = 0f;

        GameObject langRow = CreateObj("Toggle_Language", langWrap.transform);
        RectTransform lRt = langRow.GetComponent<RectTransform>();
        lRt.anchorMin = lRt.anchorMax = new Vector2(0.5f, 0.5f);
        lRt.sizeDelta = new Vector2(440f, 112f);
        Image langBg = langRow.AddComponent<Image>();
        langBg.sprite = pillSprite;
        langBg.type = Image.Type.Sliced;
        langBg.color = CardSurface;
        HorizontalLayoutGroup lhl = langRow.AddComponent<HorizontalLayoutGroup>();
        lhl.padding = new RectOffset(10, 10, 10, 10);
        lhl.spacing = 10f;
        lhl.childControlWidth = true;
        lhl.childControlHeight = true;
        lhl.childForceExpandWidth = true;
        lhl.childForceExpandHeight = true;

        ctrl.langBmButton = CreatePillButton("Btn_BM", langRow.transform, "BM", pillSprite, AccentCyan, TextDark, 36f, out Image bmImg, out TMP_Text bmLbl);
        ctrl.langBmBg = bmImg;
        ctrl.langBmLabel = bmLbl;

        ctrl.langEnButton = CreatePillButton("Btn_EN", langRow.transform, "EN", pillSprite, CardSurface, TextMuted, 36f, out Image enImg, out TMP_Text enLbl);
        ctrl.langEnBg = enImg;
        ctrl.langEnLabel = enLbl;

        // Subtle breathing gap before bottom CTA
        GameObject gap = CreateObj("Gap_Bottom", step.transform);
        gap.AddComponent<LayoutElement>().preferredHeight = 20f;

        // Primary CTA (layout-controlled so it never collides!)
        Button nextBtn = CreateLayoutCta(step.transform, "Btn_WelcomeNext", "Mula Sekarang", pillSprite, out TMP_Text nextLbl);
        ctrl.welcomeNextButton = nextBtn;
        ctrl.welcomeNextButtonText = nextLbl;

        return step;
    }

    private static GameObject BuildStepClassPicker(Transform parent, Sprite cardSprite, Sprite borderSprite, Sprite pillSprite, Sprite chipSprite, Sprite chipBorderSprite, OnboardingFlowController ctrl)
    {
        GameObject step = CreateStepContainer("Step2_ClassPicker", parent);

        VerticalLayoutGroup svl = step.AddComponent<VerticalLayoutGroup>();
        svl.padding = new RectOffset(52, 52, 200, 56);
        svl.spacing = 22f;
        svl.childAlignment = TextAnchor.UpperCenter;
        svl.childControlWidth = true;
        svl.childControlHeight = true;
        svl.childForceExpandWidth = true;
        svl.childForceExpandHeight = false;

        // Top-right Skip button (ignored by VerticalLayoutGroup so it aligns with TopBar_Steps)
        GameObject skipObj = CreateObj("Btn_SkipClass", step.transform);
        skipObj.AddComponent<LayoutElement>().ignoreLayout = true;
        RectTransform skRt = skipObj.GetComponent<RectTransform>();
        skRt.anchorMin = new Vector2(1f, 1f);
        skRt.anchorMax = new Vector2(1f, 1f);
        skRt.pivot = new Vector2(1f, 1f);
        skRt.anchoredPosition = new Vector2(-48f, -96f);
        skRt.sizeDelta = new Vector2(210f, 88f);
        Image skImg = skipObj.AddComponent<Image>();
        skImg.color = new Color(0f, 0f, 0f, 0f);
        Button skBtn = skipObj.AddComponent<Button>();
        skBtn.targetGraphic = skImg;
        TMP_Text skTxt = CreateText("Label", skipObj.transform, "Langkau", 36f, FontStyles.Bold, TextMuted, TextAlignmentOptions.MidlineRight);
        StretchFull(skTxt.GetComponent<RectTransform>());
        ctrl.skipClassButton = skBtn;
        ctrl.skipClassButtonText = skTxt;

        // Header
        TMP_Text title = CreateText("Text_ClassTitle", step.transform, "Pilih Kelas Anda", 64f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center);
        LayoutElement tLe = title.gameObject.AddComponent<LayoutElement>();
        tLe.minHeight = 82f;
        tLe.preferredHeight = 82f;
        tLe.flexibleHeight = 0f;
        ctrl.classTitleText = title;

        TMP_Text sub = CreateText("Text_ClassSubtitle", step.transform, "Jadual waktu rasmi akan diisi secara automatik.", 34f, FontStyles.Normal, TextMuted, TextAlignmentOptions.Center);
        sub.textWrappingMode = TextWrappingModes.Normal;
        LayoutElement sLe = sub.gameObject.AddComponent<LayoutElement>();
        sLe.minHeight = 60f;
        sLe.preferredHeight = 76f;
        sLe.flexibleHeight = 0f;
        ctrl.classSubtitleText = sub;

        // Scrollable 22-class chip groups (takes all remaining vertical room!)
        GameObject scrollObj = CreateObj("Scroll_Classes", step.transform);
        LayoutElement scLe = scrollObj.AddComponent<LayoutElement>();
        scLe.minHeight = 260f;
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
        RectTransform cRt = content.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0f, 1f);
        cRt.anchorMax = new Vector2(1f, 1f);
        cRt.pivot = new Vector2(0.5f, 1f);
        cRt.anchoredPosition = Vector2.zero;
        cRt.sizeDelta = new Vector2(0f, 0f);
        VerticalLayoutGroup cvl = content.AddComponent<VerticalLayoutGroup>();
        cvl.padding = new RectOffset(8, 8, 8, 16);
        cvl.spacing = 18f;
        cvl.childControlWidth = true;
        cvl.childControlHeight = true;
        cvl.childForceExpandWidth = true;
        cvl.childForceExpandHeight = false;
        ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        sr.content = cRt;

        ctrl.classChips = new List<OnboardingFlowController.ClassChipBinding>();

        foreach (var group in ClassGroups)
        {
            TMP_Text grpHeader = CreateText($"Heading_{group.heading}", content.transform, group.heading, 34f, FontStyles.Bold, TextMuted, TextAlignmentOptions.MidlineLeft);
            grpHeader.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;

            // Wrap rows of 4 chips cleanly so every class button stays comfortably tappable
            for (int i = 0; i < group.codes.Length; i += 4)
            {
                GameObject row = CreateObj($"Row_{group.heading}_{i}", content.transform);
                row.AddComponent<LayoutElement>().preferredHeight = 104f;
                HorizontalLayoutGroup rhl = row.AddComponent<HorizontalLayoutGroup>();
                rhl.spacing = 16f;
                rhl.childControlWidth = true;
                rhl.childControlHeight = true;
                rhl.childForceExpandWidth = true;
                rhl.childForceExpandHeight = true;

                int count = Mathf.Min(4, group.codes.Length - i);
                for (int j = 0; j < count; j++)
                {
                    string code = group.codes[i + j];
                    GameObject chipObj = CreateObj($"Chip_{code}", row.transform);
                    Image chipBg = chipObj.AddComponent<Image>();
                    chipBg.sprite = chipSprite;
                    chipBg.type = Image.Type.Sliced;
                    chipBg.color = CardSurface;

                    GameObject borderObj = CreateObj("Border", chipObj.transform);
                    StretchFull(borderObj.GetComponent<RectTransform>());
                    Image bImg = borderObj.AddComponent<Image>();
                    bImg.sprite = chipBorderSprite;
                    bImg.type = Image.Type.Sliced;
                    bImg.color = BorderSubtle;
                    bImg.raycastTarget = false;

                    Button btn = chipObj.AddComponent<Button>();
                    btn.targetGraphic = chipBg;
                    chipObj.AddComponent<UiButtonBounce>();

                    TMP_Text lbl = CreateText("Label", chipObj.transform, code, 34f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center);
                    StretchFull(lbl.GetComponent<RectTransform>());

                    ctrl.classChips.Add(new OnboardingFlowController.ClassChipBinding
                    {
                        classCode = code,
                        button = btn,
                        background = chipBg,
                        border = bImg,
                        label = lbl
                    });
                }

                // Invisible fillers so incomplete rows keep matching chip widths
                for (int j = count; j < 4; j++)
                {
                    CreateObj("Spacer", row.transform);
                }
            }
        }

        // Status pill above CTA (strict fixed height)
        GameObject statusPill = CreateObj("Pill_ClassStatus", step.transform);
        LayoutElement spLe = statusPill.AddComponent<LayoutElement>();
        spLe.minHeight = 76f;
        spLe.preferredHeight = 76f;
        spLe.flexibleHeight = 0f;
        Image spBg = statusPill.AddComponent<Image>();
        spBg.sprite = chipSprite;
        spBg.type = Image.Type.Sliced;
        spBg.color = new Color32(16, 185, 129, 36);
        ctrl.classStatusBg = spBg;

        TMP_Text spTxt = CreateText("Text_ClassStatus", statusPill.transform, "DIT5C - Jadual rasmi sedia disegerak", 30f, FontStyles.Bold, AccentGreen, TextAlignmentOptions.Center);
        StretchFull(spTxt.GetComponent<RectTransform>());
        ctrl.classStatusText = spTxt;

        // Primary CTA
        Button saveBtn = CreateLayoutCta(step.transform, "Btn_SaveClass", "Simpan & Teruskan", pillSprite, out TMP_Text saveLbl);
        ctrl.saveClassButton = saveBtn;
        ctrl.saveClassButtonText = saveLbl;

        // Hint below CTA
        TMP_Text hint = CreateText("Text_ClassHint", step.transform, "Boleh tukar bila-bila masa di tab Jadual / Profil", 28f, FontStyles.Normal, TextMuted, TextAlignmentOptions.Center);
        LayoutElement hLe = hint.gameObject.AddComponent<LayoutElement>();
        hLe.minHeight = 44f;
        hLe.preferredHeight = 44f;
        hLe.flexibleHeight = 0f;
        ctrl.classHintText = hint;

        return step;
    }

    private static GameObject BuildStepPermissions(Transform parent, Sprite cardSprite, Sprite borderSprite, Sprite pillSprite, Sprite chipSprite, Sprite chipBorderSprite, OnboardingFlowController ctrl)
    {
        GameObject step = CreateStepContainer("Step3_Permissions", parent);

        VerticalLayoutGroup svl = step.AddComponent<VerticalLayoutGroup>();
        svl.padding = new RectOffset(52, 52, 200, 96);
        svl.spacing = 26f;
        svl.childAlignment = TextAnchor.UpperCenter;
        svl.childControlWidth = true;
        svl.childControlHeight = true;
        svl.childForceExpandWidth = true;
        svl.childForceExpandHeight = false;

        TMP_Text title = CreateText("Text_PermTitle", step.transform, "Sedia untuk Navigasi", 64f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center);
        LayoutElement tLe = title.gameObject.AddComponent<LayoutElement>();
        tLe.minHeight = 82f;
        tLe.preferredHeight = 82f;
        tLe.flexibleHeight = 0f;
        ctrl.permTitleText = title;

        TMP_Text sub = CreateText("Text_PermSubtitle", step.transform, "Benarkan akses asas supaya AR & carian suara lancar.", 34f, FontStyles.Normal, TextMuted, TextAlignmentOptions.Center);
        sub.textWrappingMode = TextWrappingModes.Normal;
        LayoutElement sLe = sub.gameObject.AddComponent<LayoutElement>();
        sLe.minHeight = 76f;
        sLe.preferredHeight = 88f;
        sLe.flexibleHeight = 0f;
        ctrl.permSubtitleText = sub;

        // 3 Permission Rows Card (compact fixed height so rows never stretch giant on tall phones!)
        GameObject topSpacer = CreateObj("Spacer_Top", step.transform);
        topSpacer.AddComponent<LayoutElement>().flexibleHeight = 0.5f;

        GameObject card = CreateObj("Card_Permissions", step.transform);
        LayoutElement cLe = card.AddComponent<LayoutElement>();
        cLe.minHeight = 470f;
        cLe.preferredHeight = 500f;
        cLe.flexibleHeight = 0f;
        Image cBg = card.AddComponent<Image>();
        cBg.sprite = cardSprite;
        cBg.type = Image.Type.Sliced;
        cBg.color = CardSurface;

        GameObject cBorder = CreateObj("Border", card.transform);
        StretchFull(cBorder.GetComponent<RectTransform>());
        Image cbImg = cBorder.AddComponent<Image>();
        cbImg.sprite = borderSprite;
        cbImg.type = Image.Type.Sliced;
        cbImg.color = BorderSubtle;
        cbImg.raycastTarget = false;
        cBorder.AddComponent<LayoutElement>().ignoreLayout = true;

        VerticalLayoutGroup vl = card.AddComponent<VerticalLayoutGroup>();
        vl.padding = new RectOffset(24, 24, 24, 24);
        vl.spacing = 18f;
        vl.childControlWidth = true;
        vl.childControlHeight = true;
        vl.childForceExpandWidth = true;
        vl.childForceExpandHeight = false;

        Sprite camIcon = LoadUiIcon("Assets/_Project/UI/UI_Icon_Camera.png");
        Sprite micIcon = LoadUiIcon("Assets/_Project/UI/UI_Icon_Mic.png");
        Sprite pinIcon = LoadUiIcon("Assets/_Project/UI/UI_Icon_Pin.png");
        Sprite chkIcon = LoadUiIcon("Assets/_Project/UI/UI_Icon_Check.png");

        BuildPermissionRow(card.transform, "Row_Camera", camIcon, "CAM", AccentCyan, "Kamera AR", "Untuk anak panah panduan arah", chipSprite, chkIcon, out ctrl.camTitleText, out ctrl.camDescText);
        BuildPermissionRow(card.transform, "Row_Mic", micIcon, "MIC", AccentCyan, "Mikrofon", "Untuk carian bilik dengan suara", chipSprite, chkIcon, out ctrl.micTitleText, out ctrl.micDescText);
        BuildPermissionRow(card.transform, "Row_Offline", pinIcon, "OFF", AccentAmber, "Storan Offline", "Simpan peta & jadual tanpa data", chipSprite, chkIcon, out ctrl.offlineTitleText, out ctrl.offlineDescText);

        cBorder.transform.SetAsLastSibling();

        GameObject botSpacer = CreateObj("Spacer_Bottom", step.transform);
        botSpacer.AddComponent<LayoutElement>().flexibleHeight = 1f;

        // T&C Toggle Row
        GameObject agreeRow = CreateObj("Row_TacAgree", step.transform);
        LayoutElement arLe = agreeRow.AddComponent<LayoutElement>();
        arLe.minHeight = 96f;
        arLe.preferredHeight = 104f;
        arLe.flexibleHeight = 0f;
        HorizontalLayoutGroup ahl = agreeRow.AddComponent<HorizontalLayoutGroup>();
        ahl.spacing = 20f;
        ahl.childAlignment = TextAnchor.MiddleLeft;
        ahl.childControlWidth = false;
        ahl.childControlHeight = false;
        ahl.childForceExpandWidth = false;
        ahl.childForceExpandHeight = false;

        GameObject toggleObj = CreateObj("Toggle_Agree", agreeRow.transform);
        RectTransform tgRt = toggleObj.GetComponent<RectTransform>();
        tgRt.sizeDelta = new Vector2(64f, 64f);
        LayoutElement tgLe = toggleObj.AddComponent<LayoutElement>();
        tgLe.preferredWidth = 64f;
        tgLe.preferredHeight = 64f;
        Image tgBg = toggleObj.AddComponent<Image>();
        tgBg.sprite = chipSprite;
        tgBg.type = Image.Type.Sliced;
        tgBg.color = RowSurface;

        GameObject checkObj = CreateObj("Checkmark", toggleObj.transform);
        RectTransform ckRt = checkObj.GetComponent<RectTransform>();
        ckRt.anchorMin = new Vector2(0.18f, 0.18f);
        ckRt.anchorMax = new Vector2(0.82f, 0.82f);
        ckRt.offsetMin = ckRt.offsetMax = Vector2.zero;
        Image ckImg = checkObj.AddComponent<Image>();
        ckImg.sprite = chipSprite;
        ckImg.type = Image.Type.Sliced;
        ckImg.color = AccentCyan;

        Toggle tg = toggleObj.AddComponent<Toggle>();
        tg.targetGraphic = tgBg;
        tg.graphic = ckImg;
        tg.isOn = true;
        ctrl.tacAgreeToggle = tg;

        TMP_Text agreeTxt = CreateText("Text_Agree", agreeRow.transform, "Saya bersetuju dengan Terma & Dasar Privasi PMJWay.", 32f, FontStyles.Normal, TextPrimary, TextAlignmentOptions.MidlineLeft);
        agreeTxt.textWrappingMode = TextWrappingModes.Normal;
        RectTransform agTxtRt = agreeTxt.GetComponent<RectTransform>();
        agTxtRt.sizeDelta = new Vector2(820f, 100f);
        LayoutElement agTxtLe = agreeTxt.gameObject.AddComponent<LayoutElement>();
        agTxtLe.preferredWidth = 820f;
        agTxtLe.preferredHeight = 100f;
        agTxtLe.flexibleWidth = 1f;
        ctrl.tacAgreeLabel = agreeTxt;

        // Status text
        TMP_Text status = CreateText("Text_PermStatus", step.transform, "Semua sedia! Tekan butang di bawah untuk mula.", 30f, FontStyles.Bold, AccentGreen, TextAlignmentOptions.Center);
        LayoutElement stLe = status.gameObject.AddComponent<LayoutElement>();
        stLe.minHeight = 48f;
        stLe.preferredHeight = 52f;
        stLe.flexibleHeight = 0f;
        ctrl.permStatusText = status;

        // Primary CTA
        Button finishBtn = CreateLayoutCta(step.transform, "Btn_Finish", "Masuk ke PMJWay", pillSprite, out TMP_Text finishLbl);
        ctrl.finishButton = finishBtn;
        ctrl.finishButtonText = finishLbl;

        return step;
    }

    private static Sprite LoadUiIcon(string assetPath)
    {
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp != null && (imp.textureType != TextureImporterType.Sprite || !imp.alphaIsTransparency))
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static void BuildPermissionRow(Transform parent, string name, Sprite iconSprite, string fallbackBadgeTxt, Color badgeCol, string title, string desc, Sprite chipSprite, Sprite checkIcon, out TMP_Text titleOut, out TMP_Text descOut)
    {
        GameObject row = CreateObj(name, parent);
        LayoutElement rowLe = row.AddComponent<LayoutElement>();
        rowLe.minHeight = 128f;
        rowLe.preferredHeight = 138f;
        rowLe.flexibleHeight = 0f;

        Image rBg = row.AddComponent<Image>();
        rBg.sprite = chipSprite;
        rBg.type = Image.Type.Sliced;
        rBg.color = RowSurface;

        HorizontalLayoutGroup hl = row.AddComponent<HorizontalLayoutGroup>();
        hl.padding = new RectOffset(22, 22, 18, 18);
        hl.spacing = 22f;
        hl.childAlignment = TextAnchor.MiddleLeft;
        hl.childControlWidth = true;
        hl.childControlHeight = true;
        hl.childForceExpandWidth = false;
        hl.childForceExpandHeight = false;

        // Icon badge (crisp vector icon instead of text)
        GameObject iconObj = CreateObj("Badge", row.transform);
        LayoutElement iLe = iconObj.AddComponent<LayoutElement>();
        iLe.preferredWidth = 88f;
        iLe.preferredHeight = 88f;
        Image iBg = iconObj.AddComponent<Image>();
        iBg.sprite = chipSprite;
        iBg.type = Image.Type.Sliced;
        iBg.color = new Color(badgeCol.r, badgeCol.g, badgeCol.b, 0.18f);

        if (iconSprite != null)
        {
            GameObject glyph = CreateObj("Icon", iconObj.transform);
            RectTransform gRt = glyph.GetComponent<RectTransform>();
            gRt.anchorMin = gRt.anchorMax = new Vector2(0.5f, 0.5f);
            gRt.sizeDelta = new Vector2(46f, 46f);
            Image gImg = glyph.AddComponent<Image>();
            gImg.sprite = iconSprite;
            gImg.preserveAspect = true;
            gImg.color = badgeCol;
            gImg.raycastTarget = false;
        }
        else
        {
            TMP_Text iLbl = CreateText("Txt", iconObj.transform, fallbackBadgeTxt, 24f, FontStyles.Bold, badgeCol, TextAlignmentOptions.Center);
            StretchFull(iLbl.GetComponent<RectTransform>());
        }

        // Text column
        GameObject col = CreateObj("InfoCol", row.transform);
        col.AddComponent<LayoutElement>().flexibleWidth = 1f;
        VerticalLayoutGroup cvl = col.AddComponent<VerticalLayoutGroup>();
        cvl.spacing = 4f;
        cvl.childControlWidth = true;
        cvl.childControlHeight = true;
        cvl.childForceExpandWidth = true;
        cvl.childForceExpandHeight = false;

        titleOut = CreateText("Title", col.transform, title, 36f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.MidlineLeft);
        titleOut.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
        descOut = CreateText("Desc", col.transform, desc, 26f, FontStyles.Normal, TextMuted, TextAlignmentOptions.MidlineLeft);
        descOut.textWrappingMode = TextWrappingModes.Normal;
        descOut.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;

        // Green checkmark icon badge
        GameObject chk = CreateObj("CheckDot", row.transform);
        LayoutElement cLe = chk.AddComponent<LayoutElement>();
        cLe.preferredWidth = 54f;
        cLe.preferredHeight = 54f;
        Image cBg = chk.AddComponent<Image>();
        cBg.sprite = chipSprite;
        cBg.type = Image.Type.Sliced;
        cBg.color = new Color(0.20f, 0.83f, 0.60f, 0.22f);

        if (checkIcon != null)
        {
            GameObject cGlyph = CreateObj("Icon_Check", chk.transform);
            RectTransform cgRt = cGlyph.GetComponent<RectTransform>();
            cgRt.anchorMin = cgRt.anchorMax = new Vector2(0.5f, 0.5f);
            cgRt.sizeDelta = new Vector2(30f, 30f);
            Image cgImg = cGlyph.AddComponent<Image>();
            cgImg.sprite = checkIcon;
            cgImg.preserveAspect = true;
            cgImg.color = AccentGreen;
            cgImg.raycastTarget = false;
        }
        else
        {
            TMP_Text cTxt = CreateText("OK", chk.transform, "OK", 22f, FontStyles.Bold, AccentGreen, TextAlignmentOptions.Center);
            StretchFull(cTxt.GetComponent<RectTransform>());
        }
    }

    private static Transform EnsureProfileScrollable(Transform profile)
    {
        Transform existingContent = profile.Find("Scroll_Profile/Viewport/Content");
        if (existingContent != null) return existingContent;

        // Collect all current direct children of Panel_Profile before wrapping
        List<Transform> existingChildren = new List<Transform>();
        for (int i = 0; i < profile.childCount; i++)
        {
            existingChildren.Add(profile.GetChild(i));
        }

        // Copy padding/spacing from Panel_Profile's VerticalLayoutGroup if present, then remove it from root
        RectOffset pad = new RectOffset(48, 48, 72, 240);
        float spacing = 22f;
        VerticalLayoutGroup oldVlg = profile.GetComponent<VerticalLayoutGroup>();
        if (oldVlg != null)
        {
            pad = new RectOffset(oldVlg.padding.left, oldVlg.padding.right, oldVlg.padding.top, Mathf.Max(oldVlg.padding.bottom, 240));
            spacing = oldVlg.spacing;
            Undo.DestroyObjectImmediate(oldVlg);
        }

        GameObject scrollObj = CreateObj("Scroll_Profile", profile);
        Undo.RegisterCreatedObjectUndo(scrollObj, "Create Scroll_Profile");
        StretchFull(scrollObj.GetComponent<RectTransform>());
        Image scImg = scrollObj.AddComponent<Image>();
        scImg.color = new Color(0f, 0f, 0f, 0f);
        ScrollRect sr = scrollObj.AddComponent<ScrollRect>();
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Elastic;
        sr.scrollSensitivity = 28f;

        GameObject viewport = CreateObj("Viewport", scrollObj.transform);
        StretchFull(viewport.GetComponent<RectTransform>());
        viewport.AddComponent<RectMask2D>();
        sr.viewport = viewport.GetComponent<RectTransform>();

        GameObject content = CreateObj("Content", viewport.transform);
        RectTransform cRt = content.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0f, 1f);
        cRt.anchorMax = new Vector2(1f, 1f);
        cRt.pivot = new Vector2(0.5f, 1f);
        cRt.anchoredPosition = Vector2.zero;
        cRt.sizeDelta = Vector2.zero;

        VerticalLayoutGroup cvl = content.AddComponent<VerticalLayoutGroup>();
        cvl.padding = pad;
        cvl.spacing = spacing;
        cvl.childControlWidth = true;
        cvl.childControlHeight = true;
        cvl.childForceExpandWidth = true;
        cvl.childForceExpandHeight = false;

        ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        sr.content = cRt;

        for (int i = 0; i < existingChildren.Count; i++)
        {
            Undo.SetTransformParent(existingChildren[i], content.transform, "Move Profile child into Scroll_Profile");
        }

        return content.transform;
    }

    private static bool AddProfileMyClassCard(Transform canvasRoot, Sprite cardSprite, Sprite borderSprite, Sprite pillSprite, OnboardingFlowController ctrl)
    {
        Transform profile = canvasRoot.Find("Panel_Profile");
        if (profile == null) return false;

        Transform parentTarget = EnsureProfileScrollable(profile);

        Transform existing = parentTarget.Find("Card_MyClass");
        if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);

        GameObject card = CreateObj("Card_MyClass", parentTarget);
        Undo.RegisterCreatedObjectUndo(card, "Create Card_MyClass");

        // Place directly above Card_SupportTools if present
        Transform supportCard = parentTarget.Find("Card_SupportTools");
        if (supportCard != null)
        {
            card.transform.SetSiblingIndex(supportCard.GetSiblingIndex());
        }

        LayoutElement cardLe = card.AddComponent<LayoutElement>();
        cardLe.preferredHeight = 136f;
        cardLe.flexibleHeight = 0f;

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

        HorizontalLayoutGroup hl = card.AddComponent<HorizontalLayoutGroup>();
        hl.padding = new RectOffset(28, 22, 16, 16);
        hl.spacing = 16f;
        hl.childAlignment = TextAnchor.MiddleLeft;
        hl.childControlWidth = true;
        hl.childControlHeight = true;
        hl.childForceExpandWidth = false;
        hl.childForceExpandHeight = false;

        GameObject col = CreateObj("InfoCol", card.transform);
        col.AddComponent<LayoutElement>().flexibleWidth = 1f;
        VerticalLayoutGroup cvl = col.AddComponent<VerticalLayoutGroup>();
        cvl.spacing = 2f;
        cvl.childControlWidth = true;
        cvl.childControlHeight = true;
        cvl.childForceExpandWidth = true;
        cvl.childForceExpandHeight = false;

        TMP_Text label = CreateText("Text_Label", col.transform, "Kelas Saya", 26f, FontStyles.Normal, TextMuted, TextAlignmentOptions.MidlineLeft);
        label.gameObject.AddComponent<LayoutElement>().preferredHeight = 34f;
        TMP_Text val = CreateText("Text_ClassCode", col.transform, FirebaseTimetableService.GetSavedClassCode(), 42f, FontStyles.Bold, AccentCyan, TextAlignmentOptions.MidlineLeft);
        val.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;

        Button changeBtn = CreatePillButton("Btn_ChangeClass", card.transform, "Tukar", pillSprite, AccentCyan, TextDark, 32f, out _, out TMP_Text changeLbl);
        LayoutElement btnLe = changeBtn.gameObject.AddComponent<LayoutElement>();
        btnLe.preferredWidth = 200f;
        btnLe.preferredHeight = 84f;

        border.transform.SetAsLastSibling();

        ctrl.profileClassLabelText = label;
        ctrl.profileClassValueText = val;
        ctrl.profileChangeClassButton = changeBtn;
        ctrl.profileChangeClassButtonText = changeLbl;

        return true;
    }

    private static GameObject CreateStepContainer(string name, Transform parent)
    {
        GameObject step = CreateObj(name, parent);
        StretchFull(step.GetComponent<RectTransform>());
        step.AddComponent<CanvasGroup>();
        return step;
    }

    private static Sprite EnsureSplashSprite(string fileName)
    {
        string assetPath = $"Assets/_Project/UI/Splash/{fileName}";
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp != null && (imp.textureType != TextureImporterType.Sprite || !imp.alphaIsTransparency))
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static void BuildIntroSplash(Transform canvasRoot, Sprite pinSprite, Sprite pillSprite, Sprite circleBorderSprite)
    {
        Transform oldSplash = canvasRoot.Find("Panel_IntroSplash");
        if (oldSplash != null) Undo.DestroyObjectImmediate(oldSplash.gameObject);

        Transform oldMgr = canvasRoot.Find("Manager_IntroSplash");
        if (oldMgr != null) Undo.DestroyObjectImmediate(oldMgr.gameObject);

        AssetDatabase.Refresh();
        Sprite spCompass = EnsureSplashSprite("UI_Splash_CompassRing.png");
        Sprite spPinOuter = EnsureSplashSprite("UI_Splash_PinOuter.png") ?? pinSprite;
        Sprite spCyanCircle = EnsureSplashSprite("UI_Splash_CyanCircle.png");
        Sprite spNavArrow = EnsureSplashSprite("UI_Splash_NavArrow.png");
        Sprite spAmberDot = EnsureSplashSprite("UI_Splash_AmberDot.png");

        GameObject splash = CreateObj("Panel_IntroSplash", canvasRoot);
        Undo.RegisterCreatedObjectUndo(splash, "Create Panel_IntroSplash");
        StretchFull(splash.GetComponent<RectTransform>());
        Image bg = splash.AddComponent<Image>();
        bg.color = BgNavy;
        bg.raycastTarget = true;
        CanvasGroup rootCg = splash.AddComponent<CanvasGroup>();

        // Transparent tap-anywhere button to skip intro cleanly
        Button skipBtn = splash.AddComponent<Button>();
        skipBtn.transition = Selectable.Transition.None;
        skipBtn.targetGraphic = bg;

        // Logo stage anchor centered slightly above screen middle
        GameObject logoRoot = CreateObj("Logo_CompassSnap", splash.transform);
        RectTransform lrRt = logoRoot.GetComponent<RectTransform>();
        lrRt.anchorMin = lrRt.anchorMax = new Vector2(0.5f, 0.5f);
        lrRt.anchoredPosition = new Vector2(0f, 150f);
        lrRt.sizeDelta = new Vector2(340f, 340f);

        // Ground shadow below pin tip
        GameObject shadow = CreateObj("Shadow", logoRoot.transform);
        RectTransform shRt = shadow.GetComponent<RectTransform>();
        shRt.anchorMin = shRt.anchorMax = new Vector2(0.5f, 0.5f);
        shRt.anchoredPosition = new Vector2(0f, -172f);
        shRt.sizeDelta = new Vector2(210f, 32f);
        Image shImg = shadow.AddComponent<Image>();
        shImg.sprite = pillSprite;
        shImg.type = Image.Type.Sliced;
        shImg.color = new Color(0.03f, 0.88f, 1f, 0.28f);
        shImg.raycastTarget = false;

        // Expanding sonar pulse ring centered on the inner cyan disc (+26.3f)
        GameObject ring = CreateObj("PulseRing", logoRoot.transform);
        RectTransform ringRt = ring.GetComponent<RectTransform>();
        ringRt.anchorMin = ringRt.anchorMax = new Vector2(0.5f, 0.5f);
        ringRt.anchoredPosition = new Vector2(0f, 26f);
        ringRt.sizeDelta = new Vector2(270f, 270f);
        Image ringImg = ring.AddComponent<Image>();
        ringImg.sprite = circleBorderSprite;
        ringImg.type = Image.Type.Simple;
        ringImg.preserveAspect = true;
        ringImg.color = AccentCyan;
        ringImg.raycastTarget = false;
        CanvasGroup ringCg = ring.AddComponent<CanvasGroup>();
        ringCg.alpha = 0f;
        ringCg.blocksRaycasts = false;

        // 1. Dashed Compass Dial Ring
        GameObject compass = CreateObj("CompassRing", logoRoot.transform);
        RectTransform cpRt = compass.GetComponent<RectTransform>();
        cpRt.anchorMin = cpRt.anchorMax = new Vector2(0.5f, 0.5f);
        cpRt.anchoredPosition = new Vector2(0f, 26f);
        cpRt.sizeDelta = new Vector2(430f, 430f);
        Image cpImg = compass.AddComponent<Image>();
        cpImg.sprite = spCompass;
        cpImg.preserveAspect = true;
        cpImg.raycastTarget = false;
        CanvasGroup cpCg = compass.AddComponent<CanvasGroup>();
        cpCg.alpha = 0f;

        // 2. Official Outer Deep Navy Teardrop Pin
        GameObject pinOuter = CreateObj("PinOuter", logoRoot.transform);
        RectTransform poRt = pinOuter.GetComponent<RectTransform>();
        poRt.anchorMin = poRt.anchorMax = new Vector2(0.5f, 0.5f);
        poRt.anchoredPosition = Vector2.zero;
        poRt.sizeDelta = new Vector2(340f, 340f);
        Image poImg = pinOuter.AddComponent<Image>();
        poImg.sprite = spPinOuter;
        poImg.preserveAspect = true;
        poImg.raycastTarget = false;
        CanvasGroup poCg = pinOuter.AddComponent<CanvasGroup>();
        poCg.alpha = 0f;

        // 3. Official Electric Cyan Inner Circle
        GameObject cyanCircle = CreateObj("CyanCircle", logoRoot.transform);
        RectTransform ccRt = cyanCircle.GetComponent<RectTransform>();
        ccRt.anchorMin = ccRt.anchorMax = new Vector2(0.5f, 0.5f);
        ccRt.anchoredPosition = new Vector2(0f, 26.3f);
        ccRt.sizeDelta = new Vector2(187f, 187f);
        Image ccImg = cyanCircle.AddComponent<Image>();
        ccImg.sprite = spCyanCircle;
        ccImg.preserveAspect = true;
        ccImg.raycastTarget = false;
        CanvasGroup ccCg = cyanCircle.AddComponent<CanvasGroup>();
        ccCg.alpha = 0f;

        // 4. Official Sharp Navy NE Navigation Arrow (spins around disc center!)
        GameObject navArrow = CreateObj("NavArrow", logoRoot.transform);
        RectTransform naRt = navArrow.GetComponent<RectTransform>();
        naRt.anchorMin = naRt.anchorMax = new Vector2(0.5f, 0.5f);
        naRt.anchoredPosition = new Vector2(0f, 26.3f);
        naRt.sizeDelta = new Vector2(199f, 199f);
        Image naImg = navArrow.AddComponent<Image>();
        naImg.sprite = spNavArrow;
        naImg.preserveAspect = true;
        naImg.raycastTarget = false;
        CanvasGroup naCg = navArrow.AddComponent<CanvasGroup>();
        naCg.alpha = 0f;

        // 5. Official Warm Amber Origin Dot
        GameObject amberDot = CreateObj("AmberDot", logoRoot.transform);
        RectTransform adRt = amberDot.GetComponent<RectTransform>();
        adRt.anchorMin = adRt.anchorMax = new Vector2(0.5f, 0.5f);
        adRt.anchoredPosition = new Vector2(-22.6f, 2.2f);
        adRt.sizeDelta = new Vector2(28f, 28f);
        Image adImg = amberDot.AddComponent<Image>();
        adImg.sprite = spAmberDot;
        adImg.preserveAspect = true;
        adImg.raycastTarget = false;
        CanvasGroup adCg = amberDot.AddComponent<CanvasGroup>();
        adCg.alpha = 0f;

        // Wordmark "PMJWay" (white PMJ + cyan Way)
        TMP_Text wm = CreateText("Text_Wordmark", splash.transform, "PMJ<color=#08E1FF>Way</color>", 100f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center);
        RectTransform wmRt = wm.GetComponent<RectTransform>();
        wmRt.anchorMin = wmRt.anchorMax = new Vector2(0.5f, 0.5f);
        wmRt.anchoredPosition = new Vector2(0f, -124f);
        wmRt.sizeDelta = new Vector2(820f, 124f);
        CanvasGroup wmCg = wm.gameObject.AddComponent<CanvasGroup>();
        wmCg.alpha = 0f;

        // Tagline "POLITEKNIK MERSING JOHOR"
        TMP_Text tag = CreateText("Text_Tagline", splash.transform, "POLITEKNIK MERSING JOHOR", 34f, FontStyles.Bold, TextMuted, TextAlignmentOptions.Center);
        tag.characterSpacing = 10f;
        RectTransform tagRt = tag.GetComponent<RectTransform>();
        tagRt.anchorMin = tagRt.anchorMax = new Vector2(0.5f, 0.5f);
        tagRt.anchoredPosition = new Vector2(0f, -206f);
        tagRt.sizeDelta = new Vector2(880f, 52f);
        CanvasGroup tagCg = tag.gameObject.AddComponent<CanvasGroup>();
        tagCg.alpha = 0f;

        // Keep controller on active sibling so it survives Panel_IntroSplash.SetActive(false)
        GameObject mgrObj = CreateObj("Manager_IntroSplash", canvasRoot);
        Undo.RegisterCreatedObjectUndo(mgrObj, "Create Manager_IntroSplash");
        IntroSplashController intro = mgrObj.AddComponent<IntroSplashController>();
        intro.splashPanel = splash;
        intro.rootCanvasGroup = rootCg;
        intro.skipOverlayButton = skipBtn;
        intro.compassRingRect = cpRt;
        intro.compassRingGroup = cpCg;
        intro.pinOuterRect = poRt;
        intro.pinOuterGroup = poCg;
        intro.cyanCircleRect = ccRt;
        intro.cyanCircleGroup = ccCg;
        intro.navArrowRect = naRt;
        intro.navArrowGroup = naCg;
        intro.amberDotRect = adRt;
        intro.amberDotGroup = adCg;
        intro.shadowRect = shRt;
        intro.pulseRingRect = ringRt;
        intro.pulseRingGroup = ringCg;
        intro.wordmarkRect = wmRt;
        intro.wordmarkGroup = wmCg;
        intro.taglineRect = tagRt;
        intro.taglineGroup = tagCg;
        EditorUtility.SetDirty(intro);

        // Hidden at edit-time so Scene view stays unobstructed; plays automatically in Play Mode / APK!
        splash.SetActive(false);
    }

    private static Button CreateLayoutCta(Transform parent, string name, string label, Sprite pillSprite, out TMP_Text lblOut)
    {
        GameObject btnObj = CreateObj(name, parent);
        LayoutElement le = btnObj.AddComponent<LayoutElement>();
        le.minHeight = 124f;
        le.preferredHeight = 132f;
        le.flexibleHeight = 0f;

        Image img = btnObj.AddComponent<Image>();
        img.sprite = pillSprite;
        img.type = Image.Type.Sliced;
        img.color = AccentCyan;
        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;
        btnObj.AddComponent<UiButtonBounce>();

        lblOut = CreateText("Label", btnObj.transform, label, 40f, FontStyles.Bold, TextDark, TextAlignmentOptions.Center);
        StretchFull(lblOut.GetComponent<RectTransform>());
        return btn;
    }

    private static Button CreatePillButton(string name, Transform parent, string label, Sprite pillSprite, Color bgCol, Color txtCol, float fontSize, out Image imgOut, out TMP_Text lblOut)
    {
        GameObject obj = CreateObj(name, parent);
        imgOut = obj.AddComponent<Image>();
        imgOut.sprite = pillSprite;
        imgOut.type = Image.Type.Sliced;
        imgOut.color = bgCol;
        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = imgOut;
        obj.AddComponent<UiButtonBounce>();
        lblOut = CreateText("Label", obj.transform, label, fontSize, FontStyles.Bold, txtCol, TextAlignmentOptions.Center);
        StretchFull(lblOut.GetComponent<RectTransform>());
        return btn;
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
