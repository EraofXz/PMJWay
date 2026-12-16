#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click Unity Editor tool that enforces Material Design 3 (MD3) 8dp Grid Spacing,
/// Gestalt Law of Proximity, 16dp Screen Margins, and >=48dp Touch Targets across all
/// PMJWay screens (1080px reference width = 3x scale -> 1dp = 3px):
///   - 4dp  (12px): Tight proximity (label <-> input, title <-> subtitle)
///   - 8dp  (24px): Related items (carousel card gap, button pairs, status line)
///   - 12dp (36px): Card internal padding & intra-group separation
///   - 16dp (48px): Screen horizontal margins & standard section separation
///   - 20dp (60px): Major structural section breaks
///   - 24dp (72px): Top safe-area clearance (punch-hole / status bar)
/// </summary>
public static class Material3SpacingSystemUpgrader
{
    // MD3 8dp Grid in Unity 1080px (3x) units
    private const float Dp4 = 12f;
    private const float Dp8 = 24f;
    private const float Dp12 = 36f;
    private const float Dp16 = 48f;
    private const float Dp20 = 60f;
    private const float Dp24 = 72f;

    [MenuItem("PMJWay/UI/Apply Material 3 Spacing System (8dp Grid)")]
    public static void ApplyMaterial3Spacing()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "PMJWay MD3 Spacing System",
                "Sila hentikan Play Mode dahulu supaya perubahan kekal disimpan.",
                "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("PMJWay MD3 Spacing System", "Tiada Canvas dijumpai dalam scene ini.", "OK");
            return;
        }

        // Lock CanvasScaler to 1080px width (3x of 360dp) so 1dp = 3px consistently on all Android phones
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            Undo.RecordObject(scaler, "Configure MD3 3x CanvasScaler");
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0f;
            EditorUtility.SetDirty(scaler);
        }

        ApplyMainMenuSpacing(canvas.transform);
        ApplyTacSpacing(canvas.transform);
        ApplyProfileSpacing(canvas.transform);
        ApplySettingsSpacing(canvas.transform);
        ApplyNavigationHudSpacing(canvas.transform);
        ApplyArrivalSpacing(canvas.transform);
        ApplyBottomNavSpacing(canvas.transform);

        EditorUtility.SetDirty(canvas.gameObject);
        Debug.Log("[PMJWay] Material Design 3 Spacing System (8dp grid, Law of Proximity, 16dp margins, 48dp targets) applied across all 6 screens!");
    }

    // =========================================================================
    // 01 — MAIN MENU (Law of Proximity vertical rhythm)
    // =========================================================================
    private static void ApplyMainMenuSpacing(Transform canvasRoot)
    {
        Transform mainMenu = canvasRoot.Find("Panel_MainMenu");
        if (mainMenu == null) return;

        float y = -Dp24; // 72px top safe-area clearance

        // 1. Top Bar (112px)
        Transform topBar = mainMenu.Find("TopBar_Header");
        if (topBar != null)
        {
            SetTopStretched(topBar.GetComponent<RectTransform>(), y, 112f, Dp16);
            HorizontalLayoutGroup hl = topBar.GetComponent<HorizontalLayoutGroup>();
            if (hl != null) hl.spacing = Dp8;
            y -= (112f + Dp16); // 48px break to Welcome Hero
        }

        // 2. Hero Welcome (tight 4dp=12px internal rhythm)
        Transform hero = mainMenu.Find("Hero_Welcome");
        if (hero != null)
        {
            SetTopStretched(hero.GetComponent<RectTransform>(), y, 156f, Dp16);
            VerticalLayoutGroup vl = hero.GetComponent<VerticalLayoutGroup>();
            if (vl != null) vl.spacing = Dp4;
            y -= (156f + Dp16); // 48px break to Route Inputs group
        }

        // 3. Route Input A: LOKASI MULA (tight 4dp=12px label -> pill)
        Transform lblStart = mainMenu.Find("Label_LokasiMula");
        if (lblStart != null)
        {
            SetTopStretched(lblStart.GetComponent<RectTransform>(), y, 32f, Dp16 + 4f);
            y -= (32f + Dp4);
        }

        Transform startDropdown = mainMenu.Find("Dropdown_StartPoint");
        if (startDropdown != null)
        {
            SetTopStretched(startDropdown.GetComponent<RectTransform>(), y, 120f, Dp16);
            Transform scanBtn = mainMenu.Find("Btn_ScanLocation");
            if (scanBtn != null)
            {
                RectTransform sRt = scanBtn.GetComponent<RectTransform>();
                sRt.anchoredPosition = new Vector2(-(Dp16 + 14f), y - 14f);
                sRt.sizeDelta = new Vector2(92f, 92f);
            }
            y -= (120f + Dp12); // 36px medium gap between paired route inputs
        }

        // 4. Route Input B: NAK KE MANA? (tight 4dp=12px label -> search pill)
        Transform lblDest = mainMenu.Find("Label_NakKeMana");
        if (lblDest != null)
        {
            SetTopStretched(lblDest.GetComponent<RectTransform>(), y, 32f, Dp16 + 4f);
            y -= (32f + Dp4);
        }

        Transform searchContainer = mainMenu.Find("SearchBar_Container");
        if (searchContainer != null)
        {
            SetTopStretched(searchContainer.GetComponent<RectTransform>(), y, 160f, Dp16);
            VerticalLayoutGroup svl = searchContainer.GetComponent<VerticalLayoutGroup>();
            if (svl != null) svl.spacing = Dp4;

            Transform searchPill = searchContainer.Find("Bar_SearchPill");
            if (searchPill != null)
            {
                SetLayoutHeight(searchPill.gameObject, 120f);
                HorizontalLayoutGroup sphl = searchPill.GetComponent<HorizontalLayoutGroup>();
                if (sphl != null)
                {
                    sphl.padding = new RectOffset(32, 14, 14, 14);
                    sphl.spacing = 20;
                }

                Transform micBtn = searchPill.Find("Btn_VoiceSearch");
                if (micBtn != null)
                {
                    LayoutElement mLe = micBtn.GetComponent<LayoutElement>();
                    if (mLe != null)
                    {
                        mLe.minWidth = 92f;
                        mLe.preferredWidth = 92f;
                        mLe.minHeight = 92f;
                        mLe.preferredHeight = 92f;
                    }
                }
            }

            // Major structural break (20dp = 60px) from Route Search -> Explore Blocks
            y -= (120f + Dp20);
        }

        // 5. Explore PMJ Blocks Carousel (extra-large showcase photo cards + 8dp=24px gap)
        Transform carousel = mainMenu.Find("Section_BlockCarousel");
        if (carousel != null)
        {
            SetTopStretched(carousel.GetComponent<RectTransform>(), y, 544f, Dp16);
            VerticalLayoutGroup cvl = carousel.GetComponent<VerticalLayoutGroup>();
            if (cvl != null) cvl.spacing = Dp8;

            Transform scrollObj = carousel.Find("Scroll_Blocks");
            if (scrollObj != null) SetLayoutHeight(scrollObj.gameObject, 456f);

            Transform content = carousel.Find("Scroll_Blocks/Viewport/Content");
            if (content != null)
            {
                HorizontalLayoutGroup chl = content.GetComponent<HorizontalLayoutGroup>();
                if (chl != null) chl.spacing = Dp8;

                for (int i = 0; i < content.childCount; i++)
                {
                    Transform card = content.GetChild(i);
                    LayoutElement cLe = card.GetComponent<LayoutElement>();
                    if (cLe != null)
                    {
                        cLe.minWidth = 620f;
                        cLe.preferredWidth = 620f;
                        cLe.minHeight = 440f;
                        cLe.preferredHeight = 440f;
                    }

                    VerticalLayoutGroup cardVl = card.GetComponent<VerticalLayoutGroup>();
                    if (cardVl != null)
                    {
                        cardVl.padding = new RectOffset(24, 24, 24, 24);
                        cardVl.spacing = Dp4;
                    }

                    Transform photo = card.Find("Image_BlockPhoto");
                    if (photo != null) SetLayoutHeight(photo.gameObject, 292f);
                }
            }

            y -= (544f + Dp20); // 60px major section break -> Today's Timetable
        }

        // 6. Today's Timetable Card (12dp=36px padding + generous Date Pill width)
        Transform timetable = mainMenu.Find("Card_TodaysTimetable");
        if (timetable != null)
        {
            SetTopStretched(timetable.GetComponent<RectTransform>(), y, 376f, Dp16);
            VerticalLayoutGroup tvl = timetable.GetComponent<VerticalLayoutGroup>();
            if (tvl != null)
            {
                tvl.padding = new RectOffset(36, 36, 32, 32);
                tvl.spacing = Dp8;
            }

            Transform dateRow = timetable.Find("Row_DatePill");
            if (dateRow != null) SetLayoutHeight(dateRow.gameObject, 68f);

            Transform datePill = timetable.Find("Row_DatePill/Pill_Date");
            if (datePill != null)
            {
                LayoutElement dpLe = datePill.GetComponent<LayoutElement>();
                if (dpLe != null)
                {
                    Undo.RecordObject(dpLe, "Widen Pill_Date");
                    dpLe.minWidth = 560f;
                    dpLe.preferredWidth = 560f;
                    dpLe.minHeight = 64f;
                    dpLe.preferredHeight = 64f;
                }

                Transform dateTxtTf = datePill.Find("Text_Date");
                if (dateTxtTf != null)
                {
                    RectTransform dtRt = dateTxtTf.GetComponent<RectTransform>();
                    if (dtRt != null)
                    {
                        Undo.RecordObject(dtRt, "Pad Text_Date");
                        dtRt.offsetMin = new Vector2(28f, 6f);
                        dtRt.offsetMax = new Vector2(-28f, -6f);
                    }
                }
            }

            y -= (376f + Dp16); // 48px break -> Primary CTA
        }

        // 7. Primary CTA ("MULA NAVIGASI" — 44dp = 132px tall thumb-friendly pill)
        Transform startNav = mainMenu.Find("Btn_StartNavigation");
        if (startNav != null)
        {
            SetTopStretched(startNav.GetComponent<RectTransform>(), y, 132f, Dp16);
        }

        // Keep floating layers cleanly ordered
        if (searchContainer != null) searchContainer.SetAsLastSibling();
        Transform ttModal = mainMenu.Find("Panel_TimetableModal");
        if (ttModal != null) ttModal.SetAsLastSibling();
        Transform settingsPanel = mainMenu.Find("Panel_Settings");
        if (settingsPanel != null) settingsPanel.SetAsLastSibling();
    }

    // =========================================================================
    // 00 — TAC ONBOARDING
    // =========================================================================
    private static void ApplyTacSpacing(Transform canvasRoot)
    {
        Transform tac = canvasRoot.Find("Panel_TAC");
        if (tac == null) return;

        VerticalLayoutGroup vl = tac.GetComponent<VerticalLayoutGroup>();
        if (vl != null)
        {
            vl.padding = new RectOffset((int)Dp16, (int)Dp16, 96, (int)Dp24);
            vl.spacing = Dp12;
        }

        Transform card = tac.Find("Card_Permissions");
        if (card != null)
        {
            VerticalLayoutGroup cvl = card.GetComponent<VerticalLayoutGroup>();
            if (cvl != null)
            {
                cvl.padding = new RectOffset((int)Dp12, (int)Dp12, (int)Dp12, (int)Dp12);
                cvl.spacing = Dp8;
            }
        }

        Transform acceptBtn = tac.Find("Btn_AcceptTac");
        if (acceptBtn != null) SetLayoutHeight(acceptBtn.gameObject, 132f);
    }

    // =========================================================================
    // 04 — PROFILE & ADMIN PORTAL
    // =========================================================================
    private static void ApplyProfileSpacing(Transform canvasRoot)
    {
        Transform profile = canvasRoot.Find("Panel_Profile");
        if (profile == null) return;

        VerticalLayoutGroup vl = profile.GetComponent<VerticalLayoutGroup>();
        if (vl != null)
        {
            vl.padding = new RectOffset((int)Dp16, (int)Dp16, (int)Dp24, 224);
            vl.spacing = Dp12;
        }

        string[] cards = { "Card_Account", "Card_AdminPortal", "Card_Help", "Card_AuthForm" };
        foreach (string cName in cards)
        {
            Transform c = profile.Find(cName);
            if (c == null) continue;
            VerticalLayoutGroup cvl = c.GetComponent<VerticalLayoutGroup>();
            if (cvl != null)
            {
                cvl.padding = new RectOffset((int)Dp12, (int)Dp12, (int)Dp12, (int)Dp12);
                cvl.spacing = Dp8;
            }
        }
    }

    // =========================================================================
    // 05 — SETTINGS
    // =========================================================================
    private static void ApplySettingsSpacing(Transform canvasRoot)
    {
        Transform settings = canvasRoot.Find("Panel_MainMenu/Panel_Settings");
        if (settings == null) return;

        VerticalLayoutGroup vl = settings.GetComponent<VerticalLayoutGroup>();
        if (vl != null)
        {
            vl.padding = new RectOffset((int)Dp16, (int)Dp16, (int)Dp24, (int)Dp16);
            vl.spacing = Dp12;
        }

        string[] cards = { "Card_Preferences", "Card_ArGuide", "Card_System" };
        foreach (string cName in cards)
        {
            Transform c = settings.Find(cName);
            if (c == null) continue;
            VerticalLayoutGroup cvl = c.GetComponent<VerticalLayoutGroup>();
            if (cvl != null)
            {
                cvl.padding = new RectOffset((int)Dp12, (int)Dp12, (int)Dp12, (int)Dp12);
                cvl.spacing = Dp8;
            }
        }
    }

    // =========================================================================
    // 02 — AR NAVIGATION HUD
    // =========================================================================
    private static void ApplyNavigationHudSpacing(Transform canvasRoot)
    {
        Transform nav = canvasRoot.Find("Panel_Navigation");
        if (nav == null) return;

        Transform topCard = nav.Find("Card_TopInstruction");
        if (topCard != null)
        {
            SetTopStretched(topCard.GetComponent<RectTransform>(), -Dp24, 156f, Dp16);
        }

        Transform trackBanner = nav.Find("Banner_ArTracking");
        if (trackBanner != null)
        {
            SetTopStretched(trackBanner.GetComponent<RectTransform>(), -(Dp24 + 156f + Dp8), 72f, Dp24);
        }

        Transform bottomCard = nav.Find("Card_BottomHud");
        if (bottomCard != null)
        {
            RectTransform rt = bottomCard.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(0f, Dp16);
            rt.sizeDelta = new Vector2(-(Dp16 * 2f), 320f);
            VerticalLayoutGroup vl = bottomCard.GetComponent<VerticalLayoutGroup>();
            if (vl != null)
            {
                vl.padding = new RectOffset((int)Dp12, (int)Dp12, (int)Dp12, (int)Dp12);
                vl.spacing = Dp8;
            }
        }
    }

    // =========================================================================
    // 03 — ARRIVAL & 5-STAR RATING
    // =========================================================================
    private static void ApplyArrivalSpacing(Transform canvasRoot)
    {
        Transform card = canvasRoot.Find("Panel_Arrival/Card_Arrival");
        if (card == null) return;

        RectTransform rt = card.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(-(Dp16 * 2f), 1120f);

        VerticalLayoutGroup vl = card.GetComponent<VerticalLayoutGroup>();
        if (vl != null)
        {
            vl.padding = new RectOffset((int)Dp16, (int)Dp16, (int)Dp16, (int)Dp16);
            vl.spacing = Dp12;
        }
    }

    // =========================================================================
    // FLOATING BOTTOM NAVIGATION BAR (52dp = 156px tall, 16dp = 48px margins)
    // =========================================================================
    private static void ApplyBottomNavSpacing(Transform canvasRoot)
    {
        Transform navBar = canvasRoot.Find("Panel_BottomNavBar");
        if (navBar == null) return;

        RectTransform rt = navBar.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(0f, Dp16);
        rt.sizeDelta = new Vector2(-(Dp16 * 2f), 156f);

        HorizontalLayoutGroup hl = navBar.GetComponent<HorizontalLayoutGroup>();
        if (hl != null)
        {
            hl.padding = new RectOffset(20, 20, 16, 16);
            hl.spacing = Dp8;
        }
    }

    private static void SetTopStretched(RectTransform rt, float topOffsetY, float height, float sideMargin)
    {
        if (rt == null) return;
        Undo.RecordObject(rt, $"MD3 Space {rt.name}");
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, topOffsetY);
        rt.sizeDelta = new Vector2(-(sideMargin * 2f), height);
    }

    private static void SetLayoutHeight(GameObject go, float height)
    {
        LayoutElement le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        Undo.RecordObject(le, $"MD3 Height {go.name}");
        le.minHeight = height;
        le.preferredHeight = height;
    }
}
#endif
