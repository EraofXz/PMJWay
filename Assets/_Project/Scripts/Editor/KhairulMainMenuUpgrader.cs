#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click Unity Editor tool that upgrades Panel_MainMenu and Panel_BottomNavBar to match
/// Khairul's bold, large-scale 01 Menu Utama proportions while keeping:
///   - Welcome Hero ("SELAMAT DATANG / Nak pergi ke mana?")
///   - Big Search Bar + Solid Cyan Mic Icon Button
///   - Matched Start Point Pill + Solid Cyan GPS Icon Button
///   - Big Swipeable Block Carousel ("Terokai Blok PMJ")
///   - Big Amber "Today's Timetable" Card
///   - Big Amber "MULA NAVIGASI AR ->" Pill CTA
///   - Real crisp PNG Vector Icons (Pin, Search, Mic, GPS, Calendar, Home, Nav, Profile)
/// </summary>
public static class KhairulMainMenuUpgrader
{
    private static readonly Color AccentCyan = new Color32(0, 229, 255, 255);    // #00E5FF
    private static readonly Color AccentAmber = new Color32(245, 158, 11, 255);  // #F59E0B
    private static readonly Color TextDark = new Color32(11, 25, 44, 255);
    private static readonly Color TextMuted = new Color32(148, 163, 184, 255);

    [MenuItem("PMJWay/UI/Apply Khairul Main Menu Style (Big UI + Icons)")]
    public static void ApplyKhairulMainMenuStyle()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Main Menu Upgrader",
                "Sila hentikan Play Mode dahulu supaya perubahan kekal disimpan.",
                "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("PMJWay Main Menu Upgrader", "Tiada Canvas dijumpai.", "OK");
            return;
        }

        Transform mainMenu = canvas.transform.Find("Panel_MainMenu");
        if (mainMenu == null)
        {
            EditorUtility.DisplayDialog("PMJWay Main Menu Upgrader", "Panel_MainMenu tidak dijumpai.", "OK");
            return;
        }

        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);
        Sprite pinIcon = RoundedUiSpriteUtility.GetOrCreateIconSprite("Pin");
        Sprite searchIcon = RoundedUiSpriteUtility.GetOrCreateIconSprite("Search");
        Sprite micIcon = RoundedUiSpriteUtility.GetOrCreateIconSprite("Mic");
        Sprite gpsIcon = RoundedUiSpriteUtility.GetOrCreateIconSprite("Gps");
        Sprite calendarIcon = RoundedUiSpriteUtility.GetOrCreateIconSprite("Calendar");
        Sprite homeIcon = RoundedUiSpriteUtility.GetOrCreateIconSprite("Home");
        Sprite navIcon = RoundedUiSpriteUtility.GetOrCreateIconSprite("Nav");
        Sprite profileIcon = RoundedUiSpriteUtility.GetOrCreateIconSprite("Profile");

        // =========================================================================
        // 1. TOP BAR — Use PMJWay_AppIcon.jpg with Rounded Mask on Left + Larger Brand Title
        // =========================================================================
        Transform topBar = mainMenu.Find("TopBar_Header");
        if (topBar != null)
        {
            SetTopStretched(topBar.GetComponent<RectTransform>(), -52f, 108f, 56f);

            Transform existingPin = topBar.Find("Badge_BrandPin");
            if (existingPin != null) Undo.DestroyObjectImmediate(existingPin.gameObject);

            Sprite appIconSprite = LoadAppIconAsSprite("Assets/_Project/UI/PMJWay_AppIcon.jpg");
            Sprite roundedMaskSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_20", 128, 20);

            GameObject pinBadge = new GameObject("Badge_BrandPin", typeof(RectTransform));
            pinBadge.transform.SetParent(topBar, false);
            pinBadge.transform.SetAsFirstSibling();
            Undo.RegisterCreatedObjectUndo(pinBadge, "Create Badge_BrandPin");

            LayoutElement pLe = pinBadge.AddComponent<LayoutElement>();
            pLe.minWidth = 88;
            pLe.preferredWidth = 88;
            pLe.minHeight = 88;
            pLe.preferredHeight = 88;

            Image maskImg = pinBadge.AddComponent<Image>();
            maskImg.sprite = roundedMaskSprite;
            maskImg.type = Image.Type.Sliced;
            maskImg.color = Color.white;

            Mask mask = pinBadge.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            GameObject iconObj = new GameObject("Icon_AppLogo", typeof(RectTransform));
            iconObj.transform.SetParent(pinBadge.transform, false);
            RectTransform iconRt = iconObj.GetComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;

            Image iconImg = iconObj.AddComponent<Image>();
            iconImg.sprite = appIconSprite != null ? appIconSprite : pinIcon;
            iconImg.color = appIconSprite != null ? Color.white : AccentCyan;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            TMP_Text subtitle = topBar.Find("BrandColumn/Text_BrandSubtitle")?.GetComponent<TMP_Text>();
            if (subtitle != null)
            {
                subtitle.text = "POLITEKNIK MERSING";
                subtitle.fontSize = 21f;
                subtitle.characterSpacing = 3f;
            }
        }

        // =========================================================================
        // 2. HERO WELCOME HEADER ("SELAMAT DATANG / Nak pergi ke mana?")
        // =========================================================================
        Transform oldHero = mainMenu.Find("Hero_Welcome");
        if (oldHero != null) Undo.DestroyObjectImmediate(oldHero.gameObject);

        GameObject hero = new GameObject("Hero_Welcome", typeof(RectTransform));
        hero.transform.SetParent(mainMenu, false);
        Undo.RegisterCreatedObjectUndo(hero, "Create Hero_Welcome");
        SetTopStretched(hero.GetComponent<RectTransform>(), -180f, 136f, 56f);

        VerticalLayoutGroup heroLayout = hero.AddComponent<VerticalLayoutGroup>();
        heroLayout.spacing = 6;
        heroLayout.childAlignment = TextAnchor.MiddleLeft;
        heroLayout.childControlWidth = true;
        heroLayout.childControlHeight = true;
        heroLayout.childForceExpandWidth = true;
        heroLayout.childForceExpandHeight = false;

        TMP_Text eyebrow = CreateTmp("Text_Eyebrow", hero.transform, "SELAMAT DATANG", 21, FontStyles.Bold, AccentCyan);
        eyebrow.characterSpacing = 4f;
        AddLayoutHeight(eyebrow.gameObject, 26);

        TMP_Text headline = CreateTmp("Text_Headline", hero.transform, "Nak pergi ke mana?", 48, FontStyles.Bold, Color.white);
        AddLayoutHeight(headline.gameObject, 60);

        TMP_Text sub = CreateTmp("Text_HeroSub", hero.transform, "Cari destinasi kampus anda di bawah.", 24, FontStyles.Normal, TextMuted);
        AddLayoutHeight(sub.gameObject, 32);

        // =========================================================================
        // 3. "LOKASI MULA" LABEL + START POINT PILL + SOLID CYAN GPS BUTTON (y = -340..-476)
        // =========================================================================
        TMP_Text lblStart = CreateFieldLabel(mainMenu, "Label_LokasiMula", "LOKASI MULA", AccentCyan, -340f);

        Transform startDropdown = mainMenu.Find("Dropdown_StartPoint");
        if (startDropdown != null)
        {
            SetTopStretched(startDropdown.GetComponent<RectTransform>(), -376f, 100f, 56f);
            TMP_Dropdown dd = startDropdown.GetComponent<TMP_Dropdown>();
            if (dd != null && dd.captionText != null)
            {
                dd.captionText.fontSize = 26f;
            }
        }

        Transform scanBtn = mainMenu.Find("Btn_ScanLocation");
        if (scanBtn != null)
        {
            RectTransform sRt = scanBtn.GetComponent<RectTransform>();
            sRt.anchoredPosition = new Vector2(-68f, -387f);
            sRt.sizeDelta = new Vector2(78f, 78f);

            Image sBg = scanBtn.GetComponent<Image>();
            if (sBg != null) sBg.color = AccentCyan;

            TMP_Text sTxt = scanBtn.Find("Text_GpsIcon")?.GetComponent<TMP_Text>();
            if (sTxt != null) sTxt.text = string.Empty;

            ReplaceOrAddIconChild(scanBtn, "Img_GpsIcon", gpsIcon, TextDark, 42f);
        }

        // =========================================================================
        // 4. "NAK KE MANA?" LABEL + BIG SEARCH BAR + SOLID CYAN MIC (y = -498..-668)
        // =========================================================================
        TMP_Text lblDest = CreateFieldLabel(mainMenu, "Label_NakKeMana", "NAK KE MANA?", AccentAmber, -498f);

        Transform searchContainer = mainMenu.Find("SearchBar_Container");
        if (searchContainer != null)
        {
            SetTopStretched(searchContainer.GetComponent<RectTransform>(), -534f, 144f, 56f);

            Transform pillBar = searchContainer.Find("Bar_SearchPill");
            if (pillBar != null)
            {
                AddLayoutHeight(pillBar.gameObject, 104f);

                // Replace "Q" text with crisp Search magnifying glass icon
                Transform oldQ = pillBar.Find("Icon_Search");
                if (oldQ != null)
                {
                    TMP_Text qTxt = oldQ.GetComponent<TMP_Text>();
                    if (qTxt != null) qTxt.text = string.Empty;
                    ReplaceOrAddIconChild(oldQ, "Img_SearchIcon", searchIcon, TextMuted, 40f);
                }

                // Make Mic button solid Cyan with crisp Dark Mic icon (like Khairul's!)
                Transform micBtn = pillBar.Find("Btn_VoiceSearch");
                if (micBtn != null)
                {
                    LayoutElement mLe = micBtn.GetComponent<LayoutElement>();
                    if (mLe != null)
                    {
                        mLe.minWidth = 78f;
                        mLe.preferredWidth = 78f;
                        mLe.minHeight = 78f;
                        mLe.preferredHeight = 78f;
                    }

                    Image mBg = micBtn.GetComponent<Image>();
                    if (mBg != null) mBg.color = AccentCyan;

                    TMP_Text mTxt = micBtn.Find("Text_Mic")?.GetComponent<TMP_Text>();
                    if (mTxt != null) mTxt.text = string.Empty;

                    ReplaceOrAddIconChild(micBtn, "Img_MicIcon", micIcon, TextDark, 42f);
                }
            }
        }

        // =========================================================================
        // 5. BIGGER SWIPEABLE BLOCK CAROUSEL WITH LARGE PHOTO BANNER (y = -688, h = 446)
        // =========================================================================
        Transform carousel = mainMenu.Find("Section_BlockCarousel");
        if (carousel != null)
        {
            SetTopStretched(carousel.GetComponent<RectTransform>(), -688f, 446f, 56f);

            TMP_Text secTitle = carousel.Find("Header_Carousel/Text_SectionTitle")?.GetComponent<TMP_Text>();
            if (secTitle != null) secTitle.fontSize = 34f;

            Transform scrollObj = carousel.Find("Scroll_Blocks");
            if (scrollObj != null) AddLayoutHeight(scrollObj.gameObject, 370f);

            Transform content = carousel.Find("Scroll_Blocks/Viewport/Content");
            if (content != null)
            {
                for (int i = 0; i < content.childCount; i++)
                {
                    Transform card = content.GetChild(i);
                    LayoutElement cLe = card.GetComponent<LayoutElement>();
                    if (cLe != null)
                    {
                        cLe.minWidth = 500f;
                        cLe.preferredWidth = 500f;
                        cLe.minHeight = 356f;
                        cLe.preferredHeight = 356f;
                    }

                    // Large widescreen photo banner (~460x212) for real campus photos
                    Transform photoBanner = card.Find("Image_BlockPhoto");
                    if (photoBanner != null)
                    {
                        AddLayoutHeight(photoBanner.gameObject, 212f);
                    }

                    TMP_Text t = card.Find("Text_BlockTitle")?.GetComponent<TMP_Text>();
                    if (t != null) t.fontSize = 30f;

                    TMP_Text s = card.Find("Text_BlockSubtitle")?.GetComponent<TMP_Text>();
                    if (s != null) s.fontSize = 23f;
                }
            }
        }

        // =========================================================================
        // 6. BIGGER TODAY'S TIMETABLE CARD + REAL CALENDAR ICON (y = -1160, h = 348)
        // =========================================================================
        Transform timetable = mainMenu.Find("Card_TodaysTimetable");
        if (timetable != null)
        {
            SetTopStretched(timetable.GetComponent<RectTransform>(), -1160f, 348f, 56f);

            Transform calBadge = timetable.Find("Row_Header/Badge_Calendar");
            if (calBadge != null)
            {
                TMP_Text jdlTxt = calBadge.Find("Text_Icon")?.GetComponent<TMP_Text>();
                if (jdlTxt != null) jdlTxt.text = string.Empty;
                ReplaceOrAddIconChild(calBadge, "Img_CalendarIcon", calendarIcon, AccentCyan, 48f);
            }

            TMP_Text tTitle = timetable.Find("Row_Header/Text_CardTitle")?.GetComponent<TMP_Text>();
            if (tTitle != null) tTitle.fontSize = 32f;

            TMP_Text subj = timetable.Find("Row_NextClass/InfoColumn/Text_Subject")?.GetComponent<TMP_Text>();
            if (subj != null) subj.fontSize = 29f;
        }

        // =========================================================================
        // 7. BIG AMBER PILL CTA ("MULA NAVIGASI AR", y = -1536, h = 114)
        // =========================================================================
        Transform startNav = mainMenu.Find("Btn_StartNavigation");
        if (startNav != null)
        {
            SetTopStretched(startNav.GetComponent<RectTransform>(), -1536f, 114f, 56f);
            Image sbImg = startNav.GetComponent<Image>();
            if (sbImg != null)
            {
                sbImg.sprite = pillSprite;
                sbImg.type = Image.Type.Sliced;
                sbImg.color = AccentAmber;
            }
            TMP_Text sbTxt = startNav.GetComponentInChildren<TMP_Text>();
            if (sbTxt != null)
            {
                sbTxt.color = TextDark;
                sbTxt.fontSize = 35f;
                sbTxt.fontStyle = FontStyles.Bold;
            }
        }

        // =========================================================================
        // 8. BIGGER BOTTOM NAVIGATION BAR + REAL HOME / NAV / PROFILE ICONS
        // =========================================================================
        Transform bottomNav = canvas.transform.Find("Panel_BottomNavBar");
        BottomNavBarController navCtrl = canvas.GetComponent<BottomNavBarController>();
        if (bottomNav != null)
        {
            RectTransform bRt = bottomNav.GetComponent<RectTransform>();
            bRt.anchoredPosition = new Vector2(0f, 36f);
            bRt.sizeDelta = new Vector2(-112f, 142f);

            Image hImg = UpgradeNavTabIcon(bottomNav.Find("Tab_Home"), homeIcon, AccentCyan);
            Image nImg = UpgradeNavTabIcon(bottomNav.Find("Tab_Navigation"), navIcon, TextMuted);
            Image pImg = UpgradeNavTabIcon(bottomNav.Find("Tab_Profile"), profileIcon, TextMuted);

            if (navCtrl != null)
            {
                Undo.RecordObject(navCtrl, "Wire BottomNavBar vector icons");
                navCtrl.homeTabIconImage = hImg;
                navCtrl.navigationTabIconImage = nImg;
                navCtrl.profileTabIconImage = pImg;
                EditorUtility.SetDirty(navCtrl);
            }
        }

        // Keep proper z-order: SearchBar floats above Start/Carousel/Timetable; Modals/Settings on top
        if (searchContainer != null) searchContainer.SetAsLastSibling();
        Transform ttModal = mainMenu.Find("Panel_TimetableModal");
        if (ttModal != null) ttModal.SetAsLastSibling();
        Transform settingsPanel = mainMenu.Find("Panel_Settings");
        if (settingsPanel != null) settingsPanel.SetAsLastSibling();

        // Wire bilingual Hero & Field labels to SettingsManager (Shneiderman Rule #1 Consistency)
        SettingsManager settingsMgr = Object.FindAnyObjectByType<SettingsManager>();
        if (settingsMgr != null)
        {
            Undo.RecordObject(settingsMgr, "Wire Main Menu Hero & Field labels");
            settingsMgr.heroEyebrowLabel = eyebrow;
            settingsMgr.heroHeadlineLabel = headline;
            settingsMgr.heroSubtitleLabel = sub;
            settingsMgr.startLocationFieldLabel = lblStart;
            settingsMgr.destinationFieldLabel = lblDest;
            EditorUtility.SetDirty(settingsMgr);
        }

        // Re-sync ThemeManager so new Hero headline/subtitle automatically switch in Light/Dark Mode!
        ThemeManager themeMgr = canvas.GetComponent<ThemeManager>();
        if (themeMgr != null)
        {
            if (!themeMgr.primaryTexts.Contains(headline)) themeMgr.primaryTexts.Add(headline);
            if (!themeMgr.mutedTexts.Contains(sub)) themeMgr.mutedTexts.Add(sub);
            EditorUtility.SetDirty(themeMgr);
        }

        EditorUtility.SetDirty(mainMenu.gameObject);
        Debug.Log("[PMJWay] Khairul Main Menu Style (Big UI + Crisp Vector Icons) applied!");
    }

    private static TMP_Text CreateFieldLabel(Transform parent, string name, string text, Color color, float topOffsetY)
    {
        Transform existing = parent.Find(name);
        if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);

        TMP_Text label = CreateTmp(name, parent, text, 21f, FontStyles.Bold, color);
        label.characterSpacing = 3f;
        SetTopStretched(label.rectTransform, topOffsetY, 28f, 60f);
        Undo.RegisterCreatedObjectUndo(label.gameObject, $"Create {name}");
        return label;
    }

    private static Sprite LoadAppIconAsSprite(string assetPath)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (sprite != null)
        {
            return sprite;
        }

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        return null;
    }

    private static Image UpgradeNavTabIcon(Transform tab, Sprite iconSprite, Color color)
    {
        if (tab == null) return null;

        TMP_Text oldGlyph = tab.Find("Text_Icon")?.GetComponent<TMP_Text>();
        if (oldGlyph != null)
        {
            oldGlyph.text = string.Empty;
            return ReplaceOrAddIconChild(oldGlyph.transform, "Img_TabIcon", iconSprite, color, 42f);
        }

        return null;
    }

    private static Image ReplaceOrAddIconChild(Transform parent, string childName, Sprite sprite, Color color, float size)
    {
        Transform existing = parent.Find(childName);
        if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);
        return CreateCenteredIcon(parent, childName, sprite, color, size);
    }

    private static Image CreateCenteredIcon(Transform parent, string name, Sprite sprite, Color color, float size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        Image img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    private static TMP_Text CreateTmp(string name, Transform parent, string text, float size, FontStyles style, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        return tmp;
    }

    private static void SetTopStretched(RectTransform rt, float topOffsetY, float height, float sideMargin)
    {
        if (rt == null) return;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, topOffsetY);
        rt.sizeDelta = new Vector2(-(sideMargin * 2f), height);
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
