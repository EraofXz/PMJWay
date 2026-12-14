#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click Unity Editor tool that adds the swipeable Material 3 "Terokai Blok PMJ"
/// horizontal photo carousel to Panel_MainMenu and wires BlockCarouselController.
/// </summary>
public static class BlockCarouselCreator
{
    private static readonly Color CardSurface = new Color32(19, 38, 66, 255);   // #132642
    private static readonly Color AccentCyan = new Color32(0, 229, 255, 255);   // #00E5FF
    private static readonly Color AccentAmber = new Color32(245, 158, 11, 255); // #F59E0B
    private static readonly Color AccentGreen = new Color32(34, 197, 94, 255);  // #22C55E
    private static readonly Color AccentPurple = new Color32(168, 85, 247, 255);// #A855F7
    private static readonly Color TextMuted = new Color32(148, 163, 184, 255);  // #94A3B8

    private struct BlockPreset
    {
        public string zone;
        public string title;
        public string subtitle;
        public string filterKeyword;
        public Color accent;
        public Color bannerTint;
    }

    private static readonly BlockPreset[] Presets =
    {
        new BlockPreset
        {
            zone = "Zon E",
            title = "Blok Akademik Barat",
            subtitle = "Dewan Mutiara • Makmal JTMK",
            filterKeyword = "Blok Akademik Barat",
            accent = AccentCyan,
            bannerTint = new Color32(12, 68, 88, 255)
        },
        new BlockPreset
        {
            zone = "Zon C/D",
            title = "Blok Akademik Timur",
            subtitle = "Bengkel JKE • Makmal JMSK",
            filterKeyword = "Blok Akademik Timur",
            accent = AccentAmber,
            bannerTint = new Color32(78, 52, 16, 255)
        },
        new BlockPreset
        {
            zone = "Zon A/B",
            title = "Blok Pentadbiran",
            subtitle = "Pejabat HEP • Perpustakaan",
            filterKeyword = "Blok Pentadbiran",
            accent = AccentGreen,
            bannerTint = new Color32(16, 68, 46, 255)
        },
        new BlockPreset
        {
            zone = "Kamsis",
            title = "Surau & Kamsis",
            subtitle = "Surau Al-Irsyad • Blok F & L",
            filterKeyword = "Surau",
            accent = AccentPurple,
            bannerTint = new Color32(58, 28, 84, 255)
        },
        new BlockPreset
        {
            zone = "104+",
            title = "Semua Lokasi PMJ",
            subtitle = "Reset tapisan & papar semua",
            filterKeyword = "",
            accent = AccentCyan,
            bannerTint = new Color32(27, 50, 82, 255)
        }
    };

    [MenuItem("PMJWay/UI/Add Block Carousel")]
    public static void AddBlockCarousel()
    {
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Block Carousel Builder",
                "Tiada Canvas dijumpai dalam scene ini. Sila buka scene PMJ_ARNavigation terlebih dahulu.",
                "OK");
            return;
        }

        Transform mainMenu = canvas.transform.Find("Panel_MainMenu");
        if (mainMenu == null)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Block Carousel Builder",
                "Panel_MainMenu tidak dijumpai di bawah Canvas.",
                "OK");
            return;
        }

        Transform existing = mainMenu.Find("Section_BlockCarousel");
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing.gameObject);
        }

        Sprite cardSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_28", 128, 28);
        Sprite innerSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_20", 128, 20);
        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);

        // Root section anchored directly below SearchBar_Container (top-anchored)
        GameObject section = CreateUiObject("Section_BlockCarousel", mainMenu);
        Undo.RegisterCreatedObjectUndo(section, "Create Section_BlockCarousel");

        RectTransform secRt = section.GetComponent<RectTransform>();
        secRt.anchorMin = new Vector2(0f, 1f);
        secRt.anchorMax = new Vector2(1f, 1f);
        secRt.pivot = new Vector2(0.5f, 1f);
        secRt.anchoredPosition = new Vector2(0f, -355f);
        secRt.sizeDelta = new Vector2(-112f, 386f);

        VerticalLayoutGroup secLayout = section.AddComponent<VerticalLayoutGroup>();
        secLayout.spacing = 16;
        secLayout.childControlWidth = true;
        secLayout.childControlHeight = true;
        secLayout.childForceExpandWidth = true;
        secLayout.childForceExpandHeight = false;

        // Header Row ("Terokai Blok PMJ" + "Leret ->")
        GameObject headerRow = CreateUiObject("Header_Carousel", section.transform);
        AddLayoutHeight(headerRow, 42);
        HorizontalLayoutGroup headerLayout = headerRow.AddComponent<HorizontalLayoutGroup>();
        headerLayout.childAlignment = TextAnchor.MiddleLeft;
        headerLayout.childControlWidth = true;
        headerLayout.childControlHeight = true;
        headerLayout.childForceExpandWidth = false;
        headerLayout.childForceExpandHeight = false;

        TMP_Text titleText = CreateTmpText("Text_SectionTitle", headerRow.transform, "Terokai Blok PMJ", 32, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        LayoutElement titleLe = titleText.gameObject.AddComponent<LayoutElement>();
        titleLe.flexibleWidth = 1f;
        titleLe.preferredHeight = 42;

        TMP_Text swipeHint = CreateTmpText("Text_SwipeHint", headerRow.transform, "Leret ->", 24, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Right);
        LayoutElement hintLe = swipeHint.gameObject.AddComponent<LayoutElement>();
        hintLe.minWidth = 140;
        hintLe.preferredWidth = 140;
        hintLe.preferredHeight = 42;

        // Horizontal ScrollRect
        GameObject scrollObj = CreateUiObject("Scroll_Blocks", section.transform);
        AddLayoutHeight(scrollObj, 296);
        ScrollRect scrollRect = scrollObj.AddComponent<ScrollRect>();
        scrollRect.horizontal = true;
        scrollRect.vertical = false;
        scrollRect.movementType = ScrollRect.MovementType.Elastic;
        scrollRect.elasticity = 0.1f;
        scrollRect.inertia = true;
        scrollRect.decelerationRate = 0.135f;

        GameObject viewport = CreateUiObject("Viewport", scrollObj.transform);
        StretchFull(viewport.GetComponent<RectTransform>());
        viewport.AddComponent<RectMask2D>();
        scrollRect.viewport = viewport.GetComponent<RectTransform>();

        GameObject content = CreateUiObject("Content", viewport.transform);
        RectTransform contentRt = content.GetComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0f, 0f);
        contentRt.anchorMax = new Vector2(0f, 1f);
        contentRt.pivot = new Vector2(0f, 0.5f);
        contentRt.anchoredPosition = Vector2.zero;
        contentRt.sizeDelta = new Vector2(0f, 0f);

        HorizontalLayoutGroup contentLayout = content.AddComponent<HorizontalLayoutGroup>();
        contentLayout.spacing = 24;
        contentLayout.padding = new RectOffset(4, 24, 4, 4);
        contentLayout.childAlignment = TextAnchor.MiddleLeft;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = false;
        contentLayout.childForceExpandHeight = false;

        ContentSizeFitter contentFitter = content.AddComponent<ContentSizeFitter>();
        contentFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        contentFitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

        scrollRect.content = contentRt;

        List<BlockCarouselController.BlockCardBinding> bindings = new List<BlockCarouselController.BlockCardBinding>();

        for (int i = 0; i < Presets.Length; i++)
        {
            BlockPreset preset = Presets[i];
            Button cardBtn = CreateBlockCard(content.transform, preset, cardSprite, innerSprite, pillSprite, out Image cardBg);
            bindings.Add(new BlockCarouselController.BlockCardBinding
            {
                blockTitle = preset.title,
                filterKeyword = preset.filterKeyword,
                cardButton = cardBtn,
                cardBorderOrBg = cardBg
            });
        }

        // Slide Indicator Dots Row
        GameObject dotsRow = CreateUiObject("Row_IndicatorDots", section.transform);
        AddLayoutHeight(dotsRow, 18);
        HorizontalLayoutGroup dotsLayout = dotsRow.AddComponent<HorizontalLayoutGroup>();
        dotsLayout.spacing = 12;
        dotsLayout.childAlignment = TextAnchor.MiddleCenter;
        dotsLayout.childControlWidth = true;
        dotsLayout.childControlHeight = true;
        dotsLayout.childForceExpandWidth = false;
        dotsLayout.childForceExpandHeight = false;

        List<Image> dots = new List<Image>();
        for (int i = 0; i < Presets.Length; i++)
        {
            GameObject dotObj = CreateUiObject($"Dot_{i}", dotsRow.transform);
            LayoutElement dotLe = dotObj.AddComponent<LayoutElement>();
            dotLe.minWidth = i == 0 ? 38f : 14f;
            dotLe.preferredWidth = i == 0 ? 38f : 14f;
            dotLe.minHeight = 14f;
            dotLe.preferredHeight = 14f;

            Image dotImg = dotObj.AddComponent<Image>();
            dotImg.sprite = pillSprite;
            dotImg.type = Image.Type.Sliced;
            dotImg.color = i == 0 ? AccentCyan : new Color32(71, 85, 105, 255);
            dots.Add(dotImg);
        }

        // Wire BlockCarouselController
        BlockCarouselController controller = section.AddComponent<BlockCarouselController>();
        controller.scrollRect = scrollRect;
        controller.sectionTitleText = titleText;
        controller.swipeHintText = swipeHint;
        controller.cards = bindings;
        controller.indicatorDots = dots;

        NavigationUIController navUI = Object.FindAnyObjectByType<NavigationUIController>();
        if (navUI != null)
        {
            controller.navigationUI = navUI;
            controller.searchInputField = navUI.searchInputField;
        }

        // Keep SearchBar_Container and Panel_Settings above the carousel
        Transform searchBar = mainMenu.Find("SearchBar_Container");
        if (searchBar != null) searchBar.SetAsLastSibling();

        Transform settingsPanel = mainMenu.Find("Panel_Settings");
        if (settingsPanel != null) settingsPanel.SetAsLastSibling();

        Selection.activeGameObject = section;
        EditorUtility.SetDirty(section);

        Debug.Log("[PMJWay] Swipeable Block Carousel created in Panel_MainMenu.");
    }

    private static Button CreateBlockCard(
        Transform parent,
        BlockPreset preset,
        Sprite cardSprite,
        Sprite innerSprite,
        Sprite pillSprite,
        out Image cardBg)
    {
        GameObject cardObj = CreateUiObject($"Card_{preset.zone.Replace("/", "_")}", parent);
        LayoutElement cardLe = cardObj.AddComponent<LayoutElement>();
        cardLe.minWidth = 440;
        cardLe.preferredWidth = 440;
        cardLe.minHeight = 282;
        cardLe.preferredHeight = 282;

        cardBg = cardObj.AddComponent<Image>();
        cardBg.sprite = cardSprite;
        cardBg.type = Image.Type.Sliced;
        cardBg.color = CardSurface;

        Button btn = cardObj.AddComponent<Button>();
        btn.targetGraphic = cardBg;
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color32(226, 240, 255, 255);
        cb.pressedColor = new Color32(180, 215, 245, 255);
        btn.colors = cb;

        VerticalLayoutGroup cardLayout = cardObj.AddComponent<VerticalLayoutGroup>();
        cardLayout.padding = new RectOffset(20, 20, 20, 20);
        cardLayout.spacing = 12;
        cardLayout.childControlWidth = true;
        cardLayout.childControlHeight = true;
        cardLayout.childForceExpandWidth = true;
        cardLayout.childForceExpandHeight = false;

        // Top Photo Banner Area (Khairul can drop real block JPG sprite here)
        GameObject photoBanner = CreateUiObject("Image_BlockPhoto", cardObj.transform);
        AddLayoutHeight(photoBanner, 140);
        Image photoImg = photoBanner.AddComponent<Image>();
        photoImg.sprite = innerSprite;
        photoImg.type = Image.Type.Sliced;
        photoImg.color = preset.bannerTint;

        // Zone Badge Pill in top-left of banner
        GameObject zoneBadge = CreateUiObject("Badge_Zone", photoBanner.transform);
        RectTransform badgeRt = zoneBadge.GetComponent<RectTransform>();
        badgeRt.anchorMin = new Vector2(0f, 1f);
        badgeRt.anchorMax = new Vector2(0f, 1f);
        badgeRt.pivot = new Vector2(0f, 1f);
        badgeRt.anchoredPosition = new Vector2(16f, -16f);
        badgeRt.sizeDelta = new Vector2(126f, 40f);

        Image badgeImg = zoneBadge.AddComponent<Image>();
        badgeImg.sprite = pillSprite;
        badgeImg.type = Image.Type.Sliced;
        badgeImg.color = new Color32(11, 25, 44, 215);

        TMP_Text badgeTxt = CreateTmpText("Text_Zone", zoneBadge.transform, preset.zone, 20, FontStyles.Bold, preset.accent, TextAlignmentOptions.Center);
        StretchFull(badgeTxt.GetComponent<RectTransform>());

        // Status Pill ("Dibuka") in top-right of banner
        GameObject statusBadge = CreateUiObject("Badge_Status", photoBanner.transform);
        RectTransform statusRt = statusBadge.GetComponent<RectTransform>();
        statusRt.anchorMin = new Vector2(1f, 1f);
        statusRt.anchorMax = new Vector2(1f, 1f);
        statusRt.pivot = new Vector2(1f, 1f);
        statusRt.anchoredPosition = new Vector2(-16f, -16f);
        statusRt.sizeDelta = new Vector2(116f, 40f);

        Image statusImg = statusBadge.AddComponent<Image>();
        statusImg.sprite = pillSprite;
        statusImg.type = Image.Type.Sliced;
        statusImg.color = new Color32(34, 197, 94, 55);

        TMP_Text statusTxt = CreateTmpText("Text_Status", statusBadge.transform, "Dibuka", 19, FontStyles.Bold, AccentGreen, TextAlignmentOptions.Center);
        StretchFull(statusTxt.GetComponent<RectTransform>());

        // Card Title & Subtitle
        TMP_Text title = CreateTmpText("Text_BlockTitle", cardObj.transform, preset.title, 28, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        AddLayoutHeight(title.gameObject, 38);

        TMP_Text sub = CreateTmpText("Text_BlockSubtitle", cardObj.transform, preset.subtitle, 21, FontStyles.Normal, TextMuted, TextAlignmentOptions.Left);
        AddLayoutHeight(sub.gameObject, 32);

        return btn;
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
        if (le == null)
        {
            le = go.AddComponent<LayoutElement>();
        }
        le.minHeight = height;
        le.preferredHeight = height;
    }
}
#endif
